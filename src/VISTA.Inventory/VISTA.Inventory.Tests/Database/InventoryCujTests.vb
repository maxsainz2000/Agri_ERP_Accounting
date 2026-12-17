Option Strict On
Option Explicit On
Option Compare Binary

Imports MySqlConnector
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Repositories
Imports VISTA.Inventory.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports Xunit

Namespace Database
    <Trait("Category", "CUJ")>
    <Collection("SessionContext")>
    Public Class InventoryCujTests
        Implements IDisposable

        Public Sub New()
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Private Shared Function RequireConn(envName As String) As String
            Dim value As String = Environment.GetEnvironmentVariable(envName)
            Assert.False(String.IsNullOrWhiteSpace(value), $"Environment variable '{envName}' must be set for CUJ tests.")
            Return value
        End Function

        Private Shared Sub SignInClerk()
            SessionContext.InitializeSession(5, "inv_clerk", UserRole.InventoryClerk, {
                PermissionCodes.INV_VIEW,
                PermissionCodes.INV_CATALOG_MANAGE,
                PermissionCodes.INV_AUDIT_POST,
                PermissionCodes.INV_ALERT_MANAGE
            })
        End Sub

        Private Shared Sub SignInManager()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
        End Sub

        Private Shared Sub SignInOwner()
            SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.INV_VIEW})
        End Sub

        Private Shared Sub CleanupBaseline(adminConnStr As String)
            Using conn As New MySqlConnection(adminConnStr)
                conn.Open()
                Dim stmts As String() = {
                    "DELETE FROM Pos_SalesReturns WHERE OriginalTransactionId NOT IN (SELECT TransactionId FROM Pos_OfficialReceipts);",
                    "DELETE FROM Pos_SalesTransactionLines WHERE TransactionId NOT IN (SELECT TransactionId FROM Pos_OfficialReceipts);",
                    "DELETE FROM Pos_SalesTransactions WHERE Id NOT IN (SELECT TransactionId FROM Pos_OfficialReceipts);",
                    "DELETE FROM Inv_StockAuditRecords;",
                    "DELETE FROM Inv_ShrinkageRecords;",
                    "DELETE FROM Acc_ExpenseRecords;",
                    "DELETE FROM Inv_ProductPriceHistory;",
                    "DELETE FROM Inv_StockAlertConfigs;",
                    "DELETE FROM Pur_RestockRequests;",
                    "DELETE FROM Inv_StockMovements;",
                    "DELETE FROM Inv_StockBatches;",
                    "DELETE FROM Inv_Products WHERE Id > 20;",
                    "DELETE FROM Inv_ProductCategories WHERE Id > 4;",
                    "UPDATE Inv_Products SET IsActive = 1, IsDeleted = 0, DeletedBy = NULL, DeletedAt = NULL, ModifiedBy = NULL, ModifiedAt = NULL, RowVersion = 1 WHERE Id BETWEEN 1 AND 20;",
                    "UPDATE Inv_Products SET RetailPrice = 1250.0000, MinimumThreshold = 10 WHERE Id = 1;",
                    "UPDATE Inv_Products SET RetailPrice = 480.0000, MinimumThreshold = 5 WHERE Id = 6;",
                    "UPDATE Inv_ProductCategories SET IsDeleted = 0, DeletedBy = NULL, DeletedAt = NULL, ModifiedBy = NULL, ModifiedAt = NULL, RowVersion = 1 WHERE Id BETWEEN 1 AND 4;",
                    "UPDATE Pos_VatConfiguration SET IsVatRegistered = 0, VatRate = 0.1200, ModifiedBy = NULL, ModifiedAt = NULL, RowVersion = 1 WHERE Id = 1;",
                    "UPDATE Acc_FinancialPeriods SET IsClosed = 0, ModifiedBy = NULL, ModifiedAt = NULL WHERE PeriodType = 'Monthly';",
                    "UPDATE Sys_UserAccounts SET FailedLoginAttempts = 0, LockedUntil = NULL, IsActive = 1, LastPasswordChangeAt = NULL, ModifiedAt = NULL, RowVersion = 1 WHERE Id BETWEEN 1 AND 7;"
                }
                For Each sql As String In stmts
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = sql
                        cmd.ExecuteNonQuery()
                    End Using
                Next
            End Using
        End Sub

        <Fact>
        Public Async Function Cuj1To4_EndToEndInventoryFlowsAgainstVistaTest_PassAndRestoreBaseline() As Task
            Dim invConn As String = RequireConn("VISTA_TEST_CONN_INV")
            Dim adminConn As String = RequireConn("VISTA_TEST_CONN_ADMIN")

            Dim invFactory As New DbConnectionFactory(invConn)
            Dim txRunner As New MySqlInventoryTransactionRunner(invFactory)
            Dim catalogStore As New InventoryCatalogStore(invFactory)
            Dim opsStore As New StockOperationsStore(invFactory)
            Dim anaStore As New InventoryAnalyticsStore(invFactory)

            Dim catSvc As New ProductCatalogService(txRunner, catalogStore, opsStore)
            Dim expSvc As New ExpiryTrackingService(txRunner, catalogStore, opsStore)
            Dim shrSvc As New ShrinkageService(txRunner, catalogStore, opsStore)
            Dim audSvc As New InventoryAuditService(txRunner, catalogStore, opsStore, anaStore)
            Dim dashSvc As New StockDashboardService(anaStore)
            Dim authSvc As New AuthenticationService(invFactory)

            CleanupBaseline(adminConn)

            Try
                ' ====================================================================
                ' Auth & Manager Override DB Gate Checks
                ' ====================================================================
                Dim allowedRoles As UserRole() = {UserRole.Manager, UserRole.Owner, UserRole.SuperAdmin, UserRole.InventoryClerk}
                Dim deniedRoleRes = Await authSvc.AuthenticateAsync("cashier", "Vista2026!", allowedRoles, sourceApp:="VISTA.Inventory")
                Assert.False(deniedRoleRes.Succeeded)
                Assert.False(SessionContext.IsAuthenticated)

                Dim unrotatedOverride = Await authSvc.VerifyManagerOverrideAsync("manager", "Vista2026!", sourceApp:="VISTA.Inventory")
                Assert.False(unrotatedOverride.Authorized)

                Dim clerkOverride = Await authSvc.VerifyManagerOverrideAsync("inv_clerk", "Vista2026!", sourceApp:="VISTA.Inventory")
                Assert.False(clerkOverride.Authorized)

                ' Rotate manager in DB so manager can authorize overrides
                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText =
                            "UPDATE Sys_UserAccounts SET LastPasswordChangeAt = UTC_TIMESTAMP(6) WHERE Username = 'manager';"
                        Await cmd.ExecuteNonQueryAsync()
                    End Using
                End Using

                Dim badPassOverride = Await authSvc.VerifyManagerOverrideAsync("manager", "WrongPassword!", sourceApp:="VISTA.Inventory")
                Assert.False(badPassOverride.Authorized)

                Dim validOverride = Await authSvc.VerifyManagerOverrideAsync("manager", "Vista2026!", sourceApp:="VISTA.Inventory")
                Assert.True(validOverride.Authorized)
                Assert.Equal("manager", validOverride.ManagerUsername)

                ' Locked or inactive manager must be denied, then restored
                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "UPDATE Sys_UserAccounts SET LockedUntil = DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 15 MINUTE) WHERE Username = 'manager';"
                        Await cmd.ExecuteNonQueryAsync()
                    End Using
                    Dim lockedOverride = Await authSvc.VerifyManagerOverrideAsync("manager", "Vista2026!", sourceApp:="VISTA.Inventory")
                    Assert.False(lockedOverride.Authorized)

                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "UPDATE Sys_UserAccounts SET LockedUntil = NULL, IsActive = 0 WHERE Username = 'manager';"
                        Await cmd.ExecuteNonQueryAsync()
                    End Using
                    Dim inactiveOverride = Await authSvc.VerifyManagerOverrideAsync("manager", "Vista2026!", sourceApp:="VISTA.Inventory")
                    Assert.False(inactiveOverride.Authorized)

                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText =
                            "UPDATE Sys_UserAccounts SET IsActive = 1 WHERE Username = 'manager'; " &
                            "UPDATE Sys_UserAccounts SET LastPasswordChangeAt = UTC_TIMESTAMP(6) WHERE Username = 'superadmin';"
                        Await cmd.ExecuteNonQueryAsync()
                    End Using
                End Using

                Dim superOverride = Await authSvc.VerifyManagerOverrideAsync("superadmin", "Vista2026!", sourceApp:="VISTA.Inventory")
                Assert.True(superOverride.Authorized)
                Assert.Equal("superadmin", superOverride.ManagerUsername)

                ' Owner is strictly read-only
                SignInOwner()
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(
                    Function() catSvc.CreateCategoryAsync(New SaveCategoryRequest() With {.Name = "OwnerBlocked"}))

                ' ====================================================================
                ' CUJ 1: Dashboard, View Parity, 30-Day Net POS Velocity & Alert Suppression
                ' ====================================================================
                Dim manilaTodayStartUtc As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()
                Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText =
                            "UPDATE Pos_VatConfiguration SET IsVatRegistered = 1, VatRate = 0.1200 WHERE Id = 1; " &
                            "INSERT INTO Inv_StockBatches (ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, ExpiryDate, SourceApp, CreatedBy, CreatedAt) VALUES " &
                            "(1, 20, 20, 1000.0000, 20000.00, 20000.00, @r1, NULL, 'VISTA.Procurement', 'p_clerk', @now), " &
                            "(6, 10, 10, 350.0000, 3500.00, 3500.00, @r2, @expPast, 'VISTA.Procurement', 'p_clerk', @now), " &
                            "(11, 15, 15, 1400.0000, 21000.00, 21000.00, @r2, @expNear, 'VISTA.Procurement', 'p_clerk', @now); " &
                            "INSERT INTO Pos_SalesTransactions (TransactionNumber, TerminalId, TransactionDate, PaymentMethod, SubTotal, DiscountAmount, VatAmount, TotalAmount, AmountTendered, ChangeAmount, IsVoided, CreatedBy, CreatedAt) VALUES " &
                            "('TX-TEST-001', 'POS-01', @saleTs, 1, 12500.0000, 0.0000, 1339.2900, 12500.0000, 12500.0000, 0.0000, 0, 'cashier', @now); " &
                            "INSERT INTO Pos_SalesTransactionLines (TransactionId, ProductId, ProductName, Quantity, UnitPrice, DiscountAmount, LineTotal, Treatment, CreatedBy, CreatedAt) VALUES " &
                            "(LAST_INSERT_ID(), 1, 'Complete Fertilizer 14-14-14', 10, 1250.0000, 0.0000, 12500.0000, 0, 'cashier', @now); " &
                            "INSERT INTO Pos_SalesReturns (OriginalTransactionId, ReturnDate, ProductId, ProductName, QuantityReturned, UnitPrice, RefundAmount, Reason, IsRestocked, AuthorizedBy, CreatedBy, CreatedAt) VALUES " &
                            "((SELECT Id FROM Pos_SalesTransactions WHERE TransactionNumber = 'TX-TEST-001'), @saleTs, 1, 'Complete Fertilizer 14-14-14', 2, 1250.0000, 2500.0000, 'Test return', 1, 'manager', 'cashier', @now);"
                        cmd.Parameters.AddWithValue("@r1", manilaTodayStartUtc.AddDays(-10))
                        cmd.Parameters.AddWithValue("@r2", manilaTodayStartUtc.AddDays(-5))
                        cmd.Parameters.AddWithValue("@expPast", manilaTodayStartUtc.AddDays(-1))
                        cmd.Parameters.AddWithValue("@expNear", manilaTodayStartUtc.AddDays(10))
                        cmd.Parameters.AddWithValue("@saleTs", manilaTodayStartUtc)
                        cmd.Parameters.AddWithValue("@now", utcNow)
                        Await cmd.ExecuteNonQueryAsync()
                    End Using
                End Using

                SignInClerk()
                Await catSvc.SaveAlertConfigAsync(New SaveAlertConfigRequest() With {
                    .ProductId = 6,
                    .ExpiryAlertDays = 30,
                    .IsAlertEnabled = False,
                    .ExpectedConfigRowVersion = Nothing
                })

                Dim dash = Await dashSvc.GetDashboardDataAsync()
                Assert.Equal(20, dash.TotalActiveProducts)
                Assert.Equal(1, dash.ExpiredBatchCount)
                Assert.Equal(1, dash.NearExpiryBatchCount)

                Dim fertRow = dash.Products.Single(Function(r) r.ProductId = 1)
                Assert.Equal(20, fertRow.CurrentStock)
                Assert.Equal(20000D, fertRow.StockValue)
                Assert.Equal(Math.Round(8D / 30D, 4, MidpointRounding.ToEven), fertRow.AvgDailySales)

                Dim pestRow = dash.Products.Single(Function(r) r.ProductId = 6)
                Assert.Equal(0, pestRow.CurrentStock)
                Assert.Equal("Alerts Off", pestRow.StockStatus)
                Assert.Equal(ExpiryBucket.Expired, pestRow.ExpiryBucket)

                ' Verify v_CurrentStock / v_InventoryValuation parity
                Using conn As New MySqlConnection(invConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "SELECT CurrentQuantity FROM v_CurrentStock WHERE ProductId = 1;"
                        Assert.Equal(20L, Convert.ToInt64(Await cmd.ExecuteScalarAsync()))
                    End Using
                    Using valCmd As MySqlCommand = conn.CreateCommand()
                        valCmd.CommandText = "SELECT TotalValue FROM v_InventoryValuation WHERE ProductId = 1;"
                        Assert.Equal(fertRow.StockValue, Convert.ToDecimal(Await valCmd.ExecuteScalarAsync()))
                    End Using
                End Using

                ' ====================================================================
                ' CUJ 2: Catalog Guards, Archive/Restore, Threshold Sync & Price Override
                ' ====================================================================
                Dim tempCat = Await catSvc.CreateCategoryAsync(New SaveCategoryRequest() With {.Name = "CUJ Temp Cat", .Description = "Temp"})
                Dim tempProd = Await catSvc.CreateProductAsync(New SaveProductRequest() With {
                    .Name = "CUJ Temp Item", .Sku = "CUJ-TEMP-1", .CategoryId = tempCat.Id,
                    .Unit = "pack", .RetailPrice = 100D, .MinimumThreshold = 2, .IsActive = True
                })

                ' Duplicate SKU rejected (1062)
                Await Assert.ThrowsAsync(Of InvalidOperationException)(
                    Function() catSvc.CreateProductAsync(New SaveProductRequest() With {
                        .Name = "Dup", .Sku = "CUJ-TEMP-1", .CategoryId = tempCat.Id, .Unit = "pack", .RetailPrice = 100D
                    }))

                ' Cannot archive category with child product
                Await Assert.ThrowsAsync(Of InvalidOperationException)(
                    Function() catSvc.SoftDeleteCategoryAsync(tempCat.Id, tempCat.RowVersion))

                ' Cannot deactivate or delete product with remaining/expired stock (product 6 has expired batch)
                Dim prod6 = (Await catSvc.GetProductsAsync()).Single(Function(p) p.Id = 6)
                Await Assert.ThrowsAsync(Of InvalidOperationException)(
                    Function() catSvc.SoftDeleteProductAsync(6, prod6.RowVersion))
                Await Assert.ThrowsAsync(Of InvalidOperationException)(
                    Function() catSvc.UpdateProductAsync(6, New SaveProductRequest() With {
                        .Name = prod6.Name, .Sku = prod6.Sku, .CategoryId = prod6.CategoryId,
                        .Unit = prod6.Unit, .RetailPrice = prod6.RetailPrice, .HasExpiry = prod6.HasExpiry,
                        .DefaultVatTreatment = prod6.DefaultVatTreatment, .MinimumThreshold = prod6.MinimumThreshold,
                        .IsActive = False
                    }, prod6.RowVersion))

                ' Archive temp product + category, verify parent-must-be-active on restore
                Await catSvc.SoftDeleteProductAsync(tempProd.Id, tempProd.RowVersion)
                Await catSvc.SoftDeleteCategoryAsync(tempCat.Id, tempCat.RowVersion)
                Dim archivedProd = (Await catSvc.GetProductsAsync(True)).Single(Function(p) p.Id = tempProd.Id)
                Dim archivedCat = (Await catSvc.GetCategoriesAsync(True)).Single(Function(c) c.Id = tempCat.Id)
                Await Assert.ThrowsAsync(Of InvalidOperationException)(
                    Function() catSvc.RestoreProductAsync(archivedProd.Id, archivedProd.RowVersion))
                Await catSvc.RestoreCategoryAsync(archivedCat.Id, archivedCat.RowVersion)
                Await catSvc.RestoreProductAsync(archivedProd.Id, archivedProd.RowVersion)

                ' RestoreCategoryAsync / RestoreProductAsync Error 1062 collision checks
                Dim dupCat = Await catSvc.CreateCategoryAsync(New SaveCategoryRequest() With {.Name = "RestoreDupCat"})
                Await catSvc.SoftDeleteCategoryAsync(dupCat.Id, dupCat.RowVersion)
                Dim archivedDupCat = (Await catSvc.GetCategoriesAsync(True)).Single(Function(c) c.Id = dupCat.Id)
                Await catSvc.CreateCategoryAsync(New SaveCategoryRequest() With {.Name = "RestoreDupCat"})
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() catSvc.RestoreCategoryAsync(archivedDupCat.Id, archivedDupCat.RowVersion))

                Dim dupProd = Await catSvc.CreateProductAsync(New SaveProductRequest() With {
                    .Name = "RestoreDupProd", .Sku = "RESTORE-DUP-1", .CategoryId = tempCat.Id, .Unit = "pack", .RetailPrice = 50D
                })
                Await catSvc.SoftDeleteProductAsync(dupProd.Id, dupProd.RowVersion)
                Dim archivedDupProd = (Await catSvc.GetProductsAsync(True)).Single(Function(p) p.Id = dupProd.Id)
                Await catSvc.CreateProductAsync(New SaveProductRequest() With {
                    .Name = "RestoreDupProd2", .Sku = "RESTORE-DUP-1", .CategoryId = tempCat.Id, .Unit = "pack", .RetailPrice = 50D
                })
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() catSvc.RestoreProductAsync(archivedDupProd.Id, archivedDupProd.RowVersion))

                ' Price edit with Manager override + threshold sync
                Dim prod1 = (Await catSvc.GetProductsAsync()).Single(Function(p) p.Id = 1)
                Await catSvc.SaveAlertConfigAsync(New SaveAlertConfigRequest() With {.ProductId = 1, .ExpiryAlertDays = 20, .IsAlertEnabled = True})
                Dim updated1 = Await catSvc.UpdateProductAsync(1, New SaveProductRequest() With {
                    .Name = prod1.Name, .Sku = prod1.Sku, .CategoryId = prod1.CategoryId,
                    .Unit = prod1.Unit, .RetailPrice = 1300D, .HasExpiry = prod1.HasExpiry,
                    .DefaultVatTreatment = prod1.DefaultVatTreatment, .MinimumThreshold = 12,
                    .IsActive = True, .PriceChangeReason = "CUJ price update", .AuthorizedBy = "manager"
                }, prod1.RowVersion)
                Assert.Equal(1300D, updated1.RetailPrice)
                Assert.Equal(12, (Await catSvc.GetAlertConfigAsync(1)).ProductMinimumThreshold)
                Assert.Single(Await catSvc.GetPriceHistoryAsync(1))

                ' ====================================================================
                ' CUJ 3 & 4: Closed-Period Gate, Targeted Shrinkage, Dual-Session Concurrency
                ' ====================================================================
                Dim expRows = Await expSvc.GetExpiryMonitorBatchesAsync(30)
                Dim expiredRow = expRows.Single(Function(r) r.ProductId = 6)

                ' Closed financial period rejects write-off and shrinkage
                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "UPDATE Acc_FinancialPeriods SET IsClosed = 1 WHERE PeriodType = 'Monthly' AND @now >= StartDate AND @now < EndDate;"
                        cmd.Parameters.AddWithValue("@now", utcNow)
                        Await cmd.ExecuteNonQueryAsync()
                    End Using
                End Using

                Await Assert.ThrowsAsync(Of InvalidOperationException)(
                    Function() expSvc.WriteOffExpiredBatchAsync(New WriteOffExpiredBatchRequest() With {
                        .ProductId = 6, .BatchId = expiredRow.BatchId, .ExpectedBatchRowVersion = expiredRow.RowVersion,
                        .Notes = "Closed period", .AuthorizedBy = "manager"
                    }))
                Await Assert.ThrowsAsync(Of InvalidOperationException)(
                    Function() shrSvc.RecordShrinkageAsync(New RecordShrinkageRequest() With {
                        .ProductId = 1, .QuantityLost = 1, .Reason = "Damage", .Notes = "Closed period", .AuthorizedBy = "manager"
                    }))

                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "UPDATE Acc_FinancialPeriods SET IsClosed = 0 WHERE PeriodType = 'Monthly';"
                        Await cmd.ExecuteNonQueryAsync()
                    End Using
                End Using

                ' Independent second session services for true dual-session Task.WhenAll concurrency races
                Dim invFactory2 As New DbConnectionFactory(invConn)
                Dim txRunner2 As New MySqlInventoryTransactionRunner(invFactory2)
                Dim catStore2 As New InventoryCatalogStore(invFactory2)
                Dim opsStore2 As New StockOperationsStore(invFactory2)
                Dim expSvc2 As New ExpiryTrackingService(txRunner2, catStore2, opsStore2)
                Dim shrSvc2 As New ShrinkageService(txRunner2, catStore2, opsStore2)
                Dim audSvc2 As New InventoryAuditService(txRunner2, catStore2, opsStore2)

                ' 1) Dual-session WriteOffExpiredBatchAsync race
                Dim writeOffOutcomes = Await Task.WhenAll(
                    TryRunAsync(Function() expSvc.WriteOffExpiredBatchAsync(New WriteOffExpiredBatchRequest() With {
                        .ProductId = 6, .BatchId = expiredRow.BatchId, .ExpectedBatchRowVersion = expiredRow.RowVersion,
                        .Notes = "Expired pesticide write-off A", .AuthorizedBy = "manager"
                    })),
                    TryRunAsync(Function() expSvc2.WriteOffExpiredBatchAsync(New WriteOffExpiredBatchRequest() With {
                        .ProductId = 6, .BatchId = expiredRow.BatchId, .ExpectedBatchRowVersion = expiredRow.RowVersion,
                        .Notes = "Expired pesticide write-off B", .AuthorizedBy = "manager"
                    })))
                Assert.Equal(1, writeOffOutcomes.Count(Function(o) o.Succeeded))
                Dim writeOffWin = writeOffOutcomes.Single(Function(o) o.Succeeded).Result
                Assert.Equal("Expiry", writeOffWin.Reason)
                Assert.Equal(3500.0000D, writeOffWin.TotalValue)
                Assert.IsType(Of ConcurrencyConflictException)(writeOffOutcomes.Single(Function(o) Not o.Succeeded).Exception)

                ' 2) Dual-session targeted RecordShrinkageAsync race (verifies superadmin AuthorizedBy persistence)
                Dim prod1Batches = Await shrSvc.GetSelectableBatchesAsync(1)
                Dim targetBatch1 = prod1Batches.First()
                Dim targetedOutcomes = Await Task.WhenAll(
                    TryRunAsync(Function() shrSvc.RecordShrinkageAsync(New RecordShrinkageRequest() With {
                        .ProductId = 1, .StockBatchId = targetBatch1.Id, .ExpectedBatchRowVersion = targetBatch1.RowVersion,
                        .QuantityLost = 2, .Reason = "Damage", .Notes = "Targeted A", .AuthorizedBy = "superadmin"
                    })),
                    TryRunAsync(Function() shrSvc2.RecordShrinkageAsync(New RecordShrinkageRequest() With {
                        .ProductId = 1, .StockBatchId = targetBatch1.Id, .ExpectedBatchRowVersion = targetBatch1.RowVersion,
                        .QuantityLost = 2, .Reason = "Damage", .Notes = "Targeted B", .AuthorizedBy = "superadmin"
                    })))
                Assert.Equal(1, targetedOutcomes.Count(Function(o) o.Succeeded))
                Dim targetedWin = targetedOutcomes.Single(Function(o) o.Succeeded).Result
                Assert.Equal(2000.0000D, targetedWin.TotalValue)
                Assert.Equal("superadmin", targetedWin.AuthorizedBy)
                Assert.IsType(Of ConcurrencyConflictException)(targetedOutcomes.Single(Function(o) Not o.Succeeded).Exception)

                ' 3) Dual-session PerformStockCountAsync race
                Dim prep1 = Await audSvc.GetAuditPreparationAsync(1)
                Assert.Equal(18, prep1.ExpectedQuantity)
                Dim auditOutcomes = Await Task.WhenAll(
                    TryRunAsync(Function() audSvc.PerformStockCountAsync(New StockCountSubmission() With {
                        .ProductId = 1, .ExpectedSystemQuantity = 18, .PhysicalCount = 16, .Notes = "Cycle count A"
                    })),
                    TryRunAsync(Function() audSvc2.PerformStockCountAsync(New StockCountSubmission() With {
                        .ProductId = 1, .ExpectedSystemQuantity = 18, .PhysicalCount = 16, .Notes = "Cycle count B"
                    })))
                Assert.Equal(1, auditOutcomes.Count(Function(o) o.Succeeded))
                Dim auditWin = auditOutcomes.Single(Function(o) o.Succeeded).Result
                Assert.Equal(-2, auditWin.Variance)
                Assert.IsType(Of ConcurrencyConflictException)(auditOutcomes.Single(Function(o) Not o.Succeeded).Exception)
                Dim persistedAudits = Await audSvc.GetAuditHistoryAsync(1)
                Assert.Contains(persistedAudits, Function(a) a.Id = auditWin.Id AndAlso a.GlCostAdjusted > 0D AndAlso a.GlCostAdjusted = auditWin.GlCostAdjusted)

                ' 4) Dual-session 2-batch serialized FIFO shrinkage contention
                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText =
                            "INSERT INTO Inv_StockBatches (ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, ExpiryDate, SourceApp, CreatedBy, CreatedAt) VALUES " &
                            "(2, 5, 5, 100.0000, 500.00, 500.00, @r1, NULL, 'VISTA.Procurement', 'p_clerk', @now), " &
                            "(2, 5, 5, 120.0000, 600.00, 600.00, @r2, NULL, 'VISTA.Procurement', 'p_clerk', @now);"
                        cmd.Parameters.AddWithValue("@r1", manilaTodayStartUtc.AddDays(-6))
                        cmd.Parameters.AddWithValue("@r2", manilaTodayStartUtc.AddDays(-3))
                        cmd.Parameters.AddWithValue("@now", utcNow)
                        Await cmd.ExecuteNonQueryAsync()
                    End Using
                End Using

                Dim fifoOutcomes = Await Task.WhenAll(
                    TryRunAsync(Function() shrSvc.RecordShrinkageAsync(New RecordShrinkageRequest() With {
                        .ProductId = 2, .QuantityLost = 6, .Reason = "Spoilage", .Notes = "FIFO A", .AuthorizedBy = "manager"
                    })),
                    TryRunAsync(Function() shrSvc2.RecordShrinkageAsync(New RecordShrinkageRequest() With {
                        .ProductId = 2, .QuantityLost = 6, .Reason = "Spoilage", .Notes = "FIFO B", .AuthorizedBy = "manager"
                    })))
                Assert.Equal(1, fifoOutcomes.Count(Function(o) o.Succeeded))
                Assert.Equal(620.0000D, fifoOutcomes.Single(Function(o) o.Succeeded).Result.TotalValue)
                Assert.IsType(Of InvalidOperationException)(fifoOutcomes.Single(Function(o) Not o.Succeeded).Exception)

                Using conn As New MySqlConnection(invConn)
                    Await conn.OpenAsync()
                    Using expCmd As MySqlCommand = conn.CreateCommand()
                        expCmd.CommandText = "SELECT COUNT(*) FROM Acc_ExpenseRecords WHERE Category = 'Shrinkage' AND SourceApp = 'VISTA.Inventory';"
                        Assert.Equal(3L, Convert.ToInt64(Await expCmd.ExecuteScalarAsync()))
                    End Using
                    Using audCmd As MySqlCommand = conn.CreateCommand()
                        audCmd.CommandText = "SELECT COUNT(*) FROM Inv_StockAuditRecords WHERE ProductId = 1;"
                        Assert.Equal(1L, Convert.ToInt64(Await audCmd.ExecuteScalarAsync()))
                    End Using
                    Using authCmd As MySqlCommand = conn.CreateCommand()
                        authCmd.CommandText = "SELECT AuthorizedBy FROM Inv_ShrinkageRecords WHERE Id = @id;"
                        authCmd.Parameters.AddWithValue("@id", targetedWin.Id)
                        Assert.Equal("superadmin", Convert.ToString(Await authCmd.ExecuteScalarAsync()))
                    End Using
                    Using glCmd As MySqlCommand = conn.CreateCommand()
                        glCmd.CommandText =
                            "SELECT e.SourceReference, COALESCE(SUM(l.Debit), 0) AS TotalDr, COALESCE(SUM(l.Credit), 0) AS TotalCr " &
                            "FROM Acc_JournalEntries e " &
                            "INNER JOIN Acc_JournalEntryLines l ON l.JournalEntryId = e.Id " &
                            "WHERE e.SourceApp = 'VISTA.Inventory' AND e.SourceReference IN (@shr1, @shr2, @aud1) " &
                            "GROUP BY e.Id, e.SourceReference;"
                        glCmd.Parameters.AddWithValue("@shr1", $"SHR-{writeOffWin.Id}")
                        glCmd.Parameters.AddWithValue("@shr2", $"SHR-{targetedWin.Id}")
                        glCmd.Parameters.AddWithValue("@aud1", $"AUD-{auditOutcomes.Single(Function(o) o.Succeeded).Result.Id}")
                        Dim verifiedCount As Integer = 0
                        Using r As MySqlDataReader = Await glCmd.ExecuteReaderAsync()
                            While Await r.ReadAsync()
                                Assert.Equal(r.GetDecimalSafe("TotalDr"), r.GetDecimalSafe("TotalCr"))
                                Assert.True(r.GetDecimalSafe("TotalDr") > 0D)
                                verifiedCount += 1
                            End While
                        End Using
                        Assert.Equal(3, verifiedCount)
                    End Using
                    Using lineCmd As MySqlCommand = conn.CreateCommand()
                        lineCmd.CommandText =
                            "SELECT e.SourceReference, l.AccountCode, l.Debit, l.Credit " &
                            "FROM Acc_JournalEntries e " &
                            "INNER JOIN Acc_JournalEntryLines l ON l.JournalEntryId = e.Id " &
                            "WHERE e.SourceApp = 'VISTA.Inventory' AND e.SourceReference IN (@shr1, @shr2, @aud1);"
                        lineCmd.Parameters.AddWithValue("@shr1", $"SHR-{writeOffWin.Id}")
                        lineCmd.Parameters.AddWithValue("@shr2", $"SHR-{targetedWin.Id}")
                        lineCmd.Parameters.AddWithValue("@aud1", $"AUD-{auditWin.Id}")
                        Dim glLines As New List(Of (Ref As String, Code As String, Dr As Decimal, Cr As Decimal))()
                        Using r As MySqlDataReader = Await lineCmd.ExecuteReaderAsync()
                            While Await r.ReadAsync()
                                glLines.Add((r.GetString("SourceReference"), r.GetString("AccountCode"), r.GetDecimalSafe("Debit"), r.GetDecimalSafe("Credit")))
                            End While
                        End Using
                        Assert.Contains(glLines, Function(x) x.Ref = $"SHR-{writeOffWin.Id}" AndAlso x.Code = "5020" AndAlso x.Dr = 3500.00D)
                        Assert.Contains(glLines, Function(x) x.Ref = $"SHR-{writeOffWin.Id}" AndAlso x.Code = "1200" AndAlso x.Cr = 3500.00D)
                        Assert.Contains(glLines, Function(x) x.Ref = $"SHR-{targetedWin.Id}" AndAlso x.Code = "5020" AndAlso x.Dr = 2000.00D)
                        Assert.Contains(glLines, Function(x) x.Ref = $"SHR-{targetedWin.Id}" AndAlso x.Code = "1200" AndAlso x.Cr = 2000.00D)
                        Assert.Contains(glLines, Function(x) x.Ref = $"AUD-{auditWin.Id}" AndAlso x.Code = "5030" AndAlso x.Dr = auditWin.GlCostAdjusted)
                        Assert.Contains(glLines, Function(x) x.Ref = $"AUD-{auditWin.Id}" AndAlso x.Code = "1200" AndAlso x.Cr = auditWin.GlCostAdjusted)
                    End Using
                    Using fifoRemCmd As MySqlCommand = conn.CreateCommand()
                        fifoRemCmd.CommandText = "SELECT QuantityRemaining, RemainingGlCost FROM Inv_StockBatches WHERE ProductId = 2 ORDER BY ReceiptDate ASC, Id ASC;"
                        Dim p2Batches As New List(Of (Qty As Integer, Gl As Decimal))()
                        Using r As MySqlDataReader = Await fifoRemCmd.ExecuteReaderAsync()
                            While Await r.ReadAsync()
                                p2Batches.Add((r.GetInt32Safe("QuantityRemaining"), r.GetDecimalSafe("RemainingGlCost")))
                            End While
                        End Using
                        Assert.Contains(p2Batches, Function(b) b.Qty = 0 AndAlso b.Gl = 0.00D)
                        Assert.Contains(p2Batches, Function(b) b.Qty = 4 AndAlso b.Gl = 480.00D)
                    End Using
                End Using

                Using adm As New MySqlConnection(adminConn)
                    Await adm.OpenAsync()
                    Using actCmd As MySqlCommand = adm.CreateCommand()
                        actCmd.CommandText = "SELECT COUNT(*) FROM Sys_ActivityLogs WHERE SourceApp = 'VISTA.Inventory' AND ActionType = 'SHRINKAGE_RECORDED';"
                        Assert.True(Convert.ToInt64(Await actCmd.ExecuteScalarAsync()) >= 3L)
                    End Using
                    Using audActCmd As MySqlCommand = adm.CreateCommand()
                        audActCmd.CommandText = "SELECT COUNT(*) FROM Sys_ActivityLogs WHERE SourceApp = 'VISTA.Inventory' AND ActionType = 'INVENTORY_AUDIT_POSTED';"
                        Assert.True(Convert.ToInt64(Await audActCmd.ExecuteScalarAsync()) >= 1L)
                    End Using
                End Using

                SignInClerk()
                Dim dashAfter = Await dashSvc.GetDashboardDataAsync()
                Assert.True(dashAfter.MonthlyShrinkageValue > 0D)
            Finally
                CleanupBaseline(adminConn)
            End Try
        End Function

        Private Shared Async Function TryRunAsync(Of T)(action As Func(Of Task(Of T))) As Task(Of (Succeeded As Boolean, Result As T, Exception As Exception))
            Try
                Dim res As T = Await action()
                Return (True, res, Nothing)
            Catch ex As Exception
                Return (False, Nothing, ex)
            End Try
        End Function
    End Class
End Namespace
