Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Enums

Namespace Domain
    Public NotInheritable Class SaveCategoryRequest
        Public Property Name As String = String.Empty
        Public Property Description As String = String.Empty
    End Class

    Public NotInheritable Class SaveProductRequest
        Public Property Name As String = String.Empty
        Public Property Sku As String = String.Empty
        Public Property CategoryId As Integer
        Public Property Description As String = String.Empty
        Public Property RetailPrice As Decimal
        Public Property Unit As String = String.Empty
        Public Property HasExpiry As Boolean
        Public Property DefaultVatTreatment As VatTreatment
        Public Property MinimumThreshold As Integer
        Public Property IsActive As Boolean = True
        Public Property PriceChangeReason As String = String.Empty
        Public Property AuthorizedBy As String = String.Empty
    End Class

    Public NotInheritable Class SaveAlertConfigRequest
        Public Property ProductId As Integer
        Public Property ExpiryAlertDays As Integer = 30
        Public Property IsAlertEnabled As Boolean = True
        Public Property ExpectedConfigRowVersion As ULong?
    End Class

    Public NotInheritable Class VatConfigSnapshot
        Public Property IsVatRegistered As Boolean
        Public Property VatRate As Decimal
    End Class

    Public NotInheritable Class WriteOffExpiredBatchRequest
        Public Property ProductId As Integer
        Public Property BatchId As Integer
        Public Property ExpectedBatchRowVersion As ULong
        Public Property Notes As String = String.Empty
        Public Property AuthorizedBy As String = String.Empty
    End Class

    Public NotInheritable Class RecordShrinkageRequest
        Public Property ProductId As Integer
        Public Property StockBatchId As Integer?
        Public Property ExpectedBatchRowVersion As ULong?
        Public Property QuantityLost As Integer
        Public Property Reason As String = String.Empty
        Public Property Notes As String = String.Empty
        Public Property AuthorizedBy As String = String.Empty
    End Class

    Public NotInheritable Class AuditPreparationDto
        Public Property ProductId As Integer
        Public Property ExpectedQuantity As Integer
        Public Property LatestRecordedUnitCost As Decimal?
        Public Property HasExpiry As Boolean
        Public Property HasPriorBatchHistory As Boolean
    End Class

    Public NotInheritable Class StockCountSubmission
        Public Property ProductId As Integer
        Public Property ExpectedSystemQuantity As Integer
        Public Property PhysicalCount As Integer
        Public Property Reason As String = "Stock Count"
        Public Property SurplusUnitCost As Decimal?
        Public Property SurplusExpiryDate As DateTime?
        Public Property Notes As String = String.Empty
    End Class

    Public NotInheritable Class StockMovementInsertDto
        Public Property ProductId As Integer
        Public Property MovementType As String = String.Empty
        Public Property Quantity As Integer
        Public Property OccurredAt As DateTime
        Public Property SourceApp As String = String.Empty
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class

    Public NotInheritable Class ExpenseRecordInsertDto
        Public Property RecordDate As DateTime
        Public Property Description As String = String.Empty
        Public Property Amount As Decimal
        Public Property SourceReferenceId As Integer
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class

    Public NotInheritable Class StockValuationResult
        Public Property CurrentStock As Integer
        Public Property TotalStockValue As Decimal
        Public Property WeightedAverageUnitCost As Decimal
        Public Property FifoOldestUnitCost As Decimal
    End Class

    Public NotInheritable Class VelocityClassificationResult
        Public Property AvgDailySales As Decimal
        Public Property Tier As VelocityTier
    End Class

    Public NotInheritable Class StockoutForecastResult
        Public Property EstimatedDaysUntilStockout As Decimal?
        Public Property EstimatedStockoutDate As DateTime?
        Public Property RiskLevel As StockoutRiskLevel
    End Class

    Public NotInheritable Class RetailMarginCheckResult
        Public Property IsBelowCost As Boolean
        Public Property ExVatRetailPrice As Decimal
        Public Property FifoUnitCost As Decimal
        Public Property UnitMargin As Decimal
    End Class

    Public NotInheritable Class ProductDashboardRowDto
        Public Property ProductId As Integer
        Public Property Sku As String = String.Empty
        Public Property ProductName As String = String.Empty
        Public Property CategoryName As String = String.Empty
        Public Property CurrentStock As Integer
        Public Property Unit As String = String.Empty
        Public Property RetailPrice As Decimal
        Public Property AverageUnitCost As Decimal
        Public Property FifoOldestUnitCost As Decimal
        Public Property StockValue As Decimal
        Public Property MinimumThreshold As Integer
        Public Property ExpiryAlertDays As Integer
        Public Property IsAlertEnabled As Boolean
        Public Property HasExpiry As Boolean
        Public Property VelocityTier As VelocityTier
        Public Property AvgDailySales As Decimal
        Public Property DaysUntilStockout As Decimal?
        Public Property StockoutRisk As StockoutRiskLevel
        Public Property StockStatus As String = String.Empty
        Public Property ExpiryBucket As ExpiryBucket
    End Class

    Public NotInheritable Class StockDashboardDto
        Public Property TotalActiveProducts As Integer
        Public Property TotalStockValue As Decimal
        Public Property CriticalStockCount As Integer
        Public Property LowStockCount As Integer
        Public Property NearExpiryBatchCount As Integer
        Public Property ExpiredBatchCount As Integer
        Public Property MonthlyShrinkageValue As Decimal
        Public Property Products As IReadOnlyList(Of ProductDashboardRowDto) = Array.Empty(Of ProductDashboardRowDto)()
    End Class

    Public NotInheritable Class StockMovementRowDto
        Public Property Id As Integer
        Public Property OccurredAt As DateTime
        Public Property MovementType As String = String.Empty
        Public Property Quantity As Integer
        Public Property SourceApp As String = String.Empty
        Public Property CreatedBy As String = String.Empty
    End Class

    Public NotInheritable Class ProductDetailDto
        Public Property Product As Product
        Public Property CurrentStock As Integer
        Public Property StockValue As Decimal
        Public Property StockBatches As IReadOnlyList(Of StockBatch) = Array.Empty(Of StockBatch)()
        Public Property ShrinkageHistory As IReadOnlyList(Of ShrinkageRecord) = Array.Empty(Of ShrinkageRecord)()
        Public Property RecentMovements As IReadOnlyList(Of StockMovementRowDto) = Array.Empty(Of StockMovementRowDto)()
    End Class

    Public NotInheritable Class ExpiryCandidateRow
        Public Property BatchId As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property Sku As String = String.Empty
        Public Property Unit As String = String.Empty
        Public Property QuantityRemaining As Integer
        Public Property UnitCost As Decimal
        Public Property ReceiptDate As DateTime
        Public Property ExpiryDate As DateTime
        Public Property SourcePurchaseOrderId As Integer?
        Public Property SupplierLotNumber As String
        Public Property RowVersion As ULong
    End Class

    Public NotInheritable Class ExpiryMonitorBatchDto
        Public Property BatchId As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property Sku As String = String.Empty
        Public Property Unit As String = String.Empty
        Public Property QuantityRemaining As Integer
        Public Property UnitCost As Decimal
        Public Property AtRiskValue As Decimal
        Public Property ReceiptDate As DateTime
        Public Property ExpiryDate As DateTime
        Public Property DaysUntilExpiry As Integer
        Public Property ExpiryBucket As ExpiryBucket
        Public Property SourcePurchaseOrderId As Integer?
        Public Property SupplierLotNumber As String
        Public Property RowVersion As ULong
    End Class

    Public NotInheritable Class CreateRestockRequestDto
        Public Property ProductId As Integer
        Public Property RequestedQuantity As Integer
        Public Property Urgency As String = RestockUrgency.Normal
        Public Property Reason As String = String.Empty
    End Class

    Public NotInheritable Class AuditPriorityInputItem
        Public Property ProductId As Integer
        Public Property Sku As String = String.Empty
        Public Property ProductName As String = String.Empty
        Public Property LastAuditedAtUtc As DateTime?
        Public Property VelocityTier As VelocityTier
        Public Property HasRecentShrinkage30d As Boolean
        Public Property StockValue As Decimal
    End Class

    Public NotInheritable Class AuditPriorityItemDto
        Public Property ProductId As Integer
        Public Property Sku As String = String.Empty
        Public Property ProductName As String = String.Empty
        Public Property LastAuditedAtUtc As DateTime?
        Public Property DaysSinceLastAudit As Integer?
        Public Property VelocityTier As VelocityTier
        Public Property StockValue As Decimal
        Public Property PriorityScore As Integer
        Public Property PriorityReason As String = String.Empty
    End Class
End Namespace
