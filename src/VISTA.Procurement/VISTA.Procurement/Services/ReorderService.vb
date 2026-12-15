Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Procurement.Calculators
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class ReorderService
        Private Const ReorderLockName As String = "vista_pur_reorder_gen"
        Private Const ReorderLockTimeoutSeconds As Integer = 5

        Private ReadOnly _txRunner As IPurchasingTransactionRunner
        Private ReadOnly _reorderStore As IReorderStore
        Private ReadOnly _catalogStore As IVendorCatalogStore
        Private ReadOnly _intakeStore As IPurchaseOrderIntakeStore

        Public Sub New(
            txRunner As IPurchasingTransactionRunner,
            reorderStore As IReorderStore,
            catalogStore As IVendorCatalogStore,
            intakeStore As IPurchaseOrderIntakeStore)

            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If reorderStore Is Nothing Then Throw New ArgumentNullException(NameOf(reorderStore))
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            If intakeStore Is Nothing Then Throw New ArgumentNullException(NameOf(intakeStore))
            _txRunner = txRunner
            _reorderStore = reorderStore
            _catalogStore = catalogStore
            _intakeStore = intakeStore
        End Sub

        Public Function GetSuggestionsAsync(
            Optional statusFilter As String = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderSuggestion))

            ProcurementAccessGuard.AssertCanView()
            Return _reorderStore.GetSuggestionsAsync(statusFilter, ct)
        End Function

        Public Function GetConfigurationRowsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderConfig))
            ProcurementAccessGuard.AssertCanView()
            Return _reorderStore.GetConfigurationGridRowsAsync(ct)
        End Function

        Public Function GetRestockRequestsAsync(
            Optional statusFilter As String = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest))

            ProcurementAccessGuard.AssertCanView()
            Return _reorderStore.GetRestockRequestsAsync(statusFilter, ct)
        End Function

        Public Async Function GetLiveReorderAlertSummaryAsync(Optional ct As CancellationToken = Nothing) As Task(Of LiveReorderAlertSummaryDto)
            ProcurementAccessGuard.AssertCanView()

            Dim stockLevels = Await _reorderStore.GetCurrentStockLevelsAsync(Nothing, ct).ConfigureAwait(False)
            Dim configs = Await _reorderStore.GetAllReorderConfigsByProductAsync(Nothing, ct).ConfigureAwait(False)
            Dim pendingSuggestions = Await _reorderStore.GetSuggestionsAsync("Pending", ct).ConfigureAwait(False)
            Dim onOrderByProduct = Await _reorderStore.GetOnOrderQuantitiesByProductAsync(Nothing, ct).ConfigureAwait(False)
            Dim openRequests = Await _reorderStore.GetRestockRequestsAsync("Open", ct).ConfigureAwait(False)

            Dim pendingByProd As New HashSet(Of Integer)(pendingSuggestions.Select(Function(s) s.ProductId))
            Dim liveBreachCount As Integer = 0
            For Each stock As CurrentStockDto In stockLevels
                If pendingByProd.Contains(stock.ProductId) Then Continue For

                Dim cfg As ReorderConfig = Nothing
                configs.TryGetValue(stock.ProductId, cfg)
                If cfg IsNot Nothing AndAlso Not cfg.IsActive Then Continue For

                Dim onOrderQty As Integer = 0
                onOrderByProduct.TryGetValue(stock.ProductId, onOrderQty)
                If onOrderQty > 0 Then Continue For

                Dim baseMin As Integer = ReorderCalculator.ComputeBaseMinimum(cfg, stock.MinimumThreshold)
                Dim rop As Integer = ReorderCalculator.ComputeReorderPoint(baseMin, cfg)
                If ReorderCalculator.ShouldTriggerReorder(stock.CurrentQuantity, rop) Then
                    liveBreachCount += 1
                End If
            Next

            Return New LiveReorderAlertSummaryDto() With {
                .PendingSuggestionsCount = pendingSuggestions.Count,
                .LiveLowStockWithoutSuggestionCount = liveBreachCount,
                .OpenRestockRequestsCount = openRequests.Count,
                .CriticalRestockRequestsCount = openRequests.Where(Function(r) String.Equals(r.Urgency, "Critical", StringComparison.OrdinalIgnoreCase)).Count()
            }
        End Function

        Public Async Function GetCalculationBreakdownsAsync(
            productIds As IEnumerable(Of Integer),
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ReorderCalculationBreakdownDto))

            ProcurementAccessGuard.AssertCanView()
            Dim targetIds As New HashSet(Of Integer)(If(productIds, Array.Empty(Of Integer)()))
            Dim result As New Dictionary(Of Integer, ReorderCalculationBreakdownDto)()
            If targetIds.Count = 0 Then Return result

            Dim stockLevels = Await _reorderStore.GetCurrentStockLevelsAsync(Nothing, ct).ConfigureAwait(False)
            Dim configs = Await _reorderStore.GetAllReorderConfigsByProductAsync(Nothing, ct).ConfigureAwait(False)
            Dim vendorOptions = Await _reorderStore.GetActiveCatalogVendorOptionsAsync(Nothing, ct).ConfigureAwait(False)
            Dim onOrderByProduct = Await _reorderStore.GetOnOrderQuantitiesByProductAsync(Nothing, ct).ConfigureAwait(False)

            Dim manilaToday As Date = ManilaBusinessClock.TodayManila()
            Dim manilaTodayStartUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(manilaToday).StartUtc
            Dim windowStartUtc As DateTime = manilaTodayStartUtc.AddDays(-29)
            Dim windowEndUtcExclusive As DateTime = manilaTodayStartUtc.AddDays(1)
            Dim netSalesByProduct = Await _reorderStore.GetNetPosSales30DaysAsync(windowStartUtc, windowEndUtcExclusive, Nothing, ct).ConfigureAwait(False)
            Dim expiringBatches = Await _reorderStore.GetExpiringStockByProductAsync(manilaTodayStartUtc, Nothing, ct).ConfigureAwait(False)

            For Each stock As CurrentStockDto In stockLevels
                If Not targetIds.Contains(stock.ProductId) Then Continue For

                Dim cfg As ReorderConfig = Nothing
                configs.TryGetValue(stock.ProductId, cfg)

                Dim rawOpts As IReadOnlyList(Of CatalogVendorOptionDto) = Nothing
                vendorOptions.TryGetValue(stock.ProductId, rawOpts)
                Dim validOpts As List(Of CatalogVendorOptionDto) = If(rawOpts IsNot Nothing, rawOpts.Where(Function(o) o.LastUnitCost > 0D).ToList(), New List(Of CatalogVendorOptionDto)())
                Dim leadDays As Integer = If(cfg IsNot Nothing, cfg.LeadTimeDays, If(validOpts.Count > 0, validOpts.OrderBy(Function(o) o.LastUnitCost).First().DefaultLeadTimeDays, 7))

                Dim expiringCutoff As DateTime = manilaTodayStartUtc.AddDays(Math.Max(0, leadDays))
                Dim expiringQty As Integer = expiringBatches.Where(Function(b) b.ProductId = stock.ProductId AndAlso b.ExpiryDate < expiringCutoff).Sum(Function(b) b.QuantityRemaining)

                Dim onOrderQty As Integer = 0
                onOrderByProduct.TryGetValue(stock.ProductId, onOrderQty)

                Dim netSold30d As Integer = 0
                netSalesByProduct.TryGetValue(stock.ProductId, netSold30d)
                Dim avgDaily As Decimal = Math.Round(CDec(Math.Max(0, netSold30d)) / 30D, 4, MidpointRounding.ToEven)
                Dim baseMin As Integer = ReorderCalculator.ComputeBaseMinimum(cfg, stock.MinimumThreshold)

                result(stock.ProductId) = ReorderCalculator.ComputeDemandDrivenBreakdown(
                    stock.ProductId,
                    stock.ProductName,
                    stock.CurrentQuantity,
                    expiringQty,
                    onOrderQty,
                    avgDaily,
                    leadDays,
                    baseMin,
                    cfg)
            Next

            Return result
        End Function

        Public Function GenerateSuggestionsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderSuggestion))
            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.PUR_REORDER_GENERATE,
                UserRole.ProcurementClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            Return _reorderStore.ExecuteUnderReorderLockAsync(
                ReorderLockName,
                ReorderLockTimeoutSeconds,
                Function(lockCt As CancellationToken) As Task(Of IReadOnlyList(Of ReorderSuggestion))
                    Return _txRunner.RunInTransactionAsync(
                        Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of IReadOnlyList(Of ReorderSuggestion))
                            Dim stockLevels As IReadOnlyList(Of CurrentStockDto) = Await _reorderStore.GetCurrentStockLevelsAsync(tx, txCt).ConfigureAwait(False)
                            Dim configs As IReadOnlyDictionary(Of Integer, ReorderConfig) = Await _reorderStore.GetAllReorderConfigsByProductAsync(tx, txCt).ConfigureAwait(False)
                            Dim vendorOptions As IReadOnlyDictionary(Of Integer, IReadOnlyList(Of CatalogVendorOptionDto)) =
                                Await _reorderStore.GetActiveCatalogVendorOptionsAsync(tx, txCt).ConfigureAwait(False)
                            Dim latestSuggestions As IReadOnlyDictionary(Of Integer, ReorderSuggestion) =
                                Await _reorderStore.GetLatestSuggestionsByProductAsync(tx, txCt).ConfigureAwait(False)

                            Dim convertedPoIds As List(Of Integer) = latestSuggestions.Values _
                                .Where(Function(s) s.ConvertedToPOId.HasValue) _
                                .Select(Function(s) s.ConvertedToPOId.Value) _
                                .Distinct() _
                                .ToList()
                            Dim openPoIds As IReadOnlySet(Of Integer) = Await _reorderStore.GetOpenConvertedPoIdsAsync(tx, convertedPoIds, txCt).ConfigureAwait(False)

                            Dim manilaToday As Date = ManilaBusinessClock.TodayManila()
                            Dim manilaTodayStartUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(manilaToday).StartUtc
                            Dim windowStartUtc As DateTime = manilaTodayStartUtc.AddDays(-29)
                            Dim windowEndUtcExclusive As DateTime = manilaTodayStartUtc.AddDays(1)
                            Dim netSalesByProduct = Await _reorderStore.GetNetPosSales30DaysAsync(windowStartUtc, windowEndUtcExclusive, tx, txCt).ConfigureAwait(False)
                            Dim onOrderByProduct = Await _reorderStore.GetOnOrderQuantitiesByProductAsync(tx, txCt).ConfigureAwait(False)
                            Dim expiringBatches = Await _reorderStore.GetExpiringStockByProductAsync(manilaTodayStartUtc, tx, txCt).ConfigureAwait(False)

                            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                            Dim user As String = SessionContext.CurrentUsername
                            Dim created As New List(Of ReorderSuggestion)()

                            For Each stock As CurrentStockDto In stockLevels
                                Dim config As ReorderConfig = Nothing
                                configs.TryGetValue(stock.ProductId, config)

                                If config IsNot Nothing AndAlso Not config.IsActive Then
                                    Continue For
                                End If

                                Dim rawOptions As IReadOnlyList(Of CatalogVendorOptionDto) = Nothing
                                If Not vendorOptions.TryGetValue(stock.ProductId, rawOptions) OrElse rawOptions Is Nothing Then
                                    Continue For
                                End If

                                Dim options As List(Of CatalogVendorOptionDto) = rawOptions.Where(Function(o) o.LastUnitCost > 0D).ToList()
                                If options.Count = 0 Then
                                    Continue For
                                End If

                                Dim chosenVendor As CatalogVendorOptionDto = SelectPreferredVendor(config, options)
                                Dim leadDays As Integer = If(config IsNot Nothing, config.LeadTimeDays, chosenVendor.DefaultLeadTimeDays)
                                Dim expiringCutoff As DateTime = manilaTodayStartUtc.AddDays(Math.Max(0, leadDays))
                                Dim expiringQty As Integer = expiringBatches _
                                    .Where(Function(b) b.ProductId = stock.ProductId AndAlso b.ExpiryDate < expiringCutoff) _
                                    .Sum(Function(b) b.QuantityRemaining)

                                Dim onOrderQty As Integer = 0
                                onOrderByProduct.TryGetValue(stock.ProductId, onOrderQty)

                                Dim netSold30d As Integer = 0
                                netSalesByProduct.TryGetValue(stock.ProductId, netSold30d)
                                Dim avgDaily As Decimal = Math.Round(CDec(Math.Max(0, netSold30d)) / 30D, 4, MidpointRounding.ToEven)
                                Dim baseMin As Integer = ReorderCalculator.ComputeBaseMinimum(config, stock.MinimumThreshold)

                                Dim breakdown As ReorderCalculationBreakdownDto = ReorderCalculator.ComputeDemandDrivenBreakdown(
                                    stock.ProductId,
                                    stock.ProductName,
                                    stock.CurrentQuantity,
                                    expiringQty,
                                    onOrderQty,
                                    avgDaily,
                                    leadDays,
                                    baseMin,
                                    config)

                                If Not breakdown.ShouldTrigger Then
                                    Continue For
                                End If

                                Dim latest As ReorderSuggestion = Nothing
                                latestSuggestions.TryGetValue(stock.ProductId, latest)
                                If ReorderCalculator.ShouldSuppressSuggestion(stock.CurrentQuantity, latest, openPoIds) Then
                                    Continue For
                                End If

                                Dim clampedCurrentStock As Integer = CInt(Math.Max(CLng(Integer.MinValue), Math.Min(CLng(Integer.MaxValue), stock.CurrentQuantity)))

                                created.Add(New ReorderSuggestion() With {
                                    .ProductId = stock.ProductId,
                                    .ProductName = stock.ProductName,
                                    .CurrentStock = clampedCurrentStock,
                                    .ReorderPoint = breakdown.ReorderPoint,
                                    .SuggestedQuantity = breakdown.SuggestedQuantity,
                                    .PreferredVendorId = chosenVendor.VendorId,
                                    .PreferredVendorName = chosenVendor.VendorName,
                                    .EstimatedLeadTimeDays = leadDays,
                                    .IsSeasonalAdjusted = (config IsNot Nothing AndAlso config.IsSeasonalItem AndAlso config.SeasonalMultiplier > 1.0D),
                                    .Status = "Pending",
                                    .ConvertedToPOId = Nothing,
                                    .CreatedBy = user,
                                    .CreatedAt = utcNow
                                })
                            Next

                            If created.Count > 0 Then
                                Await _reorderStore.InsertSuggestionsAsync(tx, created, txCt).ConfigureAwait(False)
                            End If

                            Return DirectCast(created, IReadOnlyList(Of ReorderSuggestion))
                        End Function,
                        lockCt)
                End Function,
                ct)
        End Function

        Public Function AcceptSuggestionAsync(suggestionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)
            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_REORDER_MANAGE, UserRole.Manager, UserRole.SuperAdmin)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of PurchaseOrder)
                    Dim suggestion As ReorderSuggestion = Await _reorderStore.GetSuggestionByIdForUpdateAsync(tx, suggestionId, txCt).ConfigureAwait(False)
                    If suggestion Is Nothing Then
                        Throw New InvalidOperationException($"Reorder suggestion {suggestionId} was not found.")
                    End If
                    If Not String.Equals(suggestion.Status, "Pending", StringComparison.OrdinalIgnoreCase) Then
                        Throw New InvalidOperationException("Only Pending reorder suggestions can be accepted.")
                    End If
                    If Not suggestion.PreferredVendorId.HasValue Then
                        Throw New InvalidOperationException("Reorder suggestion has no preferred vendor assigned.")
                    End If

                    Dim vendorId As Integer = suggestion.PreferredVendorId.Value
                    Dim vendor As Vendor = Await _catalogStore.GetVendorByIdAsync(vendorId, tx, RowLockMode.Share, txCt).ConfigureAwait(False)
                    If vendor Is Nothing OrElse vendor.IsDeleted Then
                        Throw New InvalidOperationException($"Active preferred vendor {vendorId} was not found.")
                    End If

                    Dim products As IReadOnlyDictionary(Of Integer, ProductLookupDto) =
                        Await _catalogStore.GetActiveProductsByIdsAsync(tx, New Integer() {suggestion.ProductId}, RowLockMode.Share, txCt).ConfigureAwait(False)
                    Dim product As ProductLookupDto = Nothing
                    If Not products.TryGetValue(suggestion.ProductId, product) Then
                        Throw New InvalidOperationException($"Active product {suggestion.ProductId} was not found.")
                    End If

                    Dim catalogEntry As VendorProduct = Await _catalogStore.GetActiveCatalogEntryAsync(tx, vendorId, product.Id, RowLockMode.Share, txCt).ConfigureAwait(False)
                    If catalogEntry Is Nothing OrElse catalogEntry.LastUnitCost <= 0D Then
                        Throw New InvalidOperationException($"Active vendor catalog pricing for '{product.Name}' from '{vendor.Name}' is missing or zero.")
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim manilaYear As Integer = ManilaBusinessClock.GetFiscalYearManila(utcNow)
                    Dim user As String = SessionContext.CurrentUsername
                    Dim orderNumber As String = Await _intakeStore.AllocateNextSequenceAsync(tx, "PO", manilaYear, user, utcNow, txCt).ConfigureAwait(False)

                    Dim roundedCost As Decimal = Math.Round(catalogEntry.LastUnitCost, 4, MidpointRounding.ToEven)
                    Dim lineTotal As Decimal = Math.Round(CDec(suggestion.SuggestedQuantity) * roundedCost, 2, MidpointRounding.ToEven)
                    Dim leadDays As Integer = Math.Max(0, If(suggestion.EstimatedLeadTimeDays > 0, suggestion.EstimatedLeadTimeDays, vendor.DefaultLeadTimeDays))
                    Dim expectedDate As DateTime = ProcurementDateNormalization.NormalizeCalendarDateToManilaMidnightUtc(
                        ManilaBusinessClock.TodayManila().AddDays(leadDays))
                    Dim po As New PurchaseOrder() With {
                        .OrderNumber = orderNumber,
                        .VendorId = vendor.Id,
                        .VendorName = vendor.Name,
                        .Status = PurchaseOrderStatus.Draft,
                        .OrderDate = utcNow,
                        .ExpectedDeliveryDate = expectedDate,
                        .TotalAmount = lineTotal,
                        .Notes = $"Generated from Reorder Suggestion #{suggestion.Id}",
                        .IsDeleted = False,
                        .CreatedBy = user,
                        .CreatedAt = utcNow,
                        .RowVersion = 1UL,
                        .Lines = New List(Of PurchaseOrderLine) From {
                            New PurchaseOrderLine() With {
                                .ProductId = product.Id,
                                .ProductName = product.Name,
                                .QuantityOrdered = suggestion.SuggestedQuantity,
                                .UnitCost = roundedCost,
                                .LineTotal = lineTotal,
                                .DefaultVatTreatment = product.DefaultVatTreatment,
                                .HasExpiry = product.HasExpiry,
                                .CreatedBy = user,
                                .CreatedAt = utcNow
                            }
                        }
                    }

                    po.Id = Await _intakeStore.InsertPurchaseOrderWithLinesAsync(tx, po, txCt).ConfigureAwait(False)
                    po.Lines(0).PurchaseOrderId = po.Id

                    Dim rows As Integer = Await _reorderStore.MarkSuggestionAcceptedAsync(tx, suggestion.Id, po.Id, user, utcNow, txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New InvalidOperationException($"Reorder suggestion {suggestion.Id} could not be marked Accepted.")
                    End If

                    Return po
                End Function,
                ct)
        End Function

        Public Function DismissSuggestionAsync(suggestionId As Integer, Optional ct As CancellationToken = Nothing) As Task
            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_REORDER_MANAGE, UserRole.Manager, UserRole.SuperAdmin)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task
                    Dim rows As Integer = Await _reorderStore.MarkSuggestionDismissedAsync(
                        tx,
                        suggestionId,
                        SessionContext.CurrentUsername,
                        ManilaBusinessClock.UtcNow(),
                        txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New InvalidOperationException($"Reorder suggestion {suggestionId} was not found or is no longer Pending.")
                    End If
                End Function,
                ct)
        End Function

        Public Function ConvertToDraftPoAsync(
            request As ConvertReorderToPoRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.PUR_PO_DRAFT,
                UserRole.ProcurementClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If request.VendorId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(request), "VendorId must be positive.")
            If request.Lines Is Nothing OrElse request.Lines.Count = 0 Then
                Throw New ArgumentException("At least one line is required to build a Draft PO.", NameOf(request))
            End If

            For Each ln As ConvertReorderToPoLineDto In request.Lines
                If ln.ProductId <= 0 Then Throw New ArgumentException("ProductId must be positive.")
                If ln.QuantityOrdered <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(request), "QuantityOrdered must be positive.")
                If ln.UnitCost < 0.01D Then Throw New ArgumentOutOfRangeException(NameOf(request), "UnitCost must be at least 0.01.")
            Next

            Dim trimmedNotes As String = If(String.IsNullOrWhiteSpace(request.Notes), Nothing, request.Notes.Trim())

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of PurchaseOrder)
                    Dim vendor As Vendor = Await _catalogStore.GetVendorByIdAsync(request.VendorId, tx, RowLockMode.Share, txCt).ConfigureAwait(False)
                    If vendor Is Nothing OrElse vendor.IsDeleted Then
                        Throw New InvalidOperationException($"Active supplier #{request.VendorId} was not found.")
                    End If

                    Dim sortedProductIds As List(Of Integer) = request.Lines.Select(Function(l) l.ProductId).Distinct().OrderBy(Function(x) x).ToList()
                    Dim products = Await _catalogStore.GetActiveProductsByIdsAsync(tx, sortedProductIds, RowLockMode.Share, txCt).ConfigureAwait(False)
                    If products.Count <> sortedProductIds.Count Then
                        Throw New InvalidOperationException("One or more selected products are inactive or archived.")
                    End If

                    Dim suggestionIds As List(Of Integer) = request.Lines.Where(Function(l) l.SuggestionId.HasValue).Select(Function(l) l.SuggestionId.Value).Distinct().ToList()
                    If suggestionIds.Count > 0 Then
                        Dim lockedSuggestions = Await _reorderStore.GetSuggestionsByIdsForUpdateAsync(tx, suggestionIds, txCt).ConfigureAwait(False)
                        If lockedSuggestions.Count <> suggestionIds.Count OrElse
                           lockedSuggestions.Any(Function(s) Not String.Equals(s.Status, "Pending", StringComparison.OrdinalIgnoreCase)) Then
                            Throw New ConcurrencyConflictException("Pur_ReorderSuggestions", String.Join(",", suggestionIds), "One or more selected reorder suggestions are no longer Pending.")
                        End If
                    End If

                    Dim restockIds As List(Of Integer) = request.Lines.Where(Function(l) l.RestockRequestId.HasValue).Select(Function(l) l.RestockRequestId.Value).Distinct().ToList()
                    Dim lockedRestocks As IReadOnlyList(Of RestockRequest) = Array.Empty(Of RestockRequest)()
                    If restockIds.Count > 0 Then
                        lockedRestocks = Await _reorderStore.GetRestockRequestsByIdsForUpdateAsync(tx, restockIds, txCt).ConfigureAwait(False)
                        If lockedRestocks.Count <> restockIds.Count OrElse
                           lockedRestocks.Any(Function(r) Not String.Equals(r.Status, "Open", StringComparison.OrdinalIgnoreCase)) Then
                            Throw New ConcurrencyConflictException("Pur_RestockRequests", String.Join(",", restockIds), "One or more selected restock requests are no longer Open.")
                        End If
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim manilaYear As Integer = ManilaBusinessClock.GetFiscalYearManila(utcNow)
                    Dim user As String = SessionContext.CurrentUsername
                    Dim orderNumber As String = Await _intakeStore.AllocateNextSequenceAsync(tx, "PO", manilaYear, user, utcNow, txCt).ConfigureAwait(False)

                    Dim expectedDate As DateTime? = If(
                        request.ExpectedDeliveryDate.HasValue,
                        ProcurementDateNormalization.NormalizeCalendarDateToManilaMidnightUtc(request.ExpectedDeliveryDate.Value),
                        ProcurementDateNormalization.NormalizeCalendarDateToManilaMidnightUtc(ManilaBusinessClock.TodayManila().AddDays(Math.Max(0, vendor.DefaultLeadTimeDays))))

                    ' Consolidate duplicate ProductIds into distinct PO lines
                    Dim poLines As New List(Of PurchaseOrderLine)()
                    Dim totalAmount As Decimal = 0D
                    For Each grp In request.Lines.GroupBy(Function(l) l.ProductId)
                        Dim prod As ProductLookupDto = products(grp.Key)
                        Dim qty As Integer = grp.Sum(Function(x) x.QuantityOrdered)
                        Dim unitCost As Decimal = Math.Round(grp.Last().UnitCost, 4, MidpointRounding.ToEven)
                        Dim lineTotal As Decimal = Math.Round(CDec(qty) * unitCost, 2, MidpointRounding.ToEven)
                        totalAmount += lineTotal
                        poLines.Add(New PurchaseOrderLine() With {
                            .ProductId = prod.Id,
                            .ProductName = prod.Name,
                            .QuantityOrdered = qty,
                            .UnitCost = unitCost,
                            .LineTotal = lineTotal,
                            .DefaultVatTreatment = prod.DefaultVatTreatment,
                            .HasExpiry = prod.HasExpiry,
                            .CreatedBy = user,
                            .CreatedAt = utcNow
                        })
                    Next

                    Dim po As New PurchaseOrder() With {
                        .OrderNumber = orderNumber,
                        .VendorId = vendor.Id,
                        .VendorName = vendor.Name,
                        .Status = PurchaseOrderStatus.Draft,
                        .OrderDate = utcNow,
                        .ExpectedDeliveryDate = expectedDate,
                        .TotalAmount = Math.Round(totalAmount, 2, MidpointRounding.ToEven),
                        .Notes = If(trimmedNotes, "Built from Reorder / Restock Queue"),
                        .IsDeleted = False,
                        .CreatedBy = user,
                        .CreatedAt = utcNow,
                        .RowVersion = 1UL,
                        .Lines = poLines
                    }

                    po.Id = Await _intakeStore.InsertPurchaseOrderWithLinesAsync(tx, po, txCt).ConfigureAwait(False)
                    For Each ln In po.Lines
                        ln.PurchaseOrderId = po.Id
                    Next

                    If suggestionIds.Count > 0 Then
                        Dim suggRows As Integer = Await _reorderStore.MarkSuggestionsAcceptedAsync(tx, suggestionIds, po.Id, user, utcNow, txCt).ConfigureAwait(False)
                        If suggRows <> suggestionIds.Count Then
                            Throw New ConcurrencyConflictException("Pur_ReorderSuggestions", String.Join(",", suggestionIds))
                        End If
                    End If

                    If restockIds.Count > 0 Then
                        Dim reqRows As Integer = Await _reorderStore.MarkRestockRequestsConvertedAsync(
                            tx, restockIds, po.Id, user, utcNow, $"Converted to Draft {orderNumber}", txCt).ConfigureAwait(False)
                        If reqRows <> restockIds.Count Then
                            Throw New ConcurrencyConflictException("Pur_RestockRequests", String.Join(",", restockIds))
                        End If

                        For Each rr As RestockRequest In lockedRestocks
                            Await _intakeStore.InsertActivityLogAsync(tx, New ActivityLogEntry() With {
                                .SourceApp = "VISTA.Procurement",
                                .UserId = SessionContext.CurrentUserId,
                                .Username = user,
                                .UserRole = CInt(SessionContext.CurrentRole),
                                .ActionType = ActivityActionTypes.RESTOCK_REQUEST_RESOLVED,
                                .EntityType = "Pur_RestockRequests",
                                .EntityId = rr.Id.ToString(),
                                .Summary = $"Converted {rr.DisplayCode} ({rr.ProductName}) into Draft {orderNumber}.",
                                .OccurredAtUtc = utcNow,
                                .IsSuccess = True
                            }, txCt).ConfigureAwait(False)
                        Next
                    End If

                    Return po
                End Function,
                ct)
        End Function

        Public Async Function DismissRestockRequestAsync(
            requestId As Integer,
            expectedRowVersion As ULong,
            reviewNotes As String,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_REORDER_MANAGE, UserRole.Manager, UserRole.SuperAdmin)
            If requestId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(requestId))

            Dim trimmedNotes As String = If(String.IsNullOrWhiteSpace(reviewNotes), "Dismissed by Procurement", reviewNotes.Trim())
            If trimmedNotes.Length > 500 Then trimmedNotes = trimmedNotes.Substring(0, 500)

            Dim actor As String = If(String.IsNullOrWhiteSpace(SessionContext.CurrentUsername), "System", SessionContext.CurrentUsername)
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of Boolean)
                    Dim affected As Integer = Await _reorderStore.DismissRestockRequestAsync(
                        tx, requestId, expectedRowVersion, actor, utcNow, trimmedNotes, txCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_RestockRequests", requestId.ToString())
                    End If

                    Await _intakeStore.InsertActivityLogAsync(tx, New ActivityLogEntry() With {
                        .SourceApp = "VISTA.Procurement",
                        .UserId = SessionContext.CurrentUserId,
                        .Username = actor,
                        .UserRole = CInt(SessionContext.CurrentRole),
                        .ActionType = ActivityActionTypes.RESTOCK_REQUEST_RESOLVED,
                        .EntityType = "Pur_RestockRequests",
                        .EntityId = requestId.ToString(),
                        .Summary = $"Dismissed restock request REQ-{requestId:D4}: {trimmedNotes}",
                        .OccurredAtUtc = utcNow,
                        .IsSuccess = True
                    }, txCt).ConfigureAwait(False)

                    Return True
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Function SaveConfigAsync(
            config As SaveReorderConfigRequest,
            expectedRowVersion As ULong?,
            Optional ct As CancellationToken = Nothing) As Task(Of ReorderConfig)

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_REORDER_MANAGE, UserRole.Manager, UserRole.SuperAdmin)
            ValidateConfigRequest(config)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of ReorderConfig)
                    Dim products As IReadOnlyDictionary(Of Integer, ProductLookupDto) =
                        Await _catalogStore.GetActiveProductsByIdsAsync(tx, New Integer() {config.ProductId}, RowLockMode.Share, txCt).ConfigureAwait(False)
                    Dim prod As ProductLookupDto = Nothing
                    If Not products.TryGetValue(config.ProductId, prod) Then
                        Throw New InvalidOperationException($"Active product {config.ProductId} was not found.")
                    End If

                    Dim prefVendorName As String = Nothing
                    If config.PreferredVendorId.HasValue Then
                        Dim vendor As Vendor = Await _catalogStore.GetVendorByIdAsync(config.PreferredVendorId.Value, tx, RowLockMode.Share, txCt).ConfigureAwait(False)
                        If vendor Is Nothing OrElse vendor.IsDeleted Then
                            Throw New InvalidOperationException($"Active preferred vendor {config.PreferredVendorId.Value} was not found.")
                        End If
                        prefVendorName = vendor.Name
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim user As String = SessionContext.CurrentUsername
                    Dim entity As New ReorderConfig() With {
                        .Id = If(config.ConfigId.HasValue, config.ConfigId.Value, 0),
                        .ProductId = prod.Id,
                        .ProductName = prod.Name,
                        .PreferredVendorId = config.PreferredVendorId,
                        .PreferredVendorName = prefVendorName,
                        .MinimumThreshold = config.MinimumThreshold,
                        .SafetyStock = config.SafetyStock,
                        .DefaultOrderQuantity = config.DefaultOrderQuantity,
                        .LeadTimeDays = config.LeadTimeDays,
                        .IsSeasonalItem = config.IsSeasonalItem,
                        .SeasonalMultiplier = Math.Round(config.SeasonalMultiplier, 4, MidpointRounding.ToEven),
                        .IsActive = config.IsActive,
                        .CreatedBy = user,
                        .CreatedAt = utcNow,
                        .ModifiedBy = user,
                        .ModifiedAt = utcNow
                    }

                    Dim rows As Integer = Await _reorderStore.UpsertReorderConfigAsync(tx, entity, expectedRowVersion, user, utcNow, txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_ReorderConfigs", entity.ProductId.ToString())
                    End If

                    Await _reorderStore.SyncProductMinimumThresholdAsync(tx, prod.Id, entity.MinimumThreshold, user, utcNow, txCt).ConfigureAwait(False)

                    If expectedRowVersion.HasValue AndAlso entity.Id > 0 Then
                        entity.RowVersion = expectedRowVersion.Value + 1UL
                    Else
                        entity.RowVersion = 1UL
                    End If

                    Return entity
                End Function,
                ct)
        End Function

        Private Shared Function SelectPreferredVendor(
            config As ReorderConfig,
            options As IReadOnlyList(Of CatalogVendorOptionDto)) As CatalogVendorOptionDto

            If config IsNot Nothing AndAlso config.PreferredVendorId.HasValue Then
                Dim preferred As CatalogVendorOptionDto = options.FirstOrDefault(Function(o) o.VendorId = config.PreferredVendorId.Value)
                If preferred IsNot Nothing Then
                    Return preferred
                End If
            End If

            Return options.OrderBy(Function(o) o.LastUnitCost).ThenBy(Function(o) o.VendorId).First()
        End Function

        Private Shared Sub ValidateConfigRequest(config As SaveReorderConfigRequest)
            If config Is Nothing Then Throw New ArgumentNullException(NameOf(config))
            If config.ProductId <= 0 Then Throw New ArgumentException("ProductId must be positive.")
            If config.MinimumThreshold < 0 Then Throw New ArgumentOutOfRangeException(NameOf(config), "MinimumThreshold cannot be negative.")
            If config.SafetyStock < 0 Then Throw New ArgumentOutOfRangeException(NameOf(config), "SafetyStock cannot be negative.")
            If config.DefaultOrderQuantity < 0 Then Throw New ArgumentOutOfRangeException(NameOf(config), "DefaultOrderQuantity cannot be negative.")
            If config.LeadTimeDays < 0 Then Throw New ArgumentOutOfRangeException(NameOf(config), "LeadTimeDays cannot be negative.")
            If config.SeasonalMultiplier < 1.00D OrElse config.SeasonalMultiplier > 5.00D Then
                Throw New ArgumentOutOfRangeException(NameOf(config), "SeasonalMultiplier must be between 1.00 and 5.00.")
            End If
        End Sub
    End Class
End Namespace
