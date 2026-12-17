Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Repositories
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports Xunit

Namespace Services
    <Collection("SessionContext")>
    Public Class GeneralLedgerAndStatementsTests
        Implements IDisposable

        Public Sub New()
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Private Shared Sub SignInAs(role As UserRole, Optional userId As Integer = 7, Optional username As String = "accountant")
            SessionContext.InitializeSession(userId, username, role, PermissionCodes.AllCodes)
        End Sub

        Private NotInheritable Class FakeTx
            Implements IAccountingTransaction

            Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
                Return ValueTask.CompletedTask
            End Function
        End Class

        Private NotInheritable Class FakeTxRunner
            Implements IAccountingTransactionRunner

            Public Function RunInTransactionAsync(Of T)(work As Func(Of IAccountingTransaction, CancellationToken, Task(Of T)), Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IAccountingTransactionRunner.RunInTransactionAsync
                Return work(New FakeTx(), ct)
            End Function

            Public Function RunInTransactionAsync(work As Func(Of IAccountingTransaction, CancellationToken, Task), Optional ct As CancellationToken = Nothing) As Task Implements IAccountingTransactionRunner.RunInTransactionAsync
                Return work(New FakeTx(), ct)
            End Function
        End Class

        Friend NotInheritable Class FakeGeneralLedgerStore
            Implements IGeneralLedgerStore

            Public Property Accounts As New List(Of ChartOfAccount)()
            Public Property PostedAccountCodes As New HashSet(Of String)(StringComparer.Ordinal)
            Public Property OpenPeriodId As Integer? = 12
            Public Property HasOpening As Boolean = False
            Public Property SourcePrefixes As New HashSet(Of String)(StringComparer.Ordinal)
            Public Property LatestEntryByPrefix As JournalEntry = Nothing
            Public Property CoveringPeriods As New List(Of FinancialPeriod)()
            Public Property ActivityRows As New List(Of GlAccountActivityRow)()
            Public Property PostedDrafts As New List(Of JournalPostingDraft)()
            Public Property ClosedPeriodsCountResult As Integer = 3
            Public Property SubLedgerRaw As New SubLedgerReconciliationRawData()

            Public Sub New()
                Accounts.AddRange(New ChartOfAccount() {
                    New ChartOfAccount() With {.Id = 1, .AccountCode = GlAccountCodes.CashOnHand, .AccountName = "Cash on Hand", .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Cash, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 2, .AccountCode = GlAccountCodes.CashInBank, .AccountName = "Cash in Bank", .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Cash, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 3, .AccountCode = GlAccountCodes.EWalletClearing, .AccountName = "E-Wallet Clearing", .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Cash, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 4, .AccountCode = GlAccountCodes.AccountsReceivable, .AccountName = "Accounts Receivable", .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.OperatingWC, .IsSystem = True, .AllowManualEntry = False, .IsActive = True},
                    New ChartOfAccount() With {.Id = 5, .AccountCode = GlAccountCodes.Inventory, .AccountName = "Inventory", .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.OperatingWC, .IsSystem = True, .AllowManualEntry = False, .IsActive = True},
                    New ChartOfAccount() With {.Id = 6, .AccountCode = GlAccountCodes.AccumulatedDepreciation, .AccountName = "Accumulated Depreciation", .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Credit, .CashFlowCategory = GlCashFlowCategory.NonCashAdjustment, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 7, .AccountCode = GlAccountCodes.AccountsPayable, .AccountName = "Accounts Payable", .AccountType = GlAccountType.Liability, .NormalBalance = GlNormalBalance.Credit, .CashFlowCategory = GlCashFlowCategory.OperatingWC, .IsSystem = True, .AllowManualEntry = False, .IsActive = True},
                    New ChartOfAccount() With {.Id = 8, .AccountCode = GlAccountCodes.AccruedExpenses, .AccountName = "Accrued Expenses", .AccountType = GlAccountType.Liability, .NormalBalance = GlNormalBalance.Credit, .CashFlowCategory = GlCashFlowCategory.OperatingWC, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 9, .AccountCode = GlAccountCodes.OwnersCapital, .AccountName = "Owner's Capital", .AccountType = GlAccountType.Equity, .NormalBalance = GlNormalBalance.Credit, .CashFlowCategory = GlCashFlowCategory.Financing, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 10, .AccountCode = GlAccountCodes.RetainedEarnings, .AccountName = "Retained Earnings", .AccountType = GlAccountType.Equity, .NormalBalance = GlNormalBalance.Credit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 11, .AccountCode = GlAccountCodes.SalesRevenue, .AccountName = "Sales Revenue", .AccountType = GlAccountType.Revenue, .NormalBalance = GlNormalBalance.Credit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 12, .AccountCode = GlAccountCodes.CostOfGoodsSold, .AccountName = "Cost of Goods Sold", .AccountType = GlAccountType.Expense, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 13, .AccountCode = GlAccountCodes.ShrinkageExpense, .AccountName = "Inventory Shrinkage Expense", .AccountType = GlAccountType.Expense, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 14, .AccountCode = GlAccountCodes.OperatingExpenses, .AccountName = "Operating Expenses", .AccountType = GlAccountType.Expense, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 15, .AccountCode = "6020", .AccountName = "Depreciation Expense", .AccountType = GlAccountType.Expense, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = False, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 16, .AccountCode = "6099", .AccountName = "Inactive Account", .AccountType = GlAccountType.Expense, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = False, .AllowManualEntry = True, .IsActive = False}
                })

                For m As Integer = 1 To 12
                    Dim bounds = AccountingDateNormalization.GetManilaMonthBoundsUtc(2026, m)
                    CoveringPeriods.Add(New FinancialPeriod() With {
                        .Id = m,
                        .PeriodType = "Monthly",
                        .StartDate = bounds.StartUtc,
                        .EndDate = bounds.EndUtcExclusive,
                        .IsClosed = (m < 12)
                    })
                Next
            End Sub

            Public Function GetChartOfAccountsAsync(Optional activeOnly As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ChartOfAccount)) Implements IGeneralLedgerStore.GetChartOfAccountsAsync
                Dim res As IReadOnlyList(Of ChartOfAccount) = If(activeOnly, Accounts.Where(Function(a) a.IsActive).ToArray(), Accounts.ToArray())
                Return Task.FromResult(res)
            End Function

            Public Function GetAccountByCodeAsync(accountCode As String, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of ChartOfAccount) Implements IGeneralLedgerStore.GetAccountByCodeAsync
                Return Task.FromResult(Accounts.FirstOrDefault(Function(a) String.Equals(a.AccountCode, accountCode, StringComparison.Ordinal)))
            End Function

            Public Function HasPostedLinesForAccountAsync(accountCode As String, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IGeneralLedgerStore.HasPostedLinesForAccountAsync
                Return Task.FromResult(PostedAccountCodes.Contains(accountCode))
            End Function

            Public Function InsertChartOfAccountAsync(tx As IAccountingTransaction, account As ChartOfAccount, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IGeneralLedgerStore.InsertChartOfAccountAsync
                Accounts.Add(account)
                Return Task.FromResult(Accounts.Count)
            End Function

            Public Function UpdateChartOfAccountAsync(tx As IAccountingTransaction, account As ChartOfAccount, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IGeneralLedgerStore.UpdateChartOfAccountAsync
                Return Task.FromResult(1)
            End Function

            Public Function GetOpenManilaPeriodIdAsync(tx As IAccountingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IGeneralLedgerStore.GetOpenManilaPeriodIdAsync
                Return Task.FromResult(OpenPeriodId)
            End Function

            Public Function LockCoveringMonthlyPeriodsAsync(tx As IAccountingTransaction, startUtc As DateTime, endUtcExclusive As DateTime, Optional lockMode As RowLockMode = RowLockMode.ForUpdate, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod)) Implements IGeneralLedgerStore.LockCoveringMonthlyPeriodsAsync
                Return Task.FromResult(Of IReadOnlyList(Of FinancialPeriod))(CoveringPeriods)
            End Function

            Public Function CloseOpenPeriodsInYearAsync(tx As IAccountingTransaction, fyStartUtc As DateTime, fyEndUtcExclusive As DateTime, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IGeneralLedgerStore.CloseOpenPeriodsInYearAsync
                Return Task.FromResult(ClosedPeriodsCountResult)
            End Function

            Public Function HasOpeningBalanceEntryAsync(tx As IAccountingTransaction, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IGeneralLedgerStore.HasOpeningBalanceEntryAsync
                Return Task.FromResult(HasOpening)
            End Function

            Public Function HasJournalEntriesWithSourcePrefixAsync(tx As IAccountingTransaction, sourceRefPrefix As String, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IGeneralLedgerStore.HasJournalEntriesWithSourcePrefixAsync
                Return Task.FromResult(SourcePrefixes.Contains(sourceRefPrefix))
            End Function

            Public Function GetLatestJournalEntryBySourcePrefixAsync(tx As IAccountingTransaction, baseSourceRef As String, Optional ct As CancellationToken = Nothing) As Task(Of JournalEntry) Implements IGeneralLedgerStore.GetLatestJournalEntryBySourcePrefixAsync
                Return Task.FromResult(LatestEntryByPrefix)
            End Function

            Public ReadOnly ActivityLogs As New List(Of VISTA.Shared.Security.ActivityLogEntry)()
            Public Property EntryByIdOverride As JournalEntry
            Public Property AlreadyReversed As Boolean = False
            Public Property ReadinessRaw As PeriodCloseReadinessRawData = New PeriodCloseReadinessRawData()

            Public Function InsertJournalEntryAsync(tx As IAccountingTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of (EntryId As Integer, JournalNumber As String)) Implements IGeneralLedgerStore.InsertJournalEntryAsync
                PostedDrafts.Add(draft)
                Dim id As Integer = PostedDrafts.Count
                Return Task.FromResult((id, $"JE-ACC-2026-{id:D4}"))
            End Function

            Public Function HasReversalEntryAsync(tx As IAccountingTransaction, journalEntryId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IGeneralLedgerStore.HasReversalEntryAsync
                Return Task.FromResult(AlreadyReversed)
            End Function

            Public Function InsertActivityLogAsync(tx As IAccountingTransaction, entry As VISTA.Shared.Security.ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IGeneralLedgerStore.InsertActivityLogAsync
                ActivityLogs.Add(entry)
                Return Task.CompletedTask
            End Function

            Public Function GetJournalEntriesAsync(filter As JournalEntryFilter, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of JournalEntry)) Implements IGeneralLedgerStore.GetJournalEntriesAsync
                Dim list As IReadOnlyList(Of JournalEntry) = New JournalEntry() {New JournalEntry() With {.Id = 1, .JournalNumber = "JE-ACC-2026-0001"}}
                Return Task.FromResult(list)
            End Function

            Public Function GetJournalEntryByIdAsync(entryId As Integer, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of JournalEntry) Implements IGeneralLedgerStore.GetJournalEntryByIdAsync
                If EntryByIdOverride IsNot Nothing Then
                    Return Task.FromResult(EntryByIdOverride)
                End If
                Return Task.FromResult(New JournalEntry() With {.Id = entryId, .JournalNumber = "JE-ACC-2026-0001"})
            End Function

            Public Property OpeningBalancesByAccount As New Dictionary(Of String, Decimal)(StringComparer.Ordinal)
            Public Property LedgerRowsByAccount As New Dictionary(Of String, IReadOnlyList(Of GlAccountLedgerRawRow))(StringComparer.Ordinal)
            Public Property BeginningCashBalance As Decimal = 0D
            Public Property EndingCashBalance As Decimal = 0D

            Public Function GetAccountOpeningBalanceAsync(accountCode As String, normalBalance As GlNormalBalance, startUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IGeneralLedgerStore.GetAccountOpeningBalanceAsync
                Dim bal As Decimal = 0D
                OpeningBalancesByAccount.TryGetValue(accountCode, bal)
                Return Task.FromResult(bal)
            End Function

            Public Function GetAccountLedgerRawRowsAsync(accountCode As String, startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of GlAccountLedgerRawRow)) Implements IGeneralLedgerStore.GetAccountLedgerRawRowsAsync
                Dim rows As IReadOnlyList(Of GlAccountLedgerRawRow) = Nothing
                If LedgerRowsByAccount.TryGetValue(accountCode, rows) Then
                    Return Task.FromResult(rows)
                End If
                Return Task.FromResult(Of IReadOnlyList(Of GlAccountLedgerRawRow))(Array.Empty(Of GlAccountLedgerRawRow)())
            End Function

            Public Function GetGlActivityByAccountAndTypeAsync(startUtc As DateTime?, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of GlAccountActivityRow)) Implements IGeneralLedgerStore.GetGlActivityByAccountAndTypeAsync
                If Not startUtc.HasValue AndAlso endUtcExclusive <= New DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) Then
                    Return Task.FromResult(Of IReadOnlyList(Of GlAccountActivityRow))(Array.Empty(Of GlAccountActivityRow)())
                End If
                Return Task.FromResult(Of IReadOnlyList(Of GlAccountActivityRow))(ActivityRows)
            End Function

            Public Function GetBeginningCashBalanceAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IGeneralLedgerStore.GetBeginningCashBalanceAsync
                Return Task.FromResult(BeginningCashBalance)
            End Function

            Public Function GetEndingCashBalanceAsync(endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IGeneralLedgerStore.GetEndingCashBalanceAsync
                Return Task.FromResult(EndingCashBalance)
            End Function

            Public Function GetSubLedgerReconciliationRawAsync(startUtc As DateTime, endUtcExclusive As DateTime, asOfUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of SubLedgerReconciliationRawData) Implements IGeneralLedgerStore.GetSubLedgerReconciliationRawAsync
                Return Task.FromResult(SubLedgerRaw)
            End Function

            Public Function GetPeriodCloseReadinessRawAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of PeriodCloseReadinessRawData) Implements IGeneralLedgerStore.GetPeriodCloseReadinessRawAsync
                ReadinessRaw.ReconciliationRaw = SubLedgerRaw
                Return Task.FromResult(ReadinessRaw)
            End Function

            Public Function GetArAgingRawAsync(asOfUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RawArAgingCandidate)) Implements IGeneralLedgerStore.GetArAgingRawAsync
                Dim list As IReadOnlyList(Of RawArAgingCandidate) = Array.Empty(Of RawArAgingCandidate)()
                Return Task.FromResult(list)
            End Function

            Public Function GetApAgingRawAsync(asOfUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RawApAgingCandidate)) Implements IGeneralLedgerStore.GetApAgingRawAsync
                Dim list As IReadOnlyList(Of RawApAgingCandidate) = Array.Empty(Of RawApAgingCandidate)()
                Return Task.FromResult(list)
            End Function

            Public Function GetAvailableFiscalYearsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Integer)) Implements IGeneralLedgerStore.GetAvailableFiscalYearsAsync
                Dim years As IReadOnlyList(Of Integer) = New Integer() {2026}
                Return Task.FromResult(years)
            End Function
        End Class

        <Fact>
        Public Async Function GeneralLedgerService_CoaGuards_Adjusting_Opening_AndRemittance_WorkAndEnforceRbac() As Task
            Dim glStore As New FakeGeneralLedgerStore()
            Dim svc As New GeneralLedgerService(New FakeTxRunner(), glStore)

            ' Owner is strictly read-only
            SignInAs(UserRole.Owner, 2, "owner")
            glStore.OpeningBalancesByAccount(GlAccountCodes.CashOnHand) = 100D
            glStore.LedgerRowsByAccount(GlAccountCodes.CashOnHand) = New GlAccountLedgerRawRow() {
                New GlAccountLedgerRawRow() With {.JournalEntryId = 1, .JournalNumber = "JE-ACC-2026-0001", .EntryDateUtc = New DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc), .Debit = 50D}
            }
            Assert.NotEmpty(Await svc.GetChartOfAccountsAsync())
            Assert.NotEmpty(Await svc.GetJournalEntriesAsync(New JournalEntryFilter()))
            Assert.NotNull(Await svc.GetJournalEntryByIdAsync(1))
            Assert.Equal(150D, (Await svc.GetAccountLedgerAsync(GlAccountCodes.CashOnHand, New Date(2026, 11, 1), New Date(2026, 11, 30))).ClosingBalance)
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.SaveChartOfAccountAsync(New SaveChartOfAccountRequest() With {.AccountCode = "6030", .AccountName = "Rent"}))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.DeactivateChartOfAccountAsync("6020"))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.PostAdjustingEntryAsync(New PostAdjustingEntryRequest()))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.PostOpeningBalancesAsync(New PostOpeningBalancesRequest()))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.RecordTaxRemittanceAsync(New RecordTaxRemittanceRequest()))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.CloseFiscalYearAsync(New CloseFiscalYearRequest() With {.FiscalYear = 2026}))

            SignInAs(UserRole.Accountant)
            ' CoA validation & system-account protection
            Await Assert.ThrowsAsync(Of ArgumentNullException)(Function() svc.SaveChartOfAccountAsync(Nothing))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.SaveChartOfAccountAsync(New SaveChartOfAccountRequest() With {.AccountCode = "1", .AccountName = "X"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.SaveChartOfAccountAsync(New SaveChartOfAccountRequest() With {.AccountCode = "6030", .AccountName = "  "}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.SaveChartOfAccountAsync(New SaveChartOfAccountRequest() With {.AccountCode = GlAccountCodes.CashOnHand, .AccountName = "Dup"}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.SaveChartOfAccountAsync(New SaveChartOfAccountRequest() With {.IsEdit = True, .AccountCode = "9999", .AccountName = "Missing"}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.SaveChartOfAccountAsync(New SaveChartOfAccountRequest() With {
                .IsEdit = True, .AccountCode = GlAccountCodes.CashOnHand, .AccountName = "Cash on Hand",
                .AccountType = GlAccountType.Liability, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Cash, .AllowManualEntry = True, .IsActive = True
            }))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.DeactivateChartOfAccountAsync(GlAccountCodes.CashOnHand))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.DeactivateChartOfAccountAsync("9999"))

            ' Create, edit, and deactivate custom account + system account name edit + enum validation
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.SaveChartOfAccountAsync(New SaveChartOfAccountRequest() With {.AccountCode = "6030", .AccountName = "Rent", .AccountType = CType(99, GlAccountType)}))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.SaveChartOfAccountAsync(New SaveChartOfAccountRequest() With {.AccountCode = "6030", .AccountName = "Rent", .NormalBalance = CType(99, GlNormalBalance)}))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.SaveChartOfAccountAsync(New SaveChartOfAccountRequest() With {.AccountCode = "6030", .AccountName = "Rent", .CashFlowCategory = CType(99, GlCashFlowCategory)}))

            Dim created = Await svc.SaveChartOfAccountAsync(New SaveChartOfAccountRequest() With {
                .AccountCode = "6030", .AccountName = "Store Rent", .AccountType = GlAccountType.Expense,
                .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded
            })
            Assert.Equal("6030", created.AccountCode)
            Dim editedCustom = Await svc.SaveChartOfAccountAsync(New SaveChartOfAccountRequest() With {
                .IsEdit = True, .AccountCode = "6030", .AccountName = "Warehouse & Store Rent", .AccountType = GlAccountType.Expense,
                .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .AllowManualEntry = True, .IsActive = True
            })
            Assert.Equal("Warehouse & Store Rent", editedCustom.AccountName)
            Dim editedSystem = Await svc.SaveChartOfAccountAsync(New SaveChartOfAccountRequest() With {
                .IsEdit = True, .AccountCode = GlAccountCodes.CashOnHand, .AccountName = "Cash on Hand (Drawer)",
                .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Cash, .AllowManualEntry = True, .IsActive = True
            })
            Assert.Equal("Cash on Hand (Drawer)", editedSystem.AccountName)

            glStore.PostedAccountCodes.Add("6030")
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.SaveChartOfAccountAsync(New SaveChartOfAccountRequest() With {
                .IsEdit = True, .AccountCode = "6030", .AccountName = "Store Rent", .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded
            }))
            Await svc.DeactivateChartOfAccountAsync("6030")
            Await svc.DeactivateChartOfAccountAsync("6030")

            ' Ledger validation guards
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.GetAccountLedgerAsync(GlAccountCodes.CashOnHand, New Date(2026, 12, 2), New Date(2026, 12, 1)))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.GetAccountLedgerAsync("9999", New Date(2026, 12, 1), New Date(2026, 12, 2)))

            ' Opening Balances (one-time guard + AllowManualEntry = 0 guard)
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.PostOpeningBalancesAsync(New PostOpeningBalancesRequest() With {
                .EntryDateManila = New Date(2026, 12, 1),
                .Lines = {
                    New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.Inventory, .Debit = 1000D},
                    New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.OwnersCapital, .Credit = 1000D}
                }
            }))
            Dim openJe = Await svc.PostOpeningBalancesAsync(New PostOpeningBalancesRequest() With {
                .EntryDateManila = New Date(2026, 12, 1),
                .Lines = {
                    New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.CashOnHand, .Debit = 50000D},
                    New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.OwnersCapital, .Credit = 50000D}
                }
            })
            Assert.Equal(JournalEntryType.Opening, openJe.EntryType)
            glStore.HasOpening = True
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.PostOpeningBalancesAsync(New PostOpeningBalancesRequest() With {
                .EntryDateManila = New Date(2026, 12, 1),
                .Lines = {
                    New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.CashOnHand, .Debit = 100D},
                    New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.OwnersCapital, .Credit = 100D}
                }
            }))

            ' Adjusting Entry: block 1120/1200/2010, inactive, missing, closed period, invalid scale
            For Each blocked As String In {GlAccountCodes.AccountsReceivable, GlAccountCodes.Inventory, GlAccountCodes.AccountsPayable, "6099", "9999"}
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.PostAdjustingEntryAsync(New PostAdjustingEntryRequest() With {
                    .EntryDateManila = New Date(2026, 12, 15),
                    .Description = "Blocked control or inactive",
                    .Lines = {
                        New ManualJournalLineInput() With {.AccountCode = blocked, .Debit = 100D},
                        New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.AccruedExpenses, .Credit = 100D}
                    }
                }))
            Next
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.PostAdjustingEntryAsync(New PostAdjustingEntryRequest() With {
                .EntryDateManila = New Date(2026, 12, 15), .Description = "Bad scale",
                .Lines = {
                    New ManualJournalLineInput() With {.AccountCode = "6020", .Debit = 10.123D},
                    New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.AccumulatedDepreciation, .Credit = 10.123D}
                }
            }))
            Dim adjJe = Await svc.PostAdjustingEntryAsync(New PostAdjustingEntryRequest() With {
                .EntryDateManila = New Date(2026, 12, 31),
                .Description = "Monthly Depreciation",
                .Lines = {
                    New ManualJournalLineInput() With {.AccountCode = "6020", .Debit = 1500D},
                    New ManualJournalLineInput() With {.AccountCode = GlAccountCodes.AccumulatedDepreciation, .Credit = 1500D}
                }
            })
            Assert.Equal(JournalEntryType.Adjusting, adjJe.EntryType)

            ' Tax Remittance (2550M -> 2130, 2551Q -> 2120)
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.RecordTaxRemittanceAsync(New RecordTaxRemittanceRequest() With {
                .RemittanceDateManila = New Date(2026, 12, 20), .FormType = BirFormType.Form2550M, .Amount = 100D, .PaymentMethod = PaymentMethod.Credit
            }))
            Dim remitVat = Await svc.RecordTaxRemittanceAsync(New RecordTaxRemittanceRequest() With {
                .RemittanceDateManila = New Date(2026, 12, 20), .FormType = BirFormType.Form2550M, .Amount = 500D, .PaymentMethod = PaymentMethod.BankTransfer
            })
            Assert.Equal(GlAccountCodes.VatPayable, remitVat.Lines(0).AccountCode)
            Dim remitPct = Await svc.RecordTaxRemittanceAsync(New RecordTaxRemittanceRequest() With {
                .RemittanceDateManila = New Date(2026, 12, 20), .FormType = BirFormType.Form2551Q, .Amount = 300D, .PaymentMethod = PaymentMethod.Cash
            })
            Assert.Equal(GlAccountCodes.PercentageTaxPayable, remitPct.Lines(0).AccountCode)

            glStore.OpenPeriodId = Nothing
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.RecordTaxRemittanceAsync(New RecordTaxRemittanceRequest() With {
                .RemittanceDateManila = New Date(2026, 12, 20), .FormType = BirFormType.Form2550M, .Amount = 100D
            }))

            ' Cash Flow range query + IncomeStatementService postable expense account filtering
            Dim stmtSvc As New FinancialStatementsService(glStore)
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() stmtSvc.GetCashFlowStatementByRangeAsync(New Date(2026, 12, 20), New Date(2026, 12, 1)))
            Dim cfRange = Await stmtSvc.GetCashFlowStatementByRangeAsync(New Date(2026, 12, 1), New Date(2026, 12, 31))
            Assert.Equal("2026-12-01 to 2026-12-31 (PHT)", cfRange.PeriodLabel)
            Assert.True(cfRange.IsReconciled)

            Dim incSvc As New IncomeStatementService(New FakeTxRunner(), New AccountingServiceTests.FakeLedgerStore(), glStore)
            Dim postableExp = Await incSvc.GetPostableOperatingExpenseAccountsAsync()
            Assert.Contains(postableExp, Function(a) a.AccountCode = GlAccountCodes.OperatingExpenses)
            Assert.DoesNotContain(postableExp, Function(a) a.AccountCode = GlAccountCodes.CostOfGoodsSold OrElse a.AccountCode = GlAccountCodes.ShrinkageExpense OrElse a.AccountCode = GlAccountCodes.CashShortOver)
        End Function

        <Fact>
        Public Async Function GeneralLedgerService_CloseFiscalYear_HandlesProfitLossDoubleCloseAndClosedDec() As Task
            Dim glStore As New FakeGeneralLedgerStore()
            Dim svc As New GeneralLedgerService(New FakeTxRunner(), glStore)
            SignInAs(UserRole.Accountant)

            ' Zero nominal activity -> throws
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.CloseFiscalYearAsync(New CloseFiscalYearRequest() With {.FiscalYear = 2026}))

            ' Net Profit case: Sales 5000, OpEx 1200 -> NetIncome = 3800
            glStore.ActivityRows.AddRange({
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.SalesRevenue, .EntryType = JournalEntryType.Operational, .TotalCredit = 5000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.OperatingExpenses, .EntryType = JournalEntryType.Operational, .TotalDebit = 1200D}
            })
            Dim profitRes = Await svc.CloseFiscalYearAsync(New CloseFiscalYearRequest() With {.FiscalYear = 2026})
            Assert.Equal(3800D, profitRes.NetIncomeClosed)
            Assert.Equal(3, profitRes.PeriodsClosedCount)
            Assert.Contains(glStore.PostedDrafts.Last().Lines, Function(l) l.AccountCode = GlAccountCodes.RetainedEarnings AndAlso l.Credit = 3800D)

            ' Net Loss case
            glStore.ActivityRows.Clear()
            glStore.ActivityRows.AddRange({
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.SalesRevenue, .EntryType = JournalEntryType.Operational, .TotalCredit = 500D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.OperatingExpenses, .EntryType = JournalEntryType.Operational, .TotalDebit = 900D}
            })
            Dim lossRes = Await svc.CloseFiscalYearAsync(New CloseFiscalYearRequest() With {.FiscalYear = 2026})
            Assert.Equal(-400D, lossRes.NetIncomeClosed)
            Assert.Contains(glStore.PostedDrafts.Last().Lines, Function(l) l.AccountCode = GlAccountCodes.RetainedEarnings AndAlso l.Debit = 400D)

            ' Already closed prefix -> throws
            glStore.SourcePrefixes.Add("YEAR-CLOSE-2026")
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.CloseFiscalYearAsync(New CloseFiscalYearRequest() With {.FiscalYear = 2026}))
            glStore.SourcePrefixes.Clear()

            ' Closed December -> throws
            glStore.CoveringPeriods(11).IsClosed = True
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.CloseFiscalYearAsync(New CloseFiscalYearRequest() With {.FiscalYear = 2026}))
        End Function

        <Fact>
        Public Async Function FinancialStatementsService_ExecutesAllFiveStatementQueriesAndValidatesInputs() As Task
            Dim glStore As New FakeGeneralLedgerStore()
            Dim svc As New FinancialStatementsService(glStore)

            SignInAs(UserRole.Owner, 2, "owner")
            glStore.ActivityRows.AddRange({
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.CashOnHand, .EntryType = JournalEntryType.Opening, .TotalDebit = 1000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.OwnersCapital, .EntryType = JournalEntryType.Opening, .TotalCredit = 1000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.CashOnHand, .EntryType = JournalEntryType.Operational, .TotalDebit = 500D, .TotalCredit = 200D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.SalesRevenue, .EntryType = JournalEntryType.Operational, .TotalCredit = 500D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.OperatingExpenses, .EntryType = JournalEntryType.Operational, .TotalDebit = 200D}
            })
            glStore.BeginningCashBalance = 1000D
            glStore.EndingCashBalance = 1300D

            Dim tb = Await svc.GetTrialBalanceAsync(TrialBalanceMode.Adjusted, New Date(2026, 12, 31))
            Assert.True(tb.IsBalanced)
            Assert.Equal(1500D, tb.TotalDebit)
            Assert.Equal(1500D, tb.TotalCredit)
            Dim bs = Await svc.GetBalanceSheetAsync(New Date(2026, 12, 31))
            Assert.True(bs.IsBalanced)
            Assert.Equal(1300D, bs.TotalAssets)
            Assert.Equal(1300D, bs.TotalLiabilities + bs.TotalEquity)
            Dim cfMonth = Await svc.GetCashFlowStatementAsync(ReportPeriodScope.Monthly, 2026, 12)
            Assert.True(cfMonth.IsReconciled)
            Assert.Equal(1300D, cfMonth.EndingCash)
            Dim cfQtr = Await svc.GetCashFlowStatementAsync(ReportPeriodScope.Quarterly, 2026, 4)
            Assert.Equal("2026-Q4 (PHT)", cfQtr.PeriodLabel)
            Dim cfYear = Await svc.GetCashFlowStatementAsync(ReportPeriodScope.Annual, 2026)
            Assert.Equal("2026 (PHT)", cfYear.PeriodLabel)
            Dim aging = Await svc.GetCombinedAgingAsync(New Date(2026, 12, 31))
            Assert.Equal(0D, aging.ArTotal)
            Dim recon = Await svc.GetSubLedgerReconciliationAsync(ReportPeriodScope.Monthly, 2026, 12)
            Assert.True(recon.IsReconciled)

            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.GetTrialBalanceAsync(CType(99, TrialBalanceMode), New Date(2026, 12, 31)))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.GetBalanceSheetAsync(New Date(1999, 1, 1)))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.GetCashFlowStatementAsync(CType(99, ReportPeriodScope), 2026, 1))
        End Function
    End Class
End Namespace
