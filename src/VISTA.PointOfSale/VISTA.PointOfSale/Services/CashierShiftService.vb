Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class CashierShiftService
        Private ReadOnly _txRunner As IPosTransactionRunner
        Private ReadOnly _shiftStore As IPosShiftStore
        Private ReadOnly _catalogStore As IPosCatalogAndSalesStore
        Private ReadOnly _paymentIntentStore As IPosPaymentIntentStore

        Public Sub New(
            txRunner As IPosTransactionRunner,
            shiftStore As IPosShiftStore,
            catalogStore As IPosCatalogAndSalesStore,
            Optional paymentIntentStore As IPosPaymentIntentStore = Nothing)

            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If shiftStore Is Nothing Then Throw New ArgumentNullException(NameOf(shiftStore))
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            _txRunner = txRunner
            _shiftStore = shiftStore
            _catalogStore = catalogStore
            _paymentIntentStore = paymentIntentStore
        End Sub

        Public Function GetOpenShiftAsync(
            terminalId As String,
            Optional ct As CancellationToken = Nothing) As Task(Of CashierShift)

            Dim trimmed As String = If(terminalId, String.Empty).Trim()
            If String.IsNullOrEmpty(trimmed) Then
                Throw New ArgumentException("TerminalId is required.", NameOf(terminalId))
            End If
            Return _shiftStore.GetOpenShiftForTerminalAsync(trimmed, Nothing, RowLockMode.None, ct)
        End Function

        Public Function GetShiftHistoryAsync(
            Optional terminalId As String = Nothing,
            Optional limit As Integer = 100,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CashierShift))

            Return _shiftStore.GetShiftHistoryAsync(terminalId, limit, ct)
        End Function

        Public Async Function GetBlockingPaymentIntentsForShiftAsync(
            shiftId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PaymentIntent))

            If shiftId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(shiftId), "ShiftId must be positive.")
            If _paymentIntentStore Is Nothing Then Return Array.Empty(Of PaymentIntent)()

            Dim shift As CashierShift = Await _shiftStore.GetShiftByIdAsync(shiftId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If shift Is Nothing Then Return Array.Empty(Of PaymentIntent)()

            Return Await _paymentIntentStore.GetActiveOrUnresolvedIntentsAsync(shift.TerminalId, shift.Id, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
        End Function

        Public Async Function OpenShiftAsync(
            request As OpenShiftRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of CashierShift)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.POS_SHIFT_OPERATE,
                UserRole.Cashier,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            Dim terminalId As String = If(request.TerminalId, String.Empty).Trim()
            If String.IsNullOrEmpty(terminalId) OrElse terminalId.Length > 32 Then
                Throw New ArgumentException("TerminalId must be between 1 and 32 characters.", NameOf(request))
            End If
            If request.OpeningFloat < 0D Then
                Throw New ArgumentOutOfRangeException(NameOf(request), "Opening float cannot be negative.")
            End If
            If Math.Round(request.OpeningFloat, 2, MidpointRounding.ToEven) <> request.OpeningFloat Then
                Throw New ArgumentException("Opening float cannot exceed 2 decimal places.", NameOf(request))
            End If

            Dim notes As String = If(String.IsNullOrWhiteSpace(request.Notes), Nothing, request.Notes.Trim())
            If notes IsNot Nothing AndAlso notes.Length > 255 Then
                Throw New ArgumentException("Shift notes cannot exceed 255 characters.", NameOf(request))
            End If

            Dim currentUserId As Integer = SessionContext.CurrentUserId
            Dim currentUsername As String = SessionContext.CurrentUsername

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of CashierShift)
                    Dim existingOpen As CashierShift = Await _shiftStore.GetOpenShiftForTerminalAsync(
                        terminalId, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If existingOpen IsNot Nothing Then
                        Throw New InvalidOperationException($"Terminal '{terminalId}' already has an open shift (#{existingOpen.Id}) opened by '{existingOpen.CashierUsername}'.")
                    End If

                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())
                    Dim shift As New CashierShift() With {
                        .TerminalId = terminalId,
                        .CashierUserId = currentUserId,
                        .CashierUsername = currentUsername,
                        .Status = CashierShiftStatus.Open,
                        .OpeningFloat = request.OpeningFloat,
                        .OpenedAtUtc = utcNow,
                        .Notes = notes,
                        .RowVersion = 1UL
                    }
                    shift.Id = Await _shiftStore.InsertShiftAsync(tx, shift, attemptCt).ConfigureAwait(False)
                    Return shift
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function GetXReadingAsync(
            shiftId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of XReadingReport)

            If shiftId <= 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(shiftId), "ShiftId must be positive.")
            End If

            Dim shift As CashierShift = Await _shiftStore.GetShiftByIdAsync(shiftId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If shift Is Nothing Then
                Throw New InvalidOperationException($"Cashier shift #{shiftId} was not found.")
            End If

            Dim totals As ShiftCashActivityTotals = Await _shiftStore.GetShiftCashActivityTotalsAsync(shiftId, Nothing, ct).ConfigureAwait(False)
            Dim expectedCash As Decimal = ComputeExpectedCash(shift.OpeningFloat, totals)
            Dim grossSales As Decimal = Math.Round(
                totals.CashSalesTotal + totals.GCashSalesTotal + totals.BankTransferSalesTotal + totals.CreditSalesTotal,
                2,
                MidpointRounding.ToEven)

            Return New XReadingReport() With {
                .Shift = shift,
                .GeneratedAtUtc = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow()),
                .Activity = totals,
                .ExpectedCash = expectedCash,
                .GrossSalesTotal = grossSales
            }
        End Function

        Public Async Function CloseShiftAsync(
            request As CloseShiftRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of ShiftCloseSummary)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.POS_SHIFT_OPERATE,
                UserRole.Cashier,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If request.ShiftId <= 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(request), "ShiftId must be positive.")
            End If
            If request.ClosingFloat < 0D Then
                Throw New ArgumentOutOfRangeException(NameOf(request), "Closing float cannot be negative.")
            End If
            If Math.Round(request.ClosingFloat, 2, MidpointRounding.ToEven) <> request.ClosingFloat Then
                Throw New ArgumentException("Closing float cannot exceed 2 decimal places.", NameOf(request))
            End If

            Dim notes As String = If(String.IsNullOrWhiteSpace(request.Notes), Nothing, request.Notes.Trim())
            If notes IsNot Nothing AndAlso notes.Length > 255 Then
                Throw New ArgumentException("Shift notes cannot exceed 255 characters.", NameOf(request))
            End If

            Dim currentUserId As Integer = SessionContext.CurrentUserId
            Dim currentUsername As String = SessionContext.CurrentUsername

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of ShiftCloseSummary)
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())

                    ' 1. Acc_FinancialPeriods (LOCK IN SHARE MODE)
                    Dim periodId As Integer? = Await _catalogStore.GetOpenManilaPeriodIdAsync(tx, utcNow, attemptCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException("Current accounting period is closed or missing. Contact your Accountant.")
                    End If

                    ' 2. Pos_CashierShifts (FOR UPDATE)
                    Dim shift As CashierShift = Await _shiftStore.GetShiftByIdAsync(
                        request.ShiftId, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If shift Is Nothing Then
                        Throw New InvalidOperationException($"Cashier shift #{request.ShiftId} was not found.")
                    End If
                    If shift.RowVersion <> request.ExpectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pos_CashierShifts", request.ShiftId.ToString())
                    End If
                    If shift.Status <> CashierShiftStatus.Open Then
                        Throw New InvalidOperationException($"Cashier shift #{request.ShiftId} is already closed.")
                    End If

                    ' 3. Block shift close if unresolved e-wallet payment intents remain (with manager override for expired Pending only)
                    If _paymentIntentStore IsNot Nothing Then
                        Dim blockingIntents As IReadOnlyList(Of PaymentIntent) =
                            Await _paymentIntentStore.GetBlockingIntentsForShiftLockedAsync(tx, shift.Id, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                        If blockingIntents.Count > 0 Then
                            Dim hasNonPending As Boolean = blockingIntents.Any(Function(i) i.Status <> PaymentIntentStatus.Pending)
                            If hasNonPending Then
                                Throw New InvalidOperationException("Cannot close shift while Paid, PaidUnreconciled, RefundingUnreconciled, or RefundingVoid e-wallet intents remain. Resolve them before closing.")
                            End If

                            If Not request.OverrideExpiredPendingIntents Then
                                Throw New InvalidOperationException("Cannot close shift while Pending e-wallet payment intents remain on this shift.")
                            End If

                            Dim overrideReason As String = If(request.OverrideReason, String.Empty).Trim()
                            If String.IsNullOrEmpty(overrideReason) OrElse overrideReason.Length > 255 Then
                                Throw New ArgumentException("OverrideReason (1..255 characters) is required when overriding expired Pending intents.", NameOf(request))
                            End If

                            Dim effectiveAuthorizer As String
                            If SessionContext.CurrentRole = UserRole.Manager OrElse SessionContext.CurrentRole = UserRole.SuperAdmin Then
                                SessionWriteGuard.AssertHasPermission(PermissionCodes.POS_SHIFT_OVERRIDE)
                                effectiveAuthorizer = SessionContext.CurrentUsername
                            Else
                                If String.IsNullOrWhiteSpace(request.OverrideAuthorizedBy) Then
                                    Throw New ArgumentException("Manager authorization (OverrideAuthorizedBy) is required for Cashier shift-close overrides.", NameOf(request))
                                End If
                                effectiveAuthorizer = request.OverrideAuthorizedBy.Trim()
                                Dim validAuth As Boolean = Await _catalogStore.IsActiveAuthorizerAsync(tx, effectiveAuthorizer, attemptCt).ConfigureAwait(False)
                                If Not validAuth Then
                                    Throw New InvalidOperationException($"Manager override account '{effectiveAuthorizer}' is not an active unlocked Manager or SuperAdmin.")
                                End If
                            End If

                            For Each pendingIntent As PaymentIntent In blockingIntents
                                If utcNow < pendingIntent.ExpiresAt Then
                                    Throw New InvalidOperationException($"Pending payment intent #{pendingIntent.Id} has not expired yet (expires at {pendingIntent.ExpiresAt:u}) and cannot be overridden.")
                                End If
                                Dim ovrAffected As Integer = Await _paymentIntentStore.TransitionStatusAsync(
                                    tx,
                                    pendingIntent.Id,
                                    pendingIntent.RowVersion,
                                    PaymentIntentStatus.Pending,
                                    PaymentIntentStatus.Cancelled,
                                    authorizedBy:=effectiveAuthorizer,
                                    overrideReason:=overrideReason,
                                    cancelledAtUtc:=utcNow,
                                    ct:=attemptCt).ConfigureAwait(False)
                                If ovrAffected <> 1 Then
                                    Throw New ConcurrencyConflictException("Pos_PaymentIntents", pendingIntent.Id.ToString())
                                End If
                            Next
                        End If
                    ElseIf Await _shiftStore.HasBlockingPaymentIntentsForShiftAsync(tx, shift.Id, attemptCt).ConfigureAwait(False) Then
                        Throw New InvalidOperationException("Cannot close shift while unresolved e-wallet payment intents remain on this shift.")
                    End If

                    ' 4. Snapshot ExpectedCash & CashVariance
                    Dim totals As ShiftCashActivityTotals = Await _shiftStore.GetShiftCashActivityTotalsAsync(shift.Id, tx, attemptCt).ConfigureAwait(False)
                    Dim expectedCash As Decimal = ComputeExpectedCash(shift.OpeningFloat, totals)
                    Dim cashVariance As Decimal = Math.Round(request.ClosingFloat - expectedCash, 2, MidpointRounding.ToEven)
                    Dim mergedNotes As String = If(notes, shift.Notes)

                    Dim affected As Integer = Await _shiftStore.CloseShiftAsync(
                        tx,
                        shift.Id,
                        request.ExpectedRowVersion,
                        expectedCash,
                        request.ClosingFloat,
                        cashVariance,
                        currentUserId,
                        utcNow,
                        mergedNotes,
                        attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pos_CashierShifts", shift.Id.ToString())
                    End If

                    shift.Status = CashierShiftStatus.Closed
                    shift.ExpectedCash = expectedCash
                    shift.ClosingFloat = request.ClosingFloat
                    shift.CashVariance = cashVariance
                    shift.ClosedByUserId = currentUserId
                    shift.ClosedByUsername = currentUsername
                    shift.ClosedAtUtc = utcNow
                    shift.Notes = mergedNotes
                    shift.RowVersion = request.ExpectedRowVersion + 1UL

                    ' 5. Post Cash Short/Over GL LAST when CashVariance <> 0
                    Dim varianceJeId As Integer? = Nothing
                    If cashVariance <> 0D Then
                        Dim absVariance As Decimal = Math.Abs(cashVariance)
                        Dim builder As New JournalPostingBuilder()
                        If cashVariance < 0D Then
                            builder.AddDebit(GlAccountCodes.CashShortOver, absVariance, $"Shift #{shift.Id} cash shortage")
                            builder.AddCredit(GlAccountCodes.CashOnHand, absVariance, $"Shift #{shift.Id} drawer shortage")
                        Else
                            builder.AddDebit(GlAccountCodes.CashOnHand, absVariance, $"Shift #{shift.Id} cash overage")
                            builder.AddCredit(GlAccountCodes.CashShortOver, absVariance, $"Shift #{shift.Id} drawer overage")
                        End If

                        Dim draft As JournalPostingDraft = builder.Build(
                            JournalEntryType.Operational,
                            "VISTA.PointOfSale",
                            $"SHIFT-{shift.Id}",
                            periodId.Value,
                            utcNow,
                            $"Shift #{shift.Id} ({shift.TerminalId}) close cash variance",
                            currentUsername)
                        varianceJeId = Await _catalogStore.InsertJournalEntryAsync(tx, draft, attemptCt).ConfigureAwait(False)
                    End If

                    Dim grossSales As Decimal = Math.Round(
                        totals.CashSalesTotal + totals.GCashSalesTotal + totals.BankTransferSalesTotal + totals.CreditSalesTotal,
                        2,
                        MidpointRounding.ToEven)

                    Dim zReading As New ZReadingReport() With {
                        .Shift = shift,
                        .GeneratedAtUtc = utcNow,
                        .Activity = totals,
                        .ExpectedCash = expectedCash,
                        .ClosingFloat = request.ClosingFloat,
                        .CashVariance = cashVariance,
                        .GrossSalesTotal = grossSales
                    }

                    Return New ShiftCloseSummary() With {
                        .Shift = shift,
                        .ZReading = zReading,
                        .VarianceJournalEntryId = varianceJeId
                    }
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Private Shared Function ComputeExpectedCash(openingFloat As Decimal, totals As ShiftCashActivityTotals) As Decimal
            Return Math.Round(
                openingFloat + totals.CashSalesTotal + totals.CashCreditPaymentsTotal - totals.CashSalesReturnsTotal - totals.CashIntentRefundsTotal,
                2,
                MidpointRounding.ToEven)
        End Function
    End Class
End Namespace
