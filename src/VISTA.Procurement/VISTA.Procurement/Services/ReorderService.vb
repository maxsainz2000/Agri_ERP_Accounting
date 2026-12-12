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

                                Dim baseMin As Integer = ReorderCalculator.ComputeBaseMinimum(config, stock.MinimumThreshold)
                                Dim reorderPoint As Integer = ReorderCalculator.ComputeReorderPoint(baseMin, config)
                                If Not ReorderCalculator.ShouldTriggerReorder(stock.CurrentQuantity, reorderPoint) Then
                                    Continue For
                                End If

                                Dim latest As ReorderSuggestion = Nothing
                                latestSuggestions.TryGetValue(stock.ProductId, latest)
                                If ReorderCalculator.ShouldSuppressSuggestion(stock.CurrentQuantity, latest, openPoIds) Then
                                    Continue For
                                End If

                                Dim chosenVendor As CatalogVendorOptionDto = SelectPreferredVendor(config, options)
                                Dim leadDays As Integer = If(config IsNot Nothing, config.LeadTimeDays, chosenVendor.DefaultLeadTimeDays)
                                Dim suggestedQty As Integer = ReorderCalculator.ComputeSuggestedQuantity(stock.CurrentQuantity, reorderPoint, config)
                                Dim clampedCurrentStock As Integer = CInt(Math.Max(CLng(Integer.MinValue), Math.Min(CLng(Integer.MaxValue), stock.CurrentQuantity)))

                                created.Add(New ReorderSuggestion() With {
                                    .ProductId = stock.ProductId,
                                    .ProductName = stock.ProductName,
                                    .CurrentStock = clampedCurrentStock,
                                    .ReorderPoint = reorderPoint,
                                    .SuggestedQuantity = suggestedQty,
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
                    Dim po As New PurchaseOrder() With {
                        .OrderNumber = orderNumber,
                        .VendorId = vendor.Id,
                        .VendorName = vendor.Name,
                        .Status = PurchaseOrderStatus.Draft,
                        .OrderDate = utcNow,
                        .ExpectedDeliveryDate = Nothing,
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
                        .SafetyStock = 0,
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
            If config.DefaultOrderQuantity < 0 Then Throw New ArgumentOutOfRangeException(NameOf(config), "DefaultOrderQuantity cannot be negative.")
            If config.LeadTimeDays < 0 Then Throw New ArgumentOutOfRangeException(NameOf(config), "LeadTimeDays cannot be negative.")
            If config.SeasonalMultiplier < 1.00D OrElse config.SeasonalMultiplier > 5.00D Then
                Throw New ArgumentOutOfRangeException(NameOf(config), "SeasonalMultiplier must be between 1.00 and 5.00.")
            End If
        End Sub
    End Class
End Namespace
