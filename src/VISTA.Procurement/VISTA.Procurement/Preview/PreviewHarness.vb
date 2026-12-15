#If DEBUG Then
Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Repositories
Imports VISTA.Procurement.Services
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

        Private NotInheritable Class PreviewPurchasingTx
            Implements IPurchasingTransaction

            Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
                Return ValueTask.CompletedTask
            End Function
        End Class

        Private NotInheritable Class PreviewPurchasingTransactionRunner
            Implements IPurchasingTransactionRunner

            Public Async Function RunInTransactionAsync(Of T)(
                work As Func(Of IPurchasingTransaction, CancellationToken, Task(Of T)),
                Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IPurchasingTransactionRunner.RunInTransactionAsync

                Return Await work(New PreviewPurchasingTx(), ct)
            End Function

            Public Function RunInTransactionAsync(
                work As Func(Of IPurchasingTransaction, CancellationToken, Task),
                Optional ct As CancellationToken = Nothing) As Task Implements IPurchasingTransactionRunner.RunInTransactionAsync

                Return work(New PreviewPurchasingTx(), ct)
            End Function
        End Class

        Private NotInheritable Class PreviewVendorCatalogStore
            Implements IVendorCatalogStore

            Public Function GetVendorsAsync(includeDeleted As Boolean, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Vendor)) Implements IVendorCatalogStore.GetVendorsAsync
                Dim list As IReadOnlyList(Of Vendor) = New Vendor() {
                    New Vendor() With {.Id = 1, .Name = "AgriChem Supplies", .ContactPerson = "Juan dela Cruz", .Phone = "09171234567", .Email = "sales@agrichemsupplies.ph", .Address = "National Highway, Bukidnon", .DefaultLeadTimeDays = 5, .RowVersion = 1UL},
                    New Vendor() With {.Id = 2, .Name = "FarmFresh Seeds Corp.", .ContactPerson = "Maria Santos", .Phone = "09189876543", .Email = "orders@farmfreshseeds.ph", .Address = "Davao City", .DefaultLeadTimeDays = 7, .RowVersion = 1UL}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetVendorByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Vendor) Implements IVendorCatalogStore.GetVendorByIdAsync
                Return Task.FromResult(New Vendor() With {.Id = id, .Name = "AgriChem Supplies", .ContactPerson = "Juan dela Cruz", .Phone = "09171234567", .Email = "sales@agrichemsupplies.ph", .Address = "National Highway, Bukidnon", .DefaultLeadTimeDays = 5, .RowVersion = 1UL})
            End Function

            Public Function HasOpenPurchaseOrdersAsync(tx As IPurchasingTransaction, vendorId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IVendorCatalogStore.HasOpenPurchaseOrdersAsync
                Return Task.FromResult(False)
            End Function

            Public Function HasUnpaidPayablesAsync(tx As IPurchasingTransaction, vendorId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IVendorCatalogStore.HasUnpaidPayablesAsync
                Return Task.FromResult(False)
            End Function

            Public Function InsertVendorAsync(tx As IPurchasingTransaction, vendor As Vendor, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.InsertVendorAsync
                Return Task.FromResult(1)
            End Function

            Public Function UpdateVendorAsync(tx As IPurchasingTransaction, vendor As Vendor, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.UpdateVendorAsync
                Return Task.FromResult(1)
            End Function

            Public Function SoftDeleteVendorAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.SoftDeleteVendorAsync
                Return Task.FromResult(1)
            End Function

            Public Function RestoreVendorAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.RestoreVendorAsync
                Return Task.FromResult(1)
            End Function

            Public Function GetCatalogByVendorAsync(vendorId As Integer, includeDeleted As Boolean, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VendorProduct)) Implements IVendorCatalogStore.GetCatalogByVendorAsync
                Dim list As IReadOnlyList(Of VendorProduct) = Array.Empty(Of VendorProduct)()
                Return Task.FromResult(list)
            End Function

            Public Function GetCatalogEntryByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct) Implements IVendorCatalogStore.GetCatalogEntryByIdAsync
                Return Task.FromResult(CType(Nothing, VendorProduct))
            End Function

            Public Function GetActiveCatalogEntryAsync(tx As IPurchasingTransaction, vendorId As Integer, productId As Integer, Optional lockMode As RowLockMode = RowLockMode.Share, Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct) Implements IVendorCatalogStore.GetActiveCatalogEntryAsync
                Return Task.FromResult(CType(Nothing, VendorProduct))
            End Function

            Public Function GetActiveProductsLookupAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductLookupDto)) Implements IVendorCatalogStore.GetActiveProductsLookupAsync
                Dim list As IReadOnlyList(Of ProductLookupDto) = New ProductLookupDto() {
                    New ProductLookupDto() With {.Id = 1, .Sku = "FERT-001", .Name = "Complete Fertilizer 14-14-14", .DefaultVatTreatment = VatTreatment.Vatable, .RetailPrice = 1344D, .Unit = "bag"},
                    New ProductLookupDto() With {.Id = 11, .Sku = "SEED-001", .Name = "Hybrid Rice RC222", .DefaultVatTreatment = VatTreatment.Exempt, .HasExpiry = True, .RetailPrice = 1950D, .Unit = "kg"}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetActiveProductsByIdsAsync(tx As IPurchasingTransaction, sortedProductIds As IReadOnlyList(Of Integer), Optional lockMode As RowLockMode = RowLockMode.Share, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ProductLookupDto)) Implements IVendorCatalogStore.GetActiveProductsByIdsAsync
                Dim dict As IReadOnlyDictionary(Of Integer, ProductLookupDto) = New Dictionary(Of Integer, ProductLookupDto)()
                Return Task.FromResult(dict)
            End Function

            Public Function InsertCatalogEntryAsync(tx As IPurchasingTransaction, entry As VendorProduct, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.InsertCatalogEntryAsync
                Return Task.FromResult(1)
            End Function

            Public Function UpdateCatalogEntryAsync(tx As IPurchasingTransaction, id As Integer, lastUnitCost As Decimal, notes As String, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.UpdateCatalogEntryAsync
                Return Task.FromResult(1)
            End Function

            Public Function SoftDeleteCatalogEntryAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.SoftDeleteCatalogEntryAsync
                Return Task.FromResult(1)
            End Function

            Public Function RestoreCatalogEntryAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.RestoreCatalogEntryAsync
                Return Task.FromResult(1)
            End Function

            Public Function UpsertActiveCatalogCostsAsync(tx As IPurchasingTransaction, vendorId As Integer, items As IReadOnlyList(Of CatalogIntakeUpsertItem), user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IVendorCatalogStore.UpsertActiveCatalogCostsAsync
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class PreviewPurchaseOrderIntakeStore
            Implements IPurchaseOrderIntakeStore

            Public Function AllocateNextSequenceAsync(tx As IPurchasingTransaction, prefix As String, manilaYear As Integer, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of String) Implements IPurchaseOrderIntakeStore.AllocateNextSequenceAsync
                Return Task.FromResult($"{prefix}-{manilaYear}-0001")
            End Function

            Public Function GetPurchaseOrdersAsync(Optional status As PurchaseOrderStatus? = Nothing, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PurchaseOrder)) Implements IPurchaseOrderIntakeStore.GetPurchaseOrdersAsync
                Dim list As IReadOnlyList(Of PurchaseOrder) = Array.Empty(Of PurchaseOrder)()
                Return Task.FromResult(list)
            End Function

            Public Function GetPurchaseOrderByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockForUpdate As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder) Implements IPurchaseOrderIntakeStore.GetPurchaseOrderByIdAsync
                Return Task.FromResult(CType(Nothing, PurchaseOrder))
            End Function

            Public Function InsertPurchaseOrderWithLinesAsync(tx As IPurchasingTransaction, po As PurchaseOrder, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertPurchaseOrderWithLinesAsync
                Return Task.FromResult(1)
            End Function

            Public Function UpdateDraftPurchaseOrderWithLinesAsync(tx As IPurchasingTransaction, po As PurchaseOrder, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.UpdateDraftPurchaseOrderWithLinesAsync
                Return Task.FromResult(1)
            End Function

            Public Function TransitionPurchaseOrderStatusAsync(tx As IPurchasingTransaction, poId As Integer, expectedStatus As PurchaseOrderStatus, newStatus As PurchaseOrderStatus, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.TransitionPurchaseOrderStatusAsync
                Return Task.FromResult(1)
            End Function

            Public Function SoftDeleteDraftPurchaseOrderAsync(tx As IPurchasingTransaction, poId As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.SoftDeleteDraftPurchaseOrderAsync
                Return Task.FromResult(1)
            End Function

            Public Function GetVatConfigurationAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot) Implements IPurchaseOrderIntakeStore.GetVatConfigurationAsync
                Return Task.FromResult(New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = 0.12D})
            End Function

            Public Function IsManilaPeriodOpenAsync(tx As IPurchasingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.IsManilaPeriodOpenAsync
                Return Task.FromResult(True)
            End Function

            Public Function GetOpenManilaPeriodIdAsync(tx As IPurchasingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IPurchaseOrderIntakeStore.GetOpenManilaPeriodIdAsync
                Return Task.FromResult(Of Integer?)(1)
            End Function

            Public Function HasFiledVatReturnAsync(tx As IPurchasingTransaction, manilaYear As Integer, manilaMonth As Integer, manilaQuarter As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.HasFiledVatReturnAsync
                Return Task.FromResult(False)
            End Function

            Public Function InsertGoodsReceiptWithLinesAsync(tx As IPurchasingTransaction, receipt As GoodsReceipt, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertGoodsReceiptWithLinesAsync
                Return Task.FromResult(1)
            End Function

            Public Function InsertStockBatchesAndMovementsAsync(tx As IPurchasingTransaction, batches As IReadOnlyList(Of StockBatchInsertDto), movements As IReadOnlyList(Of StockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertStockBatchesAndMovementsAsync
                Return Task.CompletedTask
            End Function

            Public Function UpdateProductRetailPriceAsync(tx As IPurchasingTransaction, productId As Integer, newRetailPrice As Decimal, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.UpdateProductRetailPriceAsync
                Return Task.FromResult(1)
            End Function

            Public Function InsertProductPriceHistoryAsync(tx As IPurchasingTransaction, entry As ProductPriceHistoryInsertDto, Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertProductPriceHistoryAsync
                Return Task.CompletedTask
            End Function

            Public Function InsertPriceChangeAlertsAsync(tx As IPurchasingTransaction, alerts As IReadOnlyList(Of PriceChangeAlert), Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertPriceChangeAlertsAsync
                Return Task.CompletedTask
            End Function

            Public Function GetPriceChangeAlertsAsync(Optional unacknowledgedOnly As Boolean = True, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PriceChangeAlert)) Implements IPurchaseOrderIntakeStore.GetPriceChangeAlertsAsync
                Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
                Dim list As IReadOnlyList(Of PriceChangeAlert) = New PriceChangeAlert() {
                    New PriceChangeAlert() With {.Id = 1, .ProductName = "Complete Fertilizer 14-14-14", .VendorName = "AgriChem Supplies", .PreviousUnitCost = 1050D, .NewUnitCost = 1120D, .ChangePercent = 6.67D, .ChangeDirection = "Increase", .CreatedAt = nowUtc.AddDays(-1)},
                    New PriceChangeAlert() With {.Id = 2, .ProductName = "Hybrid Rice RC222", .VendorName = "FarmFresh Seeds Corp.", .PreviousUnitCost = 1050D, .NewUnitCost = 1000D, .ChangePercent = 4.76D, .ChangeDirection = "Decrease", .CreatedAt = nowUtc}
                }
                Return Task.FromResult(list)
            End Function

            Public Function AcknowledgePriceAlertAsync(tx As IPurchasingTransaction, alertId As Integer, acknowledgedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.AcknowledgePriceAlertAsync
                Return Task.FromResult(1)
            End Function

            Public Function InsertAccountsPayableAsync(tx As IPurchasingTransaction, entry As AccountsPayableEntry, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertAccountsPayableAsync
                Return Task.FromResult(1)
            End Function

            Public Function GetAccountsPayableAsync(filterMode As AccountsPayableFilter, manilaTodayStartUtc As DateTime, Optional vendorId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayableEntry)) Implements IPurchaseOrderIntakeStore.GetAccountsPayableAsync
                Dim list As IReadOnlyList(Of AccountsPayableEntry) = Array.Empty(Of AccountsPayableEntry)()
                Return Task.FromResult(list)
            End Function

            Public Function GetAccountsPayableByIdForUpdateAsync(tx As IPurchasingTransaction, apId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of AccountsPayableEntry) Implements IPurchaseOrderIntakeStore.GetAccountsPayableByIdForUpdateAsync
                Return Task.FromResult(CType(Nothing, AccountsPayableEntry))
            End Function

            Public Function UpdateAccountsPayableSettlementAsync(tx As IPurchasingTransaction, apId As Integer, newAmountPaid As Decimal, newBalance As Decimal, isPaid As Boolean, notes As String, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.UpdateAccountsPayableSettlementAsync
                Return Task.FromResult(1)
            End Function

            Public Function InsertAccountsPayablePaymentAsync(tx As IPurchasingTransaction, payment As AccountsPayablePayment, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertAccountsPayablePaymentAsync
                Return Task.FromResult(1)
            End Function

            Public Function GetAccountsPayablePaymentsAsync(apId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayablePayment)) Implements IPurchaseOrderIntakeStore.GetAccountsPayablePaymentsAsync
                Dim list As IReadOnlyList(Of AccountsPayablePayment) = Array.Empty(Of AccountsPayablePayment)()
                Return Task.FromResult(list)
            End Function

            Public Function GetApAgingSnapshotAsync(asOfUtcExclusive As DateTime, Optional vendorId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ApAgingRowDto)) Implements IPurchaseOrderIntakeStore.GetApAgingSnapshotAsync
                Dim list As IReadOnlyList(Of ApAgingRowDto) = Array.Empty(Of ApAgingRowDto)()
                Return Task.FromResult(list)
            End Function

            Public Function InsertJournalEntryAsync(tx As IPurchasingTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertJournalEntryAsync
                Return Task.FromResult(1)
            End Function

            Public Function GetDashboardSummaryAsync(manilaTodayStartUtc As DateTime, sixMonthWindowStartUtc As DateTime, topVendorsLimit As Integer, Optional ct As CancellationToken = Nothing) As Task(Of PurchasingDashboardSummaryDto) Implements IPurchaseOrderIntakeStore.GetDashboardSummaryAsync
                Return Task.FromResult(New PurchasingDashboardSummaryDto())
            End Function

            Public Function InsertActivityLogAsync(tx As IPurchasingTransaction, entry As VISTA.Shared.Security.ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertActivityLogAsync
                Return Task.CompletedTask
            End Function

            Public Function CancelSubmittedPurchaseOrderAsync(tx As IPurchasingTransaction, poId As Integer, expectedRowVersion As ULong, cancelledBy As String, cancelledAtUtc As DateTime, reason As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.CancelSubmittedPurchaseOrderAsync
                Return Task.FromResult(1)
            End Function

            Public Function HasGoodsReceiptsForPoAsync(tx As IPurchasingTransaction, poId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.HasGoodsReceiptsForPoAsync
                Return Task.FromResult(False)
            End Function
        End Class

        Private NotInheritable Class PreviewReorderStore
            Implements IReorderStore

            Public Async Function ExecuteUnderReorderLockAsync(Of T)(lockName As String, timeoutSeconds As Integer, work As Func(Of CancellationToken, Task(Of T)), Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IReorderStore.ExecuteUnderReorderLockAsync
                Return Await work(ct)
            End Function

            Public Function GetCurrentStockLevelsAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CurrentStockDto)) Implements IReorderStore.GetCurrentStockLevelsAsync
                Dim list As IReadOnlyList(Of CurrentStockDto) = Array.Empty(Of CurrentStockDto)()
                Return Task.FromResult(list)
            End Function

            Public Function GetAllReorderConfigsByProductAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ReorderConfig)) Implements IReorderStore.GetAllReorderConfigsByProductAsync
                Dim dict As IReadOnlyDictionary(Of Integer, ReorderConfig) = New Dictionary(Of Integer, ReorderConfig)()
                Return Task.FromResult(dict)
            End Function

            Public Function GetConfigurationGridRowsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderConfig)) Implements IReorderStore.GetConfigurationGridRowsAsync
                Dim list As IReadOnlyList(Of ReorderConfig) = Array.Empty(Of ReorderConfig)()
                Return Task.FromResult(list)
            End Function

            Public Function GetActiveCatalogVendorOptionsAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, IReadOnlyList(Of CatalogVendorOptionDto))) Implements IReorderStore.GetActiveCatalogVendorOptionsAsync
                Dim dict As IReadOnlyDictionary(Of Integer, IReadOnlyList(Of CatalogVendorOptionDto)) = New Dictionary(Of Integer, IReadOnlyList(Of CatalogVendorOptionDto))()
                Return Task.FromResult(dict)
            End Function

            Public Function GetLatestSuggestionsByProductAsync(tx As IPurchasingTransaction, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ReorderSuggestion)) Implements IReorderStore.GetLatestSuggestionsByProductAsync
                Dim dict As IReadOnlyDictionary(Of Integer, ReorderSuggestion) = New Dictionary(Of Integer, ReorderSuggestion)()
                Return Task.FromResult(dict)
            End Function

            Public Function GetOpenConvertedPoIdsAsync(tx As IPurchasingTransaction, poIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlySet(Of Integer)) Implements IReorderStore.GetOpenConvertedPoIdsAsync
                Dim s As IReadOnlySet(Of Integer) = New HashSet(Of Integer)()
                Return Task.FromResult(s)
            End Function

            Public Function GetSuggestionsAsync(Optional statusFilter As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderSuggestion)) Implements IReorderStore.GetSuggestionsAsync
                Dim list As IReadOnlyList(Of ReorderSuggestion) = Array.Empty(Of ReorderSuggestion)()
                Return Task.FromResult(list)
            End Function

            Public Function GetSuggestionByIdForUpdateAsync(tx As IPurchasingTransaction, suggestionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of ReorderSuggestion) Implements IReorderStore.GetSuggestionByIdForUpdateAsync
                Return Task.FromResult(CType(Nothing, ReorderSuggestion))
            End Function

            Public Function InsertSuggestionsAsync(tx As IPurchasingTransaction, suggestions As IReadOnlyList(Of ReorderSuggestion), Optional ct As CancellationToken = Nothing) As Task Implements IReorderStore.InsertSuggestionsAsync
                Return Task.CompletedTask
            End Function

            Public Function MarkSuggestionAcceptedAsync(tx As IPurchasingTransaction, suggestionId As Integer, convertedPoId As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkSuggestionAcceptedAsync
                Return Task.FromResult(1)
            End Function

            Public Function MarkSuggestionDismissedAsync(tx As IPurchasingTransaction, suggestionId As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkSuggestionDismissedAsync
                Return Task.FromResult(1)
            End Function

            Public Function UpsertReorderConfigAsync(tx As IPurchasingTransaction, config As ReorderConfig, expectedRowVersion As ULong?, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.UpsertReorderConfigAsync
                Return Task.FromResult(1)
            End Function

            Public Function SyncProductMinimumThresholdAsync(tx As IPurchasingTransaction, productId As Integer, minimumThreshold As Integer, modifiedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IReorderStore.SyncProductMinimumThresholdAsync
                Return Task.CompletedTask
            End Function

            Public Function GetNetPosSales30DaysAsync(windowStartUtc As DateTime, windowEndUtcExclusive As DateTime, Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IReorderStore.GetNetPosSales30DaysAsync
                Dim d As IReadOnlyDictionary(Of Integer, Integer) = New Dictionary(Of Integer, Integer)()
                Return Task.FromResult(d)
            End Function

            Public Function GetOnOrderQuantitiesByProductAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IReorderStore.GetOnOrderQuantitiesByProductAsync
                Dim d As IReadOnlyDictionary(Of Integer, Integer) = New Dictionary(Of Integer, Integer)()
                Return Task.FromResult(d)
            End Function

            Public Function GetExpiringStockByProductAsync(manilaTodayStartUtc As DateTime, Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of (ProductId As Integer, QuantityRemaining As Integer, ExpiryDate As DateTime))) Implements IReorderStore.GetExpiringStockByProductAsync
                Dim l As IReadOnlyList(Of (ProductId As Integer, QuantityRemaining As Integer, ExpiryDate As DateTime)) = Array.Empty(Of (ProductId As Integer, QuantityRemaining As Integer, ExpiryDate As DateTime))()
                Return Task.FromResult(l)
            End Function

            Public Function GetRestockRequestsAsync(Optional statusFilter As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest)) Implements IReorderStore.GetRestockRequestsAsync
                Dim l As IReadOnlyList(Of RestockRequest) = Array.Empty(Of RestockRequest)()
                Return Task.FromResult(l)
            End Function

            Public Function GetRestockRequestsByIdsForUpdateAsync(tx As IPurchasingTransaction, requestIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest)) Implements IReorderStore.GetRestockRequestsByIdsForUpdateAsync
                Dim l As IReadOnlyList(Of RestockRequest) = Array.Empty(Of RestockRequest)()
                Return Task.FromResult(l)
            End Function

            Public Function MarkRestockRequestsConvertedAsync(tx As IPurchasingTransaction, requestIds As IReadOnlyList(Of Integer), convertedPoId As Integer, reviewedBy As String, utcNow As DateTime, reviewNotes As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkRestockRequestsConvertedAsync
                Return Task.FromResult(0)
            End Function

            Public Function DismissRestockRequestAsync(tx As IPurchasingTransaction, requestId As Integer, expectedRowVersion As ULong, reviewedBy As String, utcNow As DateTime, reviewNotes As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.DismissRestockRequestAsync
                Return Task.FromResult(1)
            End Function

            Public Function GetSuggestionsByIdsForUpdateAsync(tx As IPurchasingTransaction, suggestionIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderSuggestion)) Implements IReorderStore.GetSuggestionsByIdsForUpdateAsync
                Dim l As IReadOnlyList(Of ReorderSuggestion) = Array.Empty(Of ReorderSuggestion)()
                Return Task.FromResult(l)
            End Function

            Public Function MarkSuggestionsAcceptedAsync(tx As IPurchasingTransaction, suggestionIds As IReadOnlyList(Of Integer), convertedPoId As Integer, modifiedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkSuggestionsAcceptedAsync
                Return Task.FromResult(0)
            End Function
        End Class

        Private Function CreatePreviewServices() As ProcurementServices
            Dim txRunner As New PreviewPurchasingTransactionRunner()
            Dim catalogStore As New PreviewVendorCatalogStore()
            Dim intakeStore As New PreviewPurchaseOrderIntakeStore()
            Dim reorderStore As New PreviewReorderStore()

            Return New ProcurementServices(
                New VendorService(txRunner, catalogStore),
                New VendorProductService(txRunner, catalogStore),
                New PurchaseOrderService(txRunner, intakeStore, catalogStore),
                New GoodsReceivingService(txRunner, intakeStore, catalogStore),
                New AccountsPayableService(txRunner, intakeStore),
                New ReorderService(txRunner, reorderStore, catalogStore, intakeStore))
        End Function

        Private Sub AwaitPreviewInitialLoad(form As Form)
            Dim loadTask As Task = Nothing
            Dim alertsDlg As PriceChangeAlertsDialog = TryCast(form, PriceChangeAlertsDialog)
            If alertsDlg IsNot Nothing Then loadTask = alertsDlg.InitialLoadTask

            If loadTask Is Nothing Then Return
            Dim sw As System.Diagnostics.Stopwatch = System.Diagnostics.Stopwatch.StartNew()
            While Not loadTask.IsCompleted AndAlso sw.ElapsedMilliseconds < 5000
                Application.DoEvents()
                Thread.Sleep(15)
            End While
        End Sub

        Private Function CreatePreviewForm(entry As PreviewBatchEntry) As Form
            Dim previewServices As ProcurementServices = CreatePreviewServices()
            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)

            Select Case entry.Key
                Case "LoginForm"
                    SessionContext.ClearSession()
                    Dim frm As New LoginForm("VISTA.Procurement")
                    frm.ApplyPreviewState(entry.State)
                    Return frm
                Case "ProcurementMainForm"
                    Return New ProcurementMainForm("p_clerk (Preview)", UserRole.ProcurementClerk)
                Case "ProcurementManagerShellForm"
                    Return New ProcurementManagerShellForm("manager (Preview)", UserRole.Manager)
                Case "ProcurementOwnerShellForm"
                    Return New ProcurementOwnerShellForm("owner (Preview)", UserRole.Owner)
                Case "PurchasingDashboardControl"
                    Return CreateHostedPreviewForm("Dashboard", UserRole.Manager)
                Case "PurchaseOrderListControl"
                    Dim stateArg As String = If(entry.Kind = PreviewKind.State, entry.State, Nothing)
                    Return CreateHostedPreviewForm("Purchase Orders", UserRole.Manager, stateArg)
                Case "GoodsReceivingControl"
                    Return CreateHostedPreviewForm("Receiving", UserRole.ProcurementClerk)
                Case "VendorDirectoryControl"
                    Return CreateHostedPreviewForm("Supplier Directory", UserRole.Manager)
                Case "VendorCatalogControl"
                    Return CreateHostedPreviewForm("Supplier Catalog", UserRole.Manager)
                Case "AccountsPayableControl"
                    Dim stateArg As String = If(entry.Kind = PreviewKind.State, entry.State, Nothing)
                    Return CreateHostedPreviewForm("Accounts Payable", UserRole.Manager, stateArg)
                Case "ReorderSuggestionsControl"
                    Return CreateHostedPreviewForm("Reorder Suggestions", UserRole.Manager)
                Case "SuppliersAndReorderCompositeControl"
                    Return CreateHostedPreviewForm("Suppliers & Reorder", UserRole.Manager)
                Case "PurchaseOrderEditorDialog"
                    Dim vendors As IReadOnlyList(Of Vendor) = previewServices.Vendors.GetAllAsync(False).GetAwaiter().GetResult()
                    Dim products As IReadOnlyList(Of ProductLookupDto) = previewServices.VendorProducts.GetActiveProductsLookupAsync().GetAwaiter().GetResult()
                    Dim draftPo As New PurchaseOrder() With {
                        .Id = 1,
                        .OrderNumber = "PO-2026-0001",
                        .VendorId = 1,
                        .ExpectedDeliveryDate = nowUtc.AddDays(5),
                        .Notes = "Deliver before noon at receiving dock",
                        .RowVersion = 1UL,
                        .Lines = New List(Of PurchaseOrderLine) From {
                            New PurchaseOrderLine() With {.Id = 1, .ProductId = 1, .ProductName = "Complete Fertilizer 14-14-14", .QuantityOrdered = 10, .UnitCost = 1050D},
                            New PurchaseOrderLine() With {.Id = 2, .ProductId = 11, .ProductName = "Hybrid Rice RC222", .QuantityOrdered = 8, .UnitCost = 1000D}
                        }
                    }
                    Return New PurchaseOrderEditorDialog(previewServices.PurchaseOrders, vendors, products, draftPo)
                Case "VendorEditorDialog"
                    Dim sampleVendor As New Vendor() With {
                        .Id = 1,
                        .Name = "AgriChem Supplies",
                        .ContactPerson = "Juan dela Cruz",
                        .Phone = "09171234567",
                        .Email = "sales@agrichemsupplies.ph",
                        .Address = "National Highway, Bukidnon",
                        .DefaultLeadTimeDays = 5,
                        .Notes = "Primary fertilizer & crop protection supplier",
                        .RowVersion = 1UL
                    }
                    Return New VendorEditorDialog(previewServices.Vendors, sampleVendor)
                Case "AddCatalogProductDialog"
                    Dim products As IReadOnlyList(Of ProductLookupDto) = previewServices.VendorProducts.GetActiveProductsLookupAsync().GetAwaiter().GetResult()
                    Return New AddCatalogProductDialog(previewServices.VendorProducts, 1, "AgriChem Supplies", products)
                Case "RecordPaymentDialog"
                    Dim apEntry As New AccountsPayableEntry() With {
                        .Id = 1,
                        .VendorId = 1,
                        .VendorName = "AgriChem Supplies",
                        .InvoiceNumber = "GR-2026-0001",
                        .OrderNumber = "PO-2026-0001",
                        .TotalAmount = 19200D,
                        .Balance = 19200D,
                        .RowVersion = 1UL
                    }
                    Return New RecordPaymentDialog(previewServices.AccountsPayable, apEntry)
                Case "ReorderConfigEditDialog"
                    Dim vendors As IReadOnlyList(Of Vendor) = previewServices.Vendors.GetAllAsync(False).GetAwaiter().GetResult()
                    Dim cfg As New ReorderConfig() With {
                        .Id = 1,
                        .ProductId = 1,
                        .ProductName = "Complete Fertilizer 14-14-14",
                        .PreferredVendorId = 1,
                        .MinimumThreshold = 20,
                        .DefaultOrderQuantity = 50,
                        .LeadTimeDays = 5,
                        .IsSeasonalItem = True,
                        .SeasonalMultiplier = 1.50D,
                        .IsActive = True,
                        .RowVersion = 1UL
                    }
                    Return New ReorderConfigEditDialog(previewServices.Reorder, cfg, vendors)
                Case "PriceChangeAlertsDialog"
                    SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
                    Return New PriceChangeAlertsDialog(previewServices.GoodsReceiving)
                Case "ReorderToPoDialog"
                    Dim vendors As IReadOnlyList(Of Vendor) = previewServices.Vendors.GetAllAsync(False).GetAwaiter().GetResult()
                    Dim rtpDlg As New ReorderToPoDialog(Nothing, Nothing, vendors)
                    rtpDlg.LoadPreviewSampleData()
                    Return rtpDlg
                Case "CancelPurchaseOrderDialog"
                    Dim subPo As New PurchaseOrder() With {
                        .Id = 2, .OrderNumber = "PO-2026-0002", .VendorName = "AgriChem Supplies", .TotalAmount = 10500D, .Status = PurchaseOrderStatus.Submitted, .RowVersion = 1UL
                    }
                    Return New CancelPurchaseOrderDialog(Nothing, subPo)
                Case "VendorReturnDialog"
                    Dim recPo As New PurchaseOrder() With {
                        .Id = 3, .OrderNumber = "PO-2026-0003", .VendorName = "AgriChem Supplies", .TotalAmount = 10500D, .Status = PurchaseOrderStatus.Received, .RowVersion = 1UL
                    }
                    Dim vrDlg As New VendorReturnDialog(Nothing, recPo)
                    vrDlg.LoadPreviewSampleData()
                    Return vrDlg
                Case "VendorReturnHistoryDialog"
                    Dim vrhDlg As New VendorReturnHistoryDialog(Nothing, Nothing, Nothing, UserRole.Manager)
                    vrhDlg.LoadPreviewSampleData()
                    Return vrhDlg
                Case "ConcurrencyConflictForm"
                    Return New ConcurrencyConflictForm()
                Case "SessionTimeoutWarningForm"
                    Return New SessionTimeoutWarningForm()
                Case Else
                    Throw New ArgumentException($"Unknown preview screen '{entry.Key}'.")
            End Select
        End Function

        Private Function CreateHostedPreviewForm(screenKey As String, role As UserRole, Optional previewState As String = Nothing) As Form
            SessionContext.InitializeSession(1, "preview", role, PermissionCodes.AllCodes)
            Return New ProcurementMainForm("preview", role, Nothing, Nothing, Nothing, Nothing, screenKey, Nothing, previewState)
        End Function
    End Module
End Namespace
#End If
