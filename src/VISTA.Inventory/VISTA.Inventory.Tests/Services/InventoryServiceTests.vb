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
    Friend NotInheritable Class FakeInventoryTx
        Implements IInventoryTransaction, IDisposable

        Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
            Return ValueTask.CompletedTask
        End Function

        Public Sub Dispose() Implements IDisposable.Dispose
        End Sub
    End Class

    Friend NotInheritable Class FakeInventoryTxRunner
        Implements IInventoryTransactionRunner

        Public Async Function RunInTransactionAsync(Of T)(
            work As Func(Of IInventoryTransaction, CancellationToken, Task(Of T)),
            Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IInventoryTransactionRunner.RunInTransactionAsync

            Using tx As New FakeInventoryTx()
                Return Await work(tx, ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function RunInTransactionAsync(
            work As Func(Of IInventoryTransaction, CancellationToken, Task),
            Optional ct As CancellationToken = Nothing) As Task Implements IInventoryTransactionRunner.RunInTransactionAsync

            Using tx As New FakeInventoryTx()
                Await work(tx, ct).ConfigureAwait(False)
            End Using
        End Function
    End Class

    Friend NotInheritable Class FakeCatalogStore
        Implements IInventoryCatalogStore

        Public ReadOnly Categories As New Dictionary(Of Integer, ProductCategory)()
        Public ReadOnly Products As New Dictionary(Of Integer, Product)()
        Public ReadOnly AlertConfigs As New Dictionary(Of Integer, StockAlertConfig)()
        Public ReadOnly PriceHistory As New List(Of ProductPriceHistoryEntry)()
        Public ReadOnly ActiveAuthorizers As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {"manager"}
        Public ReadOnly LockLog As New List(Of String)()
        Public Property LastAuthorizerUtcNow As DateTime?
        Public Property VatConfig As New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = 0.12D}
        Public Property RemainingStockProducts As New HashSet(Of Integer)()
        Public Property ForceZeroUpdateRows As Boolean
        Public Property NextCategoryId As Integer = 10
        Public Property NextProductId As Integer = 100

        Public Function GetCategoriesAsync(includeDeleted As Boolean, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductCategory)) Implements IInventoryCatalogStore.GetCategoriesAsync
            Dim list As IReadOnlyList(Of ProductCategory) = Categories.Values.Where(Function(c) includeDeleted OrElse Not c.IsDeleted).ToList()
            Return Task.FromResult(list)
        End Function

        Public Function GetCategoryByIdAsync(id As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of ProductCategory) Implements IInventoryCatalogStore.GetCategoryByIdAsync
            Dim c As ProductCategory = Nothing
            Categories.TryGetValue(id, c)
            Return Task.FromResult(c)
        End Function

        Public Function HasNonDeletedProductsInCategoryAsync(tx As IInventoryTransaction, categoryId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IInventoryCatalogStore.HasNonDeletedProductsInCategoryAsync
            Return Task.FromResult(Products.Values.Any(Function(p) p.CategoryId = categoryId AndAlso Not p.IsDeleted))
        End Function

        Public Function InsertCategoryAsync(tx As IInventoryTransaction, category As ProductCategory, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.InsertCategoryAsync
            NextCategoryId += 1
            category.Id = NextCategoryId
            Categories(category.Id) = category
            Return Task.FromResult(category.Id)
        End Function

        Public Function UpdateCategoryAsync(tx As IInventoryTransaction, category As ProductCategory, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.UpdateCategoryAsync
            If ForceZeroUpdateRows Then Return Task.FromResult(0)
            Dim existing As ProductCategory = Nothing
            If Not Categories.TryGetValue(category.Id, existing) OrElse existing.RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
            category.RowVersion = expectedRowVersion + 1UL
            Categories(category.Id) = category
            Return Task.FromResult(1)
        End Function

        Public Function SoftDeleteCategoryAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.SoftDeleteCategoryAsync
            If ForceZeroUpdateRows Then Return Task.FromResult(0)
            Dim c As ProductCategory = Nothing
            If Not Categories.TryGetValue(id, c) OrElse c.IsDeleted OrElse c.RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
            c.IsDeleted = True
            c.DeletedBy = deletedBy
            c.DeletedAt = deletedAtUtc
            c.RowVersion = expectedRowVersion + 1UL
            Return Task.FromResult(1)
        End Function

        Public Function RestoreCategoryAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.RestoreCategoryAsync
            If ForceZeroUpdateRows Then Return Task.FromResult(0)
            Dim c As ProductCategory = Nothing
            If Not Categories.TryGetValue(id, c) OrElse Not c.IsDeleted OrElse c.RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
            c.IsDeleted = False
            c.DeletedBy = Nothing
            c.DeletedAt = Nothing
            c.RowVersion = expectedRowVersion + 1UL
            Return Task.FromResult(1)
        End Function

        Public Function GetProductsAsync(includeDeleted As Boolean, Optional categoryId As Integer? = Nothing, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Product)) Implements IInventoryCatalogStore.GetProductsAsync
            Dim q = Products.Values.Where(Function(p) includeDeleted OrElse Not p.IsDeleted)
            If categoryId.HasValue Then q = q.Where(Function(p) p.CategoryId = categoryId.Value)
            If Not String.IsNullOrWhiteSpace(searchTerm) Then q = q.Where(Function(p) p.Name.Contains(searchTerm.Trim(), StringComparison.OrdinalIgnoreCase))
            Return Task.FromResult(CType(q.ToList(), IReadOnlyList(Of Product)))
        End Function

        Public Function GetProductByIdAsync(id As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Product) Implements IInventoryCatalogStore.GetProductByIdAsync
            Dim p As Product = Nothing
            Products.TryGetValue(id, p)
            Return Task.FromResult(p)
        End Function

        Public Function HasRemainingStockForProductAsync(tx As IInventoryTransaction, productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IInventoryCatalogStore.HasRemainingStockForProductAsync
            Return Task.FromResult(RemainingStockProducts.Contains(productId))
        End Function

        Public Function InsertProductAsync(tx As IInventoryTransaction, product As Product, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.InsertProductAsync
            NextProductId += 1
            product.Id = NextProductId
            Products(product.Id) = product
            Return Task.FromResult(product.Id)
        End Function

        Public Function UpdateProductAsync(tx As IInventoryTransaction, product As Product, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.UpdateProductAsync
            LockLog.Add("UpdateProduct")
            If ForceZeroUpdateRows Then Return Task.FromResult(0)
            Dim existing As Product = Nothing
            If Not Products.TryGetValue(product.Id, existing) OrElse existing.RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
            product.RowVersion = expectedRowVersion + 1UL
            Products(product.Id) = product
            Return Task.FromResult(1)
        End Function

        Public Function SoftDeleteProductAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.SoftDeleteProductAsync
            If ForceZeroUpdateRows Then Return Task.FromResult(0)
            Dim p As Product = Nothing
            If Not Products.TryGetValue(id, p) OrElse p.IsDeleted OrElse p.RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
            p.IsDeleted = True
            p.RowVersion = expectedRowVersion + 1UL
            Return Task.FromResult(1)
        End Function

        Public Function RestoreProductAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.RestoreProductAsync
            If ForceZeroUpdateRows Then Return Task.FromResult(0)
            Dim p As Product = Nothing
            If Not Products.TryGetValue(id, p) OrElse Not p.IsDeleted OrElse p.RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
            p.IsDeleted = False
            p.RowVersion = expectedRowVersion + 1UL
            Return Task.FromResult(1)
        End Function

        Public Function SyncExistingAlertConfigMinimumThresholdAsync(tx As IInventoryTransaction, productId As Integer, minimumThreshold As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IInventoryCatalogStore.SyncExistingAlertConfigMinimumThresholdAsync
            LockLog.Add("SyncAlertConfig")
            If AlertConfigs.ContainsKey(productId) Then
                AlertConfigs(productId).ProductMinimumThreshold = minimumThreshold
                AlertConfigs(productId).RowVersion += 1UL
            End If
            Return Task.CompletedTask
        End Function

        Public Function InsertProductPriceHistoryAsync(tx As IInventoryTransaction, productId As Integer, oldPrice As Decimal, newPrice As Decimal, changedBy As String, authorizedBy As String, reason As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IInventoryCatalogStore.InsertProductPriceHistoryAsync
            LockLog.Add("InsertPriceHistory")
            PriceHistory.Add(New ProductPriceHistoryEntry() With {
                .Id = PriceHistory.Count + 1,
                .ProductId = productId,
                .OldPrice = oldPrice,
                .NewPrice = newPrice,
                .ChangedBy = changedBy,
                .AuthorizedBy = authorizedBy,
                .Reason = reason,
                .ChangedAt = utcNow
            })
            Return Task.CompletedTask
        End Function

        Public Function GetPriceHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductPriceHistoryEntry)) Implements IInventoryCatalogStore.GetPriceHistoryAsync
            Dim list = PriceHistory.Where(Function(h) Not productId.HasValue OrElse h.ProductId = productId.Value).Take(limit).ToList()
            Return Task.FromResult(CType(list, IReadOnlyList(Of ProductPriceHistoryEntry)))
        End Function

        Public Function GetVatConfigurationAsync(Optional tx As IInventoryTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot) Implements IInventoryCatalogStore.GetVatConfigurationAsync
            Return Task.FromResult(VatConfig)
        End Function

        Public Function GetAlertConfigByProductIdAsync(productId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of StockAlertConfig) Implements IInventoryCatalogStore.GetAlertConfigByProductIdAsync
            Dim p As Product = Nothing
            If Not Products.TryGetValue(productId, p) OrElse p.IsDeleted Then Return Task.FromResult(Of StockAlertConfig)(Nothing)
            Dim cfg As StockAlertConfig = Nothing
            If AlertConfigs.TryGetValue(productId, cfg) Then Return Task.FromResult(cfg)
            Return Task.FromResult(New StockAlertConfig() With {.ProductId = productId, .ProductName = p.Name, .ProductMinimumThreshold = p.MinimumThreshold, .ExpiryAlertDays = 30, .IsAlertEnabled = True, .RowVersion = 0UL})
        End Function

        Public Function UpsertAlertConfigAsync(tx As IInventoryTransaction, productId As Integer, expiryAlertDays As Integer, isAlertEnabled As Boolean, initialMinimumThreshold As Integer, expectedConfigRowVersion As ULong?, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.UpsertAlertConfigAsync
            If ForceZeroUpdateRows Then Return Task.FromResult(0)
            If Not expectedConfigRowVersion.HasValue OrElse expectedConfigRowVersion.Value = 0UL Then
                If AlertConfigs.ContainsKey(productId) Then Throw New ConcurrencyConflictException("Inv_StockAlertConfigs", productId.ToString())
                AlertConfigs(productId) = New StockAlertConfig() With {
                    .Id = AlertConfigs.Count + 1,
                    .ProductId = productId,
                    .ProductMinimumThreshold = initialMinimumThreshold,
                    .ExpiryAlertDays = expiryAlertDays,
                    .IsAlertEnabled = isAlertEnabled,
                    .RowVersion = 1UL
                }
                Return Task.FromResult(1)
            End If
            Dim existing = AlertConfigs(productId)
            If existing.RowVersion <> expectedConfigRowVersion.Value Then Return Task.FromResult(0)
            existing.ExpiryAlertDays = expiryAlertDays
            existing.IsAlertEnabled = isAlertEnabled
            existing.RowVersion += 1UL
            Return Task.FromResult(1)
        End Function

        Public Function IsActiveAuthorizerAsync(tx As IInventoryTransaction, username As String, Optional utcNow As DateTime? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IInventoryCatalogStore.IsActiveAuthorizerAsync
            LockLog.Add("IsActiveAuthorizer")
            LastAuthorizerUtcNow = utcNow
            Return Task.FromResult(ActiveAuthorizers.Contains(username))
        End Function
    End Class

    Friend NotInheritable Class FakeOperationsStore
        Implements IStockOperationsStore

        Public ReadOnly LockLog As New List(Of String)()
        Public Property PeriodOpen As Boolean = True
        Public Property ExpectedAuditQtyOverride As Integer?
        Public Property LatestUnitCostOverride As Decimal?
        Public Property ForceZeroDeduct As Boolean
        Public ReadOnly Batches As New Dictionary(Of Integer, StockBatch)()
        Public ReadOnly Movements As New List(Of StockMovementInsertDto)()
        Public ReadOnly Shrinkages As New List(Of ShrinkageRecord)()
        Public ReadOnly Expenses As New List(Of ExpenseRecordInsertDto)()
        Public ReadOnly Audits As New List(Of StockAuditRecord)()
        Public ReadOnly ExpiryCandidates As New List(Of ExpiryCandidateRow)()
        Public ReadOnly JournalEntries As New List(Of JournalPostingDraft)()
        Public Property OpenPeriodId As Integer = 1
        Public Property NextBatchId As Integer = 500

        Public Function IsManilaPeriodOpenAsync(tx As IInventoryTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IStockOperationsStore.IsManilaPeriodOpenAsync
            Return Task.FromResult(PeriodOpen)
        End Function

        Public Function GetOpenManilaPeriodIdAsync(tx As IInventoryTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IStockOperationsStore.GetOpenManilaPeriodIdAsync
            Return Task.FromResult(If(PeriodOpen, CType(OpenPeriodId, Integer?), CType(Nothing, Integer?)))
        End Function

        Public Function GetExpectedAuditQuantityAsync(productId As Integer, manilaTodayStartUtc As DateTime, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.GetExpectedAuditQuantityAsync
            If ExpectedAuditQtyOverride.HasValue Then Return Task.FromResult(ExpectedAuditQtyOverride.Value)
            Dim sum As Integer = Batches.Values.Where(Function(b) b.ProductId = productId AndAlso b.QuantityRemaining > 0 AndAlso (Not b.ExpiryDate.HasValue OrElse b.ExpiryDate.Value >= manilaTodayStartUtc)).Sum(Function(b) b.QuantityRemaining)
            Return Task.FromResult(sum)
        End Function

        Public Function GetBatchesForProductAsync(productId As Integer, Optional includeZeroRemaining As Boolean = False, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional unexpiredCutoffUtc As DateTime? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockBatch)) Implements IStockOperationsStore.GetBatchesForProductAsync
            Dim list = Batches.Values.Where(Function(b) b.ProductId = productId AndAlso (includeZeroRemaining OrElse b.QuantityRemaining > 0) AndAlso (Not unexpiredCutoffUtc.HasValue OrElse Not b.ExpiryDate.HasValue OrElse b.ExpiryDate.Value >= unexpiredCutoffUtc.Value)).OrderBy(Function(b) b.ReceiptDate).ThenBy(Function(b) b.Id).ToList()
            Return Task.FromResult(CType(list, IReadOnlyList(Of StockBatch)))
        End Function

        Public Function GetBatchByIdAsync(batchId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of StockBatch) Implements IStockOperationsStore.GetBatchByIdAsync
            If lockMode = RowLockMode.ForUpdate Then LockLog.Add("LockBatch")
            Dim b As StockBatch = Nothing
            Batches.TryGetValue(batchId, b)
            Return Task.FromResult(b)
        End Function

        Public Function GetLatestRecordedUnitCostAsync(productId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Decimal?) Implements IStockOperationsStore.GetLatestRecordedUnitCostAsync
            If LatestUnitCostOverride.HasValue Then Return Task.FromResult(LatestUnitCostOverride)
            Dim latest = Batches.Values.Where(Function(b) b.ProductId = productId).OrderByDescending(Function(b) b.ReceiptDate).ThenByDescending(Function(b) b.Id).FirstOrDefault()
            Return Task.FromResult(If(latest IsNot Nothing, CType(latest.UnitCost, Decimal?), CType(Nothing, Decimal?)))
        End Function

        Public Function DeductBatchQuantityAsync(tx As IInventoryTransaction, batchId As Integer, quantityToDeduct As Integer, glCostToDeduct As Decimal, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.DeductBatchQuantityAsync
            If ForceZeroDeduct Then Return Task.FromResult(0)
            Dim b = Batches(batchId)
            If b.RowVersion <> expectedRowVersion OrElse b.QuantityRemaining < quantityToDeduct Then Return Task.FromResult(0)
            b.QuantityRemaining -= quantityToDeduct
            If b.QuantityRemaining = 0 Then
                b.RemainingGlCost = 0D
            Else
                b.RemainingGlCost = Math.Max(0D, b.RemainingGlCost - glCostToDeduct)
            End If
            b.RowVersion += 1UL
            Return Task.FromResult(1)
        End Function

        Public Function InsertSurplusBatchAsync(tx As IInventoryTransaction, batch As StockBatch, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertSurplusBatchAsync
            NextBatchId += 1
            batch.Id = NextBatchId
            Batches(batch.Id) = batch
            Return Task.FromResult(batch.Id)
        End Function

        Public Function InsertJournalEntryAsync(tx As IInventoryTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertJournalEntryAsync
            JournalEntries.Add(draft)
            Return Task.FromResult(JournalEntries.Count)
        End Function

        Public Function InsertStockMovementsAsync(tx As IInventoryTransaction, movementsList As IReadOnlyList(Of StockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task Implements IStockOperationsStore.InsertStockMovementsAsync
            Movements.AddRange(movementsList)
            Return Task.CompletedTask
        End Function

        Public Function InsertShrinkageRecordAsync(tx As IInventoryTransaction, record As ShrinkageRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertShrinkageRecordAsync
            record.Id = Shrinkages.Count + 1
            Shrinkages.Add(record)
            Return Task.FromResult(record.Id)
        End Function

        Public Function InsertExpenseRecordAsync(tx As IInventoryTransaction, expense As ExpenseRecordInsertDto, Optional ct As CancellationToken = Nothing) As Task Implements IStockOperationsStore.InsertExpenseRecordAsync
            Expenses.Add(expense)
            Return Task.CompletedTask
        End Function

        Public Function GetShrinkageHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ShrinkageRecord)) Implements IStockOperationsStore.GetShrinkageHistoryAsync
            Dim list = Shrinkages.Where(Function(s) Not productId.HasValue OrElse s.ProductId = productId.Value).Take(limit).ToList()
            Return Task.FromResult(CType(list, IReadOnlyList(Of ShrinkageRecord)))
        End Function

        Public Function GetTotalShrinkageValueAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IStockOperationsStore.GetTotalShrinkageValueAsync
            Return Task.FromResult(Shrinkages.Where(Function(s) s.RecordedDate >= fromUtc AndAlso s.RecordedDate < toUtcExclusive).Sum(Function(s) s.TotalValue))
        End Function

        Public Function InsertStockAuditRecordAsync(tx As IInventoryTransaction, audit As StockAuditRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertStockAuditRecordAsync
            audit.Id = Audits.Count + 1
            Audits.Add(audit)
            Return Task.FromResult(audit.Id)
        End Function

        Public Function GetAuditHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord)) Implements IStockOperationsStore.GetAuditHistoryAsync
            Dim list = Audits.Where(Function(a) Not productId.HasValue OrElse a.ProductId = productId.Value).Take(limit).ToList()
            Return Task.FromResult(CType(list, IReadOnlyList(Of StockAuditRecord)))
        End Function

        Public Function GetLatestAuditPerProductAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord)) Implements IStockOperationsStore.GetLatestAuditPerProductAsync
            Dim list = Audits.GroupBy(Function(a) a.ProductId).Select(Function(g) g.Last()).ToList()
            Return Task.FromResult(CType(list, IReadOnlyList(Of StockAuditRecord)))
        End Function

        Public Function GetExpiryCandidateBatchesAsync(cutoffEndUtc As DateTime, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpiryCandidateRow)) Implements IStockOperationsStore.GetExpiryCandidateBatchesAsync
            Dim list = ExpiryCandidates.Where(Function(c) c.ExpiryDate <= cutoffEndUtc AndAlso (Not productId.HasValue OrElse c.ProductId = productId.Value)).ToList()
            Return Task.FromResult(CType(list, IReadOnlyList(Of ExpiryCandidateRow)))
        End Function

        Public ReadOnly ActivityLogs As New List(Of VISTA.Shared.Security.ActivityLogEntry)()

        Public Function InsertActivityLogAsync(tx As IInventoryTransaction, entry As VISTA.Shared.Security.ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IStockOperationsStore.InsertActivityLogAsync
            ActivityLogs.Add(entry)
            Return Task.CompletedTask
        End Function
    End Class

    Friend NotInheritable Class FakeAnalyticsStore
        Implements IInventoryAnalyticsStore

        Public ReadOnly Products As New List(Of Product)()
        Public ReadOnly Batches As New List(Of StockBatch)()
        Public ReadOnly AlertConfigs As New Dictionary(Of Integer, StockAlertConfig)()
        Public ReadOnly NetSales As New Dictionary(Of Integer, Integer)()
        Public Property DetailProduct As Product
        Public Property LastWindowStartUtc As DateTime?
        Public Property LastWindowEndUtcExclusive As DateTime?
        Public Property LastMovementCutoffUtc As DateTime?
        Public Property MonthlyShrinkageValue As Decimal
        Public Property LastShrinkageFromUtc As DateTime?
        Public Property LastShrinkageToUtcExclusive As DateTime?

        Public Function GetActiveDashboardSnapshotAsync(Optional ct As CancellationToken = Nothing) As Task(Of (Products As IReadOnlyList(Of Product), NonZeroBatches As IReadOnlyList(Of StockBatch), AlertConfigs As IReadOnlyDictionary(Of Integer, StockAlertConfig))) Implements IInventoryAnalyticsStore.GetActiveDashboardSnapshotAsync
            Return Task.FromResult((CType(Products, IReadOnlyList(Of Product)), CType(Batches, IReadOnlyList(Of StockBatch)), CType(AlertConfigs, IReadOnlyDictionary(Of Integer, StockAlertConfig))))
        End Function

        Public Function GetProductDetailDataAsync(productId As Integer, movementCutoffUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (Product As Product, Batches As IReadOnlyList(Of StockBatch), ShrinkageHistory As IReadOnlyList(Of ShrinkageRecord), RecentMovements As IReadOnlyList(Of StockMovementRowDto))) Implements IInventoryAnalyticsStore.GetProductDetailDataAsync
            LastMovementCutoffUtc = movementCutoffUtc
            Return Task.FromResult((DetailProduct, CType(Batches.Where(Function(b) b.ProductId = productId).ToList(), IReadOnlyList(Of StockBatch)), CType(Array.Empty(Of ShrinkageRecord)(), IReadOnlyList(Of ShrinkageRecord)), CType(Array.Empty(Of StockMovementRowDto)(), IReadOnlyList(Of StockMovementRowDto))))
        End Function

        Public Function GetNetPosSalesByProductAsync(windowStartUtc As DateTime, windowEndUtcExclusive As DateTime, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IInventoryAnalyticsStore.GetNetPosSalesByProductAsync
            LastWindowStartUtc = windowStartUtc
            LastWindowEndUtcExclusive = windowEndUtcExclusive
            Return Task.FromResult(CType(NetSales, IReadOnlyDictionary(Of Integer, Integer)))
        End Function

        Public ReadOnly ShrinkageProductIds As New HashSet(Of Integer)()

        Public Function GetTotalShrinkageValueAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IInventoryAnalyticsStore.GetTotalShrinkageValueAsync
            LastShrinkageFromUtc = fromUtc
            LastShrinkageToUtcExclusive = toUtcExclusive
            Return Task.FromResult(MonthlyShrinkageValue)
        End Function

        Public Function GetProductIdsWithShrinkageAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlySet(Of Integer)) Implements IInventoryAnalyticsStore.GetProductIdsWithShrinkageAsync
            Return Task.FromResult(Of IReadOnlySet(Of Integer))(ShrinkageProductIds)
        End Function
    End Class

    <Collection("SessionContext")>
    Public Class InventoryServiceTests
        Implements IDisposable

        Public Sub New()
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Private Shared Sub SignInClerk()
            SessionContext.InitializeSession(5, "inv_clerk", UserRole.InventoryClerk, {
                PermissionCodes.INV_VIEW,
                PermissionCodes.INV_CATALOG_MANAGE,
                PermissionCodes.INV_AUDIT_POST,
                PermissionCodes.INV_ALERT_MANAGE
            })
        End Sub

        Private Shared Sub SignInManager()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
        End Sub

        <Fact>
        Public Async Function ProductCatalogService_EnforcesCrudGuardsPriceOverrideAndAlerts() As Task
            Dim txRunner As New FakeInventoryTxRunner()
            Dim catStore As New FakeCatalogStore()
            Dim opsStore As New FakeOperationsStore()
            Dim svc As New ProductCatalogService(txRunner, catStore, opsStore)

            ' Owner denied
            SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.INV_VIEW})
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.CreateCategoryAsync(New SaveCategoryRequest() With {.Name = "Seeds"}))

            ' Clerk category CRUD + child guard + archive/restore
            SignInClerk()
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateCategoryAsync(New SaveCategoryRequest() With {.Name = "  "}))
            Dim cat = Await svc.CreateCategoryAsync(New SaveCategoryRequest() With {.Name = "  Fertilizers  ", .Description = " Nutrients "})
            Assert.Equal("Fertilizers", cat.Name)
            Assert.Single(Await svc.GetCategoriesAsync())

            cat = Await svc.UpdateCategoryAsync(cat.Id, New SaveCategoryRequest() With {.Name = "Soil Fertilizers"}, cat.RowVersion)
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.UpdateCategoryAsync(cat.Id, New SaveCategoryRequest() With {.Name = "X"}, 999UL))

            ' Product creation & validation
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateProductAsync(New SaveProductRequest() With {.Name = " ", .Sku = "A", .CategoryId = cat.Id, .Unit = "bag", .RetailPrice = 10D}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateProductAsync(New SaveProductRequest() With {.Name = "Urea", .Sku = " ", .CategoryId = cat.Id, .Unit = "bag", .RetailPrice = 10D}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateProductAsync(New SaveProductRequest() With {.Name = "Urea", .Sku = "F1", .CategoryId = cat.Id, .Unit = " ", .RetailPrice = 10D}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateProductAsync(New SaveProductRequest() With {.Name = "Urea", .Sku = "F1", .CategoryId = cat.Id, .Unit = "bag", .RetailPrice = 0D}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateProductAsync(New SaveProductRequest() With {.Name = "Urea", .Sku = "F1", .CategoryId = cat.Id, .Unit = "bag", .RetailPrice = 10D, .MinimumThreshold = -1}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateProductAsync(New SaveProductRequest() With {.Name = "Urea", .Sku = "F1", .CategoryId = cat.Id, .Unit = "bag", .RetailPrice = 10D, .DefaultVatTreatment = CType(99, VatTreatment)}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.CreateProductAsync(New SaveProductRequest() With {.Name = "Urea", .Sku = "F1", .CategoryId = 999, .Unit = "bag", .RetailPrice = 10D}))

            Dim prod = Await svc.CreateProductAsync(New SaveProductRequest() With {
                .Name = "Urea 46-0-0", .Sku = "FERT-002", .CategoryId = cat.Id, .Unit = "bag",
                .RetailPrice = 1450D, .DefaultVatTreatment = VatTreatment.Vatable, .MinimumThreshold = 10, .IsActive = True
            })
            Assert.Single(Await svc.GetProductsAsync())
            Assert.Empty(Await svc.GetPriceHistoryAsync(prod.Id))

            ' Cannot archive category with non-deleted child
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.SoftDeleteCategoryAsync(cat.Id, cat.RowVersion))

            ' Margin evaluation & alert config
            Dim marginZero = Await svc.EvaluateRetailPriceMarginAsync(prod.Id, 1000D, VatTreatment.Vatable)
            Assert.False(marginZero.IsBelowCost)
            opsStore.Batches(1) = New StockBatch() With {.Id = 1, .ProductId = prod.Id, .QuantityRemaining = 5, .UnitCost = 1000D, .ReceiptDate = DateTime.UtcNow}
            Dim marginLow = Await svc.EvaluateRetailPriceMarginAsync(prod.Id, 1100D, VatTreatment.Vatable)
            Assert.True(marginLow.IsBelowCost)

            Dim defaultCfg = Await svc.GetAlertConfigAsync(prod.Id)
            Assert.Equal(30, defaultCfg.ExpiryAlertDays)
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.SaveAlertConfigAsync(New SaveAlertConfigRequest() With {.ProductId = prod.Id, .ExpiryAlertDays = 0}))
            Await svc.SaveAlertConfigAsync(New SaveAlertConfigRequest() With {.ProductId = prod.Id, .ExpiryAlertDays = 14, .IsAlertEnabled = False, .ExpectedConfigRowVersion = Nothing})
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.SaveAlertConfigAsync(New SaveAlertConfigRequest() With {.ProductId = prod.Id, .ExpiryAlertDays = 14, .IsAlertEnabled = True, .ExpectedConfigRowVersion = Nothing}))

            ' Remaining stock blocks IsActive=False and SoftDeleteProductAsync
            catStore.RemainingStockProducts.Add(prod.Id)
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.SoftDeleteProductAsync(prod.Id, prod.RowVersion))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.UpdateProductAsync(prod.Id, New SaveProductRequest() With {
                .Name = prod.Name, .Sku = prod.Sku, .CategoryId = cat.Id, .Unit = "bag", .RetailPrice = prod.RetailPrice, .MinimumThreshold = 10, .IsActive = False
            }, prod.RowVersion))

            ' Clerk price change requires reason + active authorizer, syncs MinimumThreshold
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.UpdateProductAsync(prod.Id, New SaveProductRequest() With {
                .Name = prod.Name, .Sku = prod.Sku, .CategoryId = cat.Id, .Unit = "bag", .RetailPrice = 1500D, .MinimumThreshold = 15, .PriceChangeReason = " "
            }, prod.RowVersion))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.UpdateProductAsync(prod.Id, New SaveProductRequest() With {
                .Name = prod.Name, .Sku = prod.Sku, .CategoryId = cat.Id, .Unit = "bag", .RetailPrice = 1475D, .MinimumThreshold = 15, .PriceChangeReason = "Market", .AuthorizedBy = "bad_user"
            }, prod.RowVersion))

            prod = Await svc.UpdateProductAsync(prod.Id, New SaveProductRequest() With {
                .Name = prod.Name, .Sku = prod.Sku, .CategoryId = cat.Id, .Unit = "bag", .RetailPrice = 1500D, .MinimumThreshold = 15, .PriceChangeReason = "Market", .AuthorizedBy = "manager"
            }, prod.RowVersion)
            Assert.Equal(1500D, prod.RetailPrice)
            Assert.Equal(15, catStore.AlertConfigs(prod.Id).ProductMinimumThreshold)
            Assert.Single(Await svc.GetPriceHistoryAsync(prod.Id))

            ' Manager direct price edit + archive + restore
            SignInManager()
            prod = Await svc.UpdateProductAsync(prod.Id, New SaveProductRequest() With {
                .Name = prod.Name, .Sku = prod.Sku, .CategoryId = cat.Id, .Unit = "bag", .RetailPrice = 1550D, .MinimumThreshold = 15, .PriceChangeReason = "Manager adjust"
            }, prod.RowVersion)
            Assert.Equal(2, (Await svc.GetPriceHistoryAsync(prod.Id)).Count)

            catStore.RemainingStockProducts.Clear()
            Await svc.SoftDeleteProductAsync(prod.Id, prod.RowVersion)
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.SoftDeleteProductAsync(prod.Id, prod.RowVersion))
            Await svc.SoftDeleteCategoryAsync(cat.Id, cat.RowVersion)

            ' Cannot restore product while parent category is archived
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.RestoreProductAsync(prod.Id, prod.RowVersion))
            cat = Await svc.RestoreCategoryAsync(cat.Id, cat.RowVersion)
            prod = Await svc.RestoreProductAsync(prod.Id, prod.RowVersion)
            Assert.False(prod.IsDeleted)
        End Function

        <Fact>
        Public Async Function ExpiryAndShrinkageServices_EnforceGuardsConcurrencyAndGlPosting() As Task
            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 11, 28, 4, 0, 0, DateTimeKind.Utc))
            Dim todayStart As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()

            Dim txRunner As New FakeInventoryTxRunner()
            Dim catStore As New FakeCatalogStore()
            Dim opsStore As New FakeOperationsStore()
            Dim expSvc As New ExpiryTrackingService(txRunner, catStore, opsStore)
            Dim shrSvc As New ShrinkageService(txRunner, catStore, opsStore)

            catStore.Products(6) = New Product() With {.Id = 6, .Name = "Malathion", .Sku = "PEST-001", .IsActive = False, .IsDeleted = False}
            catStore.Products(1) = New Product() With {.Id = 1, .Name = "Fertilizer", .Sku = "FERT-001", .IsActive = True, .IsDeleted = False}

            opsStore.Batches(10) = New StockBatch() With {.Id = 10, .ProductId = 6, .QuantityRemaining = 4, .UnitCost = 300D, .ReceiptDate = todayStart.AddDays(-20), .ExpiryDate = todayStart.AddDays(-1), .RowVersion = 1UL}
            opsStore.Batches(11) = New StockBatch() With {.Id = 11, .ProductId = 1, .QuantityRemaining = 3, .UnitCost = 100D, .ReceiptDate = todayStart.AddDays(-10), .ExpiryDate = Nothing, .RowVersion = 1UL}
            opsStore.Batches(12) = New StockBatch() With {.Id = 12, .ProductId = 1, .QuantityRemaining = 5, .UnitCost = 200D, .ReceiptDate = todayStart.AddDays(-5), .ExpiryDate = todayStart.AddDays(5), .RowVersion = 1UL}
            opsStore.ExpiryCandidates.Add(New ExpiryCandidateRow() With {.BatchId = 10, .ProductId = 6, .ProductName = "Malathion", .QuantityRemaining = 4, .UnitCost = 300D, .ExpiryDate = todayStart.AddDays(-1), .RowVersion = 1UL})

            SignInClerk()
            Dim monitor = Await expSvc.GetExpiryMonitorBatchesAsync(30)
            Assert.Single(monitor)
            Assert.Equal(ExpiryBucket.Expired, monitor(0).ExpiryBucket)
            Assert.Equal(1200D, monitor(0).AtRiskValue)
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() expSvc.GetExpiryMonitorBatchesAsync(0))

            ' Closed period rejects both
            opsStore.PeriodOpen = False
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() expSvc.WriteOffExpiredBatchAsync(New WriteOffExpiredBatchRequest() With {.ProductId = 6, .BatchId = 10, .ExpectedBatchRowVersion = 1UL, .AuthorizedBy = "manager"}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() shrSvc.RecordShrinkageAsync(New RecordShrinkageRequest() With {.ProductId = 1, .QuantityLost = 1, .Reason = "Damage", .Notes = "Spill", .AuthorizedBy = "manager"}))
            opsStore.PeriodOpen = True

            ' RowVersion checked before quantity, and deactivated non-deleted SKU allowed for expiry write-off
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() expSvc.WriteOffExpiredBatchAsync(New WriteOffExpiredBatchRequest() With {.ProductId = 6, .BatchId = 10, .ExpectedBatchRowVersion = 99UL, .AuthorizedBy = "manager"}))
            Dim expRec = Await expSvc.WriteOffExpiredBatchAsync(New WriteOffExpiredBatchRequest() With {.ProductId = 6, .BatchId = 10, .ExpectedBatchRowVersion = 1UL, .AuthorizedBy = "manager"})
            Assert.Equal("Expiry", expRec.Reason)
            Assert.Equal(1200D, expRec.TotalValue)
            Assert.Equal(0, opsStore.Batches(10).QuantityRemaining)

            ' Shrinkage validation & non-targeted FIFO weighted unit cost
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() shrSvc.RecordShrinkageAsync(New RecordShrinkageRequest() With {.ProductId = 1, .QuantityLost = 1, .Reason = "Expiry", .Notes = "Invalid", .AuthorizedBy = "manager"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() shrSvc.RecordShrinkageAsync(New RecordShrinkageRequest() With {.ProductId = 1, .QuantityLost = 1, .Reason = "Damage", .Notes = " ", .AuthorizedBy = "manager"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() shrSvc.RecordShrinkageAsync(New RecordShrinkageRequest() With {.ProductId = 1, .StockBatchId = 11, .QuantityLost = 1, .Reason = "Damage", .Notes = "No RV", .AuthorizedBy = "manager"}))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() shrSvc.RecordShrinkageAsync(New RecordShrinkageRequest() With {.ProductId = 1, .QuantityLost = 1, .Reason = "Damage", .Notes = "Bad auth", .AuthorizedBy = "ghost"}))

            Dim selectable = Await shrSvc.GetSelectableBatchesAsync(1)
            Assert.Equal(2, selectable.Count)

            Dim fifoRec = Await shrSvc.RecordShrinkageAsync(New RecordShrinkageRequest() With {.ProductId = 1, .QuantityLost = 4, .Reason = "Damage", .Notes = "Torn bags", .AuthorizedBy = "manager"})
            Assert.Null(fifoRec.StockBatchId)
            Assert.Equal(500D, fifoRec.TotalValue)
            Assert.Equal(125.0000D, fifoRec.UnitCost)
            Assert.Equal(2, opsStore.Expenses.Count)

            ' Targeted shrinkage as Manager
            SignInManager()
            Dim targRec = Await shrSvc.RecordShrinkageAsync(New RecordShrinkageRequest() With {.ProductId = 1, .StockBatchId = 12, .ExpectedBatchRowVersion = opsStore.Batches(12).RowVersion, .QuantityLost = 1, .Reason = "Spoilage", .Notes = "Wet"})
            Assert.Equal(12, targRec.StockBatchId)
            Assert.Equal(3, (Await shrSvc.GetShrinkageHistoryAsync()).Count)
            Assert.Equal(1900D, Await shrSvc.GetTotalShrinkageValueAsync(todayStart, todayStart.AddDays(1)))
            Assert.Contains(opsStore.ActivityLogs, Function(l) l.ActionType = VISTA.Shared.Security.ActivityActionTypes.SHRINKAGE_RECORDED AndAlso l.SourceApp = "VISTA.Inventory")
            Assert.Equal(3, opsStore.JournalEntries.Count)
            Assert.Contains(opsStore.JournalEntries(0).Lines, Function(l) l.AccountCode = GlAccountCodes.ShrinkageExpense AndAlso l.Debit = 1200D)
            Assert.Contains(opsStore.JournalEntries(0).Lines, Function(l) l.AccountCode = GlAccountCodes.Inventory AndAlso l.Credit = 1200D)
            Assert.Contains(opsStore.JournalEntries(1).Lines, Function(l) l.AccountCode = GlAccountCodes.ShrinkageExpense AndAlso l.Debit = 500D)
            Assert.Contains(opsStore.JournalEntries(1).Lines, Function(l) l.AccountCode = GlAccountCodes.Inventory AndAlso l.Credit = 500D)
            Assert.Contains(opsStore.JournalEntries(2).Lines, Function(l) l.AccountCode = GlAccountCodes.ShrinkageExpense AndAlso l.Debit = 200D)
            Assert.Contains(opsStore.JournalEntries(2).Lines, Function(l) l.AccountCode = GlAccountCodes.Inventory AndAlso l.Credit = 200D)
        End Function

        <Fact>
        Public Async Function InventoryAuditService_HandlesPreparationConflictsShortageAndSurplus() As Task
            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 11, 28, 4, 0, 0, DateTimeKind.Utc))
            Dim todayStart As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()

            Dim txRunner As New FakeInventoryTxRunner()
            Dim catStore As New FakeCatalogStore()
            Dim opsStore As New FakeOperationsStore()
            Dim svc As New InventoryAuditService(txRunner, catStore, opsStore)

            catStore.Products(1) = New Product() With {.Id = 1, .Name = "Fertilizer", .HasExpiry = False, .IsActive = True, .IsDeleted = False}
            catStore.Products(2) = New Product() With {.Id = 2, .Name = "Seeds", .HasExpiry = True, .IsActive = True, .IsDeleted = False}
            opsStore.Batches(1) = New StockBatch() With {.Id = 1, .ProductId = 1, .QuantityRemaining = 10, .UnitCost = 1000D, .ReceiptDate = todayStart.AddDays(-5), .RowVersion = 1UL}

            SignInClerk()
            Dim prep1 = Await svc.GetAuditPreparationAsync(1)
            Assert.Equal(10, prep1.ExpectedQuantity)
            Assert.True(prep1.HasPriorBatchHistory)

            Dim prep2 = Await svc.GetAuditPreparationAsync(2)
            Assert.Equal(0, prep2.ExpectedQuantity)
            Assert.False(prep2.HasPriorBatchHistory)
            Assert.True(prep2.HasExpiry)

            ' Validations & concurrency conflict
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.PerformStockCountAsync(New StockCountSubmission() With {.ProductId = 1, .ExpectedSystemQuantity = 10, .PhysicalCount = -1}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.PerformStockCountAsync(New StockCountSubmission() With {.ProductId = 1, .ExpectedSystemQuantity = 10, .PhysicalCount = 9, .Notes = " "}))
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.PerformStockCountAsync(New StockCountSubmission() With {.ProductId = 1, .ExpectedSystemQuantity = 8, .PhysicalCount = 8}))

            ' Shortage deduction
            Dim shortage = Await svc.PerformStockCountAsync(New StockCountSubmission() With {.ProductId = 1, .ExpectedSystemQuantity = 10, .PhysicalCount = 7, .Notes = "Shortage 3"})
            Assert.Equal(-3, shortage.Variance)
            Assert.Equal(7, opsStore.Batches(1).QuantityRemaining)
            Assert.Empty(opsStore.Expenses)

            ' Surplus on zero-history expiry-tracked product
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.PerformStockCountAsync(New StockCountSubmission() With {.ProductId = 2, .ExpectedSystemQuantity = 0, .PhysicalCount = 2, .SurplusUnitCost = 0D, .SurplusExpiryDate = New Date(2026, 12, 10), .Notes = "Bad cost"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.PerformStockCountAsync(New StockCountSubmission() With {.ProductId = 2, .ExpectedSystemQuantity = 0, .PhysicalCount = 2, .SurplusUnitCost = 50D, .SurplusExpiryDate = Nothing, .Notes = "Missing exp"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.PerformStockCountAsync(New StockCountSubmission() With {.ProductId = 1, .ExpectedSystemQuantity = 7, .PhysicalCount = 9, .SurplusExpiryDate = New Date(2026, 12, 10), .Notes = "Forbidden exp"}))

            Dim surplus = Await svc.PerformStockCountAsync(New StockCountSubmission() With {.ProductId = 2, .ExpectedSystemQuantity = 0, .PhysicalCount = 3, .SurplusUnitCost = 500D, .SurplusExpiryDate = New Date(2026, 12, 10), .Notes = "Found 3 packs"})
            Assert.Equal(3, surplus.Variance)
            Assert.Equal(2, (Await svc.GetAuditHistoryAsync()).Count)
            Assert.Equal(2, (Await svc.GetLatestAuditPerProductAsync()).Count)
            Assert.Contains(opsStore.ActivityLogs, Function(l) l.ActionType = VISTA.Shared.Security.ActivityActionTypes.INVENTORY_AUDIT_POSTED AndAlso l.SourceApp = "VISTA.Inventory")
        End Function

        <Fact>
        Public Async Function StockDashboardService_ComputesKpisAlertsSuppressionAndDetail() As Task
            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 11, 28, 4, 0, 0, DateTimeKind.Utc))
            Dim todayStart As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()

            Dim anaStore As New FakeAnalyticsStore()
            anaStore.Products.Add(New Product() With {.Id = 1, .Name = "Fert", .Sku = "F1", .CategoryName = "Fertilizers", .RetailPrice = 1250D, .MinimumThreshold = 10, .IsActive = True})
            anaStore.Products.Add(New Product() With {.Id = 2, .Name = "Pest", .Sku = "P1", .CategoryName = "Pesticides", .RetailPrice = 480D, .MinimumThreshold = 10, .HasExpiry = True, .IsActive = True})
            anaStore.Batches.Add(New StockBatch() With {.Id = 1, .ProductId = 1, .QuantityRemaining = 5, .UnitCost = 1000D, .ReceiptDate = todayStart.AddDays(-5)})
            anaStore.Batches.Add(New StockBatch() With {.Id = 2, .ProductId = 2, .QuantityRemaining = 2, .UnitCost = 300D, .ReceiptDate = todayStart.AddDays(-10), .ExpiryDate = todayStart.AddDays(-1)})
            anaStore.AlertConfigs(2) = New StockAlertConfig() With {.ProductId = 2, .ExpiryAlertDays = 30, .IsAlertEnabled = False}
            anaStore.NetSales(1) = 60

            Dim svc As New StockDashboardService(anaStore)
            SignInClerk()
            Dim dash = Await svc.GetDashboardDataAsync()

            Assert.Equal(2, dash.TotalActiveProducts)
            Assert.Equal(5000D, dash.TotalStockValue)
            Dim expectedBounds = ManilaBusinessClock.GetMonthBoundsUtc(2026, 11)
            Assert.Equal(expectedBounds.StartUtc, anaStore.LastShrinkageFromUtc)
            Assert.Equal(expectedBounds.EndUtcExclusive, anaStore.LastShrinkageToUtcExclusive)
            Assert.Equal(1, dash.CriticalStockCount)
            Assert.Equal(0, dash.LowStockCount)
            Assert.Equal(1, dash.ExpiredBatchCount)
            Assert.Equal("Critical", dash.Products(0).StockStatus)
            Assert.Equal(VelocityTier.Fast, dash.Products(0).VelocityTier)
            Assert.Equal("Alerts Off", dash.Products(1).StockStatus)
            Assert.Equal(ExpiryBucket.Expired, dash.Products(1).ExpiryBucket)

            anaStore.DetailProduct = anaStore.Products(0)
            Dim detail = Await svc.GetProductDetailAsync(1)
            Assert.Equal(5, detail.CurrentStock)
            Assert.Equal(5000D, detail.StockValue)

            anaStore.DetailProduct = Nothing
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.GetProductDetailAsync(999))
        End Function

        <Fact>
        Public Async Function StockDashboardService_MutuallyExclusiveCriticalLowAndMonthlyShrinkage_Work() As Task
            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 11, 28, 4, 0, 0, DateTimeKind.Utc))
            Dim todayStart As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()

            Dim anaStore As New FakeAnalyticsStore() With {.MonthlyShrinkageValue = 1850.50D}
            ' Out of stock -> Critical
            anaStore.Products.Add(New Product() With {.Id = 1, .Name = "Out Item", .Sku = "OUT-1", .CategoryName = "Seeds", .RetailPrice = 500D, .MinimumThreshold = 5, .IsActive = True})
            ' Non-critical low stock (no recent sales -> Ok stockout risk, stock <= threshold) -> Low
            anaStore.Products.Add(New Product() With {.Id = 2, .Name = "Low Item", .Sku = "LOW-1", .CategoryName = "Seeds", .RetailPrice = 500D, .MinimumThreshold = 10, .IsActive = True})
            anaStore.Batches.Add(New StockBatch() With {.Id = 1, .ProductId = 2, .QuantityRemaining = 4, .UnitCost = 300D, .ReceiptDate = todayStart.AddDays(-3)})

            Dim svc As New StockDashboardService(anaStore)
            SignInClerk()
            Dim dash = Await svc.GetDashboardDataAsync()

            Dim expectedBounds = ManilaBusinessClock.GetMonthBoundsUtc(2026, 11)
            Assert.Equal(expectedBounds.StartUtc, anaStore.LastShrinkageFromUtc)
            Assert.Equal(expectedBounds.EndUtcExclusive, anaStore.LastShrinkageToUtcExclusive)
            Assert.Equal(1, dash.CriticalStockCount)
            Assert.Equal(1, dash.LowStockCount)
            Assert.Equal(1850.50D, dash.MonthlyShrinkageValue)
            Assert.Equal("Out", dash.Products(0).StockStatus)
            Assert.Equal("Low", dash.Products(1).StockStatus)

            Dim pdf = VISTA.Inventory.Exporting.InventoryPdfReportExporter.GenerateStockValuationPdf(dash)
            Assert.NotNull(pdf)
            Assert.True(pdf.PdfBytes.Length > 0)
        End Function

        <Fact>
        Public Async Function InvView_ReadMethods_DenyUnauthenticatedAndMissingPermission() As Task
            Dim txRunner As New FakeInventoryTxRunner()
            Dim catStore As New FakeCatalogStore()
            Dim opsStore As New FakeOperationsStore()
            Dim anaStore As New FakeAnalyticsStore()

            Dim catSvc As New ProductCatalogService(txRunner, catStore, opsStore)
            Dim expSvc As New ExpiryTrackingService(txRunner, catStore, opsStore)
            Dim shrSvc As New ShrinkageService(txRunner, catStore, opsStore)
            Dim audSvc As New InventoryAuditService(txRunner, catStore, opsStore)
            Dim dashSvc As New StockDashboardService(anaStore)

            ' Unauthenticated
            SessionContext.ClearSession()
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() catSvc.GetCategoriesAsync(False))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() expSvc.GetExpiryMonitorBatchesAsync(30))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() shrSvc.GetShrinkageHistoryAsync())
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() audSvc.GetAuditPreparationAsync(1))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() dashSvc.GetDashboardDataAsync())

            ' Authenticated without INV_VIEW
            SessionContext.InitializeSession(9, "cashier", UserRole.Cashier, {PermissionCodes.POS_CHECKOUT})
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() catSvc.GetProductsAsync(False))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() catSvc.GetPriceHistoryAsync())
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() catSvc.GetAlertConfigAsync(1))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() catSvc.EvaluateRetailPriceMarginAsync(Nothing, 100D, VatTreatment.Vatable))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() expSvc.GetExpiryMonitorBatchesAsync(30))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() shrSvc.GetSelectableBatchesAsync(1))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() shrSvc.GetTotalShrinkageValueAsync(DateTime.UtcNow.AddDays(-1), DateTime.UtcNow))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() audSvc.GetAuditHistoryAsync())
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() audSvc.GetLatestAuditPerProductAsync())
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() dashSvc.GetProductDetailAsync(1))

            ' SessionWriteGuard denials for Cashier, ProcurementClerk, Accountant
            For Each deniedRole As UserRole In {UserRole.Cashier, UserRole.ProcurementClerk, UserRole.Accountant}
                SessionContext.InitializeSession(99, deniedRole.ToString(), deniedRole, PermissionCodes.AllCodes)
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() catSvc.CreateCategoryAsync(New SaveCategoryRequest() With {.Name = "Denied"}))
            Next
        End Function

        <Fact>
        Public Async Function ProductCatalogService_EnforcesLockOrderBoundsRestoreAndRowVersion() As Task
            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 11, 28, 4, 0, 0, DateTimeKind.Utc))
            Dim txRunner As New FakeInventoryTxRunner()
            Dim catStore As New FakeCatalogStore()
            Dim opsStore As New FakeOperationsStore()
            Dim svc As New ProductCatalogService(txRunner, catStore, opsStore)

            catStore.Categories(1) = New ProductCategory() With {.Id = 1, .Name = "Fertilizers", .RowVersion = 1UL, .IsDeleted = False}
            catStore.Products(10) = New Product() With {
                .Id = 10, .Sku = "FERT-1", .Name = "Complete 14-14-14", .CategoryId = 1, .Unit = "Bag",
                .DefaultVatTreatment = VatTreatment.Vatable, .RetailPrice = 1000D, .MinimumThreshold = 5,
                .IsActive = True, .IsDeleted = False, .RowVersion = 3UL
            }
            catStore.AlertConfigs(10) = New StockAlertConfig() With {.Id = 1, .ProductId = 10, .ProductMinimumThreshold = 5, .ExpiryAlertDays = 30, .IsAlertEnabled = True, .RowVersion = 2UL}

            SignInClerk()

            ' Upper string bounds
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateCategoryAsync(New SaveCategoryRequest() With {.Name = New String("C"c, 256)}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.UpdateCategoryAsync(1, New SaveCategoryRequest() With {.Name = New String("C"c, 256)}, 1UL))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateProductAsync(New SaveProductRequest() With {.Sku = New String("S"c, 129), .Name = "X", .CategoryId = 1, .Unit = "Bag", .RetailPrice = 10D}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateProductAsync(New SaveProductRequest() With {.Sku = "S1", .Name = New String("N"c, 256), .CategoryId = 1, .Unit = "Bag", .RetailPrice = 10D}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateProductAsync(New SaveProductRequest() With {.Sku = "S1", .Name = "X", .CategoryId = 1, .Unit = New String("U"c, 65), .RetailPrice = 10D}))

            ' Restore on non-deleted category/product fails
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.RestoreCategoryAsync(1, 1UL))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.RestoreProductAsync(10, 3UL))

            ' Simultaneous price + threshold update verifies lock order and alert RowVersion + 1
            catStore.LockLog.Clear()
            Dim updated = Await svc.UpdateProductAsync(10, New SaveProductRequest() With {
                .Sku = "FERT-1", .Name = "Complete 14-14-14", .CategoryId = 1, .Unit = "Bag",
                .DefaultVatTreatment = VatTreatment.Vatable, .RetailPrice = 1100D, .MinimumThreshold = 12,
                .IsActive = True, .PriceChangeReason = "Supplier hike", .AuthorizedBy = "manager"
            }, 3UL)

            Assert.Equal(4UL, updated.RowVersion)
            Assert.Equal(3UL, catStore.AlertConfigs(10).RowVersion)
            Assert.Equal(12, catStore.AlertConfigs(10).ProductMinimumThreshold)
            Assert.Equal(New DateTime(2026, 11, 28, 4, 0, 0, DateTimeKind.Utc), catStore.LastAuthorizerUtcNow)
            Assert.Equal(New String() {"UpdateProduct", "SyncAlertConfig", "IsActiveAuthorizer", "InsertPriceHistory"}, catStore.LockLog.ToArray())

            ' Updating alert config alone does NOT bump Inv_Products.RowVersion
            Dim productRvBefore As ULong = catStore.Products(10).RowVersion
            Await svc.SaveAlertConfigAsync(New SaveAlertConfigRequest() With {
                .ProductId = 10, .ExpiryAlertDays = 45, .IsAlertEnabled = False, .ExpectedConfigRowVersion = 3UL
            })
            Dim cfg = Await svc.GetAlertConfigAsync(10)
            Assert.Equal(4UL, cfg.RowVersion)
            Assert.Equal(productRvBefore, catStore.Products(10).RowVersion)
        End Function

        <Fact>
        Public Async Function ExpiryAndShrinkage_EnforceAuthorizerBeforeBatchStateAndFifoPrecision() As Task
            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 11, 28, 4, 0, 0, DateTimeKind.Utc))
            Dim todayStart As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()

            Dim txRunner As New FakeInventoryTxRunner()
            Dim catStore As New FakeCatalogStore()
            Dim opsStore As New FakeOperationsStore()
            Dim expSvc As New ExpiryTrackingService(txRunner, catStore, opsStore)
            Dim shrSvc As New ShrinkageService(txRunner, catStore, opsStore)

            catStore.Products(1) = New Product() With {.Id = 1, .Name = "Herbicide", .HasExpiry = True, .IsActive = True, .IsDeleted = False}
            catStore.Products(2) = New Product() With {.Id = 2, .Name = "Other", .HasExpiry = True, .IsActive = True, .IsDeleted = False}
            opsStore.Batches(1) = New StockBatch() With {.Id = 1, .ProductId = 1, .QuantityRemaining = 0, .UnitCost = 100D, .ReceiptDate = todayStart.AddDays(-10), .ExpiryDate = todayStart.AddDays(-1), .RowVersion = 5UL}

            SignInClerk()

            ' Invalid authorizer throws BEFORE RowVersion or zero-quantity checks
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() expSvc.WriteOffExpiredBatchAsync(New WriteOffExpiredBatchRequest() With {.ProductId = 1, .BatchId = 1, .ExpectedBatchRowVersion = 99UL, .AuthorizedBy = "ghost", .Notes = "Notes"}))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() shrSvc.RecordShrinkageAsync(New RecordShrinkageRequest() With {.ProductId = 1, .StockBatchId = 1, .ExpectedBatchRowVersion = 99UL, .QuantityLost = 1, .Reason = "Damage", .AuthorizedBy = "ghost", .Notes = "Notes"}))

            ' Valid authorizer + stale RowVersion throws ConcurrencyConflictException BEFORE zero-quantity check
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() expSvc.WriteOffExpiredBatchAsync(New WriteOffExpiredBatchRequest() With {.ProductId = 1, .BatchId = 1, .ExpectedBatchRowVersion = 1UL, .AuthorizedBy = "manager", .Notes = "Notes"}))
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() shrSvc.RecordShrinkageAsync(New RecordShrinkageRequest() With {.ProductId = 1, .StockBatchId = 1, .ExpectedBatchRowVersion = 1UL, .QuantityLost = 1, .Reason = "Damage", .AuthorizedBy = "manager", .Notes = "Notes"}))

            ' ProductId mismatch on write-off and targeted shrinkage
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() expSvc.WriteOffExpiredBatchAsync(New WriteOffExpiredBatchRequest() With {.ProductId = 2, .BatchId = 1, .ExpectedBatchRowVersion = 5UL, .AuthorizedBy = "manager", .Notes = "Mismatch"}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() shrSvc.RecordShrinkageAsync(New RecordShrinkageRequest() With {.ProductId = 2, .StockBatchId = 1, .ExpectedBatchRowVersion = 5UL, .QuantityLost = 1, .Reason = "Damage", .AuthorizedBy = "manager", .Notes = "Mismatch"}))

            ' Non-targeted FIFO shrinkage ignores expired batch and rounds non-exact 4-dp unit cost ToEven
            opsStore.Batches(2) = New StockBatch() With {.Id = 2, .ProductId = 1, .QuantityRemaining = 1, .UnitCost = 100D, .ReceiptDate = todayStart.AddDays(-8), .ExpiryDate = todayStart.AddDays(-1), .RowVersion = 1UL}
            opsStore.Batches(3) = New StockBatch() With {.Id = 3, .ProductId = 1, .QuantityRemaining = 1, .UnitCost = 10.0001D, .ReceiptDate = todayStart.AddDays(-5), .ExpiryDate = todayStart.AddDays(30), .RowVersion = 1UL}
            opsStore.Batches(4) = New StockBatch() With {.Id = 4, .ProductId = 1, .QuantityRemaining = 2, .UnitCost = 10.0002D, .ReceiptDate = todayStart.AddDays(-4), .ExpiryDate = todayStart.AddDays(30), .RowVersion = 1UL}

            Dim shr = Await shrSvc.RecordShrinkageAsync(New RecordShrinkageRequest() With {
                .ProductId = 1, .QuantityLost = 2, .Reason = "Spoilage", .AuthorizedBy = "manager", .Notes = "Split FIFO"
            })
            ' (1 * 10.0001 + 1 * 10.0002) = 20.0003 -> 20.0003 / 2 = 10.00015 -> 10.0002D (ToEven)
            Assert.Equal(10.0002D, shr.UnitCost)
            Assert.Equal(20.0003D, shr.TotalValue)
            Assert.Equal(1, opsStore.Batches(2).QuantityRemaining)
            Assert.Equal(0, opsStore.Batches(3).QuantityRemaining)
            Assert.Equal(1, opsStore.Batches(4).QuantityRemaining)
            Assert.Single(opsStore.Expenses)
            Assert.Equal(shr.Id, opsStore.Expenses(0).SourceReferenceId)
        End Function

        <Fact>
        Public Async Function InventoryAuditService_ReusesPriorBatchCostOnSurplusAndExcludesExpired() As Task
            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 11, 28, 4, 0, 0, DateTimeKind.Utc))
            Dim todayStart As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()

            Dim txRunner As New FakeInventoryTxRunner()
            Dim catStore As New FakeCatalogStore()
            Dim opsStore As New FakeOperationsStore()
            Dim svc As New InventoryAuditService(txRunner, catStore, opsStore)

            catStore.Products(1) = New Product() With {.Id = 1, .Name = "Seeds", .HasExpiry = True, .IsActive = True, .IsDeleted = False}
            opsStore.Batches(1) = New StockBatch() With {.Id = 1, .ProductId = 1, .QuantityRemaining = 4, .UnitCost = 250D, .ReceiptDate = todayStart.AddDays(-20), .ExpiryDate = todayStart.AddDays(-1), .RowVersion = 1UL}
            opsStore.Batches(2) = New StockBatch() With {.Id = 2, .ProductId = 1, .QuantityRemaining = 0, .UnitCost = 320D, .ReceiptDate = todayStart.AddDays(-3), .ExpiryDate = todayStart.AddDays(60), .RowVersion = 1UL}

            SignInClerk()
            Dim prep = Await svc.GetAuditPreparationAsync(1)
            Assert.Equal(0, prep.ExpectedQuantity)
            Assert.True(prep.HasPriorBatchHistory)
            Assert.Equal(320D, prep.LatestRecordedUnitCost)

            ' Surplus omits SurplusUnitCost -> reuses 320D from latest recorded batch
            Dim surplus = Await svc.PerformStockCountAsync(New StockCountSubmission() With {
                .ProductId = 1, .ExpectedSystemQuantity = 0, .PhysicalCount = 2,
                .SurplusExpiryDate = New Date(2027, 2, 1), .Notes = "Found 2 packs"
            })
            Assert.Equal(2, surplus.Variance)
            Dim createdBatch = opsStore.Batches.Values.OrderByDescending(Function(b) b.Id).First()
            Assert.Equal(320D, createdBatch.UnitCost)
            Assert.Equal(4, opsStore.Batches(1).QuantityRemaining)
        End Function

        <Fact>
        Public Async Function StockDashboardService_VerifiesWindowsVelocityDeadAndOutStatus() As Task
            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 11, 28, 4, 0, 0, DateTimeKind.Utc))
            Dim todayStart As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()

            Dim anaStore As New FakeAnalyticsStore()
            anaStore.Products.Add(New Product() With {.Id = 1, .Name = "DeadOut", .Sku = "D1", .CategoryName = "Cat", .RetailPrice = 100D, .MinimumThreshold = 5, .IsActive = True})
            anaStore.Products.Add(New Product() With {.Id = 2, .Name = "ModNormal", .Sku = "M1", .CategoryName = "Cat", .RetailPrice = 200D, .MinimumThreshold = 5, .IsActive = True})
            anaStore.Products.Add(New Product() With {.Id = 3, .Name = "SlowItem", .Sku = "S1", .CategoryName = "Cat", .RetailPrice = 150D, .MinimumThreshold = 2, .IsActive = True})
            anaStore.Batches.Add(New StockBatch() With {.Id = 20, .ProductId = 2, .QuantityRemaining = 10, .UnitCost = 120D, .ReceiptDate = todayStart.AddDays(-5)})
            anaStore.Batches.Add(New StockBatch() With {.Id = 30, .ProductId = 3, .QuantityRemaining = 10, .UnitCost = 90D, .ReceiptDate = todayStart.AddDays(-5)})
            anaStore.NetSales(2) = 15 ' 0.5/day -> Moderate
            anaStore.NetSales(3) = 3  ' 0.1/day -> Slow

            Dim svc As New StockDashboardService(anaStore)
            SignInClerk()
            Dim dash = Await svc.GetDashboardDataAsync()

            Assert.Equal(todayStart.AddDays(-29), anaStore.LastWindowStartUtc)
            Assert.Equal(todayStart.AddDays(1), anaStore.LastWindowEndUtcExclusive)
            Assert.Equal("Out", dash.Products.Single(Function(p) p.ProductId = 1).StockStatus)
            Assert.Equal(VelocityTier.Dead, dash.Products.Single(Function(p) p.ProductId = 1).VelocityTier)
            Assert.Equal("Normal", dash.Products.Single(Function(p) p.ProductId = 2).StockStatus)
            Assert.Equal(VelocityTier.Moderate, dash.Products.Single(Function(p) p.ProductId = 2).VelocityTier)
            Assert.Equal(VelocityTier.Slow, dash.Products.Single(Function(p) p.ProductId = 3).VelocityTier)

            anaStore.DetailProduct = anaStore.Products(1)
            Await svc.GetProductDetailAsync(2)
            Assert.Equal(todayStart.AddDays(-29), anaStore.LastMovementCutoffUtc)
        End Function

        <Fact>
        Public Async Function ShrinkageExpiryAndAudit_PostBalancedGlAndAbsorbResidualCentavos() As Task
            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 12, 10, 4, 0, 0, DateTimeKind.Utc))
            Dim todayStart As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()

            Dim txRunner As New FakeInventoryTxRunner()
            Dim catStore As New FakeCatalogStore()
            Dim opsStore As New FakeOperationsStore()
            Dim expSvc As New ExpiryTrackingService(txRunner, catStore, opsStore)
            Dim shrSvc As New ShrinkageService(txRunner, catStore, opsStore)
            Dim audSvc As New InventoryAuditService(txRunner, catStore, opsStore)

            catStore.Products(1) = New Product() With {.Id = 1, .Name = "Fert 3pk", .HasExpiry = True, .IsActive = True}
            ' 3 units @ 89.2857 -> InitialGlCost = 267.86, RemainingGlCost = 267.86
            opsStore.Batches(1) = New StockBatch() With {
                .Id = 1, .ProductId = 1, .QuantityReceived = 3, .QuantityRemaining = 3,
                .UnitCost = 89.2857D, .InitialGlCost = 267.86D, .RemainingGlCost = 267.86D,
                .ReceiptDate = todayStart.AddDays(-10), .ExpiryDate = todayStart.AddDays(30), .RowVersion = 1UL
            }
            opsStore.Batches(2) = New StockBatch() With {
                .Id = 2, .ProductId = 1, .QuantityReceived = 2, .QuantityRemaining = 2,
                .UnitCost = 100.00D, .InitialGlCost = 200.00D, .RemainingGlCost = 200.00D,
                .ReceiptDate = todayStart.AddDays(-20), .ExpiryDate = todayStart.AddDays(-1), .RowVersion = 1UL
            }

            SignInManager()

            ' 1. Expiry write-off -> Dr 5020 / Cr 1200 = 200.00, RemainingGlCost = 0
            Dim expRec = Await expSvc.WriteOffExpiredBatchAsync(New WriteOffExpiredBatchRequest() With {
                .ProductId = 1, .BatchId = 2, .ExpectedBatchRowVersion = 1UL, .Notes = "Expired"
            })
            Assert.Equal(0D, opsStore.Batches(2).RemainingGlCost)
            Assert.Equal($"SHR-{expRec.Id}", opsStore.JournalEntries(0).SourceReference)
            Assert.Contains(opsStore.JournalEntries(0).Lines, Function(l) l.AccountCode = GlAccountCodes.ShrinkageExpense AndAlso l.Debit = 200.00D)
            Assert.Contains(opsStore.JournalEntries(0).Lines, Function(l) l.AccountCode = GlAccountCodes.Inventory AndAlso l.Credit = 200.00D)

            ' 2. Partial shrinkage (1 of 3) + audit shortage (remaining 2 of 3) -> exact sum = 267.86
            Dim shr1 = Await shrSvc.RecordShrinkageAsync(New RecordShrinkageRequest() With {
                .ProductId = 1, .StockBatchId = 1, .ExpectedBatchRowVersion = 1UL, .QuantityLost = 1, .Reason = "Damage", .Notes = "Torn bag"
            })
            Dim je1 = opsStore.JournalEntries(1)
            Assert.Equal($"SHR-{shr1.Id}", je1.SourceReference)
            Assert.Equal(89.29D, je1.TotalDebit)
            Assert.Equal(178.57D, opsStore.Batches(1).RemainingGlCost)

            Dim audShort = Await audSvc.PerformStockCountAsync(New StockCountSubmission() With {
                .ProductId = 1, .ExpectedSystemQuantity = 2, .PhysicalCount = 0, .Notes = "Missing 2"
            })
            Assert.Equal(178.57D, audShort.GlCostAdjusted)
            Assert.Equal(0D, opsStore.Batches(1).RemainingGlCost)
            Dim je2 = opsStore.JournalEntries(2)
            Assert.Equal($"AUD-{audShort.Id}", je2.SourceReference)
            Assert.Contains(je2.Lines, Function(l) l.AccountCode = GlAccountCodes.AuditVariance AndAlso l.Debit = 178.57D)
            Assert.Contains(je2.Lines, Function(l) l.AccountCode = GlAccountCodes.Inventory AndAlso l.Credit = 178.57D)

            ' 3. Zero variance -> no GL entry
            Dim audZero = Await audSvc.PerformStockCountAsync(New StockCountSubmission() With {
                .ProductId = 1, .ExpectedSystemQuantity = 0, .PhysicalCount = 0
            })
            Assert.Equal(0D, audZero.GlCostAdjusted)
            Assert.Equal(3, opsStore.JournalEntries.Count)

            ' 4. Surplus -> Dr 1200 / Cr 5030
            Dim audSurplus = Await audSvc.PerformStockCountAsync(New StockCountSubmission() With {
                .ProductId = 1, .ExpectedSystemQuantity = 0, .PhysicalCount = 2,
                .SurplusExpiryDate = New Date(2027, 2, 1), .Notes = "Found 2"
            })
            Assert.Equal(178.57D, audSurplus.GlCostAdjusted)
            Dim je3 = opsStore.JournalEntries(3)
            Assert.Equal($"AUD-{audSurplus.Id}", je3.SourceReference)
            Assert.Contains(je3.Lines, Function(l) l.AccountCode = GlAccountCodes.Inventory AndAlso l.Debit = 178.57D)
            Assert.Contains(je3.Lines, Function(l) l.AccountCode = GlAccountCodes.AuditVariance AndAlso l.Credit = 178.57D)
        End Function
    End Class
End Namespace
