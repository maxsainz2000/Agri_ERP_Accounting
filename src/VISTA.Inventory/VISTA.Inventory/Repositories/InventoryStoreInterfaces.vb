Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Inventory.Domain
Imports VISTA.Shared.Finance

Namespace Repositories
    Public Interface IInventoryTransaction
        Inherits IAsyncDisposable
    End Interface

    Public Interface IInventoryTransactionRunner
        Function RunInTransactionAsync(Of T)(
            work As Func(Of IInventoryTransaction, CancellationToken, Task(Of T)),
            Optional ct As CancellationToken = Nothing) As Task(Of T)
        Function RunInTransactionAsync(
            work As Func(Of IInventoryTransaction, CancellationToken, Task),
            Optional ct As CancellationToken = Nothing) As Task
    End Interface

    Public Interface IInventoryCatalogStore
        Function GetCategoriesAsync(includeDeleted As Boolean, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductCategory))
        Function GetCategoryByIdAsync(id As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of ProductCategory)
        Function HasNonDeletedProductsInCategoryAsync(tx As IInventoryTransaction, categoryId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
        Function InsertCategoryAsync(tx As IInventoryTransaction, category As ProductCategory, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function UpdateCategoryAsync(tx As IInventoryTransaction, category As ProductCategory, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function SoftDeleteCategoryAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function RestoreCategoryAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function GetProductsAsync(includeDeleted As Boolean, Optional categoryId As Integer? = Nothing, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Product))
        Function GetProductByIdAsync(id As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Product)
        Function HasRemainingStockForProductAsync(tx As IInventoryTransaction, productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
        Function InsertProductAsync(tx As IInventoryTransaction, product As Product, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function UpdateProductAsync(tx As IInventoryTransaction, product As Product, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function SoftDeleteProductAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function RestoreProductAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function SyncExistingAlertConfigMinimumThresholdAsync(tx As IInventoryTransaction, productId As Integer, minimumThreshold As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task
        Function InsertProductPriceHistoryAsync(tx As IInventoryTransaction, productId As Integer, oldPrice As Decimal, newPrice As Decimal, changedBy As String, authorizedBy As String, reason As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task
        Function GetPriceHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductPriceHistoryEntry))
        Function GetVatConfigurationAsync(Optional tx As IInventoryTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot)
        Function GetAlertConfigByProductIdAsync(productId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of StockAlertConfig)
        Function UpsertAlertConfigAsync(tx As IInventoryTransaction, productId As Integer, expiryAlertDays As Integer, isAlertEnabled As Boolean, initialMinimumThreshold As Integer, expectedConfigRowVersion As ULong?, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function IsActiveAuthorizerAsync(tx As IInventoryTransaction, username As String, Optional utcNow As DateTime? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
    End Interface

    Public Interface IStockOperationsStore
        Function IsManilaPeriodOpenAsync(tx As IInventoryTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
        Function GetOpenManilaPeriodIdAsync(tx As IInventoryTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?)
        Function GetExpectedAuditQuantityAsync(productId As Integer, manilaTodayStartUtc As DateTime, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function GetBatchesForProductAsync(productId As Integer, Optional includeZeroRemaining As Boolean = False, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional unexpiredCutoffUtc As DateTime? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockBatch))
        Function GetBatchByIdAsync(batchId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of StockBatch)
        Function GetLatestRecordedUnitCostAsync(productId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Decimal?)
        Function DeductBatchQuantityAsync(tx As IInventoryTransaction, batchId As Integer, quantityToDeduct As Integer, glCostToDeduct As Decimal, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function InsertSurplusBatchAsync(tx As IInventoryTransaction, batch As StockBatch, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function InsertJournalEntryAsync(tx As IInventoryTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function InsertStockMovementsAsync(tx As IInventoryTransaction, movements As IReadOnlyList(Of StockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task
        Function InsertShrinkageRecordAsync(tx As IInventoryTransaction, record As ShrinkageRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function InsertExpenseRecordAsync(tx As IInventoryTransaction, expense As ExpenseRecordInsertDto, Optional ct As CancellationToken = Nothing) As Task
        Function GetShrinkageHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ShrinkageRecord))
        Function GetTotalShrinkageValueAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal)
        Function InsertStockAuditRecordAsync(tx As IInventoryTransaction, audit As StockAuditRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function GetAuditHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord))
        Function GetLatestAuditPerProductAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord))
        Function GetExpiryCandidateBatchesAsync(cutoffEndUtc As DateTime, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpiryCandidateRow))
        Function InsertActivityLogAsync(tx As IInventoryTransaction, entry As VISTA.Shared.Security.ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task
    End Interface

    Public Interface IInventoryAnalyticsStore
        Function GetActiveDashboardSnapshotAsync(Optional ct As CancellationToken = Nothing) As Task(Of (Products As IReadOnlyList(Of Product), NonZeroBatches As IReadOnlyList(Of StockBatch), AlertConfigs As IReadOnlyDictionary(Of Integer, StockAlertConfig)))
        Function GetProductDetailDataAsync(productId As Integer, movementCutoffUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (Product As Product, Batches As IReadOnlyList(Of StockBatch), ShrinkageHistory As IReadOnlyList(Of ShrinkageRecord), RecentMovements As IReadOnlyList(Of StockMovementRowDto)))
        Function GetNetPosSalesByProductAsync(windowStartUtc As DateTime, windowEndUtcExclusive As DateTime, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer))
        Function GetTotalShrinkageValueAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal)
        Function GetProductIdsWithShrinkageAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlySet(Of Integer))
    End Interface

    Public Interface IRestockRequestStore
        Function InsertRestockRequestAsync(tx As IInventoryTransaction, request As RestockRequest, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function GetRestockRequestsAsync(Optional statusFilter As String = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest))
        Function GetOpenRestockRequestForProductAsync(tx As IInventoryTransaction, productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of RestockRequest)
        Function CancelRestockRequestAsync(tx As IInventoryTransaction, requestId As Integer, expectedRowVersion As ULong, username As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    End Interface
End Namespace
