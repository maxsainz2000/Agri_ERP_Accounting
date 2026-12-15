Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Diagnostics
Imports System.Globalization
Imports System.IO
Imports System.Text
Imports MySqlConnector
Imports VISTA.Accounting.Calculators
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Exporting
Imports VISTA.Accounting.Repositories
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports Xunit
Imports Xunit.Abstractions
Imports Xunit.Sdk

<Assembly: TestCollectionOrderer("VISTA.Accounting.Tests.Database.PriorityCollectionOrderer", "VISTA.Accounting.Tests")>

Namespace Database
    Public NotInheritable Class PriorityCollectionOrderer
        Implements ITestCollectionOrderer

        Public Function OrderTestCollections(testCollections As IEnumerable(Of ITestCollection)) As IEnumerable(Of ITestCollection) Implements ITestCollectionOrderer.OrderTestCollections
            Return testCollections.OrderBy(Function(c) If(c.DisplayName.EndsWith("AccountingDbContractTests", StringComparison.Ordinal), 0, 1))
        End Function
    End Class

    <Trait("Category", "CUJ")>
    <Collection("SessionContext")>
    Public Class AccountingCujTests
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

        Private Shared Sub SignIn(role As UserRole, userId As Integer, username As String)
            SessionContext.InitializeSession(userId, username, role, PermissionCodes.AllCodes)
        End Sub

        Private Shared Function CreateServices(connStr As String) As (
            Dashboard As FinancialDashboardService,
            Income As IncomeStatementService,
            Vat As VatReportingService,
            Audit As ReceiptChainAuditService,
            UserAdmin As UserAdministrationService,
            Gl As GeneralLedgerService,
            Statements As FinancialStatementsService)

            Dim factory As New DbConnectionFactory(connStr)
            Dim txRunner As New MySqlAccountingTransactionRunner(factory)
            Dim ledgerStore As New LedgerAndPeriodStore(factory)
            Dim vatStore As New VatReportingStore(factory)
            Dim auditStore As New TamperAuditStore(factory)
            Dim userStore As New UserAdministrationStore(factory)
            Dim glStore As New GeneralLedgerStore(factory)
            Return (
                New FinancialDashboardService(ledgerStore, vatStore, glStore),
                New IncomeStatementService(txRunner, ledgerStore, glStore),
                New VatReportingService(txRunner, vatStore, glStore),
                New ReceiptChainAuditService(auditStore),
                New UserAdministrationService(userStore),
                New GeneralLedgerService(txRunner, glStore),
                New FinancialStatementsService(glStore))
        End Function

        Private Shared Sub RestoreNonReceiptBaseline(adminConnStr As String)
            Using conn As New MySqlConnection(adminConnStr)
                conn.Open()
                Using fkOff As MySqlCommand = conn.CreateCommand()
                    fkOff.CommandText = "SET FOREIGN_KEY_CHECKS = 0;"
                    fkOff.ExecuteNonQuery()
                End Using
                Try
                    Dim truncates As String() = {
                        "TRUNCATE TABLE Pur_VendorReturnLines;",
                        "TRUNCATE TABLE Pur_VendorReturns;",
                        "TRUNCATE TABLE Acc_JournalEntryLines;",
                        "TRUNCATE TABLE Acc_JournalEntries;"
                    }
                    For Each sql As String In truncates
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
                    "UPDATE Acc_JournalSequences SET NextValue = 1;",
                    "DELETE FROM Acc_VatReturnLines;",
                    "DELETE FROM Acc_VatReturns;",
                    "DELETE FROM Acc_ExpenseRecords;",
                    "DELETE FROM Acc_RevenueRecords;",
                    "DELETE FROM Pos_PaymentIntents;",
                    "DELETE FROM Pos_CashierShifts;",
                    "DELETE FROM Pur_RestockRequests;",
                    "DELETE FROM Pur_GoodsReceiptLines;",
                    "DELETE FROM Pur_GoodsReceipts;",
                    "DELETE FROM Pur_AccountsPayablePayments;",
                    "DELETE FROM Pur_AccountsPayable;",
                    "DELETE FROM Pur_PurchaseOrderLines;",
                    "DELETE FROM Pur_PurchaseOrders;",
                    "DELETE FROM Inv_StockBatches;",
                    "DELETE FROM Inv_StockAlertConfigs WHERE Id > 0;",
                    "DELETE FROM Pos_SalesTransactionLines WHERE TransactionId NOT IN (SELECT TransactionId FROM Pos_OfficialReceipts);",
                    "DELETE FROM Pos_SalesTransactions WHERE Id NOT IN (SELECT TransactionId FROM Pos_OfficialReceipts);",
                    "DELETE FROM Acc_FinancialPeriods WHERE StartDate < '2025-12-31 16:00:00.000000' OR StartDate >= '2030-12-31 16:00:00.000000';",
                    "UPDATE Acc_FinancialPeriods SET IsClosed = 0, ModifiedBy = NULL, ModifiedAt = NULL, RowVersion = 1 WHERE PeriodType = 'Monthly';",
                    "DELETE FROM Pos_CreditAccounts WHERE Id > 3;",
                    "UPDATE Pos_CreditAccounts SET CurrentBalance = 0.0000, TotalCreditExtended = 0.0000, TotalPaymentsReceived = 0.0000, IsBlocked = 0, LastTransactionDate = NULL, IsDeleted = 0, RowVersion = 1 WHERE Id BETWEEN 1 AND 3;",
                    "UPDATE Pos_VatConfiguration SET IsVatRegistered = 0, VatRate = 0.1200, NonVatPercentageTaxRate = 0.0300, EffectiveFrom = '2026-01-01 00:00:00.000000', BusinessTIN = NULL, BusinessName = 'Villon Farm Supply', BusinessAddress = NULL, RowVersion = 1 WHERE Id = 1;",
                    "DELETE FROM Sys_UserAccounts WHERE Id > 7;",
                    "UPDATE Sys_UserAccounts SET FailedLoginAttempts = 0, LockedUntil = NULL, IsActive = 1, LastPasswordChangeAt = NULL, RowVersion = 1 WHERE Id BETWEEN 1 AND 7;",
                    "UPDATE Sys_RolePermissions SET IsAllowed = 1 WHERE Role = 7 AND PermissionId IN (19, 21, 23, 24, 25, 26, 29, 30, 31, 32);"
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
        Public Async Function Cuj1_ProfitAndLossReconciliation_OperatingExpense_PeriodClose_AndExports() As Task
            Dim adminConn As String = RequireConn("VISTA_TEST_CONN_ADMIN")
            Dim accConn As String = RequireConn("VISTA_TEST_CONN_ACC")
            Dim svcs = CreateServices(accConn)

            Try
                RestoreNonReceiptBaseline(adminConn)

                Using conn As New MySqlConnection(adminConn)
                    conn.Open()
                    Dim novUtc As New DateTime(2026, 11, 10, 4, 0, 0, DateTimeKind.Utc)
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText =
                            "INSERT INTO Pos_SalesTransactions (TransactionNumber, TerminalId, TransactionDate, PaymentMethod, SubTotal, DiscountAmount, VatAmount, TotalAmount, AmountTendered, ChangeAmount, IsVoided, CreatedBy, CreatedAt) " &
                            "VALUES ('TX-CUJ1-01', 'POS-01', @dt, 1, 2500.0000, 100.0000, 136.8000, 2400.0000, 2400.0000, 0.0000, 0, 'cashier', @dt); " &
                            "SELECT LAST_INSERT_ID();"
                        cmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = novUtc
                        Dim txId As Integer = Convert.ToInt32(cmd.ExecuteScalar())

                        Using revCmd As MySqlCommand = conn.CreateCommand()
                            revCmd.CommandText =
                                "INSERT INTO Acc_RevenueRecords (RecordDate, SourceTransactionId, PaymentMethod, ProductId, ProductName, QuantitySold, GrossAmount, DiscountAmount, NetAmount, VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, VatTreatment, COGS, GrossProfit, SourceApp, CreatedBy, CreatedAt) VALUES " &
                                "(@dt, @txId, 1, 1, 'FERT-001', 1, 1376.8000, 100.0000, 1276.8000, 1140.0000, 0.0000, 0.0000, 136.8000, 0, 1000.0000, 140.0000, 'VISTA.PointOfSale', 'cashier', @dt), " &
                                "(@dt, @txId, 1, 11, 'SEED-001', 1, 623.2000, 0.0000, 623.2000, 0.0000, 623.2000, 0.0000, 0.0000, 1, 500.0000, 123.2000, 'VISTA.PointOfSale', 'cashier', @dt), " &
                                "(@dt, @txId, 1, 12, 'SEED-002', 1, 500.0000, 0.0000, 500.0000, 0.0000, 500.0000, 0.0000, 0.0000, 1, 400.0000, 100.0000, 'VISTA.PointOfSale', 'cashier', @dt), " &
                                "(@dt, @txId, 1, 1, 'FERT-001', -1, -1276.8000, 0.0000, -1276.8000, -1140.0000, 0.0000, 0.0000, -136.8000, 0, -1000.0000, -140.0000, 'VISTA.PointOfSale', 'cashier', @dt), " &
                                "(@dt, @txId, 1, 12, 'SEED-002', -1, -500.0000, 0.0000, -500.0000, 0.0000, -500.0000, 0.0000, 0.0000, 1, -400.0000, -100.0000, 'VISTA.PointOfSale', 'manager', @dt);"
                            revCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = novUtc
                            revCmd.Parameters.AddWithValue("@txId", txId)
                            revCmd.ExecuteNonQuery()
                        End Using

                        Using expCmd As MySqlCommand = conn.CreateCommand()
                            expCmd.CommandText =
                                "INSERT INTO Acc_ExpenseRecords (RecordDate, Category, Description, Amount, SourceApp, SourceReferenceId, CreatedBy, CreatedAt) " &
                                "VALUES (@dt, 'Shrinkage', 'Expired batch write-off', 600.0000, 'VISTA.Inventory', 1, 'inv_clerk', @dt);"
                            expCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = novUtc
                            expCmd.ExecuteNonQuery()
                        End Using

                        ' Seed matching operational GL entries for the synthetic Nov 2026 POS/Inventory sub-ledger rows
                        Using fpCmd As MySqlCommand = conn.CreateCommand()
                            fpCmd.CommandText = "SELECT Id FROM Acc_FinancialPeriods WHERE PeriodType = 'Monthly' AND StartDate <= @dt AND EndDate > @dt LIMIT 1;"
                            fpCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = novUtc
                            Dim novPid As Integer = Convert.ToInt32(fpCmd.ExecuteScalar())

                            Using jeOpenCmd As MySqlCommand = conn.CreateCommand()
                                jeOpenCmd.CommandText =
                                    "INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt) " &
                                    "VALUES ('JE-ACC-2026-9000', 1, 'VISTA.Accounting', 'OPEN-CUJ1', @pid, @dt, 'CUJ1 Opening Inventory', 'accountant', @dt); SELECT LAST_INSERT_ID();"
                                jeOpenCmd.Parameters.AddWithValue("@pid", novPid)
                                jeOpenCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = novUtc
                                Dim openJeId As Integer = Convert.ToInt32(jeOpenCmd.ExecuteScalar())

                                Using jlOpenCmd As MySqlCommand = conn.CreateCommand()
                                    jlOpenCmd.CommandText =
                                        "INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES " &
                                        "(@jeId, '1200', 2000.00, 0.00, 'Opening Inventory'), " &
                                        "(@jeId, '3010', 0.00, 2000.00, 'Owner Capital');"
                                    jlOpenCmd.Parameters.AddWithValue("@jeId", openJeId)
                                    jlOpenCmd.ExecuteNonQuery()
                                End Using
                            End Using

                            Using batchCmd As MySqlCommand = conn.CreateCommand()
                                batchCmd.CommandText =
                                    "INSERT INTO Inv_StockBatches (ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, SourceApp, CreatedBy, CreatedAt, RowVersion) " &
                                    "VALUES (11, 4, 1, 900.0000, 2000.00, 900.00, @dt, 'VISTA.Procurement', 'p_clerk', @dt, 1);"
                                batchCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = novUtc
                                batchCmd.ExecuteNonQuery()
                            End Using

                            Using jeCmd As MySqlCommand = conn.CreateCommand()
                                jeCmd.CommandText =
                                    "INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt) " &
                                    "VALUES ('JE-POS-2026-9001', 2, 'VISTA.PointOfSale', 'TX-CUJ1-01', @pid, @dt, 'CUJ1 POS net sale', 'cashier', @dt); SELECT LAST_INSERT_ID();"
                                jeCmd.Parameters.AddWithValue("@pid", novPid)
                                jeCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = novUtc
                                Dim posJeId As Integer = Convert.ToInt32(jeCmd.ExecuteScalar())

                                Using jlCmd As MySqlCommand = conn.CreateCommand()
                                    jlCmd.CommandText =
                                        "INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES " &
                                        "(@jeId, '1010', 623.20, 0.00, 'Net cash'), " &
                                        "(@jeId, '4010', 0.00, 623.20, 'Net sales'), " &
                                        "(@jeId, '5010', 500.00, 0.00, 'Net COGS'), " &
                                        "(@jeId, '1200', 0.00, 500.00, 'Net inventory');"
                                    jlCmd.Parameters.AddWithValue("@jeId", posJeId)
                                    jlCmd.ExecuteNonQuery()
                                End Using
                            End Using

                            Using jeInvCmd As MySqlCommand = conn.CreateCommand()
                                jeInvCmd.CommandText =
                                    "INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt) " &
                                    "VALUES ('JE-INV-2026-9001', 2, 'VISTA.Inventory', 'EXP-WRITEOFF-1', @pid, @dt, 'CUJ1 Shrinkage', 'inv_clerk', @dt); SELECT LAST_INSERT_ID();"
                                jeInvCmd.Parameters.AddWithValue("@pid", novPid)
                                jeInvCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = novUtc
                                Dim invJeId As Integer = Convert.ToInt32(jeInvCmd.ExecuteScalar())

                                Using jlInvCmd As MySqlCommand = conn.CreateCommand()
                                    jlInvCmd.CommandText =
                                        "INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES " &
                                        "(@jeId, '5020', 600.00, 0.00, 'Shrinkage'), " &
                                        "(@jeId, '1200', 0.00, 600.00, 'Inventory');"
                                    jlInvCmd.Parameters.AddWithValue("@jeId", invJeId)
                                    jlInvCmd.ExecuteNonQuery()
                                End Using
                            End Using
                        End Using
                    End Using
                End Using

                SignIn(UserRole.Accountant, 7, "accountant")
                Dim beforeExp = Await svcs.Income.GetIncomeStatementAsync(ReportPeriodScope.Monthly, 2026, 11)
                Assert.Equal(2500.00D, beforeExp.GrossSales)
                Assert.Equal(100.00D, beforeExp.SalesDiscounts)
                Assert.Equal(1776.80D, beforeExp.ReturnAndVoidReversals)
                Assert.Equal(0.00D, beforeExp.TotalOutputVat)
                Assert.Equal(623.20D, beforeExp.NetSalesExVat)
                Assert.Equal(500.00D, beforeExp.TotalCOGS)
                Assert.Equal(123.20D, beforeExp.GrossMargin)
                Assert.Equal(600.00D, beforeExp.ShrinkageExpenses)
                Assert.Equal(-476.80D, beforeExp.NetIncome)

                Dim expId As Integer = Await svcs.Income.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {
                    .RecordDateManila = New Date(2026, 11, 15),
                    .Description = "November electric utility bill",
                    .Amount = 200.00D
                })
                Assert.True(expId > 0)

                Dim expJournals = Await svcs.Gl.GetJournalEntriesAsync(New JournalEntryFilter() With {.SearchText = $"EXP-{expId}"})
                Assert.Single(expJournals)
                Assert.Equal(200.00D, expJournals(0).TotalDebit)

                Dim afterExp = Await svcs.Income.GetIncomeStatementAsync(ReportPeriodScope.Monthly, 2026, 11)
                Assert.Equal(200.00D, afterExp.OperatingExpenses)
                Assert.Equal(800.00D, afterExp.TotalExpenses)
                Assert.Equal(-676.80D, afterExp.NetIncome)
                Assert.Equal(19.7689D, afterExp.ProductMargins(0).MarginPercent)

                Dim allExpenses = Await svcs.Income.GetExpenseRecordsAsync(ReportPeriodScope.Monthly, 2026, 11, ExpenseCategoryFilter.All, limit:=Nothing)
                Dim seller = Await svcs.Vat.GetVatConfigurationAsync()
                Dim csv = CsvReportExporter.ExportIncomeStatementCsv(afterExp, allExpenses, seller)
                Assert.Equal(&HEF, csv(0))
                Assert.Contains("November electric utility bill", Encoding.UTF8.GetString(csv))
                Dim pdf = QuestPdfReportExporter.GenerateIncomeStatementPdf(afterExp, allExpenses, seller)
                Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf.PdfBytes, 0, 5))

                Dim periods = Await svcs.Income.GetFinancialPeriodsAsync()
                Dim novPeriod = periods.First(Function(p) AccountingDateNormalization.ToManilaDateTime(p.StartDate).Year = 2026 AndAlso AccountingDateNormalization.ToManilaDateTime(p.StartDate).Month = 11)
                Dim closed = Await svcs.Income.CloseFinancialPeriodAsync(New CloseFinancialPeriodRequest() With {.PeriodId = novPeriod.Id, .ExpectedRowVersion = novPeriod.RowVersion})
                Assert.True(closed.IsClosed)

                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svcs.Income.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {
                    .RecordDateManila = New Date(2026, 11, 20),
                    .Description = "Blocked closed period",
                    .Amount = 50D
                }))
            Finally
                RestoreNonReceiptBaseline(adminConn)
            End Try
        End Function

        <Fact>
        Public Async Function Cuj2_BirTaxReturns_2550M_2550Q_2551Q_Filing_Amendments_AndRelief() As Task
            Dim adminConn As String = RequireConn("VISTA_TEST_CONN_ADMIN")
            Dim accConn As String = RequireConn("VISTA_TEST_CONN_ACC")
            Dim svcs = CreateServices(accConn)

            Try
                RestoreNonReceiptBaseline(adminConn)

                Using conn As New MySqlConnection(adminConn)
                    conn.Open()
                    Using cfgCmd As MySqlCommand = conn.CreateCommand()
                        cfgCmd.CommandText = "UPDATE Pos_VatConfiguration SET IsVatRegistered = 1, EffectiveFrom = '2026-10-01 00:00:00.000000' WHERE Id = 1;"
                        cfgCmd.ExecuteNonQuery()
                    End Using

                    Dim novUtc As New DateTime(2026, 11, 10, 4, 0, 0, DateTimeKind.Utc)
                    Using poCmd As MySqlCommand = conn.CreateCommand()
                        poCmd.CommandText =
                            "INSERT INTO Pur_PurchaseOrders (OrderNumber, VendorId, Status, OrderDate, TotalAmount, CreatedBy, CreatedAt) " &
                            "VALUES ('PO-CUJ2-01', 1, 4, @dt, 11200.0000, 'p_clerk', @dt); SELECT LAST_INSERT_ID();"
                        poCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = novUtc
                        Dim poId As Integer = Convert.ToInt32(poCmd.ExecuteScalar())

                        Using grCmd As MySqlCommand = conn.CreateCommand()
                            grCmd.CommandText =
                                "INSERT INTO Pur_GoodsReceipts (PurchaseOrderId, ReceiptNumber, ReceivedDate, CreatedBy, CreatedAt) " &
                                "VALUES (@poId, 'GR-2026-0001', @dt, 'p_clerk', @dt); SELECT LAST_INSERT_ID();"
                            grCmd.Parameters.AddWithValue("@poId", poId)
                            grCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = novUtc
                            Dim grId As Integer = Convert.ToInt32(grCmd.ExecuteScalar())

                            Using grlCmd As MySqlCommand = conn.CreateCommand()
                                grlCmd.CommandText =
                                    "INSERT INTO Pur_GoodsReceiptLines (GoodsReceiptId, ProductId, ProductName, QuantityOrdered, QuantityReceived, UnitCost, VatClassification, VatableSales, VatAmount, CreatedBy, CreatedAt) " &
                                    "VALUES (@grId, 1, 'FERT-001', 10, 10, 1000.0000, 0, 10000.0000, 1200.0000, 'p_clerk', @dt);"
                                grlCmd.Parameters.AddWithValue("@grId", grId)
                                grlCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = novUtc
                                grlCmd.ExecuteNonQuery()
                            End Using
                        End Using
                    End Using

                    Using txCmd As MySqlCommand = conn.CreateCommand()
                        txCmd.CommandText =
                            "INSERT INTO Pos_SalesTransactions (TransactionNumber, TerminalId, TransactionDate, PaymentMethod, SubTotal, DiscountAmount, VatAmount, TotalAmount, AmountTendered, ChangeAmount, IsVoided, IsVatRegisteredSnapshot, CreatedBy, CreatedAt) " &
                            "VALUES ('TX-CUJ2-01', 'POS-01', @dt, 1, 1900.0000, 0.0000, 136.8000, 1900.0000, 1900.0000, 0.0000, 0, 1, 'cashier', @dt); SELECT LAST_INSERT_ID();"
                        txCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = novUtc
                        Dim txId As Integer = Convert.ToInt32(txCmd.ExecuteScalar())

                        Using revCmd As MySqlCommand = conn.CreateCommand()
                            revCmd.CommandText =
                                "INSERT INTO Acc_RevenueRecords (RecordDate, SourceTransactionId, PaymentMethod, ProductId, ProductName, QuantitySold, GrossAmount, DiscountAmount, NetAmount, VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, VatTreatment, COGS, GrossProfit, SourceApp, CreatedBy, CreatedAt) VALUES " &
                                "(@dt, @txId, 1, 1, 'FERT-001', 1, 1276.8000, 0.0000, 1276.8000, 1140.0000, 0.0000, 0.0000, 136.8000, 0, 1000.0000, 140.0000, 'VISTA.PointOfSale', 'cashier', @dt), " &
                                "(@dt, @txId, 1, 11, 'SEED-001', 1, 623.2000, 0.0000, 623.2000, 0.0000, 623.2000, 0.0000, 0.0000, 1, 500.0000, 123.2000, 'VISTA.PointOfSale', 'cashier', @dt);"
                            revCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = novUtc
                            revCmd.Parameters.AddWithValue("@txId", txId)
                            revCmd.ExecuteNonQuery()
                        End Using
                    End Using
                End Using

                SignIn(UserRole.Accountant, 7, "accountant")
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svcs.Vat.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 4, .FormType = BirFormType.Form2551Q}))

                Dim gen2550M = Await svcs.Vat.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 11, .FormType = BirFormType.Form2550M})
                Assert.Equal(1140.00D, gen2550M.TotalVatableSales)
                Assert.Equal(623.20D, gen2550M.TotalVatExemptSales)
                Assert.Equal(136.80D, gen2550M.TotalOutputVat)
                Assert.Equal(10000.00D, gen2550M.TotalVatablePurchases)
                Assert.Equal(1200.00D, gen2550M.TotalInputVat)
                Assert.Equal(-1063.20D, gen2550M.VatPayable)

                ' Live in-place regeneration of 2550M before filing
                Dim regen2550M = Await svcs.Vat.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 11, .FormType = BirFormType.Form2550M})
                Assert.Equal(gen2550M.Id, regen2550M.Id)
                Assert.Equal(gen2550M.RowVersion + 1UL, regen2550M.RowVersion)

                Dim filed = Await svcs.Vat.FileReturnAsync(New FileVatReturnRequest() With {.VatReturnId = regen2550M.Id, .ExpectedRowVersion = regen2550M.RowVersion})
                Assert.Equal(VatFilingStatus.Filed, filed.FilingStatus)
                Dim vat2550MGl = Await svcs.Gl.GetJournalEntriesAsync(New JournalEntryFilter() With {.SearchText = "VAT-2550M-2026-11"})
                Assert.Single(vat2550MGl)

                Dim amended = Await svcs.Vat.AmendReturnAsync(New AmendVatReturnRequest() With {.SourceVatReturnId = filed.Id})
                Assert.Equal(1, amended.AmendmentNumber)
                Assert.Equal(VatFilingStatus.Amended, amended.FilingStatus)
                Dim amendGl = Await svcs.Gl.GetJournalEntriesAsync(New JournalEntryFilter() With {.SearchText = "VAT-2550M-2026-11"})
                Assert.Contains(amendGl, Function(j) j.SourceReference = "VAT-2550M-2026-11-REV1")
                Assert.Contains(amendGl, Function(j) j.SourceReference = "VAT-2550M-2026-11-A1")

                ' Seed 505 additional Q4 revenue lines (Oct/Dec) so 2550Q exceeds 500-row UI cap and proves SQL monthly-subtotal decoupling
                Using conn As New MySqlConnection(adminConn)
                    conn.Open()
                    Using txCmd As MySqlCommand = conn.CreateCommand()
                        txCmd.CommandText = "SELECT Id FROM Pos_SalesTransactions WHERE TransactionNumber = 'TX-CUJ2-01' LIMIT 1;"
                        Dim txId As Integer = Convert.ToInt32(txCmd.ExecuteScalar())
                        Dim octUtc As New DateTime(2026, 10, 5, 4, 0, 0, DateTimeKind.Utc)
                        Dim decUtc As New DateTime(2026, 12, 5, 4, 0, 0, DateTimeKind.Utc)
                        Dim sb As New StringBuilder(
                            "INSERT INTO Acc_RevenueRecords (RecordDate, SourceTransactionId, PaymentMethod, ProductId, ProductName, QuantitySold, GrossAmount, DiscountAmount, NetAmount, VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, VatTreatment, COGS, GrossProfit, SourceApp, CreatedBy, CreatedAt) VALUES ")
                        For idx As Integer = 1 To 505
                            Dim dtStr As String = If(idx <= 250, octUtc.ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture), decUtc.ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture))
                            If idx > 1 Then sb.Append(", ")
                            sb.Append($"('{dtStr}', {txId}, 1, 1, 'FERT-001', 1, 11.2000, 0.0000, 11.2000, 10.0000, 0.0000, 0.0000, 1.2000, 0, 8.0000, 2.0000, 'VISTA.PointOfSale', 'cashier', '{dtStr}')")
                        Next
                        sb.Append(";")
                        Using bulkCmd As MySqlCommand = conn.CreateCommand()
                            bulkCmd.CommandText = sb.ToString()
                            bulkCmd.ExecuteNonQuery()
                        End Using
                    End Using
                End Using

                Dim gen2550Q = Await svcs.Vat.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 4, .FormType = BirFormType.Form2550Q})
                Assert.Equal(3, gen2550Q.MonthlySubtotals.Count)
                Assert.Equal(2500.00D, gen2550Q.MonthlySubtotals(0).VatableSales)
                Assert.Equal(2550.00D, gen2550Q.MonthlySubtotals(2).VatableSales)
                Dim qtrLoaded = Await svcs.Vat.GetReturnWithLinesAsync(gen2550Q.Id, lineLimit:=500)
                Assert.Equal(500, qtrLoaded.Lines.Count)
                Assert.True(qtrLoaded.TotalLineCount > 505)
                Assert.Equal(2550.00D, qtrLoaded.MonthlySubtotals(2).VatableSales)

                ' File 2550Q -> must clear ONLY Oct & Dec (606.00 Output VAT), skipping Nov already cleared by 2550M
                Dim filed2550Q = Await svcs.Vat.FileReturnAsync(New FileVatReturnRequest() With {.VatReturnId = gen2550Q.Id, .ExpectedRowVersion = gen2550Q.RowVersion})
                Assert.Equal(VatFilingStatus.Filed, filed2550Q.FilingStatus)
                Dim q4Gl = Await svcs.Gl.GetJournalEntriesAsync(New JournalEntryFilter() With {.SearchText = "VAT-2550Q-2026-Q4"})
                Assert.Single(q4Gl)
                Assert.Equal(606.00D, q4Gl(0).TotalDebit)

                Dim sls = Await svcs.Vat.GetVatReliefAsync(VatReliefType.SalesSls, 2026, 11, includeAllLines:=True)
                Assert.Equal(2, sls.TotalLineCount)
                Dim slp = Await svcs.Vat.GetVatReliefAsync(VatReliefType.PurchasesSlp, 2026, 11, includeAllLines:=True)
                Assert.Equal(1, slp.TotalLineCount)

                ' Non-VAT 2551Q fixture
                Using conn As New MySqlConnection(adminConn)
                    conn.Open()
                    Using cfgCmd As MySqlCommand = conn.CreateCommand()
                        cfgCmd.CommandText = "UPDATE Pos_VatConfiguration SET IsVatRegistered = 0 WHERE Id = 1;"
                        cfgCmd.ExecuteNonQuery()
                    End Using
                    Dim q3Utc As New DateTime(2026, 8, 15, 4, 0, 0, DateTimeKind.Utc)
                    Using txCmd As MySqlCommand = conn.CreateCommand()
                        txCmd.CommandText =
                            "INSERT INTO Pos_SalesTransactions (TransactionNumber, TerminalId, TransactionDate, PaymentMethod, SubTotal, DiscountAmount, VatAmount, TotalAmount, AmountTendered, ChangeAmount, IsVoided, IsVatRegisteredSnapshot, CreatedBy, CreatedAt) " &
                            "VALUES ('TX-CUJ2-Q3', 'POS-01', @dt, 1, 10000.0000, 0.0000, 0.0000, 10000.0000, 10000.0000, 0.0000, 0, 0, 'cashier', @dt); SELECT LAST_INSERT_ID();"
                        txCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = q3Utc
                        Dim txId As Integer = Convert.ToInt32(txCmd.ExecuteScalar())
                        Using revCmd As MySqlCommand = conn.CreateCommand()
                            revCmd.CommandText =
                                "INSERT INTO Acc_RevenueRecords (RecordDate, SourceTransactionId, PaymentMethod, ProductId, ProductName, QuantitySold, GrossAmount, DiscountAmount, NetAmount, VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, VatTreatment, COGS, GrossProfit, SourceApp, CreatedBy, CreatedAt) " &
                                "VALUES (@dt, @txId, 1, 11, 'SEED-001', 10, 10000.0000, 0.0000, 10000.0000, 0.0000, 10000.0000, 0.0000, 0.0000, 1, 8000.0000, 2000.0000, 'VISTA.PointOfSale', 'cashier', @dt);"
                            revCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = q3Utc
                            revCmd.Parameters.AddWithValue("@txId", txId)
                            revCmd.ExecuteNonQuery()
                        End Using
                    End Using
                End Using

                ' Non-VAT rejections: 2550M / 2550Q rejected when IsVatRegistered = False; 2551Q rejected on VAT-bearing sales (Q4)
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svcs.Vat.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 8, .FormType = BirFormType.Form2550M}))
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svcs.Vat.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 3, .FormType = BirFormType.Form2550Q}))
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svcs.Vat.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 4, .FormType = BirFormType.Form2551Q}))

                Dim gen2551Q = Await svcs.Vat.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 3, .FormType = BirFormType.Form2551Q})
                Assert.Equal(10000.00D, gen2551Q.TotalVatExemptSales)
                Assert.Equal(300.00D, gen2551Q.VatPayable)
                Dim filed2551Q = Await svcs.Vat.FileReturnAsync(New FileVatReturnRequest() With {.VatReturnId = gen2551Q.Id, .ExpectedRowVersion = gen2551Q.RowVersion})
                Assert.Equal(VatFilingStatus.Filed, filed2551Q.FilingStatus)
                Dim q3PctGl = Await svcs.Gl.GetJournalEntriesAsync(New JournalEntryFilter() With {.SearchText = "VAT-2551Q-2026-Q3"})
                Assert.Single(q3PctGl)
                Assert.Equal(300.00D, q3PctGl(0).TotalDebit)

                Dim reloaded2551Q = Await svcs.Vat.GetReturnWithLinesAsync(filed2551Q.Id, lineLimit:=Nothing)
                Assert.NotNull(reloaded2551Q)
                Dim seller2 = Await svcs.Vat.GetVatConfigurationAsync()
                Dim csv2551QBytes = CsvReportExporter.ExportVatReturnCsv(reloaded2551Q, seller2)
                Assert.Equal(&HEF, csv2551QBytes(0))
                Assert.Equal(&HBB, csv2551QBytes(1))
                Assert.Equal(&HBF, csv2551QBytes(2))
                Dim pdf2551Q = QuestPdfReportExporter.GenerateVatReturnPdf(reloaded2551Q, seller2)
                Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf2551Q.PdfBytes, 0, 5))
            Finally
                RestoreNonReceiptBaseline(adminConn)
            End Try
        End Function

        <Fact>
        Public Async Function Cuj3_ChunkedMultiYearReceiptChainAudit_AndImmutableTamperLog() As Task
            Dim adminConn As String = RequireConn("VISTA_TEST_CONN_ADMIN")
            Dim accConn As String = RequireConn("VISTA_TEST_CONN_ACC")
            Dim svcs = CreateServices(accConn)

            Dim finalTipHash As String = New String("0"c, 64)
            Try
                RestoreNonReceiptBaseline(adminConn)

                Using conn As New MySqlConnection(adminConn)
                    conn.Open()
                    Using seqCmd As MySqlCommand = conn.CreateCommand()
                        seqCmd.CommandText = "SELECT LastIntegrityHash FROM Pos_ReceiptSequence WHERE Id = 1;"
                        finalTipHash = Convert.ToString(seqCmd.ExecuteScalar())
                    End Using

                    ' Insert 505 valid receipts in 2024 + 2 in 2025 (total 507 > 500 chunk size)
                    Using tx As MySqlTransaction = conn.BeginTransaction()
                        For i As Integer = 1 To 507
                            Dim yr As Integer = If(i <= 505, 2024, 2025)
                            Dim seq As Integer = If(i <= 505, i, i - 505)
                            Dim orNum As String = $"OR-{yr}-{seq:D4}"
                            Dim txNum As String = $"TX-CUJ3-{yr}-{seq:D4}"
                            Dim issueUtc As New DateTime(yr, 6, 1, 2, 0, 0, DateTimeKind.Utc)
                            issueUtc = issueUtc.AddMinutes(i)

                            Dim txId As Integer
                            Using insTx As MySqlCommand = conn.CreateCommand()
                                insTx.Transaction = tx
                                insTx.CommandText =
                                    "INSERT INTO Pos_SalesTransactions (TransactionNumber, TerminalId, TransactionDate, PaymentMethod, SubTotal, DiscountAmount, VatAmount, TotalAmount, AmountTendered, ChangeAmount, IsVoided, CreatedBy, CreatedAt) " &
                                    "VALUES (@tn, 'POS-01', @dt, 1, 100.0000, 0.0000, 0.0000, 100.0000, 100.0000, 0.0000, 0, 'cashier', @dt); SELECT LAST_INSERT_ID();"
                                insTx.Parameters.AddWithValue("@tn", txNum)
                                insTx.Parameters.Add("@dt", MySqlDbType.DateTime).Value = issueUtc
                                txId = Convert.ToInt32(insTx.ExecuteScalar())
                            End Using

                            Using insLine As MySqlCommand = conn.CreateCommand()
                                insLine.Transaction = tx
                                insLine.CommandText =
                                    "INSERT INTO Pos_SalesTransactionLines (TransactionId, ProductId, ProductName, Quantity, UnitPrice, DiscountAmount, LineTotal, Treatment, CreatedBy, CreatedAt) " &
                                    "VALUES (@txId, 11, 'SEED-001', 1, 100.0000, 0.0000, 100.0000, 1, 'cashier', @dt);"
                                insLine.Parameters.AddWithValue("@txId", txId)
                                insLine.Parameters.Add("@dt", MySqlDbType.DateTime).Value = issueUtc
                                insLine.ExecuteNonQuery()
                            End Using

                            Dim lines As IReadOnlyList(Of ReceiptChainLineRow) = New ReceiptChainLineRow() {
                                New ReceiptChainLineRow() With {.TransactionId = txId, .ProductId = 11, .Quantity = 1, .UnitPrice = 100D, .LineTotal = 100D}
                            }
                            Dim canonical As String = CanonicalReceiptPayloadBuilder.BuildCanonicalPayload(orNum, issueUtc, txId, Nothing, 100D, 0D, lines)
                            Dim curHash As String = CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(canonical, finalTipHash)

                            Dim rId As Long
                            Using insOr As MySqlCommand = conn.CreateCommand()
                                insOr.Transaction = tx
                                insOr.CommandText =
                                    "INSERT INTO Pos_OfficialReceipts (TransactionId, ReceiptNumber, BusinessName, IssueDate, TotalAmount, VatAmount, IsVatRegistered, IntegrityHash, CreatedBy, CreatedAt) " &
                                    "VALUES (@txId, @orNum, 'Villon Farm Supply', @dt, 100.0000, 0.0000, 0, @h, 'cashier', @dt); SELECT LAST_INSERT_ID();"
                                insOr.Parameters.AddWithValue("@txId", txId)
                                insOr.Parameters.AddWithValue("@orNum", orNum)
                                insOr.Parameters.Add("@dt", MySqlDbType.DateTime).Value = issueUtc
                                insOr.Parameters.AddWithValue("@h", curHash)
                                rId = Convert.ToInt64(insOr.ExecuteScalar())
                            End Using

                            Using insInt As MySqlCommand = conn.CreateCommand()
                                insInt.Transaction = tx
                                insInt.CommandText =
                                    "INSERT INTO Pos_ReceiptIntegrity (ReceiptId, IntegrityHash, PreviousHash, RetentionExpiresAt, CanonicalPayload, CreatedBy, CreatedAt) " &
                                    "VALUES (@rid, @h, @prev, DATE_ADD(@dt, INTERVAL 10 YEAR), @can, 'cashier', @dt);"
                                insInt.Parameters.AddWithValue("@rid", rId)
                                insInt.Parameters.AddWithValue("@h", curHash)
                                insInt.Parameters.AddWithValue("@prev", finalTipHash)
                                insInt.Parameters.Add("@dt", MySqlDbType.DateTime).Value = issueUtc
                                insInt.Parameters.AddWithValue("@can", canonical)
                                insInt.ExecuteNonQuery()
                            End Using

                            finalTipHash = curHash
                        Next
                        tx.Commit()
                    End Using
                End Using

                SignIn(UserRole.Accountant, 7, "accountant")
                Dim scan2025 = Await svcs.Audit.VerifyChainAndPersistTamperAsync(2025)
                Assert.Equal(2, scan2025.TotalReceiptsScanned)
                Assert.Equal(2, scan2025.ValidCount)
                Assert.Equal(0, scan2025.IncidentsLoggedCount)

                Dim scanAllValid = Await svcs.Audit.VerifyChainAndPersistTamperAsync(Nothing)
                Assert.True(scanAllValid.TotalReceiptsScanned >= 507)
                Assert.Equal(scanAllValid.TotalReceiptsScanned, scanAllValid.ValidCount)

                ' Now insert a tampered 2025 receipt with unique synthetic PreviousHash (ChainBreak)
                Dim brokenHash As String = New String("c"c, 64)
                Using conn As New MySqlConnection(adminConn)
                    conn.Open()
                    Dim tUtc As New DateTime(2025, 12, 31, 4, 0, 0, DateTimeKind.Utc)
                    Dim txId As Integer
                    Using insTx As MySqlCommand = conn.CreateCommand()
                        insTx.CommandText =
                            "INSERT INTO Pos_SalesTransactions (TransactionNumber, TerminalId, TransactionDate, PaymentMethod, SubTotal, DiscountAmount, VatAmount, TotalAmount, AmountTendered, ChangeAmount, IsVoided, CreatedBy, CreatedAt) " &
                            "VALUES ('TX-CUJ3-TAMPER', 'POS-01', @dt, 1, 100.0000, 0.0000, 0.0000, 100.0000, 100.0000, 0.0000, 0, 'cashier', @dt); SELECT LAST_INSERT_ID();"
                        insTx.Parameters.Add("@dt", MySqlDbType.DateTime).Value = tUtc
                        txId = Convert.ToInt32(insTx.ExecuteScalar())
                    End Using

                    Dim rId As Long
                    Using insOr As MySqlCommand = conn.CreateCommand()
                        insOr.CommandText =
                            "INSERT INTO Pos_OfficialReceipts (TransactionId, ReceiptNumber, BusinessName, IssueDate, TotalAmount, VatAmount, IsVatRegistered, IntegrityHash, CreatedBy, CreatedAt) " &
                            "VALUES (@txId, 'OR-2025-9999', 'Villon Farm Supply', @dt, 100.0000, 0.0000, 0, @h, 'cashier', @dt); SELECT LAST_INSERT_ID();"
                        insOr.Parameters.AddWithValue("@txId", txId)
                        insOr.Parameters.Add("@dt", MySqlDbType.DateTime).Value = tUtc
                        insOr.Parameters.AddWithValue("@h", brokenHash)
                        rId = Convert.ToInt64(insOr.ExecuteScalar())
                    End Using

                    Using insInt As MySqlCommand = conn.CreateCommand()
                        insInt.CommandText =
                            "INSERT INTO Pos_ReceiptIntegrity (ReceiptId, IntegrityHash, PreviousHash, RetentionExpiresAt, CanonicalPayload, CreatedBy, CreatedAt) " &
                            "VALUES (@rid, @h, @prev, DATE_ADD(@dt, INTERVAL 10 YEAR), '{}', 'cashier', @dt);"
                        insInt.Parameters.AddWithValue("@rid", rId)
                        insInt.Parameters.AddWithValue("@h", brokenHash)
                        insInt.Parameters.AddWithValue("@prev", New String("d"c, 64))
                        insInt.Parameters.Add("@dt", MySqlDbType.DateTime).Value = tUtc
                        insInt.ExecuteNonQuery()
                    End Using
                    finalTipHash = brokenHash
                End Using

                Dim scanTampered = Await svcs.Audit.VerifyChainAndPersistTamperAsync(2025)
                Assert.Equal(1, scanTampered.ChainBreakCount)
                Assert.Equal(1, scanTampered.IncidentsLoggedCount)

                Dim rerun = Await svcs.Audit.VerifyChainAndPersistTamperAsync(2025)
                Assert.Equal(0, rerun.IncidentsLoggedCount)

                Dim logs = Await svcs.Audit.GetTamperAuditLogsAsync(limit:=500)
                Assert.Contains(logs, Function(l) l.ReceiptNumber = "OR-2025-9999" AndAlso l.TamperKind = "ChainBreak")

                Dim seller3 = Await svcs.Vat.GetVatConfigurationAsync()
                Dim tamperCsv = CsvReportExporter.ExportTamperAuditCsv(scanTampered, logs, seller3)
                Assert.Equal(&HEF, tamperCsv(0))
                Assert.Equal(&HBB, tamperCsv(1))
                Assert.Equal(&HBF, tamperCsv(2))
                Dim tamperPdf = QuestPdfReportExporter.GenerateTamperAuditPdf(scanTampered, logs, seller3)
                Assert.Equal("%PDF-", Encoding.ASCII.GetString(tamperPdf.PdfBytes, 0, 5))
                Assert.Equal(&H89, tamperPdf.PageImages(0)(0))
                Assert.Equal(&H50, tamperPdf.PageImages(0)(1))
                Assert.Equal(&H4E, tamperPdf.PageImages(0)(2))
                Assert.Equal(&H47, tamperPdf.PageImages(0)(3))
            Finally
                Using conn As New MySqlConnection(adminConn)
                    conn.Open()
                    Using seqCmd As MySqlCommand = conn.CreateCommand()
                        seqCmd.CommandText = "UPDATE Pos_ReceiptSequence SET FiscalYear = 2026, NextValue = 1, LastIntegrityHash = @h, RowVersion = RowVersion + 1 WHERE Id = 1;"
                        seqCmd.Parameters.AddWithValue("@h", finalTipHash)
                        seqCmd.ExecuteNonQuery()
                    End Using
                End Using
                RestoreNonReceiptBaseline(adminConn)
            End Try
        End Function

        <Fact>
        Public Async Function Cuj4_OwnerReadOnly_RoleEntryGates_AndSuperAdminGovernance() As Task
            Dim adminConn As String = RequireConn("VISTA_TEST_CONN_ADMIN")
            Dim accConn As String = RequireConn("VISTA_TEST_CONN_ACC")
            Dim svcs = CreateServices(accConn)

            Try
                RestoreNonReceiptBaseline(adminConn)

                For Each blockedRole As UserRole In {UserRole.ProcurementClerk, UserRole.InventoryClerk, UserRole.Cashier}
                    SignIn(blockedRole, 99, blockedRole.ToString())
                    Assert.False(AccountingRoleGuard.IsPermittedAccountingSession())
                    Assert.False(SessionContext.IsAuthenticated)
                    Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svcs.Income.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {.RecordDateManila = Date.Today, .Amount = 10D, .Description = "No"}))
                Next

                SignIn(UserRole.Accountant, 7, "accountant")
                Await Assert.ThrowsAsync(Of UnauthorizedAccessException)(Function() svcs.Dashboard.GetOwnerDashboardAsync())
                SignIn(UserRole.Manager, 1, "manager")
                Await Assert.ThrowsAsync(Of UnauthorizedAccessException)(Function() svcs.Dashboard.GetOwnerDashboardAsync())

                ' ACC_VIEW & ACC_OWNER_DASHBOARD permission revocations
                SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, Array.Empty(Of String)())
                Await Assert.ThrowsAsync(Of UnauthorizedAccessException)(Function() svcs.Dashboard.GetFinancialOverviewAsync())
                SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.ACC_VIEW})
                Await Assert.ThrowsAsync(Of UnauthorizedAccessException)(Function() svcs.Dashboard.GetOwnerDashboardAsync())

                SignIn(UserRole.Owner, 2, "owner")
                Dim ownerDash = Await svcs.Dashboard.GetOwnerDashboardAsync()
                Assert.NotNull(ownerDash.PlainLanguageSummary)
                Dim overview = Await svcs.Dashboard.GetFinancialOverviewAsync()
                Assert.NotNull(overview.PlainLanguageSummary)
                Dim ownerPreview = Await svcs.Vat.PreviewReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 4, .FormType = BirFormType.Form2551Q}, includeLines:=False)
                Dim ownerSeller = Await svcs.Vat.GetVatConfigurationAsync()
                Assert.Equal(&HEF, CsvReportExporter.ExportVatReturnCsv(ownerPreview, ownerSeller)(0))
                Assert.Equal("%PDF-", Encoding.ASCII.GetString(QuestPdfReportExporter.GenerateVatReturnPdf(ownerPreview, ownerSeller).PdfBytes, 0, 5))

                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svcs.Income.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {.RecordDateManila = Date.Today, .Amount = 10D, .Description = "Owner"}))
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svcs.Income.CreateFinancialPeriodAsync(New CreateFinancialPeriodRequest() With {.Year = 2031, .Month = 1}))
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svcs.Income.CloseFinancialPeriodAsync(New CloseFinancialPeriodRequest() With {.PeriodId = 1, .ExpectedRowVersion = 1UL}))
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svcs.Vat.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 11, .FormType = BirFormType.Form2550M}))
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svcs.Vat.FileReturnAsync(New FileVatReturnRequest() With {.VatReturnId = 1, .ExpectedRowVersion = 1UL}))
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svcs.Vat.AmendReturnAsync(New AmendVatReturnRequest() With {.SourceVatReturnId = 1}))
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svcs.Audit.VerifyChainAndPersistTamperAsync(2026))

                SignIn(UserRole.SuperAdmin, 3, "superadmin")
                Dim newUserId As Integer = Await svcs.UserAdmin.CreateUserAsync(New SaveUserAccountRequest() With {
                    .Username = "cuj_temp_acc",
                    .InitialOrResetPassword = "TempPassword2026!",
                    .Role = UserRole.Accountant,
                    .IsActive = True,
                    .ForcePasswordChange = True
                })
                Assert.True(newUserId > 7)
                Dim users = Await svcs.UserAdmin.GetUsersAsync()
                Assert.Contains(users, Function(u) u.Username = "cuj_temp_acc")
            Finally
                RestoreNonReceiptBaseline(adminConn)
            End Try
        End Function

        <Fact>
        Public Async Function Cuj5_FullAccountingCycle_GlArticulation_MultiPeriodClose_AndSubLedgerTieOut() As Task
            Dim adminConn As String = RequireConn("VISTA_TEST_CONN_ADMIN")
            Dim accConn As String = RequireConn("VISTA_TEST_CONN_ACC")
            Dim svcs = CreateServices(accConn)

            Try
                RestoreNonReceiptBaseline(adminConn)
                SignIn(UserRole.Accountant, 7, "accountant")

                ' 1. Opening Balances (2026-12-01) + one-time guard
                Dim openJe = Await svcs.Gl.PostOpeningBalancesAsync(New PostOpeningBalancesRequest() With {
                    .EntryDateManila = New Date(2026, 12, 1),
                    .Description = "Initial Store Capitalization",
                    .Lines = {
                        New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.CashOnHand, .Debit = 50000D},
                        New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.CashInBank, .Debit = 250000D},
                        New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.OwnersCapital, .Credit = 300000D}
                    }
                })
                Assert.Equal(300000D, openJe.TotalDebit)
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svcs.Gl.PostOpeningBalancesAsync(New PostOpeningBalancesRequest() With {
                    .EntryDateManila = New Date(2026, 12, 1),
                    .Lines = {
                        New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.CashOnHand, .Debit = 100D},
                        New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.OwnersCapital, .Credit = 100D}
                    }
                }))

                ' 2. Custom CoA (6020 Depreciation Expense) + IsSystem=1 protection
                Dim existing6020 = (Await svcs.Gl.GetChartOfAccountsAsync()).FirstOrDefault(Function(a) a.AccountCode = "6020")
                If existing6020 Is Nothing Then
                    Await svcs.Gl.SaveChartOfAccountAsync(New SaveChartOfAccountRequest() With {
                        .AccountCode = "6020",
                        .AccountName = "Depreciation Expense",
                        .AccountType = GlAccountType.Expense,
                        .NormalBalance = GlNormalBalance.Debit,
                        .CashFlowCategory = GlCashFlowCategory.Excluded,
                        .AllowManualEntry = True,
                        .IsActive = True
                    })
                End If
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svcs.Gl.DeactivateChartOfAccountAsync(GlAccountCodes.CashOnHand))

                ' 3. Seed Dec 2026 operational sub-ledgers + matching GL entries (AP, Inventory, AR, Revenue)
                Dim decUtc As New DateTime(2026, 12, 10, 4, 0, 0, DateTimeKind.Utc)
                Using conn As New MySqlConnection(adminConn)
                    conn.Open()
                    Using fpCmd As MySqlCommand = conn.CreateCommand()
                        fpCmd.CommandText = "SELECT Id FROM Acc_FinancialPeriods WHERE PeriodType = 'Monthly' AND StartDate <= @dt AND EndDate > @dt LIMIT 1;"
                        fpCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = decUtc
                        Dim decPid As Integer = Convert.ToInt32(fpCmd.ExecuteScalar())

                        ' PO + AP (5,000 unpaid AP) + StockBatch (5,000 RemainingGlCost)
                        Using poCmd As MySqlCommand = conn.CreateCommand()
                            poCmd.CommandText = "INSERT INTO Pur_PurchaseOrders (OrderNumber, VendorId, Status, OrderDate, TotalAmount, CreatedBy, CreatedAt) VALUES ('PO-CUJ5-01', 1, 4, @dt, 5000.0000, 'p_clerk', @dt); SELECT LAST_INSERT_ID();"
                            poCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = decUtc
                            Dim poId As Integer = Convert.ToInt32(poCmd.ExecuteScalar())

                            Using apCmd As MySqlCommand = conn.CreateCommand()
                                apCmd.CommandText = "INSERT INTO Pur_AccountsPayable (PurchaseOrderId, VendorId, InvoiceNumber, InvoiceDate, DueDate, TotalAmount, AmountPaid, Balance, IsPaid, CreatedBy, CreatedAt) VALUES (@poId, 1, 'INV-CUJ5', @dt, DATE_ADD(@dt, INTERVAL 30 DAY), 5000.0000, 0.0000, 5000.0000, 0, 'p_clerk', @dt);"
                                apCmd.Parameters.AddWithValue("@poId", poId)
                                apCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = decUtc
                                apCmd.ExecuteNonQuery()
                            End Using

                            Using sbCmd As MySqlCommand = conn.CreateCommand()
                                sbCmd.CommandText = "INSERT INTO Inv_StockBatches (ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, SourcePurchaseOrderId, SourceApp, CreatedBy, CreatedAt) VALUES (1, 10, 10, 500.0000, 5000.00, 5000.00, @dt, @poId, 'VISTA.Procurement', 'p_clerk', @dt);"
                                sbCmd.Parameters.AddWithValue("@poId", poId)
                                sbCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = decUtc
                                sbCmd.ExecuteNonQuery()
                            End Using
                        End Using

                        ' Utang AR balance 2,000 on CreditAccount #1 + Cash Sale 8,000 (total Revenue 10,000)
                        Using arCmd As MySqlCommand = conn.CreateCommand()
                            arCmd.CommandText = "UPDATE Pos_CreditAccounts SET CurrentBalance = 2000.0000, TotalCreditExtended = 2000.0000, IsBlocked = 1, LastTransactionDate = @dt WHERE Id = 1;"
                            arCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = decUtc
                            arCmd.ExecuteNonQuery()
                        End Using

                        Using txCmd As MySqlCommand = conn.CreateCommand()
                            txCmd.CommandText = "INSERT INTO Pos_SalesTransactions (TransactionNumber, TerminalId, TransactionDate, PaymentMethod, CreditAccountId, SubTotal, DiscountAmount, VatAmount, TotalAmount, AmountTendered, ChangeAmount, IsVoided, CreatedBy, CreatedAt) VALUES ('TX-CUJ5-01', 'POS-01', @dt, 4, 1, 10000.0000, 0.0000, 0.0000, 10000.0000, 8000.0000, 0.0000, 0, 'cashier', @dt); SELECT LAST_INSERT_ID();"
                            txCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = decUtc
                            Dim txId As Integer = Convert.ToInt32(txCmd.ExecuteScalar())

                            Using revCmd As MySqlCommand = conn.CreateCommand()
                                revCmd.CommandText = "INSERT INTO Acc_RevenueRecords (RecordDate, SourceTransactionId, PaymentMethod, ProductId, ProductName, QuantitySold, GrossAmount, DiscountAmount, NetAmount, VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, VatTreatment, COGS, GrossProfit, SourceApp, CreatedBy, CreatedAt) VALUES (@dt, @txId, 1, 11, 'SEED-001', 10, 10000.0000, 0.0000, 10000.0000, 0.0000, 10000.0000, 0.0000, 0.0000, 1, 0.0000, 10000.0000, 'VISTA.PointOfSale', 'cashier', @dt);"
                                revCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = decUtc
                                revCmd.Parameters.AddWithValue("@txId", txId)
                                revCmd.ExecuteNonQuery()
                            End Using
                        End Using

                        ' Matching GL entries: Pur Intake (Dr 1200 5000 / Cr 2010 5000) & POS Sale (Dr 1010 8000, Dr 1120 2000 / Cr 4010 10000)
                        Using jePur As MySqlCommand = conn.CreateCommand()
                            jePur.CommandText = "INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt) VALUES ('JE-PUR-2026-9001', 2, 'VISTA.Procurement', 'PO-CUJ5-01', @pid, @dt, 'CUJ5 Intake', 'p_clerk', @dt); SELECT LAST_INSERT_ID();"
                            jePur.Parameters.AddWithValue("@pid", decPid)
                            jePur.Parameters.Add("@dt", MySqlDbType.DateTime).Value = decUtc
                            Dim jePurId As Integer = Convert.ToInt32(jePur.ExecuteScalar())
                            Using jl As MySqlCommand = conn.CreateCommand()
                                jl.CommandText = "INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit) VALUES (@id, '1200', 5000.00, 0.00), (@id, '2010', 0.00, 5000.00);"
                                jl.Parameters.AddWithValue("@id", jePurId)
                                jl.ExecuteNonQuery()
                            End Using
                        End Using

                        Using jePos As MySqlCommand = conn.CreateCommand()
                            jePos.CommandText = "INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt) VALUES ('JE-POS-2026-9002', 2, 'VISTA.PointOfSale', 'TX-CUJ5-01', @pid, @dt, 'CUJ5 Sale', 'cashier', @dt); SELECT LAST_INSERT_ID();"
                            jePos.Parameters.AddWithValue("@pid", decPid)
                            jePos.Parameters.Add("@dt", MySqlDbType.DateTime).Value = decUtc
                            Dim jePosId As Integer = Convert.ToInt32(jePos.ExecuteScalar())
                            Using jl As MySqlCommand = conn.CreateCommand()
                                jl.CommandText = "INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit) VALUES (@id, '1010', 8000.00, 0.00), (@id, '1120', 2000.00, 0.00), (@id, '4010', 0.00, 10000.00);"
                                jl.Parameters.AddWithValue("@id", jePosId)
                                jl.ExecuteNonQuery()
                            End Using
                        End Using
                    End Using
                End Using

                ' 4. Adjusting Entries: block 1120/1200/2010, then post Depreciation (1,500) + Accrued Utilities (500)
                For Each ctrlCode As String In {GlAccountCodes.AccountsReceivable, GlAccountCodes.Inventory, GlAccountCodes.AccountsPayable}
                    Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svcs.Gl.PostAdjustingEntryAsync(New PostAdjustingEntryRequest() With {
                        .EntryDateManila = New Date(2026, 12, 31),
                        .Description = "Blocked control",
                        .Lines = {
                            New ManualJournalLineInput() With {.AccountCode = ctrlCode, .Debit = 100D},
                            New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.AccruedExpenses, .Credit = 100D}
                        }
                    }))
                Next

                Await svcs.Gl.PostAdjustingEntryAsync(New PostAdjustingEntryRequest() With {
                    .EntryDateManila = New Date(2026, 12, 31),
                    .Description = "Dec 2026 Depreciation",
                    .Lines = {
                        New ManualJournalLineInput() With {.AccountCode = "6020", .Debit = 1500D},
                        New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.AccumulatedDepreciation, .Credit = 1500D}
                    }
                })
                Await svcs.Gl.PostAdjustingEntryAsync(New PostAdjustingEntryRequest() With {
                    .EntryDateManila = New Date(2026, 12, 31),
                    .Description = "Dec 2026 Accrued Utilities",
                    .Lines = {
                        New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.OperatingExpenses, .Debit = 500D},
                        New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.AccruedExpenses, .Credit = 500D}
                    }
                })

                ' 5. Verify Trial Balances, Income Statement, Balance Sheet, Cash Flow, Aging & 6-point Reconciliation
                Dim dec31 As New Date(2026, 12, 31)
                Dim unadjTb = Await svcs.Statements.GetTrialBalanceAsync(TrialBalanceMode.Unadjusted, dec31)
                Assert.True(unadjTb.IsBalanced)
                Dim adjTb = Await svcs.Statements.GetTrialBalanceAsync(TrialBalanceMode.Adjusted, dec31)
                Assert.True(adjTb.IsBalanced)

                Dim glPnl = Await svcs.Income.GetIncomeStatementAsync(ReportPeriodScope.Monthly, 2026, 12)
                Assert.Equal(10000.00D, glPnl.NetSalesExVat)
                Assert.Equal(2000.00D, glPnl.OperatingExpenses)
                Assert.Equal(8000.00D, glPnl.NetIncome)

                Dim bs = Await svcs.Statements.GetBalanceSheetAsync(dec31)
                Assert.True(bs.IsBalanced)
                Assert.Equal(313500.00D, bs.TotalAssets)
                Assert.Equal(5500.00D, bs.TotalLiabilities)
                Assert.Equal(308000.00D, bs.TotalEquity)

                Dim cf = Await svcs.Statements.GetCashFlowStatementAsync(ReportPeriodScope.Monthly, 2026, 12)
                Assert.True(cf.IsReconciled)
                Assert.Equal(300000.00D, cf.BeginningCash)
                Assert.Equal(308000.00D, cf.EndingCash)
                Assert.Equal(cf.ExpectedEndingCash, cf.EndingCash)

                Dim aging = Await svcs.Statements.GetCombinedAgingAsync(dec31)
                Assert.Equal(2000.00D, aging.ArTotal)
                Assert.Equal(5000.00D, aging.ApTotal)

                Dim recon = Await svcs.Statements.GetSubLedgerReconciliationAsync(ReportPeriodScope.Monthly, 2026, 12)
                Assert.True(recon.IsReconciled)
                Assert.Equal(6, recon.Items.Count)

                ' 6. Fiscal Year-End Close (2026 -> 3020 Retained Earnings = 8,000.00) & 2027 Carryforward
                Dim closeRes = Await svcs.Gl.CloseFiscalYearAsync(New CloseFiscalYearRequest() With {.FiscalYear = 2026})
                Assert.True(closeRes.ClosingJournalEntryId > 0)
                Assert.Equal(8000.00D, closeRes.NetIncomeClosed)
                Assert.Equal(12, closeRes.PeriodsClosedCount)

                Dim postTb = Await svcs.Statements.GetTrialBalanceAsync(TrialBalanceMode.PostClosing, dec31)
                Assert.True(postTb.IsBalanced)
                Assert.True(postTb.IsYearClosed)
                Assert.Contains(postTb.Rows, Function(r) r.AccountCode = GlAccountCodes.RetainedEarnings AndAlso r.CreditBalance = 8000.00D)

                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svcs.Gl.CloseFiscalYearAsync(New CloseFiscalYearRequest() With {.FiscalYear = 2026}))

                Dim bs2027 = Await svcs.Statements.GetBalanceSheetAsync(New Date(2027, 1, 31))
                Assert.True(bs2027.IsBalanced)
                Assert.Equal(313500.00D, bs2027.TotalAssets)
                Dim cf2027 = Await svcs.Statements.GetCashFlowStatementAsync(ReportPeriodScope.Monthly, 2027, 1)
                Assert.True(cf2027.IsReconciled)
                Assert.Equal(308000.00D, cf2027.BeginningCash)
                Assert.Equal(308000.00D, cf2027.EndingCash)
            Finally
                RestoreNonReceiptBaseline(adminConn)
            End Try
        End Function

        <Fact>
        Public Async Function Cuj6_MirroredTaxSettings_ActivityLogs_And_BackupRestoreRoundTrip() As Task
            Dim adminConn As String = RequireConn("VISTA_TEST_CONN_ADMIN")
            Dim accConn As String = RequireConn("VISTA_TEST_CONN_ACC")
            Dim factory As New DbConnectionFactory(accConn)
            Dim txRunner As New MySqlAccountingTransactionRunner(factory)
            Dim ledgerStore As New LedgerAndPeriodStore(factory)
            Dim vatStore As New VatReportingStore(factory)
            Dim glStore As New GeneralLedgerStore(factory)
            Dim activityStore As New ActivityLogStore(factory)
            Dim backupExecutor As New DatabaseBackupExecutor(factory)

            Dim vatSettingsSvc As New AccountingVatSettingsService(txRunner, ledgerStore, vatStore)
            Dim activitySvc As New ActivityLogQueryService(activityStore)
            Dim backupSvc As New DatabaseBackupService(backupExecutor, activityStore)

            Dim tempDir As String = Path.Combine(Path.GetTempPath(), $"vista_backup_cuj_{Guid.NewGuid():N}")
            Directory.CreateDirectory(tempDir)
            Const scratchDb As String = "vista_restore_test"

            Try
                RestoreNonReceiptBaseline(adminConn)

                ' 1. Mirrored Tax Settings (Accountant updates NonVatPercentageTaxRate + concurrency conflict)
                SignIn(UserRole.Accountant, 7, "accountant")
                Dim beforeCfg = Await vatSettingsSvc.GetCurrentAsync()
                Dim updatedCfg = Await vatSettingsSvc.UpdateAsync(New UpdateAccountingVatSettingsRequest() With {
                    .IsVatRegistered = False,
                    .BusinessTIN = "",
                    .VatRate = 0.12D,
                    .NonVatPercentageTaxRate = 0.035D,
                    .BusinessName = beforeCfg.BusinessName,
                    .BusinessAddress = "National Highway, Bukidnon",
                    .ExpectedRowVersion = beforeCfg.RowVersion
                })
                Assert.Equal(beforeCfg.RowVersion + 1UL, updatedCfg.RowVersion)
                Assert.Equal(0.035D, updatedCfg.NonVatPercentageTaxRate)

                Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() vatSettingsSvc.UpdateAsync(New UpdateAccountingVatSettingsRequest() With {
                    .IsVatRegistered = False,
                    .BusinessTIN = "",
                    .VatRate = 0.12D,
                    .NonVatPercentageTaxRate = 0.04D,
                    .BusinessName = beforeCfg.BusinessName,
                    .BusinessAddress = "National Highway, Bukidnon",
                    .ExpectedRowVersion = beforeCfg.RowVersion
                }))

                Dim years = Await glStore.GetAvailableFiscalYearsAsync()
                Assert.Contains(ManilaBusinessClock.TodayManila().Year, years)
                Assert.DoesNotContain(2030, years)

                ' 2. Pure-MySqlConnector consistent backup (allowExternalDumpTool:=False) + SuperAdmin RBAC + ActivityLog check
                SignIn(UserRole.SuperAdmin, 3, "superadmin")
                Dim pureSqlPath As String = Path.Combine(tempDir, "pure_snapshot.sql")
                Dim pureRes = Await backupSvc.ExecuteBackupAsync(pureSqlPath, allowExternalDumpTool:=False)
                Assert.Equal("MySqlConnector", pureRes.EngineUsed)
                Assert.True(pureRes.FileSizeBytes > 1024L)
                Assert.Equal(51, pureRes.TableCount)
                Assert.True(File.Exists(pureSqlPath))

                ' Also exercise external tool / automatic fallback path
                Dim autoSqlPath As String = Path.Combine(tempDir, "auto_snapshot.sql")
                Dim autoRes = Await backupSvc.ExecuteBackupAsync(autoSqlPath, allowExternalDumpTool:=True)
                Assert.True(autoRes.FileSizeBytes > 1024L)
                Assert.True(File.Exists(autoSqlPath))

                Dim logs = Await activitySvc.GetLogsAsync(New ActivityLogFilter() With {.SourceApp = "VISTA.Accounting", .Limit = 50})
                Assert.Contains(logs, Function(l) l.ActionType = ActivityActionTypes.VAT_CONFIG_UPDATED)
                Assert.Contains(logs, Function(l) l.ActionType = ActivityActionTypes.DB_BACKUP)

                ' 3. Round-trip bare-DB restore into isolated scratch schema + provision_db.ps1 -PostRestore -ViewsAndTriggersOnly
                Dim adminCsb As New MySqlConnectionStringBuilder(adminConn)
                Dim mysqlExe As String = FindMySqlClientExe()
                Assert.False(String.IsNullOrWhiteSpace(mysqlExe), "mysql.exe / mariadb.exe client is required for restore CUJ.")

                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = $"DROP DATABASE IF EXISTS `{scratchDb}`; CREATE DATABASE `{scratchDb}` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;"
                        Await cmd.ExecuteNonQueryAsync()
                    End Using
                End Using

                Dim sqlContent As String = File.ReadAllText(pureSqlPath, Encoding.UTF8)
                RunProcessWithStdin(mysqlExe, BuildMySqlArgs(adminCsb, scratchDb), sqlContent)

                Dim repoRoot As String = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."))
                Dim provisionScript As String = Path.Combine(repoRoot, "scripts", "provision_db.ps1")
                Assert.True(File.Exists(provisionScript), $"Missing script: {provisionScript}")

                Dim psArgs As New List(Of String) From {
                    "-ExecutionPolicy", "Bypass",
                    "-File", provisionScript,
                    "-PostRestore",
                    "-Database", scratchDb,
                    "-ViewsAndTriggersOnly",
                    "-DbHost", adminCsb.Server,
                    "-Port", adminCsb.Port.ToString(CultureInfo.InvariantCulture),
                    "-AdminUser", adminCsb.UserID
                }
                If Not String.IsNullOrEmpty(adminCsb.Password) Then
                    psArgs.Add("-AdminPwd")
                    psArgs.Add(adminCsb.Password)
                End If
                RunProcessWithStdin("powershell", psArgs, Nothing)

                ' Verify restored scratch DB has 3 views, 14 triggers, and passes ReceiptChainAuditService
                Dim restoreCsb As New MySqlConnectionStringBuilder(adminConn) With {.Database = scratchDb}
                Dim restoreFactory As New DbConnectionFactory(restoreCsb.ConnectionString)
                Using rConn As MySqlConnection = Await restoreFactory.OpenConnectionAsync()
                    Assert.Equal(3L, Convert.ToInt64(Await ExecuteScalarAsync(rConn, "SELECT COUNT(*) FROM INFORMATION_SCHEMA.VIEWS WHERE TABLE_SCHEMA = DATABASE();")))
                    Assert.Equal(17L, Convert.ToInt64(Await ExecuteScalarAsync(rConn, "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TRIGGERS WHERE TRIGGER_SCHEMA = DATABASE();")))
                End Using

                Dim liveAuditSvc As New ReceiptChainAuditService(New TamperAuditStore(factory))
                Dim liveAuditSummary = Await liveAuditSvc.VerifyChainAndPersistTamperAsync()

                Dim restoreAuditSvc As New ReceiptChainAuditService(New TamperAuditStore(restoreFactory))
                Dim auditSummary = Await restoreAuditSvc.VerifyChainAndPersistTamperAsync()
                Assert.Equal(liveAuditSummary.TotalReceiptsScanned, auditSummary.TotalReceiptsScanned)
                Assert.Equal(liveAuditSummary.ValidCount, auditSummary.ValidCount)
                Assert.Equal(liveAuditSummary.MissingIntegrityCount, auditSummary.MissingIntegrityCount)
                Assert.Equal(liveAuditSummary.ChainBreakCount, auditSummary.ChainBreakCount)
                Assert.Equal(liveAuditSummary.HashMismatchCount, auditSummary.HashMismatchCount)
                Assert.Equal(liveAuditSummary.PayloadMismatchCount, auditSummary.PayloadMismatchCount)

                ' Also restore the external-tool snapshot (when mysqldump was used) and verify the same invariants
                If Not String.Equals(autoRes.EngineUsed, "MySqlConnector", StringComparison.OrdinalIgnoreCase) Then
                    Using conn As New MySqlConnection(adminConn)
                        Await conn.OpenAsync()
                        Using cmd As MySqlCommand = conn.CreateCommand()
                            cmd.CommandText = $"DROP DATABASE IF EXISTS `{scratchDb}`; CREATE DATABASE `{scratchDb}` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;"
                            Await cmd.ExecuteNonQueryAsync()
                        End Using
                    End Using
                    MySqlConnection.ClearAllPools()
                    RunProcessWithStdin(mysqlExe, BuildMySqlArgs(adminCsb, scratchDb), File.ReadAllText(autoSqlPath, Encoding.UTF8))
                    RunProcessWithStdin("powershell", psArgs, Nothing)
                    Dim autoRestoreAudit = Await restoreAuditSvc.VerifyChainAndPersistTamperAsync()
                    Assert.Equal(liveAuditSummary.TotalReceiptsScanned, autoRestoreAudit.TotalReceiptsScanned)
                    Assert.Equal(liveAuditSummary.ValidCount, autoRestoreAudit.ValidCount)
                End If
            Finally
                Try
                    Using conn As New MySqlConnection(adminConn)
                        conn.Open()
                        Using cmd As MySqlCommand = conn.CreateCommand()
                            cmd.CommandText = $"DROP DATABASE IF EXISTS `{scratchDb}`;"
                            cmd.ExecuteNonQuery()
                        End Using
                    End Using
                Catch
                End Try

                Try
                    If Directory.Exists(tempDir) Then Directory.Delete(tempDir, recursive:=True)
                Catch
                End Try

                RestoreNonReceiptBaseline(adminConn)
            End Try
        End Function

        <Fact>
        Public Async Function Cuj_RtvCrossAppReconciliation_Bir2550M_ReliefSlp_AndApAging() As Task
            Dim adminConn As String = RequireConn("VISTA_TEST_CONN_ADMIN")
            Dim accConn As String = RequireConn("VISTA_TEST_CONN_ACC")
            Dim svcs = CreateServices(accConn)

            Try
                RestoreNonReceiptBaseline(adminConn)

                Dim novReceiptUtc As New DateTime(2026, 11, 5, 4, 0, 0, DateTimeKind.Utc)
                Dim novRtvUtc As New DateTime(2026, 11, 8, 4, 0, 0, DateTimeKind.Utc)
                Dim dueUtc As DateTime = novReceiptUtc.AddDays(30)

                Using conn As New MySqlConnection(adminConn)
                    Await conn.OpenAsync()
                    Await ExecNonQueryAsync(conn, "UPDATE Pos_VatConfiguration SET IsVatRegistered = 1, VatRate = 0.1200, RowVersion = RowVersion + 1 WHERE Id = 1;")
                    Dim poId As Long = Await ExecScalarAsync(conn,
                        "INSERT INTO Pur_PurchaseOrders (OrderNumber, VendorId, Status, OrderDate, TotalAmount, CreatedBy, CreatedAt, RowVersion) " &
                        "VALUES ('PO-ACC-CUJ1', 1, 4, @recDt, 1120.0000, 'manager', @recDt, 1); SELECT LAST_INSERT_ID();",
                        ("@recDt", novReceiptUtc))
                    Await ExecNonQueryAsync(conn,
                        "INSERT INTO Pur_PurchaseOrderLines (PurchaseOrderId, ProductId, ProductName, QuantityOrdered, UnitCost, LineTotal, CreatedBy, CreatedAt) " &
                        "VALUES (@poId, 1, 'Complete Fertilizer', 10, 112.0000, 1120.0000, 'manager', @recDt);",
                        ("@poId", poId), ("@recDt", novReceiptUtc))
                    Dim grId As Long = Await ExecScalarAsync(conn,
                        "INSERT INTO Pur_GoodsReceipts (ReceiptNumber, PurchaseOrderId, ReceivedDate, ReceivedBy, CreatedBy, CreatedAt) " &
                        "VALUES ('GR-ACC-CUJ1', @poId, @recDt, 'manager', 'manager', @recDt); SELECT LAST_INSERT_ID();",
                        ("@poId", poId), ("@recDt", novReceiptUtc))
                    Dim grlId As Long = Await ExecScalarAsync(conn,
                        "INSERT INTO Pur_GoodsReceiptLines (GoodsReceiptId, ProductId, ProductName, QuantityOrdered, QuantityReceived, UnitCost, VatClassification, VatableSales, VatAmount, CreatedBy, CreatedAt) " &
                        "VALUES (@grId, 1, 'Complete Fertilizer', 10, 10, 112.0000, 0, 1000.0000, 120.0000, 'manager', @recDt); SELECT LAST_INSERT_ID();",
                        ("@grId", grId), ("@recDt", novReceiptUtc))
                    Dim batchId As Long = Await ExecScalarAsync(conn,
                        "INSERT INTO Inv_StockBatches (ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, SourcePurchaseOrderId, SourceApp, CreatedBy, CreatedAt, RowVersion) " &
                        "VALUES (1, 10, 8, 100.0000, 1000.0000, 800.0000, @recDt, @poId, 'VISTA.Procurement', 'manager', @recDt, 1); SELECT LAST_INSERT_ID();",
                        ("@recDt", novReceiptUtc), ("@poId", poId))
                    Await ExecNonQueryAsync(conn,
                        "INSERT INTO Pur_AccountsPayable (VendorId, PurchaseOrderId, InvoiceNumber, InvoiceDate, DueDate, TotalAmount, AmountPaid, CreditApplied, Balance, IsPaid, CreatedBy, CreatedAt, RowVersion) " &
                        "VALUES (1, @poId, 'SI-ACC-01', @recDt, @dueDt, 1120.0000, 0.0000, 224.0000, 896.0000, 0, 'manager', @recDt, 2);",
                        ("@poId", poId), ("@recDt", novReceiptUtc), ("@dueDt", dueUtc))
                    Dim rtvId As Long = Await ExecScalarAsync(conn,
                        "INSERT INTO Pur_VendorReturns (ReturnNumber, GoodsReceiptId, PurchaseOrderId, VendorId, ReturnDate, Reason, SettlementMode, TotalGrossAmount, TotalExVatAmount, TotalVatAmount, AuthorizedBy, CreatedBy, CreatedAt, RowVersion) " &
                        "VALUES ('RTV-ACC-CUJ1', @grId, @poId, 1, @rtvDt, 'Damaged', 'ApCredit', 224.0000, 200.0000, 24.0000, 'manager', 'manager', @rtvDt, 1); SELECT LAST_INSERT_ID();",
                        ("@grId", grId), ("@poId", poId), ("@rtvDt", novRtvUtc))
                    Await ExecNonQueryAsync(conn,
                        "INSERT INTO Pur_VendorReturnLines (VendorReturnId, GoodsReceiptLineId, StockBatchId, ProductId, ProductName, QuantityReturned, GrossUnitCost, ExVatUnitCost, VatClassification, GrossLineTotal, VatableSalesReversal, VatAmountReversal, GlInventoryCostReversal, CreatedBy, CreatedAt) " &
                        "VALUES (@rtvId, @grlId, @batchId, 1, 'Complete Fertilizer', 2, 112.0000, 100.0000, 0, 224.0000, 200.0000, 24.0000, 200.0000, 'manager', @rtvDt);",
                        ("@rtvId", rtvId), ("@grlId", grlId), ("@batchId", batchId), ("@rtvDt", novRtvUtc))
                    Dim pid As Long = Await ExecScalarAsync(conn,
                        "SELECT Id FROM Acc_FinancialPeriods WHERE PeriodType = 'Monthly' AND StartDate <= @recDt AND EndDate > @recDt LIMIT 1;",
                        ("@recDt", novReceiptUtc))
                    Dim je1 As Long = Await ExecScalarAsync(conn,
                        "INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt) " &
                        "VALUES ('JV-CUJ-R1', 2, 'VISTA.Procurement', 'GR-ACC-CUJ1', @pid, @recDt, 'CUJ Receipt', 'manager', @recDt); SELECT LAST_INSERT_ID();",
                        ("@pid", pid), ("@recDt", novReceiptUtc))
                    Await ExecNonQueryAsync(conn,
                        "INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES " &
                        "(@je1, '1200', 1000.00, 0.00, 'Inv'), (@je1, '1150', 120.00, 0.00, 'VAT'), (@je1, '2010', 0.00, 1120.00, 'AP');",
                        ("@je1", je1))
                    Dim je2 As Long = Await ExecScalarAsync(conn,
                        "INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt) " &
                        "VALUES ('JV-CUJ-R2', 2, 'VISTA.Procurement', 'RTV-ACC-CUJ1', @pid, @rtvDt, 'CUJ RTV', 'manager', @rtvDt); SELECT LAST_INSERT_ID();",
                        ("@pid", pid), ("@rtvDt", novRtvUtc))
                    Await ExecNonQueryAsync(conn,
                        "INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES " &
                        "(@je2, '2010', 224.00, 0.00, 'AP Credit'), (@je2, '1200', 0.00, 200.00, 'Inv Rev'), (@je2, '1150', 0.00, 24.00, 'VAT Rev');",
                        ("@je2", je2))
                End Using

                SignIn(UserRole.Accountant, 7, "accountant")

                Dim recon = Await svcs.Statements.GetSubLedgerReconciliationAsync(ReportPeriodScope.Monthly, 2026, 11)
                Assert.True(recon.IsReconciled)
                Assert.All(recon.Items, Sub(it) Assert.Equal(0.00D, it.Variance))
                Assert.Contains(recon.Items, Function(it) it.GlBalance = 800.00D AndAlso it.SubLedgerBalance = 800.00D)
                Assert.Contains(recon.Items, Function(it) it.GlBalance = 896.00D AndAlso it.SubLedgerBalance = 896.00D)
                Assert.Contains(recon.Items, Function(it) it.GlBalance = -96.00D AndAlso it.SubLedgerBalance = -96.00D)

                Dim vatDraft = Await svcs.Vat.GenerateReturnAsync(New GenerateVatReturnRequest() With {
                    .Year = 2026,
                    .Period = 11,
                    .FormType = BirFormType.Form2550M
                })
                Assert.Equal(800.00D, vatDraft.TotalVatablePurchases)
                Assert.Equal(96.00D, vatDraft.TotalInputVat)
                Assert.Contains(vatDraft.Lines, Function(ln) ln.SourceTable = "Pur_VendorReturnLines" AndAlso ln.InputVat = -24.00D)

                Dim slp = Await svcs.Vat.GetVatReliefAsync(VatReliefType.PurchasesSlp, 2026, 11)
                Assert.Equal(800.00D, slp.TotalVatableAmount)
                Assert.Equal(96.00D, slp.TotalVatAmount)
                Assert.Contains(slp.Lines, Function(r) r.ReferenceNumber = "RTV-ACC-CUJ1" AndAlso r.VatAmount = -24.00D)

                Dim aging = Await svcs.Statements.GetCombinedAgingAsync(New Date(2026, 11, 30))
                Assert.Single(aging.ApRows)
                Assert.Equal(896.00D, aging.ApTotal)
            Finally
                RestoreNonReceiptBaseline(adminConn)
            End Try
        End Function

        Private Shared Function FindMySqlClientExe() As String
            For Each candidate As String In {"C:\xampp\mysql\bin\mysql.exe", "mariadb.exe", "mysql.exe"}
                If Path.IsPathRooted(candidate) Then
                    If File.Exists(candidate) Then Return candidate
                Else
                    Dim pathEnv As String = Environment.GetEnvironmentVariable("PATH")
                    If Not String.IsNullOrWhiteSpace(pathEnv) Then
                        For Each dirEntry As String In pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                            Dim full = Path.Combine(dirEntry.Trim(), candidate)
                            If File.Exists(full) Then Return full
                        Next
                    End If
                End If
            Next
            Return Nothing
        End Function

        Private Shared Function BuildMySqlArgs(csb As MySqlConnectionStringBuilder, database As String) As List(Of String)
            Dim args As New List(Of String) From {
                $"--host={csb.Server}",
                $"--port={csb.Port.ToString(CultureInfo.InvariantCulture)}",
                $"--user={csb.UserID}",
                "--default-character-set=utf8mb4",
                $"--database={database}"
            }
            If Not String.IsNullOrEmpty(csb.Password) Then
                args.Add($"--password={csb.Password}")
            End If
            Return args
        End Function

        Private Shared Sub RunProcessWithStdin(exePath As String, args As IEnumerable(Of String), stdinContent As String)
            Dim psi As New ProcessStartInfo() With {
                .FileName = exePath,
                .UseShellExecute = False,
                .RedirectStandardInput = (stdinContent IsNot Nothing),
                .RedirectStandardOutput = True,
                .RedirectStandardError = True,
                .CreateNoWindow = True
            }
            For Each a As String In args
                psi.ArgumentList.Add(a)
            Next

            Using proc As Process = Process.Start(psi)
                Dim stdoutTask = proc.StandardOutput.ReadToEndAsync()
                Dim stderrTask = proc.StandardError.ReadToEndAsync()
                If stdinContent IsNot Nothing Then
                    Try
                        Using writer As New StreamWriter(proc.StandardInput.BaseStream, New UTF8Encoding(False))
                            writer.Write(stdinContent)
                            writer.Flush()
                        End Using
                    Catch ex As IOException
                    End Try
                End If
                Assert.True(proc.WaitForExit(120000), $"Process timed out: {exePath}")
                Dim stdout = stdoutTask.GetAwaiter().GetResult()
                Dim stderr = stderrTask.GetAwaiter().GetResult()
                Assert.True(proc.ExitCode = 0, $"Process failed ({exePath}, exit {proc.ExitCode}): {stderr}{Environment.NewLine}{stdout}")
            End Using
        End Sub

        Private Shared Async Function ExecuteScalarAsync(conn As MySqlConnection, sql As String) As Task(Of Object)
            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.CommandText = sql
                Return Await cmd.ExecuteScalarAsync()
            End Using
        End Function

        Private Shared Async Function ExecScalarAsync(conn As MySqlConnection, sqlText As String, ParamArray p As (Name As String, Val As Object)()) As Task(Of Long)
            Using c As MySqlCommand = conn.CreateCommand()
                c.CommandText = sqlText
                For Each kv In p
                    c.Parameters.AddWithValue(kv.Name, kv.Val)
                Next
                Return Convert.ToInt64(Await c.ExecuteScalarAsync())
            End Using
        End Function

        Private Shared Async Function ExecNonQueryAsync(conn As MySqlConnection, sqlText As String, ParamArray p As (Name As String, Val As Object)()) As Task
            Using c As MySqlCommand = conn.CreateCommand()
                c.CommandText = sqlText
                For Each kv In p
                    c.Parameters.AddWithValue(kv.Name, kv.Val)
                Next
                Await c.ExecuteNonQueryAsync()
            End Using
        End Function
    End Class
End Namespace
