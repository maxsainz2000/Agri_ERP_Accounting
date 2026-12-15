Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class PurchaseOrderService
        Private ReadOnly _txRunner As IPurchasingTransactionRunner
        Private ReadOnly _intakeStore As IPurchaseOrderIntakeStore
        Private ReadOnly _catalogStore As IVendorCatalogStore

        Public Sub New(
            txRunner As IPurchasingTransactionRunner,
            intakeStore As IPurchaseOrderIntakeStore,
            catalogStore As IVendorCatalogStore)

            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If intakeStore Is Nothing Then Throw New ArgumentNullException(NameOf(intakeStore))
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            _txRunner = txRunner
            _intakeStore = intakeStore
            _catalogStore = catalogStore
        End Sub

        Public Function GetAllAsync(
            Optional status As PurchaseOrderStatus? = Nothing,
            Optional searchTerm As String = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PurchaseOrder))

            ProcurementAccessGuard.AssertCanView()
            Return _intakeStore.GetPurchaseOrdersAsync(status, searchTerm, ct)
        End Function

        Public Function GetByIdAsync(id As Integer, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)
            ProcurementAccessGuard.AssertCanView()
            Return _intakeStore.GetPurchaseOrderByIdAsync(id, Nothing, False, ct)
        End Function

        Public Function CreateDraftAsync(request As SavePurchaseOrderRequest, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)
            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.PUR_PO_DRAFT,
                UserRole.ProcurementClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            Dim validatedLines As List(Of CreatePOLineDto) = ValidatePoLines(request)
            Dim normalizedExpected As DateTime? = ProcurementDateNormalization.NormalizeNullableCalendarDateToManilaMidnightUtc(request.ExpectedDeliveryDate)
            Dim trimmedNotes As String = If(String.IsNullOrWhiteSpace(request.Notes), Nothing, request.Notes.Trim())

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of PurchaseOrder)
                    Dim vendor As Vendor = Await _catalogStore.GetVendorByIdAsync(request.VendorId, tx, RowLockMode.Share, txCt).ConfigureAwait(False)
                    If vendor Is Nothing OrElse vendor.IsDeleted Then
                        Throw New InvalidOperationException($"Active vendor {request.VendorId} was not found.")
                    End If

                    Dim sortedProductIds As List(Of Integer) = validatedLines.Select(Function(l) l.ProductId).OrderBy(Function(x) x).ToList()
                    Dim products As IReadOnlyDictionary(Of Integer, ProductLookupDto) =
                        Await _catalogStore.GetActiveProductsByIdsAsync(tx, sortedProductIds, RowLockMode.Share, txCt).ConfigureAwait(False)

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim manilaYear As Integer = ManilaBusinessClock.GetFiscalYearManila(utcNow)
                    Dim user As String = SessionContext.CurrentUsername
                    Dim orderNumber As String = Await _intakeStore.AllocateNextSequenceAsync(tx, "PO", manilaYear, user, utcNow, txCt).ConfigureAwait(False)

                    Dim lines As New List(Of PurchaseOrderLine)(validatedLines.Count)
                    Dim totalAmount As Decimal = 0D
                    For Each dto As CreatePOLineDto In validatedLines
                        Dim prod As ProductLookupDto = Nothing
                        If Not products.TryGetValue(dto.ProductId, prod) Then
                            Throw New InvalidOperationException($"Active product {dto.ProductId} was not found.")
                        End If

                        Dim roundedCost As Decimal = Math.Round(dto.UnitCost, 4, MidpointRounding.ToEven)
                        Dim lineTotal As Decimal = Math.Round(CDec(dto.QuantityOrdered) * roundedCost, 2, MidpointRounding.ToEven)
                        totalAmount += lineTotal

                        lines.Add(New PurchaseOrderLine() With {
                            .ProductId = prod.Id,
                            .ProductName = prod.Name,
                            .QuantityOrdered = dto.QuantityOrdered,
                            .UnitCost = roundedCost,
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
                        .ExpectedDeliveryDate = normalizedExpected,
                        .TotalAmount = Math.Round(totalAmount, 2, MidpointRounding.ToEven),
                        .Notes = trimmedNotes,
                        .IsDeleted = False,
                        .CreatedBy = user,
                        .CreatedAt = utcNow,
                        .RowVersion = 1UL,
                        .Lines = lines
                    }

                    po.Id = Await _intakeStore.InsertPurchaseOrderWithLinesAsync(tx, po, txCt).ConfigureAwait(False)
                    For Each l As PurchaseOrderLine In po.Lines
                        l.PurchaseOrderId = po.Id
                    Next

                    Return po
                End Function,
                ct)
        End Function

        Public Function UpdateDraftAsync(request As SavePurchaseOrderRequest, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)
            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.PUR_PO_DRAFT,
                UserRole.ProcurementClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            Dim validatedLines As List(Of CreatePOLineDto) = ValidatePoLines(request)
            If Not request.PurchaseOrderId.HasValue OrElse request.PurchaseOrderId.Value <= 0 Then
                Throw New ArgumentException("PurchaseOrderId is required for updating a draft.", NameOf(request))
            End If
            If Not request.ExpectedRowVersion.HasValue Then
                Throw New ArgumentException("ExpectedRowVersion is required for updating a draft.", NameOf(request))
            End If

            Dim poId As Integer = request.PurchaseOrderId.Value
            Dim expectedRv As ULong = request.ExpectedRowVersion.Value
            Dim normalizedExpected As DateTime? = ProcurementDateNormalization.NormalizeNullableCalendarDateToManilaMidnightUtc(request.ExpectedDeliveryDate)
            Dim trimmedNotes As String = If(String.IsNullOrWhiteSpace(request.Notes), Nothing, request.Notes.Trim())

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of PurchaseOrder)
                    Dim existing As PurchaseOrder = Await _intakeStore.GetPurchaseOrderByIdAsync(poId, tx, True, txCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Purchase order {poId} was not found.")
                    End If
                    If existing.RowVersion <> expectedRv Then
                        Throw New ConcurrencyConflictException("Pur_PurchaseOrders", poId.ToString())
                    End If
                    If existing.IsDeleted OrElse existing.Status <> PurchaseOrderStatus.Draft Then
                        Throw New InvalidOperationException("Only non-deleted Draft purchase orders can be edited.")
                    End If

                    Dim vendor As Vendor = Await _catalogStore.GetVendorByIdAsync(request.VendorId, tx, RowLockMode.Share, txCt).ConfigureAwait(False)
                    If vendor Is Nothing OrElse vendor.IsDeleted Then
                        Throw New InvalidOperationException($"Active vendor {request.VendorId} was not found.")
                    End If

                    Dim sortedProductIds As List(Of Integer) = validatedLines.Select(Function(l) l.ProductId).OrderBy(Function(x) x).ToList()
                    Dim products As IReadOnlyDictionary(Of Integer, ProductLookupDto) =
                        Await _catalogStore.GetActiveProductsByIdsAsync(tx, sortedProductIds, RowLockMode.Share, txCt).ConfigureAwait(False)

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim user As String = SessionContext.CurrentUsername
                    Dim lines As New List(Of PurchaseOrderLine)(validatedLines.Count)
                    Dim totalAmount As Decimal = 0D

                    For Each dto As CreatePOLineDto In validatedLines
                        Dim prod As ProductLookupDto = Nothing
                        If Not products.TryGetValue(dto.ProductId, prod) Then
                            Throw New InvalidOperationException($"Active product {dto.ProductId} was not found.")
                        End If

                        Dim roundedCost As Decimal = Math.Round(dto.UnitCost, 4, MidpointRounding.ToEven)
                        Dim lineTotal As Decimal = Math.Round(CDec(dto.QuantityOrdered) * roundedCost, 2, MidpointRounding.ToEven)
                        totalAmount += lineTotal

                        lines.Add(New PurchaseOrderLine() With {
                            .PurchaseOrderId = poId,
                            .ProductId = prod.Id,
                            .ProductName = prod.Name,
                            .QuantityOrdered = dto.QuantityOrdered,
                            .UnitCost = roundedCost,
                            .LineTotal = lineTotal,
                            .DefaultVatTreatment = prod.DefaultVatTreatment,
                            .HasExpiry = prod.HasExpiry,
                            .CreatedBy = user,
                            .CreatedAt = utcNow
                        })
                    Next

                    existing.VendorId = vendor.Id
                    existing.VendorName = vendor.Name
                    existing.ExpectedDeliveryDate = normalizedExpected
                    existing.TotalAmount = Math.Round(totalAmount, 2, MidpointRounding.ToEven)
                    existing.Notes = trimmedNotes
                    existing.ModifiedBy = user
                    existing.ModifiedAt = utcNow
                    existing.Lines = lines

                    Dim rows As Integer = Await _intakeStore.UpdateDraftPurchaseOrderWithLinesAsync(tx, existing, expectedRv, txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_PurchaseOrders", poId.ToString())
                    End If

                    existing.RowVersion = expectedRv + 1UL
                    Return existing
                End Function,
                ct)
        End Function

        Public Function SubmitAsync(
            poId As Integer,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.PUR_PO_DRAFT,
                UserRole.ProcurementClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of PurchaseOrder)
                    Dim existing As PurchaseOrder = Await _intakeStore.GetPurchaseOrderByIdAsync(poId, tx, True, txCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Purchase order {poId} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pur_PurchaseOrders", poId.ToString())
                    End If
                    If existing.IsDeleted OrElse existing.Status <> PurchaseOrderStatus.Draft Then
                        Throw New InvalidOperationException("Only non-deleted Draft purchase orders can be submitted.")
                    End If
                    If existing.Lines Is Nothing OrElse existing.Lines.Count = 0 OrElse existing.Lines.Any(Function(l) l.QuantityOrdered <= 0 OrElse l.UnitCost < 0.01D) Then
                        Throw New InvalidOperationException("Purchase order must have at least one valid positive line item before submission.")
                    End If
                    If Not existing.ExpectedDeliveryDate.HasValue Then
                        Throw New InvalidOperationException("Expected delivery date is required before submitting a purchase order.")
                    End If

                    Dim manilaTodayStartUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(ManilaBusinessClock.TodayManila()).StartUtc
                    Dim normalizedExpected As DateTime = ProcurementDateNormalization.NormalizeCalendarDateToManilaMidnightUtc(existing.ExpectedDeliveryDate.Value)
                    If normalizedExpected < manilaTodayStartUtc Then
                        Throw New InvalidOperationException("Expected delivery date cannot be earlier than today (Asia/Manila).")
                    End If

                    Dim vendor As Vendor = Await _catalogStore.GetVendorByIdAsync(existing.VendorId, tx, RowLockMode.Share, txCt).ConfigureAwait(False)
                    If vendor Is Nothing OrElse vendor.IsDeleted Then
                        Throw New InvalidOperationException("Cannot submit purchase order for an archived or missing vendor.")
                    End If

                    Dim sortedProductIds As List(Of Integer) = existing.Lines.Select(Function(l) l.ProductId).Distinct().OrderBy(Function(x) x).ToList()
                    Dim products As IReadOnlyDictionary(Of Integer, ProductLookupDto) =
                        Await _catalogStore.GetActiveProductsByIdsAsync(tx, sortedProductIds, RowLockMode.Share, txCt).ConfigureAwait(False)
                    If products.Count <> sortedProductIds.Count Then
                        Throw New InvalidOperationException("Cannot submit purchase order containing inactive or archived products.")
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim user As String = SessionContext.CurrentUsername
                    Dim rows As Integer = Await _intakeStore.TransitionPurchaseOrderStatusAsync(
                        tx, poId, PurchaseOrderStatus.Draft, PurchaseOrderStatus.Submitted, expectedRowVersion, user, utcNow, txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_PurchaseOrders", poId.ToString())
                    End If

                    Await _intakeStore.InsertActivityLogAsync(
                        tx,
                        New ActivityLogEntry() With {
                            .SourceApp = "VISTA.Procurement",
                            .UserId = SessionContext.CurrentUserId,
                            .Username = user,
                            .UserRole = CInt(SessionContext.CurrentRole),
                            .ActionType = ActivityActionTypes.PO_SUBMITTED,
                            .EntityType = "Pur_PurchaseOrders",
                            .EntityId = poId.ToString(),
                            .Summary = $"Submitted PO {existing.OrderNumber} ({existing.Lines.Count} line(s)).",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = True
                        },
                        txCt).ConfigureAwait(False)

                    existing.Status = PurchaseOrderStatus.Submitted
                    existing.ModifiedBy = user
                    existing.ModifiedAt = utcNow
                    existing.RowVersion = expectedRowVersion + 1UL
                    Return existing
                End Function,
                ct)
        End Function

        Public Function DeleteDraftAsync(
            poId As Integer,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_PO_APPROVE, UserRole.Manager, UserRole.SuperAdmin)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task
                    Dim existing As PurchaseOrder = Await _intakeStore.GetPurchaseOrderByIdAsync(poId, tx, True, txCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Purchase order {poId} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pur_PurchaseOrders", poId.ToString())
                    End If
                    If existing.IsDeleted OrElse existing.Status <> PurchaseOrderStatus.Draft Then
                        Throw New InvalidOperationException("Only non-deleted Draft purchase orders can be deleted.")
                    End If

                    Dim rows As Integer = Await _intakeStore.SoftDeleteDraftPurchaseOrderAsync(
                        tx, poId, expectedRowVersion, SessionContext.CurrentUsername, ManilaBusinessClock.UtcNow(), txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_PurchaseOrders", poId.ToString())
                    End If
                End Function,
                ct)
        End Function

        Public Function VerifyAsync(
            poId As Integer,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)

            Return TransitionManagerStatusAsync(
                poId,
                expectedRowVersion,
                PurchaseOrderStatus.Received,
                PurchaseOrderStatus.Verified,
                "Only Received purchase orders can be verified.",
                ct)
        End Function

        Public Function CloseAsync(
            poId As Integer,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)

            Return TransitionManagerStatusAsync(
                poId,
                expectedRowVersion,
                PurchaseOrderStatus.Verified,
                PurchaseOrderStatus.Closed,
                "Only Verified purchase orders can be closed.",
                ct)
        End Function

        Public Function CancelSubmittedAsync(
            poId As Integer,
            expectedRowVersion As ULong,
            reason As String,
            Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.PUR_PO_APPROVE,
                UserRole.Manager,
                UserRole.SuperAdmin)

            Dim trimmedReason As String = If(reason, String.Empty).Trim()
            If String.IsNullOrWhiteSpace(trimmedReason) Then
                Throw New ArgumentException("Cancellation reason is required.", NameOf(reason))
            End If
            If trimmedReason.Length > 500 Then
                trimmedReason = trimmedReason.Substring(0, 500)
            End If

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of PurchaseOrder)
                    Dim existing As PurchaseOrder = Await _intakeStore.GetPurchaseOrderByIdAsync(poId, tx, True, txCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Purchase order {poId} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pur_PurchaseOrders", poId.ToString())
                    End If
                    If existing.IsDeleted OrElse existing.Status <> PurchaseOrderStatus.Submitted Then
                        Throw New InvalidOperationException("Only non-deleted Submitted purchase orders can be cancelled.")
                    End If
                    If Await _intakeStore.HasGoodsReceiptsForPoAsync(tx, poId, txCt).ConfigureAwait(False) Then
                        Throw New InvalidOperationException("Cannot cancel a purchase order that already has goods receipts.")
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim user As String = SessionContext.CurrentUsername
                    Dim rows As Integer = Await _intakeStore.CancelSubmittedPurchaseOrderAsync(
                        tx, poId, expectedRowVersion, user, utcNow, trimmedReason, txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_PurchaseOrders", poId.ToString())
                    End If

                    existing.Status = PurchaseOrderStatus.Cancelled
                    existing.CancelledBy = user
                    existing.CancelledAt = utcNow
                    existing.CancellationReason = trimmedReason
                    existing.ModifiedBy = user
                    existing.ModifiedAt = utcNow
                    existing.RowVersion = expectedRowVersion + 1UL

                    Await _intakeStore.InsertActivityLogAsync(tx, New ActivityLogEntry() With {
                        .SourceApp = "VISTA.Procurement",
                        .UserId = SessionContext.CurrentUserId,
                        .Username = user,
                        .UserRole = CInt(SessionContext.CurrentRole),
                        .ActionType = ActivityActionTypes.PO_CANCELLED,
                        .EntityType = "Pur_PurchaseOrders",
                        .EntityId = poId.ToString(),
                        .Summary = $"Cancelled PO {existing.OrderNumber} ({existing.VendorName}): {trimmedReason}",
                        .OccurredAtUtc = utcNow,
                        .IsSuccess = True
                    }, txCt).ConfigureAwait(False)

                    Return existing
                End Function,
                ct)
        End Function

        Public Function GetDashboardSummaryAsync(Optional ct As CancellationToken = Nothing) As Task(Of PurchasingDashboardSummaryDto)
            ProcurementAccessGuard.AssertCanView()
            Dim todayManila As Date = ManilaBusinessClock.TodayManila()
            Dim manilaTodayStartUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(todayManila).StartUtc
            Dim startMonth As Date = New Date(todayManila.Year, todayManila.Month, 1).AddMonths(-5)
            Dim sixMonthWindowStartUtc As DateTime = ManilaBusinessClock.GetMonthBoundsUtc(startMonth.Year, startMonth.Month).StartUtc
            Return _intakeStore.GetDashboardSummaryAsync(manilaTodayStartUtc, sixMonthWindowStartUtc, 5, ct)
        End Function

        Private Function TransitionManagerStatusAsync(
            poId As Integer,
            expectedRowVersion As ULong,
            expectedStatus As PurchaseOrderStatus,
            newStatus As PurchaseOrderStatus,
            invalidStatusMessage As String,
            ct As CancellationToken) As Task(Of PurchaseOrder)

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_PO_APPROVE, UserRole.Manager, UserRole.SuperAdmin)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of PurchaseOrder)
                    Dim existing As PurchaseOrder = Await _intakeStore.GetPurchaseOrderByIdAsync(poId, tx, True, txCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Purchase order {poId} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pur_PurchaseOrders", poId.ToString())
                    End If
                    If existing.IsDeleted OrElse existing.Status <> expectedStatus Then
                        Throw New InvalidOperationException(invalidStatusMessage)
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim user As String = SessionContext.CurrentUsername
                    Dim rows As Integer = Await _intakeStore.TransitionPurchaseOrderStatusAsync(
                        tx, poId, expectedStatus, newStatus, expectedRowVersion, user, utcNow, txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_PurchaseOrders", poId.ToString())
                    End If

                    existing.Status = newStatus
                    existing.ModifiedBy = user
                    existing.ModifiedAt = utcNow
                    existing.RowVersion = expectedRowVersion + 1UL
                    Return existing
                End Function,
                ct)
        End Function

        Private Shared Function ValidatePoLines(request As SavePurchaseOrderRequest) As List(Of CreatePOLineDto)
            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If request.Lines Is Nothing OrElse request.Lines.Count = 0 Then
                Throw New ArgumentException("Purchase order must contain at least one line item.", NameOf(request))
            End If

            Dim seenProducts As New HashSet(Of Integer)()
            Dim list As New List(Of CreatePOLineDto)(request.Lines.Count)
            For Each line As CreatePOLineDto In request.Lines
                If line Is Nothing Then
                    Throw New ArgumentException("Purchase order line cannot be null.", NameOf(request))
                End If
                If line.ProductId <= 0 Then
                    Throw New ArgumentException("Purchase order line must specify a valid ProductId.")
                End If
                If Not seenProducts.Add(line.ProductId) Then
                    Throw New ArgumentException($"Duplicate product {line.ProductId} is not allowed on the same purchase order.")
                End If
                If line.QuantityOrdered <= 0 Then
                    Throw New ArgumentOutOfRangeException(NameOf(request), "Ordered quantity must be greater than zero.")
                End If
                If line.UnitCost < 0.01D Then
                    Throw New ArgumentOutOfRangeException(NameOf(request), "Unit cost must be at least 0.01.")
                End If
                list.Add(line)
            Next

            Return list
        End Function
    End Class
End Namespace
