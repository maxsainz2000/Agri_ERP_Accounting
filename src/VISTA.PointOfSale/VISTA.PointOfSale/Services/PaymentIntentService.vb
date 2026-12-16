Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Net.Http
Imports System.Text.Json
Imports System.Threading
Imports MySqlConnector
Imports VISTA.PointOfSale.Calculators
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security

Namespace Services
    ''' <summary>
    ''' Orchestrates lock-free Pos_PaymentIntents lifecycle, Xendit checkout/polling,
    ''' PaidUnreconciled (2190) recovery, manager overrides, and post-login reconciliation.
    ''' </summary>
    Public NotInheritable Class PaymentIntentService
        Private ReadOnly _txRunner As IPosTransactionRunner
        Private ReadOnly _intentStore As IPosPaymentIntentStore
        Private ReadOnly _shiftStore As IPosShiftStore
        Private ReadOnly _catalogStore As IPosCatalogAndSalesStore
        Private ReadOnly _receiptStore As IPosReceiptAndVatStore
        Private ReadOnly _checkoutService As CheckoutService
        Private ReadOnly _voidService As VoidTransactionService
        Private ReadOnly _gatewayClient As IPaymentGatewayClient

        Public Sub New(
            txRunner As IPosTransactionRunner,
            intentStore As IPosPaymentIntentStore,
            shiftStore As IPosShiftStore,
            catalogStore As IPosCatalogAndSalesStore,
            receiptStore As IPosReceiptAndVatStore,
            checkoutService As CheckoutService,
            voidService As VoidTransactionService,
            gatewayClient As IPaymentGatewayClient)

            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If intentStore Is Nothing Then Throw New ArgumentNullException(NameOf(intentStore))
            If shiftStore Is Nothing Then Throw New ArgumentNullException(NameOf(shiftStore))
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            If receiptStore Is Nothing Then Throw New ArgumentNullException(NameOf(receiptStore))
            If checkoutService Is Nothing Then Throw New ArgumentNullException(NameOf(checkoutService))
            If voidService Is Nothing Then Throw New ArgumentNullException(NameOf(voidService))
            If gatewayClient Is Nothing Then Throw New ArgumentNullException(NameOf(gatewayClient))

            _txRunner = txRunner
            _intentStore = intentStore
            _shiftStore = shiftStore
            _catalogStore = catalogStore
            _receiptStore = receiptStore
            _checkoutService = checkoutService
            _voidService = voidService
            _gatewayClient = gatewayClient
        End Sub

        Public Function GetPaymentIntentByIdAsync(
            paymentIntentId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of PaymentIntent)

            If paymentIntentId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(paymentIntentId), "PaymentIntentId must be positive.")
            Return _intentStore.GetPaymentIntentByIdAsync(paymentIntentId, Nothing, RowLockMode.None, ct)
        End Function

        Public Function GetActiveOrUnresolvedIntentsAsync(
            terminalId As String,
            Optional shiftId As Integer? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PaymentIntent))

            Dim trimmed As String = If(terminalId, String.Empty).Trim()
            If String.IsNullOrEmpty(trimmed) Then Throw New ArgumentException("TerminalId is required.", NameOf(terminalId))
            Return _intentStore.GetActiveOrUnresolvedIntentsAsync(trimmed, shiftId, Nothing, RowLockMode.None, ct)
        End Function

        Public Async Function CreatePaymentIntentAsync(
            request As CreatePaymentIntentRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of PaymentIntent)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.POS_CHECKOUT,
                UserRole.Cashier,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If request.CheckoutRequest Is Nothing Then Throw New ArgumentNullException(NameOf(request.CheckoutRequest))

            If Not _gatewayClient.IsConfigured Then
                Throw New InvalidOperationException("E-wallet payment gateway is not configured. Set PaymentGateway:SecretKey in appsettings.json.")
            End If

            Dim chk As CheckoutRequest = request.CheckoutRequest
            Dim terminalId As String = If(chk.TerminalId, String.Empty).Trim()
            If String.IsNullOrEmpty(terminalId) OrElse terminalId.Length > 32 Then
                Throw New ArgumentException("TerminalId must be between 1 and 32 characters.", NameOf(request))
            End If
            If Not chk.ShiftId.HasValue OrElse chk.ShiftId.Value <= 0 Then
                Throw New ArgumentException("An open Cashier ShiftId is required for e-wallet checkout.", NameOf(request))
            End If
            If chk.PaymentMethod <> PaymentMethod.GCash AndAlso chk.PaymentMethod <> PaymentMethod.BankTransfer Then
                Throw New ArgumentException("E-wallet payment intents require PaymentMethod.GCash or PaymentMethod.BankTransfer.", NameOf(request))
            End If
            If chk.Items Is Nothing OrElse chk.Items.Count = 0 Then
                Throw New ArgumentException("At least one item is required for e-wallet checkout.", NameOf(request))
            End If
            If chk.ExpectedGrandTotal <= 0D Then
                Throw New ArgumentOutOfRangeException(NameOf(request), "E-wallet checkout total must be greater than zero.")
            End If
            If request.ExpirySeconds < 30 OrElse request.ExpirySeconds > 86400 Then
                Throw New ArgumentOutOfRangeException(NameOf(request), "ExpirySeconds must be between 30 and 86400.")
            End If

            Dim orderedItems As List(Of CheckoutItemRequest) = chk.Items.OrderBy(Function(i) i.ProductId).ToList()
            Dim orderedProductIds As List(Of Integer) = orderedItems.Select(Function(i) i.ProductId).Distinct().ToList()
            Dim currentUser As String = SessionContext.CurrentUsername

            ' TX1: Validate period, shift, prices, stock, and persist Pending PaymentIntent with CartSnapshotJson
            Dim createdIntent As PaymentIntent = Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of PaymentIntent)
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())
                    Dim manilaNow As DateTime = PosDateNormalization.ToManilaDateTime(utcNow)
                    Dim manilaTodayStartUtc As DateTime = PosDateNormalization.GetManilaDayRangeUtc(manilaNow.Date).StartUtc

                    Dim periodId As Integer? = Await _catalogStore.GetOpenManilaPeriodIdAsync(tx, utcNow, attemptCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException("Current accounting period is closed or missing. Contact your Accountant.")
                    End If

                    Dim shift As CashierShift = Await _shiftStore.GetShiftByIdAsync(chk.ShiftId.Value, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                    If shift Is Nothing OrElse shift.Status <> CashierShiftStatus.Open Then
                        Throw New InvalidOperationException($"Cashier shift #{chk.ShiftId.Value} is missing or closed.")
                    End If
                    If Not String.Equals(shift.TerminalId, terminalId, StringComparison.OrdinalIgnoreCase) Then
                        Throw New InvalidOperationException($"Cashier shift #{chk.ShiftId.Value} belongs to terminal '{shift.TerminalId}', not '{terminalId}'.")
                    End If

                    Dim vatConfig As VatConfiguration = Await _receiptStore.GetVatConfigurationAsync(tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                    Dim lockedProducts As IReadOnlyDictionary(Of Integer, PosProductCatalogItem) =
                        Await _catalogStore.GetProductsLockedForCheckoutAsync(tx, orderedProductIds, attemptCt).ConfigureAwait(False)

                    Dim calcInputs As New List(Of CheckoutCalculationInput)(orderedItems.Count)
                    Dim snapshotItems As New List(Of CheckoutItemRequest)(orderedItems.Count)
                    For Each item As CheckoutItemRequest In orderedItems
                        If item Is Nothing OrElse item.ProductId <= 0 OrElse item.Quantity <= 0 Then
                            Throw New ArgumentException("Checkout items must have positive ProductId and Quantity.", NameOf(request))
                        End If
                        Dim prod As PosProductCatalogItem = Nothing
                        If Not lockedProducts.TryGetValue(item.ProductId, prod) OrElse Not prod.IsActive Then
                            Throw New InvalidOperationException($"Product #{item.ProductId} is unavailable or inactive.")
                        End If
                        If prod.RetailPrice <> item.ExpectedUnitPrice Then
                            Throw New ConcurrencyConflictException("Inv_Products", item.ProductId.ToString(), $"Unit price for '{prod.ProductName}' changed to {prod.RetailPrice:N2}.")
                        End If

                        Dim batches As IReadOnlyList(Of StockBatchSnapshot) =
                            Await _catalogStore.GetAvailableBatchesLockedAsync(tx, item.ProductId, manilaTodayStartUtc, attemptCt).ConfigureAwait(False)
                        Dim avail As Integer = batches.Sum(Function(b) b.QuantityRemaining)
                        If avail < item.Quantity Then
                            Throw New InvalidOperationException($"Insufficient unexpired stock for '{prod.Sku}' ({prod.ProductName}). Available: {avail}, Requested: {item.Quantity}.")
                        End If

                        calcInputs.Add(New CheckoutCalculationInput() With {
                            .ProductId = prod.ProductId,
                            .Quantity = item.Quantity,
                            .UnitPrice = prod.RetailPrice,
                            .Treatment = prod.DefaultVatTreatment
                        })
                        snapshotItems.Add(New CheckoutItemRequest() With {
                            .ProductId = prod.ProductId,
                            .Quantity = item.Quantity,
                            .ExpectedUnitPrice = prod.RetailPrice
                        })
                    Next

                    Dim calcResult As CheckoutCalculationResult = PosVatAndDiscountCalculator.ComputeCheckoutLines(calcInputs, chk.CartDiscountAmount, vatConfig)
                    If vatConfig.IsVatRegistered <> chk.ExpectedIsVatRegistered OrElse
                       calcResult.VatAmount <> chk.ExpectedVatAmount OrElse
                       calcResult.GrandTotal <> chk.ExpectedGrandTotal Then
                        Throw New ConcurrencyConflictException("Pos_VatConfiguration", "1", "Checkout totals or VAT configuration changed. Please review updated totals before confirming.")
                    End If

                    Dim snapshotReq As New CheckoutRequest() With {
                        .TerminalId = terminalId,
                        .ShiftId = chk.ShiftId.Value,
                        .CustomerName = If(String.IsNullOrWhiteSpace(chk.CustomerName), Nothing, chk.CustomerName.Trim()),
                        .Items = snapshotItems,
                        .CartDiscountAmount = chk.CartDiscountAmount,
                        .DiscountCategory = chk.DiscountCategory,
                        .DiscountAuthorizedBy = chk.DiscountAuthorizedBy,
                        .ExpectedIsVatRegistered = vatConfig.IsVatRegistered,
                        .ExpectedVatAmount = calcResult.VatAmount,
                        .ExpectedGrandTotal = calcResult.GrandTotal,
                        .PaymentMethod = chk.PaymentMethod,
                        .AmountTendered = calcResult.GrandTotal,
                        .UseSnapshotPricing = True
                    }

                    Dim intent As New PaymentIntent() With {
                        .TerminalId = terminalId,
                        .ShiftId = chk.ShiftId.Value,
                        .PaymentMethod = chk.PaymentMethod,
                        .Amount = calcResult.GrandTotal,
                        .CartSnapshotJson = JsonSerializer.Serialize(snapshotReq),
                        .GatewayProvider = _gatewayClient.ProviderName,
                        .Status = PaymentIntentStatus.Pending,
                        .ExpiresAt = utcNow.AddSeconds(request.ExpirySeconds),
                        .CreatedBy = currentUser,
                        .CreatedAtUtc = utcNow,
                        .RowVersion = 1UL
                    }
                    intent.Id = Await _intentStore.InsertPaymentIntentAsync(tx, intent, attemptCt).ConfigureAwait(False)
                    Return intent
                End Function,
                ct).ConfigureAwait(False)

            ' External HTTP call strictly outside any MariaDB transaction
            Dim gatewayRef As String = $"VISTA-PI-{createdIntent.Id}"
            Dim gwSession As GatewaySessionResult = Nothing
            Dim createEx As Exception = Nothing
            Try
                gwSession = Await _gatewayClient.CreateCheckoutSessionAsync(
                    createdIntent.Amount,
                    $"VISTA POS {terminalId} ({gatewayRef})",
                    request.PaymentMethodTypes,
                    gatewayRef,
                    ct).ConfigureAwait(False)
            Catch ex As Exception
                createEx = ex
            End Try
            If createEx IsNot Nothing Then
                Await TryMarkIntentFailedAsync(createdIntent.Id, createdIntent.RowVersion, ct).ConfigureAwait(False)
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(createEx).Throw()
            End If

            Dim effectiveExpiry As DateTime = createdIntent.ExpiresAt
            If gwSession.ExpiresAtUtc.HasValue AndAlso gwSession.ExpiresAtUtc.Value < effectiveExpiry Then
                effectiveExpiry = PosDateNormalization.TruncateToMicroseconds(gwSession.ExpiresAtUtc.Value)
            End If

            ' TX2: Persist GatewaySessionId, CheckoutUrl & ReferenceNumber
            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of PaymentIntent)
                    Dim locked As PaymentIntent = Await _intentStore.GetPaymentIntentByIdAsync(
                        createdIntent.Id, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If locked Is Nothing Then
                        Throw New InvalidOperationException($"Payment intent #{createdIntent.Id} disappeared during gateway session binding.")
                    End If

                    Dim affected As Integer = Await _intentStore.UpdateGatewaySessionAsync(
                        tx,
                        locked.Id,
                        locked.RowVersion,
                        gwSession.SessionId,
                        gwSession.CheckoutUrl,
                        If(String.IsNullOrWhiteSpace(gwSession.ReferenceNumber), gatewayRef, gwSession.ReferenceNumber),
                        effectiveExpiry,
                        attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pos_PaymentIntents", locked.Id.ToString())
                    End If

                    locked.GatewaySessionId = gwSession.SessionId
                    locked.CheckoutUrl = gwSession.CheckoutUrl
                    locked.GatewayReferenceNumber = If(String.IsNullOrWhiteSpace(gwSession.ReferenceNumber), gatewayRef, gwSession.ReferenceNumber)
                    locked.ExpiresAt = effectiveExpiry
                    locked.RowVersion += 1UL
                    Return locked
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function PollAndCompleteAsync(
            paymentIntentId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of PaymentIntentPollResult)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.POS_CHECKOUT,
                UserRole.Cashier,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If paymentIntentId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(paymentIntentId), "PaymentIntentId must be positive.")

            Dim intent As PaymentIntent = Await _intentStore.GetPaymentIntentByIdAsync(paymentIntentId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If intent Is Nothing Then
                Throw New InvalidOperationException($"Payment intent #{paymentIntentId} was not found.")
            End If

            If intent.Status = PaymentIntentStatus.Completed OrElse
               intent.Status = PaymentIntentStatus.Failed OrElse
               intent.Status = PaymentIntentStatus.Expired OrElse
               intent.Status = PaymentIntentStatus.Cancelled OrElse
               intent.Status = PaymentIntentStatus.Refunded Then
                Return New PaymentIntentPollResult() With {.Intent = intent, .IsTerminal = True}
            End If

            If intent.Status = PaymentIntentStatus.PaidUnreconciled OrElse
               intent.Status = PaymentIntentStatus.RefundingUnreconciled OrElse
               intent.Status = PaymentIntentStatus.RefundingVoid Then
                Return New PaymentIntentPollResult() With {
                    .Intent = intent,
                    .IsTerminal = False,
                    .FailureMessage = $"Payment intent #{intent.Id} is in recovery state '{intent.Status}'."
                }
            End If

            If intent.Status = PaymentIntentStatus.Pending Then
                If String.IsNullOrWhiteSpace(intent.GatewaySessionId) Then
                    Throw New InvalidOperationException($"Payment intent #{intent.Id} has no GatewaySessionId.")
                End If

                Dim statusRes As GatewaySessionStatusResult = Await _gatewayClient.GetSessionStatusAsync(intent.GatewaySessionId, ct).ConfigureAwait(False)
                If statusRes.Status = PaymentIntentStatus.Pending Then
                    Return New PaymentIntentPollResult() With {.Intent = intent, .IsTerminal = False}
                End If

                If statusRes.Status = PaymentIntentStatus.Expired OrElse
                   statusRes.Status = PaymentIntentStatus.Cancelled OrElse
                   statusRes.Status = PaymentIntentStatus.Failed Then
                    intent = Await TransitionIntentSimpleAsync(intent.Id, PaymentIntentStatus.Pending, statusRes.Status, Nothing, ct).ConfigureAwait(False)
                    Return New PaymentIntentPollResult() With {.Intent = intent, .IsTerminal = True}
                End If

                If statusRes.Status = PaymentIntentStatus.Paid Then
                    Dim resolvedRef As String = If(String.IsNullOrWhiteSpace(statusRes.PaymentId), intent.GatewaySessionId, statusRes.PaymentId)
                    intent = Await TransitionIntentSimpleAsync(intent.Id, PaymentIntentStatus.Pending, PaymentIntentStatus.Paid, resolvedRef, ct).ConfigureAwait(False)
                End If
            End If

            Return Await CompletePaidIntentOrMarkUnreconciledAsync(intent, ct).ConfigureAwait(False)
        End Function

        Public Async Function ExpireOrCancelIntentAsync(
            paymentIntentId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of PaymentIntent)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.POS_CHECKOUT,
                UserRole.Cashier,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If paymentIntentId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(paymentIntentId), "PaymentIntentId must be positive.")

            Dim intent As PaymentIntent = Await _intentStore.GetPaymentIntentByIdAsync(paymentIntentId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If intent Is Nothing Then
                Throw New InvalidOperationException($"Payment intent #{paymentIntentId} was not found.")
            End If

            If intent.Status = PaymentIntentStatus.Cancelled OrElse
               intent.Status = PaymentIntentStatus.Expired OrElse
               intent.Status = PaymentIntentStatus.Failed Then
                Return intent
            End If

            If intent.Status <> PaymentIntentStatus.Pending Then
                Throw New InvalidOperationException($"Cannot cancel payment intent #{intent.Id} in status '{intent.Status}'.")
            End If

            ' Guard against last-millisecond payment confirmation before expiring
            If Not String.IsNullOrWhiteSpace(intent.GatewaySessionId) Then
                Dim gwStatus As GatewaySessionStatusResult = Await _gatewayClient.GetSessionStatusAsync(intent.GatewaySessionId, ct).ConfigureAwait(False)
                If gwStatus.Status = PaymentIntentStatus.Paid Then
                    Dim resolvedRef As String = If(String.IsNullOrWhiteSpace(gwStatus.PaymentId), intent.GatewaySessionId, gwStatus.PaymentId)
                    Dim paidIntent As PaymentIntent = Await TransitionIntentSimpleAsync(
                        intent.Id, PaymentIntentStatus.Pending, PaymentIntentStatus.Paid, resolvedRef, ct).ConfigureAwait(False)
                    Dim pollOutcome As PaymentIntentPollResult = Await CompletePaidIntentOrMarkUnreconciledAsync(paidIntent, ct).ConfigureAwait(False)
                    Return pollOutcome.Intent
                End If

                Dim expiredOk As Boolean = Await _gatewayClient.ExpireSessionAsync(intent.GatewaySessionId, ct).ConfigureAwait(False)
                If Not expiredOk Then
                    Throw New InvalidOperationException($"Gateway refused to expire session '{intent.GatewaySessionId}'; check payment status.")
                End If
            End If

            Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())
            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of PaymentIntent)
                    Dim locked As PaymentIntent = Await _intentStore.GetPaymentIntentByIdAsync(
                        intent.Id, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If locked Is Nothing Then Throw New InvalidOperationException($"Payment intent #{intent.Id} not found.")
                    If locked.Status = PaymentIntentStatus.Cancelled OrElse locked.Status = PaymentIntentStatus.Expired Then
                        Return locked
                    End If
                    If locked.Status <> PaymentIntentStatus.Pending Then
                        Throw New InvalidOperationException($"Payment intent #{locked.Id} transitioned to '{locked.Status}' before cancellation.")
                    End If

                    Dim affected As Integer = Await _intentStore.TransitionStatusAsync(
                        tx,
                        locked.Id,
                        locked.RowVersion,
                        PaymentIntentStatus.Pending,
                        PaymentIntentStatus.Cancelled,
                        cancelledAtUtc:=utcNow,
                        ct:=attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pos_PaymentIntents", locked.Id.ToString())
                    End If
                    locked.Status = PaymentIntentStatus.Cancelled
                    locked.CancelledAt = utcNow
                    locked.RowVersion += 1UL
                    Return locked
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function RetryUnreconciledCheckoutAsync(
            paymentIntentId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of CheckoutResult)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.POS_CHECKOUT,
                UserRole.Cashier,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If paymentIntentId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(paymentIntentId), "PaymentIntentId must be positive.")

            Dim intent As PaymentIntent = Await _intentStore.GetPaymentIntentByIdAsync(paymentIntentId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If intent Is Nothing Then
                Throw New InvalidOperationException($"Payment intent #{paymentIntentId} was not found.")
            End If
            If intent.Status <> PaymentIntentStatus.PaidUnreconciled Then
                Throw New InvalidOperationException($"Retry checkout requires PaidUnreconciled status (current: '{intent.Status}').")
            End If

            Dim snapshotReq As CheckoutRequest = DeserializeSnapshotRequest(intent)
            snapshotReq.PaymentIntentId = intent.Id
            snapshotReq.UseSnapshotPricing = True
            snapshotReq.IsUnreconciledRetry = True
            snapshotReq.ExpectedPaymentIntentRowVersion = intent.RowVersion

            Return Await _checkoutService.CompleteCheckoutAsync(snapshotReq, ct).ConfigureAwait(False)
        End Function

        Public Async Function RefundUnreconciledViaGatewayAsync(
            paymentIntentId As Integer,
            reason As String,
            Optional ct As CancellationToken = Nothing) As Task(Of PaymentIntent)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.POS_SHIFT_OVERRIDE,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If paymentIntentId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(paymentIntentId), "PaymentIntentId must be positive.")
            Dim cleanReason As String = If(reason, String.Empty).Trim()
            If String.IsNullOrEmpty(cleanReason) OrElse cleanReason.Length > 255 Then
                Throw New ArgumentException("Refund reason must be between 1 and 255 characters.", NameOf(reason))
            End If

            Dim currentUser As String = SessionContext.CurrentUsername

            ' Phase 1 TX: PaidUnreconciled -> RefundingUnreconciled (FOR UPDATE)
            Dim refundingIntent As PaymentIntent = Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of PaymentIntent)
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())
                    Dim periodId As Integer? = Await _catalogStore.GetOpenManilaPeriodIdAsync(tx, utcNow, attemptCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException("Current accounting period is closed or missing.")
                    End If

                    Dim locked As PaymentIntent = Await _intentStore.GetPaymentIntentByIdAsync(
                        paymentIntentId, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If locked Is Nothing Then
                        Throw New InvalidOperationException($"Payment intent #{paymentIntentId} was not found.")
                    End If

                    If locked.Status = PaymentIntentStatus.RefundingUnreconciled Then
                        Return locked
                    End If
                    If locked.Status <> PaymentIntentStatus.PaidUnreconciled Then
                        Throw New InvalidOperationException($"Gateway refund requires PaidUnreconciled status (current: '{locked.Status}').")
                    End If

                    Dim affected As Integer = Await _intentStore.TransitionStatusAsync(
                        tx,
                        locked.Id,
                        locked.RowVersion,
                        PaymentIntentStatus.PaidUnreconciled,
                        PaymentIntentStatus.RefundingUnreconciled,
                        voidReason:=cleanReason,
                        authorizedBy:=currentUser,
                        ct:=attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pos_PaymentIntents", locked.Id.ToString())
                    End If

                    locked.Status = PaymentIntentStatus.RefundingUnreconciled
                    locked.VoidReason = cleanReason
                    locked.AuthorizedBy = currentUser
                    locked.RowVersion += 1UL
                    Return locked
                End Function,
                ct).ConfigureAwait(False)

            Return Await ExecuteRefundingUnreconciledGatewayCallAsync(refundingIntent, cleanReason, ct).ConfigureAwait(False)
        End Function

        Public Async Function RefundUnreconciledAsCashAsync(
            paymentIntentId As Integer,
            refundShiftId As Integer,
            reason As String,
            Optional authorizedBy As String = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of PaymentIntent)

            SessionWriteGuard.AssertCanWrite(
                UserRole.Cashier,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If paymentIntentId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(paymentIntentId), "PaymentIntentId must be positive.")
            If refundShiftId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(refundShiftId), "RefundShiftId must be positive.")
            Dim cleanReason As String = If(reason, String.Empty).Trim()
            If String.IsNullOrEmpty(cleanReason) OrElse cleanReason.Length > 255 Then
                Throw New ArgumentException("Cash refund reason must be between 1 and 255 characters.", NameOf(reason))
            End If

            Dim requiresAuthorizerCheck As Boolean = False
            Dim effectiveAuthorizer As String
            If SessionContext.CurrentRole = UserRole.Manager OrElse SessionContext.CurrentRole = UserRole.SuperAdmin Then
                SessionWriteGuard.AssertHasPermission(PermissionCodes.POS_SHIFT_OVERRIDE)
                effectiveAuthorizer = SessionContext.CurrentUsername
            Else
                If String.IsNullOrWhiteSpace(authorizedBy) Then
                    Throw New ArgumentException("Manager authorization (AuthorizedBy) is required for Cashier cash payouts.", NameOf(authorizedBy))
                End If
                requiresAuthorizerCheck = True
                effectiveAuthorizer = authorizedBy.Trim()
            End If

            Dim currentUser As String = SessionContext.CurrentUsername

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of PaymentIntent)
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())

                    ' 1. Acc_FinancialPeriods (SHARE)
                    Dim periodId As Integer? = Await _catalogStore.GetOpenManilaPeriodIdAsync(tx, utcNow, attemptCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException("Current accounting period is closed or missing.")
                    End If

                    ' 2. Pos_CashierShifts (SHARE, Open)
                    Dim shift As CashierShift = Await _shiftStore.GetShiftByIdAsync(refundShiftId, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                    If shift Is Nothing OrElse shift.Status <> CashierShiftStatus.Open Then
                        Throw New InvalidOperationException($"Cashier shift #{refundShiftId} is missing or closed.")
                    End If

                    ' 3. Pos_PaymentIntents (FOR UPDATE)
                    Dim locked As PaymentIntent = Await _intentStore.GetPaymentIntentByIdAsync(
                        paymentIntentId, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If locked Is Nothing Then
                        Throw New InvalidOperationException($"Payment intent #{paymentIntentId} was not found.")
                    End If
                    If locked.Status <> PaymentIntentStatus.PaidUnreconciled Then
                        Throw New InvalidOperationException($"Cash payout requires PaidUnreconciled status (current: '{locked.Status}').")
                    End If

                    If requiresAuthorizerCheck Then
                        Dim validAuth As Boolean = Await _catalogStore.IsActiveAuthorizerAsync(tx, effectiveAuthorizer, attemptCt).ConfigureAwait(False)
                        If Not validAuth Then
                            Throw New InvalidOperationException($"Manager override account '{effectiveAuthorizer}' is not an active unlocked Manager or SuperAdmin.")
                        End If
                    End If

                    Dim affected As Integer = Await _intentStore.TransitionStatusAsync(
                        tx,
                        locked.Id,
                        locked.RowVersion,
                        PaymentIntentStatus.PaidUnreconciled,
                        PaymentIntentStatus.Refunded,
                        refundPaymentMethod:=PaymentMethod.Cash,
                        refundShiftId:=refundShiftId,
                        authorizedBy:=effectiveAuthorizer,
                        overrideReason:=cleanReason,
                        ct:=attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pos_PaymentIntents", locked.Id.ToString())
                    End If

                    ' 4. Post GL LAST: Dr 2190 Unreconciled E-Wallet Liability / Cr 1010 Cash on Hand
                    Dim builder As New JournalPostingBuilder()
                    Dim amt As Decimal = Math.Round(locked.Amount, 2, MidpointRounding.ToEven)
                    builder.AddDebit(GlAccountCodes.UnreconciledEWalletLiability, amt, $"Clear unreconciled intent #{locked.Id}")
                    builder.AddCredit(GlAccountCodes.CashOnHand, amt, $"Manager cash payout for intent #{locked.Id}")
                    Dim draft As JournalPostingDraft = builder.Build(
                        JournalEntryType.Operational,
                        "VISTA.PointOfSale",
                        $"PI-CASHREF-{locked.Id}",
                        periodId.Value,
                        utcNow,
                        $"Unreconciled e-wallet cash payout (Intent #{locked.Id}): {cleanReason}",
                        currentUser)
                    Await _catalogStore.InsertJournalEntryAsync(tx, draft, attemptCt).ConfigureAwait(False)

                    locked.Status = PaymentIntentStatus.Refunded
                    locked.RefundPaymentMethod = PaymentMethod.Cash
                    locked.RefundShiftId = refundShiftId
                    locked.AuthorizedBy = effectiveAuthorizer
                    locked.OverrideReason = cleanReason
                    locked.RowVersion += 1UL
                    Return locked
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function OverrideCancelExpiredPendingIntentAsync(
            paymentIntentId As Integer,
            overrideReason As String,
            Optional authorizedBy As String = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of PaymentIntent)

            SessionWriteGuard.AssertCanWrite(
                UserRole.Cashier,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If paymentIntentId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(paymentIntentId), "PaymentIntentId must be positive.")
            Dim cleanReason As String = If(overrideReason, String.Empty).Trim()
            If String.IsNullOrEmpty(cleanReason) OrElse cleanReason.Length > 255 Then
                Throw New ArgumentException("Override reason must be between 1 and 255 characters.", NameOf(overrideReason))
            End If

            Dim requiresAuthorizerCheck As Boolean = False
            Dim effectiveAuthorizer As String
            If SessionContext.CurrentRole = UserRole.Manager OrElse SessionContext.CurrentRole = UserRole.SuperAdmin Then
                SessionWriteGuard.AssertHasPermission(PermissionCodes.POS_SHIFT_OVERRIDE)
                effectiveAuthorizer = SessionContext.CurrentUsername
            Else
                If String.IsNullOrWhiteSpace(authorizedBy) Then
                    Throw New ArgumentException("Manager authorization (AuthorizedBy) is required for Cashier shift overrides.", NameOf(authorizedBy))
                End If
                requiresAuthorizerCheck = True
                effectiveAuthorizer = authorizedBy.Trim()
            End If

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of PaymentIntent)
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())
                    Dim locked As PaymentIntent = Await _intentStore.GetPaymentIntentByIdAsync(
                        paymentIntentId, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If locked Is Nothing Then
                        Throw New InvalidOperationException($"Payment intent #{paymentIntentId} was not found.")
                    End If
                    If locked.Status <> PaymentIntentStatus.Pending Then
                        Throw New InvalidOperationException($"Shift-close override requires Pending status (current: '{locked.Status}').")
                    End If
                    If utcNow < locked.ExpiresAt Then
                        Throw New InvalidOperationException($"Payment intent #{locked.Id} has not expired yet (expires at {locked.ExpiresAt:u}).")
                    End If

                    If requiresAuthorizerCheck Then
                        Dim validAuth As Boolean = Await _catalogStore.IsActiveAuthorizerAsync(tx, effectiveAuthorizer, attemptCt).ConfigureAwait(False)
                        If Not validAuth Then
                            Throw New InvalidOperationException($"Manager override account '{effectiveAuthorizer}' is not an active unlocked Manager or SuperAdmin.")
                        End If
                    End If

                    Dim affected As Integer = Await _intentStore.TransitionStatusAsync(
                        tx,
                        locked.Id,
                        locked.RowVersion,
                        PaymentIntentStatus.Pending,
                        PaymentIntentStatus.Cancelled,
                        authorizedBy:=effectiveAuthorizer,
                        overrideReason:=cleanReason,
                        cancelledAtUtc:=utcNow,
                        ct:=attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pos_PaymentIntents", locked.Id.ToString())
                    End If

                    locked.Status = PaymentIntentStatus.Cancelled
                    locked.AuthorizedBy = effectiveAuthorizer
                    locked.OverrideReason = cleanReason
                    locked.CancelledAt = utcNow
                    locked.RowVersion += 1UL
                    Return locked
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function ReconcileTerminalIntentsAsync(
            terminalId As String,
            Optional shiftId As Integer? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of PaymentIntentReconciliationResult)

            Dim trimmed As String = If(terminalId, String.Empty).Trim()
            If String.IsNullOrEmpty(trimmed) Then Throw New ArgumentException("TerminalId is required.", NameOf(terminalId))

            Dim result As New PaymentIntentReconciliationResult()
            Dim unresolvedList As New List(Of PaymentIntent)()

            Dim intents As IReadOnlyList(Of PaymentIntent) =
                Await _intentStore.GetActiveOrUnresolvedIntentsAsync(trimmed, shiftId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)

            For Each intent As PaymentIntent In intents
                Select Case intent.Status
                    Case PaymentIntentStatus.Pending
                        Await ReconcilePendingIntentAsync(intent, result, unresolvedList, ct).ConfigureAwait(False)
                    Case PaymentIntentStatus.Paid
                        Await ReconcilePaidIntentAsync(intent, result, unresolvedList, ct).ConfigureAwait(False)
                    Case PaymentIntentStatus.RefundingUnreconciled
                        Await ReconcileRefundingUnreconciledIntentAsync(intent, result, unresolvedList, ct).ConfigureAwait(False)
                    Case PaymentIntentStatus.RefundingVoid
                        Await ReconcileRefundingVoidIntentAsync(intent, result, ct).ConfigureAwait(False)
                    Case PaymentIntentStatus.PaidUnreconciled
                        unresolvedList.Add(intent)
                End Select
            Next

            result.UnreconciledIntents = unresolvedList
            Return result
        End Function

        Private Async Function ReconcilePendingIntentAsync(
            intent As PaymentIntent,
            result As PaymentIntentReconciliationResult,
            unresolvedList As List(Of PaymentIntent),
            ct As CancellationToken) As Task

            If Not _gatewayClient.IsConfigured OrElse String.IsNullOrWhiteSpace(intent.GatewaySessionId) Then
                result.UnreachablePendingCount += 1
                Return
            End If

            Try
                Dim statusRes As GatewaySessionStatusResult = Await _gatewayClient.GetSessionStatusAsync(intent.GatewaySessionId, ct).ConfigureAwait(False)
                If statusRes.Status = PaymentIntentStatus.Paid Then
                    Dim resolvedRef As String = If(String.IsNullOrWhiteSpace(statusRes.PaymentId), intent.GatewaySessionId, statusRes.PaymentId)
                    Dim paidIntent As PaymentIntent = Await TransitionIntentSimpleAsync(
                        intent.Id, PaymentIntentStatus.Pending, PaymentIntentStatus.Paid, resolvedRef, ct).ConfigureAwait(False)
                    Dim pollRes As PaymentIntentPollResult = Await CompletePaidIntentOrMarkUnreconciledAsync(paidIntent, ct).ConfigureAwait(False)
                    If pollRes.Intent.Status = PaymentIntentStatus.Completed Then
                        result.CompletedCount += 1
                    ElseIf pollRes.Intent.Status = PaymentIntentStatus.PaidUnreconciled Then
                        result.TransitionedToUnreconciledCount += 1
                        unresolvedList.Add(pollRes.Intent)
                    End If
                ElseIf statusRes.Status = PaymentIntentStatus.Expired OrElse
                       statusRes.Status = PaymentIntentStatus.Cancelled OrElse
                       statusRes.Status = PaymentIntentStatus.Failed Then
                    Await TransitionIntentSimpleAsync(intent.Id, PaymentIntentStatus.Pending, statusRes.Status, Nothing, ct).ConfigureAwait(False)
                    result.ExpiredOrCancelledCount += 1
                Else
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())
                    If utcNow >= intent.ExpiresAt Then
                        If Await _gatewayClient.ExpireSessionAsync(intent.GatewaySessionId, ct).ConfigureAwait(False) Then
                            Await TransitionIntentSimpleAsync(intent.Id, PaymentIntentStatus.Pending, PaymentIntentStatus.Expired, Nothing, ct).ConfigureAwait(False)
                            result.ExpiredOrCancelledCount += 1
                        Else
                            result.UnreachablePendingCount += 1
                        End If
                    End If
                End If
            Catch ex As Exception When TypeOf ex Is HttpRequestException OrElse TypeOf ex Is TaskCanceledException OrElse TypeOf ex Is InvalidOperationException
                result.UnreachablePendingCount += 1
            End Try
        End Function

        Private Async Function ReconcilePaidIntentAsync(
            intent As PaymentIntent,
            result As PaymentIntentReconciliationResult,
            unresolvedList As List(Of PaymentIntent),
            ct As CancellationToken) As Task

            Dim existingTx As SalesTransaction = Await _txRunner.RunInTransactionAsync(
                Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of SalesTransaction)
                    Return _intentStore.GetTransactionByPaymentIntentIdAsync(tx, intent.Id, RowLockMode.None, attemptCt)
                End Function,
                ct).ConfigureAwait(False)

            If existingTx IsNot Nothing Then
                Await TransitionIntentSimpleAsync(intent.Id, PaymentIntentStatus.Paid, PaymentIntentStatus.Completed, Nothing, ct).ConfigureAwait(False)
                result.CompletedCount += 1
                Return
            End If

            Dim pollRes As PaymentIntentPollResult = Await CompletePaidIntentOrMarkUnreconciledAsync(intent, ct).ConfigureAwait(False)
            If pollRes.Intent.Status = PaymentIntentStatus.Completed Then
                result.CompletedCount += 1
            ElseIf pollRes.Intent.Status = PaymentIntentStatus.PaidUnreconciled Then
                result.TransitionedToUnreconciledCount += 1
                unresolvedList.Add(pollRes.Intent)
            End If
        End Function

        Private Async Function ReconcileRefundingUnreconciledIntentAsync(
            intent As PaymentIntent,
            result As PaymentIntentReconciliationResult,
            unresolvedList As List(Of PaymentIntent),
            ct As CancellationToken) As Task

            If Not _gatewayClient.IsConfigured Then
                result.StillPendingRecoveryCount += 1
                Return
            End If

            Dim needsUnreconciledCheck As Boolean = False
            Try
                Dim updated As PaymentIntent = Await ExecuteRefundingUnreconciledGatewayCallAsync(
                    intent,
                    If(String.IsNullOrWhiteSpace(intent.VoidReason), "Stranded unreconciled e-wallet refund recovery", intent.VoidReason),
                    ct).ConfigureAwait(False)
                If updated.Status = PaymentIntentStatus.Refunded Then
                    result.RefundedCount += 1
                End If
            Catch ex As Exception When TypeOf ex Is HttpRequestException OrElse TypeOf ex Is TaskCanceledException OrElse TypeOf ex Is InvalidOperationException
                needsUnreconciledCheck = True
            End Try
            If needsUnreconciledCheck Then
                Dim refreshed As PaymentIntent = Await _intentStore.GetPaymentIntentByIdAsync(intent.Id, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
                If refreshed IsNot Nothing AndAlso refreshed.Status = PaymentIntentStatus.PaidUnreconciled Then
                    unresolvedList.Add(refreshed)
                Else
                    result.StillPendingRecoveryCount += 1
                End If
            End If
        End Function

        Private Async Function ReconcileRefundingVoidIntentAsync(
            intent As PaymentIntent,
            result As PaymentIntentReconciliationResult,
            ct As CancellationToken) As Task

            If Not _gatewayClient.IsConfigured Then
                result.StillPendingRecoveryCount += 1
                Return
            End If

            Dim targetRef As String = ResolveRefundTargetReference(intent)
            If String.IsNullOrWhiteSpace(targetRef) Then
                result.StillPendingRecoveryCount += 1
                Return
            End If

            Try
                Dim reason As String = If(String.IsNullOrWhiteSpace(intent.VoidReason), "Stranded e-wallet void recovery", intent.VoidReason)
                Dim refundRes As GatewayRefundResult = Await _gatewayClient.CreateRefundAsync(
                    targetRef,
                    intent.Amount,
                    reason,
                    BuildRefundIdempotencyKey(intent.Id, targetRef),
                    ct).ConfigureAwait(False)

                If refundRes.Status = GatewayRefundStatus.Succeeded Then
                    Await _voidService.CompleteRefundingVoidPhase2Async(intent.Id, ct).ConfigureAwait(False)
                    result.RefundedCount += 1
                ElseIf refundRes.Status = GatewayRefundStatus.Failed Then
                    Await RevertRefundingVoidToCompletedAsync(intent.Id, ct).ConfigureAwait(False)
                Else
                    result.StillPendingRecoveryCount += 1
                End If
            Catch ex As Exception When TypeOf ex Is HttpRequestException OrElse TypeOf ex Is TaskCanceledException OrElse TypeOf ex Is InvalidOperationException
                result.StillPendingRecoveryCount += 1
            End Try
        End Function

        Private Async Function CompletePaidIntentOrMarkUnreconciledAsync(
            intent As PaymentIntent,
            ct As CancellationToken) As Task(Of PaymentIntentPollResult)

            Dim snapshotReq As CheckoutRequest = DeserializeSnapshotRequest(intent)
            snapshotReq.PaymentIntentId = intent.Id
            snapshotReq.UseSnapshotPricing = True
            snapshotReq.IsUnreconciledRetry = False
            snapshotReq.ExpectedPaymentIntentRowVersion = intent.RowVersion

            Dim failureMessage As String = Nothing
            Try
                Dim chkResult As CheckoutResult = Await _checkoutService.CompleteCheckoutAsync(snapshotReq, ct).ConfigureAwait(False)
                Dim completedIntent As PaymentIntent = Await _intentStore.GetPaymentIntentByIdAsync(intent.Id, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
                Return New PaymentIntentPollResult() With {
                    .Intent = If(completedIntent, intent),
                    .CheckoutResult = chkResult,
                    .IsTerminal = True
                }
            Catch ex As Exception When TypeOf ex Is InvalidOperationException OrElse TypeOf ex Is ConcurrencyConflictException OrElse TypeOf ex Is MySqlException
                failureMessage = ex.Message
            End Try

            Dim unrecIntent As PaymentIntent = Await TransitionPaidToUnreconciledWithGlAsync(intent.Id, failureMessage, ct).ConfigureAwait(False)
            Return New PaymentIntentPollResult() With {
                .Intent = unrecIntent,
                .IsTerminal = False,
                .FailureMessage = $"Gateway payment succeeded (Ref: {unrecIntent.GatewayReferenceNumber}), but local checkout failed: {failureMessage}"
            }
        End Function

        Private Async Function TransitionPaidToUnreconciledWithGlAsync(
            paymentIntentId As Integer,
            failureReason As String,
            ct As CancellationToken) As Task(Of PaymentIntent)

            Dim currentUser As String = SessionContext.CurrentUsername
            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of PaymentIntent)
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())
                    Dim periodId As Integer? = Await _catalogStore.GetOpenManilaPeriodIdAsync(tx, utcNow, attemptCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException($"Cannot record PaidUnreconciled GL entry because accounting period is closed. Original error: {failureReason}")
                    End If

                    Dim locked As PaymentIntent = Await _intentStore.GetPaymentIntentByIdAsync(
                        paymentIntentId, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If locked Is Nothing Then
                        Throw New InvalidOperationException($"Payment intent #{paymentIntentId} was not found.")
                    End If
                    If locked.Status = PaymentIntentStatus.PaidUnreconciled OrElse locked.Status = PaymentIntentStatus.Completed Then
                        Return locked
                    End If
                    If locked.Status <> PaymentIntentStatus.Paid Then
                        Throw New InvalidOperationException($"Expected Paid status to mark PaidUnreconciled, found '{locked.Status}'.")
                    End If

                    Dim affected As Integer = Await _intentStore.TransitionStatusAsync(
                        tx,
                        locked.Id,
                        locked.RowVersion,
                        PaymentIntentStatus.Paid,
                        PaymentIntentStatus.PaidUnreconciled,
                        ct:=attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pos_PaymentIntents", locked.Id.ToString())
                    End If

                    Dim amt As Decimal = Math.Round(locked.Amount, 2, MidpointRounding.ToEven)
                    Dim builder As New JournalPostingBuilder()
                    builder.AddDebit(GlAccountCodes.EWalletClearing, amt, $"Gateway paid intent #{locked.Id} (unreconciled)")
                    builder.AddCredit(GlAccountCodes.UnreconciledEWalletLiability, amt, $"Unreconciled e-wallet liability #{locked.Id}")

                    Dim draft As JournalPostingDraft = builder.Build(
                        JournalEntryType.Operational,
                        "VISTA.PointOfSale",
                        $"PI-UNREC-{locked.Id}",
                        periodId.Value,
                        utcNow,
                        $"Unreconciled e-wallet receipt (Intent #{locked.Id})",
                        currentUser)
                    Await _catalogStore.InsertJournalEntryAsync(tx, draft, attemptCt).ConfigureAwait(False)

                    locked.Status = PaymentIntentStatus.PaidUnreconciled
                    locked.RowVersion += 1UL
                    Return locked
                End Function,
                ct).ConfigureAwait(False)
        End Function

        ''' <summary>
        ''' Resolves the gateway identifier accepted by Xendit POST /refunds:
        ''' unified payment_request_id ("pr-...") when present, otherwise invoice_id (GatewaySessionId)
        ''' so e-wallet charge IDs ("ewc_...") are not sent as invoice_id.
        ''' </summary>
        Friend Shared Function ResolveRefundTargetReference(intent As PaymentIntent) As String
            If intent Is Nothing Then Return String.Empty
            Dim refNum As String = If(intent.GatewayReferenceNumber, String.Empty).Trim()
            Dim sessId As String = If(intent.GatewaySessionId, String.Empty).Trim()
            If refNum.StartsWith("pr-", StringComparison.OrdinalIgnoreCase) Then
                Return refNum
            End If
            If Not String.IsNullOrWhiteSpace(sessId) Then
                Return sessId
            End If
            Return refNum
        End Function

        ''' <summary>
        ''' Builds a Xendit-safe (&lt;= 64 chars) idempotency key scoped by both local intent ID and gateway reference
        ''' so database resets do not collide with prior sandbox/live refund keys.
        ''' </summary>
        Friend Shared Function BuildRefundIdempotencyKey(intentId As Integer, targetRef As String) As String
            Dim trimmedRef As String = If(targetRef, String.Empty).Trim()
            Dim raw As String = If(String.IsNullOrWhiteSpace(trimmedRef), $"vista-refund-{intentId}", $"vista-refund-{intentId}-{trimmedRef}")
            Return If(raw.Length <= 64, raw, raw.Substring(0, 64))
        End Function

        Private Async Function ExecuteRefundingUnreconciledGatewayCallAsync(
            intent As PaymentIntent,
            reason As String,
            ct As CancellationToken) As Task(Of PaymentIntent)

            Dim targetRef As String = ResolveRefundTargetReference(intent)
            If String.IsNullOrWhiteSpace(targetRef) Then
                Throw New InvalidOperationException($"Payment intent #{intent.Id} has no gateway reference for refund.")
            End If

            Dim refundRes As GatewayRefundResult = Await _gatewayClient.CreateRefundAsync(
                targetRef,
                intent.Amount,
                reason,
                BuildRefundIdempotencyKey(intent.Id, targetRef),
                ct).ConfigureAwait(False)

            If refundRes.Status = GatewayRefundStatus.Failed Then
                Await TransitionIntentSimpleAsync(
                    intent.Id,
                    PaymentIntentStatus.RefundingUnreconciled,
                    PaymentIntentStatus.PaidUnreconciled,
                    Nothing,
                    ct).ConfigureAwait(False)
                Throw New InvalidOperationException($"Gateway refund rejected: {If(refundRes.FailureMessage, refundRes.RawStatus)}")
            End If

            If refundRes.Status <> GatewayRefundStatus.Succeeded Then
                Throw New InvalidOperationException($"Gateway refund is still '{refundRes.RawStatus}'. Retry recovery once gateway settles.")
            End If

            ' Phase 2 TX: RefundingUnreconciled -> Refunded + Dr 2190 / Cr 1030
            Dim currentUser As String = SessionContext.CurrentUsername
            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of PaymentIntent)
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())
                    Dim periodId As Integer? = Await _catalogStore.GetOpenManilaPeriodIdAsync(tx, utcNow, attemptCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException("Current accounting period is closed or missing.")
                    End If

                    Dim locked As PaymentIntent = Await _intentStore.GetPaymentIntentByIdAsync(
                        intent.Id, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If locked Is Nothing Then Throw New InvalidOperationException($"Payment intent #{intent.Id} was not found.")
                    If locked.Status = PaymentIntentStatus.Refunded Then Return locked
                    If locked.Status <> PaymentIntentStatus.RefundingUnreconciled Then
                        Throw New InvalidOperationException($"Expected RefundingUnreconciled status, found '{locked.Status}'.")
                    End If

                    Dim affected As Integer = Await _intentStore.TransitionStatusAsync(
                        tx,
                        locked.Id,
                        locked.RowVersion,
                        PaymentIntentStatus.RefundingUnreconciled,
                        PaymentIntentStatus.Refunded,
                        refundPaymentMethod:=locked.PaymentMethod,
                        ct:=attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pos_PaymentIntents", locked.Id.ToString())
                    End If

                    Dim amt As Decimal = Math.Round(locked.Amount, 2, MidpointRounding.ToEven)
                    Dim builder As New JournalPostingBuilder()
                    builder.AddDebit(GlAccountCodes.UnreconciledEWalletLiability, amt, $"Reverse unreconciled liability #{locked.Id}")
                    builder.AddCredit(GlAccountCodes.EWalletClearing, amt, $"Gateway refund for intent #{locked.Id}")
                    Dim draft As JournalPostingDraft = builder.Build(
                        JournalEntryType.Operational,
                        "VISTA.PointOfSale",
                        $"PI-REF-{locked.Id}",
                        periodId.Value,
                        utcNow,
                        $"Gateway refund of unreconciled intent #{locked.Id}: {reason}",
                        currentUser)
                    Await _catalogStore.InsertJournalEntryAsync(tx, draft, attemptCt).ConfigureAwait(False)

                    locked.Status = PaymentIntentStatus.Refunded
                    locked.RefundPaymentMethod = locked.PaymentMethod
                    locked.RowVersion += 1UL
                    Return locked
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Private Async Function TransitionIntentSimpleAsync(
            paymentIntentId As Integer,
            expectedStatus As PaymentIntentStatus,
            newStatus As PaymentIntentStatus,
            gatewayReferenceNumber As String,
            ct As CancellationToken) As Task(Of PaymentIntent)

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of PaymentIntent)
                    Dim locked As PaymentIntent = Await _intentStore.GetPaymentIntentByIdAsync(
                        paymentIntentId, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If locked Is Nothing Then Throw New InvalidOperationException($"Payment intent #{paymentIntentId} was not found.")
                    If locked.Status = newStatus Then Return locked
                    If locked.Status <> expectedStatus Then
                        Throw New InvalidOperationException($"Expected '{expectedStatus}' status for intent #{paymentIntentId}, found '{locked.Status}'.")
                    End If

                    Dim affected As Integer = Await _intentStore.TransitionStatusAsync(
                        tx,
                        locked.Id,
                        locked.RowVersion,
                        expectedStatus,
                        newStatus,
                        gatewayReferenceNumber:=gatewayReferenceNumber,
                        ct:=attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pos_PaymentIntents", locked.Id.ToString())
                    End If

                    locked.Status = newStatus
                    If Not String.IsNullOrWhiteSpace(gatewayReferenceNumber) Then
                        locked.GatewayReferenceNumber = gatewayReferenceNumber
                    End If
                    locked.RowVersion += 1UL
                    Return locked
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Private Async Function RevertRefundingVoidToCompletedAsync(
            paymentIntentId As Integer,
            ct As CancellationToken) As Task

            Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task
                    Dim locked As PaymentIntent = Await _intentStore.GetPaymentIntentByIdAsync(
                        paymentIntentId, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If locked Is Nothing OrElse locked.Status <> PaymentIntentStatus.RefundingVoid Then Return

                    Await _intentStore.TransitionStatusAsync(
                        tx,
                        locked.Id,
                        locked.RowVersion,
                        PaymentIntentStatus.RefundingVoid,
                        PaymentIntentStatus.Completed,
                        clearVoidMetadata:=True,
                        ct:=attemptCt).ConfigureAwait(False)
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Private Async Function TryMarkIntentFailedAsync(
            paymentIntentId As Integer,
            expectedRowVersion As ULong,
            ct As CancellationToken) As Task

            Try
                Await _txRunner.RunInTransactionAsync(
                    Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task
                        Await _intentStore.TransitionStatusAsync(
                            tx,
                            paymentIntentId,
                            expectedRowVersion,
                            PaymentIntentStatus.Pending,
                            PaymentIntentStatus.Failed,
                            ct:=attemptCt).ConfigureAwait(False)
                    End Function,
                    ct).ConfigureAwait(False)
            Catch
            End Try
        End Function

        Private Shared Function DeserializeSnapshotRequest(intent As PaymentIntent) As CheckoutRequest
            If String.IsNullOrWhiteSpace(intent.CartSnapshotJson) Then
                Throw New InvalidOperationException($"Payment intent #{intent.Id} is missing CartSnapshotJson.")
            End If
            Dim req As CheckoutRequest = JsonSerializer.Deserialize(Of CheckoutRequest)(intent.CartSnapshotJson)
            If req Is Nothing Then
                Throw New InvalidOperationException($"Payment intent #{intent.Id} CartSnapshotJson could not be deserialized.")
            End If
            Return req
        End Function
    End Class
End Namespace
