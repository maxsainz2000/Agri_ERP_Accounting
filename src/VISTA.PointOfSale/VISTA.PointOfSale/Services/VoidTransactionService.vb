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
    Public NotInheritable Class VoidTransactionService
        Private ReadOnly _txRunner As IPosTransactionRunner
        Private ReadOnly _catalogStore As IPosCatalogAndSalesStore
        Private ReadOnly _creditStore As IPosCreditStore
        Private ReadOnly _shiftStore As IPosShiftStore
        Private ReadOnly _paymentIntentStore As IPosPaymentIntentStore
        Private ReadOnly _gatewayClient As IPaymentGatewayClient

        Public Sub New(
            txRunner As IPosTransactionRunner,
            catalogStore As IPosCatalogAndSalesStore,
            creditStore As IPosCreditStore,
            Optional shiftStore As IPosShiftStore = Nothing,
            Optional paymentIntentStore As IPosPaymentIntentStore = Nothing,
            Optional gatewayClient As IPaymentGatewayClient = Nothing)

            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            If creditStore Is Nothing Then Throw New ArgumentNullException(NameOf(creditStore))
            _txRunner = txRunner
            _catalogStore = catalogStore
            _creditStore = creditStore
            _shiftStore = shiftStore
            _paymentIntentStore = paymentIntentStore
            _gatewayClient = gatewayClient
        End Sub

        Public Async Function VoidTransactionAsync(
            transactionId As Integer,
            expectedRowVersion As ULong,
            voidReason As String,
            Optional currentShiftId As Integer? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.POS_VOID_SALE,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If transactionId <= 0 Then
                Throw New ArgumentException("TransactionId must be greater than zero.", NameOf(transactionId))
            End If

            Dim reason As String = If(voidReason, String.Empty).Trim()
            If String.IsNullOrEmpty(reason) OrElse reason.Length > 255 Then
                Throw New ArgumentException("Void reason must be between 1 and 255 characters.", NameOf(voidReason))
            End If

            Dim preRead As SalesTransaction = Await _catalogStore.GetTransactionByIdAsync(transactionId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If preRead Is Nothing Then
                Throw New InvalidOperationException($"Transaction #{transactionId} was not found.")
            End If

            Dim saleDateUtc As DateTime = preRead.TransactionDate
            Dim currentUser As String = SessionContext.CurrentUsername

            If preRead.PaymentIntentId.HasValue AndAlso _paymentIntentStore IsNot Nothing AndAlso _gatewayClient IsNot Nothing Then

                ' Phase 1 TX: Validate preconditions & lock Completed -> RefundingVoid
                Dim phase1Intent As PaymentIntent = Await _txRunner.RunInTransactionAsync(
                    Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of PaymentIntent)
                        ' 1. Acc_FinancialPeriods (SHARE)
                        Dim periodId As Integer? = Await _catalogStore.GetOpenManilaPeriodIdAsync(tx, saleDateUtc, attemptCt).ConfigureAwait(False)
                        If Not periodId.HasValue Then
                            Throw New InvalidOperationException("The accounting period for the original sale date is closed or missing.")
                        End If

                        ' 1a. Acc_VatReturns (SHARE, FilingStatus < 2)
                        If Await _catalogStore.HasFiledVatReturnCoveringAsync(tx, saleDateUtc, attemptCt).ConfigureAwait(False) Then
                            Throw New InvalidOperationException("Cannot void transaction because a VAT/Percentage Tax return covering its sale date has already been filed.")
                        End If

                        ' 2. Pos_CashierShifts (SHARE)
                        If _shiftStore IsNot Nothing Then
                            If currentShiftId.HasValue Then
                                Dim currShift As CashierShift = Await _shiftStore.GetShiftByIdAsync(
                                    currentShiftId.Value, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                                If currShift Is Nothing OrElse currShift.Status <> CashierShiftStatus.Open Then
                                    Throw New InvalidOperationException($"Cashier shift #{currentShiftId.Value} is missing or closed.")
                                End If
                            End If
                            If preRead.ShiftId.HasValue Then
                                Dim origShift As CashierShift = Await _shiftStore.GetShiftByIdAsync(
                                    preRead.ShiftId.Value, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                                If origShift Is Nothing OrElse origShift.Status <> CashierShiftStatus.Open Then
                                    Throw New InvalidOperationException("Cannot void a transaction from a closed shift. Process a Sales Return instead.")
                                End If
                            End If
                        End If

                        ' 3. Pos_PaymentIntents (FOR UPDATE, BEFORE Pos_SalesTransactions)
                        Dim lockedIntent As PaymentIntent = Await _paymentIntentStore.GetPaymentIntentByIdAsync(
                            preRead.PaymentIntentId.Value, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                        If lockedIntent Is Nothing Then
                            Throw New InvalidOperationException($"Payment intent #{preRead.PaymentIntentId.Value} was not found.")
                        End If
                        If lockedIntent.Status <> PaymentIntentStatus.Completed Then
                            Throw New InvalidOperationException($"Cannot void e-wallet sale because payment intent #{lockedIntent.Id} is in status '{lockedIntent.Status}'.")
                        End If

                        ' 4. Pos_SalesTransactions (FOR UPDATE)
                        Dim origTx As SalesTransaction = Await _catalogStore.GetTransactionByIdAsync(
                            transactionId, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                        If origTx Is Nothing Then
                            Throw New InvalidOperationException($"Transaction #{transactionId} was not found.")
                        End If
                        If origTx.RowVersion <> expectedRowVersion Then
                            Throw New ConcurrencyConflictException("Pos_SalesTransactions", transactionId.ToString())
                        End If
                        If origTx.IsVoided Then
                            Throw New InvalidOperationException($"Transaction '{origTx.TransactionNumber}' is already voided.")
                        End If
                        If origTx.ShiftId.HasValue AndAlso currentShiftId.HasValue AndAlso origTx.ShiftId.Value <> currentShiftId.Value Then
                            Throw New InvalidOperationException("Cross-shift voids are prohibited. Process a Sales Return instead.")
                        End If

                        ' 5. Prior returns check (Pos_SalesReturns SHARE)
                        If Await _catalogStore.HasAnyReturnsForTransactionAsync(tx, origTx.Id, attemptCt).ConfigureAwait(False) Then
                            Throw New InvalidOperationException($"Transaction '{origTx.TransactionNumber}' has existing sales returns and cannot be voided.")
                        End If

                        Dim affected As Integer = Await _paymentIntentStore.TransitionStatusAsync(
                            tx,
                            lockedIntent.Id,
                            lockedIntent.RowVersion,
                            PaymentIntentStatus.Completed,
                            PaymentIntentStatus.RefundingVoid,
                            voidSalesTransactionId:=origTx.Id,
                            voidReason:=reason,
                            ct:=attemptCt).ConfigureAwait(False)
                        If affected <> 1 Then
                            Throw New ConcurrencyConflictException("Pos_PaymentIntents", lockedIntent.Id.ToString())
                        End If

                        lockedIntent.Status = PaymentIntentStatus.RefundingVoid
                        lockedIntent.VoidSalesTransactionId = origTx.Id
                        lockedIntent.VoidReason = reason
                        lockedIntent.RowVersion += 1UL
                        Return lockedIntent
                    End Function,
                    ct).ConfigureAwait(False)

                ' External Gateway Refund Call (No MariaDB Lock Held)
                Dim targetRef As String = If(
                    Not String.IsNullOrWhiteSpace(phase1Intent.GatewayReferenceNumber),
                    phase1Intent.GatewayReferenceNumber,
                    phase1Intent.GatewaySessionId)
                If String.IsNullOrWhiteSpace(targetRef) Then
                    Throw New InvalidOperationException($"Payment intent #{phase1Intent.Id} has no gateway reference for refund.")
                End If

                Dim refundRes As GatewayRefundResult = Await _gatewayClient.CreateRefundAsync(
                    targetRef,
                    preRead.TotalAmount,
                    reason,
                    $"vista-refund-{phase1Intent.Id}",
                    ct).ConfigureAwait(False)

                If refundRes.Status = GatewayRefundStatus.Failed Then
                    Await _txRunner.RunInTransactionAsync(
                        Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task
                            Dim locked As PaymentIntent = Await _paymentIntentStore.GetPaymentIntentByIdAsync(
                                phase1Intent.Id, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                            If locked IsNot Nothing AndAlso locked.Status = PaymentIntentStatus.RefundingVoid Then
                                Await _paymentIntentStore.TransitionStatusAsync(
                                    tx,
                                    locked.Id,
                                    locked.RowVersion,
                                    PaymentIntentStatus.RefundingVoid,
                                    PaymentIntentStatus.Completed,
                                    clearVoidMetadata:=True,
                                    ct:=attemptCt).ConfigureAwait(False)
                            End If
                        End Function,
                        ct).ConfigureAwait(False)
                    Throw New InvalidOperationException($"Gateway refund rejected: {If(refundRes.FailureMessage, refundRes.RawStatus)}")
                End If

                If refundRes.Status <> GatewayRefundStatus.Succeeded Then
                    Throw New InvalidOperationException($"Gateway refund is still '{refundRes.RawStatus}'. Retry or reconcile once gateway settles.")
                End If

                Await CompleteRefundingVoidPhase2Async(phase1Intent.Id, ct).ConfigureAwait(False)
                Return
            End If

            Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())

                    ' 1. Sale-date Acc_FinancialPeriods (SHARE)
                    Dim periodId As Integer? = Await _catalogStore.GetOpenManilaPeriodIdAsync(tx, saleDateUtc, attemptCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException("The accounting period for the original sale date is closed or missing.")
                    End If

                    ' 1a. Acc_VatReturns (SHARE, FilingStatus < 2)
                    If Await _catalogStore.HasFiledVatReturnCoveringAsync(tx, saleDateUtc, attemptCt).ConfigureAwait(False) Then
                        Throw New InvalidOperationException("Cannot void transaction because a VAT/Percentage Tax return covering its sale date has already been filed.")
                    End If

                    ' 2. Pos_CashierShifts (SHARE) — enforce same-shift open-shift rule
                    If _shiftStore IsNot Nothing Then
                        If currentShiftId.HasValue Then
                            Dim currShift As CashierShift = Await _shiftStore.GetShiftByIdAsync(
                                currentShiftId.Value, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                            If currShift Is Nothing OrElse currShift.Status <> CashierShiftStatus.Open Then
                                Throw New InvalidOperationException($"Cashier shift #{currentShiftId.Value} is missing or closed.")
                            End If
                        End If
                        If preRead.ShiftId.HasValue Then
                            Dim origShift As CashierShift = Await _shiftStore.GetShiftByIdAsync(
                                preRead.ShiftId.Value, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                            If origShift Is Nothing OrElse origShift.Status <> CashierShiftStatus.Open Then
                                Throw New InvalidOperationException("Cannot void a transaction from a closed shift. Process a Sales Return instead.")
                            End If
                        End If
                    End If

                    ' 3. Pos_SalesTransactions (FOR UPDATE) - check RowVersion BEFORE IsVoided
                    Dim origTx As SalesTransaction = Await _catalogStore.GetTransactionByIdAsync(
                        transactionId, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If origTx Is Nothing Then
                        Throw New InvalidOperationException($"Transaction #{transactionId} was not found.")
                    End If
                    If origTx.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pos_SalesTransactions", transactionId.ToString())
                    End If
                    If origTx.IsVoided Then
                        Throw New InvalidOperationException($"Transaction '{origTx.TransactionNumber}' is already voided.")
                    End If
                    If origTx.ShiftId.HasValue Then
                        If currentShiftId.HasValue AndAlso origTx.ShiftId.Value <> currentShiftId.Value Then
                            Throw New InvalidOperationException("Cross-shift voids are prohibited. Process a Sales Return instead.")
                        End If
                        If _shiftStore IsNot Nothing AndAlso Not preRead.ShiftId.HasValue Then
                            Throw New ConcurrencyConflictException("Pos_SalesTransactions", transactionId.ToString())
                        End If
                    End If

                    ' 4. Prior returns check (Pos_SalesReturns SHARE)
                    If Await _catalogStore.HasAnyReturnsForTransactionAsync(tx, origTx.Id, attemptCt).ConfigureAwait(False) Then
                        Throw New InvalidOperationException($"Transaction '{origTx.TransactionNumber}' has existing sales returns and cannot be voided.")
                    End If

                    Await ExecuteVoidPersistenceAsync(tx, origTx, expectedRowVersion, reason, currentUser, utcNow, periodId.Value, attemptCt).ConfigureAwait(False)
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Friend Async Function CompleteRefundingVoidPhase2Async(
            paymentIntentId As Integer,
            Optional ct As CancellationToken = Nothing) As Task

            If _paymentIntentStore Is Nothing Then
                Throw New InvalidOperationException("Payment intent store is not configured.")
            End If

            Dim preIntent As PaymentIntent = Await _paymentIntentStore.GetPaymentIntentByIdAsync(paymentIntentId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If preIntent Is Nothing Then
                Throw New InvalidOperationException($"Payment intent #{paymentIntentId} was not found.")
            End If
            If preIntent.Status = PaymentIntentStatus.Refunded Then Return
            If preIntent.Status <> PaymentIntentStatus.RefundingVoid Then
                Throw New InvalidOperationException($"Payment intent #{paymentIntentId} must be RefundingVoid to complete void Phase 2 (current: '{preIntent.Status}').")
            End If
            If Not preIntent.VoidSalesTransactionId.HasValue Then
                Throw New InvalidOperationException($"Payment intent #{paymentIntentId} is missing VoidSalesTransactionId.")
            End If

            Dim preTx As SalesTransaction = Await _catalogStore.GetTransactionByIdAsync(
                preIntent.VoidSalesTransactionId.Value, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If preTx Is Nothing Then
                Throw New InvalidOperationException($"Transaction #{preIntent.VoidSalesTransactionId.Value} was not found for void Phase 2.")
            End If

            Dim currentUser As String = If(SessionContext.IsAuthenticated, SessionContext.CurrentUsername, preIntent.CreatedBy)
            Dim reason As String = If(String.IsNullOrWhiteSpace(preIntent.VoidReason), "E-wallet void", preIntent.VoidReason)

            Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())

                    ' 1. Acc_FinancialPeriods (SHARE)
                    Dim periodId As Integer? = Await _catalogStore.GetOpenManilaPeriodIdAsync(tx, preTx.TransactionDate, attemptCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException("The accounting period for the original sale date is closed or missing.")
                    End If

                    ' 2. Pos_CashierShifts (SHARE)
                    If _shiftStore IsNot Nothing AndAlso preTx.ShiftId.HasValue Then
                        Await _shiftStore.GetShiftByIdAsync(preTx.ShiftId.Value, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                    End If

                    ' 3. Pos_PaymentIntents (FOR UPDATE)
                    Dim lockedIntent As PaymentIntent = Await _paymentIntentStore.GetPaymentIntentByIdAsync(
                        paymentIntentId, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If lockedIntent Is Nothing Then
                        Throw New InvalidOperationException($"Payment intent #{paymentIntentId} was not found.")
                    End If
                    If lockedIntent.Status = PaymentIntentStatus.Refunded Then Return
                    If lockedIntent.Status <> PaymentIntentStatus.RefundingVoid Then
                        Throw New InvalidOperationException($"Payment intent #{paymentIntentId} transitioned to '{lockedIntent.Status}' before void Phase 2.")
                    End If

                    ' 4. Pos_SalesTransactions (FOR UPDATE)
                    Dim origTx As SalesTransaction = Await _catalogStore.GetTransactionByIdAsync(
                        preTx.Id, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If origTx Is Nothing Then
                        Throw New InvalidOperationException($"Transaction #{preTx.Id} was not found.")
                    End If

                    If Not origTx.IsVoided Then
                        Await ExecuteVoidPersistenceAsync(tx, origTx, origTx.RowVersion, reason, currentUser, utcNow, periodId.Value, attemptCt).ConfigureAwait(False)
                    End If

                    Dim affected As Integer = Await _paymentIntentStore.TransitionStatusAsync(
                        tx,
                        lockedIntent.Id,
                        lockedIntent.RowVersion,
                        PaymentIntentStatus.RefundingVoid,
                        PaymentIntentStatus.Refunded,
                        refundPaymentMethod:=origTx.PaymentMethod,
                        ct:=attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pos_PaymentIntents", lockedIntent.Id.ToString())
                    End If
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Private Async Function ExecuteVoidPersistenceAsync(
            tx As IPosTransaction,
            origTx As SalesTransaction,
            expectedRowVersion As ULong,
            reason As String,
            currentUser As String,
            utcNow As DateTime,
            periodId As Integer,
            attemptCt As CancellationToken) As Task

            Dim lines As IReadOnlyList(Of SalesTransactionLine) =
                Await _catalogStore.GetTransactionLinesLockedAsync(tx, origTx.Id, attemptCt).ConfigureAwait(False)

            ' Optional Pos_CreditAccounts (FOR UPDATE)
            If origTx.PaymentMethod = PaymentMethod.Credit Then
                If Not origTx.CreditAccountId.HasValue Then
                    Throw New InvalidOperationException("Original credit sale is missing CreditAccountId.")
                End If
                Dim creditAcc As CreditAccount = Await _creditStore.GetAccountByIdAsync(
                    origTx.CreditAccountId.Value, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                If creditAcc Is Nothing OrElse creditAcc.IsDeleted Then
                    Throw New InvalidOperationException($"Credit account #{origTx.CreditAccountId.Value} was not found.")
                End If
                If creditAcc.CurrentBalance < origTx.TotalAmount Then
                    Throw New InvalidOperationException("Cannot void a credit transaction after partial payment has been settled.")
                End If

                Dim credAffected As Integer = Await _creditStore.ApplyCreditReductionAsync(
                    tx, creditAcc.Id, creditAcc.RowVersion, origTx.TotalAmount, False, currentUser, utcNow, attemptCt).ConfigureAwait(False)
                If credAffected <> 1 Then
                    Throw New ConcurrencyConflictException("Pos_CreditAccounts", creditAcc.Id.ToString())
                End If
            End If

            ' Inv_SaleCogs (SHARE) + Inv_StockBatches (FOR UPDATE)
            Dim cogsRows As IReadOnlyList(Of SaleCogsRecord) =
                Await _catalogStore.GetSaleCogsForTransactionAsync(tx, origTx.Id, Nothing, attemptCt).ConfigureAwait(False)
            Dim cogsByProduct As New Dictionary(Of Integer, Decimal)()
            For Each c As SaleCogsRecord In cogsRows
                If cogsByProduct.ContainsKey(c.ProductId) Then
                    cogsByProduct(c.ProductId) += c.Cogs
                Else
                    cogsByProduct(c.ProductId) = c.Cogs
                End If
            Next

            Dim totalGlCogsToRestore As Decimal = 0D
            If cogsRows.Count > 0 Then
                Dim batchIds As List(Of Integer) = cogsRows.Select(Function(c) c.BatchId).Distinct().OrderBy(Function(id) id).ToList()
                Dim lockedBatches As IReadOnlyDictionary(Of Integer, StockBatchSnapshot) =
                    Await _catalogStore.GetBatchesByIdsLockedAsync(tx, batchIds, attemptCt).ConfigureAwait(False)

                For Each batchId As Integer In batchIds
                    If Not lockedBatches.ContainsKey(batchId) Then
                        Throw New InvalidOperationException($"Stock batch #{batchId} was not found for void reversal.")
                    End If
                Next

                Dim orderedCogs As List(Of SaleCogsRecord) = cogsRows.
                    OrderBy(Function(c) lockedBatches(c.BatchId).ProductId).
                    ThenBy(Function(c) lockedBatches(c.BatchId).ReceiptDate).
                    ThenBy(Function(c) c.BatchId).
                    ToList()

                For Each c As SaleCogsRecord In orderedCogs
                    Dim batchSnap As StockBatchSnapshot = Nothing
                    If Not lockedBatches.TryGetValue(c.BatchId, batchSnap) Then
                        Throw New InvalidOperationException($"Stock batch #{c.BatchId} was not found for void reversal.")
                    End If
                    Dim glToRestore As Decimal = If(c.GlCostDeducted > 0D, c.GlCostDeducted, Math.Round(c.Cogs, 2, MidpointRounding.ToEven))
                    Dim batchAffected As Integer = Await _catalogStore.RestoreStockBatchAsync(
                        tx, c.BatchId, c.QuantityDeducted, glToRestore, batchSnap.RowVersion, currentUser, utcNow, attemptCt).ConfigureAwait(False)
                    If batchAffected <> 1 Then
                        Throw New ConcurrencyConflictException("Inv_StockBatches", c.BatchId.ToString())
                    End If
                    batchSnap.RowVersion += 1UL
                    totalGlCogsToRestore += glToRestore
                Next
            End If

            ' Movements, Void flag, and Negative Acc_RevenueRecords stamped at origTx.TransactionDate
            Dim movements As New List(Of PosStockMovementInsertDto)(lines.Count)
            Dim revRows As New List(Of RevenueRecordInsertDto)(lines.Count)
            For Each line As SalesTransactionLine In lines
                movements.Add(New PosStockMovementInsertDto() With {
                    .ProductId = line.ProductId,
                    .MovementType = MovementType.Adjustment,
                    .Quantity = line.Quantity,
                    .OccurredAt = utcNow,
                    .CreatedBy = currentUser,
                    .CreatedAt = utcNow
                })

                Dim origGross As Decimal = Math.Round(CDec(line.Quantity) * line.UnitPrice, 2, MidpointRounding.ToEven)
                Dim lineCogs As Decimal = If(cogsByProduct.ContainsKey(line.ProductId), cogsByProduct(line.ProductId), 0D)
                Dim exVatNet As Decimal = line.VatableAmount + line.VatExemptAmount + line.ZeroRatedAmount
                Dim origGrossProfit As Decimal = exVatNet - lineCogs

                revRows.Add(New RevenueRecordInsertDto() With {
                    .RecordDate = origTx.TransactionDate,
                    .SourceTransactionId = origTx.Id,
                    .PaymentMethod = origTx.PaymentMethod,
                    .ProductId = line.ProductId,
                    .ProductName = line.ProductName,
                    .QuantitySold = -line.Quantity,
                    .GrossAmount = -origGross,
                    .DiscountAmount = -line.DiscountAmount,
                    .NetAmount = -line.LineTotal,
                    .VatableAmount = -line.VatableAmount,
                    .VatExemptAmount = -line.VatExemptAmount,
                    .ZeroRatedAmount = -line.ZeroRatedAmount,
                    .OutputVat = -line.OutputVat,
                    .VatTreatment = line.Treatment,
                    .COGS = -lineCogs,
                    .GrossProfit = -origGrossProfit,
                    .CreatedBy = currentUser,
                    .CreatedAt = utcNow
                })
            Next

            If movements.Count > 0 Then
                Await _catalogStore.InsertStockMovementsAsync(tx, movements, attemptCt).ConfigureAwait(False)
            End If

            Dim voidAffected As Integer = Await _catalogStore.MarkTransactionVoidedAsync(
                tx, origTx.Id, expectedRowVersion, reason, currentUser, utcNow, attemptCt).ConfigureAwait(False)
            If voidAffected <> 1 Then
                Throw New ConcurrencyConflictException("Pos_SalesTransactions", origTx.Id.ToString())
            End If

            If revRows.Count > 0 Then
                Await _catalogStore.InsertRevenueRecordsAsync(tx, revRows, attemptCt).ConfigureAwait(False)
            End If

            ' Post Operational GL Reversal LAST (stamped at origTx.TransactionDate)
            Dim totalGrandGl As Decimal = Math.Round(origTx.TotalAmount, 2, MidpointRounding.ToEven)
            Dim outputVatGl As Decimal = Math.Round(origTx.VatAmount, 2, MidpointRounding.ToEven)
            Dim netSalesGl As Decimal = Math.Round(totalGrandGl - outputVatGl, 2, MidpointRounding.ToEven)
            Dim glBuilder As New JournalPostingBuilder()
            Dim hasGlLines As Boolean = False

            If totalGrandGl > 0D Then
                If netSalesGl > 0D Then
                    glBuilder.AddDebit(GlAccountCodes.SalesRevenue, netSalesGl, $"Void sale revenue ({origTx.TransactionNumber})")
                End If
                If outputVatGl > 0D Then
                    glBuilder.AddDebit(GlAccountCodes.OutputVat, outputVatGl, $"Void output VAT ({origTx.TransactionNumber})")
                End If
                Dim tenderCode As String = ResolveVoidTenderGlAccount(origTx.PaymentMethod, origTx.PaymentIntentId.HasValue)
                glBuilder.AddCredit(tenderCode, totalGrandGl, $"Void tender reversal ({origTx.TransactionNumber})")
                hasGlLines = True
            End If

            If totalGlCogsToRestore > 0D Then
                glBuilder.AddDebit(GlAccountCodes.Inventory, totalGlCogsToRestore, $"Void inventory restore ({origTx.TransactionNumber})")
                glBuilder.AddCredit(GlAccountCodes.CostOfGoodsSold, totalGlCogsToRestore, $"Void COGS reversal ({origTx.TransactionNumber})")
                hasGlLines = True
            End If

            If hasGlLines Then
                Dim glDraft As JournalPostingDraft = glBuilder.Build(
                    JournalEntryType.Operational,
                    "VISTA.PointOfSale",
                    $"VOID-{origTx.TransactionNumber}",
                    periodId,
                    origTx.TransactionDate,
                    $"Void POS sale {origTx.TransactionNumber}: {reason}",
                    currentUser)
                Await _catalogStore.InsertJournalEntryAsync(tx, glDraft, attemptCt).ConfigureAwait(False)
            End If

            Await _catalogStore.InsertActivityLogAsync(
                tx,
                New VISTA.Shared.Security.ActivityLogEntry() With {
                    .SourceApp = "VISTA.PointOfSale",
                    .UserId = If(SessionContext.IsAuthenticated, CType(SessionContext.CurrentUserId, Integer?), Nothing),
                    .Username = currentUser,
                    .UserRole = If(SessionContext.IsAuthenticated, CType(CInt(SessionContext.CurrentRole), Integer?), Nothing),
                    .ActionType = VISTA.Shared.Security.ActivityActionTypes.POS_VOID,
                    .EntityType = "Pos_SalesTransactions",
                    .EntityId = origTx.Id.ToString(),
                    .Summary = $"Voided {origTx.TransactionNumber} (₱{origTx.TotalAmount:N2}): {reason}.",
                    .OccurredAtUtc = utcNow,
                    .IsSuccess = True
                },
                attemptCt).ConfigureAwait(False)
        End Function

        Private Shared Function ResolveVoidTenderGlAccount(method As PaymentMethod, hasPaymentIntent As Boolean) As String
            If hasPaymentIntent Then
                Return GlAccountCodes.EWalletClearing
            End If
            Select Case method
                Case PaymentMethod.Cash
                    Return GlAccountCodes.CashOnHand
                Case PaymentMethod.GCash
                    Return GlAccountCodes.EWalletClearing
                Case PaymentMethod.BankTransfer
                    Return GlAccountCodes.CashInBank
                Case PaymentMethod.Credit
                    Return GlAccountCodes.AccountsReceivable
                Case Else
                    Throw New ArgumentOutOfRangeException(NameOf(method), "Unsupported PaymentMethod for void GL reversal.")
            End Select
        End Function
    End Class
End Namespace
