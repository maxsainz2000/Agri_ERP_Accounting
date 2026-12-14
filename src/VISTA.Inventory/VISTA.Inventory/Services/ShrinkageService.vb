Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class ShrinkageService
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

        Public Async Function GetSelectableBatchesAsync(
            productId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockBatch))

            InventoryAccessGuard.AssertCanView()
            If productId <= 0 Then Throw New ArgumentException("Valid product ID is required.", NameOf(productId))
            Dim todayStartUtc As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()
            Dim batches As IReadOnlyList(Of StockBatch) = Await _operationsStore.GetBatchesForProductAsync(productId, False, Nothing, RowLockMode.None, unexpiredCutoffUtc:=todayStartUtc, ct:=ct).ConfigureAwait(False)
            Dim result As New List(Of StockBatch)()
            For Each b As StockBatch In batches
                If b.QuantityRemaining > 0 AndAlso (Not b.ExpiryDate.HasValue OrElse b.ExpiryDate.Value >= todayStartUtc) Then
                    result.Add(b)
                End If
            Next
            Return result
        End Function

        Public Async Function RecordShrinkageAsync(
            request As RecordShrinkageRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of ShrinkageRecord)

            SessionWriteGuard.AssertCanWrite(
                UserRole.InventoryClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If request.ProductId <= 0 Then Throw New ArgumentException("Valid product ID is required.", NameOf(request))
            If request.QuantityLost <= 0 Then Throw New ArgumentException("Quantity lost must be greater than zero.", NameOf(request))

            Dim reason As String = If(request.Reason, String.Empty).Trim()
            If Not ShrinkageReasons.Allowed.Contains(reason, StringComparer.Ordinal) Then
                Throw New ArgumentException("Invalid shrinkage reason. Allowed reasons: Damage, Spoilage, Admin Error.", NameOf(request))
            End If

            Dim notes As String = If(request.Notes, String.Empty).Trim()
            If String.IsNullOrWhiteSpace(notes) Then
                Throw New ArgumentException("Notes are required when recording shrinkage.", NameOf(request))
            End If

            If request.StockBatchId.HasValue AndAlso Not request.ExpectedBatchRowVersion.HasValue Then
                Throw New ArgumentException("Expected batch RowVersion is required when targeting a specific batch.", NameOf(request))
            End If

            Dim effectiveAuthorizedBy As String
            Dim requiresAuthorizerLookup As Boolean = False
            If SessionContext.CurrentRole = UserRole.Manager OrElse SessionContext.CurrentRole = UserRole.SuperAdmin Then
                SessionWriteGuard.AssertHasPermission(PermissionCodes.INV_LOSS_WRITE_OFF)
                effectiveAuthorizedBy = SessionContext.CurrentUsername
            Else
                effectiveAuthorizedBy = If(request.AuthorizedBy, String.Empty).Trim()
                If String.IsNullOrWhiteSpace(effectiveAuthorizedBy) Then
                    Throw New ArgumentException("Manager authorization is required for clerk shrinkage entries.", NameOf(request))
                End If
                requiresAuthorizerLookup = True
            End If

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IInventoryTransaction, attemptCt As CancellationToken) As Task(Of ShrinkageRecord)
                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim manilaTodayStartUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(ManilaBusinessClock.ToManila(utcNow).Date).StartUtc

                    Dim periodId As Integer? = Await _operationsStore.GetOpenManilaPeriodIdAsync(tx, utcNow, attemptCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException("Cannot record shrinkage in a closed or missing accounting period.")
                    End If

                    Dim prod As Product = Await _catalogStore.GetProductByIdAsync(request.ProductId, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                    If prod Is Nothing OrElse prod.IsDeleted OrElse Not prod.IsActive Then
                        Throw New InvalidOperationException($"Active product #{request.ProductId} was not found.")
                    End If

                    Dim allocations As New List(Of (Batch As StockBatch, Qty As Integer))()
                    If request.StockBatchId.HasValue Then
                        Dim batch As StockBatch = Await _operationsStore.GetBatchByIdAsync(request.StockBatchId.Value, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                        If requiresAuthorizerLookup Then
                            Dim isAuth As Boolean = Await _catalogStore.IsActiveAuthorizerAsync(tx, effectiveAuthorizedBy, utcNow, attemptCt).ConfigureAwait(False)
                            If Not isAuth Then
                                Throw New UnauthorizedWriteException($"Authorizer '{effectiveAuthorizedBy}' is not an active, unlocked Manager or SuperAdmin.")
                            End If
                        End If
                        If batch Is Nothing OrElse batch.ProductId <> request.ProductId Then
                            Throw New InvalidOperationException($"Stock batch #{request.StockBatchId.Value} was not found for product #{request.ProductId}.")
                        End If
                        If batch.RowVersion <> request.ExpectedBatchRowVersion.Value Then
                            Throw New ConcurrencyConflictException("Inv_StockBatches", batch.Id.ToString())
                        End If
                        If batch.ExpiryDate.HasValue AndAlso batch.ExpiryDate.Value < manilaTodayStartUtc Then
                            Throw New InvalidOperationException($"Batch #{batch.Id} is expired; use Expiry Monitor to write off expired stock.")
                        End If
                        If batch.QuantityRemaining < request.QuantityLost Then
                            Throw New InvalidOperationException($"Batch #{batch.Id} only has {batch.QuantityRemaining} remaining.")
                        End If
                        allocations.Add((batch, request.QuantityLost))
                    Else
                        Dim candidateBatches As IReadOnlyList(Of StockBatch) = Await _operationsStore.GetBatchesForProductAsync(request.ProductId, False, tx, RowLockMode.ForUpdate, manilaTodayStartUtc, attemptCt).ConfigureAwait(False)
                        If requiresAuthorizerLookup Then
                            Dim isAuth As Boolean = Await _catalogStore.IsActiveAuthorizerAsync(tx, effectiveAuthorizedBy, utcNow, attemptCt).ConfigureAwait(False)
                            If Not isAuth Then
                                Throw New UnauthorizedWriteException($"Authorizer '{effectiveAuthorizedBy}' is not an active, unlocked Manager or SuperAdmin.")
                            End If
                        End If
                        Dim remainingToTake As Integer = request.QuantityLost
                        For Each b As StockBatch In candidateBatches
                            If b.QuantityRemaining <= 0 Then Continue For
                            If b.ExpiryDate.HasValue AndAlso b.ExpiryDate.Value < manilaTodayStartUtc Then Continue For
                            Dim takeQty As Integer = Math.Min(remainingToTake, b.QuantityRemaining)
                            allocations.Add((b, takeQty))
                            remainingToTake -= takeQty
                            If remainingToTake = 0 Then Exit For
                        Next

                        If remainingToTake > 0 Then
                            Throw New InvalidOperationException($"Insufficient unexpired stock for '{prod.Name}' to deduct {request.QuantityLost} units.")
                        End If
                    End If

                    Return Await PostLossWriteOffAsync(
                        _operationsStore,
                        tx,
                        periodId.Value,
                        prod,
                        allocations,
                        request.StockBatchId,
                        request.QuantityLost,
                        reason,
                        notes,
                        effectiveAuthorizedBy,
                        SessionContext.CurrentUsername,
                        utcNow,
                        attemptCt).ConfigureAwait(False)
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Function GetShrinkageHistoryAsync(
            Optional productId As Integer? = Nothing,
            Optional limit As Integer = 200,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ShrinkageRecord))

            InventoryAccessGuard.AssertCanView()
            If limit < 1 Then
                Throw New ArgumentException("Limit must be at least 1.", NameOf(limit))
            End If
            Return _operationsStore.GetShrinkageHistoryAsync(productId, limit, ct)
        End Function

        Public Function GetTotalShrinkageValueAsync(
            fromUtc As DateTime,
            toUtcExclusive As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Decimal)

            InventoryAccessGuard.AssertCanView()
            InventoryDateNormalization.EnsureUtc(fromUtc, NameOf(fromUtc))
            InventoryDateNormalization.EnsureUtc(toUtcExclusive, NameOf(toUtcExclusive))
            If fromUtc >= toUtcExclusive Then
                Throw New ArgumentException("fromUtc must be earlier than toUtcExclusive.", NameOf(fromUtc))
            End If
            Return _operationsStore.GetTotalShrinkageValueAsync(fromUtc, toUtcExclusive, ct)
        End Function

        Friend Shared Function ComputeBatchGlDeduction(batch As StockBatch, qtyToDeduct As Integer) As Decimal
            If batch Is Nothing OrElse qtyToDeduct <= 0 OrElse batch.QuantityRemaining <= 0 Then
                Return 0D
            End If
            Dim effectiveRemainingGl As Decimal = If(
                batch.RemainingGlCost > 0D,
                batch.RemainingGlCost,
                Math.Round(CDec(batch.QuantityRemaining) * batch.UnitCost, 2, MidpointRounding.ToEven))
            If qtyToDeduct >= batch.QuantityRemaining Then
                Return effectiveRemainingGl
            End If
            Dim proRata As Decimal = Math.Round((effectiveRemainingGl * CDec(qtyToDeduct)) / CDec(batch.QuantityRemaining), 2, MidpointRounding.ToEven)
            Return Math.Min(effectiveRemainingGl, proRata)
        End Function

        Friend Shared Async Function PostLossWriteOffAsync(
            operationsStore As IStockOperationsStore,
            tx As IInventoryTransaction,
            periodId As Integer,
            product As Product,
            allocations As IReadOnlyList(Of (Batch As StockBatch, Qty As Integer)),
            targetedBatchId As Integer?,
            totalQuantityLost As Integer,
            reason As String,
            notes As String,
            authorizedBy As String,
            createdBy As String,
            utcNow As DateTime,
            ct As CancellationToken) As Task(Of ShrinkageRecord)

            Dim totalValue As Decimal = 0D
            Dim totalGlCost As Decimal = 0D
            For Each alloc In allocations
                Dim glDeducted As Decimal = ComputeBatchGlDeduction(alloc.Batch, alloc.Qty)
                Dim affected As Integer = Await operationsStore.DeductBatchQuantityAsync(
                    tx,
                    alloc.Batch.Id,
                    alloc.Qty,
                    glDeducted,
                    alloc.Batch.RowVersion,
                    createdBy,
                    utcNow,
                    ct).ConfigureAwait(False)
                If affected <> 1 Then
                    Throw New ConcurrencyConflictException("Inv_StockBatches", alloc.Batch.Id.ToString())
                End If
                totalValue += CDec(alloc.Qty) * alloc.Batch.UnitCost
                totalGlCost += glDeducted
            Next

            Dim unitCost As Decimal = If(
                targetedBatchId.HasValue,
                allocations(0).Batch.UnitCost,
                Math.Round(totalValue / CDec(totalQuantityLost), 4, MidpointRounding.ToEven))

            Dim movement As New StockMovementInsertDto() With {
                .ProductId = product.Id,
                .MovementType = MovementType.Shrinkage,
                .Quantity = -totalQuantityLost,
                .OccurredAt = utcNow,
                .SourceApp = "VISTA.Inventory",
                .CreatedBy = createdBy,
                .CreatedAt = utcNow
            }
            Await operationsStore.InsertStockMovementsAsync(tx, {movement}, ct).ConfigureAwait(False)

            Dim record As New ShrinkageRecord() With {
                .ProductId = product.Id,
                .ProductName = product.Name,
                .StockBatchId = targetedBatchId,
                .QuantityLost = totalQuantityLost,
                .UnitCost = unitCost,
                .TotalValue = totalValue,
                .Reason = reason,
                .Notes = notes,
                .RecordedDate = utcNow,
                .AuthorizedBy = authorizedBy,
                .CreatedBy = createdBy,
                .CreatedAt = utcNow
            }
            record.Id = Await operationsStore.InsertShrinkageRecordAsync(tx, record, ct).ConfigureAwait(False)

            Dim expense As New ExpenseRecordInsertDto() With {
                .RecordDate = utcNow,
                .Description = $"{reason} write-off: {product.Name} (x{totalQuantityLost})",
                .Amount = totalValue,
                .SourceReferenceId = record.Id,
                .CreatedBy = createdBy,
                .CreatedAt = utcNow
            }
            Await operationsStore.InsertExpenseRecordAsync(tx, expense, ct).ConfigureAwait(False)

            If totalGlCost > 0D Then
                Dim glDraft As JournalPostingDraft = New JournalPostingBuilder().
                    AddDebit(GlAccountCodes.ShrinkageExpense, totalGlCost, $"{reason} write-off: {product.Name}").
                    AddCredit(GlAccountCodes.Inventory, totalGlCost, $"Inventory reduction ({reason})").
                    Build(
                        JournalEntryType.Operational,
                        "VISTA.Inventory",
                        $"SHR-{record.Id}",
                        periodId,
                        utcNow,
                        $"{reason} write-off: {product.Name} (x{totalQuantityLost})",
                        createdBy)
                Await operationsStore.InsertJournalEntryAsync(tx, glDraft, ct).ConfigureAwait(False)
            End If

            Await operationsStore.InsertActivityLogAsync(
                tx,
                New VISTA.Shared.Security.ActivityLogEntry() With {
                    .SourceApp = "VISTA.Inventory",
                    .UserId = VISTA.Shared.Security.SessionContext.CurrentUserId,
                    .Username = createdBy,
                    .UserRole = CInt(VISTA.Shared.Security.SessionContext.CurrentRole),
                    .ActionType = VISTA.Shared.Security.ActivityActionTypes.SHRINKAGE_RECORDED,
                    .EntityType = "Inv_ShrinkageRecords",
                    .EntityId = record.Id.ToString(),
                    .Summary = $"{reason} write-off: {product.Name} (x{totalQuantityLost}, ₱{totalValue:N2}).",
                    .OccurredAtUtc = utcNow,
                    .IsSuccess = True
                },
                ct).ConfigureAwait(False)

            Return record
        End Function
    End Class
End Namespace
