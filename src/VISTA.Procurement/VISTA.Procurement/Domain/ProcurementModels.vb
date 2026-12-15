Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Enums

Namespace Domain
    Public Class Vendor
        Public Property Id As Integer
        Public Property Name As String = String.Empty
        Public Property ContactPerson As String = String.Empty
        Public Property Phone As String = String.Empty
        Public Property Email As String
        Public Property Address As String = String.Empty
        Public Property DefaultLeadTimeDays As Integer
        Public Property TaxIdNumber As String
        Public Property PaymentTermsDays As Integer = 30
        Public Property Notes As String
        Public Property IsDeleted As Boolean
        Public Property DeletedBy As String
        Public Property DeletedAt As DateTime?
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
    End Class

    Public Class VendorProduct
        Public Property Id As Integer
        Public Property VendorId As Integer
        Public Property ProductId As Integer
        Public Property Sku As String = String.Empty
        Public Property ProductName As String = String.Empty
        Public Property LastUnitCost As Decimal
        Public Property Notes As String
        Public Property IsDeleted As Boolean
        Public Property DeletedBy As String
        Public Property DeletedAt As DateTime?
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
    End Class

    Public Class PurchaseOrder
        Public Property Id As Integer
        Public Property OrderNumber As String = String.Empty
        Public Property VendorId As Integer
        Public Property VendorName As String = String.Empty
        Public Property Status As PurchaseOrderStatus
        Public Property OrderDate As DateTime
        Public Property ExpectedDeliveryDate As DateTime?
        Public Property TotalAmount As Decimal
        Public Property Notes As String
        Public Property CancelledBy As String
        Public Property CancelledAt As DateTime?
        Public Property CancellationReason As String
        Public Property IsDeleted As Boolean
        Public Property DeletedBy As String
        Public Property DeletedAt As DateTime?
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
        Public Property Lines As List(Of PurchaseOrderLine) = New List(Of PurchaseOrderLine)()
    End Class

    Public Class PurchaseOrderLine
        Public Property Id As Integer
        Public Property PurchaseOrderId As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property QuantityOrdered As Integer
        Public Property UnitCost As Decimal
        Public Property LineTotal As Decimal
        Public Property DefaultVatTreatment As VatTreatment
        Public Property HasExpiry As Boolean
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
    End Class

    Public Class GoodsReceipt
        Public Property Id As Integer
        Public Property PurchaseOrderId As Integer
        Public Property ReceiptNumber As String = String.Empty
        Public Property ReceivedDate As DateTime
        Public Property ReceivedBy As String
        Public Property SupplierInvoiceNumber As String
        Public Property SupplierDeliveryReceiptNumber As String
        Public Property Notes As String
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property Lines As List(Of GoodsReceiptLine) = New List(Of GoodsReceiptLine)()
    End Class

    Public Class GoodsReceiptLine
        Public Property Id As Integer
        Public Property GoodsReceiptId As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property QuantityOrdered As Integer
        Public Property QuantityReceived As Integer
        Public Property UnitCost As Decimal
        Public Property ExpiryDate As DateTime?
        Public Property SupplierLotNumber As String
        Public Property HasDiscrepancy As Boolean
        Public Property DiscrepancyNotes As String
        Public Property VatClassification As VatTreatment
        Public Property VatableSales As Decimal
        Public Property VatAmount As Decimal
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class

    Public Class AccountsPayableEntry
        Public Property Id As Integer
        Public Property PurchaseOrderId As Integer
        Public Property OrderNumber As String = String.Empty
        Public Property VendorId As Integer
        Public Property VendorName As String = String.Empty
        Public Property InvoiceNumber As String
        Public Property InvoiceDate As DateTime
        Public Property DueDate As DateTime
        Public Property TotalAmount As Decimal
        Public Property AmountPaid As Decimal
        Public Property CreditApplied As Decimal
        Public Property Balance As Decimal
        Public Property IsPaid As Boolean
        Public Property Notes As String
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
    End Class

    Public Class PriceChangeAlert
        Public Property Id As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property VendorId As Integer
        Public Property VendorName As String = String.Empty
        Public Property PreviousUnitCost As Decimal
        Public Property NewUnitCost As Decimal
        Public Property ChangePercent As Decimal
        Public Property ChangeDirection As String = String.Empty
        Public Property GoodsReceiptId As Integer
        Public Property IsAcknowledged As Boolean
        Public Property AcknowledgedAt As DateTime?
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
    End Class

    Public Class ReorderConfig
        Public Property Id As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property PreferredVendorId As Integer?
        Public Property PreferredVendorName As String
        Public Property MinimumThreshold As Integer
        Public Property SafetyStock As Integer = 0
        Public Property DefaultOrderQuantity As Integer
        Public Property LeadTimeDays As Integer
        Public Property IsSeasonalItem As Boolean
        Public Property SeasonalMultiplier As Decimal = 1.0000D
        Public Property IsActive As Boolean = True
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
    End Class

    Public Class ReorderSuggestion
        Public Property Id As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property CurrentStock As Integer
        Public Property ReorderPoint As Integer
        Public Property SuggestedQuantity As Integer
        Public Property PreferredVendorId As Integer?
        Public Property PreferredVendorName As String
        Public Property EstimatedLeadTimeDays As Integer
        Public Property IsSeasonalAdjusted As Boolean
        Public Property Status As String = String.Empty
        Public Property ConvertedToPOId As Integer?
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
    End Class

    Public Class OrderSequence
        Public Property SeqKey As String = String.Empty
        Public Property NextValue As Integer
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
    End Class

    Public Class AccountsPayablePayment
        Public Property Id As Integer
        Public Property AccountsPayableId As Integer
        Public Property PaymentMethod As PaymentMethod
        Public Property AmountPaid As Decimal
        Public Property ReferenceNumber As String
        Public Property PaymentDateUtc As DateTime
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class

    Public Class RestockRequest
        Public Property Id As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property RequestedQuantity As Integer
        Public Property CurrentStockSnapshot As Integer
        Public Property AvgDailySalesSnapshot As Decimal
        Public Property EstimatedDaysToStockout As Decimal?
        Public Property Urgency As String = "Normal"
        Public Property Reason As String = String.Empty
        Public Property Status As String = "Open"
        Public Property ConvertedToPOId As Integer?
        Public Property RequestedBy As String = String.Empty
        Public Property RequestedAt As DateTime
        Public Property ReviewedBy As String
        Public Property ReviewedAt As DateTime?
        Public Property ReviewNotes As String
        Public Property RowVersion As ULong

        Public ReadOnly Property DisplayCode As String
            Get
                Return $"REQ-{Id:D4}"
            End Get
        End Property
    End Class

    Public Class VendorReturn
        Public Property Id As Integer
        Public Property ReturnNumber As String = String.Empty
        Public Property GoodsReceiptId As Integer
        Public Property PurchaseOrderId As Integer
        Public Property OrderNumber As String = String.Empty
        Public Property ReceiptNumber As String = String.Empty
        Public Property VendorId As Integer
        Public Property VendorName As String = String.Empty
        Public Property ReturnDate As DateTime
        Public Property Reason As String = String.Empty
        Public Property Notes As String
        Public Property SettlementMode As String = "ApCredit"
        Public Property SupplierCreditMemoRef As String
        Public Property TotalGrossAmount As Decimal
        Public Property TotalExVatAmount As Decimal
        Public Property TotalVatAmount As Decimal
        Public Property AuthorizedBy As String = String.Empty
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
        Public Property Lines As List(Of VendorReturnLine) = New List(Of VendorReturnLine)()
    End Class

    Public Class VendorReturnLine
        Public Property Id As Integer
        Public Property VendorReturnId As Integer
        Public Property GoodsReceiptLineId As Integer
        Public Property StockBatchId As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property QuantityReturned As Integer
        Public Property GrossUnitCost As Decimal
        Public Property ExVatUnitCost As Decimal
        Public Property VatClassification As VatTreatment
        Public Property GrossLineTotal As Decimal
        Public Property VatableSalesReversal As Decimal
        Public Property VatAmountReversal As Decimal
        Public Property GlInventoryCostReversal As Decimal
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class
End Namespace
