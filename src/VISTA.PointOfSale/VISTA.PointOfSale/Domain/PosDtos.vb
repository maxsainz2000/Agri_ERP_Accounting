Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Enums

Namespace Domain
    ' =========================================================================
    ' Catalog & Cart State
    ' =========================================================================

    Public NotInheritable Class PosProductCatalogItem
        Public Property ProductId As Integer
        Public Property Sku As String = String.Empty
        Public Property ProductName As String = String.Empty
        Public Property DefaultVatTreatment As VatTreatment
        Public Property RetailPrice As Decimal
        Public Property AvailableStock As Integer
        Public Property IsLowStock As Boolean
        Public Property IsActive As Boolean
    End Class

    Public NotInheritable Class CartLineState
        Public Property ProductId As Integer
        Public Property Sku As String = String.Empty
        Public Property ProductName As String = String.Empty
        Public Property Quantity As Integer
        Public Property UnitPrice As Decimal
        Public Property AvailableStock As Integer
        Public Property Treatment As VatTreatment
        Public Property IsOverStock As Boolean
        Public Property AllocatedDiscount As Decimal
        Public Property LineTotal As Decimal
    End Class

    Public NotInheritable Class HeldCartSnapshot
        Public Property CartDiscountAmount As Decimal
        Public Property CartDiscountCategory As String = "Manual"
        Public Property DiscountAuthorizedBy As String
        Public Property SelectedCustomerId As Integer?
        Public Property SelectedCustomerName As String
        Public Property Lines As IReadOnlyList(Of CartLineState) = Array.Empty(Of CartLineState)()
    End Class

    ' =========================================================================
    ' Checkout & Allocation
    ' =========================================================================

    Public NotInheritable Class CheckoutItemRequest
        Public Property ProductId As Integer
        Public Property Quantity As Integer
        Public Property ExpectedUnitPrice As Decimal
    End Class

    Public NotInheritable Class CheckoutRequest
        Public Property TerminalId As String = String.Empty
        Public Property ShiftId As Integer?
        Public Property PaymentIntentId As Integer?
        Public Property CustomerName As String
        Public Property Items As IReadOnlyList(Of CheckoutItemRequest) = Array.Empty(Of CheckoutItemRequest)()
        Public Property CartDiscountAmount As Decimal
        Public Property DiscountCategory As String
        Public Property DiscountAuthorizedBy As String
        Public Property ExpectedIsVatRegistered As Boolean
        Public Property ExpectedVatAmount As Decimal
        Public Property ExpectedGrandTotal As Decimal
        Public Property PaymentMethod As PaymentMethod
        Public Property AmountTendered As Decimal
        Public Property CreditAccountId As Integer?
        Public Property UseSnapshotPricing As Boolean
        Public Property IsUnreconciledRetry As Boolean
        Public Property ExpectedPaymentIntentRowVersion As ULong?
    End Class

    Public NotInheritable Class CheckoutResult
        Public Property Transaction As SalesTransaction = New SalesTransaction()
        Public Property Receipt As OfficialReceipt = New OfficialReceipt()
        Public Property Integrity As ReceiptIntegrity = New ReceiptIntegrity()
    End Class

    Public NotInheritable Class CheckoutCalculationInput
        Public Property ProductId As Integer
        Public Property Quantity As Integer
        Public Property UnitPrice As Decimal
        Public Property Treatment As VatTreatment
    End Class

    Public NotInheritable Class CheckoutVatLineResult
        Public Property ProductId As Integer
        Public Property Quantity As Integer
        Public Property UnitPrice As Decimal
        Public Property GrossAmount As Decimal
        Public Property AllocatedDiscount As Decimal
        Public Property NetAmount As Decimal
        Public Property EffectiveTreatment As VatTreatment
        Public Property VatableAmount As Decimal
        Public Property VatExemptAmount As Decimal
        Public Property ZeroRatedAmount As Decimal
        Public Property OutputVat As Decimal
    End Class

    Public NotInheritable Class CheckoutCalculationResult
        Public Property SubTotal As Decimal
        Public Property DiscountAmount As Decimal
        Public Property GrandTotal As Decimal
        Public Property VatableSales As Decimal
        Public Property VatExemptSales As Decimal
        Public Property ZeroRatedSales As Decimal
        Public Property VatAmount As Decimal
        Public Property Lines As IReadOnlyList(Of CheckoutVatLineResult) = Array.Empty(Of CheckoutVatLineResult)()
    End Class

    Public NotInheritable Class StockBatchSnapshot
        Public Property BatchId As Integer
        Public Property ProductId As Integer
        Public Property QuantityRemaining As Integer
        Public Property UnitCost As Decimal
        Public Property InitialGlCost As Decimal
        Public Property RemainingGlCost As Decimal
        Public Property ReceiptDate As DateTime
        Public Property ExpiryDate As DateTime?
        Public Property RowVersion As ULong
    End Class

    Public NotInheritable Class PosStockMovementInsertDto
        Public Property ProductId As Integer
        Public Property MovementType As String = String.Empty
        Public Property Quantity As Integer
        Public Property OccurredAt As DateTime
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class

    Public NotInheritable Class SaleCogsRecord
        Public Property Id As Integer
        Public Property TransactionId As Integer
        Public Property ProductId As Integer
        Public Property BatchId As Integer
        Public Property QuantityDeducted As Integer
        Public Property UnitCost As Decimal
        Public Property Cogs As Decimal
        Public Property GlCostDeducted As Decimal
        Public Property DeductedAt As DateTime
        Public Property SourceApp As String = String.Empty
        Public Property CreatedBy As String = String.Empty
    End Class

    Public NotInheritable Class RevenueRecordInsertDto
        Public Property RecordDate As DateTime
        Public Property SourceTransactionId As Integer
        Public Property PaymentMethod As PaymentMethod
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property QuantitySold As Integer
        Public Property GrossAmount As Decimal
        Public Property DiscountAmount As Decimal
        Public Property NetAmount As Decimal
        Public Property VatableAmount As Decimal
        Public Property VatExemptAmount As Decimal
        Public Property ZeroRatedAmount As Decimal
        Public Property OutputVat As Decimal
        Public Property VatTreatment As VatTreatment
        Public Property COGS As Decimal
        Public Property GrossProfit As Decimal
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class

    ' =========================================================================
    ' Returns, Voids & Integrity
    ' =========================================================================

    Public NotInheritable Class ReturnRequest
        Public Property OriginalTransactionId As Integer
        Public Property ShiftId As Integer?
        Public Property ProductId As Integer
        Public Property QuantityReturned As Integer
        Public Property RefundPaymentMethod As PaymentMethod?
        Public Property Reason As String = String.Empty
        Public Property IsRestocked As Boolean
        Public Property AuthorizedBy As String
    End Class

    Public NotInheritable Class ReturnMathResult
        Public Property RefundNet As Decimal
        Public Property GrossReversal As Decimal
        Public Property DiscountReversal As Decimal
        Public Property VatableReversal As Decimal
        Public Property ExemptReversal As Decimal
        Public Property ZeroRatedReversal As Decimal
        Public Property OutputVatReversal As Decimal
    End Class

    Public NotInheritable Class PriorReturnAndReversalTotals
        Public Property PriorReturnedQty As Integer
        Public Property PriorRestockedQty As Integer
        Public Property PriorRefundedNet As Decimal
        Public Property PriorGlCostRestored As Decimal
        Public Property PriorRevGross As Decimal
        Public Property PriorRevDiscount As Decimal
        Public Property PriorRevVatable As Decimal
        Public Property PriorRevExempt As Decimal
        Public Property PriorRevZeroRated As Decimal
        Public Property PriorRevOutputVat As Decimal
    End Class

    Public NotInheritable Class RestockPlanSlice
        Public Property BatchId As Integer
        Public Property QuantityToRestore As Integer
        Public Property UnitCost As Decimal
        Public Property CogsToRestore As Decimal
        Public Property GlCostToRestore As Decimal
    End Class

    Public NotInheritable Class ReceiptSequenceHead
        Public Property FiscalYear As Integer
        Public Property NextValue As Integer
        Public Property LastIntegrityHash As String = String.Empty
        Public Property RowVersion As ULong
    End Class

    Public NotInheritable Class ReceiptIntegrityCheckResult
        Public Property ReceiptId As Integer
        Public Property ReceiptNumber As String = String.Empty
        Public Property IsValid As Boolean
        Public Property FailureKind As String = String.Empty
        Public Property ExpectedHash As String = String.Empty
        Public Property ActualHash As String = String.Empty
        Public Property TamperLogged As Boolean
    End Class

    Public NotInheritable Class TamperAuditInsertDto
        Public Property DetectedAt As DateTime
        Public Property ReceiptId As Long
        Public Property ReceiptNumber As String = String.Empty
        Public Property TamperKind As String = String.Empty
        Public Property DetectedByService As String = String.Empty
        Public Property ExpectedValue As String
        Public Property ActualValue As String
        Public Property AdditionalContextJson As String
        Public Property SourceApp As String = String.Empty
        Public Property MachineName As String = String.Empty
        Public Property OperatingUser As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property CreatedBy As String = String.Empty
    End Class

    Public NotInheritable Class ReceiptPrintModel
        Public Property ReceiptId As Integer
        Public Property ReceiptNumber As String = String.Empty
        Public Property IsVoided As Boolean
        Public Property HeaderLines As IReadOnlyList(Of String) = Array.Empty(Of String)()
        Public Property ItemLines As IReadOnlyList(Of String) = Array.Empty(Of String)()
        Public Property TotalsBlock As IReadOnlyList(Of String) = Array.Empty(Of String)()
        Public Property VatDisclosureBlock As IReadOnlyList(Of String) = Array.Empty(Of String)()
        Public Property FooterLines As IReadOnlyList(Of String) = Array.Empty(Of String)()
    End Class

    ' =========================================================================
    ' Credit, History, Summaries & VAT
    ' =========================================================================

    Public NotInheritable Class SaveCreditAccountRequest
        Public Property CustomerName As String = String.Empty
        Public Property Phone As String
        Public Property Address As String
        Public Property Notes As String
    End Class

    Public NotInheritable Class RecordCreditPaymentRequest
        Public Property CreditAccountId As Integer
        Public Property ShiftId As Integer?
        Public Property ExpectedRowVersion As ULong
        Public Property Amount As Decimal
        Public Property PaymentMethod As PaymentMethod
        Public Property Notes As String
    End Class

    Public NotInheritable Class CreditAccountSummaryStats
        Public Property TotalOutstanding As Decimal
        Public Property BlockedCount As Integer
        Public Property OverdueCount As Integer
    End Class

    Public NotInheritable Class CreditTransactionHistoryItem
        Public Property TransactionId As Integer
        Public Property TransactionNumber As String = String.Empty
        Public Property TransactionDate As DateTime
        Public Property TotalAmount As Decimal
        Public Property IsVoided As Boolean
        Public Property ReceiptNumber As String
    End Class

    Public NotInheritable Class TransactionPageRequest
        Public Property CursorDateUtc As DateTime?
        Public Property CursorId As Integer?
        Public Property PageSize As Integer = 100
        Public Property FromUtc As DateTime?
        Public Property ToUtcExclusive As DateTime?
        Public Property QueryText As String
        Public Property PaymentMethodFilter As PaymentMethod?
    End Class

    Public NotInheritable Class TransactionSummaryRow
        Public Property Id As Integer
        Public Property TransactionNumber As String = String.Empty
        Public Property ReceiptId As Integer
        Public Property ReceiptNumber As String = String.Empty
        Public Property TransactionDate As DateTime
        Public Property CustomerName As String
        Public Property PaymentMethod As PaymentMethod
        Public Property SubTotal As Decimal
        Public Property DiscountAmount As Decimal
        Public Property VatAmount As Decimal
        Public Property TotalAmount As Decimal
        Public Property IsVoided As Boolean
        Public Property HasReturns As Boolean
        Public Property RowVersion As ULong
    End Class

    Public NotInheritable Class TransactionPageResult
        Public Property Items As IReadOnlyList(Of TransactionSummaryRow) = Array.Empty(Of TransactionSummaryRow)()
        Public Property HasMore As Boolean
        Public Property NextCursorDateUtc As DateTime?
        Public Property NextCursorId As Integer?
    End Class

    Public NotInheritable Class PaymentBreakdownDto
        Public Property PaymentMethod As PaymentMethod
        Public Property TransactionCount As Integer
        Public Property TotalAmount As Decimal
        Public Property PercentageShare As Decimal
    End Class

    Public NotInheritable Class TopProductSalesDto
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property QuantitySold As Integer
        Public Property TotalRevenue As Decimal
    End Class

    Public NotInheritable Class DailySummaryReferenceRowDto
        Public Property TransactionNumber As String = String.Empty
        Public Property ReceiptNumber As String = String.Empty
        Public Property PaymentMethod As PaymentMethod
        Public Property GatewayReferenceNumber As String = String.Empty
        Public Property TotalAmount As Decimal
        Public Property OccurredAtUtc As DateTime
    End Class

    Public NotInheritable Class PosSummaryReportDto
        Public Property PeriodLabel As String = String.Empty
        Public Property TotalSales As Decimal
        Public Property ReturnValue As Decimal
        Public Property NetSales As Decimal
        Public Property TransactionCount As Integer
        Public Property AverageTicket As Decimal
        Public Property ReturnCount As Integer
        Public Property PaymentBreakdown As IReadOnlyList(Of PaymentBreakdownDto) = Array.Empty(Of PaymentBreakdownDto)()
        Public Property TopProducts As IReadOnlyList(Of TopProductSalesDto) = Array.Empty(Of TopProductSalesDto)()
        Public Property RecentReferences As IReadOnlyList(Of DailySummaryReferenceRowDto) = Array.Empty(Of DailySummaryReferenceRowDto)()
    End Class

    Public NotInheritable Class UpdateVatSettingsRequest
        Public Property ExpectedRowVersion As ULong
        Public Property IsVatRegistered As Boolean
        Public Property BusinessTIN As String
        Public Property VatRate As Decimal
        Public Property NonVatPercentageTaxRate As Decimal
        Public Property BusinessName As String = String.Empty
        Public Property BusinessAddress As String = String.Empty
    End Class

    ' =========================================================================
    ' Cashier Shifts (X/Z-Reading) & AR Aging
    ' =========================================================================

    Public NotInheritable Class OpenShiftRequest
        Public Property TerminalId As String = String.Empty
        Public Property OpeningFloat As Decimal
        Public Property Notes As String
    End Class

    Public NotInheritable Class CloseShiftRequest
        Public Property ShiftId As Integer
        Public Property ExpectedRowVersion As ULong
        Public Property ClosingFloat As Decimal
        Public Property Notes As String
        Public Property OverrideExpiredPendingIntents As Boolean
        Public Property OverrideAuthorizedBy As String
        Public Property OverrideReason As String
    End Class

    Public NotInheritable Class ShiftCashActivityTotals
        Public Property CashSalesCount As Integer
        Public Property CashSalesTotal As Decimal
        Public Property GCashSalesCount As Integer
        Public Property GCashSalesTotal As Decimal
        Public Property BankTransferSalesCount As Integer
        Public Property BankTransferSalesTotal As Decimal
        Public Property CreditSalesCount As Integer
        Public Property CreditSalesTotal As Decimal
        Public Property VoidedCount As Integer
        Public Property VoidedTotal As Decimal
        Public Property CashCreditPaymentsTotal As Decimal
        Public Property CashSalesReturnsTotal As Decimal
        Public Property CashIntentRefundsTotal As Decimal
    End Class

    Public NotInheritable Class XReadingReport
        Public Property Shift As CashierShift = New CashierShift()
        Public Property GeneratedAtUtc As DateTime
        Public Property Activity As ShiftCashActivityTotals = New ShiftCashActivityTotals()
        Public Property ExpectedCash As Decimal
        Public Property GrossSalesTotal As Decimal
    End Class

    Public NotInheritable Class ZReadingReport
        Public Property Shift As CashierShift = New CashierShift()
        Public Property GeneratedAtUtc As DateTime
        Public Property Activity As ShiftCashActivityTotals = New ShiftCashActivityTotals()
        Public Property ExpectedCash As Decimal
        Public Property ClosingFloat As Decimal
        Public Property CashVariance As Decimal
        Public Property GrossSalesTotal As Decimal
    End Class

    Public NotInheritable Class ShiftCloseSummary
        Public Property Shift As CashierShift = New CashierShift()
        Public Property ZReading As ZReadingReport = New ZReadingReport()
        Public Property VarianceJournalEntryId As Integer?
    End Class

    Public NotInheritable Class ArAgingRowDto
        Public Property CreditAccountId As Integer
        Public Property CustomerName As String = String.Empty
        Public Property Phone As String
        Public Property IsBlocked As Boolean
        Public Property CurrentBalance As Decimal
        Public Property AnchorTransactionDateUtc As DateTime?
        Public Property AgeDays As Integer
        Public Property AgingBucket As String = String.Empty
    End Class

    Public NotInheritable Class ArAgingSummaryDto
        Public Property AsOfDateUtc As DateTime
        Public Property TotalOutstanding As Decimal
        Public Property Bucket0To30 As Decimal
        Public Property Bucket31To60 As Decimal
        Public Property Bucket61To90 As Decimal
        Public Property Bucket90Plus As Decimal
        Public Property Rows As IReadOnlyList(Of ArAgingRowDto) = Array.Empty(Of ArAgingRowDto)()
    End Class

    ' =========================================================================
    ' E-Wallet Payment Gateway & Intent Lifecycle
    ' =========================================================================

    Public NotInheritable Class PaymentGatewayOptions
        Public Property Provider As String = "Xendit"
        Public Property SecretKey As String = String.Empty
        Public Property BaseUrl As String = "https://api.xendit.co"
        Public Property RequestTimeoutSeconds As Integer = 15

        Public ReadOnly Property IsConfigured As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(SecretKey)
            End Get
        End Property
    End Class

    Public NotInheritable Class GatewaySessionResult
        Public Property SessionId As String = String.Empty
        Public Property CheckoutUrl As String = String.Empty
        Public Property ReferenceNumber As String = String.Empty
        Public Property Status As PaymentIntentStatus = PaymentIntentStatus.Pending
        Public Property ExpiresAtUtc As DateTime?
    End Class

    Public NotInheritable Class GatewaySessionStatusResult
        Public Property SessionId As String = String.Empty
        Public Property Status As PaymentIntentStatus
        Public Property PaymentId As String = String.Empty
        Public Property ReferenceNumber As String = String.Empty
        Public Property RawStatus As String = String.Empty
    End Class

    Public NotInheritable Class GatewayRefundResult
        Public Property RefundId As String = String.Empty
        Public Property Status As GatewayRefundStatus
        Public Property FailureMessage As String
        Public Property RawStatus As String = String.Empty
    End Class

    Public NotInheritable Class CreatePaymentIntentRequest
        Public Property CheckoutRequest As CheckoutRequest = New CheckoutRequest()
        Public Property PaymentMethodTypes As IReadOnlyList(Of String) = Nothing
        Public Property ExpirySeconds As Integer = 180
    End Class

    Public NotInheritable Class PaymentIntentPollResult
        Public Property Intent As PaymentIntent = New PaymentIntent()
        Public Property CheckoutResult As CheckoutResult
        Public Property FailureMessage As String
        Public Property IsTerminal As Boolean
    End Class

    Public NotInheritable Class PaymentIntentReconciliationResult
        Public Property CompletedCount As Integer
        Public Property ExpiredOrCancelledCount As Integer
        Public Property RefundedCount As Integer
        Public Property TransitionedToUnreconciledCount As Integer
        Public Property UnreachablePendingCount As Integer
        Public Property StillPendingRecoveryCount As Integer
        Public Property UnreconciledIntents As IReadOnlyList(Of PaymentIntent) = Array.Empty(Of PaymentIntent)()
    End Class

    Public NotInheritable Class CreditReturnHistoryItem
        Public Property ReturnDate As DateTime
        Public Property TransactionNumber As String = String.Empty
        Public Property ProductName As String = String.Empty
        Public Property QuantityReturned As Integer
        Public Property RefundAmount As Decimal
        Public Property AuthorizedBy As String = String.Empty
    End Class

    Public NotInheritable Class SalesReturnSlipLineDto
        Public Property ProductName As String = String.Empty
        Public Property QuantityReturned As Integer
        Public Property UnitPrice As Decimal
        Public Property RefundAmount As Decimal
        Public Property IsRestocked As Boolean
        Public Property Reason As String = String.Empty
        Public Property AuthorizedBy As String = String.Empty
    End Class

    Public NotInheritable Class SalesReturnSlipDto
        Public Property TransactionNumber As String = String.Empty
        Public Property ReceiptNumber As String = String.Empty
        Public Property ReturnDate As DateTime
        Public Property CustomerName As String = String.Empty
        Public Property RefundMethod As String = String.Empty
        Public Property ProcessedBy As String = String.Empty
        Public Property Lines As IReadOnlyList(Of SalesReturnSlipLineDto) = Array.Empty(Of SalesReturnSlipLineDto)()
    End Class

    Public NotInheritable Class CreditPaymentReceiptDto
        Public Property PaymentId As Integer
        Public Property CustomerName As String = String.Empty
        Public Property PaymentDate As DateTime
        Public Property PaymentMethod As PaymentMethod
        Public Property PaymentAmount As Decimal
        Public Property PreviousBalance As Decimal?
        Public Property NewBalance As Decimal
        Public Property ReceivedBy As String = String.Empty
        Public Property Notes As String
    End Class
End Namespace
