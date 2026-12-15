Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Accounting.Domain
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.Finance

Namespace Repositories
    Public Interface IAccountingTransaction
        Inherits IAsyncDisposable
    End Interface

    Public Interface IAccountingTransactionRunner
        Function RunInTransactionAsync(Of T)(
            work As Func(Of IAccountingTransaction, CancellationToken, Task(Of T)),
            Optional ct As CancellationToken = Nothing) As Task(Of T)

        Function RunInTransactionAsync(
            work As Func(Of IAccountingTransaction, CancellationToken, Task),
            Optional ct As CancellationToken = Nothing) As Task
    End Interface

    Public Interface ILedgerAndPeriodStore
        Function GetOperationalSnapshotAsync(
            todayStartUtc As DateTime,
            todayEndUtcExclusive As DateTime,
            monthStartUtc As DateTime,
            monthEndUtcExclusive As DateTime,
            thirtyDaysAgoUtc As DateTime,
            yearStartUtc As DateTime,
            priorMonthStartUtc As DateTime,
            approachingApDueEndUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of OperationalSnapshot)

        Function GetSixMonthTrendAsync(manilaEndMonthStartUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SixMonthTrendPointDto))
        Function GetTopProductsAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer = 5, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of TopProductSalesRowDto))
        Function GetIncomeStatementAggregatesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (Revenue As RevenueAggregateSnapshot, Expenses As ExpenseAggregateSnapshot, ProductMargins As IReadOnlyList(Of ProductMarginAggregateRow)))
        Function GetSalesSummaryAggregatesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (Revenue As RevenueAggregateSnapshot, TxCount As Integer, PaymentBuckets As IReadOnlyList(Of PaymentBreakdownRowDto), TopProducts As IReadOnlyList(Of TopProductSalesRowDto)))
        Function GetExpenseRecordsAsync(startUtc As DateTime, endUtcExclusive As DateTime, categoryFilter As ExpenseCategoryFilter, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpenseRecord))
        Function IsManilaPeriodOpenAsync(tx As IAccountingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
        Function InsertOperatingExpenseAsync(tx As IAccountingTransaction, expense As ExpenseRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function GetFinancialPeriodsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod))
        Function GetFinancialPeriodByIdAsync(id As Integer, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of FinancialPeriod)
        Function InsertFinancialPeriodAsync(tx As IAccountingTransaction, period As FinancialPeriod, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function CloseFinancialPeriodAsync(tx As IAccountingTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function GetTamperIncidentCountAsync(Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function GetUnclosedPriorMonthlyPeriodCountAsync(manilaTodayStartUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    End Interface

    Public Interface IVatReportingStore
        Function GetVatConfigurationAsync(Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigurationSnapshot)
        Function GetLiveTaxPreviewScalarAsync(monthStartUtc As DateTime, monthEndUtcExclusive As DateTime, quarterStartUtc As DateTime, quarterEndUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of TaxPreviewScalarResult)
        Function GetHistoricalVatRegistrationSnapshotAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Boolean?)
        Function LockCoveringMonthlyPeriodsAsync(tx As IAccountingTransaction, startUtc As DateTime, endUtcExclusive As DateTime, Optional lockMode As RowLockMode = RowLockMode.ForUpdate, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod))
        Function GetSourceSalesForVatPeriodAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatSourceSaleLine))
        Function GetSourcePurchasesForVatPeriodAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatSourcePurchaseLine))
        Function GetLatestVatReturnAsync(year As Integer, period As Integer, periodType As VatReturnPeriodType, formType As BirFormType, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatReturn)
        Function GetVatReturnByIdAsync(id As Integer, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatReturn)
        Function GetVatReturnHistoryAsync(year As Integer, period As Integer, periodType As VatReturnPeriodType, formType As BirFormType, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReturnVersionOption))
        Function GetVatReturnLinesAsync(vatReturnId As Integer, Optional limit As Integer? = 500, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReturnLine))
        Function GetVatReturnMonthlySubtotalsAsync(vatReturnId As Integer, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of (MonthlySubtotals As IReadOnlyList(Of VatReturnMonthSubtotal), TotalLineCount As Integer))
        Function DeleteVatReturnLinesAsync(tx As IAccountingTransaction, vatReturnId As Integer, Optional ct As CancellationToken = Nothing) As Task
        Function UpdateVatReturnAsync(tx As IAccountingTransaction, record As VatReturn, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function InsertVatReturnAsync(tx As IAccountingTransaction, record As VatReturn, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function InsertVatReturnLinesAsync(tx As IAccountingTransaction, lines As IReadOnlyList(Of VatReturnLine), Optional ct As CancellationToken = Nothing) As Task
        Function GetVatReliefSalesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReliefRowDto))
        Function GetVatReliefPurchasesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReliefRowDto))
        Function GetVatReliefPeriodTotalsAsync(startUtc As DateTime, endUtcExclusive As DateTime, reliefType As VatReliefType, Optional ct As CancellationToken = Nothing) As Task(Of VatReliefPeriodTotals)
        Function GetVatReliefMonthlyTrendAsync(trailing12StartUtc As DateTime, endUtcExclusive As DateTime, reliefType As VatReliefType, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReliefTrendRowDto))
        Function UpdateVatConfigurationAsync(tx As IAccountingTransaction, isVatRegistered As Boolean, vatRate As Decimal, nonVatPercentageTaxRate As Decimal, effectiveFromUtc As DateTime, businessTin As String, businessName As String, businessAddress As String, modifiedBy As String, modifiedAtUtc As DateTime, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function InsertActivityLogAsync(tx As IAccountingTransaction, entry As ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task
    End Interface

    Public Interface ITamperAuditStore
        Function GetReceiptSpanAsync(Optional startUtc As DateTime? = Nothing, Optional endUtcExclusive As DateTime? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of (MinId As Long, MaxId As Long)?)
        Function GetPredecessorIntegrityHashAsync(firstReceiptId As Long, Optional ct As CancellationToken = Nothing) As Task(Of String)
        Function GetReceiptChainChunkAsync(afterReceiptId As Long, maxReceiptId As Long, pageSize As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReceiptChainRow))
        Function GetExistingTamperKeysForSpanAsync(minReceiptId As Long, maxReceiptId As Long, Optional ct As CancellationToken = Nothing) As Task(Of HashSet(Of (ReceiptId As Long, TamperKind As String, ExpectedValue As String, ActualValue As String)))
        Function GetTamperAuditLogsAsync(Optional fromUtc As DateTime? = Nothing, Optional toUtcExclusive As DateTime? = Nothing, Optional tamperKind As String = Nothing, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of TamperAuditLogEntry))
        Function InsertTamperAuditLogAutocommitAsync(entry As TamperAuditLogEntry, Optional ct As CancellationToken = Nothing) As Task
    End Interface

    Public Interface IUserAdministrationStore
        Function GetAllUsersAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of UserAccountSummaryDto))
        Function CreateUserAsync(request As SaveUserAccountRequest, passwordHash As String, Optional activityEntry As ActivityLogEntry = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function UpdateUserAsync(request As SaveUserAccountRequest, Optional activityEntry As ActivityLogEntry = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function ResetUserPasswordAsync(userId As Integer, expectedRowVersion As ULong, newPasswordHash As String, forcePasswordChange As Boolean, Optional activityEntry As ActivityLogEntry = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function UnlockUserAsync(userId As Integer, expectedRowVersion As ULong, Optional activityEntry As ActivityLogEntry = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function GetRolePermissionsMatrixAsync(role As UserRole, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RolePermissionMatrixRowDto))
        Function UpsertRolePermissionsAsync(role As UserRole, grants As IReadOnlyDictionary(Of Integer, Boolean), modifiedBy As String, Optional activityEntry As ActivityLogEntry = Nothing, Optional ct As CancellationToken = Nothing) As Task
    End Interface

    Public Interface IActivityLogStore
        Function GetLogsAsync(filter As ActivityLogFilter, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ActivityLogRecord))
        Function InsertActivityLogAutocommitAsync(entry As ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task
    End Interface

    Public Interface IDatabaseBackupExecutor
        Function ExecuteBackupAsync(outputPath As String, Optional allowExternalDumpTool As Boolean = True, Optional ct As CancellationToken = Nothing) As Task(Of DatabaseBackupResult)
    End Interface

    Public Interface IGeneralLedgerStore
        Function GetChartOfAccountsAsync(Optional activeOnly As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ChartOfAccount))
        Function GetAccountByCodeAsync(accountCode As String, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of ChartOfAccount)
        Function HasPostedLinesForAccountAsync(accountCode As String, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
        Function InsertChartOfAccountAsync(tx As IAccountingTransaction, account As ChartOfAccount, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function UpdateChartOfAccountAsync(tx As IAccountingTransaction, account As ChartOfAccount, Optional ct As CancellationToken = Nothing) As Task(Of Integer)

        Function GetOpenManilaPeriodIdAsync(tx As IAccountingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?)
        Function LockCoveringMonthlyPeriodsAsync(tx As IAccountingTransaction, startUtc As DateTime, endUtcExclusive As DateTime, Optional lockMode As RowLockMode = RowLockMode.ForUpdate, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod))
        Function CloseOpenPeriodsInYearAsync(tx As IAccountingTransaction, fyStartUtc As DateTime, fyEndUtcExclusive As DateTime, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)

        Function HasOpeningBalanceEntryAsync(tx As IAccountingTransaction, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
        Function HasJournalEntriesWithSourcePrefixAsync(tx As IAccountingTransaction, sourceRefPrefix As String, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
        Function GetLatestJournalEntryBySourcePrefixAsync(tx As IAccountingTransaction, baseSourceRef As String, Optional ct As CancellationToken = Nothing) As Task(Of JournalEntry)
        Function InsertJournalEntryAsync(tx As IAccountingTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of (EntryId As Integer, JournalNumber As String))
        Function HasReversalEntryAsync(tx As IAccountingTransaction, journalEntryId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
        Function InsertActivityLogAsync(tx As IAccountingTransaction, entry As ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task

        Function GetJournalEntriesAsync(filter As JournalEntryFilter, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of JournalEntry))
        Function GetJournalEntryByIdAsync(entryId As Integer, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of JournalEntry)
        Function GetAccountOpeningBalanceAsync(accountCode As String, normalBalance As GlNormalBalance, startUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal)
        Function GetAccountLedgerRawRowsAsync(accountCode As String, startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of GlAccountLedgerRawRow))
        Function GetGlActivityByAccountAndTypeAsync(startUtc As DateTime?, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of GlAccountActivityRow))
        Function GetBeginningCashBalanceAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal)
        Function GetEndingCashBalanceAsync(endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal)
        Function GetSubLedgerReconciliationRawAsync(startUtc As DateTime, endUtcExclusive As DateTime, asOfUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of SubLedgerReconciliationRawData)
        Function GetPeriodCloseReadinessRawAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of PeriodCloseReadinessRawData)
        Function GetArAgingRawAsync(asOfUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RawArAgingCandidate))
        Function GetApAgingRawAsync(asOfUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RawApAgingCandidate))
        Function GetAvailableFiscalYearsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Integer))
    End Interface
End Namespace
