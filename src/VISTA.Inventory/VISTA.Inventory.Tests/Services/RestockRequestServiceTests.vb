Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Repositories
Imports VISTA.Inventory.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports Xunit

Namespace Services
    Public Class RestockRequestServiceTests
        Implements IDisposable

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
        End Sub

        <Fact>
        Public Async Function CreateRequestAsync_SnapshotsVelocityAndLogsActivity() As Task
            SessionContext.InitializeSession(1, "inv_clerk", UserRole.InventoryClerk, PermissionCodes.AllCodes)
            Dim restockStore As New FakeRestockStore()
            Dim opsStore As New FakeOpsStore()
            Dim svc As New RestockRequestService(
                New FakeTxRunner(),
                New FakeCatalogStore() With {.ProductToReturn = New Product() With {.Id = 1, .Name = "Urea 46-0-0", .MinimumThreshold = 10, .IsDeleted = False}},
                opsStore,
                New FakeAnalyticsStore() With {.SalesByProduct = New Dictionary(Of Integer, Integer) From {{1, 45}}},
                restockStore)

            Dim created = Await svc.CreateRequestAsync(New CreateRestockRequestDto() With {
                .ProductId = 1,
                .RequestedQuantity = 25,
                .Urgency = RestockUrgency.High,
                .Reason = "Planting season surge"
            })

            Assert.Equal(101, created.Id)
            Assert.Equal(RestockRequestStatus.Open, created.Status)
            Assert.Equal(25, created.RequestedQuantity)
            Assert.Equal(1.5D, created.AvgDailySalesSnapshot)
            Assert.Equal("RESTOCK_REQUESTED", Assert.Single(opsStore.LoggedActions))
        End Function

        <Fact>
        Public Async Function CreateRequestAsync_BlocksDuplicateOpenRequest() As Task
            SessionContext.InitializeSession(1, "inv_clerk", UserRole.InventoryClerk, PermissionCodes.AllCodes)
            Dim restockStore As New FakeRestockStore() With {
                .ExistingOpenRequest = New RestockRequest() With {.Id = 55, .ProductId = 1, .Status = RestockRequestStatus.Open}
            }
            Dim svc As New RestockRequestService(
                New FakeTxRunner(),
                New FakeCatalogStore() With {.ProductToReturn = New Product() With {.Id = 1, .Name = "Urea 46-0-0", .IsDeleted = False}},
                New FakeOpsStore(),
                New FakeAnalyticsStore(),
                restockStore)

            Dim ex = Await Assert.ThrowsAsync(Of InvalidOperationException)(
                Function() svc.CreateRequestAsync(New CreateRestockRequestDto() With {
                    .ProductId = 1,
                    .RequestedQuantity = 10,
                    .Urgency = RestockUrgency.Normal,
                    .Reason = "Need stock"
                }))

            Assert.Contains("open restock request", ex.Message, StringComparison.OrdinalIgnoreCase)
        End Function

        <Fact>
        Public Async Function CreateRequestAsync_BlocksOwnerReadOnlyRole() As Task
            SessionContext.InitializeSession(1, "owner", UserRole.Owner, PermissionCodes.AllCodes)
            Dim svc As New RestockRequestService(
                New FakeTxRunner(),
                New FakeCatalogStore(),
                New FakeOpsStore(),
                New FakeAnalyticsStore(),
                New FakeRestockStore())

            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(
                Function() svc.CreateRequestAsync(New CreateRestockRequestDto() With {
                    .ProductId = 1,
                    .RequestedQuantity = 10,
                    .Urgency = RestockUrgency.Normal,
                    .Reason = "Read-only test"
                }))
        End Function

        <Fact>
        Public Async Function CancelRequestAsync_CancelsOpenRequestAndDetectsConcurrencyConflict() As Task
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim restockStore As New FakeRestockStore() With {.CancelAffectedRows = 1}
            Dim svc As New RestockRequestService(
                New FakeTxRunner(),
                New FakeCatalogStore(),
                New FakeOpsStore(),
                New FakeAnalyticsStore(),
                restockStore)

            Await svc.CancelRequestAsync(12, 3UL)
            Assert.Equal(12, restockStore.LastCancelledId)

            Dim requests = Await svc.GetRequestsAsync()
            Assert.Empty(requests)

            restockStore.CancelAffectedRows = 0
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(
                Function() svc.CancelRequestAsync(12, 3UL))
        End Function

        Private NotInheritable Class FakeTx
            Implements IInventoryTransaction
            Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
                Return ValueTask.CompletedTask
            End Function
        End Class

        Private NotInheritable Class FakeTxRunner
            Implements IInventoryTransactionRunner
            Public Async Function RunInTransactionAsync(Of T)(work As Func(Of IInventoryTransaction, CancellationToken, Task(Of T)), Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IInventoryTransactionRunner.RunInTransactionAsync
                Return Await work(New FakeTx(), ct).ConfigureAwait(False)
            End Function
            Public Async Function RunInTransactionAsync(work As Func(Of IInventoryTransaction, CancellationToken, Task), Optional ct As CancellationToken = Nothing) As Task Implements IInventoryTransactionRunner.RunInTransactionAsync
                Await work(New FakeTx(), ct).ConfigureAwait(False)
            End Function
        End Class

        Private NotInheritable Class FakeCatalogStore
            Implements IInventoryCatalogStore
            Public Property ProductToReturn As Product
            Public Function GetCategoriesAsync(includeDeleted As Boolean, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductCategory)) Implements IInventoryCatalogStore.GetCategoriesAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetCategoryByIdAsync(id As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of ProductCategory) Implements IInventoryCatalogStore.GetCategoryByIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function HasNonDeletedProductsInCategoryAsync(tx As IInventoryTransaction, categoryId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IInventoryCatalogStore.HasNonDeletedProductsInCategoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertCategoryAsync(tx As IInventoryTransaction, category As ProductCategory, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.InsertCategoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateCategoryAsync(tx As IInventoryTransaction, category As ProductCategory, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.UpdateCategoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function SoftDeleteCategoryAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.SoftDeleteCategoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function RestoreCategoryAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.RestoreCategoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetProductsAsync(includeDeleted As Boolean, Optional categoryId As Integer? = Nothing, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Product)) Implements IInventoryCatalogStore.GetProductsAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetProductByIdAsync(id As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Product) Implements IInventoryCatalogStore.GetProductByIdAsync
                Return Task.FromResult(ProductToReturn)
            End Function
            Public Function HasRemainingStockForProductAsync(tx As IInventoryTransaction, productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IInventoryCatalogStore.HasRemainingStockForProductAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertProductAsync(tx As IInventoryTransaction, product As Product, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.InsertProductAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateProductAsync(tx As IInventoryTransaction, product As Product, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.UpdateProductAsync
                Throw New NotImplementedException()
            End Function
            Public Function SoftDeleteProductAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.SoftDeleteProductAsync
                Throw New NotImplementedException()
            End Function
            Public Function RestoreProductAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.RestoreProductAsync
                Throw New NotImplementedException()
            End Function
            Public Function SyncExistingAlertConfigMinimumThresholdAsync(tx As IInventoryTransaction, productId As Integer, minimumThreshold As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IInventoryCatalogStore.SyncExistingAlertConfigMinimumThresholdAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertProductPriceHistoryAsync(tx As IInventoryTransaction, productId As Integer, oldPrice As Decimal, newPrice As Decimal, changedBy As String, authorizedBy As String, reason As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IInventoryCatalogStore.InsertProductPriceHistoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetPriceHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductPriceHistoryEntry)) Implements IInventoryCatalogStore.GetPriceHistoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetVatConfigurationAsync(Optional tx As IInventoryTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot) Implements IInventoryCatalogStore.GetVatConfigurationAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetAlertConfigByProductIdAsync(productId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of StockAlertConfig) Implements IInventoryCatalogStore.GetAlertConfigByProductIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpsertAlertConfigAsync(tx As IInventoryTransaction, productId As Integer, expiryAlertDays As Integer, isAlertEnabled As Boolean, initialMinimumThreshold As Integer, expectedConfigRowVersion As ULong?, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.UpsertAlertConfigAsync
                Throw New NotImplementedException()
            End Function
            Public Function IsActiveAuthorizerAsync(tx As IInventoryTransaction, username As String, Optional utcNow As DateTime? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IInventoryCatalogStore.IsActiveAuthorizerAsync
                Throw New NotImplementedException()
            End Function
        End Class

        Private NotInheritable Class FakeOpsStore
            Implements IStockOperationsStore
            Public ReadOnly Property LoggedActions As New List(Of String)()
            Public Function IsManilaPeriodOpenAsync(tx As IInventoryTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IStockOperationsStore.IsManilaPeriodOpenAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetOpenManilaPeriodIdAsync(tx As IInventoryTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IStockOperationsStore.GetOpenManilaPeriodIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetExpectedAuditQuantityAsync(productId As Integer, manilaTodayStartUtc As DateTime, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.GetExpectedAuditQuantityAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetBatchesForProductAsync(productId As Integer, Optional includeZeroRemaining As Boolean = False, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional unexpiredCutoffUtc As DateTime? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockBatch)) Implements IStockOperationsStore.GetBatchesForProductAsync
                Dim list As IReadOnlyList(Of StockBatch) = New List(Of StockBatch) From {New StockBatch() With {.Id = 1, .ProductId = productId, .QuantityRemaining = 5}}
                Return Task.FromResult(list)
            End Function
            Public Function GetBatchByIdAsync(batchId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of StockBatch) Implements IStockOperationsStore.GetBatchByIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetLatestRecordedUnitCostAsync(productId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Decimal?) Implements IStockOperationsStore.GetLatestRecordedUnitCostAsync
                Throw New NotImplementedException()
            End Function
            Public Function DeductBatchQuantityAsync(tx As IInventoryTransaction, batchId As Integer, quantityToDeduct As Integer, glCostToDeduct As Decimal, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.DeductBatchQuantityAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertSurplusBatchAsync(tx As IInventoryTransaction, batch As StockBatch, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertSurplusBatchAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertJournalEntryAsync(tx As IInventoryTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertJournalEntryAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertStockMovementsAsync(tx As IInventoryTransaction, movements As IReadOnlyList(Of StockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task Implements IStockOperationsStore.InsertStockMovementsAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertShrinkageRecordAsync(tx As IInventoryTransaction, record As ShrinkageRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertShrinkageRecordAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertExpenseRecordAsync(tx As IInventoryTransaction, expense As ExpenseRecordInsertDto, Optional ct As CancellationToken = Nothing) As Task Implements IStockOperationsStore.InsertExpenseRecordAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetShrinkageHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ShrinkageRecord)) Implements IStockOperationsStore.GetShrinkageHistoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetTotalShrinkageValueAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IStockOperationsStore.GetTotalShrinkageValueAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertStockAuditRecordAsync(tx As IInventoryTransaction, audit As StockAuditRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertStockAuditRecordAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetAuditHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord)) Implements IStockOperationsStore.GetAuditHistoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetLatestAuditPerProductAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord)) Implements IStockOperationsStore.GetLatestAuditPerProductAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetExpiryCandidateBatchesAsync(cutoffEndUtc As DateTime, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpiryCandidateRow)) Implements IStockOperationsStore.GetExpiryCandidateBatchesAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertActivityLogAsync(tx As IInventoryTransaction, entry As ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IStockOperationsStore.InsertActivityLogAsync
                LoggedActions.Add(entry.ActionType)
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class FakeAnalyticsStore
            Implements IInventoryAnalyticsStore
            Public Property SalesByProduct As IReadOnlyDictionary(Of Integer, Integer) = New Dictionary(Of Integer, Integer)()
            Public Function GetActiveDashboardSnapshotAsync(Optional ct As CancellationToken = Nothing) As Task(Of (Products As IReadOnlyList(Of Product), NonZeroBatches As IReadOnlyList(Of StockBatch), AlertConfigs As IReadOnlyDictionary(Of Integer, StockAlertConfig))) Implements IInventoryAnalyticsStore.GetActiveDashboardSnapshotAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetProductDetailDataAsync(productId As Integer, movementCutoffUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (Product As Product, Batches As IReadOnlyList(Of StockBatch), ShrinkageHistory As IReadOnlyList(Of ShrinkageRecord), RecentMovements As IReadOnlyList(Of StockMovementRowDto))) Implements IInventoryAnalyticsStore.GetProductDetailDataAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetNetPosSalesByProductAsync(windowStartUtc As DateTime, windowEndUtcExclusive As DateTime, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IInventoryAnalyticsStore.GetNetPosSalesByProductAsync
                Return Task.FromResult(SalesByProduct)
            End Function
            Public Function GetTotalShrinkageValueAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IInventoryAnalyticsStore.GetTotalShrinkageValueAsync
                Return Task.FromResult(0D)
            End Function
            Public Function GetProductIdsWithShrinkageAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlySet(Of Integer)) Implements IInventoryAnalyticsStore.GetProductIdsWithShrinkageAsync
                Return Task.FromResult(Of IReadOnlySet(Of Integer))(New HashSet(Of Integer)())
            End Function
        End Class

        Private NotInheritable Class FakeRestockStore
            Implements IRestockRequestStore
            Public Property ExistingOpenRequest As RestockRequest
            Public Property CancelAffectedRows As Integer = 1
            Public Property LastCancelledId As Integer
            Public Function InsertRestockRequestAsync(tx As IInventoryTransaction, request As RestockRequest, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IRestockRequestStore.InsertRestockRequestAsync
                Return Task.FromResult(101)
            End Function
            Public Function GetRestockRequestsAsync(Optional statusFilter As String = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest)) Implements IRestockRequestStore.GetRestockRequestsAsync
                Dim list As IReadOnlyList(Of RestockRequest) = Array.Empty(Of RestockRequest)()
                Return Task.FromResult(list)
            End Function
            Public Function GetOpenRestockRequestForProductAsync(tx As IInventoryTransaction, productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of RestockRequest) Implements IRestockRequestStore.GetOpenRestockRequestForProductAsync
                Return Task.FromResult(ExistingOpenRequest)
            End Function
            Public Function CancelRestockRequestAsync(tx As IInventoryTransaction, requestId As Integer, expectedRowVersion As ULong, username As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IRestockRequestStore.CancelRestockRequestAsync
                LastCancelledId = requestId
                Return Task.FromResult(CancelAffectedRows)
            End Function
        End Class
    End Class
End Namespace
