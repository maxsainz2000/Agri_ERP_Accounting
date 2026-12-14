Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.PointOfSale.Calculators
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class SalesReturnService
        Private ReadOnly _txRunner As IPosTransactionRunner
        Private ReadOnly _catalogStore As IPosCatalogAndSalesStore
        Private ReadOnly _creditStore As IPosCreditStore
        Private ReadOnly _shiftStore As IPosShiftStore
        Private ReadOnly _paymentIntentStore As IPosPaymentIntentStore

        Public Sub New(
            txRunner As IPosTransactionRunner,
            catalogStore As IPosCatalogAndSalesStore,
            creditStore As IPosCreditStore,
            Optional shiftStore As IPosShiftStore = Nothing,
            Optional paymentIntentStore As IPosPaymentIntentStore = Nothing)

            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            If creditStore Is Nothing Then Throw New ArgumentNullException(NameOf(creditStore))
            _txRunner = txRunner
            _catalogStore = catalogStore
            _creditStore = creditStore
            _shiftStore = shiftStore
            _paymentIntentStore = paymentIntentStore
        End Sub

        Public Async Function ProcessReturnAsync(
            request As ReturnRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer)

            SessionWriteGuard.AssertCanWrite(
                UserRole.Cashier,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If request.OriginalTransactionId <= 0 Then
                Throw New ArgumentException("OriginalTransactionId must be greater than zero.", NameOf(request))
            End If
            If request.ProductId <= 0 Then
                Throw New ArgumentException("ProductId must be greater than zero.", NameOf(request))
            End If
            If request.QuantityReturned <= 0 Then
                Throw New ArgumentException("QuantityReturned must be greater than zero.", NameOf(request))
            End If

            Dim reason As String = If(request.Reason, String.Empty).Trim()
            If String.IsNullOrEmpty(reason) OrElse reason.Length > 255 Then
                Throw New ArgumentException("Return reason must be between 1 and 255 characters.", NameOf(request))
            End If

            Dim requiresAuthorizerCheck As Boolean = False
            Dim effectiveAuthorizer As String
            Dim currentRole As UserRole = SessionContext.CurrentRole
            If currentRole = UserRole.Manager OrElse currentRole = UserRole.SuperAdmin Then
                SessionWriteGuard.AssertHasPermission(PermissionCodes.POS_RETURN_PROCESS)
                effectiveAuthorizer = SessionContext.CurrentUsername
            Else
                If String.IsNullOrWhiteSpace(request.AuthorizedBy) Then
                    Throw New ArgumentException("Manager authorization (AuthorizedBy) is required for Cashier returns.", NameOf(request))
                End If
                requiresAuthorizerCheck = True
                effectiveAuthorizer = request.AuthorizedBy.Trim()
            End If

            Dim preRead As SalesTransaction = Await _catalogStore.GetTransactionByIdAsync(request.OriginalTransactionId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If preRead Is Nothing Then
                Throw New InvalidOperationException($"Original transaction #{request.OriginalTransactionId} was not found.")
            End If

            Dim currentUser As String = SessionContext.CurrentUsername

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of Integer)
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())

                    ' 1. Acc_FinancialPeriods (SHARE)
                    Dim periodId As Integer? = Await _catalogStore.GetOpenManilaPeriodIdAsync(tx, utcNow, attemptCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException("Current accounting period is closed or missing. Returns cannot be posted.")
                    End If

                    ' 1a. Acc_VatReturns (SHARE, FilingStatus < 2)
                    If Await _catalogStore.HasFiledVatReturnCoveringAsync(tx, utcNow, attemptCt).ConfigureAwait(False) Then
                        Throw New InvalidOperationException("Cannot process return because a VAT/Percentage Tax return covering today has already been filed.")
                    End If

                    ' 1b. Optional Pos_CashierShifts (SHARE, Status = Open)
                    If request.ShiftId.HasValue Then
                        If _shiftStore Is Nothing Then
                            Throw New InvalidOperationException("Shift store is not configured for shift-scoped returns.")
                        End If
                        Dim activeShift As CashierShift = Await _shiftStore.GetShiftByIdAsync(
                            request.ShiftId.Value, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                        If activeShift Is Nothing OrElse activeShift.Status <> CashierShiftStatus.Open Then
                            Throw New InvalidOperationException($"Cashier shift #{request.ShiftId.Value} is missing or closed.")
                        End If
                    End If

                    ' 1c. Pos_PaymentIntents (FOR UPDATE, BEFORE Pos_SalesTransactions)
                    If preRead.PaymentIntentId.HasValue AndAlso _paymentIntentStore IsNot Nothing Then
                        Dim lockedIntent As PaymentIntent = Await _paymentIntentStore.GetPaymentIntentByIdAsync(
                            preRead.PaymentIntentId.Value, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                        If lockedIntent Is Nothing Then
                            Throw New InvalidOperationException($"Payment intent #{preRead.PaymentIntentId.Value} was not found.")
                        End If
                        If lockedIntent.Status <> PaymentIntentStatus.Completed Then
                            Throw New InvalidOperationException($"Cannot process sales return while payment intent #{lockedIntent.Id} is in status '{lockedIntent.Status}'.")
                        End If
                    End If

                    ' 2. Pos_SalesTransactions (FOR UPDATE)
                    Dim origTx As SalesTransaction = Await _catalogStore.GetTransactionByIdAsync(
                        request.OriginalTransactionId, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If origTx Is Nothing Then
                        Throw New InvalidOperationException($"Original transaction #{request.OriginalTransactionId} was not found.")
                    End If
                    If origTx.IsVoided Then
                        Throw New InvalidOperationException($"Transaction '{origTx.TransactionNumber}' has already been voided.")
                    End If

                    ' 3. Pos_SalesTransactionLines & Pos_SalesReturns (SHARE)
                    Dim lines As IReadOnlyList(Of SalesTransactionLine) =
                        Await _catalogStore.GetTransactionLinesLockedAsync(tx, origTx.Id, attemptCt).ConfigureAwait(False)
                    Dim origLine As SalesTransactionLine = lines.FirstOrDefault(Function(l) l.ProductId = request.ProductId)
                    If origLine Is Nothing Then
                        Throw New InvalidOperationException($"Product #{request.ProductId} was not part of transaction '{origTx.TransactionNumber}'.")
                    End If

                    Dim priorTotals As PriorReturnAndReversalTotals =
                        Await _catalogStore.GetPriorReturnAndReversalTotalsAsync(tx, origTx.Id, origLine.ProductId, attemptCt).ConfigureAwait(False)
                    Dim remainingReturnable As Integer = origLine.Quantity - priorTotals.PriorReturnedQty
                    If request.QuantityReturned > remainingReturnable Then
                        Throw New InvalidOperationException($"Return quantity ({request.QuantityReturned}) exceeds remaining returnable quantity ({remainingReturnable}).")
                    End If

                    Dim mathResult As ReturnMathResult = PosVatAndDiscountCalculator.ComputeReturnAmounts(
                        origLine, origTx.IsVatRegisteredSnapshot, origTx.VatRateSnapshot, request.QuantityReturned, priorTotals)

                    Dim effectiveRefundMethod As PaymentMethod
                    If origTx.PaymentMethod = PaymentMethod.Credit Then
                        If request.RefundPaymentMethod.HasValue AndAlso request.RefundPaymentMethod.Value <> PaymentMethod.Credit Then
                            Throw New InvalidOperationException("Credit sales returns must reduce the customer's Credit account.")
                        End If
                        effectiveRefundMethod = PaymentMethod.Credit
                    Else
                        effectiveRefundMethod = request.RefundPaymentMethod.GetValueOrDefault(origTx.PaymentMethod)
                        If effectiveRefundMethod = PaymentMethod.Credit OrElse Not System.Enum.IsDefined(GetType(PaymentMethod), effectiveRefundMethod) Then
                            Throw New InvalidOperationException("Non-credit sales returns must refund via Cash, GCash, or BankTransfer.")
                        End If
                    End If

                    ' 4. Optional Pos_CreditAccounts (FOR UPDATE)
                    If origTx.PaymentMethod = PaymentMethod.Credit Then
                        If Not origTx.CreditAccountId.HasValue Then
                            Throw New InvalidOperationException("Original credit sale is missing CreditAccountId.")
                        End If
                        Dim creditAcc As CreditAccount = Await _creditStore.GetAccountByIdAsync(
                            origTx.CreditAccountId.Value, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                        If creditAcc Is Nothing OrElse creditAcc.IsDeleted Then
                            Throw New InvalidOperationException($"Credit account #{origTx.CreditAccountId.Value} was not found.")
                        End If
                        If creditAcc.CurrentBalance < mathResult.RefundNet Then
                            Throw New InvalidOperationException($"Credit return refund ({mathResult.RefundNet:N2}) exceeds remaining customer balance ({creditAcc.CurrentBalance:N2}).")
                        End If

                        Dim credAffected As Integer = Await _creditStore.ApplyCreditReductionAsync(
                            tx, creditAcc.Id, creditAcc.RowVersion, mathResult.RefundNet, False, currentUser, utcNow, attemptCt).ConfigureAwait(False)
                        If credAffected <> 1 Then
                            Throw New ConcurrencyConflictException("Pos_CreditAccounts", creditAcc.Id.ToString())
                        End If
                    End If

                    ' 5. Optional Inv_SaleCogs (SHARE) + Inv_StockBatches (FOR UPDATE)
                    Dim restoredCogs As Decimal = 0D
                    Dim totalGlCostRestored As Decimal = 0D
                    If request.IsRestocked Then
                        Dim cogsRows As IReadOnlyList(Of SaleCogsRecord) =
                            Await _catalogStore.GetSaleCogsForTransactionAsync(tx, origTx.Id, origLine.ProductId, attemptCt).ConfigureAwait(False)
                        Dim plan As IReadOnlyList(Of RestockPlanSlice) = PosVatAndDiscountCalculator.BuildRestockPlan(
                            cogsRows, priorTotals.PriorRestockedQty, request.QuantityReturned, priorTotals.PriorGlCostRestored)

                        Dim batchIds As List(Of Integer) = plan.Select(Function(s) s.BatchId).Distinct().OrderBy(Function(id) id).ToList()
                        Dim lockedBatches As IReadOnlyDictionary(Of Integer, StockBatchSnapshot) =
                            Await _catalogStore.GetBatchesByIdsLockedAsync(tx, batchIds, attemptCt).ConfigureAwait(False)

                        For Each batchId As Integer In batchIds
                            If Not lockedBatches.ContainsKey(batchId) Then
                                Throw New InvalidOperationException($"Stock batch #{batchId} was not found for restocking.")
                            End If
                        Next

                        Dim orderedSlices As List(Of RestockPlanSlice) = plan.
                            OrderBy(Function(s) lockedBatches(s.BatchId).ProductId).
                            ThenBy(Function(s) lockedBatches(s.BatchId).ReceiptDate).
                            ThenBy(Function(s) s.BatchId).
                            ToList()

                        For Each slice As RestockPlanSlice In orderedSlices
                            Dim batchSnap As StockBatchSnapshot = Nothing
                            If Not lockedBatches.TryGetValue(slice.BatchId, batchSnap) Then
                                Throw New InvalidOperationException($"Stock batch #{slice.BatchId} was not found for restocking.")
                            End If
                            Dim sliceGlCost As Decimal = slice.GlCostToRestore
                            If batchSnap.InitialGlCost > 0D Then
                                Dim headroom As Decimal = Math.Max(0D, batchSnap.InitialGlCost - batchSnap.RemainingGlCost)
                                sliceGlCost = Math.Min(sliceGlCost, headroom)
                            End If
                            Dim batchAffected As Integer = Await _catalogStore.RestoreStockBatchAsync(
                                tx, slice.BatchId, slice.QuantityToRestore, sliceGlCost, batchSnap.RowVersion, currentUser, utcNow, attemptCt).ConfigureAwait(False)
                            If batchAffected <> 1 Then
                                Throw New ConcurrencyConflictException("Inv_StockBatches", slice.BatchId.ToString())
                            End If
                            batchSnap.RemainingGlCost += sliceGlCost
                            restoredCogs += slice.CogsToRestore
                            totalGlCostRestored += sliceGlCost
                        Next

                        Await _catalogStore.InsertStockMovementsAsync(tx, New PosStockMovementInsertDto() {
                            New PosStockMovementInsertDto() With {
                                .ProductId = origLine.ProductId,
                                .MovementType = MovementType.[Return],
                                .Quantity = request.QuantityReturned,
                                .OccurredAt = utcNow,
                                .CreatedBy = currentUser,
                                .CreatedAt = utcNow
                            }
                        }, attemptCt).ConfigureAwait(False)
                    End If

                    ' 6. Sys_UserAccounts (SHARE) post-batch authorizer check for Cashier
                    If requiresAuthorizerCheck Then
                        Dim validAuth As Boolean = Await _catalogStore.IsActiveAuthorizerAsync(tx, effectiveAuthorizer, attemptCt).ConfigureAwait(False)
                        If Not validAuth Then
                            Throw New InvalidOperationException($"Manager override account '{effectiveAuthorizer}' is not an active unlocked Manager or SuperAdmin.")
                        End If
                    End If

                    ' 7. Insert Pos_SalesReturns & negative Acc_RevenueRecords
                    Dim retRecord As New SalesReturn() With {
                        .OriginalTransactionId = origTx.Id,
                        .ShiftId = request.ShiftId,
                        .ReturnDate = utcNow,
                        .ProductId = origLine.ProductId,
                        .ProductName = origLine.ProductName,
                        .QuantityReturned = request.QuantityReturned,
                        .UnitPrice = origLine.UnitPrice,
                        .RefundAmount = mathResult.RefundNet,
                        .RefundPaymentMethod = effectiveRefundMethod,
                        .GlCostRestored = totalGlCostRestored,
                        .Reason = reason,
                        .IsRestocked = request.IsRestocked,
                        .AuthorizedBy = effectiveAuthorizer,
                        .CreatedBy = currentUser,
                        .CreatedAt = utcNow
                    }
                    Dim returnId As Integer = Await _catalogStore.InsertSalesReturnAsync(tx, retRecord, attemptCt).ConfigureAwait(False)

                    Dim exVatRev As Decimal = mathResult.VatableReversal + mathResult.ExemptReversal + mathResult.ZeroRatedReversal
                    Dim negGrossProfit As Decimal = -exVatRev - (-restoredCogs)

                    Await _catalogStore.InsertRevenueRecordsAsync(tx, New RevenueRecordInsertDto() {
                        New RevenueRecordInsertDto() With {
                            .RecordDate = utcNow,
                            .SourceTransactionId = origTx.Id,
                            .PaymentMethod = origTx.PaymentMethod,
                            .ProductId = origLine.ProductId,
                            .ProductName = origLine.ProductName,
                            .QuantitySold = -request.QuantityReturned,
                            .GrossAmount = -mathResult.GrossReversal,
                            .DiscountAmount = -mathResult.DiscountReversal,
                            .NetAmount = -mathResult.RefundNet,
                            .VatableAmount = -mathResult.VatableReversal,
                            .VatExemptAmount = -mathResult.ExemptReversal,
                            .ZeroRatedAmount = -mathResult.ZeroRatedReversal,
                            .OutputVat = -mathResult.OutputVatReversal,
                            .VatTreatment = origLine.Treatment,
                            .COGS = -restoredCogs,
                            .GrossProfit = negGrossProfit,
                            .CreatedBy = currentUser,
                            .CreatedAt = utcNow
                        }
                    }, attemptCt).ConfigureAwait(False)

                    ' 8. Post Operational GL LAST
                    Dim refundGlTotal As Decimal = Math.Round(mathResult.RefundNet, 2, MidpointRounding.ToEven)
                    Dim outputVatGlRev As Decimal = Math.Round(mathResult.OutputVatReversal, 2, MidpointRounding.ToEven)
                    Dim netSalesGlRev As Decimal = Math.Round(refundGlTotal - outputVatGlRev, 2, MidpointRounding.ToEven)
                    Dim glBuilder As New JournalPostingBuilder()
                    Dim hasGlLines As Boolean = False

                    If refundGlTotal > 0D Then
                        If netSalesGlRev > 0D Then
                            glBuilder.AddDebit(GlAccountCodes.SalesReturns, netSalesGlRev, $"Sales return ({origTx.TransactionNumber})")
                        End If
                        If outputVatGlRev > 0D Then
                            glBuilder.AddDebit(GlAccountCodes.OutputVat, outputVatGlRev, $"Output VAT reversal ({origTx.TransactionNumber})")
                        End If
                        Dim refundAccountCode As String = ResolveRefundGlAccount(effectiveRefundMethod, origTx.PaymentIntentId.HasValue)
                        glBuilder.AddCredit(refundAccountCode, refundGlTotal, $"Refund ({effectiveRefundMethod})")
                        hasGlLines = True
                    End If

                    If request.IsRestocked AndAlso totalGlCostRestored > 0D Then
                        glBuilder.AddDebit(GlAccountCodes.Inventory, totalGlCostRestored, $"Restock return ({origTx.TransactionNumber})")
                        glBuilder.AddCredit(GlAccountCodes.CostOfGoodsSold, totalGlCostRestored, $"COGS reversal ({origTx.TransactionNumber})")
                        hasGlLines = True
                    End If

                    If hasGlLines Then
                        Dim glDraft As JournalPostingDraft = glBuilder.Build(
                            JournalEntryType.Operational,
                            "VISTA.PointOfSale",
                            $"RET-{returnId}",
                            periodId.Value,
                            utcNow,
                            $"Sales return #{returnId} on {origTx.TransactionNumber}",
                            currentUser)
                        Await _catalogStore.InsertJournalEntryAsync(tx, glDraft, attemptCt).ConfigureAwait(False)
                    End If

                    Await _catalogStore.InsertActivityLogAsync(
                        tx,
                        New VISTA.Shared.Security.ActivityLogEntry() With {
                            .SourceApp = "VISTA.PointOfSale",
                            .UserId = SessionContext.CurrentUserId,
                            .Username = currentUser,
                            .UserRole = CInt(SessionContext.CurrentRole),
                            .ActionType = ActivityActionTypes.POS_RETURN,
                            .EntityType = "Pos_SalesReturns",
                            .EntityId = returnId.ToString(),
                            .Summary = $"Sales return #{returnId} on {origTx.TransactionNumber} (x{request.QuantityReturned}, Refund: ₱{mathResult.RefundNet:N2}).",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = True
                        },
                        attemptCt).ConfigureAwait(False)

                    Return returnId
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Private Shared Function ResolveRefundGlAccount(method As PaymentMethod, isGatewayOrigin As Boolean) As String
            If isGatewayOrigin AndAlso (method = PaymentMethod.GCash OrElse method = PaymentMethod.BankTransfer) Then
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
                    Throw New ArgumentOutOfRangeException(NameOf(method), "Unsupported refund PaymentMethod.")
            End Select
        End Function
    End Class
End Namespace
