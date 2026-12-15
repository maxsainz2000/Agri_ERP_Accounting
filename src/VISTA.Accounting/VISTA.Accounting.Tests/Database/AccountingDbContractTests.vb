Option Strict On
Option Explicit On
Option Compare Binary

Imports MySqlConnector
Imports VISTA.Shared.Data
Imports VISTA.Shared.Security
Imports Xunit

Namespace Database
    <Trait("Category", "CUJ")>
    Public Class AccountingDbContractTests
        Private Shared Function RequireConnectionString(envName As String) As String
            Dim value As String = Environment.GetEnvironmentVariable(envName)
            Assert.False(String.IsNullOrWhiteSpace(value), $"Environment variable '{envName}' must be set for CUJ tests.")
            Return value
        End Function

        <Fact>
        Public Async Function SchemaVersionVerifier_PassesForVistaTestAcc() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_ACC"))
            Dim result = Await SchemaVersionVerifier.VerifyAsync(factory)
            Assert.True(result.IsValid, result.Message)
            Assert.True(result.AppliedCount >= 8)
            Assert.Equal("08_procurement_closed_loop.sql", result.LatestScript)
        End Function

        <Fact>
        Public Async Function InformationSchemaAndSeedBootstrap_MatchSpecification() As Task
            Dim adminFactory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_ADMIN"))
            Using conn As MySqlConnection = Await adminFactory.OpenConnectionAsync()
                ' 1. 51 base tables (48 + Pur_RestockRequests, Pur_VendorReturns, Pur_VendorReturnLines from 08_procurement_closed_loop.sql)
                Dim tables As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                Using tblCmd As MySqlCommand = conn.CreateCommand()
                    tblCmd.CommandText = "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_TYPE = 'BASE TABLE';"
                    Using reader As MySqlDataReader = Await tblCmd.ExecuteReaderAsync()
                        While Await reader.ReadAsync()
                            tables.Add(reader.GetString(0))
                        End While
                    End Using
                End Using
                Assert.Equal(51, tables.Count)
                Assert.Contains("Sys_ActivityLogs", tables)
                Assert.Contains("Pur_RestockRequests", tables)
                Assert.Contains("Pur_VendorReturns", tables)
                Assert.Contains("Pur_VendorReturnLines", tables)

                ' 2. 22 RowVersion BIGINT UNSIGNED columns
                Dim expectedRvTables As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
                    "Pur_Vendors", "Pur_PurchaseOrders", "Pur_AccountsPayable", "Pur_VendorProducts", "Pur_ReorderConfigs", "Pur_OrderSequences", "Pur_RestockRequests", "Pur_VendorReturns",
                    "Inv_ProductCategories", "Inv_Products", "Inv_StockAlertConfigs", "Inv_StockBatches",
                    "Pos_CreditAccounts", "Pos_VatConfiguration", "Pos_ReceiptSequence", "Pos_TransactionSequences", "Pos_SalesTransactions", "Pos_CashierShifts", "Pos_PaymentIntents",
                    "Acc_FinancialPeriods", "Acc_VatReturns",
                    "Sys_UserAccounts"
                }
                Dim actualRvTables As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                Using rvCmd As MySqlCommand = conn.CreateCommand()
                    rvCmd.CommandText =
                        "SELECT TABLE_NAME, DATA_TYPE, COLUMN_TYPE " &
                        "FROM INFORMATION_SCHEMA.COLUMNS " &
                        "WHERE TABLE_SCHEMA = DATABASE() AND COLUMN_NAME = 'RowVersion';"
                    Using reader As MySqlDataReader = Await rvCmd.ExecuteReaderAsync()
                        While Await reader.ReadAsync()
                            Dim tblName As String = reader.GetString("TABLE_NAME")
                            Assert.Equal("bigint", reader.GetString("DATA_TYPE"), StringComparer.OrdinalIgnoreCase)
                            Assert.Contains("unsigned", reader.GetString("COLUMN_TYPE"), StringComparison.OrdinalIgnoreCase)
                            actualRvTables.Add(tblName)
                        End While
                    End Using
                End Using
                Assert.Equal(22, actualRvTables.Count)
                Assert.True(expectedRvTables.SetEquals(actualRvTables))

                ' 3. 45 ON DELETE RESTRICT FKs (39 + 6 from 08_procurement_closed_loop.sql)
                Using fkCmd As MySqlCommand = conn.CreateCommand()
                    fkCmd.CommandText =
                        "SELECT COUNT(*) FROM INFORMATION_SCHEMA.REFERENTIAL_CONSTRAINTS " &
                        "WHERE CONSTRAINT_SCHEMA = DATABASE() AND DELETE_RULE = 'RESTRICT';"
                    Assert.Equal(45L, Convert.ToInt64(Await fkCmd.ExecuteScalarAsync()))
                End Using

                ' 4. 3 SQL SECURITY INVOKER views
                Dim views As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                Using viewCmd As MySqlCommand = conn.CreateCommand()
                    viewCmd.CommandText =
                        "SELECT TABLE_NAME, SECURITY_TYPE FROM INFORMATION_SCHEMA.VIEWS " &
                        "WHERE TABLE_SCHEMA = DATABASE();"
                    Using reader As MySqlDataReader = Await viewCmd.ExecuteReaderAsync()
                        While Await reader.ReadAsync()
                            Assert.Equal("INVOKER", reader.GetString("SECURITY_TYPE"), StringComparer.OrdinalIgnoreCase)
                            views.Add(reader.GetString("TABLE_NAME"))
                        End While
                    End Using
                End Using
                Assert.Equal(3, views.Count)
                Assert.Contains("v_CurrentStock", views)
                Assert.Contains("v_ProductCatalog", views)
                Assert.Contains("v_InventoryValuation", views)

                ' 5. 17 immutability triggers (6 BIR + 6 GL/CoA + 2 Sys_ActivityLogs + 3 Pur_VendorReturns/Lines)
                Dim triggers As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                Using trgCmd As MySqlCommand = conn.CreateCommand()
                    trgCmd.CommandText = "SELECT TRIGGER_NAME FROM INFORMATION_SCHEMA.TRIGGERS WHERE TRIGGER_SCHEMA = DATABASE();"
                    Using reader As MySqlDataReader = Await trgCmd.ExecuteReaderAsync()
                        While Await reader.ReadAsync()
                            triggers.Add(reader.GetString(0))
                        End While
                    End Using
                End Using
                Assert.Equal(17, triggers.Count)
                Assert.Contains("trg_Sys_ActivityLogs_NoUpdate", triggers)
                Assert.Contains("trg_Sys_ActivityLogs_NoDelete", triggers)
                Assert.Contains("trg_Pur_VendorReturns_NoDelete", triggers)
                Assert.Contains("trg_Pur_VendorReturnLines_NoUpdate", triggers)
                Assert.Contains("trg_Pur_VendorReturnLines_NoDelete", triggers)

                ' 6. 4 vista_test_* DB accounts and 0 anonymous users
                Dim dbUsers As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                Using usrCmd As MySqlCommand = conn.CreateCommand()
                    usrCmd.CommandText = "SELECT User FROM mysql.user WHERE Host = '%' AND User LIKE 'vista_test_%';"
                    Using reader As MySqlDataReader = Await usrCmd.ExecuteReaderAsync()
                        While Await reader.ReadAsync()
                            dbUsers.Add(reader.GetString(0))
                        End While
                    End Using
                End Using
                Assert.Equal(4, dbUsers.Count)
                Assert.Contains("vista_test_pur", dbUsers)
                Assert.Contains("vista_test_inv", dbUsers)
                Assert.Contains("vista_test_pos", dbUsers)
                Assert.Contains("vista_test_acc", dbUsers)

                Using anonCmd As MySqlCommand = conn.CreateCommand()
                    anonCmd.CommandText = "SELECT COUNT(*) FROM mysql.user WHERE User = '' AND Host IN ('localhost', '127.0.0.1');"
                    Assert.Equal(0L, Convert.ToInt64(Await anonCmd.ExecuteScalarAsync()))
                End Using

                ' 7. Seed counts & fiscal anchors
                Assert.Equal(4L, Await ScalarCountAsync(conn, "SELECT COUNT(*) FROM Inv_ProductCategories;"))
                Assert.Equal(3L, Await ScalarCountAsync(conn, "SELECT COUNT(*) FROM Pur_Vendors;"))
                Assert.Equal(20L, Await ScalarCountAsync(conn, "SELECT COUNT(*) FROM Inv_Products;"))
                Assert.Equal(3L, Await ScalarCountAsync(conn, "SELECT COUNT(*) FROM Pos_CreditAccounts WHERE CurrentBalance = 0.0000;"))
                Assert.Equal(1L, Await ScalarCountAsync(conn, "SELECT COUNT(*) FROM Pos_VatConfiguration WHERE Id = 1 AND IsVatRegistered = 0;"))
                Assert.Equal(8L, Await ScalarCountAsync(conn, "SELECT COUNT(*) FROM Pos_TransactionSequences WHERE FiscalYear IN (2026, 2027);"))
                Assert.Equal(4L, Await ScalarCountAsync(conn, "SELECT COUNT(*) FROM Pur_OrderSequences;"))
                Assert.Equal(8L, Await ScalarCountAsync(conn, "SELECT COUNT(*) FROM __SchemaMigrations;"))
                Assert.Equal(25L, Await ScalarCountAsync(conn, "SELECT COUNT(*) FROM Acc_ChartOfAccounts WHERE IsSystem = 1;"))
                Assert.Equal(3L, Await ScalarCountAsync(conn, "SELECT COUNT(*) FROM Acc_ChartOfAccounts WHERE AllowManualEntry = 0 AND AccountCode IN ('1120','1200','2010');"))
                Assert.Equal(20L, Await ScalarCountAsync(conn, "SELECT COUNT(*) FROM Acc_JournalSequences WHERE FiscalYear BETWEEN 2026 AND 2030;"))

                Using seqCmd As MySqlCommand = conn.CreateCommand()
                    seqCmd.CommandText = "SELECT FiscalYear, NextValue, LastIntegrityHash FROM Pos_ReceiptSequence WHERE Id = 1;"
                    Using reader As MySqlDataReader = Await seqCmd.ExecuteReaderAsync()
                        Assert.True(Await reader.ReadAsync())
                        Assert.Equal(2026, reader.GetInt32Safe("FiscalYear"))
                        Assert.Equal(1, reader.GetInt32Safe("NextValue"))
                        Assert.Equal(New String("0"c, 64), reader.GetString("LastIntegrityHash"))
                    End Using
                End Using

                Using migCmd As MySqlCommand = conn.CreateCommand()
                    migCmd.CommandText = "SELECT MAX(ScriptName) FROM __SchemaMigrations;"
                    Assert.Equal("08_procurement_closed_loop.sql", Convert.ToString(Await migCmd.ExecuteScalarAsync()))
                End Using

                ' 8. 60 monthly Acc_FinancialPeriods matching ManilaBusinessClock
                Dim periodRows As New List(Of (StartUtc As DateTime, EndUtc As DateTime))()
                Using fpCmd As MySqlCommand = conn.CreateCommand()
                    fpCmd.CommandText = "SELECT StartDate, EndDate FROM Acc_FinancialPeriods WHERE PeriodType = 'Monthly' ORDER BY StartDate ASC;"
                    Using reader As MySqlDataReader = Await fpCmd.ExecuteReaderAsync()
                        While Await reader.ReadAsync()
                            periodRows.Add((reader.GetUtcDateTime("StartDate"), reader.GetUtcDateTime("EndDate")))
                        End While
                    End Using
                End Using
                Assert.Equal(60, periodRows.Count)
                Dim idx As Integer = 0
                For yr As Integer = 2026 To 2030
                    For mo As Integer = 1 To 12
                        Dim expected = ManilaBusinessClock.GetMonthBoundsUtc(yr, mo)
                        Assert.Equal(expected.StartUtc, periodRows(idx).StartUtc)
                        Assert.Equal(expected.EndUtcExclusive, periodRows(idx).EndUtc)
                        idx += 1
                    Next
                Next

                ' 9. 7 active Sys_UserAccounts with distinct Argon2id salts & NULL LastPasswordChangeAt
                Dim salts As New HashSet(Of String)(StringComparer.Ordinal)
                Dim userCount As Integer = 0
                Using uCmd As MySqlCommand = conn.CreateCommand()
                    uCmd.CommandText = "SELECT Username, PasswordHash, IsActive, LastPasswordChangeAt FROM Sys_UserAccounts;"
                    Using reader As MySqlDataReader = Await uCmd.ExecuteReaderAsync()
                        While Await reader.ReadAsync()
                            userCount += 1
                            Dim hash As String = reader.GetString("PasswordHash")
                            Assert.True(reader.GetBooleanSafe("IsActive"))
                            Assert.False(reader.GetNullableUtcDateTime("LastPasswordChangeAt").HasValue)
                            Assert.True(Argon2PasswordHasher.VerifyPassword("Vista2026!", hash), $"Seed hash invalid for {reader.GetString("Username")}")
                            Dim parts As String() = hash.Split("$"c)
                            Assert.Equal(6, parts.Length)
                            Assert.True(salts.Add(parts(4)), "Duplicate Argon2id salt detected in seeded users.")
                        End While
                    End Using
                End Using
                Assert.Equal(7, userCount)

                ' 10. 34 Sys_Permissions + Sys_RolePermissions across 7 roles
                Dim dbPerms As New HashSet(Of String)(StringComparer.Ordinal)
                Using pCmd As MySqlCommand = conn.CreateCommand()
                    pCmd.CommandText = "SELECT PermissionCode FROM Sys_Permissions;"
                    Using reader As MySqlDataReader = Await pCmd.ExecuteReaderAsync()
                        While Await reader.ReadAsync()
                            dbPerms.Add(reader.GetString(0))
                        End While
                    End Using
                End Using
                Assert.Equal(34, dbPerms.Count)
                For Each code As String In PermissionCodes.AllCodes
                    Assert.Contains(code, dbPerms)
                Next

                Dim roleCounts As New Dictionary(Of Integer, Integer)()
                Using rpCmd As MySqlCommand = conn.CreateCommand()
                    rpCmd.CommandText = "SELECT Role, COUNT(*) AS Cnt FROM Sys_RolePermissions WHERE IsAllowed = 1 GROUP BY Role;"
                    Using reader As MySqlDataReader = Await rpCmd.ExecuteReaderAsync()
                        While Await reader.ReadAsync()
                            roleCounts(reader.GetInt32Safe("Role")) = reader.GetInt32Safe("Cnt")
                        End While
                    End Using
                End Using
                Assert.Equal(7, roleCounts.Count)
                Assert.Equal(31, roleCounts(1))
                Assert.Equal(5, roleCounts(2))
                Assert.Equal(33, roleCounts(3))
                Assert.Equal(4, roleCounts(4))
                Assert.Equal(4, roleCounts(5))
                Assert.Equal(4, roleCounts(6))
                Assert.Equal(10, roleCounts(7))

                Using posVatCmd As MySqlCommand = conn.CreateCommand()
                    posVatCmd.CommandText = "SELECT COUNT(*) FROM Sys_RolePermissions rp INNER JOIN Sys_Permissions p ON p.Id = rp.PermissionId WHERE rp.Role = 7 AND p.PermissionCode = 'POS_VAT_CONFIG' AND rp.IsAllowed = 1;"
                    Assert.Equal(1L, Convert.ToInt64(Await posVatCmd.ExecuteScalarAsync()))
                End Using

                ' 11. Server globals
                Using varCmd As MySqlCommand = conn.CreateCommand()
                    varCmd.CommandText = "SELECT @@GLOBAL.innodb_lock_wait_timeout, @@GLOBAL.sql_mode;"
                    Using reader As MySqlDataReader = Await varCmd.ExecuteReaderAsync()
                        Assert.True(Await reader.ReadAsync())
                        Assert.True(reader.GetInt32(0) <= 5)
                        Assert.Contains("STRICT_TRANS_TABLES", reader.GetString(1), StringComparison.OrdinalIgnoreCase)
                    End Using
                End Using
            End Using
        End Function

        <Fact>
        Public Async Function VistaAcc_AllowsVatDraftsAndAdminWritesAndBlocksLedgerMutations() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_ACC"))
            Using conn As MySqlConnection = Await factory.OpenConnectionAsync()
                Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                    Try
                        ' Insert Draft Acc_VatReturns (AmendmentNumber = 0) + child Acc_VatReturnLines
                        Dim retId As Long
                        Using insRet As MySqlCommand = conn.CreateCommand()
                            insRet.Transaction = tx
                            insRet.CommandText =
                                "INSERT INTO Acc_VatReturns " &
                                "(Year, Period, PeriodType, FormType, AmendmentNumber, TotalVatableSales, TotalVatExemptSales, TotalZeroRatedSales, " &
                                "TotalOutputVat, TotalVatablePurchases, TotalInputVat, VatPayable, FilingStatus, GeneratedAt, IsVatRegisteredSnapshot, CreatedBy, CreatedAt) " &
                                "VALUES (2026, 11, 1, 1, 0, 1000.00, 0.00, 0.00, 120.00, 500.00, 60.00, 60.00, 0, UTC_TIMESTAMP(6), 1, 'accountant', UTC_TIMESTAMP(6)); " &
                                "SELECT LAST_INSERT_ID();"
                            retId = Convert.ToInt64(Await insRet.ExecuteScalarAsync())
                        End Using

                        Dim lineId As Long
                        Using insLine As MySqlCommand = conn.CreateCommand()
                            insLine.Transaction = tx
                            insLine.CommandText =
                                "INSERT INTO Acc_VatReturnLines " &
                                "(VatReturnId, SourceModule, SourceTable, SourceRowId, TransactionDate, VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, InputVat, Treatment, CreatedBy, CreatedAt) " &
                                "VALUES (@rid, 'POS', 'Acc_RevenueRecords', 1, UTC_TIMESTAMP(6), 1000.00, 0.00, 0.00, 120.00, 0.00, 0, 'accountant', UTC_TIMESTAMP(6)); " &
                                "SELECT LAST_INSERT_ID();"
                            insLine.Parameters.AddWithValue("@rid", retId)
                            lineId = Convert.ToInt64(Await insLine.ExecuteScalarAsync())
                        End Using

                        Using updLine As MySqlCommand = conn.CreateCommand()
                            updLine.Transaction = tx
                            updLine.CommandText = "UPDATE Acc_VatReturnLines SET VatableAmount = 1100.00 WHERE Id = @lid;"
                            updLine.Parameters.AddWithValue("@lid", lineId)
                            Assert.Equal(1, Await updLine.ExecuteNonQueryAsync())
                        End Using

                        Using delLine As MySqlCommand = conn.CreateCommand()
                            delLine.Transaction = tx
                            delLine.CommandText = "DELETE FROM Acc_VatReturnLines WHERE Id = @lid;"
                            delLine.Parameters.AddWithValue("@lid", lineId)
                            Assert.Equal(1, Await delLine.ExecuteNonQueryAsync())
                        End Using

                        ' Amended return (AmendmentNumber = 1)
                        Using insAmend As MySqlCommand = conn.CreateCommand()
                            insAmend.Transaction = tx
                            insAmend.CommandText =
                                "INSERT INTO Acc_VatReturns " &
                                "(Year, Period, PeriodType, FormType, AmendmentNumber, TotalVatableSales, TotalVatExemptSales, TotalZeroRatedSales, " &
                                "TotalOutputVat, TotalVatablePurchases, TotalInputVat, VatPayable, FilingStatus, GeneratedAt, IsVatRegisteredSnapshot, CreatedBy, CreatedAt) " &
                                "VALUES (2026, 11, 1, 1, 1, 1000.00, 0.00, 0.00, 120.00, 500.00, 60.00, 60.00, 0, UTC_TIMESTAMP(6), 1, 'accountant', UTC_TIMESTAMP(6));"
                            Assert.Equal(1, Await insAmend.ExecuteNonQueryAsync())
                        End Using

                        ' SuperAdmin write grants on Sys_UserAccounts and Sys_RolePermissions
                        Using insUser As MySqlCommand = conn.CreateCommand()
                            insUser.Transaction = tx
                            insUser.CommandText =
                                "INSERT INTO Sys_UserAccounts (Username, PasswordHash, Role, IsActive, CreatedAt) " &
                                "VALUES ('cuj_temp_user', 'placeholder', 6, 1, UTC_TIMESTAMP(6));"
                            Assert.Equal(1, Await insUser.ExecuteNonQueryAsync())
                        End Using

                        Using updRp As MySqlCommand = conn.CreateCommand()
                            updRp.Transaction = tx
                            updRp.CommandText = "UPDATE Sys_RolePermissions SET ModifiedBy = 'superadmin', ModifiedAt = UTC_TIMESTAMP(6) WHERE Role = 6 AND PermissionId = 15;"
                            Assert.Equal(1, Await updRp.ExecuteNonQueryAsync())
                        End Using

                        ' Negative: Error 1142 on Acc_ExpenseRecords, Acc_TamperAuditLog, Acc_RevenueRecords, Acc_JournalEntries, Acc_JournalEntryLines
                        Dim deniedSqls As String() = {
                            "UPDATE Acc_ExpenseRecords SET Amount = 0;",
                            "DELETE FROM Acc_ExpenseRecords;",
                            "UPDATE Acc_TamperAuditLog SET TamperKind = 'None';",
                            "DELETE FROM Acc_TamperAuditLog;",
                            "INSERT INTO Acc_RevenueRecords (RecordDate, SourceTransactionId, PaymentMethod, ProductId, ProductName, QuantitySold, GrossAmount, DiscountAmount, NetAmount, COGS, GrossProfit, SourceApp, CreatedBy, CreatedAt) VALUES (UTC_TIMESTAMP(6), 1, 1, 1, 'X', 1, 10, 0, 10, 5, 5, 'VISTA.Accounting', 'accountant', UTC_TIMESTAMP(6));",
                            "UPDATE Acc_RevenueRecords SET NetAmount = 0;",
                            "DELETE FROM Acc_RevenueRecords;",
                            "UPDATE Acc_JournalEntries SET Description = 'Tamper';",
                            "DELETE FROM Acc_JournalEntries;",
                            "UPDATE Acc_JournalEntryLines SET Debit = 0;",
                            "DELETE FROM Acc_JournalEntryLines;",
                            "UPDATE Sys_ActivityLogs SET Summary = 'Tamper';",
                            "DELETE FROM Sys_ActivityLogs;",
                            "DELETE FROM Pos_VatConfiguration;",
                            "INSERT INTO Pos_VatConfiguration (Id, IsVatRegistered, VatRate, NonVatPercentageTaxRate, BusinessName, BusinessAddress) VALUES (2, 1, 0.1200, 0.0300, 'X', 'X');"
                        }
                        For Each sql As String In deniedSqls
                            Dim ex As MySqlException = Await Assert.ThrowsAsync(Of MySqlException)(
                                Async Function() As Task
                                    Using badCmd As MySqlCommand = conn.CreateCommand()
                                        badCmd.Transaction = tx
                                        badCmd.CommandText = sql
                                        Await badCmd.ExecuteNonQueryAsync()
                                    End Using
                                End Function)
                            Assert.Equal(1142, ex.Number)
                        Next

                        ' Positive: vista_acc can INSERT/SELECT Sys_ActivityLogs, UPDATE Pos_VatConfiguration, and SHOW CREATE VIEW
                        Using logIns As MySqlCommand = conn.CreateCommand()
                            logIns.Transaction = tx
                            logIns.CommandText =
                                "INSERT INTO Sys_ActivityLogs (OccurredAt, SourceApp, UserId, Username, UserRole, ActionType, Summary, MachineName, IsSuccess) " &
                                "VALUES (UTC_TIMESTAMP(6), 'VISTA.Accounting', 1, 'accountant', 7, 'TEST_PROBE', 'Contract grant probe', 'TESTHOST', 1);"
                            Assert.Equal(1, Await logIns.ExecuteNonQueryAsync())
                        End Using
                        Using logSel As MySqlCommand = conn.CreateCommand()
                            logSel.Transaction = tx
                            logSel.CommandText = "SELECT COUNT(*) FROM Sys_ActivityLogs;"
                            Assert.True(Convert.ToInt64(Await logSel.ExecuteScalarAsync()) >= 1L)
                        End Using
                        Using vatUpd As MySqlCommand = conn.CreateCommand()
                            vatUpd.Transaction = tx
                            vatUpd.CommandText = "UPDATE Pos_VatConfiguration SET ModifiedBy = 'contract-test' WHERE Id = 1;"
                            Assert.Equal(1, Await vatUpd.ExecuteNonQueryAsync())
                        End Using
                        For Each viewName As String In {"v_CurrentStock", "v_ProductCatalog", "v_InventoryValuation"}
                            Using showCmd As MySqlCommand = conn.CreateCommand()
                                showCmd.Transaction = tx
                                showCmd.CommandText = $"SHOW CREATE VIEW `{viewName}`;"
                                Using rdr As MySqlDataReader = Await showCmd.ExecuteReaderAsync()
                                    Assert.True(Await rdr.ReadAsync())
                                End Using
                            End Using
                        Next
                    Finally
                        tx.Rollback()
                    End Try
                End Using
            End Using
        End Function

        <Fact>
        Public Async Function SixBirImmutabilityTriggers_RaiseSqlState45000OnUpdateAndDelete() As Task
            Dim adminFactory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_ADMIN"))
            Using conn As MySqlConnection = Await adminFactory.OpenConnectionAsync()
                Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                    Try
                        ' Seed synthetic rows inside rolled-back admin transaction
                        Dim tamperId As Long
                        Using insTamper As MySqlCommand = conn.CreateCommand()
                            insTamper.Transaction = tx
                            insTamper.CommandText =
                                "INSERT INTO Acc_TamperAuditLog " &
                                "(DetectedAt, ReceiptId, ReceiptNumber, TamperKind, DetectedByService, SourceApp, MachineName, OperatingUser, CreatedAt, CreatedBy) " &
                                "VALUES (UTC_TIMESTAMP(6), 99999, 'OR-2026-9999', 'HashMismatch', 'CujTest', 'VISTA.Accounting', 'TESTHOST', 'tester', UTC_TIMESTAMP(6), 'superadmin'); " &
                                "SELECT LAST_INSERT_ID();"
                            tamperId = Convert.ToInt64(Await insTamper.ExecuteScalarAsync())
                        End Using

                        Dim txId As Long
                        Using insTx As MySqlCommand = conn.CreateCommand()
                            insTx.Transaction = tx
                            insTx.CommandText =
                                "INSERT INTO Pos_SalesTransactions " &
                                "(TransactionNumber, TerminalId, TransactionDate, PaymentMethod, SubTotal, DiscountAmount, VatAmount, TotalAmount, AmountTendered, ChangeAmount, CreatedBy, CreatedAt) " &
                                "VALUES ('TX-TRG-TEST-01', 'POS-01', UTC_TIMESTAMP(6), 1, 100.0000, 0.0000, 0.0000, 100.0000, 100.0000, 0.0000, 'cashier', UTC_TIMESTAMP(6)); " &
                                "SELECT LAST_INSERT_ID();"
                            txId = Convert.ToInt64(Await insTx.ExecuteScalarAsync())
                        End Using

                        Dim receiptId As Long
                        Dim dummyHash As String = New String("a"c, 64)
                        Using insOr As MySqlCommand = conn.CreateCommand()
                            insOr.Transaction = tx
                            insOr.CommandText =
                                "INSERT INTO Pos_OfficialReceipts " &
                                "(TransactionId, ReceiptNumber, BusinessName, IssueDate, TotalAmount, VatAmount, IsVatRegistered, IntegrityHash, CreatedBy, CreatedAt) " &
                                "VALUES (@txId, 'OR-TRG-TEST-01', 'Villon Farm Supply', UTC_TIMESTAMP(6), 100.0000, 0.0000, 0, @h, 'cashier', UTC_TIMESTAMP(6)); " &
                                "SELECT LAST_INSERT_ID();"
                            insOr.Parameters.AddWithValue("@txId", txId)
                            insOr.Parameters.AddWithValue("@h", dummyHash)
                            receiptId = Convert.ToInt64(Await insOr.ExecuteScalarAsync())
                        End Using

                        Dim integrityId As Long
                        Using insInt As MySqlCommand = conn.CreateCommand()
                            insInt.Transaction = tx
                            insInt.CommandText =
                                "INSERT INTO Pos_ReceiptIntegrity " &
                                "(ReceiptId, IntegrityHash, PreviousHash, RetentionExpiresAt, CanonicalPayload, CreatedBy, CreatedAt) " &
                                "VALUES (@rid, @h, @prev, DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 10 YEAR), '{}', 'cashier', UTC_TIMESTAMP(6)); " &
                                "SELECT LAST_INSERT_ID();"
                            insInt.Parameters.AddWithValue("@rid", receiptId)
                            insInt.Parameters.AddWithValue("@h", dummyHash)
                            insInt.Parameters.AddWithValue("@prev", New String("b"c, 64))
                            integrityId = Convert.ToInt64(Await insInt.ExecuteScalarAsync())
                        End Using

                        Dim triggerTests As (Sql As String, ParamName As String, ParamValue As Long)() = {
                            ("UPDATE Acc_TamperAuditLog SET TamperKind = 'Mutated' WHERE Id = @id;", "@id", tamperId),
                            ("DELETE FROM Acc_TamperAuditLog WHERE Id = @id;", "@id", tamperId),
                            ("UPDATE Pos_OfficialReceipts SET TotalAmount = 0 WHERE Id = @id;", "@id", receiptId),
                            ("DELETE FROM Pos_OfficialReceipts WHERE Id = @id;", "@id", receiptId),
                            ("UPDATE Pos_ReceiptIntegrity SET CanonicalPayload = 'tampered' WHERE Id = @id;", "@id", integrityId),
                            ("DELETE FROM Pos_ReceiptIntegrity WHERE Id = @id;", "@id", integrityId)
                        }

                        For Each testCase In triggerTests
                            Dim ex As MySqlException = Await Assert.ThrowsAsync(Of MySqlException)(
                                Async Function() As Task
                                    Using cmd As MySqlCommand = conn.CreateCommand()
                                        cmd.Transaction = tx
                                        cmd.CommandText = testCase.Sql
                                        cmd.Parameters.AddWithValue(testCase.ParamName, testCase.ParamValue)
                                        Await cmd.ExecuteNonQueryAsync()
                                    End Using
                                End Function)
                            Assert.Equal("45000", ex.SqlState)
                            Assert.Equal(1644, ex.Number)
                        Next
                    Finally
                        tx.Rollback()
                    End Try
                End Using
            End Using
        End Function

        <Fact>
        Public Async Function GlAndChartOfAccountsTriggers_RaiseSqlState45000OnMutation() As Task
            Dim adminFactory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_ADMIN"))
            Using conn As MySqlConnection = Await adminFactory.OpenConnectionAsync()
                Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                    Try
                        Dim periodId As Long
                        Using fpCmd As MySqlCommand = conn.CreateCommand()
                            fpCmd.Transaction = tx
                            fpCmd.CommandText = "SELECT Id FROM Acc_FinancialPeriods WHERE PeriodType = 'Monthly' ORDER BY StartDate ASC LIMIT 1;"
                            periodId = Convert.ToInt64(Await fpCmd.ExecuteScalarAsync())
                        End Using

                        Dim jeId As Long
                        Using insJe As MySqlCommand = conn.CreateCommand()
                            insJe.Transaction = tx
                            insJe.CommandText =
                                "INSERT INTO Acc_JournalEntries " &
                                "(JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt) " &
                                "VALUES ('JE-ACC-2026-99999', 3, 'VISTA.Accounting', 'TEST-TRG', @pid, UTC_TIMESTAMP(6), 'Trigger Test', 'accountant', UTC_TIMESTAMP(6)); " &
                                "SELECT LAST_INSERT_ID();"
                            insJe.Parameters.AddWithValue("@pid", periodId)
                            jeId = Convert.ToInt64(Await insJe.ExecuteScalarAsync())
                        End Using

                        Dim jlId As Long
                        Using insJl As MySqlCommand = conn.CreateCommand()
                            insJl.Transaction = tx
                            insJl.CommandText =
                                "INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) " &
                                "VALUES (@jeId, '1010', 100.00, 0.00, 'Line 1'); SELECT LAST_INSERT_ID();"
                            insJl.Parameters.AddWithValue("@jeId", jeId)
                            jlId = Convert.ToInt64(Await insJl.ExecuteScalarAsync())
                        End Using

                        Dim triggerTests As (Sql As String, ParamName As String, ParamValue As Object)() = {
                            ("UPDATE Acc_JournalEntries SET Description = 'Mutated' WHERE Id = @id;", "@id", jeId),
                            ("DELETE FROM Acc_JournalEntries WHERE Id = @id;", "@id", jeId),
                            ("UPDATE Acc_JournalEntryLines SET Debit = 0.00 WHERE Id = @id;", "@id", jlId),
                            ("DELETE FROM Acc_JournalEntryLines WHERE Id = @id;", "@id", jlId),
                            ("UPDATE Acc_ChartOfAccounts SET IsActive = 0 WHERE AccountCode = @code;", "@code", "1010"),
                            ("DELETE FROM Acc_ChartOfAccounts WHERE AccountCode = @code;", "@code", "1010")
                        }

                        For Each testCase In triggerTests
                            Dim ex As MySqlException = Await Assert.ThrowsAsync(Of MySqlException)(
                                Async Function() As Task
                                    Using cmd As MySqlCommand = conn.CreateCommand()
                                        cmd.Transaction = tx
                                        cmd.CommandText = testCase.Sql
                                        cmd.Parameters.AddWithValue(testCase.ParamName, testCase.ParamValue)
                                        Await cmd.ExecuteNonQueryAsync()
                                    End Using
                                End Function)
                            Assert.Equal("45000", ex.SqlState)
                            Assert.Equal(1644, ex.Number)
                        Next
                    Finally
                        tx.Rollback()
                    End Try
                End Using
            End Using
        End Function

        <Fact>
        Public Async Function ActivityLogTriggers_RaiseSqlState45000OnUpdateAndDelete() As Task
            Dim adminFactory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_ADMIN"))
            Using conn As MySqlConnection = Await adminFactory.OpenConnectionAsync()
                Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                    Try
                        Dim logId As Long
                        Using ins As MySqlCommand = conn.CreateCommand()
                            ins.Transaction = tx
                            ins.CommandText =
                                "INSERT INTO Sys_ActivityLogs (OccurredAt, SourceApp, Username, ActionType, Summary, MachineName, IsSuccess) " &
                                "VALUES (UTC_TIMESTAMP(6), 'VISTA.Accounting', 'superadmin', 'TEST_PROBE', 'Trigger probe', 'TESTHOST', 1); SELECT LAST_INSERT_ID();"
                            logId = Convert.ToInt64(Await ins.ExecuteScalarAsync())
                        End Using

                        For Each sql As String In {
                            "UPDATE Sys_ActivityLogs SET Summary = 'Tamper' WHERE Id = @id;",
                            "DELETE FROM Sys_ActivityLogs WHERE Id = @id;"
                        }
                            Dim ex As MySqlException = Await Assert.ThrowsAsync(Of MySqlException)(
                                Async Function() As Task
                                    Using cmd As MySqlCommand = conn.CreateCommand()
                                        cmd.Transaction = tx
                                        cmd.CommandText = sql
                                        cmd.Parameters.AddWithValue("@id", logId)
                                        Await cmd.ExecuteNonQueryAsync()
                                    End Using
                                End Function)
                            Assert.Equal("45000", ex.SqlState)
                            Assert.Equal(1644, ex.Number)
                        Next
                    Finally
                        tx.Rollback()
                    End Try
                End Using
            End Using
        End Function

        Private Shared Async Function ScalarCountAsync(conn As MySqlConnection, sql As String) As Task(Of Long)
            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.CommandText = sql
                Return Convert.ToInt64(Await cmd.ExecuteScalarAsync())
            End Using
        End Function
    End Class
End Namespace
