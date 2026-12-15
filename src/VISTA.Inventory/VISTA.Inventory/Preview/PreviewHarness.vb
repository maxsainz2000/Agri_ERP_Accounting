#If DEBUG Then
Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Repositories
Imports VISTA.Inventory.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Namespace Preview
    Friend Module PreviewHarness
        Public Function TryGetBatchManifestPath(args As String()) As String
            If args Is Nothing OrElse args.Length = 0 Then Return String.Empty
            For Each arg As String In args
                If arg.StartsWith("--preview-batch=", StringComparison.OrdinalIgnoreCase) Then
                    Return arg.Substring("--preview-batch=".Length).Trim(""""c)
                End If
            Next
            Return String.Empty
        End Function

        Public Function RunBatch(manifestPath As String) As Integer
            Return VistaLayoutAuditor.RunBatch(manifestPath, AddressOf CreatePreviewForm, AddressOf AwaitPreviewInitialLoad)
        End Function

        Private NotInheritable Class PreviewInventoryTx
            Implements IInventoryTransaction

            Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
                Return ValueTask.CompletedTask
            End Function
        End Class

        Private NotInheritable Class PreviewInventoryTransactionRunner
            Implements IInventoryTransactionRunner

            Public Async Function RunInTransactionAsync(Of T)(
                work As Func(Of IInventoryTransaction, CancellationToken, Task(Of T)),
                Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IInventoryTransactionRunner.RunInTransactionAsync

                Return Await work(New PreviewInventoryTx(), ct)
            End Function

            Public Function RunInTransactionAsync(
                work As Func(Of IInventoryTransaction, CancellationToken, Task),
                Optional ct As CancellationToken = Nothing) As Task Implements IInventoryTransactionRunner.RunInTransactionAsync

                Return work(New PreviewInventoryTx(), ct)
            End Function
        End Class

        Private NotInheritable Class PreviewInventoryCatalogStore
            Implements IInventoryCatalogStore

            Public Function GetCategoriesAsync(includeDeleted As Boolean, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductCategory)) Implements IInventoryCatalogStore.GetCategoriesAsync
                Dim list As IReadOnlyList(Of ProductCategory) = New ProductCategory() {
                    New ProductCategory() With {.Id = 1, .Name = "Fertilizers", .Description = "Granular and foliar agricultural fertilizers", .IsDeleted = False, .RowVersion = 1UL},
                    New ProductCategory() With {.Id = 2, .Name = "Pesticides/Chemicals", .Description = "Crop protection insecticides and herbicides", .IsDeleted = False, .RowVersion = 1UL},
                    New ProductCategory() With {.Id = 3, .Name = "Seeds", .Description = "Hybrid rice and vegetable seed packs", .IsDeleted = False, .RowVersion = 1UL}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetCategoryByIdAsync(id As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of ProductCategory) Implements IInventoryCatalogStore.GetCategoryByIdAsync
                Return Task.FromResult(New ProductCategory() With {.Id = id, .Name = "Fertilizers", .Description = "Granular and foliar agricultural fertilizers", .RowVersion = 1UL})
            End Function

            Public Function HasNonDeletedProductsInCategoryAsync(tx As IInventoryTransaction, categoryId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IInventoryCatalogStore.HasNonDeletedProductsInCategoryAsync
                Return Task.FromResult(False)
            End Function

            Public Function InsertCategoryAsync(tx As IInventoryTransaction, category As ProductCategory, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.InsertCategoryAsync
                Return Task.FromResult(1)
            End Function

            Public Function UpdateCategoryAsync(tx As IInventoryTransaction, category As ProductCategory, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.UpdateCategoryAsync
                Return Task.FromResult(1)
            End Function

            Public Function SoftDeleteCategoryAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.SoftDeleteCategoryAsync
                Return Task.FromResult(1)
            End Function

            Public Function RestoreCategoryAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.RestoreCategoryAsync
                Return Task.FromResult(1)
            End Function

            Public Function GetProductsAsync(includeDeleted As Boolean, Optional categoryId As Integer? = Nothing, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Product)) Implements IInventoryCatalogStore.GetProductsAsync
                Dim list As IReadOnlyList(Of Product) = New Product() {
                    New Product() With {.Id = 1, .Sku = "FERT-001", .Name = "Complete Fertilizer 14-14-14", .CategoryId = 1, .CategoryName = "Fertilizers", .Unit = "bag", .DefaultVatTreatment = VatTreatment.Vatable, .RetailPrice = 1250D, .MinimumThreshold = 10, .HasExpiry = False, .IsActive = True, .RowVersion = 1UL}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetProductByIdAsync(id As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Product) Implements IInventoryCatalogStore.GetProductByIdAsync
                Return Task.FromResult(New Product() With {.Id = id, .Sku = "FERT-001", .Name = "Complete Fertilizer 14-14-14", .CategoryId = 1, .CategoryName = "Fertilizers", .Unit = "bag", .DefaultVatTreatment = VatTreatment.Vatable, .RetailPrice = 1250D, .MinimumThreshold = 10, .HasExpiry = False, .IsActive = True, .RowVersion = 1UL})
            End Function

            Public Function HasRemainingStockForProductAsync(tx As IInventoryTransaction, productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IInventoryCatalogStore.HasRemainingStockForProductAsync
                Return Task.FromResult(False)
            End Function

            Public Function InsertProductAsync(tx As IInventoryTransaction, product As Product, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.InsertProductAsync
                Return Task.FromResult(1)
            End Function

            Public Function UpdateProductAsync(tx As IInventoryTransaction, product As Product, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.UpdateProductAsync
                Return Task.FromResult(1)
            End Function

            Public Function SoftDeleteProductAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.SoftDeleteProductAsync
                Return Task.FromResult(1)
            End Function

            Public Function RestoreProductAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.RestoreProductAsync
                Return Task.FromResult(1)
            End Function

            Public Function SyncExistingAlertConfigMinimumThresholdAsync(tx As IInventoryTransaction, productId As Integer, minimumThreshold As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IInventoryCatalogStore.SyncExistingAlertConfigMinimumThresholdAsync
                Return Task.CompletedTask
            End Function

            Public Function InsertProductPriceHistoryAsync(tx As IInventoryTransaction, productId As Integer, oldPrice As Decimal, newPrice As Decimal, changedBy As String, authorizedBy As String, reason As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IInventoryCatalogStore.InsertProductPriceHistoryAsync
                Return Task.CompletedTask
            End Function

            Public Function GetPriceHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductPriceHistoryEntry)) Implements IInventoryCatalogStore.GetPriceHistoryAsync
                Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
                Dim list As IReadOnlyList(Of ProductPriceHistoryEntry) = New ProductPriceHistoryEntry() {
                    New ProductPriceHistoryEntry() With {.Id = 1, .ProductId = 1, .ProductName = "Complete Fertilizer 14-14-14", .OldPrice = 1180D, .NewPrice = 1250D, .ChangedAt = nowUtc.AddDays(-5), .ChangedBy = "inv_clerk", .AuthorizedBy = "manager", .Reason = "Supplier intake cost increase"},
                    New ProductPriceHistoryEntry() With {.Id = 2, .ProductId = 6, .ProductName = "Malathion 57 EC", .OldPrice = 450D, .NewPrice = 480D, .ChangedAt = nowUtc.AddDays(-1), .ChangedBy = "manager", .AuthorizedBy = "manager", .Reason = "Seasonal retail price alignment"}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetVatConfigurationAsync(Optional tx As IInventoryTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot) Implements IInventoryCatalogStore.GetVatConfigurationAsync
                Return Task.FromResult(New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = 0.12D})
            End Function

            Public Function GetAlertConfigByProductIdAsync(productId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of StockAlertConfig) Implements IInventoryCatalogStore.GetAlertConfigByProductIdAsync
                Return Task.FromResult(New StockAlertConfig() With {.Id = 1, .ProductId = productId, .ProductName = "Complete Fertilizer 14-14-14", .ProductMinimumThreshold = 10, .ExpiryAlertDays = 30, .IsAlertEnabled = True, .RowVersion = 1UL})
            End Function

            Public Function UpsertAlertConfigAsync(tx As IInventoryTransaction, productId As Integer, expiryAlertDays As Integer, isAlertEnabled As Boolean, initialMinimumThreshold As Integer, expectedConfigRowVersion As ULong?, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.UpsertAlertConfigAsync
                Return Task.FromResult(1)
            End Function

            Public Function IsActiveAuthorizerAsync(tx As IInventoryTransaction, username As String, Optional utcNow As DateTime? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IInventoryCatalogStore.IsActiveAuthorizerAsync
                Return Task.FromResult(True)
            End Function
        End Class

        Private NotInheritable Class PreviewStockOperationsStore
            Implements IStockOperationsStore

            Public Function IsManilaPeriodOpenAsync(tx As IInventoryTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IStockOperationsStore.IsManilaPeriodOpenAsync
                Return Task.FromResult(True)
            End Function

            Public Function GetOpenManilaPeriodIdAsync(tx As IInventoryTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IStockOperationsStore.GetOpenManilaPeriodIdAsync
                Return Task.FromResult(Of Integer?)(1)
            End Function

            Public Function GetExpectedAuditQuantityAsync(productId As Integer, manilaTodayStartUtc As DateTime, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.GetExpectedAuditQuantityAsync
                Return Task.FromResult(42)
            End Function

            Public Function GetBatchesForProductAsync(productId As Integer, Optional includeZeroRemaining As Boolean = False, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional unexpiredCutoffUtc As DateTime? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockBatch)) Implements IStockOperationsStore.GetBatchesForProductAsync
                Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
                Dim list As IReadOnlyList(Of StockBatch) = New StockBatch() {
                    New StockBatch() With {.Id = 101, .ProductId = productId, .QuantityReceived = 50, .QuantityRemaining = 42, .UnitCost = 1000D, .ReceiptDate = nowUtc.AddDays(-10), .SourceApp = "VISTA.Procurement", .RowVersion = 1UL}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetBatchByIdAsync(batchId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of StockBatch) Implements IStockOperationsStore.GetBatchByIdAsync
                Return Task.FromResult(CType(Nothing, StockBatch))
            End Function

            Public Function GetLatestRecordedUnitCostAsync(productId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Decimal?) Implements IStockOperationsStore.GetLatestRecordedUnitCostAsync
                Return Task.FromResult(CType(1000D, Decimal?))
            End Function

            Public Function DeductBatchQuantityAsync(tx As IInventoryTransaction, batchId As Integer, quantityToDeduct As Integer, glCostToDeduct As Decimal, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.DeductBatchQuantityAsync
                Return Task.FromResult(1)
            End Function

            Public Function InsertSurplusBatchAsync(tx As IInventoryTransaction, batch As StockBatch, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertSurplusBatchAsync
                Return Task.FromResult(1)
            End Function

            Public Function InsertJournalEntryAsync(tx As IInventoryTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertJournalEntryAsync
                Return Task.FromResult(1)
            End Function

            Public Function InsertStockMovementsAsync(tx As IInventoryTransaction, movements As IReadOnlyList(Of StockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task Implements IStockOperationsStore.InsertStockMovementsAsync
                Return Task.CompletedTask
            End Function

            Public Function InsertShrinkageRecordAsync(tx As IInventoryTransaction, record As ShrinkageRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertShrinkageRecordAsync
                Return Task.FromResult(1)
            End Function

            Public Function InsertExpenseRecordAsync(tx As IInventoryTransaction, expense As ExpenseRecordInsertDto, Optional ct As CancellationToken = Nothing) As Task Implements IStockOperationsStore.InsertExpenseRecordAsync
                Return Task.CompletedTask
            End Function

            Public Function GetShrinkageHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ShrinkageRecord)) Implements IStockOperationsStore.GetShrinkageHistoryAsync
                Dim list As IReadOnlyList(Of ShrinkageRecord) = Array.Empty(Of ShrinkageRecord)()
                Return Task.FromResult(list)
            End Function

            Public Function GetTotalShrinkageValueAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IStockOperationsStore.GetTotalShrinkageValueAsync
                Return Task.FromResult(0D)
            End Function

            Public Function InsertStockAuditRecordAsync(tx As IInventoryTransaction, audit As StockAuditRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertStockAuditRecordAsync
                Return Task.FromResult(1)
            End Function

            Public Function GetAuditHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord)) Implements IStockOperationsStore.GetAuditHistoryAsync
                Dim list As IReadOnlyList(Of StockAuditRecord) = Array.Empty(Of StockAuditRecord)()
                Return Task.FromResult(list)
            End Function

            Public Function GetLatestAuditPerProductAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord)) Implements IStockOperationsStore.GetLatestAuditPerProductAsync
                Dim list As IReadOnlyList(Of StockAuditRecord) = Array.Empty(Of StockAuditRecord)()
                Return Task.FromResult(list)
            End Function

            Public Function GetExpiryCandidateBatchesAsync(cutoffEndUtc As DateTime, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpiryCandidateRow)) Implements IStockOperationsStore.GetExpiryCandidateBatchesAsync
                Dim list As IReadOnlyList(Of ExpiryCandidateRow) = Array.Empty(Of ExpiryCandidateRow)()
                Return Task.FromResult(list)
            End Function

            Public Function InsertActivityLogAsync(tx As IInventoryTransaction, entry As VISTA.Shared.Security.ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IStockOperationsStore.InsertActivityLogAsync
                Return Task.CompletedTask
            End Function
        End Class

        Private Function CreatePreviewCatalogService() As ProductCatalogService
            Return New ProductCatalogService(
                New PreviewInventoryTransactionRunner(),
                New PreviewInventoryCatalogStore(),
                New PreviewStockOperationsStore())
        End Function

        Private Sub AwaitPreviewInitialLoad(form As Form)
            Dim loadTask As Task = Nothing
            Dim historyDlg As PriceHistoryDialog = TryCast(form, PriceHistoryDialog)
            If historyDlg IsNot Nothing Then loadTask = historyDlg.InitialLoadTask

            Dim catDlg As CategoryEditorDialog = TryCast(form, CategoryEditorDialog)
            If catDlg IsNot Nothing Then loadTask = catDlg.InitialLoadTask

            Dim prodDlg As ProductEditorDialog = TryCast(form, ProductEditorDialog)
            If prodDlg IsNot Nothing Then loadTask = prodDlg.InitialLoadTask

            If loadTask Is Nothing Then Return
            Dim sw As System.Diagnostics.Stopwatch = System.Diagnostics.Stopwatch.StartNew()
            While Not loadTask.IsCompleted AndAlso sw.ElapsedMilliseconds < 5000
                Application.DoEvents()
                Thread.Sleep(15)
            End While
        End Sub

        Private Function CreatePreviewForm(entry As PreviewBatchEntry) As Form
            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()

            Select Case entry.Key
                Case "LoginForm"
                    SessionContext.ClearSession()
                    Dim frm As New LoginForm("VISTA.Inventory")
                    frm.ApplyPreviewState(entry.State)
                    Return frm
                Case "InventoryMainForm"
                    Return New InventoryMainForm("inv_clerk (Preview)", UserRole.InventoryClerk)
                Case "InventoryManagerShellForm"
                    Return New InventoryManagerShellForm("manager (Preview)", UserRole.Manager)
                Case "InventoryOwnerShellForm"
                    Return New InventoryOwnerShellForm("owner (Preview)", UserRole.Owner)
                Case "StockDashboardControl"
                    Dim stateArg As String = If(entry.Kind = PreviewKind.State, entry.State, Nothing)
                    Return CreateHostedPreviewForm("Stock Dashboard", UserRole.Manager, stateArg)
                Case "ProductManagementControl"
                    Return CreateHostedPreviewForm("Products & Pricing", UserRole.Manager)
                Case "StockAuditControl"
                    Return CreateHostedPreviewForm("Stock Audit", UserRole.InventoryClerk)
                Case "ExpiryMonitorControl"
                    Dim stateArg As String = If(entry.Kind = PreviewKind.State, entry.State, Nothing)
                    Return CreateHostedPreviewForm("Expiry Monitor", UserRole.Manager, stateArg)
                Case "ShrinkageControl"
                    Return CreateHostedPreviewForm("Shrinkage", UserRole.InventoryClerk)
                Case "ExpiryAndShrinkageCompositeControl"
                    Return CreateHostedPreviewForm("Expiry & Shrinkage", UserRole.Manager)
                Case "ProductDetailDialog"
                    Dim detail As New ProductDetailDto() With {
                        .Product = New Product() With {
                            .Id = 6,
                            .Sku = "PEST-001",
                            .Name = "Malathion 57 EC",
                            .CategoryName = "Pesticides/Chemicals",
                            .Unit = "bottle",
                            .RetailPrice = 480D,
                            .MinimumThreshold = 5
                        },
                        .CurrentStock = 16,
                        .StockValue = 5760D,
                        .StockBatches = New StockBatch() {
                            New StockBatch() With {.Id = 14, .QuantityReceived = 10, .QuantityRemaining = 4, .UnitCost = 360D, .ReceiptDate = nowUtc.AddDays(-20), .ExpiryDate = nowUtc.AddDays(12), .SourceApp = "VISTA.Procurement", .SourcePurchaseOrderId = 2, .SupplierLotNumber = "LOT-2026-M14"},
                            New StockBatch() With {.Id = 19, .QuantityReceived = 12, .QuantityRemaining = 12, .UnitCost = 360D, .ReceiptDate = nowUtc.AddDays(-5), .ExpiryDate = nowUtc.AddDays(90), .SourceApp = "VISTA.Procurement", .SourcePurchaseOrderId = 4, .SupplierLotNumber = "LOT-2026-M19"}
                        },
                        .ShrinkageHistory = New ShrinkageRecord() {
                            New ShrinkageRecord() With {.RecordedDate = nowUtc.AddDays(-2), .StockBatchId = 14, .QuantityLost = 1, .TotalValue = 360D, .Reason = "Damage", .AuthorizedBy = "manager", .Notes = "Leaking cap during shelf transfer"}
                        },
                        .RecentMovements = New StockMovementRowDto() {
                            New StockMovementRowDto() With {.OccurredAt = nowUtc.AddDays(-5), .MovementType = "PurchaseReceipt", .Quantity = 12, .SourceApp = "VISTA.Procurement", .CreatedBy = "p_clerk"},
                            New StockMovementRowDto() With {.OccurredAt = nowUtc.AddDays(-2), .MovementType = "Shrinkage", .Quantity = -1, .SourceApp = "VISTA.Inventory", .CreatedBy = "inv_clerk"}
                        }
                    }
                    Return New ProductDetailDialog(detail)
                Case "PriceHistoryDialog"
                    SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
                    Return New PriceHistoryDialog(CreatePreviewCatalogService(), 1, "Complete Fertilizer 14-14-14")
                Case "ProductEditorDialog"
                    SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
                    Dim cats As IReadOnlyList(Of ProductCategory) = New ProductCategory() {
                        New ProductCategory() With {.Id = 1, .Name = "Fertilizers"},
                        New ProductCategory() With {.Id = 2, .Name = "Pesticides/Chemicals"},
                        New ProductCategory() With {.Id = 3, .Name = "Seeds"}
                    }
                    Dim existing As New Product() With {
                        .Id = 1,
                        .Sku = "FERT-001",
                        .Name = "Complete Fertilizer 14-14-14",
                        .CategoryId = 1,
                        .CategoryName = "Fertilizers",
                        .Unit = "bag",
                        .DefaultVatTreatment = VatTreatment.Vatable,
                        .RetailPrice = 1250D,
                        .MinimumThreshold = 10,
                        .HasExpiry = False,
                        .IsActive = True,
                        .Description = "50kg balanced NPK agricultural fertilizer",
                        .RowVersion = 1UL
                    }
                    Return New ProductEditorDialog(CreatePreviewCatalogService(), Nothing, cats, existing)
                Case "CategoryEditorDialog"
                    SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
                    Return New CategoryEditorDialog(CreatePreviewCatalogService(), UserRole.Manager)
                Case "AlertConfigDialog"
                    Dim cfg As New StockAlertConfig() With {
                        .Id = 1,
                        .ProductId = 1,
                        .ProductName = "Complete Fertilizer 14-14-14",
                        .ProductMinimumThreshold = 10,
                        .ExpiryAlertDays = 30,
                        .IsAlertEnabled = True,
                        .RowVersion = 1UL
                    }
                    Return New AlertConfigDialog(CreatePreviewCatalogService(), cfg)
                Case "AuditPriorityDialog"
                    Dim queue As IReadOnlyList(Of AuditPriorityItemDto) = New AuditPriorityItemDto() {
                        New AuditPriorityItemDto() With {.ProductId = 1, .Sku = "FERT-001", .ProductName = "Complete Fertilizer 14-14-14", .LastAuditedAtUtc = Nothing, .VelocityTier = VelocityTier.Fast, .StockValue = 25000D, .PriorityScore = 95, .PriorityReason = "Never Audited (+50), Fast Velocity (+30), High Value >= ₱10,000 (+15)"},
                        New AuditPriorityItemDto() With {.ProductId = 6, .Sku = "PEST-001", .ProductName = "Malathion 57 EC", .LastAuditedAtUtc = nowUtc.AddDays(-45), .DaysSinceLastAudit = 45, .VelocityTier = VelocityTier.Moderate, .StockValue = 5760D, .PriorityScore = 75, .PriorityReason = "Overdue >30d: 45d (+35), Moderate Velocity (+15), Recent Shrinkage 30d (+25)"}
                    }
                    Return New AuditPriorityDialog(queue)
                Case "RequestRestockDialog"
                    Dim row As New ProductDashboardRowDto() With {
                        .ProductId = 1,
                        .Sku = "FERT-001",
                        .ProductName = "Complete Fertilizer (14-14-14)",
                        .Unit = "bag",
                        .CurrentStock = 3,
                        .MinimumThreshold = 10,
                        .AvgDailySales = 2.5D,
                        .DaysUntilStockout = 1.2D
                    }
                    Return New RequestRestockDialog(Nothing, row, UserRole.InventoryClerk, False)
                Case "ManagerOverrideDialog"
                    Return New ManagerOverrideDialog("Authorize expired batch #14 write-off (₱1,440.00)")
                Case "ConcurrencyConflictForm"
                    Return New ConcurrencyConflictForm()
                Case "SessionTimeoutWarningForm"
                    Return New SessionTimeoutWarningForm()
                Case Else
                    Throw New ArgumentException($"Unknown preview screen '{entry.Key}'.")
            End Select
        End Function

        Private Function CreateHostedPreviewForm(screenKey As String, role As UserRole, Optional previewState As String = Nothing) As Form
            Return New InventoryMainForm("preview", role, Nothing, Nothing, Nothing, Nothing, screenKey, Nothing, previewState)
        End Function
    End Module
End Namespace
#End If
