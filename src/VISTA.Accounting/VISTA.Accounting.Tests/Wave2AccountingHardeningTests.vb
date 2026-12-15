Option Strict On
Option Explicit On
Option Compare Binary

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
Imports VISTA.Shared.UI
Imports Xunit

Namespace Wave2
    <Collection("SessionContext")>
    Public Class Wave2AccountingHardeningTests
        Implements IDisposable

        Public Sub New()
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        <Fact>
        Public Sub PeriodCloseReadinessCalculator_AllBranchesEvaluatedCleanly()
            Assert.Throws(Of ArgumentNullException)(Function() PeriodCloseReadinessCalculator.Evaluate(Nothing))

            Dim cleanRecon As New SubLedgerReconciliationSummary() With {
                .PeriodLabel = "2026-11 (PHT)",
                .IsReconciled = True,
                .Items = Array.Empty(Of SubLedgerReconciliationItemDto)()
            }
            Dim clean = PeriodCloseReadinessCalculator.Evaluate(New PeriodCloseReadinessInput() With {
                .PeriodLabel = "2026-11 (PHT)",
                .OpenCashierShiftCount = 0,
                .UnresolvedPaymentIntentCount = 0,
                .PendingPaymentIntentCount = 0,
                .UnverifiedReceivedPoCount = 0,
                .UncoveredBirPeriodCount = 0,
                .Reconciliation = cleanRecon
            })
            Assert.True(clean.CanClose)
            Assert.Empty(clean.Blockers)
            Assert.Empty(clean.Warnings)

            Dim blockedNullRecon = PeriodCloseReadinessCalculator.Evaluate(New PeriodCloseReadinessInput() With {
                .PeriodLabel = "2026-11 (PHT)",
                .OpenCashierShiftCount = 1,
                .UnresolvedPaymentIntentCount = 2,
                .PendingPaymentIntentCount = 3,
                .UnverifiedReceivedPoCount = 1,
                .UncoveredBirPeriodCount = 1,
                .Reconciliation = Nothing
            })
            Assert.False(blockedNullRecon.CanClose)
            Assert.Equal(3, blockedNullRecon.Blockers.Count)
            Assert.Equal(3, blockedNullRecon.Warnings.Count)

            Dim varianceRecon As New SubLedgerReconciliationSummary() With {
                .PeriodLabel = "2026-11 (PHT)",
                .IsReconciled = False,
                .Items = {
                    New SubLedgerReconciliationItemDto() With {.CheckName = "Inventory Valuation", .Variance = 250D, .IsReconciled = False}
                }
            }
            Dim blockedVariance = PeriodCloseReadinessCalculator.Evaluate(New PeriodCloseReadinessInput() With {
                .PeriodLabel = "2026-11 (PHT)",
                .Reconciliation = varianceRecon
            })
            Assert.False(blockedVariance.CanClose)
            Assert.Single(blockedVariance.Blockers)
            Assert.Contains("Inventory Valuation", blockedVariance.Blockers(0))

            Dim emptyVariance = PeriodCloseReadinessCalculator.Evaluate(New PeriodCloseReadinessInput() With {
                .PeriodLabel = Nothing,
                .Reconciliation = New SubLedgerReconciliationSummary() With {
                    .IsReconciled = False,
                    .Items = Array.Empty(Of SubLedgerReconciliationItemDto)()
                }
            })
            Assert.Equal(String.Empty, emptyVariance.PeriodLabel)
            Assert.Contains("Non-zero variance detected", emptyVariance.Blockers(0))
        End Sub

        <Fact>
        Public Async Function GetPeriodCloseReadinessAsync_EvaluatesBlockersAndMissingPeriod() As Task
            SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)

            Dim ledger As New VISTA.Accounting.Tests.Services.AccountingServiceTests.FakeLedgerStore()
            Dim glStore As New VISTA.Accounting.Tests.Services.GeneralLedgerAndStatementsTests.FakeGeneralLedgerStore()
            Dim incomeSvc As New IncomeStatementService(New VISTA.Accounting.Tests.Services.AccountingServiceTests.FakeTxRunner(), ledger, glStore)

            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() incomeSvc.GetPeriodCloseReadinessAsync(0))

            ledger.PeriodToClose = Nothing
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() incomeSvc.GetPeriodCloseReadinessAsync(999))

            ledger.PeriodToClose = New FinancialPeriod() With {
                .Id = 11,
                .StartDate = New DateTime(2026, 10, 31, 16, 0, 0, DateTimeKind.Utc),
                .EndDate = New DateTime(2026, 11, 30, 16, 0, 0, DateTimeKind.Utc)
            }
            Dim readiness = Await incomeSvc.GetPeriodCloseReadinessAsync(11)
            Assert.True(readiness.CanClose)
            Assert.Equal("2026-11 (PHT)", readiness.PeriodLabel)
        End Function

        <Fact>
        Public Async Function ReverseJournalEntryAsync_SwapsDrCrAndBlocksInvalidTargets() As Task
            SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)

            Dim glStore As New VISTA.Accounting.Tests.Services.GeneralLedgerAndStatementsTests.FakeGeneralLedgerStore() With {.OpenPeriodId = 11}
            glStore.EntryByIdOverride = New JournalEntry() With {
                .Id = 42,
                .JournalNumber = "JE-ACC-2026-0042",
                .EntryType = JournalEntryType.Adjusting,
                .PeriodId = 11,
                .Lines = {
                    New JournalEntryLine() With {.AccountCode = "6010", .Debit = 500D, .Credit = 0D},
                    New JournalEntryLine() With {.AccountCode = "1010", .Debit = 0D, .Credit = 500D}
                }
            }
            Dim svc As New GeneralLedgerService(New VISTA.Accounting.Tests.Services.AccountingServiceTests.FakeTxRunner(), glStore)

            Dim rev = Await svc.ReverseJournalEntryAsync(42, "Correct duplicate accrual")
            Assert.Equal("REV-JE-ACC-2026-0042", rev.SourceReference)
            Assert.Equal(42, rev.ReversedJournalEntryId)
            Assert.Equal(500D, rev.TotalDebit)
            Assert.Equal(500D, rev.TotalCredit)
            Assert.Equal("6010", rev.Lines(0).AccountCode)
            Assert.Equal(500D, rev.Lines(0).Credit)
            Assert.Equal("1010", rev.Lines(1).AccountCode)
            Assert.Equal(500D, rev.Lines(1).Debit)
            Assert.Contains(glStore.ActivityLogs, Function(l) l.ActionType = ActivityActionTypes.GL_REVERSAL_POSTED)

            await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.ReverseJournalEntryAsync(42, "   "))
            await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.ReverseJournalEntryAsync(42, New String("x"c, 301)))

            glStore.AlreadyReversed = True
            await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.ReverseJournalEntryAsync(42, "Double reverse"))

            glStore.AlreadyReversed = False
            glStore.EntryByIdOverride.EntryType = JournalEntryType.Operational
            await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.ReverseJournalEntryAsync(42, "Not adjusting"))

            glStore.EntryByIdOverride.EntryType = JournalEntryType.Adjusting
            glStore.EntryByIdOverride.ReversedJournalEntryId = 10
            await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.ReverseJournalEntryAsync(42, "Reversal of reversal"))
        End Function

        <Fact>
        Public async Function NotificationBell_SurfacesTamperIncidentsAndUnclosedPriorMonths() As Task
            SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)

            Dim ledger As New VISTA.Accounting.Tests.Services.AccountingServiceTests.FakeLedgerStore() With {.TamperIncidentCount = 2, .UnclosedPriorMonthlyCount = 1}
            Dim vatStore As New VISTA.Accounting.Tests.Services.AccountingServiceTests.FakeVatStore()
            Dim glStore As New VISTA.Accounting.Tests.Services.GeneralLedgerAndStatementsTests.FakeGeneralLedgerStore()
            Dim dashSvc As New FinancialDashboardService(ledger, vatStore, glStore)
            Dim stmtSvc As New FinancialStatementsService(glStore)
            Dim bellSvc As New AccountingNotificationQueryService(dashSvc, stmtSvc)

            Dim items = Await bellSvc.GetNotificationsAsync()
            Assert.Contains(items, Function(i) i.Severity = NotificationSeverity.Critical AndAlso i.TargetTabKey = "Audit & Admin" AndAlso i.TargetSubTabKey = "Tamper Audit")
            Assert.Contains(items, Function(i) i.Severity = NotificationSeverity.Warning AndAlso i.TargetTabKey = "Financial Statements" AndAlso i.TargetSubTabKey = "Income Statement")
        End Function

        <Fact>
        Public Sub VatReturnExporters_IncludeExternalFilingReference()
            Dim ret As New VatReturn() With {
                .Id = 1,
                .Year = 2026,
                .Period = 11,
                .PeriodType = VatReturnPeriodType.Monthly,
                .FormType = BirFormType.Form2550M,
                .FilingStatus = VatFilingStatus.Filed,
                .ExternalFilingReference = "EBIR-2026-11-99881",
                .FiledAt = DateTime.UtcNow,
                .FiledBy = "accountant"
            }
            Dim seller As New VatConfigurationSnapshot() With {.BusinessName = "Villon Farm Supply", .BusinessAddress = "Bukidnon", .BusinessTIN = "123-456-789-000"}

            Dim csvBytes = CsvReportExporter.ExportVatReturnCsv(ret, seller)
            Assert.Contains("EBIR-2026-11-99881", Encoding.UTF8.GetString(csvBytes))

            Dim pdf = QuestPdfReportExporter.GenerateVatReturnPdf(ret, seller)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf.PdfBytes, 0, 5))
        End Sub

        <Trait("Category", "CUJ")>
        <Fact>
        Public Async Function Wave2Cuj_PreCloseBlockers_Reversal_CustomExpenseRecon_And_BirRef() As Task
            Dim adminConn As String = Environment.GetEnvironmentVariable("VISTA_TEST_CONN_ADMIN")
            Dim accConn As String = Environment.GetEnvironmentVariable("VISTA_TEST_CONN_ACC")
            Assert.False(String.IsNullOrWhiteSpace(adminConn))
            Assert.False(String.IsNullOrWhiteSpace(accConn))

            Dim factory As New DbConnectionFactory(accConn)
            Dim txRunner As New MySqlAccountingTransactionRunner(factory)
            Dim ledgerStore As New LedgerAndPeriodStore(factory)
            Dim vatStore As New VatReportingStore(factory)
            Dim glStore As New GeneralLedgerStore(factory)
            Dim incomeSvc As New IncomeStatementService(txRunner, ledgerStore, glStore)
            Dim glSvc As New GeneralLedgerService(txRunner, glStore)
            Dim vatSvc As New VatReportingService(txRunner, vatStore, glStore)
            Dim stmtSvc As New FinancialStatementsService(glStore)

            Using admin As New MySqlConnection(adminConn)
                admin.Open()
                Using cmd As MySqlCommand = admin.CreateCommand()
                    cmd.CommandText =
                        "DELETE FROM Pos_PaymentIntents; DELETE FROM Pos_CashierShifts; " &
                        "SET FOREIGN_KEY_CHECKS = 0; TRUNCATE TABLE Acc_JournalEntryLines; TRUNCATE TABLE Acc_JournalEntries; SET FOREIGN_KEY_CHECKS = 1; " &
                        "DELETE FROM Acc_ExpenseRecords; DELETE FROM Acc_VatReturnLines; DELETE FROM Acc_VatReturns; " &
                        "DELETE FROM Inv_StockBatches; UPDATE Acc_FinancialPeriods SET IsClosed = 0, RowVersion = 1 WHERE PeriodType = 'Monthly';"
                    cmd.ExecuteNonQuery()
                End Using

                ' Seed open shift in Nov 2026 + custom Expense account 6999 + balanced expense JE
                Dim novUtc As New DateTime(2026, 11, 10, 4, 0, 0, DateTimeKind.Utc)
                Using shiftCmd As MySqlCommand = admin.CreateCommand()
                    shiftCmd.CommandText = "INSERT INTO Pos_CashierShifts (TerminalId, CashierUserId, Status, OpeningFloat, OpenedAtUtc, RowVersion) VALUES ('POS-01', 6, 1, 1000.00, @dt, 1); SELECT LAST_INSERT_ID();"
                    shiftCmd.Parameters.Add("@dt", MySqlDbType.DateTime).Value = novUtc
                    Dim shiftId As Integer = Convert.ToInt32(shiftCmd.ExecuteScalar())

                    Using acctCmd As MySqlCommand = admin.CreateCommand()
                        acctCmd.CommandText = "INSERT INTO Acc_ChartOfAccounts (AccountCode, AccountName, AccountType, NormalBalance, CashFlowCategory, IsSystem, AllowManualEntry, IsActive, CreatedAt) VALUES ('7010', 'Custom Freight Expense', 'Expense', 'Debit', 'OperatingWC', 0, 1, 1, UTC_TIMESTAMP(6)) ON DUPLICATE KEY UPDATE IsActive = 1;"
                        acctCmd.ExecuteNonQuery()
                    End Using

                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)

                    ' Record expense via custom 7010 account
                    Dim expId As Integer = Await incomeSvc.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {
                        .RecordDateManila = New Date(2026, 11, 10),
                        .ExpenseAccountCode = "7010",
                        .Description = "Freight delivery",
                        .Amount = 350.00D
                    })
                    Assert.True(expId > 0)

                    Dim recon = Await stmtSvc.GetSubLedgerReconciliationAsync(ReportPeriodScope.Monthly, 2026, 11)
                    Assert.True(recon.IsReconciled, "Custom Expense account 7010 must reconcile with Acc_ExpenseRecords at ₱0.00 variance.")

                    Dim periods = Await incomeSvc.GetFinancialPeriodsAsync()
                    Dim novPeriod = periods.First(Function(p) AccountingDateNormalization.ToManilaDateTime(p.StartDate).Year = 2026 AndAlso AccountingDateNormalization.ToManilaDateTime(p.StartDate).Month = 11)

                    ' Open shift blocks period close
                    Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() incomeSvc.CloseFinancialPeriodAsync(New CloseFinancialPeriodRequest() With {.PeriodId = novPeriod.Id, .ExpectedRowVersion = novPeriod.RowVersion}))

                    ' Close shift -> unblocks period close
                    Using closeShiftCmd As MySqlCommand = admin.CreateCommand()
                        closeShiftCmd.CommandText = "UPDATE Pos_CashierShifts SET Status = 2, ClosedAtUtc = UTC_TIMESTAMP(6), RowVersion = RowVersion + 1 WHERE Id = @sid;"
                        closeShiftCmd.Parameters.AddWithValue("@sid", shiftId)
                        closeShiftCmd.ExecuteNonQuery()
                    End Using

                    ' Post & reverse an Adjusting JE in Dec 2026
                    Dim adj = Await glSvc.PostAdjustingEntryAsync(New PostAdjustingEntryRequest() With {
                        .EntryDateManila = New Date(2026, 12, 10),
                        .SourceReference = "ADJ-W2-01",
                        .Description = "Accrued utility",
                        .Lines = {
                            New ManualJournalLineInput() With {.AccountCode = "6010", .Debit = 400D},
                            New ManualJournalLineInput() With {.AccountCode = "1010", .Credit = 400D}
                        }
                    })
                    Dim rev = Await glSvc.ReverseJournalEntryAsync(adj.Id, "Reversed after invoice arrived")
                    Assert.Equal(adj.Id, rev.ReversedJournalEntryId)
                    Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() glSvc.ReverseJournalEntryAsync(adj.Id, "Cannot reverse twice"))

                    ' BIR filing with ExternalFilingReference
                    Dim gen = Await vatSvc.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 4, .FormType = BirFormType.Form2551Q})
                    Dim filed = Await vatSvc.FileReturnAsync(New FileVatReturnRequest() With {.VatReturnId = gen.Id, .ExpectedRowVersion = gen.RowVersion, .ExternalFilingReference = "EFPS-2026-Q4-77112"})
                    Assert.Equal("EFPS-2026-Q4-77112", filed.ExternalFilingReference)

                    Dim closedNov = Await incomeSvc.CloseFinancialPeriodAsync(New CloseFinancialPeriodRequest() With {.PeriodId = novPeriod.Id, .ExpectedRowVersion = novPeriod.RowVersion})
                    Assert.True(closedNov.IsClosed)
                End Using

                ' Cleanup
                Using cleanCmd As MySqlCommand = admin.CreateCommand()
                    cleanCmd.CommandText =
                        "DELETE FROM Pos_PaymentIntents; DELETE FROM Pos_CashierShifts; " &
                        "SET FOREIGN_KEY_CHECKS = 0; TRUNCATE TABLE Acc_JournalEntryLines; TRUNCATE TABLE Acc_JournalEntries; SET FOREIGN_KEY_CHECKS = 1; " &
                        "DELETE FROM Acc_ExpenseRecords; DELETE FROM Acc_VatReturnLines; DELETE FROM Acc_VatReturns; " &
                        "UPDATE Acc_ChartOfAccounts SET IsActive = 0 WHERE AccountCode = '7010'; " &
                        "UPDATE Acc_FinancialPeriods SET IsClosed = 0, RowVersion = 1 WHERE PeriodType = 'Monthly';"
                    cleanCmd.ExecuteNonQuery()
                End Using
            End Using
        End Function
    End Class
End Namespace
