Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance

Namespace Domain
    Public Class OperationalSnapshot
        Public Property AsOfUtc As DateTime
        Public Property UnpaidApBalance As Decimal
        Public Property OverdueApCount As Integer
        Public Property ApproachingApDueCount As Integer
        Public Property OpenPoCount As Integer
        Public Property TotalInventoryValuation As Decimal
        Public Property ActiveSkuCount As Integer
        Public Property LowStockAlertCount As Integer
        Public Property TodayGrossSales As Decimal
        Public Property MonthGrossSales As Decimal
        Public Property PriorMonthGrossSales As Decimal
        Public Property YtdGrossSales As Decimal
        Public Property MonthCreditSales As Decimal
        Public Property TotalArBalance As Decimal
        Public Property OverdueArCount As Integer
        Public Property CurrentPeriodIsClosed As Boolean
        Public Property LatestVatReturnSummary As String = "No BIR returns generated yet"
    End Class

    Public Class SixMonthTrendPointDto
        Public Property Year As Integer
        Public Property Month As Integer
        Public Property PeriodLabel As String = String.Empty
        Public Property NetSalesExVat As Decimal
        Public Property TotalCOGS As Decimal
        Public Property GrossProfit As Decimal
    End Class

    Public Class FinancialAlertDto
        Public Property Severity As String = "Info"
        Public Property Category As String = String.Empty
        Public Property Title As String = String.Empty
        Public Property Message As String = String.Empty
    End Class

    Public Class OwnerDashboardSummaryDto
        Public Property AsOfUtc As DateTime
        Public Property UnpaidApBalance As Decimal
        Public Property OverdueApCount As Integer
        Public Property ApproachingApDueCount As Integer
        Public Property OpenPoCount As Integer
        Public Property TotalInventoryValuation As Decimal
        Public Property ActiveSkuCount As Integer
        Public Property LowStockAlertCount As Integer
        Public Property TodayGrossSales As Decimal
        Public Property MonthGrossSales As Decimal
        Public Property YtdGrossSales As Decimal
        Public Property TotalArBalance As Decimal
        Public Property OverdueArCount As Integer
        Public Property MonthNetIncome As Decimal
        Public Property MonthShrinkageExpenses As Decimal
        Public Property MonthOperatingExpenses As Decimal
        Public Property LatestVatReturnSummary As String = "No BIR returns generated yet"
        Public Property Alerts As IReadOnlyList(Of FinancialAlertDto) = Array.Empty(Of FinancialAlertDto)()
        Public Property PlainLanguageSummary As String = String.Empty
    End Class

    Public Class FinancialOverviewDto
        Public Property PeriodLabel As String = String.Empty
        Public Property IsVatRegistered As Boolean
        Public Property ActiveTaxRate As Decimal
        Public Property CurrentPeriodIsClosed As Boolean
        Public Property TodayGrossSales As Decimal
        Public Property YtdGrossSales As Decimal
        Public Property NetSalesExVat As Decimal
        Public Property TotalCOGS As Decimal
        Public Property GrossMargin As Decimal
        Public Property ShrinkageExpenses As Decimal
        Public Property OperatingExpenses As Decimal
        Public Property NetIncome As Decimal
        Public Property TotalArBalance As Decimal
        Public Property OverdueArCount As Integer
        Public Property TotalApBalance As Decimal
        Public Property OverdueApCount As Integer
        Public Property ApproachingApDueCount As Integer
        Public Property InventoryValuation As Decimal
        Public Property PreviewTaxFormLabel As String = String.Empty
        Public Property PreviewTaxPayable As Decimal
        Public Property SixMonthTrend As IReadOnlyList(Of SixMonthTrendPointDto) = Array.Empty(Of SixMonthTrendPointDto)()
        Public Property TopProducts As IReadOnlyList(Of TopProductSalesRowDto) = Array.Empty(Of TopProductSalesRowDto)()
        Public Property Alerts As IReadOnlyList(Of FinancialAlertDto) = Array.Empty(Of FinancialAlertDto)()
        Public Property PlainLanguageSummary As String = String.Empty
    End Class

    Public Class TaxPreviewScalarResult
        Public Property IsVatRegistered As Boolean
        Public Property ActiveTaxRate As Decimal
        Public Property FormLabel As String = String.Empty
        Public Property TaxPayable As Decimal
    End Class

    Public Class RevenueAggregateSnapshot
        Public Property GrossSales As Decimal
        Public Property SalesDiscounts As Decimal
        Public Property ReturnAndVoidReversals As Decimal
        Public Property TotalOutputVat As Decimal
        Public Property TotalCOGS As Decimal
    End Class

    Public Class ExpenseAggregateSnapshot
        Public Property ShrinkageExpenses As Decimal
        Public Property OperatingExpenses As Decimal
    End Class

    Public Class ProductMarginAggregateRow
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property NetUnitsSold As Integer
        Public Property NetSalesExVat As Decimal
        Public Property TotalCOGS As Decimal
    End Class

    Public Class ProductMarginDto
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property NetUnitsSold As Integer
        Public Property NetSalesExVat As Decimal
        Public Property TotalCOGS As Decimal
        Public Property GrossProfit As Decimal
        Public Property MarginPercent As Decimal
    End Class

    Public Class IncomeStatementDto
        Public Property PeriodLabel As String = String.Empty
        Public Property StartUtc As DateTime
        Public Property EndUtcExclusive As DateTime
        Public Property GrossSales As Decimal
        Public Property SalesDiscounts As Decimal
        Public Property ReturnAndVoidReversals As Decimal
        Public Property TotalOutputVat As Decimal
        Public Property NetSalesExVat As Decimal
        Public Property TotalCOGS As Decimal
        Public Property GrossMargin As Decimal
        Public Property GrossMarginPercent As Decimal
        Public Property ShrinkageExpenses As Decimal
        Public Property OperatingExpenses As Decimal
        Public Property TotalExpenses As Decimal
        Public Property NetIncome As Decimal
        Public Property ProductMargins As IReadOnlyList(Of ProductMarginDto) = Array.Empty(Of ProductMarginDto)()
        Public Property RevenueLines As IReadOnlyList(Of FinancialStatementLineDto) = Array.Empty(Of FinancialStatementLineDto)()
        Public Property CogsLines As IReadOnlyList(Of FinancialStatementLineDto) = Array.Empty(Of FinancialStatementLineDto)()
        Public Property ExpenseLines As IReadOnlyList(Of FinancialStatementLineDto) = Array.Empty(Of FinancialStatementLineDto)()
        Public Property PlainLanguageSummary As String = String.Empty
    End Class

    Public Class RecordOperatingExpenseRequest
        Public Property RecordDateManila As Date
        Public Property Description As String = String.Empty
        Public Property Amount As Decimal
        Public Property PaymentMethod As PaymentMethod = PaymentMethod.Cash
        Public Property ExpenseAccountCode As String = GlAccountCodes.OperatingExpenses
    End Class

    Public Class CreateFinancialPeriodRequest
        Public Property Year As Integer
        Public Property Month As Integer
    End Class

    Public Class CloseFinancialPeriodRequest
        Public Property PeriodId As Integer
        Public Property ExpectedRowVersion As ULong
    End Class

    Public Class PaymentBreakdownRowDto
        Public Property PaymentMethod As PaymentMethod
        Public Property PaymentMethodName As String = String.Empty
        Public Property TransactionCount As Integer
        Public Property TotalAmount As Decimal
        Public Property PercentageShare As Decimal
    End Class

    Public Class TopProductSalesRowDto
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property QuantitySold As Integer
        Public Property TotalRevenue As Decimal
    End Class

    Public Class AccountingSalesSummaryDto
        Public Property PeriodLabel As String = String.Empty
        Public Property TotalSales As Decimal
        Public Property GrossSales As Decimal
        Public Property SalesDiscounts As Decimal
        Public Property ReturnAndVoidReversals As Decimal
        Public Property NetSalesInclVat As Decimal
        Public Property TotalOutputVat As Decimal
        Public Property NetSalesExVat As Decimal
        Public Property TransactionCount As Integer
        Public Property AverageTicket As Decimal
        Public Property PaymentBreakdown As IReadOnlyList(Of PaymentBreakdownRowDto) = Array.Empty(Of PaymentBreakdownRowDto)()
        Public Property TopProducts As IReadOnlyList(Of TopProductSalesRowDto) = Array.Empty(Of TopProductSalesRowDto)()
        Public Property PlainLanguageSummary As String = String.Empty
    End Class

    Public Class VatSourceSaleLine
        Public Property SourceRowId As Long
        Public Property TransactionDate As DateTime
        Public Property Treatment As VatTreatment
        Public Property VatableAmount As Decimal
        Public Property VatExemptAmount As Decimal
        Public Property ZeroRatedAmount As Decimal
        Public Property OutputVat As Decimal
        Public Property NetAmount As Decimal
    End Class

    Public Class VatSourcePurchaseLine
        Public Property SourceTable As String = "Pur_GoodsReceiptLines"
        Public Property SourceRowId As Long
        Public Property TransactionDate As DateTime
        Public Property VatClassification As VatTreatment
        Public Property QuantityReceived As Integer
        Public Property UnitCost As Decimal
        Public Property VatableSales As Decimal
        Public Property VatAmount As Decimal
    End Class

    Public Class VatReturnMonthSubtotal
        Public Property MonthNumber As Integer
        Public Property VatableSales As Decimal
        Public Property VatExemptSales As Decimal
        Public Property ZeroRatedSales As Decimal
        Public Property OutputVat As Decimal
    End Class

    Public Class VatReturnVersionOption
        Public Property VatReturnId As Integer
        Public Property AmendmentNumber As Integer
        Public Property FilingStatus As VatFilingStatus
        Public Property GeneratedAt As DateTime
        Public Property FiledAt As DateTime?
        Public Property RowVersion As ULong
    End Class

    Public Class GenerateVatReturnRequest
        Public Property Year As Integer
        Public Property Period As Integer
        Public Property FormType As BirFormType
    End Class

    Public Class FileVatReturnRequest
        Public Property VatReturnId As Integer
        Public Property ExpectedRowVersion As ULong
        Public Property ExternalFilingReference As String
    End Class

    Public Class AmendVatReturnRequest
        Public Property SourceVatReturnId As Integer
        Public Property ExternalFilingReference As String
    End Class

    Public Class VatReliefRowDto
        Public Property TransactionDateManila As Date
        Public Property ReferenceNumber As String = String.Empty
        Public Property PartyName As String = String.Empty
        Public Property VatableAmount As Decimal
        Public Property VatExemptAmount As Decimal
        Public Property ZeroRatedAmount As Decimal
        Public Property VatAmount As Decimal
        Public Property Treatment As VatTreatment
    End Class

    Public Class VatReliefTrendRowDto
        Public Property Year As Integer
        Public Property Month As Integer
        Public Property PeriodLabel As String = String.Empty
        Public Property TotalVatableAmount As Decimal
        Public Property TotalVatAmount As Decimal
        Public Property RecordCount As Integer
    End Class

    Public Class VatReliefPeriodTotals
        Public Property TotalRecordCount As Integer
        Public Property TotalVatableAmount As Decimal
        Public Property TotalVatExemptAmount As Decimal
        Public Property TotalZeroRatedAmount As Decimal
        Public Property TotalVatAmount As Decimal
    End Class

    Public Class VatReliefSummaryDto
        Public Property ReliefType As VatReliefType
        Public Property PeriodLabel As String = String.Empty
        Public Property BusinessName As String = String.Empty
        Public Property BusinessAddress As String = String.Empty
        Public Property BusinessTIN As String = String.Empty
        Public Property TotalLineCount As Integer
        Public Property TotalVatableAmount As Decimal
        Public Property TotalVatExemptAmount As Decimal
        Public Property TotalZeroRatedAmount As Decimal
        Public Property TotalVatAmount As Decimal
        Public Property Lines As IReadOnlyList(Of VatReliefRowDto) = Array.Empty(Of VatReliefRowDto)()
        Public Property MonthlyTrend As IReadOnlyList(Of VatReliefTrendRowDto) = Array.Empty(Of VatReliefTrendRowDto)()
    End Class

    Public Class UserAccountSummaryDto
        Public Property Id As Integer
        Public Property Username As String = String.Empty
        Public Property Role As UserRole
        Public Property IsActive As Boolean
        Public Property FailedLoginAttempts As Integer
        Public Property LockedUntil As DateTime?
        Public Property LastPasswordChangeAt As DateTime?
        Public Property RowVersion As ULong
    End Class

    Public Class SaveUserAccountRequest
        Public Property UserId As Integer?
        Public Property Username As String = String.Empty
        Public Property InitialOrResetPassword As String = String.Empty
        Public Property Role As UserRole
        Public Property IsActive As Boolean
        Public Property ForcePasswordChange As Boolean
        Public Property ExpectedRowVersion As ULong?
    End Class

    Public Class RolePermissionMatrixRowDto
        Public Property Role As UserRole
        Public Property PermissionId As Integer
        Public Property PermissionCode As String = String.Empty
        Public Property ModuleName As String = String.Empty
        Public Property DisplayName As String = String.Empty
        Public Property Description As String = String.Empty
        Public Property IsAllowed As Boolean
    End Class

    Public Class ChainAuditRunResult
        Public Property ScopeLabel As String = String.Empty
        Public Property TotalReceiptsScanned As Integer
        Public Property ValidCount As Integer
        Public Property MissingIntegrityCount As Integer
        Public Property ChainBreakCount As Integer
        Public Property HashMismatchCount As Integer
        Public Property PayloadMismatchCount As Integer
        Public Property IncidentsLoggedCount As Integer
        Public Property DetectedIncidents As IReadOnlyList(Of TamperAuditLogEntry) = Array.Empty(Of TamperAuditLogEntry)()
    End Class

    Public Class SaveChartOfAccountRequest
        Public Property AccountCode As String = String.Empty
        Public Property AccountName As String = String.Empty
        Public Property AccountType As GlAccountType
        Public Property NormalBalance As GlNormalBalance
        Public Property CashFlowCategory As GlCashFlowCategory
        Public Property AllowManualEntry As Boolean = True
        Public Property IsActive As Boolean = True
        Public Property IsEdit As Boolean
    End Class

    Public Class ManualJournalLineInput
        Public Property AccountCode As String = String.Empty
        Public Property Debit As Decimal
        Public Property Credit As Decimal
        Public Property LineMemo As String
    End Class

    Public Class PostAdjustingEntryRequest
        Public Property EntryDateManila As Date
        Public Property Description As String = String.Empty
        Public Property SourceReference As String = String.Empty
        Public Property Lines As IReadOnlyList(Of ManualJournalLineInput) = Array.Empty(Of ManualJournalLineInput)()
    End Class

    Public Class PostOpeningBalancesRequest
        Public Property EntryDateManila As Date
        Public Property Description As String = String.Empty
        Public Property Lines As IReadOnlyList(Of ManualJournalLineInput) = Array.Empty(Of ManualJournalLineInput)()
    End Class

    Public Class CloseFiscalYearRequest
        Public Property FiscalYear As Integer
    End Class

    Public Class RecordTaxRemittanceRequest
        Public Property RemittanceDateManila As Date
        Public Property FormType As BirFormType
        Public Property Amount As Decimal
        Public Property PaymentMethod As PaymentMethod = PaymentMethod.BankTransfer
        Public Property ReferenceNumber As String = String.Empty
        Public Property Notes As String
    End Class

    Public Class JournalEntryFilter
        Public Property StartUtc As DateTime?
        Public Property EndUtcExclusive As DateTime?
        Public Property EntryType As JournalEntryType?
        Public Property SourceApp As String
        Public Property AccountCode As String
        Public Property SearchText As String
        Public Property Limit As Integer? = 500
    End Class

    Public Class GlAccountActivityRow
        Public Property AccountCode As String = String.Empty
        Public Property EntryType As JournalEntryType
        Public Property TotalDebit As Decimal
        Public Property TotalCredit As Decimal
    End Class

    Public Class GlAccountLedgerRawRow
        Public Property JournalEntryId As Integer
        Public Property JournalNumber As String = String.Empty
        Public Property EntryType As JournalEntryType
        Public Property EntryDateUtc As DateTime
        Public Property SourceApp As String = String.Empty
        Public Property SourceReference As String = String.Empty
        Public Property Description As String = String.Empty
        Public Property LineMemo As String
        Public Property Debit As Decimal
        Public Property Credit As Decimal
    End Class

    Public Class SubLedgerReconciliationRawData
        Public Property GlArBalance As Decimal
        Public Property SubLedgerArBalance As Decimal
        Public Property GlApBalance As Decimal
        Public Property SubLedgerApBalance As Decimal
        Public Property GlInventoryBalance As Decimal
        Public Property SubLedgerInventoryBalance As Decimal
        Public Property GlUnfiledNetVat As Decimal
        Public Property SubLedgerUnfiledNetVat As Decimal
        Public Property GlOperationalRevenue As Decimal
        Public Property SubLedgerRevenue As Decimal
        Public Property GlOperationalExpenses As Decimal
        Public Property SubLedgerExpenses As Decimal
    End Class

    Public Class RawArAgingCandidate
        Public Property CreditAccountId As Integer
        Public Property CustomerName As String = String.Empty
        Public Property Phone As String
        Public Property IsBlocked As Boolean
        Public Property CurrentBalance As Decimal
        Public Property AnchorDateUtc As DateTime?
    End Class

    Public Class RawApAgingCandidate
        Public Property AccountsPayableId As Integer
        Public Property VendorId As Integer
        Public Property VendorName As String = String.Empty
        Public Property ReferenceNumber As String = String.Empty
        Public Property InvoiceDateUtc As DateTime
        Public Property DueDateUtc As DateTime
        Public Property TotalAmount As Decimal
        Public Property PaidAsOfDate As Decimal
        Public Property BalanceAsOfDate As Decimal
    End Class

    Public Class AccountLedgerRowDto
        Public Property JournalEntryId As Integer
        Public Property JournalNumber As String = String.Empty
        Public Property EntryType As JournalEntryType
        Public Property EntryDateUtc As DateTime
        Public Property SourceApp As String = String.Empty
        Public Property SourceReference As String = String.Empty
        Public Property Description As String = String.Empty
        Public Property LineMemo As String
        Public Property Debit As Decimal
        Public Property Credit As Decimal
        Public Property RunningBalance As Decimal
    End Class

    Public Class AccountLedgerReportDto
        Public Property AccountCode As String = String.Empty
        Public Property AccountName As String = String.Empty
        Public Property AccountType As GlAccountType
        Public Property NormalBalance As GlNormalBalance
        Public Property StartUtc As DateTime
        Public Property EndUtcExclusive As DateTime
        Public Property OpeningBalance As Decimal
        Public Property ClosingBalance As Decimal
        Public Property TotalDebit As Decimal
        Public Property TotalCredit As Decimal
        Public Property Rows As IReadOnlyList(Of AccountLedgerRowDto) = Array.Empty(Of AccountLedgerRowDto)()
    End Class

    Public Class TrialBalanceRow
        Public Property AccountCode As String = String.Empty
        Public Property AccountName As String = String.Empty
        Public Property AccountType As GlAccountType
        Public Property NormalBalance As GlNormalBalance
        Public Property DebitBalance As Decimal
        Public Property CreditBalance As Decimal
        Public Property IsSynthetic As Boolean
    End Class

    Public Class TrialBalanceReport
        Public Property Mode As TrialBalanceMode
        Public Property AsOfManilaDate As Date
        Public Property AsOfUtcExclusive As DateTime
        Public Property Rows As IReadOnlyList(Of TrialBalanceRow) = Array.Empty(Of TrialBalanceRow)()
        Public Property TotalDebit As Decimal
        Public Property TotalCredit As Decimal
        Public Property IsBalanced As Boolean
        Public Property IsYearClosed As Boolean
        Public Property PriorYearUnclosedNetIncome As Decimal
        Public Property CurrentPeriodUnclosedNetIncome As Decimal
    End Class

    Public Class FinancialStatementLineDto
        Public Property AccountCode As String = String.Empty
        Public Property AccountName As String = String.Empty
        Public Property Amount As Decimal
        Public Property IsSynthetic As Boolean
    End Class

    Public Class BalanceSheetReport
        Public Property AsOfManilaDate As Date
        Public Property AsOfUtcExclusive As DateTime
        Public Property Assets As IReadOnlyList(Of FinancialStatementLineDto) = Array.Empty(Of FinancialStatementLineDto)()
        Public Property Liabilities As IReadOnlyList(Of FinancialStatementLineDto) = Array.Empty(Of FinancialStatementLineDto)()
        Public Property Equity As IReadOnlyList(Of FinancialStatementLineDto) = Array.Empty(Of FinancialStatementLineDto)()
        Public Property TotalAssets As Decimal
        Public Property TotalLiabilities As Decimal
        Public Property TotalEquity As Decimal
        Public Property UnclosedNetIncome As Decimal
        Public Property IsBalanced As Boolean
    End Class

    Public Class CashFlowLineDto
        Public Property AccountCode As String = String.Empty
        Public Property Label As String = String.Empty
        Public Property Amount As Decimal
    End Class

    Public Class CashFlowReport
        Public Property PeriodLabel As String = String.Empty
        Public Property StartUtc As DateTime
        Public Property EndUtcExclusive As DateTime
        Public Property NetIncome As Decimal
        Public Property NonCashAdjustments As IReadOnlyList(Of CashFlowLineDto) = Array.Empty(Of CashFlowLineDto)()
        Public Property WorkingCapitalChanges As IReadOnlyList(Of CashFlowLineDto) = Array.Empty(Of CashFlowLineDto)()
        Public Property NetOperatingCashFlow As Decimal
        Public Property InvestingActivities As IReadOnlyList(Of CashFlowLineDto) = Array.Empty(Of CashFlowLineDto)()
        Public Property NetInvestingCashFlow As Decimal
        Public Property FinancingActivities As IReadOnlyList(Of CashFlowLineDto) = Array.Empty(Of CashFlowLineDto)()
        Public Property NetFinancingCashFlow As Decimal
        Public Property NetChangeInCash As Decimal
        Public Property BeginningCash As Decimal
        Public Property EndingCash As Decimal
        Public Property ExpectedEndingCash As Decimal
        Public Property IsReconciled As Boolean
    End Class

    Public Class SubLedgerReconciliationItemDto
        Public Property CheckName As String = String.Empty
        Public Property GlAccountLabel As String = String.Empty
        Public Property GlBalance As Decimal
        Public Property SubLedgerBalance As Decimal
        Public Property Variance As Decimal
        Public Property IsReconciled As Boolean
    End Class

    Public Class SubLedgerReconciliationSummary
        Public Property PeriodLabel As String = String.Empty
        Public Property AsOfUtcExclusive As DateTime
        Public Property Items As IReadOnlyList(Of SubLedgerReconciliationItemDto) = Array.Empty(Of SubLedgerReconciliationItemDto)()
        Public Property IsReconciled As Boolean
    End Class

    Public Class CombinedAgingRow
        Public Property PartyType As AgingPartyType
        Public Property PartyId As Integer
        Public Property PartyName As String = String.Empty
        Public Property ReferenceNumber As String = String.Empty
        Public Property AnchorDateUtc As DateTime?
        Public Property DueDateUtc As DateTime?
        Public Property AgeDays As Integer
        Public Property AgingBucket As String = String.Empty
        Public Property Bucket0To30 As Decimal
        Public Property Bucket31To60 As Decimal
        Public Property Bucket61To90 As Decimal
        Public Property Bucket90Plus As Decimal
        Public Property Balance As Decimal
    End Class

    Public Class CombinedAgingReport
        Public Property AsOfManilaDate As Date
        Public Property ArRows As IReadOnlyList(Of CombinedAgingRow) = Array.Empty(Of CombinedAgingRow)()
        Public Property ApRows As IReadOnlyList(Of CombinedAgingRow) = Array.Empty(Of CombinedAgingRow)()
        Public Property ArBucket0To30 As Decimal
        Public Property ArBucket31To60 As Decimal
        Public Property ArBucket61To90 As Decimal
        Public Property ArBucket90Plus As Decimal
        Public Property ArTotal As Decimal
        Public Property ApBucket0To30 As Decimal
        Public Property ApBucket31To60 As Decimal
        Public Property ApBucket61To90 As Decimal
        Public Property ApBucket90Plus As Decimal
        Public Property ApTotal As Decimal
    End Class

    Public Class FiscalYearCloseResult
        Public Property FiscalYear As Integer
        Public Property ClosingJournalEntryId As Integer
        Public Property JournalNumber As String = String.Empty
        Public Property NetIncomeClosed As Decimal
        Public Property PeriodsClosedCount As Integer
    End Class

    Public Class ActivityLogFilter
        Public Property SourceApp As String = String.Empty
        Public Property ActionType As String = String.Empty
        Public Property UsernameSearch As String = String.Empty
        Public Property FromManilaDate As Date?
        Public Property ToManilaDate As Date?
        Public Property Limit As Integer = 500
    End Class

    Public Class ActivityLogRecord
        Public Property Id As Long
        Public Property OccurredAtUtc As DateTime
        Public Property SourceApp As String = String.Empty
        Public Property UserId As Integer?
        Public Property Username As String = String.Empty
        Public Property UserRole As Integer?
        Public Property ActionType As String = String.Empty
        Public Property EntityType As String
        Public Property EntityId As String
        Public Property Summary As String = String.Empty
        Public Property MachineName As String = String.Empty
        Public Property IsSuccess As Boolean
    End Class

    Public Class UpdateAccountingVatSettingsRequest
        Public Property IsVatRegistered As Boolean
        Public Property BusinessTIN As String = String.Empty
        Public Property VatRate As Decimal
        Public Property NonVatPercentageTaxRate As Decimal
        Public Property BusinessName As String = String.Empty
        Public Property BusinessAddress As String = String.Empty
        Public Property ExpectedRowVersion As ULong
    End Class

    Public Class DatabaseBackupResult
        Public Property OutputPath As String = String.Empty
        Public Property FileSizeBytes As Long
        Public Property EngineUsed As String = String.Empty
        Public Property TableCount As Integer
        Public Property CompletedAtUtc As DateTime
    End Class

    Public Class PeriodCloseReadinessRawData
        Public Property OpenCashierShiftCount As Integer
        Public Property UnresolvedPaymentIntentCount As Integer
        Public Property PendingPaymentIntentCount As Integer
        Public Property UnverifiedReceivedPoCount As Integer
        Public Property UncoveredBirPeriodCount As Integer
        Public Property ReconciliationRaw As SubLedgerReconciliationRawData = New SubLedgerReconciliationRawData()
    End Class

    Public Class PeriodCloseReadinessInput
        Public Property PeriodLabel As String = String.Empty
        Public Property AsOfUtcExclusive As DateTime
        Public Property OpenCashierShiftCount As Integer
        Public Property UnresolvedPaymentIntentCount As Integer
        Public Property PendingPaymentIntentCount As Integer
        Public Property UnverifiedReceivedPoCount As Integer
        Public Property UncoveredBirPeriodCount As Integer
        Public Property Reconciliation As SubLedgerReconciliationSummary
    End Class

    Public Class PeriodCloseReadinessDto
        Public Property PeriodLabel As String = String.Empty
        Public Property CanClose As Boolean
        Public Property Blockers As IReadOnlyList(Of String) = Array.Empty(Of String)()
        Public Property Warnings As IReadOnlyList(Of String) = Array.Empty(Of String)()
        Public Property OpenCashierShiftCount As Integer
        Public Property UnresolvedPaymentIntentCount As Integer
        Public Property PendingPaymentIntentCount As Integer
        Public Property UnverifiedReceivedPoCount As Integer
        Public Property UncoveredBirPeriodCount As Integer
        Public Property Reconciliation As SubLedgerReconciliationSummary
    End Class
End Namespace
