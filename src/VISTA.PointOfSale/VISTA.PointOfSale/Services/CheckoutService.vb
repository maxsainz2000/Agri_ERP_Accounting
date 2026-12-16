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
    Public NotInheritable Class CheckoutService
        Private ReadOnly _txRunner As IPosTransactionRunner
        Private ReadOnly _catalogStore As IPosCatalogAndSalesStore
        Private ReadOnly _creditStore As IPosCreditStore
        Private ReadOnly _receiptStore As IPosReceiptAndVatStore
        Private ReadOnly _shiftStore As IPosShiftStore
        Private ReadOnly _paymentIntentStore As IPosPaymentIntentStore

        Public Sub New(
            txRunner As IPosTransactionRunner,
            catalogStore As IPosCatalogAndSalesStore,
            creditStore As IPosCreditStore,
            receiptStore As IPosReceiptAndVatStore,
            Optional shiftStore As IPosShiftStore = Nothing,
            Optional paymentIntentStore As IPosPaymentIntentStore = Nothing)

            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            If creditStore Is Nothing Then Throw New ArgumentNullException(NameOf(creditStore))
            If receiptStore Is Nothing Then Throw New ArgumentNullException(NameOf(receiptStore))

            _txRunner = txRunner
            _catalogStore = catalogStore
            _creditStore = creditStore
            _receiptStore = receiptStore
            _shiftStore = shiftStore
            _paymentIntentStore = paymentIntentStore
        End Sub

        Public Function SearchCatalogAsync(
            searchTerm As String,
            Optional limit As Integer = 100,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PosProductCatalogItem))

            Return _catalogStore.SearchCatalogAsync(searchTerm, limit, ct)
        End Function

        Public Function GetCatalogItemsByIdsAsync(
            productIds As IReadOnlyList(Of Integer),
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem))

            Return _catalogStore.GetCatalogItemsByIdsAsync(productIds, ct)
        End Function

        Public Function GetTransactionsPageAsync(
            request As TransactionPageRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of TransactionPageResult)

            Return _catalogStore.GetTransactionsPageAsync(request, ct)
        End Function

        Public Function GetTransactionDetailAsync(
            transactionId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of (Transaction As SalesTransaction, Receipt As OfficialReceipt, Returns As IReadOnlyList(Of SalesReturn)))

            Return _catalogStore.GetTransactionDetailAsync(transactionId, ct)
        End Function

        Public Async Function CompleteCheckoutAsync(
            request As CheckoutRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of CheckoutResult)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.POS_CHECKOUT,
                UserRole.Cashier,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))

            Dim terminalId As String = If(request.TerminalId, String.Empty).Trim()
            If String.IsNullOrEmpty(terminalId) OrElse terminalId.Length > 32 Then
                Throw New ArgumentException("TerminalId must be between 1 and 32 characters.", NameOf(request))
            End If

            If request.Items Is Nothing OrElse request.Items.Count = 0 Then
                Throw New ArgumentException("At least one item is required for checkout.", NameOf(request))
            End If

            If request.CartDiscountAmount < 0D Then
                Throw New ArgumentException("Cart discount cannot be negative.", NameOf(request))
            End If
            If Math.Round(request.CartDiscountAmount, 2, MidpointRounding.ToEven) <> request.CartDiscountAmount Then
                Throw New ArgumentException("Cart discount cannot exceed 2 decimal places.", NameOf(request))
            End If

            If Not System.Enum.IsDefined(GetType(PaymentMethod), request.PaymentMethod) Then
                Throw New ArgumentException("Invalid PaymentMethod.", NameOf(request))
            End If

            If request.PaymentMethod = PaymentMethod.Credit AndAlso Not request.CreditAccountId.HasValue Then
                Throw New ArgumentException("CreditAccountId is required for Credit sales.", NameOf(request))
            End If

            If request.PaymentMethod = PaymentMethod.Cash Then
                If request.AmountTendered < 0D Then
                    Throw New ArgumentException("Amount tendered cannot be negative.", NameOf(request))
                End If
                If Math.Round(request.AmountTendered, 2, MidpointRounding.ToEven) <> request.AmountTendered Then
                    Throw New ArgumentException("Amount tendered cannot exceed 2 decimal places.", NameOf(request))
                End If
            End If

            Dim seenIds As New HashSet(Of Integer)()
            For Each item As CheckoutItemRequest In request.Items
                If item Is Nothing Then
                    Throw New ArgumentException("Checkout item cannot be null.", NameOf(request))
                End If
                If item.ProductId <= 0 Then
                    Throw New ArgumentException("ProductId must be greater than zero.", NameOf(request))
                End If
                If item.Quantity <= 0 Then
                    Throw New ArgumentException($"Quantity must be greater than zero for product #{item.ProductId}.", NameOf(request))
                End If
                If Not seenIds.Add(item.ProductId) Then
                    Throw New ArgumentException($"Duplicate ProductId #{item.ProductId} in checkout request.", NameOf(request))
                End If
            Next

            Dim orderedItems As List(Of CheckoutItemRequest) = request.Items.OrderBy(Function(i) i.ProductId).ToList()
            Dim orderedProductIds As List(Of Integer) = orderedItems.Select(Function(i) i.ProductId).ToList()
            Dim customerName As String = If(String.IsNullOrWhiteSpace(request.CustomerName), Nothing, request.CustomerName.Trim())
            Dim currentUser As String = SessionContext.CurrentUsername

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of CheckoutResult)
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())
                    Dim manilaNow As DateTime = PosDateNormalization.ToManilaDateTime(utcNow)
                    Dim manilaYear As Integer = manilaNow.Year
                    Dim manilaTodayStartUtc As DateTime = PosDateNormalization.GetManilaDayRangeUtc(manilaNow.Date).StartUtc

                    ' 1. Acc_FinancialPeriods (SHARE)
                    Dim periodId As Integer? = Await _catalogStore.GetOpenManilaPeriodIdAsync(tx, utcNow, attemptCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException("Current accounting period is closed or missing. Contact your Accountant.")
                    End If

                    ' 1b. Optional Pos_CashierShifts (SHARE, Status = Open)
                    If request.ShiftId.HasValue Then
                        If _shiftStore Is Nothing Then
                            Throw New InvalidOperationException("Shift store is not configured for shift-scoped checkout.")
                        End If
                        Dim activeShift As CashierShift = Await _shiftStore.GetShiftByIdAsync(
                            request.ShiftId.Value, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                        If activeShift Is Nothing OrElse activeShift.Status <> CashierShiftStatus.Open Then
                            Throw New InvalidOperationException($"Cashier shift #{request.ShiftId.Value} is missing or closed.")
                        End If
                        If Not String.Equals(activeShift.TerminalId, terminalId, StringComparison.OrdinalIgnoreCase) Then
                            Throw New InvalidOperationException($"Cashier shift #{request.ShiftId.Value} belongs to terminal '{activeShift.TerminalId}', not '{terminalId}'.")
                        End If
                    End If

                    ' 2. Pos_VatConfiguration (Id = 1, SHARE)
                    Dim vatConfig As VatConfiguration = Await _receiptStore.GetVatConfigurationAsync(tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                    If String.IsNullOrWhiteSpace(vatConfig.BusinessName) Then
                        Throw New InvalidOperationException("BusinessName must be configured in VAT Settings before issuing receipts.")
                    End If
                    If vatConfig.IsVatRegistered Then
                        If String.IsNullOrWhiteSpace(vatConfig.BusinessTIN) Then
                            Throw New InvalidOperationException("BusinessTIN must be configured for VAT-registered receipts.")
                        End If
                        If vatConfig.VatRate <= 0D Then
                            Throw New InvalidOperationException("VatRate must be greater than zero for VAT-registered receipts.")
                        End If
                    End If

                    ' 2b. Optional Pos_PaymentIntents (FOR UPDATE, BEFORE products/batches/sales)
                    Dim lockedIntent As PaymentIntent = Nothing
                    Dim expectedIntentStatus As PaymentIntentStatus = If(
                        request.IsUnreconciledRetry,
                        PaymentIntentStatus.PaidUnreconciled,
                        PaymentIntentStatus.Paid)
                    If request.PaymentIntentId.HasValue Then
                        If _paymentIntentStore Is Nothing Then
                            Throw New InvalidOperationException("Payment intent store is not configured for gateway checkout.")
                        End If
                        lockedIntent = Await _paymentIntentStore.GetPaymentIntentByIdAsync(
                            request.PaymentIntentId.Value, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                        If lockedIntent Is Nothing Then
                            Throw New InvalidOperationException($"Payment intent #{request.PaymentIntentId.Value} was not found.")
                        End If
                        If request.ExpectedPaymentIntentRowVersion.HasValue AndAlso lockedIntent.RowVersion <> request.ExpectedPaymentIntentRowVersion.Value Then
                            Throw New ConcurrencyConflictException("Pos_PaymentIntents", lockedIntent.Id.ToString())
                        End If
                        If lockedIntent.Status <> expectedIntentStatus Then
                            Throw New InvalidOperationException($"Payment intent #{lockedIntent.Id} must be '{expectedIntentStatus}' to complete checkout (current: '{lockedIntent.Status}').")
                        End If
                        If lockedIntent.PaymentMethod <> request.PaymentMethod Then
                            Throw New InvalidOperationException($"Payment intent #{lockedIntent.Id} method '{lockedIntent.PaymentMethod}' does not match request '{request.PaymentMethod}'.")
                        End If
                        If request.ShiftId.HasValue AndAlso lockedIntent.ShiftId <> request.ShiftId.Value Then
                            Throw New InvalidOperationException($"Payment intent #{lockedIntent.Id} belongs to shift #{lockedIntent.ShiftId}, not #{request.ShiftId.Value}.")
                        End If
                    End If

                    ' 3. Optional Pos_CreditAccounts (FOR UPDATE)
                    Dim creditAccount As CreditAccount = Nothing
                    If request.PaymentMethod = PaymentMethod.Credit Then
                        creditAccount = Await _creditStore.GetAccountByIdAsync(request.CreditAccountId.Value, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                        If creditAccount Is Nothing Then
                            Throw New InvalidOperationException($"Credit account #{request.CreditAccountId.Value} was not found.")
                        End If
                        If creditAccount.IsDeleted OrElse creditAccount.IsBlocked OrElse creditAccount.CurrentBalance <> 0.0000D Then
                            Throw New CreditBlockedException(creditAccount.Id, creditAccount.CurrentBalance, creditAccount.IsBlocked)
                        End If
                        If String.IsNullOrWhiteSpace(customerName) Then
                            customerName = creditAccount.CustomerName
                        End If
                    End If

                    ' 4. Inv_Products (ProductId ASC, SHARE)
                    Dim lockedProducts As IReadOnlyDictionary(Of Integer, PosProductCatalogItem) =
                        Await _catalogStore.GetProductsLockedForCheckoutAsync(tx, orderedProductIds, attemptCt).ConfigureAwait(False)

                    Dim calcInputs As New List(Of CheckoutCalculationInput)(orderedItems.Count)
                    Dim liveSubtotal As Decimal = 0D
                    For Each item As CheckoutItemRequest In orderedItems
                        Dim prod As PosProductCatalogItem = Nothing
                        If Not lockedProducts.TryGetValue(item.ProductId, prod) OrElse Not prod.IsActive Then
                            Throw New InvalidOperationException($"Product #{item.ProductId} is unavailable or inactive.")
                        End If

                        Dim effectiveUnitPrice As Decimal = prod.RetailPrice
                        If request.UseSnapshotPricing AndAlso request.PaymentIntentId.HasValue Then
                            effectiveUnitPrice = item.ExpectedUnitPrice
                        ElseIf prod.RetailPrice <> item.ExpectedUnitPrice Then
                            Throw New ConcurrencyConflictException("Inv_Products", item.ProductId.ToString(), $"Unit price for '{prod.ProductName}' changed to {prod.RetailPrice:N2}.")
                        End If

                        liveSubtotal += Math.Round(CDec(item.Quantity) * effectiveUnitPrice, 2, MidpointRounding.ToEven)
                        calcInputs.Add(New CheckoutCalculationInput() With {
                            .ProductId = prod.ProductId,
                            .Quantity = item.Quantity,
                            .UnitPrice = effectiveUnitPrice,
                            .Treatment = prod.DefaultVatTreatment
                        })
                    Next

                    If request.CartDiscountAmount > liveSubtotal Then
                        Throw New InvalidOperationException("Cart discount cannot exceed transaction subtotal.")
                    End If

                    ' 5. Inv_StockBatches (ProductId ASC, ReceiptDate ASC, Id ASC, FOR UPDATE)
                    Dim batchesByProduct As New Dictionary(Of Integer, IReadOnlyList(Of StockBatchSnapshot))()
                    For Each item As CheckoutItemRequest In orderedItems
                        Dim prod As PosProductCatalogItem = lockedProducts(item.ProductId)
                        Dim batches As IReadOnlyList(Of StockBatchSnapshot) =
                            Await _catalogStore.GetAvailableBatchesLockedAsync(tx, item.ProductId, manilaTodayStartUtc, attemptCt).ConfigureAwait(False)

                        Dim totalAvail As Integer = batches.Sum(Function(b) b.QuantityRemaining)
                        If totalAvail < item.Quantity Then
                            Throw New InvalidOperationException($"Insufficient unexpired stock for '{prod.Sku}' ({prod.ProductName}). Available: {totalAvail}, Requested: {item.Quantity}.")
                        End If
                        batchesByProduct(item.ProductId) = batches
                    Next

                    If SessionContext.IsAuthenticated AndAlso SessionContext.CurrentRole = UserRole.Cashier Then
                        Dim cashierMaxDiscount As Decimal = Math.Round(liveSubtotal * 0.20D, 2, MidpointRounding.ToEven)
                        If request.CartDiscountAmount > cashierMaxDiscount Then
                            Dim authBy As String = If(request.DiscountAuthorizedBy, String.Empty).Trim()
                            If String.IsNullOrWhiteSpace(authBy) Then
                                Throw New InvalidOperationException("Cashier cart discounts exceeding 20% require Manager override authorization.")
                            End If
                            Dim isAuth As Boolean = Await _catalogStore.IsActiveAuthorizerAsync(tx, authBy, attemptCt).ConfigureAwait(False)
                            If Not isAuth Then
                                Throw New InvalidOperationException($"Discount authorizer '{authBy}' is not an active Manager or SuperAdmin.")
                            End If
                        End If
                    End If

                    ' 6. Compute VAT & verify quote parity before any writes
                    Dim calcResult As CheckoutCalculationResult = PosVatAndDiscountCalculator.ComputeCheckoutLines(calcInputs, request.CartDiscountAmount, vatConfig)
                    If vatConfig.IsVatRegistered <> request.ExpectedIsVatRegistered OrElse
                       calcResult.VatAmount <> request.ExpectedVatAmount OrElse
                       calcResult.GrandTotal <> request.ExpectedGrandTotal Then
                        Throw New ConcurrencyConflictException("Pos_VatConfiguration", "1", "Checkout totals or VAT configuration changed. Please review updated totals before confirming.")
                    End If
                    If lockedIntent IsNot Nothing AndAlso lockedIntent.Amount <> calcResult.GrandTotal Then
                        Throw New InvalidOperationException($"Payment intent #{lockedIntent.Id} amount ({lockedIntent.Amount:N2}) does not match checkout total ({calcResult.GrandTotal:N2}).")
                    End If

                    ' 7. Tender validation
                    Dim amountTendered As Decimal
                    Dim changeAmount As Decimal
                    Select Case request.PaymentMethod
                        Case PaymentMethod.Cash
                            If request.AmountTendered < calcResult.GrandTotal Then
                                Throw New InvalidOperationException($"Cash tendered ({request.AmountTendered:N2}) is less than Grand Total ({calcResult.GrandTotal:N2}).")
                            End If
                            amountTendered = request.AmountTendered
                            changeAmount = amountTendered - calcResult.GrandTotal
                        Case PaymentMethod.GCash, PaymentMethod.BankTransfer
                            If request.AmountTendered <> calcResult.GrandTotal Then
                                Throw New ArgumentException($"{request.PaymentMethod} tender must equal Grand Total ({calcResult.GrandTotal:N2}).", NameOf(request))
                            End If
                            amountTendered = calcResult.GrandTotal
                            changeAmount = 0D
                        Case PaymentMethod.Credit
                            If calcResult.GrandTotal <= 0D Then
                                Throw New InvalidOperationException("Credit sales require Grand Total greater than zero.")
                            End If
                            amountTendered = 0D
                            changeAmount = 0D
                        Case Else
                            Throw New ArgumentException("Unsupported PaymentMethod.", NameOf(request))
                    End Select

                    ' 8. Deduct FIFO batches & collect COGS/movements
                    Dim movements As New List(Of PosStockMovementInsertDto)(orderedItems.Count)
                    Dim pendingCogs As New List(Of SaleCogsRecord)()
                    Dim cogsByProduct As New Dictionary(Of Integer, Decimal)()
                    Dim totalGlCogs As Decimal = 0D

                    For Each item As CheckoutItemRequest In orderedItems
                        Dim remaining As Integer = item.Quantity
                        Dim skuCogs As Decimal = 0D
                        For Each batch As StockBatchSnapshot In batchesByProduct(item.ProductId)
                            If remaining <= 0 Then Exit For
                            Dim takeQty As Integer = Math.Min(batch.QuantityRemaining, remaining)
                            If takeQty <= 0 Then Continue For

                            Dim effectiveRemGl As Decimal = If(
                                batch.RemainingGlCost > 0D,
                                batch.RemainingGlCost,
                                Math.Round(CDec(batch.QuantityRemaining) * batch.UnitCost, 2, MidpointRounding.ToEven))
                            Dim sliceGlCost As Decimal = If(
                                takeQty >= batch.QuantityRemaining,
                                effectiveRemGl,
                                Math.Min(effectiveRemGl, Math.Round((effectiveRemGl * CDec(takeQty)) / CDec(batch.QuantityRemaining), 2, MidpointRounding.ToEven)))

                            Dim affected As Integer = Await _catalogStore.DeductStockBatchAsync(
                                tx, batch.BatchId, takeQty, sliceGlCost, batch.RowVersion, currentUser, utcNow, attemptCt).ConfigureAwait(False)
                            If affected <> 1 Then
                                Throw New ConcurrencyConflictException("Inv_StockBatches", batch.BatchId.ToString())
                            End If

                            Dim sliceCogs As Decimal = Math.Round(CDec(takeQty) * batch.UnitCost, 4, MidpointRounding.ToEven)
                            skuCogs += sliceCogs
                            totalGlCogs += sliceGlCost
                            pendingCogs.Add(New SaleCogsRecord() With {
                                .ProductId = item.ProductId,
                                .BatchId = batch.BatchId,
                                .QuantityDeducted = takeQty,
                                .UnitCost = batch.UnitCost,
                                .Cogs = sliceCogs,
                                .GlCostDeducted = sliceGlCost,
                                .DeductedAt = utcNow,
                                .SourceApp = "VISTA.PointOfSale",
                                .CreatedBy = currentUser
                            })
                            remaining -= takeQty
                        Next

                        cogsByProduct(item.ProductId) = skuCogs
                        movements.Add(New PosStockMovementInsertDto() With {
                            .ProductId = item.ProductId,
                            .MovementType = MovementType.Sale,
                            .Quantity = -item.Quantity,
                            .OccurredAt = utcNow,
                            .CreatedBy = currentUser,
                            .CreatedAt = utcNow
                        })
                    Next

                    If request.PaymentMethod = PaymentMethod.Credit Then
                        Dim creditAffected As Integer = Await _creditStore.ChargeCreditBalanceAsync(
                            tx, creditAccount.Id, creditAccount.RowVersion, calcResult.GrandTotal, currentUser, utcNow, attemptCt).ConfigureAwait(False)
                        If creditAffected <> 1 Then
                            Throw New ConcurrencyConflictException("Pos_CreditAccounts", creditAccount.Id.ToString())
                        End If
                    End If

                    Await _catalogStore.InsertStockMovementsAsync(tx, movements, attemptCt).ConfigureAwait(False)

                    ' 9. Sequences locked immediately before persistence/commit
                    Dim txNumber As String = Await _catalogStore.AllocateTransactionNumberAsync(tx, terminalId, manilaYear, currentUser, utcNow, attemptCt).ConfigureAwait(False)
                    Dim seqHead As ReceiptSequenceHead = Await _receiptStore.LockReceiptSequenceHeadAsync(tx, attemptCt).ConfigureAwait(False)
                    Dim effectiveFiscalYear As Integer = Math.Max(seqHead.FiscalYear, manilaYear)
                    Dim effectiveNextOr As Integer = If(seqHead.FiscalYear < effectiveFiscalYear, 1, seqHead.NextValue)
                    Dim orNumber As String = $"OR-{effectiveFiscalYear}-{effectiveNextOr:D4}"

                    ' 10. Insert Transaction & Lines
                    Dim txRecord As New SalesTransaction() With {
                        .TransactionNumber = txNumber,
                        .TerminalId = terminalId,
                        .ShiftId = request.ShiftId,
                        .PaymentIntentId = request.PaymentIntentId,
                        .TransactionDate = utcNow,
                        .CustomerName = customerName,
                        .PaymentMethod = request.PaymentMethod,
                        .SubTotal = calcResult.SubTotal,
                        .DiscountAmount = calcResult.DiscountAmount,
                        .VatAmount = calcResult.VatAmount,
                        .TotalAmount = calcResult.GrandTotal,
                        .AmountTendered = amountTendered,
                        .ChangeAmount = changeAmount,
                        .VatableSales = calcResult.VatableSales,
                        .VatExemptSales = calcResult.VatExemptSales,
                        .ZeroRatedSales = calcResult.ZeroRatedSales,
                        .VatRateSnapshot = vatConfig.VatRate,
                        .IsVatRegisteredSnapshot = vatConfig.IsVatRegistered,
                        .IsVoided = False,
                        .VoidReason = Nothing,
                        .CreditAccountId = request.CreditAccountId,
                        .CreatedBy = currentUser,
                        .CreatedAt = utcNow,
                        .RowVersion = 1UL
                    }
                    txRecord.Id = Await _catalogStore.InsertSalesTransactionAsync(tx, txRecord, attemptCt).ConfigureAwait(False)

                    If lockedIntent IsNot Nothing Then
                        Dim intentAffected As Integer = Await _paymentIntentStore.TransitionStatusAsync(
                            tx,
                            lockedIntent.Id,
                            lockedIntent.RowVersion,
                            expectedIntentStatus,
                            PaymentIntentStatus.Completed,
                            ct:=attemptCt).ConfigureAwait(False)
                        If intentAffected <> 1 Then
                            Throw New ConcurrencyConflictException("Pos_PaymentIntents", lockedIntent.Id.ToString())
                        End If
                    End If

                    Dim txLines As New List(Of SalesTransactionLine)(calcResult.Lines.Count)
                    Dim revRows As New List(Of RevenueRecordInsertDto)(calcResult.Lines.Count)
                    For Each calcLine As CheckoutVatLineResult In calcResult.Lines
                        Dim prod As PosProductCatalogItem = lockedProducts(calcLine.ProductId)
                        txLines.Add(New SalesTransactionLine() With {
                            .TransactionId = txRecord.Id,
                            .ProductId = calcLine.ProductId,
                            .ProductName = prod.ProductName,
                            .Quantity = calcLine.Quantity,
                            .UnitPrice = calcLine.UnitPrice,
                            .DiscountAmount = calcLine.AllocatedDiscount,
                            .LineTotal = calcLine.NetAmount,
                            .Treatment = calcLine.EffectiveTreatment,
                            .VatableAmount = calcLine.VatableAmount,
                            .VatExemptAmount = calcLine.VatExemptAmount,
                            .ZeroRatedAmount = calcLine.ZeroRatedAmount,
                            .OutputVat = calcLine.OutputVat,
                            .CreatedBy = currentUser,
                            .CreatedAt = utcNow
                        })

                        Dim skuCogs As Decimal = cogsByProduct(calcLine.ProductId)
                        Dim exVatNet As Decimal = calcLine.VatableAmount + calcLine.VatExemptAmount + calcLine.ZeroRatedAmount
                        revRows.Add(New RevenueRecordInsertDto() With {
                            .RecordDate = utcNow,
                            .SourceTransactionId = txRecord.Id,
                            .PaymentMethod = request.PaymentMethod,
                            .ProductId = calcLine.ProductId,
                            .ProductName = prod.ProductName,
                            .QuantitySold = calcLine.Quantity,
                            .GrossAmount = calcLine.GrossAmount,
                            .DiscountAmount = calcLine.AllocatedDiscount,
                            .NetAmount = calcLine.NetAmount,
                            .VatableAmount = calcLine.VatableAmount,
                            .VatExemptAmount = calcLine.VatExemptAmount,
                            .ZeroRatedAmount = calcLine.ZeroRatedAmount,
                            .OutputVat = calcLine.OutputVat,
                            .VatTreatment = calcLine.EffectiveTreatment,
                            .COGS = skuCogs,
                            .GrossProfit = exVatNet - skuCogs,
                            .CreatedBy = currentUser,
                            .CreatedAt = utcNow
                        })
                    Next
                    txRecord.Lines = txLines

                    Await _catalogStore.InsertSalesTransactionLinesAsync(tx, txLines, attemptCt).ConfigureAwait(False)
                    For Each c As SaleCogsRecord In pendingCogs
                        c.TransactionId = txRecord.Id
                    Next
                    Await _catalogStore.InsertSaleCogsAsync(tx, pendingCogs, attemptCt).ConfigureAwait(False)
                    Await _catalogStore.InsertRevenueRecordsAsync(tx, revRows, attemptCt).ConfigureAwait(False)

                    ' 11. Official Receipt & Hash Chain
                    Dim normalizedTin As String = If(String.IsNullOrWhiteSpace(vatConfig.BusinessTIN), Nothing, vatConfig.BusinessTIN.Trim())
                    Dim normalizedAddr As String = If(String.IsNullOrWhiteSpace(vatConfig.BusinessAddress), Nothing, vatConfig.BusinessAddress.Trim())
                    Dim receipt As New OfficialReceipt() With {
                        .TransactionId = txRecord.Id,
                        .ReceiptNumber = orNumber,
                        .BusinessName = vatConfig.BusinessName.Trim(),
                        .BusinessAddress = normalizedAddr,
                        .BusinessTIN = normalizedTin,
                        .IssueDate = utcNow,
                        .TotalAmount = calcResult.GrandTotal,
                        .VatAmount = calcResult.VatAmount,
                        .IsVatRegistered = vatConfig.IsVatRegistered,
                        .CreatedBy = currentUser,
                        .CreatedAt = utcNow
                    }

                    Dim canonicalPayload As String = CanonicalReceiptPayloadBuilder.BuildCanonicalPayload(receipt, txLines)
                    Dim integrityHash As String = CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(canonicalPayload, seqHead.LastIntegrityHash)
                    receipt.IntegrityHash = integrityHash
                    receipt.Id = Await _receiptStore.InsertOfficialReceiptAsync(tx, receipt, attemptCt).ConfigureAwait(False)

                    Dim integrity As New ReceiptIntegrity() With {
                        .ReceiptId = receipt.Id,
                        .IntegrityHash = integrityHash,
                        .PreviousHash = seqHead.LastIntegrityHash,
                        .RetentionExpiresAt = utcNow.AddYears(10),
                        .CanonicalPayload = canonicalPayload,
                        .CreatedBy = currentUser,
                        .CreatedAt = utcNow
                    }
                    integrity.Id = Await _receiptStore.InsertReceiptIntegrityAsync(tx, integrity, attemptCt).ConfigureAwait(False)

                    Dim seqAffected As Integer = Await _receiptStore.UpdateReceiptSequenceHeadAsync(
                        tx, effectiveFiscalYear, effectiveNextOr + 1, integrityHash, seqHead.RowVersion, currentUser, utcNow, attemptCt).ConfigureAwait(False)
                    If seqAffected <> 1 Then
                        Throw New ConcurrencyConflictException("Pos_ReceiptSequence", "1")
                    End If

                    ' 12. Post Operational GL LAST (immediately before COMMIT)
                    Dim totalGrandGl As Decimal = Math.Round(calcResult.GrandTotal, 2, MidpointRounding.ToEven)
                    Dim outputVatGl As Decimal = Math.Round(calcResult.VatAmount, 2, MidpointRounding.ToEven)
                    Dim netSalesGl As Decimal = Math.Round(totalGrandGl - outputVatGl, 2, MidpointRounding.ToEven)
                    Dim glBuilder As New JournalPostingBuilder()
                    Dim hasGlLines As Boolean = False

                    If totalGrandGl > 0D Then
                        Dim tenderCode As String = ResolveTenderGlAccount(request.PaymentMethod, request.PaymentIntentId.HasValue, request.IsUnreconciledRetry)
                        glBuilder.AddDebit(tenderCode, totalGrandGl, $"POS {request.PaymentMethod} ({txNumber})")
                        If netSalesGl > 0D Then
                            glBuilder.AddCredit(GlAccountCodes.SalesRevenue, netSalesGl, $"Sales revenue ({txNumber})")
                        End If
                        If outputVatGl > 0D Then
                            glBuilder.AddCredit(GlAccountCodes.OutputVat, outputVatGl, $"Output VAT ({txNumber})")
                        End If
                        hasGlLines = True
                    End If

                    If totalGlCogs > 0D Then
                        glBuilder.AddDebit(GlAccountCodes.CostOfGoodsSold, totalGlCogs, $"COGS ({txNumber})")
                        glBuilder.AddCredit(GlAccountCodes.Inventory, totalGlCogs, $"Inventory reduction ({txNumber})")
                        hasGlLines = True
                    End If

                    If hasGlLines Then
                        Dim glDraft As JournalPostingDraft = glBuilder.Build(
                            JournalEntryType.Operational,
                            "VISTA.PointOfSale",
                            txNumber,
                            periodId.Value,
                            utcNow,
                            $"POS sale {txNumber} ({orNumber})",
                            currentUser)
                        Await _catalogStore.InsertJournalEntryAsync(tx, glDraft, attemptCt).ConfigureAwait(False)
                    End If

                    Dim discountSuffix As String = String.Empty
                    If request.CartDiscountAmount > 0D Then
                        Dim discCat As String = If(String.IsNullOrWhiteSpace(request.DiscountCategory), "Manual", request.DiscountCategory.Trim())
                        Dim authNote As String = If(String.IsNullOrWhiteSpace(request.DiscountAuthorizedBy), String.Empty, $", Auth: {request.DiscountAuthorizedBy.Trim()}")
                        discountSuffix = $", Discount: ₱{request.CartDiscountAmount:N2} ({discCat}{authNote})"
                    End If
                    Await _catalogStore.InsertActivityLogAsync(
                        tx,
                        New VISTA.Shared.Security.ActivityLogEntry() With {
                            .SourceApp = "VISTA.PointOfSale",
                            .UserId = If(SessionContext.IsAuthenticated, CType(SessionContext.CurrentUserId, Integer?), Nothing),
                            .Username = currentUser,
                            .UserRole = If(SessionContext.IsAuthenticated, CType(CInt(SessionContext.CurrentRole), Integer?), Nothing),
                            .ActionType = VISTA.Shared.Security.ActivityActionTypes.POS_CHECKOUT,
                            .EntityType = "Pos_SalesTransactions",
                            .EntityId = txRecord.Id.ToString(),
                            .Summary = $"Checkout {txNumber} ({orNumber}) via {request.PaymentMethod}, Total: ₱{txRecord.TotalAmount:N2}{discountSuffix}.",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = True
                        },
                        attemptCt).ConfigureAwait(False)

                    Return New CheckoutResult() With {
                        .Transaction = txRecord,
                        .Receipt = receipt,
                        .Integrity = integrity
                    }
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Private Shared Function ResolveTenderGlAccount(method As PaymentMethod, hasPaymentIntent As Boolean, isUnreconciledRetry As Boolean) As String
            If hasPaymentIntent Then
                Return If(isUnreconciledRetry, GlAccountCodes.UnreconciledEWalletLiability, GlAccountCodes.EWalletClearing)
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
                    Throw New ArgumentOutOfRangeException(NameOf(method), "Unsupported PaymentMethod for GL tender mapping.")
            End Select
        End Function
    End Class
End Namespace
