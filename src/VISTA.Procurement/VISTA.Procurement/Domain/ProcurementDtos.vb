Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Enums

Namespace Domain
    Public Class SaveVendorRequest
        Public Property Name As String = String.Empty
        Public Property ContactPerson As String = String.Empty
        Public Property Phone As String = String.Empty
        Public Property Email As String
        Public Property Address As String = String.Empty
        Public Property DefaultLeadTimeDays As Integer
        Public Property TaxIdNumber As String
        Public Property PaymentTermsDays As Integer = 30
        Public Property Notes As String
    End Class

    Public Class CreatePOLineDto
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property QuantityOrdered As Integer
        Public Property UnitCost As Decimal
    End Class

    Public Class SavePurchaseOrderRequest
        Public Property PurchaseOrderId As Integer?
        Public Property VendorId As Integer
        Public Property ExpectedDeliveryDate As DateTime?
        Public Property Notes As String
        Public Property ExpectedRowVersion As ULong?
        Public Property Lines As IReadOnlyList(Of CreatePOLineDto) = Array.Empty(Of CreatePOLineDto)()
    End Class

    Public Class ReceiveGoodsLineDto
        Public Property PurchaseOrderLineId As Integer
        Public Property QuantityReceived As Integer
        Public Property UnitCost As Decimal
        Public Property ExpiryDate As DateTime?
        Public Property SupplierLotNumber As String
        Public Property DiscrepancyNotes As String
        Public Property VatClassification As VatTreatment
    End Class

    Public Class CatalogIntakeUpsertItem
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property LastUnitCost As Decimal
    End Class

    Public Class StockBatchInsertDto
        Public Property ProductId As Integer
        Public Property QuantityReceived As Integer
        Public Property QuantityRemaining As Integer
        Public Property UnitCost As Decimal
        Public Property InitialGlCost As Decimal
        Public Property RemainingGlCost As Decimal
        Public Property ReceiptDate As DateTime
        Public Property ExpiryDate As DateTime?
        Public Property SupplierLotNumber As String
        Public Property SourcePurchaseOrderId As Integer?
        Public Property SourceApp As String = "VISTA.Procurement"
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class

    Public Class StockMovementInsertDto
        Public Property ProductId As Integer
        Public Property MovementType As String = String.Empty
        Public Property Quantity As Integer
        Public Property OccurredAt As DateTime
        Public Property SourceApp As String = "VISTA.Procurement"
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class

    Public Class ProductPriceHistoryInsertDto
        Public Property ProductId As Integer
        Public Property OldPrice As Decimal
        Public Property NewPrice As Decimal
        Public Property ChangedAt As DateTime
        Public Property ChangedBy As String = String.Empty
        Public Property AuthorizedBy As String
        Public Property Reason As String
    End Class

    Public Class SaveReorderConfigRequest
        Public Property ConfigId As Integer?
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property PreferredVendorId As Integer?
        Public Property MinimumThreshold As Integer
        Public Property SafetyStock As Integer
        Public Property DefaultOrderQuantity As Integer
        Public Property LeadTimeDays As Integer
        Public Property IsSeasonalItem As Boolean
        Public Property SeasonalMultiplier As Decimal = 1.0000D
        Public Property IsActive As Boolean = True
    End Class

    Public Class CatalogVendorOptionDto
        Public Property ProductId As Integer
        Public Property VendorId As Integer
        Public Property VendorName As String = String.Empty
        Public Property DefaultLeadTimeDays As Integer
        Public Property LastUnitCost As Decimal
    End Class

    Public Class IntakePricingDecision
        Public Property BatchUnitCost As Decimal
        Public Property OldRetailPrice As Decimal
        Public Property NewRetailPrice As Decimal
        Public Property ShouldUpdateRetailPrice As Boolean
    End Class

    Public Class ProductLookupDto
        Public Property Id As Integer
        Public Property Sku As String = String.Empty
        Public Property Name As String = String.Empty
        Public Property DefaultVatTreatment As VatTreatment
        Public Property RetailPrice As Decimal
        Public Property HasExpiry As Boolean
        Public Property Unit As String
        Public Property MinimumThreshold As Integer
        Public Property RowVersion As ULong

        Public ReadOnly Property DisplayLabel As String
            Get
                Dim cleanSku As String = If(Sku, String.Empty).Trim()
                Dim cleanName As String = If(Name, String.Empty).Trim()
                If String.IsNullOrEmpty(cleanSku) Then Return cleanName
                If String.IsNullOrEmpty(cleanName) Then Return cleanSku
                Return $"{cleanSku} — {cleanName}"
            End Get
        End Property
    End Class

    Public Class CurrentStockDto
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property MinimumThreshold As Integer
        Public Property CurrentQuantity As Long
        Public Property IsBelowThreshold As Boolean
    End Class

    Public Class VatConfigSnapshot
        Public Property IsVatRegistered As Boolean
        Public Property VatRate As Decimal
        Public Property BusinessName As String = String.Empty
        Public Property BusinessAddress As String = String.Empty
        Public Property BusinessTIN As String = String.Empty
    End Class

    Public Class PurchasingDashboardSummaryDto
        Public Property TotalOutstandingAp As Decimal
        Public Property OverdueApAmount As Decimal
        Public Property PendingDeliveriesCount As Integer
        Public Property PendingReordersCount As Integer
        Public Property UnacknowledgedPriceAlertsCount As Integer
        Public Property ActiveVendorsCount As Integer
        Public Property MonthlyTrend As IReadOnlyList(Of MonthlySpendPointDto) = Array.Empty(Of MonthlySpendPointDto)()
        Public Property TopVendors As IReadOnlyList(Of TopVendorSpendDto) = Array.Empty(Of TopVendorSpendDto)()
        Public Property PendingDeliveries As IReadOnlyList(Of PendingDeliveryRowDto) = Array.Empty(Of PendingDeliveryRowDto)()
    End Class

    Public Class MonthlySpendPointDto
        Public Property MonthKey As String = String.Empty
        Public Property MonthLabel As String = String.Empty
        Public Property TotalSpend As Decimal
        Public Property OrderCount As Integer
    End Class

    Public Class TopVendorSpendDto
        Public Property VendorId As Integer
        Public Property VendorName As String = String.Empty
        Public Property OrderCount As Integer
        Public Property TotalSpend As Decimal
    End Class

    Public Class PendingDeliveryRowDto
        Public Property PurchaseOrderId As Integer
        Public Property OrderNumber As String = String.Empty
        Public Property VendorName As String = String.Empty
        Public Property OrderDate As DateTime
        Public Property ExpectedDeliveryDate As DateTime?
        Public Property Status As PurchaseOrderStatus
        Public Property TotalAmount As Decimal
        Public Property IsOverdue As Boolean
    End Class

    Public Class ApAgingRowDto
        Public Property AccountsPayableId As Integer
        Public Property PurchaseOrderId As Integer
        Public Property OrderNumber As String = String.Empty
        Public Property VendorId As Integer
        Public Property VendorName As String = String.Empty
        Public Property InvoiceNumber As String
        Public Property InvoiceDate As DateTime
        Public Property DueDate As DateTime
        Public Property TotalAmount As Decimal
        Public Property PaidAsOfDate As Decimal
        Public Property BalanceAsOfDate As Decimal
        Public Property AgeDays As Integer
        Public Property AgingBucket As String = String.Empty
    End Class

    Public Class ApAgingSummaryDto
        Public Property AsOfDateUtc As DateTime
        Public Property TotalOutstanding As Decimal
        Public Property Bucket0To30 As Decimal
        Public Property Bucket31To60 As Decimal
        Public Property Bucket61To90 As Decimal
        Public Property Bucket90Plus As Decimal
        Public Property Rows As IReadOnlyList(Of ApAgingRowDto) = Array.Empty(Of ApAgingRowDto)()
    End Class

    Public Class ReorderCalculationBreakdownDto
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property CurrentStock As Long
        Public Property ExpiringWithinLeadTime As Integer
        Public Property EffectiveAvailableStock As Long
        Public Property OnOrderQty As Integer
        Public Property NetInventoryPosition As Long
        Public Property AvgDailySales As Decimal
        Public Property LeadTimeDays As Integer
        Public Property SafetyStock As Integer
        Public Property SeasonalMultiplier As Decimal
        Public Property ReorderPoint As Integer
        Public Property SuggestedQuantity As Integer
        Public Property ShouldTrigger As Boolean
    End Class

    Public Class ConvertReorderToPoLineDto
        Public Property ProductId As Integer
        Public Property QuantityOrdered As Integer
        Public Property UnitCost As Decimal
        Public Property SuggestionId As Integer?
        Public Property RestockRequestId As Integer?
    End Class

    Public Class ConvertReorderToPoRequest
        Public Property VendorId As Integer
        Public Property ExpectedDeliveryDate As DateTime?
        Public Property Notes As String
        Public Property Lines As IReadOnlyList(Of ConvertReorderToPoLineDto) = Array.Empty(Of ConvertReorderToPoLineDto)()
    End Class

    Public Class LiveReorderAlertSummaryDto
        Public Property PendingSuggestionsCount As Integer
        Public Property LiveLowStockWithoutSuggestionCount As Integer
        Public Property OpenRestockRequestsCount As Integer
        Public Property CriticalRestockRequestsCount As Integer
    End Class

    Public NotInheritable Class VendorReturnSettlementModes
        Public Const ApCredit As String = "ApCredit"
        Public Const CashRefund As String = "CashRefund"
        Public Const BankRefund As String = "BankRefund"

        Public Shared ReadOnly Allowed As IReadOnlyList(Of String) =
            New String() {ApCredit, CashRefund, BankRefund}

        Private Sub New()
        End Sub
    End Class

    Public Class ReturnableReceiptLineDto
        Public Property GoodsReceiptId As Integer
        Public Property ReceiptNumber As String = String.Empty
        Public Property PurchaseOrderId As Integer
        Public Property OrderNumber As String = String.Empty
        Public Property VendorId As Integer
        Public Property VendorName As String = String.Empty
        Public Property GoodsReceiptLineId As Integer
        Public Property StockBatchId As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property QuantityReceived As Integer
        Public Property PriorReturnedQuantity As Integer
        Public Property BatchQuantityRemaining As Integer
        Public Property BatchRemainingGlCost As Decimal
        Public Property GrossUnitCost As Decimal
        Public Property ExVatUnitCost As Decimal
        Public Property VatClassification As VatTreatment

        Public ReadOnly Property MaxReturnableQuantity As Integer
            Get
                Return Math.Max(0, Math.Min(QuantityReceived - PriorReturnedQuantity, BatchQuantityRemaining))
            End Get
        End Property
    End Class

    Public Class PostVendorReturnLineDto
        Public Property GoodsReceiptLineId As Integer
        Public Property StockBatchId As Integer
        Public Property QuantityReturned As Integer
    End Class

    Public Class PostVendorReturnRequest
        Public Property PurchaseOrderId As Integer
        Public Property GoodsReceiptId As Integer
        Public Property Reason As String = String.Empty
        Public Property SettlementMode As String = VendorReturnSettlementModes.ApCredit
        Public Property SupplierCreditMemoRef As String
        Public Property Notes As String
        Public Property Lines As IReadOnlyList(Of PostVendorReturnLineDto) = Array.Empty(Of PostVendorReturnLineDto)()
    End Class

    Public Class VendorReturnLineCalcResult
        Public Property GrossLineTotal As Decimal
        Public Property VatableSalesReversal As Decimal
        Public Property VatAmountReversal As Decimal
        Public Property GlInventoryCostReversal As Decimal
        Public Property RoundingVariance As Decimal
    End Class
End Namespace
