Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Procurement.Calculators
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class VendorReturnService
        Private ReadOnly _txRunner As IPurchasingTransactionRunner
        Private ReadOnly _intakeStore As IPurchaseOrderIntakeStore
        Private ReadOnly _returnStore As IVendorReturnStore

        Public Sub New(
            txRunner As IPurchasingTransactionRunner,
            intakeStore As IPurchaseOrderIntakeStore,
            returnStore As IVendorReturnStore)

            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If intakeStore Is Nothing Then Throw New ArgumentNullException(NameOf(intakeStore))
            If returnStore Is Nothing Then Throw New ArgumentNullException(NameOf(returnStore))

            _txRunner = txRunner
            _intakeStore = intakeStore
            _returnStore = returnStore
        End Sub

        Public Function GetReturnableLinesAsync(
            poId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReturnableReceiptLineDto))

            ProcurementAccessGuard.AssertCanView()
            Return _returnStore.GetReturnableReceiptLinesAsync(poId, ct)
        End Function

        Public Function GetVendorReturnsAsync(
            Optional vendorId As Integer? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VendorReturn))

            ProcurementAccessGuard.AssertCanView()
            Return _returnStore.GetVendorReturnsAsync(vendorId, ct)
        End Function

        Public Function GetVendorReturnByIdAsync(
            returnId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of VendorReturn)

            ProcurementAccessGuard.AssertCanView()
            Return _returnStore.GetVendorReturnByIdAsync(returnId, ct)
        End Function

        Public Async Function PostVendorReturnAsync(
            request As PostVendorReturnRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of VendorReturn)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.PUR_PO_APPROVE,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If request.PurchaseOrderId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(request), "PurchaseOrderId must be positive.")
            If request.GoodsReceiptId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(request), "GoodsReceiptId must be positive.")
            If request.Lines Is Nothing OrElse request.Lines.Count = 0 Then
                Throw New ArgumentException("At least one return line is required.", NameOf(request))
            End If

            Dim reason As String = If(request.Reason, String.Empty).Trim()
            If String.IsNullOrWhiteSpace(reason) Then
                Throw New ArgumentException("Return reason is required.", NameOf(request))
            End If
            If reason.Length > 64 Then reason = reason.Substring(0, 64)

            Dim mode As String = If(request.SettlementMode, String.Empty).Trim()
            If Not VendorReturnSettlementModes.Allowed.Any(Function(m) String.Equals(m, mode, StringComparison.Ordinal)) Then
                Throw New ArgumentException($"Invalid settlement mode '{request.SettlementMode}'.", NameOf(request))
            End If

            Dim seenPairs As New HashSet(Of (Integer, Integer))()
            For Each ln As PostVendorReturnLineDto In request.Lines
                If ln.GoodsReceiptLineId <= 0 OrElse ln.StockBatchId <= 0 Then
                    Throw New ArgumentException("Receipt line ID and stock batch ID must be positive.")
                End If
                If ln.QuantityReturned <= 0 Then
                    Throw New ArgumentOutOfRangeException(NameOf(request), "Returned quantity must be greater than zero.")
                End If
                If Not seenPairs.Add((ln.GoodsReceiptLineId, ln.StockBatchId)) Then
                    Throw New ArgumentException("Duplicate receipt line / batch entries are not allowed.")
                End If
            Next

            Dim trimmedMemoRef As String = If(String.IsNullOrWhiteSpace(request.SupplierCreditMemoRef), Nothing, request.SupplierCreditMemoRef.Trim())
            If trimmedMemoRef IsNot Nothing AndAlso trimmedMemoRef.Length > 128 Then trimmedMemoRef = trimmedMemoRef.Substring(0, 128)
            Dim trimmedNotes As String = If(String.IsNullOrWhiteSpace(request.Notes), Nothing, request.Notes.Trim())

            Dim actor As String = If(String.IsNullOrWhiteSpace(SessionContext.CurrentUsername), "System", SessionContext.CurrentUsername)
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
            Dim manilaNow As DateTime = ManilaBusinessClock.ToManila(utcNow)
            Dim manilaQuarter As Integer = ((manilaNow.Month - 1) \ 3) + 1

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of VendorReturn)
                    ' 1. Period & VAT return guards
                    Dim vatConfig As VatConfigSnapshot = Await _intakeStore.GetVatConfigurationAsync(tx, txCt).ConfigureAwait(False)
                    Dim periodId As Integer? = Await _intakeStore.GetOpenManilaPeriodIdAsync(tx, utcNow, txCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException($"Financial period for {manilaNow:yyyy-MM} (Asia/Manila) is missing or closed.")
                    End If
                    If Await _intakeStore.HasFiledVatReturnAsync(tx, manilaNow.Year, manilaNow.Month, manilaQuarter, txCt).ConfigureAwait(False) Then
                        Throw New InvalidOperationException($"Cannot post supplier return into {manilaNow:yyyy-MM} because a BIR VAT return covering this period is already filed.")
                    End If

                    ' 2. Receipt & PO share locks
                    Dim gr As GoodsReceipt = Await _returnStore.GetGoodsReceiptHeaderShareAsync(tx, request.GoodsReceiptId, txCt).ConfigureAwait(False)
                    If gr Is Nothing OrElse gr.PurchaseOrderId <> request.PurchaseOrderId Then
                        Throw New InvalidOperationException($"Goods receipt #{request.GoodsReceiptId} was not found for PO #{request.PurchaseOrderId}.")
                    End If

                    Dim po As PurchaseOrder = Await _intakeStore.GetPurchaseOrderByIdAsync(request.PurchaseOrderId, tx, False, txCt).ConfigureAwait(False)
                    If po Is Nothing OrElse po.IsDeleted OrElse
                       (po.Status <> PurchaseOrderStatus.Received AndAlso po.Status <> PurchaseOrderStatus.Verified AndAlso po.Status <> PurchaseOrderStatus.Closed) Then
                        Throw New InvalidOperationException("Returns can only be posted against Received, Verified, or Closed purchase orders.")
                    End If

                    ' 3. AP lock (FOR UPDATE)
                    Dim ap As AccountsPayableEntry = Await _returnStore.GetAccountsPayableForUpdateByPoAsync(tx, po.Id, txCt).ConfigureAwait(False)

                    ' 4. Stock batches lock (FOR UPDATE, sorted) + prior returned quantities
                    Dim sortedBatchIds As List(Of Integer) = request.Lines.Select(Function(l) l.StockBatchId).Distinct().OrderBy(Function(x) x).ToList()
                    Dim batches = Await _returnStore.GetStockBatchesForUpdateAsync(tx, sortedBatchIds, txCt).ConfigureAwait(False)
                    Dim sortedGrlIds As List(Of Integer) = request.Lines.Select(Function(l) l.GoodsReceiptLineId).Distinct().OrderBy(Function(x) x).ToList()
                    Dim priorReturnedByGrl = Await _returnStore.GetPriorReturnedByReceiptLineIdsAsync(tx, sortedGrlIds, txCt).ConfigureAwait(False)

                    Dim grLineById As Dictionary(Of Integer, GoodsReceiptLine) = gr.Lines.ToDictionary(Function(l) l.Id)
                    Dim rtvLines As New List(Of VendorReturnLine)(request.Lines.Count)
                    Dim movements As New List(Of StockMovementInsertDto)(request.Lines.Count)
                    Dim batchDeductions As New List(Of (BatchId As Integer, NewQty As Integer, NewGl As Decimal, Rv As ULong))()

                    Dim totalGross As Decimal = 0D
                    Dim totalExVat As Decimal = 0D
                    Dim totalVat As Decimal = 0D
                    Dim totalInventoryGl As Decimal = 0D
                    Dim totalRoundingVariance As Decimal = 0D

                    For Each dto As PostVendorReturnLineDto In request.Lines
                        Dim grLine As GoodsReceiptLine = Nothing
                        If Not grLineById.TryGetValue(dto.GoodsReceiptLineId, grLine) Then
                            Throw New InvalidOperationException($"Goods receipt line #{dto.GoodsReceiptLineId} does not belong to receipt #{gr.Id}.")
                        End If

                        Dim batch As (Id As Integer, ProductId As Integer, QuantityRemaining As Integer, RemainingGlCost As Decimal, RowVersion As ULong) = Nothing
                        If Not batches.TryGetValue(dto.StockBatchId, batch) OrElse batch.ProductId <> grLine.ProductId Then
                            Throw New InvalidOperationException($"Stock batch #{dto.StockBatchId} does not match product '{grLine.ProductName}'.")
                        End If

                        Dim priorQty As Integer = 0
                        priorReturnedByGrl.TryGetValue(grLine.Id, priorQty)
                        Dim maxReturnable As Integer = Math.Max(0, Math.Min(grLine.QuantityReceived - priorQty, batch.QuantityRemaining))
                        If dto.QuantityReturned > maxReturnable Then
                            Throw New InvalidOperationException(
                                $"Cannot return {dto.QuantityReturned} unit(s) of '{grLine.ProductName}'. Maximum returnable is {maxReturnable}.")
                        End If

                        Dim exVatUnitCost As Decimal = PurchasePriceCalculator.ComputeBatchUnitCost(grLine.UnitCost, grLine.VatClassification, vatConfig)
                        Dim calc As VendorReturnLineCalcResult = VendorReturnCalculator.ComputeLine(
                            dto.QuantityReturned,
                            grLine.UnitCost,
                            exVatUnitCost,
                            grLine.VatClassification,
                            vatConfig.IsVatRegistered,
                            vatConfig.VatRate,
                            batch.QuantityRemaining,
                            batch.RemainingGlCost)

                        totalGross += calc.GrossLineTotal
                        totalExVat += calc.VatableSalesReversal
                        totalVat += calc.VatAmountReversal
                        totalInventoryGl += calc.GlInventoryCostReversal
                        totalRoundingVariance += calc.RoundingVariance

                        Dim newQty As Integer = batch.QuantityRemaining - dto.QuantityReturned
                        Dim newGl As Decimal = Math.Max(0D, Math.Round(batch.RemainingGlCost - calc.GlInventoryCostReversal, 2, MidpointRounding.ToEven))
                        batchDeductions.Add((batch.Id, newQty, newGl, batch.RowVersion))

                        rtvLines.Add(New VendorReturnLine() With {
                            .GoodsReceiptLineId = grLine.Id,
                            .StockBatchId = batch.Id,
                            .ProductId = grLine.ProductId,
                            .ProductName = grLine.ProductName,
                            .QuantityReturned = dto.QuantityReturned,
                            .GrossUnitCost = grLine.UnitCost,
                            .ExVatUnitCost = exVatUnitCost,
                            .VatClassification = grLine.VatClassification,
                            .GrossLineTotal = calc.GrossLineTotal,
                            .VatableSalesReversal = calc.VatableSalesReversal,
                            .VatAmountReversal = calc.VatAmountReversal,
                            .GlInventoryCostReversal = calc.GlInventoryCostReversal,
                            .CreatedBy = actor,
                            .CreatedAt = utcNow
                        })

                        movements.Add(New StockMovementInsertDto() With {
                            .ProductId = grLine.ProductId,
                            .MovementType = MovementType.VendorReturn,
                            .Quantity = -dto.QuantityReturned,
                            .OccurredAt = utcNow,
                            .SourceApp = "VISTA.Procurement",
                            .CreatedBy = actor,
                            .CreatedAt = utcNow
                        })
                    Next

                    totalGross = Math.Round(totalGross, 2, MidpointRounding.ToEven)
                    totalExVat = Math.Round(totalExVat, 2, MidpointRounding.ToEven)
                    totalVat = Math.Round(totalVat, 2, MidpointRounding.ToEven)
                    totalInventoryGl = Math.Round(totalInventoryGl, 2, MidpointRounding.ToEven)
                    totalRoundingVariance = Math.Round(totalRoundingVariance, 2, MidpointRounding.ToEven)

                    If String.Equals(mode, VendorReturnSettlementModes.ApCredit, StringComparison.Ordinal) Then
                        If ap Is Nothing Then
                            Throw New InvalidOperationException($"Accounts Payable record for PO {po.OrderNumber} was not found.")
                        End If
                        If ap.Balance < totalGross Then
                            Throw New InvalidOperationException(
                                $"AP Balance (₱{ap.Balance:N2}) is less than return credit (₱{totalGross:N2}). Select Cash Refund or Bank Refund.")
                        End If
                        Dim apAffected As Integer = Await _returnStore.ApplyApCreditAsync(
                            tx, ap.Id, totalGross, ap.RowVersion, actor, utcNow, txCt).ConfigureAwait(False)
                        If apAffected <> 1 Then
                            Throw New ConcurrencyConflictException("Pur_AccountsPayable", ap.Id.ToString())
                        End If
                    End If

                    For Each bd In batchDeductions
                        Dim batchAffected As Integer = Await _returnStore.DeductStockBatchAsync(
                            tx, bd.BatchId, bd.NewQty, bd.NewGl, bd.Rv, actor, utcNow, txCt).ConfigureAwait(False)
                        If batchAffected <> 1 Then
                            Throw New ConcurrencyConflictException("Inv_StockBatches", bd.BatchId.ToString())
                        End If
                    Next

                    Await _intakeStore.InsertStockBatchesAndMovementsAsync(
                        tx,
                        Array.Empty(Of StockBatchInsertDto)(),
                        movements,
                        txCt).ConfigureAwait(False)

                    Dim returnNumber As String = Await _intakeStore.AllocateNextSequenceAsync(tx, "RTV", manilaNow.Year, actor, utcNow, txCt).ConfigureAwait(False)

                    Dim header As New VendorReturn() With {
                        .ReturnNumber = returnNumber,
                        .GoodsReceiptId = gr.Id,
                        .PurchaseOrderId = po.Id,
                        .OrderNumber = po.OrderNumber,
                        .ReceiptNumber = gr.ReceiptNumber,
                        .VendorId = po.VendorId,
                        .VendorName = po.VendorName,
                        .ReturnDate = utcNow,
                        .Reason = reason,
                        .Notes = trimmedNotes,
                        .SettlementMode = mode,
                        .SupplierCreditMemoRef = trimmedMemoRef,
                        .TotalGrossAmount = totalGross,
                        .TotalExVatAmount = totalExVat,
                        .TotalVatAmount = totalVat,
                        .AuthorizedBy = actor,
                        .CreatedBy = actor,
                        .CreatedAt = utcNow,
                        .RowVersion = 1UL,
                        .Lines = rtvLines
                    }

                    header.Id = Await _returnStore.InsertVendorReturnWithLinesAsync(tx, header, txCt).ConfigureAwait(False)

                    Dim builder As New JournalPostingBuilder()

                    Dim debitAccount As String = If(
                        String.Equals(mode, VendorReturnSettlementModes.ApCredit, StringComparison.Ordinal),
                        GlAccountCodes.AccountsPayable,
                        If(String.Equals(mode, VendorReturnSettlementModes.CashRefund, StringComparison.Ordinal),
                           GlAccountCodes.CashOnHand,
                           GlAccountCodes.CashInBank))

                    builder.AddDebit(debitAccount, totalGross, $"Supplier return settlement ({mode}) for {returnNumber}")
                    If totalInventoryGl > 0D Then
                        builder.AddCredit(GlAccountCodes.Inventory, totalInventoryGl, $"Inventory batch deduction for {returnNumber}")
                    End If
                    If totalVat > 0D Then
                        builder.AddCredit(GlAccountCodes.InputVat, totalVat, $"Input VAT reversal for {returnNumber}")
                    End If
                    If totalRoundingVariance > 0D Then
                        builder.AddCredit(GlAccountCodes.AuditVariance, totalRoundingVariance, $"Batch GL rounding variance for {returnNumber}")
                    ElseIf totalRoundingVariance < 0D Then
                        builder.AddDebit(GlAccountCodes.AuditVariance, -totalRoundingVariance, $"Batch GL rounding variance for {returnNumber}")
                    End If

                    Dim draft = builder.Build(
                        JournalEntryType.Operational,
                        "VISTA.Procurement",
                        returnNumber,
                        periodId.Value,
                        utcNow,
                        $"Return to Supplier {returnNumber} ({po.OrderNumber} / {po.VendorName})",
                        actor)
                    Await _intakeStore.InsertJournalEntryAsync(tx, draft, txCt).ConfigureAwait(False)

                    Await _intakeStore.InsertActivityLogAsync(tx, New ActivityLogEntry() With {
                        .SourceApp = "VISTA.Procurement",
                        .UserId = SessionContext.CurrentUserId,
                        .Username = actor,
                        .UserRole = CInt(SessionContext.CurrentRole),
                        .ActionType = ActivityActionTypes.VENDOR_RETURN_POSTED,
                        .EntityType = "Pur_VendorReturns",
                        .EntityId = header.Id.ToString(),
                        .Summary = $"Posted supplier return {returnNumber} for PO {po.OrderNumber} (₱{totalGross:N2}, {mode}).",
                        .OccurredAtUtc = utcNow,
                        .IsSuccess = True
                    }, txCt).ConfigureAwait(False)

                    Return header
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function UpdateSupplierCreditMemoRefAsync(
            returnId As Integer,
            expectedRowVersion As ULong,
            creditMemoRef As String,
            notes As String,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.PUR_PO_APPROVE,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If returnId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(returnId))
            Dim trimmedRef As String = If(String.IsNullOrWhiteSpace(creditMemoRef), Nothing, creditMemoRef.Trim())
            If trimmedRef IsNot Nothing AndAlso trimmedRef.Length > 128 Then trimmedRef = trimmedRef.Substring(0, 128)
            Dim trimmedNotes As String = If(String.IsNullOrWhiteSpace(notes), Nothing, notes.Trim())

            Dim actor As String = If(String.IsNullOrWhiteSpace(SessionContext.CurrentUsername), "System", SessionContext.CurrentUsername)
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of Boolean)
                    Dim affected As Integer = Await _returnStore.UpdateSupplierCreditMemoRefAsync(
                        tx, returnId, expectedRowVersion, trimmedRef, trimmedNotes, actor, utcNow, txCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_VendorReturns", returnId.ToString())
                    End If
                    Return True
                End Function,
                ct).ConfigureAwait(False)
        End Function
    End Class
End Namespace
