Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Inventory.Calculators
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class InventoryAuditService
        Private ReadOnly _txRunner As IInventoryTransactionRunner
        Private ReadOnly _catalogStore As IInventoryCatalogStore
        Private ReadOnly _operationsStore As IStockOperationsStore
        Private ReadOnly _analyticsStore As IInventoryAnalyticsStore

        Public Sub New(
            txRunner As IInventoryTransactionRunner,
            catalogStore As IInventoryCatalogStore,
            operationsStore As IStockOperationsStore,
            Optional analyticsStore As IInventoryAnalyticsStore = Nothing)

            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            If operationsStore Is Nothing Then Throw New ArgumentNullException(NameOf(operationsStore))
            _txRunner = txRunner
            _catalogStore = catalogStore
            _operationsStore = operationsStore
            _analyticsStore = analyticsStore
        End Sub

        Public Async Function GetAuditPreparationAsync(
            productId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of AuditPreparationDto)

            InventoryAccessGuard.AssertCanView()
            If productId <= 0 Then Throw New ArgumentException("Valid product ID is required.", NameOf(productId))

            Dim prod As Product = Await _catalogStore.GetProductByIdAsync(productId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If prod Is Nothing OrElse prod.IsDeleted OrElse Not prod.IsActive Then
                Throw New InvalidOperationException($"Active product #{productId} was not found.")
            End If

            Dim todayStartUtc As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()
            Dim expectedQty As Integer = Await _operationsStore.GetExpectedAuditQuantityAsync(productId, todayStartUtc, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            Dim latestCost As Decimal? = Await _operationsStore.GetLatestRecordedUnitCostAsync(productId, Nothing, ct).ConfigureAwait(False)

            Return New AuditPreparationDto() With {
                .ProductId = productId,
                .ExpectedQuantity = expectedQty,
                .LatestRecordedUnitCost = latestCost,
                .HasExpiry = prod.HasExpiry,
                .HasPriorBatchHistory = latestCost.HasValue
            }
        End Function

        Public Async Function PerformStockCountAsync(
            submission As StockCountSubmission,
            Optional ct As CancellationToken = Nothing) As Task(Of StockAuditRecord)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.INV_AUDIT_POST,
                UserRole.InventoryClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If submission Is Nothing Then Throw New ArgumentNullException(NameOf(submission))
            If submission.ProductId <= 0 Then Throw New ArgumentException("Valid product ID is required.", NameOf(submission))
            If submission.PhysicalCount < 0 Then Throw New ArgumentException("Physical count cannot be negative.", NameOf(submission))
            If submission.ExpectedSystemQuantity < 0 Then Throw New ArgumentException("Expected system quantity cannot be negative.", NameOf(submission))

            Dim variance As Integer = submission.PhysicalCount - submission.ExpectedSystemQuantity
            Dim notes As String = If(submission.Notes, String.Empty).Trim()
            If variance <> 0 AndAlso String.IsNullOrWhiteSpace(notes) Then
                Throw New ArgumentException("Notes are required when cycle count has a non-zero variance.", NameOf(submission))
            End If

            Dim reason As String = If(submission.Reason, String.Empty).Trim()
            If String.IsNullOrWhiteSpace(reason) Then
                reason = "Stock Count"
            End If

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IInventoryTransaction, attemptCt As CancellationToken) As Task(Of StockAuditRecord)
                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim manilaTodayStartUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(ManilaBusinessClock.ToManila(utcNow).Date).StartUtc

                    Dim periodId As Integer? = Await _operationsStore.GetOpenManilaPeriodIdAsync(tx, utcNow, attemptCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException("Cannot post cycle count in a closed or missing accounting period.")
                    End If

                    Dim prod As Product = Await _catalogStore.GetProductByIdAsync(submission.ProductId, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If prod Is Nothing OrElse prod.IsDeleted OrElse Not prod.IsActive Then
                        Throw New InvalidOperationException($"Active product #{submission.ProductId} was not found.")
                    End If

                    Dim lockedBatches As IReadOnlyList(Of StockBatch) = Await _operationsStore.GetBatchesForProductAsync(submission.ProductId, False, tx, RowLockMode.ForUpdate, manilaTodayStartUtc, attemptCt).ConfigureAwait(False)
                    Dim liveExpected As Integer = Await _operationsStore.GetExpectedAuditQuantityAsync(submission.ProductId, manilaTodayStartUtc, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If liveExpected <> submission.ExpectedSystemQuantity Then
                        Throw New ConcurrencyConflictException("Inv_StockBatches", submission.ProductId.ToString())
                    End If

                    Dim totalGlAdjusted As Decimal = 0D
                    If variance < 0 Then
                        Dim remainingToDeduct As Integer = Math.Abs(variance)
                        For Each b As StockBatch In lockedBatches
                            If b.QuantityRemaining <= 0 Then Continue For
                            If b.ExpiryDate.HasValue AndAlso b.ExpiryDate.Value < manilaTodayStartUtc Then Continue For

                            Dim takeQty As Integer = Math.Min(remainingToDeduct, b.QuantityRemaining)
                            Dim glDeducted As Decimal = ShrinkageService.ComputeBatchGlDeduction(b, takeQty)
                            Dim affected As Integer = Await _operationsStore.DeductBatchQuantityAsync(
                                tx,
                                b.Id,
                                takeQty,
                                glDeducted,
                                b.RowVersion,
                                SessionContext.CurrentUsername,
                                utcNow,
                                attemptCt).ConfigureAwait(False)
                            If affected <> 1 Then
                                Throw New ConcurrencyConflictException("Inv_StockBatches", b.Id.ToString())
                            End If
                            totalGlAdjusted += glDeducted
                            remainingToDeduct -= takeQty
                            If remainingToDeduct = 0 Then Exit For
                        Next

                        If remainingToDeduct > 0 Then
                            Throw New InvalidOperationException($"Insufficient unexpired stock for '{prod.Name}' to deduct shortage of {Math.Abs(variance)}.")
                        End If
                    ElseIf variance > 0 Then
                        Dim latestCost As Decimal? = Await _operationsStore.GetLatestRecordedUnitCostAsync(submission.ProductId, tx, attemptCt).ConfigureAwait(False)
                        Dim surplusCost As Decimal
                        If latestCost.HasValue Then
                            surplusCost = latestCost.Value
                        Else
                            If Not submission.SurplusUnitCost.HasValue OrElse submission.SurplusUnitCost.Value < 0.01D Then
                                Throw New ArgumentException("A unit cost of at least 0.01 is required when recording surplus on a product with no prior batch history.", NameOf(submission))
                            End If
                            surplusCost = submission.SurplusUnitCost.Value
                        End If

                        Dim normalizedExpiry As DateTime? = Nothing
                        If prod.HasExpiry Then
                            If Not submission.SurplusExpiryDate.HasValue Then
                                Throw New ArgumentException("An expiration date is required for surplus batches on expiry-tracked products.", NameOf(submission))
                            End If
                            Dim expStartUtc As DateTime = InventoryDateNormalization.NormalizeManilaCalendarDateToUtcStart(submission.SurplusExpiryDate.Value)
                            If expStartUtc < manilaTodayStartUtc Then
                                Throw New ArgumentException("Surplus batch expiration date cannot be in the past.", NameOf(submission))
                            End If
                            normalizedExpiry = expStartUtc
                        ElseIf submission.SurplusExpiryDate.HasValue Then
                            Throw New ArgumentException("Surplus expiration date is not permitted on products that do not track expiry.", NameOf(submission))
                        End If

                        totalGlAdjusted = Math.Round(CDec(variance) * surplusCost, 2, MidpointRounding.ToEven)
                        Dim surplusBatch As New StockBatch() With {
                            .ProductId = submission.ProductId,
                            .QuantityReceived = variance,
                            .QuantityRemaining = variance,
                            .UnitCost = surplusCost,
                            .InitialGlCost = totalGlAdjusted,
                            .RemainingGlCost = totalGlAdjusted,
                            .ReceiptDate = utcNow,
                            .ExpiryDate = normalizedExpiry,
                            .SourceApp = "VISTA.Inventory",
                            .SourcePurchaseOrderId = Nothing,
                            .CreatedBy = SessionContext.CurrentUsername,
                            .CreatedAt = utcNow,
                            .RowVersion = 1UL
                        }
                        Await _operationsStore.InsertSurplusBatchAsync(tx, surplusBatch, attemptCt).ConfigureAwait(False)
                    End If

                    If variance <> 0 Then
                        Dim mv As New StockMovementInsertDto() With {
                            .ProductId = submission.ProductId,
                            .MovementType = MovementType.Adjustment,
                            .Quantity = variance,
                            .OccurredAt = utcNow,
                            .SourceApp = "VISTA.Inventory",
                            .CreatedBy = SessionContext.CurrentUsername,
                            .CreatedAt = utcNow
                        }
                        Await _operationsStore.InsertStockMovementsAsync(tx, {mv}, attemptCt).ConfigureAwait(False)
                    End If

                    Dim audit As New StockAuditRecord() With {
                        .ProductId = submission.ProductId,
                        .ProductName = prod.Name,
                        .ExpectedQuantity = submission.ExpectedSystemQuantity,
                        .PhysicalCount = submission.PhysicalCount,
                        .Variance = variance,
                        .GlCostAdjusted = totalGlAdjusted,
                        .Reason = reason,
                        .Notes = notes,
                        .PerformedBy = SessionContext.CurrentUsername,
                        .AuditedAt = utcNow,
                        .CreatedBy = SessionContext.CurrentUsername,
                        .CreatedAt = utcNow
                    }
                    audit.Id = Await _operationsStore.InsertStockAuditRecordAsync(tx, audit, attemptCt).ConfigureAwait(False)

                    If variance <> 0 AndAlso totalGlAdjusted > 0D Then
                        Dim glBuilder As New JournalPostingBuilder()
                        If variance < 0 Then
                            glBuilder.AddDebit(GlAccountCodes.AuditVariance, totalGlAdjusted, $"Audit shortage: {prod.Name} ({variance})")
                            glBuilder.AddCredit(GlAccountCodes.Inventory, totalGlAdjusted, $"Inventory shortage: {prod.Name}")
                        Else
                            glBuilder.AddDebit(GlAccountCodes.Inventory, totalGlAdjusted, $"Inventory surplus: {prod.Name} (+{variance})")
                            glBuilder.AddCredit(GlAccountCodes.AuditVariance, totalGlAdjusted, $"Audit surplus: {prod.Name}")
                        End If
                        Dim glDraft As JournalPostingDraft = glBuilder.Build(
                            JournalEntryType.Operational,
                            "VISTA.Inventory",
                            $"AUD-{audit.Id}",
                            periodId.Value,
                            utcNow,
                            $"Stock audit variance: {prod.Name} ({variance})",
                            SessionContext.CurrentUsername)
                        Await _operationsStore.InsertJournalEntryAsync(tx, glDraft, attemptCt).ConfigureAwait(False)
                    End If

                    Await _operationsStore.InsertActivityLogAsync(
                        tx,
                        New VISTA.Shared.Security.ActivityLogEntry() With {
                            .SourceApp = "VISTA.Inventory",
                            .UserId = SessionContext.CurrentUserId,
                            .Username = SessionContext.CurrentUsername,
                            .UserRole = CInt(SessionContext.CurrentRole),
                            .ActionType = ActivityActionTypes.INVENTORY_AUDIT_POSTED,
                            .EntityType = "Inv_StockAuditRecords",
                            .EntityId = audit.Id.ToString(),
                            .Summary = $"Stock audit for {prod.Name}: expected {submission.ExpectedSystemQuantity}, physical {submission.PhysicalCount} (variance {variance}).",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = True
                        },
                        attemptCt).ConfigureAwait(False)

                    Return audit
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Function GetAuditHistoryAsync(
            Optional productId As Integer? = Nothing,
            Optional limit As Integer = 100,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord))

            InventoryAccessGuard.AssertCanView()
            If limit < 1 Then
                Throw New ArgumentException("Limit must be at least 1.", NameOf(limit))
            End If
            Return _operationsStore.GetAuditHistoryAsync(productId, limit, ct)
        End Function

        Public Function GetLatestAuditPerProductAsync(
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord))

            InventoryAccessGuard.AssertCanView()
            Return _operationsStore.GetLatestAuditPerProductAsync(ct)
        End Function

        Public Async Function GetAuditPriorityQueueAsync(
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AuditPriorityItemDto))

            InventoryAccessGuard.AssertCanView()
            If _analyticsStore Is Nothing Then
                Throw New InvalidOperationException("Analytics store is required to compute the smart cycle-count priority queue.")
            End If

            Dim manilaToday As Date = InventoryDateNormalization.ManilaToday()
            Dim manilaTodayStartUtc As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()
            Dim lookbackStartUtc As DateTime = manilaTodayStartUtc.AddDays(-29)
            Dim lookbackEndUtc As DateTime = manilaTodayStartUtc.AddDays(1)

            Dim snapshot = Await _analyticsStore.GetActiveDashboardSnapshotAsync(ct).ConfigureAwait(False)
            Dim netSalesByProduct = Await _analyticsStore.GetNetPosSalesByProductAsync(lookbackStartUtc, lookbackEndUtc, Nothing, ct).ConfigureAwait(False)
            Dim shrinkageProductIds = Await _analyticsStore.GetProductIdsWithShrinkageAsync(lookbackStartUtc, lookbackEndUtc, ct).ConfigureAwait(False)
            Dim latestAudits = Await _operationsStore.GetLatestAuditPerProductAsync(ct).ConfigureAwait(False)

            Dim auditByProduct As New Dictionary(Of Integer, DateTime)()
            For Each a As StockAuditRecord In latestAudits
                auditByProduct(a.ProductId) = a.AuditedAt
            Next

            Dim batchesByProduct As New Dictionary(Of Integer, List(Of StockBatch))()
            For Each b As StockBatch In snapshot.NonZeroBatches
                Dim list As List(Of StockBatch) = Nothing
                If Not batchesByProduct.TryGetValue(b.ProductId, list) Then
                    list = New List(Of StockBatch)()
                    batchesByProduct(b.ProductId) = list
                End If
                list.Add(b)
            Next

            Dim inputs As New List(Of AuditPriorityInputItem)(snapshot.Products.Count)
            For Each p As Product In snapshot.Products
                Dim prodBatches As List(Of StockBatch) = Nothing
                If Not batchesByProduct.TryGetValue(p.Id, prodBatches) Then
                    prodBatches = New List(Of StockBatch)()
                End If
                Dim valuation As StockValuationResult = StockValuationCalculator.ComputeValuation(prodBatches, manilaTodayStartUtc)

                Dim netUnits As Integer = 0
                netSalesByProduct.TryGetValue(p.Id, netUnits)
                Dim vel As VelocityClassificationResult = VelocityAndStockoutCalculator.ComputeVelocity(netUnits, 30)

                Dim lastAuditUtc As DateTime? = Nothing
                Dim dt As DateTime
                If auditByProduct.TryGetValue(p.Id, dt) Then
                    lastAuditUtc = dt
                End If

                inputs.Add(New AuditPriorityInputItem() With {
                    .ProductId = p.Id,
                    .Sku = p.Sku,
                    .ProductName = p.Name,
                    .LastAuditedAtUtc = lastAuditUtc,
                    .VelocityTier = vel.Tier,
                    .HasRecentShrinkage30d = shrinkageProductIds.Contains(p.Id),
                    .StockValue = valuation.TotalStockValue
                })
            Next

            Return AuditPriorityCalculator.ComputeQueue(inputs, manilaToday)
        End Function
    End Class
End Namespace
