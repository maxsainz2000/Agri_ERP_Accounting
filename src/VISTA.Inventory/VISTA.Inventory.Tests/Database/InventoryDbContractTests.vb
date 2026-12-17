Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Data
Imports MySqlConnector
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Repositories
Imports VISTA.Shared.Data
Imports Xunit

Namespace Database
    <Trait("Category", "CUJ")>
    Public Class InventoryDbContractTests
        Private Shared Function RequireConnectionString(envName As String) As String
            Dim value As String = Environment.GetEnvironmentVariable(envName)
            Assert.False(String.IsNullOrWhiteSpace(value), $"Environment variable '{envName}' must be set for CUJ tests.")
            Return value
        End Function

        <Fact>
        Public Async Function SchemaVersionVerifier_PassesForVistaTestInv() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_INV"))
            Dim result = Await SchemaVersionVerifier.VerifyAsync(factory)
            Assert.True(result.IsValid, result.Message)
            Assert.True(result.AppliedCount >= 9)
            Assert.Equal("09_cross_module_hardening.sql", result.LatestScript)
        End Function

        <Fact>
        Public Async Function VistaInv_BlocksSelectedPosVatWritesAndShowCreateView() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_INV"))
            Using conn As MySqlConnection = Await factory.OpenConnectionAsync()
                Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                    Try
                        For Each sql As String In {
                            "UPDATE Pos_VatConfiguration SET VatRate = VatRate WHERE Id = 1;",
                            "SHOW CREATE VIEW v_CurrentStock;",
                            "SHOW CREATE VIEW v_ProductCatalog;",
                            "SHOW CREATE VIEW v_InventoryValuation;"
                        }
                            Dim ex As MySqlException = Await Assert.ThrowsAsync(Of MySqlException)(
                                Async Function() As Task
                                    Using cmd As MySqlCommand = conn.CreateCommand()
                                        cmd.Transaction = tx
                                        cmd.CommandText = sql
                                        Await cmd.ExecuteNonQueryAsync()
                                    End Using
                                End Function)
                            Assert.Equal(1142, ex.Number)
                        Next
                    Finally
                        tx.Rollback()
                    End Try
                End Using
            End Using
        End Function
        <Fact>
        Public Async Function VistaInv_AllowsActivityLogInsertAndBlocksSelectUpdateDelete() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_INV"))
            Using conn As MySqlConnection = Await factory.OpenConnectionAsync()
                Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                    Try
                        Using ins As MySqlCommand = conn.CreateCommand()
                            ins.Transaction = tx
                            ins.CommandText =
                                "INSERT INTO Sys_ActivityLogs (OccurredAt, SourceApp, Username, ActionType, Summary, MachineName, IsSuccess) " &
                                "VALUES (UTC_TIMESTAMP(6), 'VISTA.Inventory', 'inv_clerk', 'TEST_PROBE', 'Grant probe', 'TESTHOST', 1);"
                            Assert.Equal(1, Await ins.ExecuteNonQueryAsync())
                        End Using

                        For Each sql As String In {
                            "SELECT COUNT(*) FROM Sys_ActivityLogs;",
                            "UPDATE Sys_ActivityLogs SET Summary = 'Tamper';",
                            "DELETE FROM Sys_ActivityLogs;"
                        }
                            Dim ex As MySqlException = Await Assert.ThrowsAsync(Of MySqlException)(
                                Async Function() As Task
                                    Using cmd As MySqlCommand = conn.CreateCommand()
                                        cmd.Transaction = tx
                                        cmd.CommandText = sql
                                        Await cmd.ExecuteNonQueryAsync()
                                    End Using
                                End Function)
                            Assert.Equal(1142, ex.Number)
                        Next
                    Finally
                        tx.Rollback()
                    End Try
                End Using
            End Using
        End Function

        <Fact>
        Public Async Function VistaInv_AllowsScopedOpsAndEnforcesExpenseCategoryCheck() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_INV"))
            Using conn As MySqlConnection = Await factory.OpenConnectionAsync()
                Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                    Try
                        Using fpCmd As MySqlCommand = conn.CreateCommand()
                            fpCmd.Transaction = tx
                            fpCmd.CommandText = "SELECT COUNT(*) FROM Acc_FinancialPeriods WHERE PeriodType = 'Monthly' AND IsClosed = 0;"
                            Assert.Equal(60L, Convert.ToInt64(Await fpCmd.ExecuteScalarAsync()))
                        End Using

                        For Each tableOrView As String In {"Pos_SalesTransactionLines", "Pos_SalesReturns", "v_CurrentStock", "v_ProductCatalog", "v_InventoryValuation"}
                            Using selCmd As MySqlCommand = conn.CreateCommand()
                                selCmd.Transaction = tx
                                selCmd.CommandText = $"SELECT COUNT(*) FROM {tableOrView};"
                                Dim cnt As Long = Convert.ToInt64(Await selCmd.ExecuteScalarAsync())
                                Assert.True(cnt >= 0L)
                            End Using
                        Next

                        Using insExpCmd As MySqlCommand = conn.CreateCommand()
                            insExpCmd.Transaction = tx
                            insExpCmd.CommandText =
                                "INSERT INTO Acc_ExpenseRecords (RecordDate, Category, Description, Amount, SourceApp, CreatedBy, CreatedAt) " &
                                "VALUES (UTC_TIMESTAMP(6), 'Shrinkage', 'CUJ test shrinkage', 150.0000, 'VISTA.Inventory', 'inv_clerk', UTC_TIMESTAMP(6));"
                            Assert.Equal(1, Await insExpCmd.ExecuteNonQueryAsync())
                        End Using

                        ' CHECK constraint rejects invalid Category
                        Dim chkEx As MySqlException = Await Assert.ThrowsAsync(Of MySqlException)(
                            Async Function() As Task
                                Using badCmd As MySqlCommand = conn.CreateCommand()
                                    badCmd.Transaction = tx
                                    badCmd.CommandText =
                                        "INSERT INTO Acc_ExpenseRecords (RecordDate, Category, Description, Amount, SourceApp, CreatedBy, CreatedAt) " &
                                        "VALUES (UTC_TIMESTAMP(6), 'Purchase', 'Invalid category', 150.0000, 'VISTA.Inventory', 'inv_clerk', UTC_TIMESTAMP(6));"
                                    Await badCmd.ExecuteNonQueryAsync()
                                End Using
                            End Function)
                        Assert.True(chkEx.Number = 4025 OrElse chkEx.Number = 3819, $"Expected CHECK constraint error 4025/3819, got {chkEx.Number}: {chkEx.Message}")
                    Finally
                        tx.Rollback()
                    End Try
                End Using
            End Using
        End Function

        <Fact>
        Public Async Function Views_EnforceFixedManilaMidnightExpiryCutoffInUtcSession() As Task
            Dim adminFactory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_ADMIN"))
            Using conn As MySqlConnection = Await adminFactory.OpenConnectionAsync()
                Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                    Try
                        ' Insert synthetic batch on PEST-001 (Id = 6, HasExpiry = 1) expiring at 2026-11-27 00:00:00 PHT (= 2026-11-26 16:00:00 UTC)
                        Using insCmd As MySqlCommand = conn.CreateCommand()
                            insCmd.Transaction = tx
                            insCmd.CommandText =
                                "INSERT INTO Inv_StockBatches " &
                                "(ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, ExpiryDate, SourceApp, CreatedBy, CreatedAt) " &
                                "VALUES (6, 10, 10, 200.0000, 2000.00, 2000.00, '2026-11-01 00:00:00.000000', '2026-11-26 16:00:00.000000', 'VISTA.Inventory', 'inv_clerk', UTC_TIMESTAMP(6));"
                            Assert.Equal(1, Await insCmd.ExecuteNonQueryAsync())
                        End Using

                        Dim batchExpiryUtc As New DateTime(2026, 11, 26, 16, 0, 0, DateTimeKind.Utc)
                        Dim nov27Bounds = ManilaBusinessClock.GetDayBoundsUtc(New Date(2026, 11, 27))
                        Dim nov28Bounds = ManilaBusinessClock.GetDayBoundsUtc(New Date(2026, 11, 28))
                        Assert.True(batchExpiryUtc >= nov27Bounds.StartUtc)
                        Assert.True(batchExpiryUtc < nov28Bounds.StartUtc)

                        ' Before Manila midnight: 2026-11-27 15:59:55 UTC (23:59:55 Nov 27 PHT) -> batch MUST be included
                        Using ts1Cmd As MySqlCommand = conn.CreateCommand()
                            ts1Cmd.Transaction = tx
                            ts1Cmd.CommandText = "SET TIMESTAMP = UNIX_TIMESTAMP('2026-11-27 15:59:55');"
                            Await ts1Cmd.ExecuteNonQueryAsync()
                        End Using

                        Using q1 As MySqlCommand = conn.CreateCommand()
                            q1.Transaction = tx
                            q1.CommandText = "SELECT CurrentQuantity FROM v_CurrentStock WHERE ProductId = 6;"
                            Assert.Equal(10L, Convert.ToInt64(Await q1.ExecuteScalarAsync()))
                        End Using
                        Using q2 As MySqlCommand = conn.CreateCommand()
                            q2.Transaction = tx
                            q2.CommandText = "SELECT AvailableStock FROM v_ProductCatalog WHERE ProductId = 6;"
                            Assert.Equal(10L, Convert.ToInt64(Await q2.ExecuteScalarAsync()))
                        End Using
                        Using q3 As MySqlCommand = conn.CreateCommand()
                            q3.Transaction = tx
                            q3.CommandText = "SELECT TotalQuantity, TotalValue FROM v_InventoryValuation WHERE ProductId = 6;"
                            Using reader As MySqlDataReader = Await q3.ExecuteReaderAsync()
                                Assert.True(Await reader.ReadAsync())
                                Assert.Equal(10L, reader.GetInt64Safe("TotalQuantity"))
                                Assert.Equal(2000.0000D, reader.GetDecimal("TotalValue"))
                            End Using
                        End Using

                        ' At Manila midnight: 2026-11-27 16:00:00 UTC (00:00:00 Nov 28 PHT) -> batch MUST be excluded
                        Using ts2Cmd As MySqlCommand = conn.CreateCommand()
                            ts2Cmd.Transaction = tx
                            ts2Cmd.CommandText = "SET TIMESTAMP = UNIX_TIMESTAMP('2026-11-27 16:00:00');"
                            Await ts2Cmd.ExecuteNonQueryAsync()
                        End Using

                        Using q4 As MySqlCommand = conn.CreateCommand()
                            q4.Transaction = tx
                            q4.CommandText = "SELECT CurrentQuantity FROM v_CurrentStock WHERE ProductId = 6;"
                            Assert.Equal(0L, Convert.ToInt64(Await q4.ExecuteScalarAsync()))
                        End Using
                        Using q5 As MySqlCommand = conn.CreateCommand()
                            q5.Transaction = tx
                            q5.CommandText = "SELECT AvailableStock FROM v_ProductCatalog WHERE ProductId = 6;"
                            Assert.Equal(0L, Convert.ToInt64(Await q5.ExecuteScalarAsync()))
                        End Using
                        Using q6 As MySqlCommand = conn.CreateCommand()
                            q6.Transaction = tx
                            q6.CommandText = "SELECT COUNT(*) FROM v_InventoryValuation WHERE ProductId = 6;"
                            Assert.Equal(0L, Convert.ToInt64(Await q6.ExecuteScalarAsync()))
                        End Using
                    Finally
                        Try
                            Using resetTsCmd As MySqlCommand = conn.CreateCommand()
                                resetTsCmd.Transaction = tx
                                resetTsCmd.CommandText = "SET TIMESTAMP = DEFAULT;"
                                resetTsCmd.ExecuteNonQuery()
                            End Using
                        Catch
                        End Try
                        tx.Rollback()
                    End Try
                End Using
            End Using
        End Function

        <Fact>
        Public Async Function StockOperationsStore_DeductBatchQuantityAsync_RejectsStaleRowVersionInSql() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_INV"))
            Dim opsStore As New StockOperationsStore(factory)
            Dim nowUtc As DateTime = DateTime.UtcNow

            Using conn As MySqlConnection = Await factory.OpenConnectionAsync()
                Using mysqlTx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                    Try
                        Dim invTx As New MySqlInventoryTransaction(conn, mysqlTx)
                        Dim batch As New StockBatch() With {
                            .ProductId = 1,
                            .QuantityReceived = 5,
                            .QuantityRemaining = 5,
                            .UnitCost = 100.0000D,
                            .InitialGlCost = 500.00D,
                            .RemainingGlCost = 500.00D,
                            .ReceiptDate = nowUtc.AddDays(-1),
                            .SourceApp = "VISTA.Inventory",
                            .CreatedBy = "inv_clerk",
                            .CreatedAt = nowUtc
                        }
                        Dim batchId As Integer = Await opsStore.InsertSurplusBatchAsync(invTx, batch)
                        Dim loaded As StockBatch = Await opsStore.GetBatchByIdAsync(batchId, invTx, RowLockMode.ForUpdate)
                        Assert.NotNull(loaded)

                        Dim staleAffected As Integer = Await opsStore.DeductBatchQuantityAsync(invTx, batchId, 2, 200.00D, loaded.RowVersion + 99UL, "inv_clerk", nowUtc)
                        Assert.Equal(0, staleAffected)

                        Dim afterStale As StockBatch = Await opsStore.GetBatchByIdAsync(batchId, invTx, RowLockMode.None)
                        Assert.Equal(5, afterStale.QuantityRemaining)
                        Assert.Equal(500.00D, afterStale.RemainingGlCost)
                    Finally
                        mysqlTx.Rollback()
                    End Try
                End Using
            End Using
        End Function

        <Fact>
        Public Async Function MySqlInventoryTransactionRunner_MidTransactionFailure_RollsBackAllWrites() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_INV"))
            Dim txRunner As New MySqlInventoryTransactionRunner(factory)
            Dim catStore As New InventoryCatalogStore(factory)
            Dim uniqueName As String = $"RollbackTest-{Guid.NewGuid():N}".Substring(0, 32)
            Dim nowUtc As DateTime = DateTime.UtcNow

            Await Assert.ThrowsAsync(Of InvalidOperationException)(
                Async Function() As Task
                    Await txRunner.RunInTransactionAsync(
                        Async Function(tx, ct) As Task
                            Await catStore.InsertCategoryAsync(tx, New ProductCategory() With {
                                .Name = uniqueName,
                                .Description = "Should roll back",
                                .CreatedBy = "inv_clerk",
                                .CreatedAt = nowUtc
                            }, ct)
                            Throw New InvalidOperationException("Simulated mid-tx failure")
                        End Function)
                End Function)

            Dim allCats = Await catStore.GetCategoriesAsync(includeDeleted:=True)
            Assert.DoesNotContain(allCats, Function(c) String.Equals(c.Name, uniqueName, StringComparison.Ordinal))
        End Function
    End Class
End Namespace
