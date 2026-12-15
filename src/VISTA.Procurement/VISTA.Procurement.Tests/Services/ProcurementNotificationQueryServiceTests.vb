Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Repositories
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI
Imports Xunit

Namespace Services
    <Collection("SessionContext")>
    Public Class ProcurementNotificationQueryServiceTests
        Implements IDisposable

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
        End Sub

        <Fact>
        Public Async Function GetNotificationsAsync_MapsAllFiveLiveCategoriesWithoutMutatingSuggestions() As Task
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)

            Dim txRunner As New StubTxRunner()
            Dim catalogStore As New StubCatalogStore()
            Dim intakeStore As New StubIntakeStore() With {
                .OverdueEntries = New AccountsPayableEntry() {
                    New AccountsPayableEntry() With {.Id = 1, .Balance = 4500D}
                },
                .Alerts = New PriceChangeAlert() {
                    New PriceChangeAlert() With {.Id = 1, .ProductName = "Urea 46-0-0"}
                },
                .DashboardSummary = New PurchasingDashboardSummaryDto() With {
                    .PendingDeliveries = New List(Of PendingDeliveryRowDto) From {
                        New PendingDeliveryRowDto() With {.PurchaseOrderId = 9, .OrderNumber = "PO-2026-0009", .IsOverdue = True}
                    }
                }
            }
            Dim reorderStore As New StubReorderStore() With {
                .Suggestions = New ReorderSuggestion() {
                    New ReorderSuggestion() With {.Id = 1, .Status = "Pending"}
                },
                .RestockRequests = New RestockRequest() {
                    New RestockRequest() With {.Id = 1, .ProductId = 5, .Urgency = "Critical", .Status = "Open"}
                },
                .StockLevels = New CurrentStockDto() {
                    New CurrentStockDto() With {.ProductId = 8, .CurrentQuantity = 2, .MinimumThreshold = 10, .IsBelowThreshold = True}
                }
            }

            Dim svc As New ProcurementNotificationQueryService(
                New AccountsPayableService(txRunner, intakeStore),
                New GoodsReceivingService(txRunner, intakeStore, catalogStore),
                New ReorderService(txRunner, reorderStore, catalogStore, intakeStore),
                New PurchaseOrderService(txRunner, intakeStore, catalogStore))

            Dim items = Await svc.GetNotificationsAsync()
            Assert.Equal(5, items.Count)
            Assert.Equal(NotificationSeverity.Critical, items(0).Severity)
            Assert.Contains(items, Function(i) i.TargetTabKey = "Accounts Payable")
            Assert.Contains(items, Function(i) i.TargetTabKey = "Receiving" AndAlso i.Title.Contains("Cost Alerts"))
            Assert.Contains(items, Function(i) i.TargetTabKey = "Receiving" AndAlso i.Title.Contains("Overdue Pending Deliveries"))
            Assert.Contains(items, Function(i) i.TargetTabKey = "Suppliers & Reorder" AndAlso i.Title.Contains("Open Inventory Restock Requests"))
            Assert.Contains(items, Function(i) i.TargetTabKey = "Suppliers & Reorder" AndAlso i.Title.Contains("Low-Stock / Reorder Alerts"))
            Assert.False(reorderStore.SuggestionsInserted)
        End Function

        <Fact>
        Public Async Function GetNotificationsAsync_ReturnsEmptyWhenNoAlerts() As Task
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim txRunner As New StubTxRunner()
            Dim catalogStore As New StubCatalogStore()
            Dim intakeStore As New StubIntakeStore()
            Dim reorderStore As New StubReorderStore()

            Dim svc As New ProcurementNotificationQueryService(
                New AccountsPayableService(txRunner, intakeStore),
                New GoodsReceivingService(txRunner, intakeStore, catalogStore),
                New ReorderService(txRunner, reorderStore, catalogStore, intakeStore))

            Dim items = Await svc.GetNotificationsAsync()
            Assert.Empty(items)
        End Function

        <Fact>
        Public Sub Constructor_ThrowsOnNullDependencies()
            Dim txRunner As New StubTxRunner()
            Dim catalogStore As New StubCatalogStore()
            Dim intakeStore As New StubIntakeStore()
            Dim reorderStore As New StubReorderStore()
            Dim apSvc As New AccountsPayableService(txRunner, intakeStore)
            Dim recSvc As New GoodsReceivingService(txRunner, intakeStore, catalogStore)
            Dim reoSvc As New ReorderService(txRunner, reorderStore, catalogStore, intakeStore)

            Assert.Throws(Of ArgumentNullException)(Function() New ProcurementNotificationQueryService(Nothing, recSvc, reoSvc))
            Assert.Throws(Of ArgumentNullException)(Function() New ProcurementNotificationQueryService(apSvc, Nothing, reoSvc))
            Assert.Throws(Of ArgumentNullException)(Function() New ProcurementNotificationQueryService(apSvc, recSvc, Nothing))
        End Sub

        Private NotInheritable Class StubTx
            Implements IPurchasingTransaction
            Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
                Return ValueTask.CompletedTask
            End Function
        End Class

        Private NotInheritable Class StubTxRunner
            Implements IPurchasingTransactionRunner
            Public Async Function RunInTransactionAsync(Of T)(work As Func(Of IPurchasingTransaction, CancellationToken, Task(Of T)), Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IPurchasingTransactionRunner.RunInTransactionAsync
                Return Await work(New StubTx(), ct)
            End Function
            Public Function RunInTransactionAsync(work As Func(Of IPurchasingTransaction, CancellationToken, Task), Optional ct As CancellationToken = Nothing) As Task Implements IPurchasingTransactionRunner.RunInTransactionAsync
                Return work(New StubTx(), ct)
            End Function
        End Class

        Private NotInheritable Class StubCatalogStore
            Implements IVendorCatalogStore
            Public Function GetVendorsAsync(includeDeleted As Boolean, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Vendor)) Implements IVendorCatalogStore.GetVendorsAsync
                Return Task.FromResult(Of IReadOnlyList(Of Vendor))(Array.Empty(Of Vendor)())
            End Function
            Public Function GetVendorByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Vendor) Implements IVendorCatalogStore.GetVendorByIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function HasOpenPurchaseOrdersAsync(tx As IPurchasingTransaction, vendorId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IVendorCatalogStore.HasOpenPurchaseOrdersAsync
                Throw New NotImplementedException()
            End Function
            Public Function HasUnpaidPayablesAsync(tx As IPurchasingTransaction, vendorId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IVendorCatalogStore.HasUnpaidPayablesAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertVendorAsync(tx As IPurchasingTransaction, vendor As Vendor, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.InsertVendorAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateVendorAsync(tx As IPurchasingTransaction, vendor As Vendor, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.UpdateVendorAsync
                Throw New NotImplementedException()
            End Function
            Public Function SoftDeleteVendorAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.SoftDeleteVendorAsync
                Throw New NotImplementedException()
            End Function
            Public Function RestoreVendorAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.RestoreVendorAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetCatalogByVendorAsync(vendorId As Integer, includeDeleted As Boolean, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VendorProduct)) Implements IVendorCatalogStore.GetCatalogByVendorAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetCatalogEntryByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct) Implements IVendorCatalogStore.GetCatalogEntryByIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetActiveCatalogEntryAsync(tx As IPurchasingTransaction, vendorId As Integer, productId As Integer, Optional lockMode As RowLockMode = RowLockMode.Share, Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct) Implements IVendorCatalogStore.GetActiveCatalogEntryAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetActiveProductsLookupAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductLookupDto)) Implements IVendorCatalogStore.GetActiveProductsLookupAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetActiveProductsByIdsAsync(tx As IPurchasingTransaction, sortedProductIds As IReadOnlyList(Of Integer), Optional lockMode As RowLockMode = RowLockMode.Share, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ProductLookupDto)) Implements IVendorCatalogStore.GetActiveProductsByIdsAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertCatalogEntryAsync(tx As IPurchasingTransaction, entry As VendorProduct, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.InsertCatalogEntryAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateCatalogEntryAsync(tx As IPurchasingTransaction, id As Integer, lastUnitCost As Decimal, notes As String, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.UpdateCatalogEntryAsync
                Throw New NotImplementedException()
            End Function
            Public Function SoftDeleteCatalogEntryAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.SoftDeleteCatalogEntryAsync
                Throw New NotImplementedException()
            End Function
            Public Function RestoreCatalogEntryAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.RestoreCatalogEntryAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpsertActiveCatalogCostsAsync(tx As IPurchasingTransaction, vendorId As Integer, items As IReadOnlyList(Of CatalogIntakeUpsertItem), user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IVendorCatalogStore.UpsertActiveCatalogCostsAsync
                Throw New NotImplementedException()
            End Function
        End Class

        Private NotInheritable Class StubIntakeStore
            Implements IPurchaseOrderIntakeStore
            Public Property OverdueEntries As IReadOnlyList(Of AccountsPayableEntry) = Array.Empty(Of AccountsPayableEntry)()
            Public Property Alerts As IReadOnlyList(Of PriceChangeAlert) = Array.Empty(Of PriceChangeAlert)()
            Public Property DashboardSummary As PurchasingDashboardSummaryDto = New PurchasingDashboardSummaryDto()

            Public Function AllocateNextSequenceAsync(tx As IPurchasingTransaction, prefix As String, manilaYear As Integer, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of String) Implements IPurchaseOrderIntakeStore.AllocateNextSequenceAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetPurchaseOrdersAsync(Optional status As PurchaseOrderStatus? = Nothing, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PurchaseOrder)) Implements IPurchaseOrderIntakeStore.GetPurchaseOrdersAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetPurchaseOrderByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockForUpdate As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder) Implements IPurchaseOrderIntakeStore.GetPurchaseOrderByIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertPurchaseOrderWithLinesAsync(tx As IPurchasingTransaction, po As PurchaseOrder, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertPurchaseOrderWithLinesAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateDraftPurchaseOrderWithLinesAsync(tx As IPurchasingTransaction, po As PurchaseOrder, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.UpdateDraftPurchaseOrderWithLinesAsync
                Throw New NotImplementedException()
            End Function
            Public Function TransitionPurchaseOrderStatusAsync(tx As IPurchasingTransaction, poId As Integer, expectedStatus As PurchaseOrderStatus, newStatus As PurchaseOrderStatus, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.TransitionPurchaseOrderStatusAsync
                Throw New NotImplementedException()
            End Function
            Public Function SoftDeleteDraftPurchaseOrderAsync(tx As IPurchasingTransaction, poId As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.SoftDeleteDraftPurchaseOrderAsync
                Throw New NotImplementedException()
            End Function
            Public Function CancelSubmittedPurchaseOrderAsync(tx As IPurchasingTransaction, poId As Integer, expectedRowVersion As ULong, cancelledBy As String, cancelledAtUtc As DateTime, reason As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.CancelSubmittedPurchaseOrderAsync
                Throw New NotImplementedException()
            End Function
            Public Function HasGoodsReceiptsForPoAsync(tx As IPurchasingTransaction, poId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.HasGoodsReceiptsForPoAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetVatConfigurationAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot) Implements IPurchaseOrderIntakeStore.GetVatConfigurationAsync
                Throw New NotImplementedException()
            End Function
            Public Function IsManilaPeriodOpenAsync(tx As IPurchasingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.IsManilaPeriodOpenAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetOpenManilaPeriodIdAsync(tx As IPurchasingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IPurchaseOrderIntakeStore.GetOpenManilaPeriodIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function HasFiledVatReturnAsync(tx As IPurchasingTransaction, manilaYear As Integer, manilaMonth As Integer, manilaQuarter As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.HasFiledVatReturnAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertGoodsReceiptWithLinesAsync(tx As IPurchasingTransaction, receipt As GoodsReceipt, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertGoodsReceiptWithLinesAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertStockBatchesAndMovementsAsync(tx As IPurchasingTransaction, batches As IReadOnlyList(Of StockBatchInsertDto), movements As IReadOnlyList(Of StockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertStockBatchesAndMovementsAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateProductRetailPriceAsync(tx As IPurchasingTransaction, productId As Integer, newRetailPrice As Decimal, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.UpdateProductRetailPriceAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertProductPriceHistoryAsync(tx As IPurchasingTransaction, entry As ProductPriceHistoryInsertDto, Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertProductPriceHistoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertPriceChangeAlertsAsync(tx As IPurchasingTransaction, alerts As IReadOnlyList(Of PriceChangeAlert), Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertPriceChangeAlertsAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetPriceChangeAlertsAsync(Optional unacknowledgedOnly As Boolean = True, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PriceChangeAlert)) Implements IPurchaseOrderIntakeStore.GetPriceChangeAlertsAsync
                Return Task.FromResult(Alerts)
            End Function
            Public Function AcknowledgePriceAlertAsync(tx As IPurchasingTransaction, alertId As Integer, acknowledgedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.AcknowledgePriceAlertAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertAccountsPayableAsync(tx As IPurchasingTransaction, entry As AccountsPayableEntry, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertAccountsPayableAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetAccountsPayableAsync(filterMode As AccountsPayableFilter, manilaTodayStartUtc As DateTime, Optional vendorId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayableEntry)) Implements IPurchaseOrderIntakeStore.GetAccountsPayableAsync
                Return Task.FromResult(OverdueEntries)
            End Function
            Public Function GetAccountsPayableByIdForUpdateAsync(tx As IPurchasingTransaction, apId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of AccountsPayableEntry) Implements IPurchaseOrderIntakeStore.GetAccountsPayableByIdForUpdateAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateAccountsPayableSettlementAsync(tx As IPurchasingTransaction, apId As Integer, newAmountPaid As Decimal, newBalance As Decimal, isPaid As Boolean, notes As String, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.UpdateAccountsPayableSettlementAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertAccountsPayablePaymentAsync(tx As IPurchasingTransaction, payment As AccountsPayablePayment, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertAccountsPayablePaymentAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetAccountsPayablePaymentsAsync(apId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayablePayment)) Implements IPurchaseOrderIntakeStore.GetAccountsPayablePaymentsAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetApAgingSnapshotAsync(asOfUtcExclusive As DateTime, Optional vendorId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ApAgingRowDto)) Implements IPurchaseOrderIntakeStore.GetApAgingSnapshotAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertJournalEntryAsync(tx As IPurchasingTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertJournalEntryAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetDashboardSummaryAsync(manilaTodayStartUtc As DateTime, sixMonthWindowStartUtc As DateTime, topVendorsLimit As Integer, Optional ct As CancellationToken = Nothing) As Task(Of PurchasingDashboardSummaryDto) Implements IPurchaseOrderIntakeStore.GetDashboardSummaryAsync
                Return Task.FromResult(DashboardSummary)
            End Function
            Public Function InsertActivityLogAsync(tx As IPurchasingTransaction, entry As VISTA.Shared.Security.ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertActivityLogAsync
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class StubReorderStore
            Implements IReorderStore
            Public Property Suggestions As IReadOnlyList(Of ReorderSuggestion) = Array.Empty(Of ReorderSuggestion)()
            Public Property RestockRequests As IReadOnlyList(Of RestockRequest) = Array.Empty(Of RestockRequest)()
            Public Property StockLevels As IReadOnlyList(Of CurrentStockDto) = Array.Empty(Of CurrentStockDto)()
            Public Property SuggestionsInserted As Boolean

            Public Function ExecuteUnderReorderLockAsync(Of T)(lockName As String, timeoutSeconds As Integer, work As Func(Of CancellationToken, Task(Of T)), Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IReorderStore.ExecuteUnderReorderLockAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetCurrentStockLevelsAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CurrentStockDto)) Implements IReorderStore.GetCurrentStockLevelsAsync
                Return Task.FromResult(StockLevels)
            End Function
            Public Function GetAllReorderConfigsByProductAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ReorderConfig)) Implements IReorderStore.GetAllReorderConfigsByProductAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, ReorderConfig))(New Dictionary(Of Integer, ReorderConfig)())
            End Function
            Public Function GetConfigurationGridRowsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderConfig)) Implements IReorderStore.GetConfigurationGridRowsAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetActiveCatalogVendorOptionsAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, IReadOnlyList(Of CatalogVendorOptionDto))) Implements IReorderStore.GetActiveCatalogVendorOptionsAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetLatestSuggestionsByProductAsync(tx As IPurchasingTransaction, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ReorderSuggestion)) Implements IReorderStore.GetLatestSuggestionsByProductAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetOpenConvertedPoIdsAsync(tx As IPurchasingTransaction, poIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlySet(Of Integer)) Implements IReorderStore.GetOpenConvertedPoIdsAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetSuggestionsAsync(Optional statusFilter As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderSuggestion)) Implements IReorderStore.GetSuggestionsAsync
                Return Task.FromResult(Suggestions)
            End Function
            Public Function GetSuggestionByIdForUpdateAsync(tx As IPurchasingTransaction, suggestionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of ReorderSuggestion) Implements IReorderStore.GetSuggestionByIdForUpdateAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertSuggestionsAsync(tx As IPurchasingTransaction, suggestions As IReadOnlyList(Of ReorderSuggestion), Optional ct As CancellationToken = Nothing) As Task Implements IReorderStore.InsertSuggestionsAsync
                SuggestionsInserted = True
                Throw New NotImplementedException()
            End Function
            Public Function MarkSuggestionAcceptedAsync(tx As IPurchasingTransaction, suggestionId As Integer, convertedPoId As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkSuggestionAcceptedAsync
                Throw New NotImplementedException()
            End Function
            Public Function MarkSuggestionDismissedAsync(tx As IPurchasingTransaction, suggestionId As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkSuggestionDismissedAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpsertReorderConfigAsync(tx As IPurchasingTransaction, config As ReorderConfig, expectedRowVersion As ULong?, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.UpsertReorderConfigAsync
                Throw New NotImplementedException()
            End Function
            Public Function SyncProductMinimumThresholdAsync(tx As IPurchasingTransaction, productId As Integer, minimumThreshold As Integer, modifiedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IReorderStore.SyncProductMinimumThresholdAsync
                Return Task.CompletedTask
            End Function
            Public Function GetNetPosSales30DaysAsync(windowStartUtc As DateTime, windowEndUtcExclusive As DateTime, Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IReorderStore.GetNetPosSales30DaysAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, Integer))(New Dictionary(Of Integer, Integer)())
            End Function
            Public Function GetOnOrderQuantitiesByProductAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IReorderStore.GetOnOrderQuantitiesByProductAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, Integer))(New Dictionary(Of Integer, Integer)())
            End Function
            Public Function GetExpiringStockByProductAsync(manilaTodayStartUtc As DateTime, Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of (ProductId As Integer, QuantityRemaining As Integer, ExpiryDate As DateTime))) Implements IReorderStore.GetExpiringStockByProductAsync
                Return Task.FromResult(Of IReadOnlyList(Of (ProductId As Integer, QuantityRemaining As Integer, ExpiryDate As DateTime)))(Array.Empty(Of (ProductId As Integer, QuantityRemaining As Integer, ExpiryDate As DateTime))())
            End Function
            Public Function GetRestockRequestsAsync(Optional statusFilter As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest)) Implements IReorderStore.GetRestockRequestsAsync
                If String.IsNullOrWhiteSpace(statusFilter) Then
                    Return Task.FromResult(RestockRequests)
                End If
                Return Task.FromResult(Of IReadOnlyList(Of RestockRequest))(RestockRequests.Where(Function(r) String.Equals(r.Status, statusFilter, StringComparison.Ordinal)).ToList())
            End Function
            Public Function GetRestockRequestsByIdsForUpdateAsync(tx As IPurchasingTransaction, requestIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest)) Implements IReorderStore.GetRestockRequestsByIdsForUpdateAsync
                Throw New NotImplementedException()
            End Function
            Public Function MarkRestockRequestsConvertedAsync(tx As IPurchasingTransaction, requestIds As IReadOnlyList(Of Integer), convertedPoId As Integer, reviewedBy As String, utcNow As DateTime, reviewNotes As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkRestockRequestsConvertedAsync
                Throw New NotImplementedException()
            End Function
            Public Function DismissRestockRequestAsync(tx As IPurchasingTransaction, requestId As Integer, expectedRowVersion As ULong, reviewedBy As String, utcNow As DateTime, reviewNotes As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.DismissRestockRequestAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetSuggestionsByIdsForUpdateAsync(tx As IPurchasingTransaction, suggestionIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderSuggestion)) Implements IReorderStore.GetSuggestionsByIdsForUpdateAsync
                Throw New NotImplementedException()
            End Function
            Public Function MarkSuggestionsAcceptedAsync(tx As IPurchasingTransaction, suggestionIds As IReadOnlyList(Of Integer), convertedPoId As Integer, modifiedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkSuggestionsAcceptedAsync
                Throw New NotImplementedException()
            End Function
        End Class
    End Class
End Namespace
