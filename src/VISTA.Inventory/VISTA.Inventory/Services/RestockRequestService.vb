Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Inventory.Calculators
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class RestockRequestService
        Private Const VelocityLookbackDays As Integer = 30

        Private ReadOnly _txRunner As IInventoryTransactionRunner
        Private ReadOnly _catalogStore As IInventoryCatalogStore
        Private ReadOnly _operationsStore As IStockOperationsStore
        Private ReadOnly _analyticsStore As IInventoryAnalyticsStore
        Private ReadOnly _restockStore As IRestockRequestStore

        Public Sub New(
            txRunner As IInventoryTransactionRunner,
            catalogStore As IInventoryCatalogStore,
            operationsStore As IStockOperationsStore,
            analyticsStore As IInventoryAnalyticsStore,
            restockStore As IRestockRequestStore)

            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            If operationsStore Is Nothing Then Throw New ArgumentNullException(NameOf(operationsStore))
            If analyticsStore Is Nothing Then Throw New ArgumentNullException(NameOf(analyticsStore))
            If restockStore Is Nothing Then Throw New ArgumentNullException(NameOf(restockStore))

            _txRunner = txRunner
            _catalogStore = catalogStore
            _operationsStore = operationsStore
            _analyticsStore = analyticsStore
            _restockStore = restockStore
        End Sub

        Public Async Function GetRequestsAsync(
            Optional statusFilter As String = Nothing,
            Optional limit As Integer = 200,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest))

            InventoryAccessGuard.AssertCanView()
            Return Await _restockStore.GetRestockRequestsAsync(statusFilter, limit, ct).ConfigureAwait(False)
        End Function

        Public Async Function CreateRequestAsync(
            dto As CreateRestockRequestDto,
            Optional ct As CancellationToken = Nothing) As Task(Of RestockRequest)

            SessionWriteGuard.AssertCanWrite(UserRole.InventoryClerk, UserRole.Manager, UserRole.SuperAdmin)
            If dto Is Nothing Then Throw New ArgumentNullException(NameOf(dto))
            If dto.ProductId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(dto), "ProductId must be positive.")
            If dto.RequestedQuantity <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(dto), "Requested quantity must be greater than zero.")

            Dim urgency As String = If(dto.Urgency, String.Empty).Trim()
            If Not RestockUrgency.Allowed.Any(Function(u) String.Equals(u, urgency, StringComparison.Ordinal)) Then
                Throw New ArgumentException($"Invalid urgency '{dto.Urgency}'.", NameOf(dto))
            End If

            Dim reason As String = If(dto.Reason, String.Empty).Trim()
            If String.IsNullOrWhiteSpace(reason) Then
                Throw New ArgumentException("Reason is required for a restock request.", NameOf(dto))
            End If
            If reason.Length > 500 Then
                reason = reason.Substring(0, 500)
            End If

            Dim manilaTodayStartUtc As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()
            Dim windowStartUtc As DateTime = manilaTodayStartUtc.AddDays(-(VelocityLookbackDays - 1))
            Dim windowEndUtcExclusive As DateTime = manilaTodayStartUtc.AddDays(1)
            Dim netSalesByProduct As IReadOnlyDictionary(Of Integer, Integer) =
                Await _analyticsStore.GetNetPosSalesByProductAsync(windowStartUtc, windowEndUtcExclusive, dto.ProductId, ct).ConfigureAwait(False)
            Dim netSold As Integer = 0
            If netSalesByProduct IsNot Nothing AndAlso netSalesByProduct.ContainsKey(dto.ProductId) Then
                netSold = netSalesByProduct(dto.ProductId)
            End If

            Dim velocity = VelocityAndStockoutCalculator.ComputeVelocity(netSold, VelocityLookbackDays)
            Dim actor As String = If(String.IsNullOrWhiteSpace(SessionContext.CurrentUsername), "System", SessionContext.CurrentUsername)
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx, attemptCt)
                    Dim product As Product = Await _catalogStore.GetProductByIdAsync(dto.ProductId, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                    If product Is Nothing OrElse product.IsDeleted OrElse Not product.IsActive Then
                        Throw New InvalidOperationException($"Active product #{dto.ProductId} was not found.")
                    End If

                    Dim existingOpen As RestockRequest = Await _restockStore.GetOpenRestockRequestForProductAsync(tx, dto.ProductId, attemptCt).ConfigureAwait(False)
                    If existingOpen IsNot Nothing Then
                        Throw New InvalidOperationException(
                            $"An open restock request ({existingOpen.DisplayCode}) already exists for '{product.Name}' ({existingOpen.RequestedQuantity} units).")
                    End If

                    Dim batches = Await _operationsStore.GetBatchesForProductAsync(
                        dto.ProductId,
                        includeZeroRemaining:=False,
                        tx:=tx,
                        lockMode:=RowLockMode.None,
                        unexpiredCutoffUtc:=manilaTodayStartUtc,
                        ct:=attemptCt).ConfigureAwait(False)
                    Dim currentStock As Integer = batches.Sum(Function(b) b.QuantityRemaining)
                    Dim forecast = VelocityAndStockoutCalculator.EstimateStockout(
                        currentStock,
                        velocity.AvgDailySales,
                        ManilaBusinessClock.TodayManila())

                    Dim model As New RestockRequest() With {
                        .ProductId = product.Id,
                        .ProductName = product.Name,
                        .RequestedQuantity = dto.RequestedQuantity,
                        .CurrentStockSnapshot = currentStock,
                        .AvgDailySalesSnapshot = velocity.AvgDailySales,
                        .EstimatedDaysToStockout = forecast.EstimatedDaysUntilStockout,
                        .Urgency = urgency,
                        .Reason = reason,
                        .Status = RestockRequestStatus.Open,
                        .RequestedBy = actor,
                        .RequestedAt = utcNow,
                        .RowVersion = 1UL
                    }

                    model.Id = Await _restockStore.InsertRestockRequestAsync(tx, model, attemptCt).ConfigureAwait(False)

                    Await _operationsStore.InsertActivityLogAsync(tx, New ActivityLogEntry() With {
                        .SourceApp = "VISTA.Inventory",
                        .UserId = SessionContext.CurrentUserId,
                        .Username = actor,
                        .UserRole = CInt(SessionContext.CurrentRole),
                        .ActionType = ActivityActionTypes.RESTOCK_REQUESTED,
                        .EntityType = "Pur_RestockRequests",
                        .EntityId = model.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        .Summary = $"Requested restock {model.DisplayCode} for {product.Name}: {model.RequestedQuantity} units ({model.Urgency}).",
                        .OccurredAtUtc = utcNow,
                        .IsSuccess = True
                    }, attemptCt).ConfigureAwait(False)

                    Return model
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function CancelRequestAsync(
            requestId As Integer,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWrite(UserRole.InventoryClerk, UserRole.Manager, UserRole.SuperAdmin)
            If requestId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(requestId))

            Dim actor As String = If(String.IsNullOrWhiteSpace(SessionContext.CurrentUsername), "System", SessionContext.CurrentUsername)
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Await _txRunner.RunInTransactionAsync(
                Async Function(tx, attemptCt) As Task(Of Boolean)
                    Dim affected As Integer = Await _restockStore.CancelRestockRequestAsync(
                        tx,
                        requestId,
                        expectedRowVersion,
                        actor,
                        utcNow,
                        attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException(
                            "Pur_RestockRequests",
                            requestId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                            "Restock request was modified or is no longer Open. Refresh and try again.")
                    End If
                    Return True
                End Function,
                ct).ConfigureAwait(False)
        End Function
    End Class
End Namespace
