Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Enums

Namespace Domain
    Public NotInheritable Class ProductCategory
        Public Property Id As Integer
        Public Property Name As String = String.Empty
        Public Property Description As String = String.Empty
        Public Property IsDeleted As Boolean
        Public Property DeletedBy As String
        Public Property DeletedAt As DateTime?
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
    End Class

    Public NotInheritable Class Product
        Public Property Id As Integer
        Public Property Name As String = String.Empty
        Public Property Sku As String = String.Empty
        Public Property CategoryId As Integer
        Public Property CategoryName As String = String.Empty
        Public Property Description As String = String.Empty
        Public Property RetailPrice As Decimal
        Public Property Unit As String = String.Empty
        Public Property HasExpiry As Boolean
        Public Property DefaultVatTreatment As VatTreatment
        Public Property MinimumThreshold As Integer
        Public Property IsActive As Boolean = True
        Public Property IsDeleted As Boolean
        Public Property DeletedBy As String
        Public Property DeletedAt As DateTime?
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
    End Class

    Public NotInheritable Class ProductPriceHistoryEntry
        Public Property Id As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property OldPrice As Decimal
        Public Property NewPrice As Decimal
        Public Property ChangedAt As DateTime
        Public Property ChangedBy As String = String.Empty
        Public Property AuthorizedBy As String
        Public Property Reason As String = String.Empty
    End Class

    Public NotInheritable Class StockAlertConfig
        Public Property Id As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property ProductMinimumThreshold As Integer
        Public Property ExpiryAlertDays As Integer = 30
        Public Property IsAlertEnabled As Boolean = True
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
    End Class

    Public NotInheritable Class StockBatch
        Public Property Id As Integer
        Public Property ProductId As Integer
        Public Property QuantityReceived As Integer
        Public Property QuantityRemaining As Integer
        Public Property UnitCost As Decimal
        Public Property InitialGlCost As Decimal
        Public Property RemainingGlCost As Decimal
        Public Property ReceiptDate As DateTime
        Public Property ExpiryDate As DateTime?
        Public Property SourceApp As String = String.Empty
        Public Property SourcePurchaseOrderId As Integer?
        Public Property SupplierLotNumber As String
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
    End Class

    Public NotInheritable Class ShrinkageRecord
        Public Property Id As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property StockBatchId As Integer?
        Public Property QuantityLost As Integer
        Public Property UnitCost As Decimal
        Public Property TotalValue As Decimal
        Public Property Reason As String = String.Empty
        Public Property Notes As String = String.Empty
        Public Property RecordedDate As DateTime
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property AuthorizedBy As String
    End Class

    Public NotInheritable Class StockAuditRecord
        Public Property Id As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property ExpectedQuantity As Integer
        Public Property PhysicalCount As Integer
        Public Property Variance As Integer
        Public Property GlCostAdjusted As Decimal
        Public Property Reason As String = String.Empty
        Public Property Notes As String = String.Empty
        Public Property PerformedBy As String = String.Empty
        Public Property AuditedAt As DateTime
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class

    Public NotInheritable Class RestockRequest
        Public Property Id As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property RequestedQuantity As Integer
        Public Property CurrentStockSnapshot As Integer
        Public Property AvgDailySalesSnapshot As Decimal
        Public Property EstimatedDaysToStockout As Decimal?
        Public Property Urgency As String = RestockUrgency.Normal
        Public Property Reason As String = String.Empty
        Public Property Status As String = RestockRequestStatus.Open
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
End Namespace
