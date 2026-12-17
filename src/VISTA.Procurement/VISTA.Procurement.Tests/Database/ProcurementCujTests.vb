Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports MySqlConnector
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Repositories
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports Xunit

Namespace Database
    <Trait("Category", "CUJ")>
    <Collection("SessionContext")>
    Public Class ProcurementCujTests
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
            SessionContext.InitializeSession(4, "p_clerk", UserRole.ProcurementClerk, {
                PermissionCodes.PUR_VIEW,
                PermissionCodes.PUR_PO_DRAFT,
                PermissionCodes.PUR_GOODS_RECEIVE,
                PermissionCodes.PUR_REORDER_GENERATE
            })
        End Sub

        Private Shared Sub SignInManager()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
        End Sub

        Private Shared Sub SignInOwner()
            SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.PUR_VIEW})
        End Sub

        Private Shared Sub CleanupBaseline(adminConnStr As String)
            Using conn As New MySqlConnection(adminConnStr)
                conn.Open()
                Using fkOff As MySqlCommand = conn.CreateCommand()
                    fkOff.CommandText = "SET FOREIGN_KEY_CHECKS = 0;"
                    fkOff.ExecuteNonQuery()
                End Using
                Try
                    For Each sql As String In {"TRUNCATE TABLE Pur_VendorReturnLines;", "TRUNCATE TABLE Pur_VendorReturns;"}
                        Using cmd As MySqlCommand = conn.CreateCommand()
                            cmd.CommandText = sql
                            cmd.ExecuteNonQuery()
                        End Using
                    Next
                Finally
                    Using fkOn As MySqlCommand = conn.CreateCommand()
                        fkOn.CommandText = "SET FOREIGN_KEY_CHECKS = 1;"
                        fkOn.ExecuteNonQuery()
                    End Using
                End Try
                Dim stmts As String() = {
                    "DELETE FROM Pur_RestockRequests;",
                    "DELETE FROM Pur_PriceChangeAlerts;",
                    "DELETE FROM Pur_GoodsReceiptLines;",
                    "DELETE FROM Pur_GoodsReceipts;",
                    "DELETE FROM Pur_AccountsPayablePayments;",
                    "DELETE FROM Pur_AccountsPayable;",
                    "DELETE FROM Pur_PurchaseOrderLines;",
                    "DELETE FROM Pur_PurchaseOrders;",
                    "DELETE FROM Pur_ReorderSuggestions;",
                    "DELETE FROM Pur_ReorderConfigs;",
                    "DELETE FROM Pur_VendorProducts;",
                    "DELETE FROM Inv_ProductPriceHistory;",
                    "DELETE FROM Inv_StockMovements;",
                    "DELETE FROM Inv_StockBatches;",
                    "DELETE FROM Acc_VatReturns WHERE Year >= 2026;",
                    "DELETE FROM Pur_Vendors WHERE Id > 3;",
                    "UPDATE Pur_Vendors SET IsDeleted = 0, DeletedBy = NULL, DeletedAt = NULL, ModifiedBy = NULL, ModifiedAt = NULL, RowVersion = 1 WHERE Id IN (1, 2, 3);",
                    "DELETE FROM Pur_OrderSequences WHERE SeqKey NOT IN ('PO-2026', 'GR-2026', 'PO-2027', 'GR-2027');",
                    "UPDATE Pur_OrderSequences SET NextValue = 1, ModifiedBy = NULL, ModifiedAt = NULL, RowVersion = 1 WHERE SeqKey IN ('PO-2026', 'GR-2026', 'PO-2027', 'GR-2027');",
                    "UPDATE Pos_VatConfiguration SET IsVatRegistered = 0, VatRate = 0.1200, ModifiedBy = NULL, ModifiedAt = NULL, RowVersion = 1 WHERE Id = 1;",
                    "UPDATE Inv_Products SET RetailPrice = 1250.0000, ModifiedBy = NULL, ModifiedAt = NULL, RowVersion = 1 WHERE Id = 1;",
                    "UPDATE Acc_FinancialPeriods SET IsClosed = 0, ModifiedBy = NULL, ModifiedAt = NULL WHERE PeriodType = 'Monthly';"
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
        Public Async Function Cuj1To4_EndToEndPurchasingFlowsAgainstVistaTest_PassAndRestoreBaseline() As Task
            Dim purConn As String = RequireConn("VISTA_TEST_CONN_PUR")
            Dim adminConn As String = RequireConn("VISTA_TEST_CONN_ADMIN")

            Dim purFactory As New DbConnectionFactory(purConn)
            Dim txRunner As New MySqlPurchasingTransactionRunner(purFactory)
            Dim catalogStore As New VendorCatalogStore(purFactory)
            Dim intakeStore As New PurchaseOrderIntakeStore(purFactory)
            Dim reorderStore As New ReorderStore(purFactory)

            Dim vendorSvc As New VendorService(txRunner, catalogStore)
            Dim vpSvc As New VendorProductService(txRunner, catalogStore)
            Dim poSvc As New PurchaseOrderService(txRunner, intakeStore, catalogStore)
            Dim grSvc As New GoodsReceivingService(txRunner, intakeStore, catalogStore)
            Dim apSvc As New AccountsPayableService(txRunner, intakeStore)
            Dim reorderSvc As New ReorderService(txRunner, reorderStore, catalogStore, intakeStore)

            CleanupBaseline(adminConn)

            Try
                ' ====================================================================
                ' CUJ 1: PO Creation, RowVersion Concurrency Conflict, Refresh & Submit
                ' ====================================================================
                SignInClerk()
                Dim manilaToday As Date = ManilaBusinessClock.TodayManila()
                Dim draft As PurchaseOrder = Await poSvc.CreateDraftAsync(New SavePurchaseOrderRequest() With {
                    .VendorId = 1,
                    .ExpectedDeliveryDate = manilaToday.AddDays(5),
                    .Lines = {New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 10, .UnitCost = 1050.00D}}
                })
                Assert.Equal("PO-2026-0001", draft.OrderNumber)
                Assert.Equal(1UL, draft.RowVersion)

                ' Second session (manager) edits draft -> RowVersion 1 -> 2
                SignInManager()
                Dim mgrUpdated As PurchaseOrder = Await poSvc.UpdateDraftAsync(New SavePurchaseOrderRequest() With {
                    .PurchaseOrderId = draft.Id,
                    .VendorId = 1,
                    .ExpectedDeliveryDate = manilaToday.AddDays(5),
                    .Notes = "Manager updated notes",
                    .ExpectedRowVersion = draft.RowVersion,
                    .Lines = {New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 10, .UnitCost = 1050.00D}}
                })
                Assert.Equal(2UL, mgrUpdated.RowVersion)

                ' Clerk attempts stale save with RowVersion = 1 -> ConcurrencyConflictException
                SignInClerk()
                Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() poSvc.UpdateDraftAsync(New SavePurchaseOrderRequest() With {
                    .PurchaseOrderId = draft.Id,
                    .VendorId = 1,
                    .ExpectedDeliveryDate = manilaToday.AddDays(6),
                    .ExpectedRowVersion = draft.RowVersion,
                    .Lines = {New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 10, .UnitCost = 1050.00D}}
                }))

                Dim refreshed As PurchaseOrder = Await poSvc.GetByIdAsync(draft.Id)
                Assert.Equal(2UL, refreshed.RowVersion)
                Dim submitted1 As PurchaseOrder = Await poSvc.SubmitAsync(refreshed.Id, refreshed.RowVersion)
                Assert.Equal(PurchaseOrderStatus.Submitted, submitted1.Status)
                Assert.Equal(3UL, submitted1.RowVersion)

                ' ====================================================================
                ' CUJ 2: VAT-Aware Intake, 20% Ex-VAT Markup, Discrepancy, Race & Guards
                ' ====================================================================
                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText =
                            "UPDATE Pos_VatConfiguration SET IsVatRegistered = 1, VatRate = 0.1200 WHERE Id = 1; " &
                            "UPDATE Inv_Products SET RetailPrice = 1100.0000 WHERE Id = 1; " &
                            "INSERT INTO Pur_VendorProducts (VendorId, ProductId, ProductName, LastUnitCost, Notes, IsDeleted, DeletedBy, DeletedAt, CreatedBy, CreatedAt, RowVersion) " &
                            "VALUES (1, 1, 'Complete Fertilizer 14-14-14', 990.0000, 'Archived history', 1, 'manager', UTC_TIMESTAMP(6), 'manager', UTC_TIMESTAMP(6), 1);"
                        Await cmd.ExecuteNonQueryAsync()
                    End Using
                End Using

                SignInClerk()
                Dim po2 As PurchaseOrder = Await poSvc.CreateDraftAsync(New SavePurchaseOrderRequest() With {
                    .VendorId = 1,
                    .ExpectedDeliveryDate = manilaToday.AddDays(3),
                    .Lines = {
                        New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 10, .UnitCost = 1050.00D},
                        New CreatePOLineDto() With {.ProductId = 11, .QuantityOrdered = 10, .UnitCost = 1000.00D}
                    }
                })
                po2 = Await poSvc.SubmitAsync(po2.Id, po2.RowVersion)

                Dim receiveLines As ReceiveGoodsLineDto() = {
                    New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po2.Lines(0).Id, .QuantityReceived = 10, .UnitCost = 1120.00D, .VatClassification = VatTreatment.Vatable},
                    New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po2.Lines(1).Id, .QuantityReceived = 8, .UnitCost = 1000.00D, .ExpiryDate = New DateTime(2027, 6, 30), .DiscrepancyNotes = "2 kg torn sacks rejected at dock", .VatClassification = VatTreatment.Exempt}
                }

                ' Concurrent dual-session ReceiveGoodsAsync: exactly 1 succeeds, 1 throws ConcurrencyConflictException
                Dim t1 As Task(Of GoodsReceipt) = Task.Run(Function() grSvc.ReceiveGoodsAsync(po2.Id, po2.RowVersion, receiveLines, "Dock intake"))
                Dim t2 As Task(Of GoodsReceipt) = Task.Run(Function() grSvc.ReceiveGoodsAsync(po2.Id, po2.RowVersion, receiveLines, "Concurrent intake"))

                Dim succeededCount As Integer = 0
                Dim conflictCount As Integer = 0
                For Each t As Task(Of GoodsReceipt) In {t1, t2}
                    Try
                        Dim gr As GoodsReceipt = Await t
                        succeededCount += 1
                        Assert.Equal("GR-2026-0001", gr.ReceiptNumber)
                        Assert.Equal("p_clerk", gr.ReceivedBy)
                    Catch ex As ConcurrencyConflictException
                        conflictCount += 1
                    End Try
                Next
                Assert.Equal(1, succeededCount)
                Assert.Equal(1, conflictCount)

                ' Verify DB state: RetailPrice = 1344.0000, ExpiryDate = 2027-06-29 16:00:00 UTC, 1 AP row, active-only catalog upsert, price alert
                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "SELECT RetailPrice FROM Inv_Products WHERE Id = 1;"
                        Assert.Equal(1344.0000D, Convert.ToDecimal(Await cmd.ExecuteScalarAsync()))
                    End Using
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "SELECT ExpiryDate FROM Inv_StockBatches WHERE SourcePurchaseOrderId = @poId AND ProductId = 11;"
                        cmd.Parameters.AddWithValue("@poId", po2.Id)
                        Using r As MySqlDataReader = Await cmd.ExecuteReaderAsync()
                            Assert.True(Await r.ReadAsync())
                            Assert.Equal(New DateTime(2027, 6, 29, 16, 0, 0, DateTimeKind.Utc), r.GetUtcDateTime("ExpiryDate"))
                        End Using
                    End Using
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "SELECT COUNT(*) FROM Pur_AccountsPayable WHERE PurchaseOrderId = @poId;"
                        cmd.Parameters.AddWithValue("@poId", po2.Id)
                        Assert.Equal(1L, Convert.ToInt64(Await cmd.ExecuteScalarAsync()))
                    End Using
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "SELECT COUNT(*) FROM Pur_VendorProducts WHERE VendorId = 1 AND ProductId = 1;"
                        Assert.Equal(2L, Convert.ToInt64(Await cmd.ExecuteScalarAsync()))
                    End Using
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "SELECT Notes, ModifiedBy, ModifiedAt, RowVersion FROM Pur_VendorProducts WHERE ActiveVendorId = 1 AND ActiveProductId = 1;"
                        Using r As MySqlDataReader = Await cmd.ExecuteReaderAsync()
                            Assert.True(Await r.ReadAsync())
                            Assert.Null(r.GetNullableString("Notes"))
                            Assert.Null(r.GetNullableString("ModifiedBy"))
                            Assert.Equal(1UL, r.GetUInt64Safe("RowVersion"))
                        End Using
                    End Using
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "SELECT COUNT(*) FROM Acc_ExpenseRecords;"
                        Assert.Equal(0L, Convert.ToInt64(Await cmd.ExecuteScalarAsync()))
                    End Using
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "SELECT COUNT(*) FROM Sys_ActivityLogs WHERE SourceApp = 'VISTA.Procurement' AND ActionType = 'PO_SUBMITTED' AND EntityId = @poId;"
                        cmd.Parameters.AddWithValue("@poId", po2.Id.ToString())
                        Assert.Equal(1L, Convert.ToInt64(Await cmd.ExecuteScalarAsync()))
                    End Using
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "SELECT COUNT(*) FROM Sys_ActivityLogs WHERE SourceApp = 'VISTA.Procurement' AND ActionType = 'PO_RECEIVED';"
                        Assert.True(Convert.ToInt64(Await cmd.ExecuteScalarAsync()) >= 1L)
                    End Using
                End Using

                ' Second intake on (1, 1) triggers ON DUPLICATE KEY UPDATE -> ModifiedBy/ModifiedAt non-null & RowVersion = 2
                Dim po2b As PurchaseOrder = Await poSvc.CreateDraftAsync(New SavePurchaseOrderRequest() With {
                    .VendorId = 1,
                    .ExpectedDeliveryDate = manilaToday.AddDays(3),
                    .Lines = {New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 2, .UnitCost = 1130.00D}}
                })
                po2b = Await poSvc.SubmitAsync(po2b.Id, po2b.RowVersion)
                Await grSvc.ReceiveGoodsAsync(po2b.Id, po2b.RowVersion, {
                    New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po2b.Lines(0).Id, .QuantityReceived = 2, .UnitCost = 1130.00D, .VatClassification = VatTreatment.Vatable}
                })
                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "SELECT ModifiedBy, ModifiedAt, RowVersion FROM Pur_VendorProducts WHERE ActiveVendorId = 1 AND ActiveProductId = 1;"
                        Using r As MySqlDataReader = Await cmd.ExecuteReaderAsync()
                            Assert.True(Await r.ReadAsync())
                            Assert.Equal("p_clerk", r.GetNullableString("ModifiedBy"))
                            Assert.True(r.GetNullableUtcDateTime("ModifiedAt").HasValue)
                            Assert.Equal(2UL, r.GetUInt64Safe("RowVersion"))
                        End Using
                    End Using
                End Using

                ' Closed Acc_FinancialPeriods & Filed Acc_VatReturns reject ReceiveGoodsAsync
                Dim poGuard As PurchaseOrder = Await poSvc.CreateDraftAsync(New SavePurchaseOrderRequest() With {
                    .VendorId = 1,
                    .ExpectedDeliveryDate = manilaToday.AddDays(3),
                    .Lines = {New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 1, .UnitCost = 1100.00D}}
                })
                poGuard = Await poSvc.SubmitAsync(poGuard.Id, poGuard.RowVersion)
                Dim guardLines As ReceiveGoodsLineDto() = {
                    New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = poGuard.Lines(0).Id, .QuantityReceived = 1, .UnitCost = 1100.00D, .VatClassification = VatTreatment.Vatable}
                }
                Dim manilaNow As DateTime = ManilaBusinessClock.ToManila(ManilaBusinessClock.UtcNow())
                Dim monthBounds = ManilaBusinessClock.GetMonthBoundsUtc(manilaNow.Year, manilaNow.Month)
                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "UPDATE Acc_FinancialPeriods SET IsClosed = 1 WHERE PeriodType = 'Monthly' AND StartDate = @start;"
                        cmd.Parameters.AddWithValue("@start", monthBounds.StartUtc)
                        Await cmd.ExecuteNonQueryAsync()
                    End Using
                End Using
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() grSvc.ReceiveGoodsAsync(poGuard.Id, poGuard.RowVersion, guardLines))

                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText =
                            "UPDATE Acc_FinancialPeriods SET IsClosed = 0 WHERE PeriodType = 'Monthly' AND StartDate = @start; " &
                            "INSERT INTO Acc_VatReturns (Year, Period, PeriodType, FormType, AmendmentNumber, TotalVatableSales, TotalVatExemptSales, TotalZeroRatedSales, TotalOutputVat, TotalVatablePurchases, TotalInputVat, VatPayable, FilingStatus, GeneratedAt, CreatedBy, CreatedAt) " &
                            "VALUES (@yr, @mo, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, UTC_TIMESTAMP(6), 'accountant', UTC_TIMESTAMP(6));"
                        cmd.Parameters.AddWithValue("@start", monthBounds.StartUtc)
                        cmd.Parameters.AddWithValue("@yr", manilaNow.Year)
                        cmd.Parameters.AddWithValue("@mo", manilaNow.Month)
                        Await cmd.ExecuteNonQueryAsync()
                    End Using
                End Using
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() grSvc.ReceiveGoodsAsync(poGuard.Id, poGuard.RowVersion, guardLines))
                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "DELETE FROM Acc_VatReturns WHERE Year >= 2026;"
                        Await cmd.ExecuteNonQueryAsync()
                    End Using
                End Using

                ' ====================================================================
                ' CUJ 3: Net-30 Verify/Close, AP Payment, Vendor Delete Guards & Restore, 2028+ Rollover
                ' ====================================================================
                SignInOwner()
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() apSvc.RecordPaymentAsync(1, 100D, Nothing, 1UL))

                SignInManager()
                Dim po2Received As PurchaseOrder = Await poSvc.GetByIdAsync(po2.Id)
                Dim po2Verified As PurchaseOrder = Await poSvc.VerifyAsync(po2Received.Id, po2Received.RowVersion)
                Dim po2Closed As PurchaseOrder = Await poSvc.CloseAsync(po2Verified.Id, po2Verified.RowVersion)
                Assert.Equal(PurchaseOrderStatus.Closed, po2Closed.Status)

                ' Pay AP after PO closed (Net-30) with Cash + BankTransfer and verify GL + Aging
                Dim aps = Await apSvc.GetEntriesAsync(AccountsPayableFilter.Outstanding, 1)
                Dim targetAp = aps.Single(Function(x) x.PurchaseOrderId = po2.Id)
                Dim ap1 = Await apSvc.RecordPaymentAsync(targetAp.Id, 10000.00D, "Partial Cash", targetAp.RowVersion, PaymentMethod.Cash, "OR-PUR-01")
                Assert.False(ap1.IsPaid)
                Dim ap2 = Await apSvc.RecordPaymentAsync(ap1.Id, 9200.00D, "Final Bank", ap1.RowVersion, PaymentMethod.BankTransfer, "CHK-8841")
                Assert.True(ap2.IsPaid)
                Assert.Equal(0.0000D, ap2.Balance)

                Dim payHistory = Await apSvc.GetPaymentHistoryAsync(targetAp.Id)
                Assert.Equal(2, payHistory.Count)
                Assert.Contains(payHistory, Function(p) p.PaymentMethod = PaymentMethod.Cash AndAlso p.AmountPaid = 10000.00D)
                Assert.Contains(payHistory, Function(p) p.PaymentMethod = PaymentMethod.BankTransfer AndAlso p.AmountPaid = 9200.00D AndAlso p.ReferenceNumber = "CHK-8841")

                ' Verify live GL entries for Goods Receipt and AP Payments
                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using glCmd As MySqlCommand = conn.CreateCommand()
                        glCmd.CommandText =
                            "SELECT e.SourceReference, COALESCE(SUM(l.Debit), 0) AS TotalDr, COALESCE(SUM(l.Credit), 0) AS TotalCr " &
                            "FROM Acc_JournalEntries e " &
                            "INNER JOIN Acc_JournalEntryLines l ON l.JournalEntryId = e.Id " &
                            "WHERE e.SourceApp = 'VISTA.Procurement' AND e.SourceReference IN (@grRef, @apRef1, @apRef2) " &
                            "GROUP BY e.Id, e.SourceReference;"
                        glCmd.Parameters.AddWithValue("@grRef", targetAp.InvoiceNumber)
                        glCmd.Parameters.AddWithValue("@apRef1", $"AP-PAY-{payHistory.Single(Function(p) p.AmountPaid = 10000.00D).Id}")
                        glCmd.Parameters.AddWithValue("@apRef2", $"AP-PAY-{payHistory.Single(Function(p) p.AmountPaid = 9200.00D).Id}")
                        Dim verifiedRefs As Integer = 0
                        Using r As MySqlDataReader = Await glCmd.ExecuteReaderAsync()
                            While Await r.ReadAsync()
                                Assert.Equal(r.GetDecimalSafe("TotalDr"), r.GetDecimalSafe("TotalCr"))
                                Assert.True(r.GetDecimalSafe("TotalDr") > 0D)
                                verifiedRefs += 1
                            End While
                        End Using
                        Assert.Equal(3, verifiedRefs)
                    End Using

                    Using lineCmd As MySqlCommand = conn.CreateCommand()
                        lineCmd.CommandText =
                            "SELECT e.SourceReference, l.AccountCode, l.Debit, l.Credit " &
                            "FROM Acc_JournalEntries e " &
                            "INNER JOIN Acc_JournalEntryLines l ON l.JournalEntryId = e.Id " &
                            "WHERE e.SourceApp = 'VISTA.Procurement' AND e.SourceReference IN (@grRef, @apRef1, @apRef2);"
                        lineCmd.Parameters.AddWithValue("@grRef", targetAp.InvoiceNumber)
                        lineCmd.Parameters.AddWithValue("@apRef1", $"AP-PAY-{payHistory.Single(Function(p) p.AmountPaid = 10000.00D).Id}")
                        lineCmd.Parameters.AddWithValue("@apRef2", $"AP-PAY-{payHistory.Single(Function(p) p.AmountPaid = 9200.00D).Id}")
                        Dim glLines As New List(Of (Ref As String, Code As String, Dr As Decimal, Cr As Decimal))()
                        Using r As MySqlDataReader = Await lineCmd.ExecuteReaderAsync()
                            While Await r.ReadAsync()
                                glLines.Add((r.GetString("SourceReference"), r.GetString("AccountCode"), r.GetDecimalSafe("Debit"), r.GetDecimalSafe("Credit")))
                            End While
                        End Using
                        Dim apRef1 As String = $"AP-PAY-{payHistory.Single(Function(p) p.AmountPaid = 10000.00D).Id}"
                        Dim apRef2 As String = $"AP-PAY-{payHistory.Single(Function(p) p.AmountPaid = 9200.00D).Id}"
                        Assert.Contains(glLines, Function(x) x.Ref = targetAp.InvoiceNumber AndAlso x.Code = "1200" AndAlso x.Dr = 18000.00D)
                        Assert.Contains(glLines, Function(x) x.Ref = targetAp.InvoiceNumber AndAlso x.Code = "1150" AndAlso x.Dr = 1200.00D)
                        Assert.Contains(glLines, Function(x) x.Ref = targetAp.InvoiceNumber AndAlso x.Code = "2010" AndAlso x.Cr = 19200.00D)
                        Assert.Contains(glLines, Function(x) x.Ref = apRef1 AndAlso x.Code = "2010" AndAlso x.Dr = 10000.00D)
                        Assert.Contains(glLines, Function(x) x.Ref = apRef1 AndAlso x.Code = "1010" AndAlso x.Cr = 10000.00D)
                        Assert.Contains(glLines, Function(x) x.Ref = apRef2 AndAlso x.Code = "2010" AndAlso x.Dr = 9200.00D)
                        Assert.Contains(glLines, Function(x) x.Ref = apRef2 AndAlso x.Code = "1020" AndAlso x.Cr = 9200.00D)
                    End Using

                    Using batchCmd As MySqlCommand = conn.CreateCommand()
                        batchCmd.CommandText = "SELECT SUM(InitialGlCost) AS SumInit, SUM(RemainingGlCost) AS SumRem FROM Inv_StockBatches WHERE SourcePurchaseOrderId = @poId;"
                        batchCmd.Parameters.AddWithValue("@poId", po2.Id)
                        Using r As MySqlDataReader = Await batchCmd.ExecuteReaderAsync()
                            Assert.True(Await r.ReadAsync())
                            Assert.True(r.GetDecimalSafe("SumInit") > 0D)
                            Assert.Equal(r.GetDecimalSafe("SumInit"), r.GetDecimalSafe("SumRem"))
                        End Using
                    End Using
                End Using

                Dim agingSummary = Await apSvc.GetAgingSummaryAsync()
                Assert.True(agingSummary.TotalOutstanding >= 0D)

                ' Vendor 1 still has open submitted PO1 -> DeleteAsync blocked
                Dim v1 = Await vendorSvc.GetByIdAsync(1)
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() vendorSvc.DeleteAsync(1, v1.RowVersion))

                ' Soft-delete "Old Mill", create new "Old Mill", and restore archived vendor
                Dim oldMill = Await vendorSvc.CreateAsync(New SaveVendorRequest() With {
                    .Name = "Old Mill", .ContactPerson = "Jose", .Phone = "09170001111", .Address = "Bukidnon", .DefaultLeadTimeDays = 4
                })
                Await vendorSvc.DeleteAsync(oldMill.Id, oldMill.RowVersion)
                Dim newOldMill = Await vendorSvc.CreateAsync(New SaveVendorRequest() With {
                    .Name = "Old Mill", .ContactPerson = "Maria", .Phone = "09170002222", .Address = "CDO", .DefaultLeadTimeDays = 3
                })
                Assert.True(newOldMill.Id > oldMill.Id)

                Dim restorable = Await vendorSvc.CreateAsync(New SaveVendorRequest() With {
                    .Name = "Restore Test Vendor", .ContactPerson = "Ana", .Phone = "09170003333", .Address = "Iligan", .DefaultLeadTimeDays = 2
                })
                Await vendorSvc.DeleteAsync(restorable.Id, restorable.RowVersion)
                Dim restoredVendor = Await vendorSvc.RestoreVendorAsync(restorable.Id, restorable.RowVersion + 1UL)
                Assert.False(restoredVendor.IsDeleted)

                Dim catEntry = Await vpSvc.AddCatalogEntryAsync(3, 16, 1150.00D, "Initial")
                Await vpSvc.RemoveCatalogEntryAsync(catEntry.Id, catEntry.RowVersion)
                Dim restoredCat = Await vpSvc.RestoreCatalogEntryAsync(catEntry.Id, catEntry.RowVersion + 1UL)
                Assert.False(restoredCat.IsDeleted)

                ' 2028+ Sequence rollover
                ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2028, 3, 15, 4, 0, 0, DateTimeKind.Utc))
                Dim po2028 = Await poSvc.CreateDraftAsync(New SavePurchaseOrderRequest() With {
                    .VendorId = 2,
                    .Lines = {New CreatePOLineDto() With {.ProductId = 11, .QuantityOrdered = 5, .UnitCost = 1000D}}
                })
                Assert.Equal("PO-2028-0001", po2028.OrderNumber)
                ManilaBusinessClock.ResetClock()

                ' ====================================================================
                ' CUJ 4: Reorder Engine Generation, Precedence & Draft PO Conversion
                ' ====================================================================
                Await vpSvc.AddCatalogEntryAsync(2, 1, 950.00D, "Cheaper")
                Await reorderSvc.SaveConfigAsync(New SaveReorderConfigRequest() With {
                    .ProductId = 1, .PreferredVendorId = 1, .MinimumThreshold = 20, .DefaultOrderQuantity = 50,
                    .LeadTimeDays = 5, .IsSeasonalItem = True, .SeasonalMultiplier = 1.50D, .IsActive = True
                }, Nothing)
                Await reorderSvc.SaveConfigAsync(New SaveReorderConfigRequest() With {
                    .ProductId = 11, .PreferredVendorId = Nothing, .MinimumThreshold = 5, .DefaultOrderQuantity = 10,
                    .LeadTimeDays = 3, .IsSeasonalItem = False, .SeasonalMultiplier = 1.00D, .IsActive = False
                }, Nothing)

                ' Seed a zero-cost catalog entry (ProductId 2) & a dismissed suggestion (ProductId 3)
                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText =
                            "INSERT INTO Pur_VendorProducts (VendorId, ProductId, ProductName, LastUnitCost, IsDeleted, CreatedBy, CreatedAt, RowVersion) " &
                            "VALUES (1, 2, 'Urea 46-0-0', 0.0000, 0, 'manager', UTC_TIMESTAMP(6), 1), " &
                            "       (1, 3, 'Ammonium Sulfate', 850.0000, 0, 'manager', UTC_TIMESTAMP(6), 1); " &
                            "INSERT INTO Pur_ReorderSuggestions (ProductId, ProductName, CurrentStock, ReorderPoint, SuggestedQuantity, PreferredVendorId, PreferredVendorName, EstimatedLeadTimeDays, IsSeasonalAdjusted, Status, CreatedBy, CreatedAt) " &
                            "VALUES (3, 'Ammonium Sulfate', 0, 10, 10, 1, 'AgriChem Supplies', 5, 0, 'Dismissed', 'manager', UTC_TIMESTAMP(6));"
                        Await cmd.ExecuteNonQueryAsync()
                    End Using
                End Using

                SignInClerk()
                Dim generated = Await reorderSvc.GenerateSuggestionsAsync()
                Assert.Contains(generated, Function(s) s.ProductId = 1 AndAlso s.PreferredVendorId.HasValue AndAlso s.PreferredVendorId.Value = 1 AndAlso s.SuggestedQuantity = 50)
                Assert.DoesNotContain(generated, Function(s) s.ProductId = 11)
                Assert.DoesNotContain(generated, Function(s) s.ProductId = 2)
                Assert.DoesNotContain(generated, Function(s) s.ProductId = 3)

                SignInManager()
                Dim fertSuggestion = generated.First(Function(s) s.ProductId = 1)
                Dim convertedPo = Await reorderSvc.AcceptSuggestionAsync(fertSuggestion.Id)
                Assert.Equal(PurchaseOrderStatus.Draft, convertedPo.Status)
                Assert.NotNull(convertedPo.ExpectedDeliveryDate)
                Assert.Single(convertedPo.Lines)
                Assert.Equal(50, convertedPo.Lines(0).QuantityOrdered)
            Finally
                CleanupBaseline(adminConn)
            End Try
        End Function

        <Fact>
        Public Async Function Cuj4_ClosedLoop_RestockRequest_LiveBell_ConvertToDraftPo_ReceiveWithRefs_AndRtvTriggers() As Task
            Dim adminConn As String = RequireConn("VISTA_TEST_CONN_ADMIN")
            Dim purConn As String = RequireConn("VISTA_TEST_CONN_PUR")
            CleanupBaseline(adminConn)

            Try
                Dim factory As New DbConnectionFactory(purConn)
                Dim txRunner As New MySqlPurchasingTransactionRunner(factory)
                Dim catalogStore As New VendorCatalogStore(factory)
                Dim intakeStore As New PurchaseOrderIntakeStore(factory)
                Dim reorderStore As New ReorderStore(factory)
                Dim returnStore As New VendorReturnStore(factory)

                Dim vendorSvc As New VendorService(txRunner, catalogStore)
                Dim poSvc As New PurchaseOrderService(txRunner, intakeStore, catalogStore)
                Dim grSvc As New GoodsReceivingService(txRunner, intakeStore, catalogStore)
                Dim apSvc As New AccountsPayableService(txRunner, intakeStore)
                Dim reorderSvc As New ReorderService(txRunner, reorderStore, catalogStore, intakeStore)
                Dim rtvSvc As New VendorReturnService(txRunner, intakeStore, returnStore)
                Dim bellSvc As New ProcurementNotificationQueryService(apSvc, grSvc, reorderSvc, poSvc)

                Dim reqId As Integer
                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText =
                            "UPDATE Pos_VatConfiguration SET IsVatRegistered = 1, VatRate = 0.1200, RowVersion = RowVersion + 1 WHERE Id = 1; " &
                            "UPDATE Pur_Vendors SET PaymentTermsDays = 15, TaxIdNumber = '123-456-789-000', RowVersion = RowVersion + 1 WHERE Id = 1; " &
                            "INSERT INTO Pur_RestockRequests (ProductId, ProductName, RequestedQuantity, CurrentStockSnapshot, AvgDailySalesSnapshot, EstimatedDaysToStockout, Urgency, Reason, Status, RequestedBy, RequestedAt, RowVersion) " &
                            "VALUES (1, 'Complete Fertilizer', 10, 0, 2.00, 0.0, 'Critical', 'CUJ restock signal', 'Open', 'inv_clerk', UTC_TIMESTAMP(6), 1); " &
                            "SELECT LAST_INSERT_ID();"
                        reqId = Convert.ToInt32(Await cmd.ExecuteScalarAsync())
                    End Using
                End Using

                SignInClerk()
                Dim bellItems = Await bellSvc.GetNotificationsAsync()
                Assert.Contains(bellItems, Function(i) i.Title.Contains("Open Inventory Restock Requests (1)"))
                Assert.Empty(Await reorderSvc.GetSuggestionsAsync())

                SignInManager()
                Dim draftPo = Await reorderSvc.ConvertToDraftPoAsync(New ConvertReorderToPoRequest() With {
                    .VendorId = 1,
                    .ExpectedDeliveryDate = ManilaBusinessClock.TodayManila().AddDays(4),
                    .Notes = "CUJ consolidated PO",
                    .Lines = New List(Of ConvertReorderToPoLineDto) From {
                        New ConvertReorderToPoLineDto() With {.ProductId = 1, .QuantityOrdered = 10, .UnitCost = 1120.00D, .RestockRequestId = reqId}
                    }
                })
                Assert.Equal(PurchaseOrderStatus.Draft, draftPo.Status)

                Dim resolvedReq = (Await reorderSvc.GetRestockRequestsAsync()).First(Function(r) r.Id = reqId)
                Assert.Equal("ConvertedToPO", resolvedReq.Status)
                Assert.Equal(draftPo.Id, resolvedReq.ConvertedToPOId)

                Dim submittedPo = Await poSvc.SubmitAsync(draftPo.Id, draftPo.RowVersion)
                Dim receipt = Await grSvc.ReceiveGoodsAsync(
                    submittedPo.Id,
                    submittedPo.RowVersion,
                    New List(Of ReceiveGoodsLineDto) From {
                        New ReceiveGoodsLineDto() With {
                            .PurchaseOrderLineId = submittedPo.Lines(0).Id,
                            .QuantityReceived = 10,
                            .UnitCost = 1120.00D,
                            .VatClassification = VatTreatment.Vatable
                        }
                    },
                    "CUJ intake",
                    CancellationToken.None,
                    "SI-CUJ-100",
                    "DR-CUJ-200")
                Assert.Equal("SI-CUJ-100", receipt.SupplierInvoiceNumber)
                Assert.Equal("DR-CUJ-200", receipt.SupplierDeliveryReceiptNumber)

                Dim apEntries = Await apSvc.GetEntriesAsync(AccountsPayableFilter.Outstanding, 1)
                Dim ap = Assert.Single(apEntries, Function(a) a.PurchaseOrderId = submittedPo.Id)
                Assert.Equal(ap.InvoiceDate.AddDays(15), ap.DueDate)

                Dim returnable = Await rtvSvc.GetReturnableLinesAsync(submittedPo.Id)
                Dim rLine = Assert.Single(returnable)
                Dim rtv = Await rtvSvc.PostVendorReturnAsync(New PostVendorReturnRequest() With {
                    .PurchaseOrderId = submittedPo.Id,
                    .GoodsReceiptId = receipt.Id,
                    .Reason = "Damaged bags",
                    .SettlementMode = VendorReturnSettlementModes.ApCredit,
                    .SupplierCreditMemoRef = "CM-CUJ-01",
                    .Lines = New List(Of PostVendorReturnLineDto) From {
                        New PostVendorReturnLineDto() With {
                            .GoodsReceiptLineId = rLine.GoodsReceiptLineId,
                            .StockBatchId = rLine.StockBatchId,
                            .QuantityReturned = 2
                        }
                    }
                })
                Assert.Equal(2240.00D, rtv.TotalGrossAmount)
                Assert.Equal(2000.00D, rtv.TotalExVatAmount)
                Assert.Equal(240.00D, rtv.TotalVatAmount)

                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using chkCmd As MySqlCommand = conn.CreateCommand()
                        chkCmd.CommandText = "SELECT QuantityRemaining, RemainingGlCost FROM Inv_StockBatches WHERE Id = @bid;"
                        chkCmd.Parameters.AddWithValue("@bid", rLine.StockBatchId)
                        Using rdr = Await chkCmd.ExecuteReaderAsync()
                            Assert.True(Await rdr.ReadAsync())
                            Assert.Equal(8, rdr.GetInt32(0))
                            Assert.Equal(8000.0000D, rdr.GetDecimal(1))
                        End Using
                    End Using

                    Using apCmd As MySqlCommand = conn.CreateCommand()
                        apCmd.CommandText = "SELECT CreditApplied, Balance FROM Pur_AccountsPayable WHERE Id = @aid;"
                        apCmd.Parameters.AddWithValue("@aid", ap.Id)
                        Using rdr = Await apCmd.ExecuteReaderAsync()
                            Assert.True(Await rdr.ReadAsync())
                            Assert.Equal(2240.0000D, rdr.GetDecimal(0))
                            Assert.Equal(8960.0000D, rdr.GetDecimal(1))
                        End Using
                    End Using

                    For Each tamperSql As String In {
                        "DELETE FROM Pur_VendorReturns WHERE Id > 0;",
                        "UPDATE Pur_VendorReturnLines SET QuantityReturned = 99 WHERE Id > 0;",
                        "DELETE FROM Pur_VendorReturnLines WHERE Id > 0;"
                    }
                        Dim ex = Await Assert.ThrowsAsync(Of MySqlException)(
                            Async Function() As Task
                                Using tCmd As MySqlCommand = conn.CreateCommand()
                                    tCmd.CommandText = tamperSql
                                    Await tCmd.ExecuteNonQueryAsync()
                                End Using
                            End Function)
                        Assert.Equal(1644, ex.Number)
                    Next
                End Using
            Finally
                CleanupBaseline(adminConn)
            End Try
        End Function

        <Fact>
        Public Async Function Cuj5_CancelSubmittedPurchaseOrder_ExcludesSpendAndUnblocksVendorArchival() As Task
            Dim adminConn As String = RequireConn("VISTA_TEST_CONN_ADMIN")
            Dim purConn As String = RequireConn("VISTA_TEST_CONN_PUR")
            CleanupBaseline(adminConn)

            Try
                Dim factory As New DbConnectionFactory(purConn)
                Dim txRunner As New MySqlPurchasingTransactionRunner(factory)
                Dim catalogStore As New VendorCatalogStore(factory)
                Dim intakeStore As New PurchaseOrderIntakeStore(factory)
                Dim vendorSvc As New VendorService(txRunner, catalogStore)
                Dim poSvc As New PurchaseOrderService(txRunner, intakeStore, catalogStore)

                SignInManager()
                Dim tempVendor = Await vendorSvc.CreateAsync(New SaveVendorRequest() With {
                    .Name = "Temp Cancel Supplier",
                    .ContactPerson = "Pedro Santos",
                    .Phone = "09170001122",
                    .Address = "Malaybalay City",
                    .DefaultLeadTimeDays = 5,
                    .PaymentTermsDays = 30
                })

                Dim draft = Await poSvc.CreateDraftAsync(New SavePurchaseOrderRequest() With {
                    .VendorId = tempVendor.Id,
                    .ExpectedDeliveryDate = ManilaBusinessClock.TodayManila().AddDays(5),
                    .Lines = New List(Of CreatePOLineDto) From {
                        New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 5, .UnitCost = 1000D}
                    }
                })
                Dim submitted = Await poSvc.SubmitAsync(draft.Id, draft.RowVersion)

                Await Assert.ThrowsAsync(Of InvalidOperationException)(
                    Function() vendorSvc.DeleteAsync(tempVendor.Id, tempVendor.RowVersion))

                Dim cancelled = Await poSvc.CancelSubmittedAsync(submitted.Id, submitted.RowVersion, "CUJ cancellation test")
                Assert.Equal(PurchaseOrderStatus.Cancelled, cancelled.Status)
                Assert.Equal("CUJ cancellation test", cancelled.CancellationReason)

                Dim dash = Await poSvc.GetDashboardSummaryAsync()
                Assert.DoesNotContain(dash.PendingDeliveries, Function(d) d.PurchaseOrderId = cancelled.Id)

                Await vendorSvc.DeleteAsync(tempVendor.Id, tempVendor.RowVersion)
            Finally
                CleanupBaseline(adminConn)
            End Try
        End Function
    End Class
End Namespace
