Option Strict On
Option Explicit On
Option Compare Binary

Imports MySqlConnector
Imports VISTA.Shared.Data
Imports VISTA.Shared.Security
Imports Xunit

Namespace Database
    <Trait("Category", "CUJ")>
    Public Class ProcurementDbContractTests
        Private Shared Function RequireConnectionString(envName As String) As String
            Dim value As String = Environment.GetEnvironmentVariable(envName)
            Assert.False(String.IsNullOrWhiteSpace(value), $"Environment variable '{envName}' must be set for CUJ tests.")
            Return value
        End Function

        <Fact>
        Public Async Function SchemaVersionVerifier_PassesForVistaTestPur() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_PUR"))
            Dim result = Await SchemaVersionVerifier.VerifyAsync(factory)
            Assert.True(result.IsValid, result.Message)
            Assert.True(result.AppliedCount >= 8)
            Assert.Equal("08_procurement_closed_loop.sql", result.LatestScript)
        End Function

        <Fact>
        Public Async Function VistaPur_BlocksSelectedPosVatWritesAndShowCreateView() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_PUR"))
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
        Public Async Function VistaPur_AllowsActivityLogInsertAndBlocksSelectUpdateDelete() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_PUR"))
            Using conn As MySqlConnection = Await factory.OpenConnectionAsync()
                Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                    Try
                        Using ins As MySqlCommand = conn.CreateCommand()
                            ins.Transaction = tx
                            ins.CommandText =
                                "INSERT INTO Sys_ActivityLogs (OccurredAt, SourceApp, Username, ActionType, Summary, MachineName, IsSuccess) " &
                                "VALUES (UTC_TIMESTAMP(6), 'VISTA.Procurement', 'p_clerk', 'TEST_PROBE', 'Grant probe', 'TESTHOST', 1);"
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
        Public Async Function VistaPur_AllowsScopedOpsAndBlocksUnauthorizedWrites() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_PUR"))
            Using conn As MySqlConnection = Await factory.OpenConnectionAsync()
                Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                    Try
                        ' 1. Read v_CurrentStock (20 active seeded products)
                        Using viewCmd As MySqlCommand = conn.CreateCommand()
                            viewCmd.Transaction = tx
                            viewCmd.CommandText = "SELECT COUNT(*) FROM v_CurrentStock;"
                            Dim cnt As Long = Convert.ToInt64(Await viewCmd.ExecuteScalarAsync())
                            Assert.Equal(20L, cnt)
                        End Using

                        ' 2. Read Acc_FinancialPeriods and Acc_VatReturns
                        Using fpCmd As MySqlCommand = conn.CreateCommand()
                            fpCmd.Transaction = tx
                            fpCmd.CommandText = "SELECT COUNT(*) FROM Acc_FinancialPeriods WHERE PeriodType = 'Monthly' AND IsClosed = 0;"
                            Dim fpCount As Long = Convert.ToInt64(Await fpCmd.ExecuteScalarAsync())
                            Assert.Equal(60L, fpCount)
                        End Using

                        Using vatCmd As MySqlCommand = conn.CreateCommand()
                            vatCmd.Transaction = tx
                            vatCmd.CommandText = "SELECT COUNT(*) FROM Acc_VatReturns;"
                            Dim vatCount As Long = Convert.ToInt64(Await vatCmd.ExecuteScalarAsync())
                            Assert.True(vatCount >= 0L)
                        End Using

                        ' 3. SELECT ... FOR UPDATE + no-op UPDATE on Inv_Products
                        Using lockCmd As MySqlCommand = conn.CreateCommand()
                            lockCmd.Transaction = tx
                            lockCmd.CommandText = "SELECT RetailPrice, RowVersion FROM Inv_Products WHERE Id = 1 FOR UPDATE;"
                            Using reader As MySqlDataReader = Await lockCmd.ExecuteReaderAsync()
                                Assert.True(Await reader.ReadAsync())
                            End Using
                        End Using

                        Using updProdCmd As MySqlCommand = conn.CreateCommand()
                            updProdCmd.Transaction = tx
                            updProdCmd.CommandText = "UPDATE Inv_Products SET RetailPrice = RetailPrice, RowVersion = RowVersion + 1 WHERE Id = 1;"
                            Assert.Equal(1, Await updProdCmd.ExecuteNonQueryAsync())
                        End Using

                        ' 4. Insert and delete synthetic Pur_PurchaseOrders + Pur_PurchaseOrderLines
                        Dim poId As Long
                        Using insPoCmd As MySqlCommand = conn.CreateCommand()
                            insPoCmd.Transaction = tx
                            insPoCmd.CommandText =
                                "INSERT INTO Pur_PurchaseOrders (OrderNumber, VendorId, Status, OrderDate, TotalAmount, CreatedBy, CreatedAt) " &
                                "VALUES ('PO-CUJ-TEST-01', 1, 1, UTC_TIMESTAMP(6), 1000.0000, 'p_clerk', UTC_TIMESTAMP(6)); " &
                                "SELECT LAST_INSERT_ID();"
                            poId = Convert.ToInt64(Await insPoCmd.ExecuteScalarAsync())
                        End Using

                        Using insLineCmd As MySqlCommand = conn.CreateCommand()
                            insLineCmd.Transaction = tx
                            insLineCmd.CommandText =
                                "INSERT INTO Pur_PurchaseOrderLines (PurchaseOrderId, ProductId, ProductName, QuantityOrdered, UnitCost, LineTotal, CreatedBy, CreatedAt) " &
                                "VALUES (@poId, 1, 'Complete Fertilizer 14-14-14', 2, 500.0000, 1000.0000, 'p_clerk', UTC_TIMESTAMP(6));"
                            insLineCmd.Parameters.AddWithValue("@poId", poId)
                            Assert.Equal(1, Await insLineCmd.ExecuteNonQueryAsync())
                        End Using

                        Using delLineCmd As MySqlCommand = conn.CreateCommand()
                            delLineCmd.Transaction = tx
                            delLineCmd.CommandText = "DELETE FROM Pur_PurchaseOrderLines WHERE PurchaseOrderId = @poId;"
                            delLineCmd.Parameters.AddWithValue("@poId", poId)
                            Assert.Equal(1, Await delLineCmd.ExecuteNonQueryAsync())
                        End Using

                        ' 5. Negative: Error 1142 on Acc_ExpenseRecords INSERT
                        Dim expEx As MySqlException = Await Assert.ThrowsAsync(Of MySqlException)(
                            Async Function() As Task
                                Using badCmd As MySqlCommand = conn.CreateCommand()
                                    badCmd.Transaction = tx
                                    badCmd.CommandText =
                                        "INSERT INTO Acc_ExpenseRecords (RecordDate, Category, Amount, SourceApp, CreatedBy, CreatedAt) " &
                                        "VALUES (UTC_TIMESTAMP(6), 'Operating', 100.0000, 'VISTA.Procurement', 'p_clerk', UTC_TIMESTAMP(6));"
                                    Await badCmd.ExecuteNonQueryAsync()
                                End Using
                            End Function)
                        Assert.Equal(1142, expEx.Number)

                        ' 6. Negative: Error 1143 on column-restricted Sys_UserAccounts.Role UPDATE
                        Dim roleEx As MySqlException = Await Assert.ThrowsAsync(Of MySqlException)(
                            Async Function() As Task
                                Using badCmd As MySqlCommand = conn.CreateCommand()
                                    badCmd.Transaction = tx
                                    badCmd.CommandText = "UPDATE Sys_UserAccounts SET Role = 1 WHERE Username = 'p_clerk';"
                                    Await badCmd.ExecuteNonQueryAsync()
                                End Using
                            End Function)
                        Assert.Equal(1143, roleEx.Number)

                        ' 7. Negative: Error 1142 on Acc_JournalEntries UPDATE/DELETE for vista_pur
                        Dim glUpdEx As MySqlException = Await Assert.ThrowsAsync(Of MySqlException)(
                            Async Function() As Task
                                Using badCmd As MySqlCommand = conn.CreateCommand()
                                    badCmd.Transaction = tx
                                    badCmd.CommandText = "UPDATE Acc_JournalEntries SET Description = 'tamper' WHERE Id = 0;"
                                    Await badCmd.ExecuteNonQueryAsync()
                                End Using
                            End Function)
                        Assert.Equal(1142, glUpdEx.Number)
                    Finally
                        tx.Rollback()
                    End Try
                End Using
            End Using
        End Function

        <Fact>
        Public Async Function ChangePasswordAsync_IncrementsRowVersionAndRestoresState() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_PUR"))
            Dim originalHash As String = String.Empty
            Dim originalRowVersion As ULong = 0UL

            Using conn As MySqlConnection = Await factory.OpenConnectionAsync()
                Using selCmd As MySqlCommand = conn.CreateCommand()
                    selCmd.CommandText = "SELECT PasswordHash, RowVersion FROM Sys_UserAccounts WHERE Username = 'p_clerk';"
                    Using reader As MySqlDataReader = Await selCmd.ExecuteReaderAsync()
                        Assert.True(Await reader.ReadAsync())
                        originalHash = reader.GetString("PasswordHash")
                        originalRowVersion = reader.GetUInt64Safe("RowVersion")
                    End Using
                End Using
            End Using

            Try
                Dim authService As New AuthenticationService(factory)
                Dim changeResult = Await authService.ChangePasswordAsync("p_clerk", "Vista2026!", "TempRotate!2026")
                Assert.True(changeResult.Succeeded, changeResult.ErrorMessage)
                Assert.False(changeResult.RequiresPasswordChange)

                Using conn As MySqlConnection = Await factory.OpenConnectionAsync()
                    Using verifyCmd As MySqlCommand = conn.CreateCommand()
                        verifyCmd.CommandText = "SELECT RowVersion, LastPasswordChangeAt FROM Sys_UserAccounts WHERE Username = 'p_clerk';"
                        Using reader As MySqlDataReader = Await verifyCmd.ExecuteReaderAsync()
                            Assert.True(Await reader.ReadAsync())
                            Assert.Equal(originalRowVersion + 1UL, reader.GetUInt64Safe("RowVersion"))
                            Assert.True(reader.GetNullableUtcDateTime("LastPasswordChangeAt").HasValue)
                        End Using
                    End Using
                End Using
            Finally
                SessionContext.ClearSession()
                Using conn As New MySqlConnection(RequireConnectionString("VISTA_TEST_CONN_PUR"))
                    conn.Open()
                    Using restoreCmd As MySqlCommand = conn.CreateCommand()
                        restoreCmd.CommandText =
                            "UPDATE Sys_UserAccounts " &
                            "SET PasswordHash = @hash, LastPasswordChangeAt = NULL, ModifiedAt = NULL, " &
                            "FailedLoginAttempts = 0, LockedUntil = NULL, RowVersion = @rv " &
                            "WHERE Username = 'p_clerk';"
                        restoreCmd.Parameters.AddWithValue("@hash", originalHash)
                        restoreCmd.Parameters.AddWithValue("@rv", originalRowVersion)
                        restoreCmd.ExecuteNonQuery()
                    End Using
                End Using
            End Try
        End Function
    End Class
End Namespace
