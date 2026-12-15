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
    Public NotInheritable Class ExpiryTrackingService
        Private ReadOnly _txRunner As IInventoryTransactionRunner
        Private ReadOnly _catalogStore As IInventoryCatalogStore
        Private ReadOnly _operationsStore As IStockOperationsStore

        Public Sub New(
            txRunner As IInventoryTransactionRunner,
            catalogStore As IInventoryCatalogStore,
            operationsStore As IStockOperationsStore)

            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            If operationsStore Is Nothing Then Throw New ArgumentNullException(NameOf(operationsStore))
            _txRunner = txRunner
            _catalogStore = catalogStore
            _operationsStore = operationsStore
        End Sub

        Public Async Function GetExpiryMonitorBatchesAsync(
            Optional lookaheadDays As Integer = 30,
            Optional productId As Integer? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpiryMonitorBatchDto))

            InventoryAccessGuard.AssertCanView()
            If lookaheadDays < 1 OrElse lookaheadDays > 365 Then
                Throw New ArgumentException("Lookahead days must be between 1 and 365.", NameOf(lookaheadDays))
            End If

            Dim manilaToday As DateTime = InventoryDateNormalization.ManilaToday()
            Dim manilaTodayStartUtc As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()
            Dim cutoffEndUtc As DateTime = manilaTodayStartUtc.AddDays(lookaheadDays)

            Dim candidates As IReadOnlyList(Of ExpiryCandidateRow) = Await _operationsStore.GetExpiryCandidateBatchesAsync(cutoffEndUtc, productId, ct).ConfigureAwait(False)
            Dim result As New List(Of ExpiryMonitorBatchDto)(candidates.Count)

            For Each row As ExpiryCandidateRow In candidates
                Dim expiryManilaDate As DateTime = InventoryDateNormalization.ToManilaDate(row.ExpiryDate)
                Dim daysUntil As Integer = (expiryManilaDate - manilaToday).Days
                Dim bucket As ExpiryBucket = ExpiryCalculator.ClassifyBatch(row.ExpiryDate, manilaTodayStartUtc, lookaheadDays)

                result.Add(New ExpiryMonitorBatchDto() With {
                    .BatchId = row.BatchId,
                    .ProductId = row.ProductId,
                    .ProductName = row.ProductName,
                    .Sku = row.Sku,
                    .Unit = row.Unit,
                    .QuantityRemaining = row.QuantityRemaining,
                    .UnitCost = row.UnitCost,
                    .AtRiskValue = CDec(row.QuantityRemaining) * row.UnitCost,
                    .ReceiptDate = row.ReceiptDate,
                    .ExpiryDate = row.ExpiryDate,
                    .DaysUntilExpiry = daysUntil,
                    .ExpiryBucket = bucket,
                    .SourcePurchaseOrderId = row.SourcePurchaseOrderId,
                    .SupplierLotNumber = row.SupplierLotNumber,
                    .RowVersion = row.RowVersion
                })
            Next

            Return result
        End Function

        Public Async Function WriteOffExpiredBatchAsync(
            request As WriteOffExpiredBatchRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of ShrinkageRecord)

            SessionWriteGuard.AssertCanWrite(
                UserRole.InventoryClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If request.ProductId <= 0 Then Throw New ArgumentException("Valid product ID is required.", NameOf(request))
            If request.BatchId <= 0 Then Throw New ArgumentException("Valid batch ID is required.", NameOf(request))

            Dim notes As String = If(request.Notes, String.Empty).Trim()
            If String.IsNullOrWhiteSpace(notes) Then
                notes = "Expired batch write-off"
            End If

            Dim effectiveAuthorizedBy As String
            Dim requiresAuthorizerLookup As Boolean = False
            If SessionContext.CurrentRole = UserRole.Manager OrElse SessionContext.CurrentRole = UserRole.SuperAdmin Then
                SessionWriteGuard.AssertHasPermission(PermissionCodes.INV_LOSS_WRITE_OFF)
                effectiveAuthorizedBy = SessionContext.CurrentUsername
            Else
                effectiveAuthorizedBy = If(request.AuthorizedBy, String.Empty).Trim()
                If String.IsNullOrWhiteSpace(effectiveAuthorizedBy) Then
                    Throw New ArgumentException("Manager authorization is required for clerk expired-batch write-offs.", NameOf(request))
                End If
                requiresAuthorizerLookup = True
            End If

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IInventoryTransaction, attemptCt As CancellationToken) As Task(Of ShrinkageRecord)
                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim manilaTodayStartUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(ManilaBusinessClock.ToManila(utcNow).Date).StartUtc

                    Dim periodId As Integer? = Await _operationsStore.GetOpenManilaPeriodIdAsync(tx, utcNow, attemptCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException("Cannot write off expired stock in a closed or missing accounting period.")
                    End If

                    Dim prod As Product = Await _catalogStore.GetProductByIdAsync(request.ProductId, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                    If prod Is Nothing OrElse prod.IsDeleted Then
                        Throw New InvalidOperationException($"Product #{request.ProductId} was not found or is archived.")
                    End If

                    Dim batch As StockBatch = Await _operationsStore.GetBatchByIdAsync(request.BatchId, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)

                    If requiresAuthorizerLookup Then
                        Dim isAuth As Boolean = Await _catalogStore.IsActiveAuthorizerAsync(tx, effectiveAuthorizedBy, utcNow, attemptCt).ConfigureAwait(False)
                        If Not isAuth Then
                            Throw New UnauthorizedWriteException($"Authorizer '{effectiveAuthorizedBy}' is not an active, unlocked Manager or SuperAdmin.")
                        End If
                    End If

                    If batch Is Nothing OrElse batch.ProductId <> request.ProductId Then
                        Throw New InvalidOperationException($"Stock batch #{request.BatchId} was not found for product #{request.ProductId}.")
                    End If

                    If batch.RowVersion <> request.ExpectedBatchRowVersion Then
                        Throw New ConcurrencyConflictException("Inv_StockBatches", batch.Id.ToString())
                    End If

                    If batch.QuantityRemaining <= 0 Then
                        Throw New InvalidOperationException($"Batch #{batch.Id} has no remaining quantity to write off.")
                    End If

                    If Not batch.ExpiryDate.HasValue OrElse batch.ExpiryDate.Value >= manilaTodayStartUtc Then
                        Throw New InvalidOperationException($"Batch #{batch.Id} is not expired as of today's Manila business date.")
                    End If

                    Return Await ShrinkageService.PostLossWriteOffAsync(
                        _operationsStore,
                        tx,
                        periodId.Value,
                        prod,
                        {(batch, batch.QuantityRemaining)},
                        batch.Id,
                        batch.QuantityRemaining,
                        "Expiry",
                        notes,
                        effectiveAuthorizedBy,
                        SessionContext.CurrentUsername,
                        utcNow,
                        attemptCt).ConfigureAwait(False)
                End Function,
                ct).ConfigureAwait(False)
        End Function
    End Class
End Namespace
