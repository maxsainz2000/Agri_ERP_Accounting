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
    Public NotInheritable Class GoodsReceivingService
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

        Public Function GetVatConfigurationAsync(Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot)
            ProcurementAccessGuard.AssertCanView()
            Return _intakeStore.GetVatConfigurationAsync(Nothing, ct)
        End Function

        Public Function GetPriceChangeAlertsAsync(
            Optional unacknowledgedOnly As Boolean = True,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PriceChangeAlert))

            ProcurementAccessGuard.AssertCanView()
            Return _intakeStore.GetPriceChangeAlertsAsync(unacknowledgedOnly, ct)
        End Function

        Public Function AcknowledgePriceAlertAsync(alertId As Integer, Optional ct As CancellationToken = Nothing) As Task
            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_PO_APPROVE, UserRole.Manager, UserRole.SuperAdmin)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task
                    Dim rows As Integer = Await _intakeStore.AcknowledgePriceAlertAsync(
                        tx,
                        alertId,
                        SessionContext.CurrentUsername,
                        ManilaBusinessClock.UtcNow(),
                        txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New InvalidOperationException($"Price change alert {alertId} was not found or is already acknowledged.")
                    End If
                End Function,
                ct)
        End Function

        Public Function ReceiveGoodsAsync(
            poId As Integer,
            expectedPoRowVersion As ULong,
            lines As IReadOnlyList(Of ReceiveGoodsLineDto),
            Optional notes As String = Nothing,
            Optional ct As CancellationToken = Nothing,
            Optional supplierInvoiceNumber As String = Nothing,
            Optional supplierDeliveryReceiptNumber As String = Nothing) As Task(Of GoodsReceipt)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.PUR_GOODS_RECEIVE,
                UserRole.ProcurementClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            Dim inputByLineId As Dictionary(Of Integer, ReceiveGoodsLineDto) = ValidateReceiveInput(lines)
            Dim trimmedNotes As String = If(String.IsNullOrWhiteSpace(notes), Nothing, notes.Trim())
            Dim trimmedSupInv As String = ClampOptionalRef(supplierInvoiceNumber, 128)
            Dim trimmedSupDr As String = ClampOptionalRef(supplierDeliveryReceiptNumber, 128)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of GoodsReceipt)
                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim manilaNow As DateTime = ManilaBusinessClock.ToManila(utcNow)
                    Dim manilaQuarter As Integer = ((manilaNow.Month - 1) \ 3) + 1
                    Dim username As String = SessionContext.CurrentUsername

                    Dim vatConfig As VatConfigSnapshot = Await _intakeStore.GetVatConfigurationAsync(tx, txCt).ConfigureAwait(False)

                    Dim periodId As Integer? = Await _intakeStore.GetOpenManilaPeriodIdAsync(tx, utcNow, txCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException($"Financial period for {manilaNow:yyyy-MM} (Asia/Manila) is missing or closed.")
                    End If

                    If Await _intakeStore.HasFiledVatReturnAsync(tx, manilaNow.Year, manilaNow.Month, manilaQuarter, txCt).ConfigureAwait(False) Then
                        Throw New InvalidOperationException($"Cannot receive goods into {manilaNow:yyyy-MM} because a BIR VAT return covering this period is already filed.")
                    End If

                    Dim po As PurchaseOrder = Await _intakeStore.GetPurchaseOrderByIdAsync(poId, tx, True, txCt).ConfigureAwait(False)
                    If po Is Nothing Then
                        Throw New InvalidOperationException($"Purchase order {poId} was not found.")
                    End If
                    If po.RowVersion <> expectedPoRowVersion Then
                        Throw New ConcurrencyConflictException("Pur_PurchaseOrders", poId.ToString())
                    End If
                    If po.IsDeleted OrElse po.Status <> PurchaseOrderStatus.Submitted Then
                        Throw New InvalidOperationException("Only non-deleted Submitted purchase orders can be received.")
                    End If

                    Dim vendor As Vendor = Await _catalogStore.GetVendorByIdAsync(po.VendorId, tx, RowLockMode.Share, txCt).ConfigureAwait(False)
                    Dim paymentTermsDays As Integer = If(vendor IsNot Nothing AndAlso vendor.PaymentTermsDays >= 0, vendor.PaymentTermsDays, 30)

                    If po.Lines.Count <> inputByLineId.Count Then
                        Throw New InvalidOperationException("Goods receipt lines must match persisted purchase order lines 1-to-1.")
                    End If

                    Dim receivedProductIds As New List(Of Integer)()
                    For Each poLine As PurchaseOrderLine In po.Lines
                        Dim dto As ReceiveGoodsLineDto = Nothing
                        If Not inputByLineId.TryGetValue(poLine.Id, dto) Then
                            Throw New InvalidOperationException($"Missing goods receipt entry for purchase order line {poLine.Id}.")
                        End If
                        If dto.QuantityReceived <> poLine.QuantityOrdered AndAlso String.IsNullOrWhiteSpace(dto.DiscrepancyNotes) Then
                            Throw New InvalidOperationException($"Discrepancy notes are required for '{poLine.ProductName}' when received quantity differs from ordered quantity.")
                        End If
                        If dto.QuantityReceived > 0 Then
                            receivedProductIds.Add(poLine.ProductId)
                        End If
                    Next

                    Dim sortedProductIds As List(Of Integer) = receivedProductIds.Distinct().OrderBy(Function(x) x).ToList()
                    Dim products As IReadOnlyDictionary(Of Integer, ProductLookupDto) =
                        Await _catalogStore.GetActiveProductsByIdsAsync(tx, sortedProductIds, RowLockMode.ForUpdate, txCt).ConfigureAwait(False)
                    If products.Count <> sortedProductIds.Count Then
                        Throw New InvalidOperationException("One or more received products are inactive or archived.")
                    End If

                    For Each poLine As PurchaseOrderLine In po.Lines
                        Dim dto As ReceiveGoodsLineDto = inputByLineId(poLine.Id)
                        If dto.QuantityReceived > 0 Then
                            Dim prod As ProductLookupDto = products(poLine.ProductId)
                            If prod.HasExpiry AndAlso Not dto.ExpiryDate.HasValue Then
                                Throw New InvalidOperationException($"Expiry date is required for perishable product '{prod.Name}'.")
                            End If
                        End If
                    Next

                    Dim receiptNumber As String = Await _intakeStore.AllocateNextSequenceAsync(tx, "GR", manilaNow.Year, username, utcNow, txCt).ConfigureAwait(False)

                    Dim receiptLines As New List(Of GoodsReceiptLine)(po.Lines.Count)
                    Dim totalGross As Decimal = 0D
                    Dim linePairs As New List(Of (PoLine As PurchaseOrderLine, GrLine As GoodsReceiptLine))()

                    For Each poLine As PurchaseOrderLine In po.Lines
                        Dim dto As ReceiveGoodsLineDto = inputByLineId(poLine.Id)
                        Dim roundedCost As Decimal = Math.Round(dto.UnitCost, 4, MidpointRounding.ToEven)
                        Dim effectiveVat As VatTreatment = If(vatConfig.IsVatRegistered, dto.VatClassification, VatTreatment.Exempt)
                        Dim grossLineTotal As Decimal = Math.Round(CDec(dto.QuantityReceived) * roundedCost, 2, MidpointRounding.ToEven)
                        Dim vatableSales As Decimal = 0.0000D
                        Dim vatAmount As Decimal = 0.0000D

                        If dto.QuantityReceived > 0 AndAlso vatConfig.IsVatRegistered AndAlso effectiveVat = VatTreatment.Vatable Then
                            Dim decomp As VatDecomposition = VatCalculator.ExtractVatInclusive(grossLineTotal, vatConfig.VatRate)
                            vatableSales = decomp.NetExVat
                            vatAmount = decomp.VatAmount
                        End If

                        totalGross += grossLineTotal
                        Dim hasDisc As Boolean = (dto.QuantityReceived <> poLine.QuantityOrdered)
                        Dim normalizedExpiry As DateTime? = If(dto.QuantityReceived > 0,
                            ProcurementDateNormalization.NormalizeNullableCalendarDateToManilaMidnightUtc(dto.ExpiryDate),
                            Nothing)

                        Dim grLine As New GoodsReceiptLine() With {
                            .ProductId = poLine.ProductId,
                            .ProductName = poLine.ProductName,
                            .QuantityOrdered = poLine.QuantityOrdered,
                            .QuantityReceived = dto.QuantityReceived,
                            .UnitCost = roundedCost,
                            .ExpiryDate = normalizedExpiry,
                            .SupplierLotNumber = ClampOptionalRef(dto.SupplierLotNumber, 64),
                            .HasDiscrepancy = hasDisc,
                            .DiscrepancyNotes = If(String.IsNullOrWhiteSpace(dto.DiscrepancyNotes), Nothing, dto.DiscrepancyNotes.Trim()),
                            .VatClassification = effectiveVat,
                            .VatableSales = vatableSales,
                            .VatAmount = vatAmount,
                            .CreatedBy = username,
                            .CreatedAt = utcNow
                        }
                        receiptLines.Add(grLine)
                        linePairs.Add((poLine, grLine))
                    Next

                    Dim receipt As New GoodsReceipt() With {
                        .PurchaseOrderId = poId,
                        .ReceiptNumber = receiptNumber,
                        .ReceivedDate = utcNow,
                        .ReceivedBy = username,
                        .SupplierInvoiceNumber = trimmedSupInv,
                        .SupplierDeliveryReceiptNumber = trimmedSupDr,
                        .Notes = trimmedNotes,
                        .CreatedBy = username,
                        .CreatedAt = utcNow,
                        .Lines = receiptLines
                    }

                    receipt.Id = Await _intakeStore.InsertGoodsReceiptWithLinesAsync(tx, receipt, txCt).ConfigureAwait(False)
                    For Each grLine As GoodsReceiptLine In receipt.Lines
                        grLine.GoodsReceiptId = receipt.Id
                    Next

                    Dim batches As New List(Of StockBatchInsertDto)()
                    Dim movements As New List(Of StockMovementInsertDto)()
                    Dim alerts As New List(Of PriceChangeAlert)()
                    Dim catalogUpserts As New List(Of CatalogIntakeUpsertItem)()
                    Dim totalInventoryGlCost As Decimal = 0D
                    Dim totalInputVatGl As Decimal = 0D

                    For Each pair In linePairs.Where(Function(p) p.GrLine.QuantityReceived > 0).OrderBy(Function(p) p.GrLine.ProductId)
                        Dim poLine As PurchaseOrderLine = pair.PoLine
                        Dim grLine As GoodsReceiptLine = pair.GrLine
                        Dim prod As ProductLookupDto = products(grLine.ProductId)

                        Dim grossLineTotal As Decimal = Math.Round(CDec(grLine.QuantityReceived) * grLine.UnitCost, 2, MidpointRounding.ToEven)
                        Dim batchGlCost As Decimal = If(
                            vatConfig.IsVatRegistered AndAlso grLine.VatClassification = VatTreatment.Vatable,
                            Math.Round(grLine.VatableSales, 2, MidpointRounding.ToEven),
                            grossLineTotal)
                        Dim lineVatGl As Decimal = Math.Round(grLine.VatAmount, 2, MidpointRounding.ToEven)
                        totalInventoryGlCost += batchGlCost
                        totalInputVatGl += lineVatGl

                        Dim batchUnitCost As Decimal = PurchasePriceCalculator.ComputeBatchUnitCost(grLine.UnitCost, grLine.VatClassification, vatConfig)
                        batches.Add(New StockBatchInsertDto() With {
                            .ProductId = prod.Id,
                            .QuantityReceived = grLine.QuantityReceived,
                            .QuantityRemaining = grLine.QuantityReceived,
                            .UnitCost = batchUnitCost,
                            .InitialGlCost = batchGlCost,
                            .RemainingGlCost = batchGlCost,
                            .ReceiptDate = utcNow,
                            .ExpiryDate = grLine.ExpiryDate,
                            .SupplierLotNumber = grLine.SupplierLotNumber,
                            .SourcePurchaseOrderId = poId,
                            .SourceApp = "VISTA.Procurement",
                            .CreatedBy = username,
                            .CreatedAt = utcNow
                        })
                        movements.Add(New StockMovementInsertDto() With {
                            .ProductId = prod.Id,
                            .MovementType = MovementType.Receipt,
                            .Quantity = grLine.QuantityReceived,
                            .OccurredAt = utcNow,
                            .SourceApp = "VISTA.Procurement",
                            .CreatedBy = username,
                            .CreatedAt = utcNow
                        })

                        Dim pricing As IntakePricingDecision = PurchasePriceCalculator.EvaluateRetailAutoMarkup(
                            prod.RetailPrice, batchUnitCost, prod.DefaultVatTreatment, vatConfig)
                        If pricing.ShouldUpdateRetailPrice Then
                            Dim prodRows As Integer = Await _intakeStore.UpdateProductRetailPriceAsync(
                                tx, prod.Id, pricing.NewRetailPrice, prod.RowVersion, username, utcNow, txCt).ConfigureAwait(False)
                            If prodRows <> 1 Then
                                Throw New ConcurrencyConflictException("Inv_Products", prod.Id.ToString())
                            End If
                            Await _intakeStore.InsertProductPriceHistoryAsync(tx, New ProductPriceHistoryInsertDto() With {
                                .ProductId = prod.Id,
                                .OldPrice = pricing.OldRetailPrice,
                                .NewPrice = pricing.NewRetailPrice,
                                .ChangedAt = utcNow,
                                .ChangedBy = username,
                                .AuthorizedBy = Nothing,
                                .Reason = $"Auto-markup on {receiptNumber}"
                            }, txCt).ConfigureAwait(False)
                        End If

                        Dim priorCatalog As VendorProduct = Await _catalogStore.GetActiveCatalogEntryAsync(
                            tx, po.VendorId, prod.Id, RowLockMode.Share, txCt).ConfigureAwait(False)
                        Dim costBaseline As Decimal = If(priorCatalog IsNot Nothing AndAlso priorCatalog.LastUnitCost > 0D, priorCatalog.LastUnitCost, poLine.UnitCost)
                        If costBaseline > 0D AndAlso grLine.UnitCost <> costBaseline Then
                            Dim pct As Decimal = Math.Round(Math.Abs((grLine.UnitCost - costBaseline) / costBaseline) * 100D, 4, MidpointRounding.ToEven)
                            alerts.Add(New PriceChangeAlert() With {
                                .ProductId = prod.Id,
                                .ProductName = prod.Name,
                                .VendorId = po.VendorId,
                                .VendorName = po.VendorName,
                                .PreviousUnitCost = costBaseline,
                                .NewUnitCost = grLine.UnitCost,
                                .ChangePercent = pct,
                                .ChangeDirection = If(grLine.UnitCost > costBaseline, "Increase", "Decrease"),
                                .GoodsReceiptId = receipt.Id,
                                .IsAcknowledged = False,
                                .CreatedBy = username,
                                .CreatedAt = utcNow
                            })
                        End If

                        catalogUpserts.Add(New CatalogIntakeUpsertItem() With {
                            .ProductId = prod.Id,
                            .ProductName = prod.Name,
                            .LastUnitCost = grLine.UnitCost
                        })
                    Next

                    Await _intakeStore.InsertStockBatchesAndMovementsAsync(tx, batches, movements, txCt).ConfigureAwait(False)
                    If alerts.Count > 0 Then
                        Await _intakeStore.InsertPriceChangeAlertsAsync(tx, alerts, txCt).ConfigureAwait(False)
                    End If
                    Await _catalogStore.UpsertActiveCatalogCostsAsync(tx, po.VendorId, catalogUpserts, username, utcNow, txCt).ConfigureAwait(False)

                    Dim roundedTotalGross As Decimal = Math.Round(totalGross, 2, MidpointRounding.ToEven)
                    Dim apInvoiceNo As String = If(Not String.IsNullOrWhiteSpace(trimmedSupInv), trimmedSupInv, receiptNumber)
                    Await _intakeStore.InsertAccountsPayableAsync(tx, New AccountsPayableEntry() With {
                        .PurchaseOrderId = poId,
                        .VendorId = po.VendorId,
                        .InvoiceNumber = apInvoiceNo,
                        .InvoiceDate = utcNow,
                        .DueDate = utcNow.AddDays(paymentTermsDays),
                        .TotalAmount = roundedTotalGross,
                        .AmountPaid = 0.0000D,
                        .Balance = roundedTotalGross,
                        .IsPaid = False,
                        .Notes = trimmedNotes,
                        .CreatedBy = username,
                        .CreatedAt = utcNow,
                        .RowVersion = 1UL
                    }, txCt).ConfigureAwait(False)

                    Dim poRows As Integer = Await _intakeStore.TransitionPurchaseOrderStatusAsync(
                        tx, poId, PurchaseOrderStatus.Submitted, PurchaseOrderStatus.Received, expectedPoRowVersion, username, utcNow, txCt).ConfigureAwait(False)
                    If poRows <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_PurchaseOrders", poId.ToString())
                    End If

                    Dim glBuilder As New JournalPostingBuilder()
                    glBuilder.AddDebit(GlAccountCodes.Inventory, totalInventoryGlCost, $"Goods receipt {receiptNumber}")
                    If totalInputVatGl > 0D Then
                        glBuilder.AddDebit(GlAccountCodes.InputVat, totalInputVatGl, $"Input VAT {receiptNumber}")
                    End If
                    glBuilder.AddCredit(GlAccountCodes.AccountsPayable, roundedTotalGross, $"AP {po.VendorName} ({receiptNumber})")
                    Dim glDraft As JournalPostingDraft = glBuilder.Build(
                        JournalEntryType.Operational,
                        "VISTA.Procurement",
                        receiptNumber,
                        periodId.Value,
                        utcNow,
                        $"Goods receipt {receiptNumber} for {po.OrderNumber}",
                        username)
                    Await _intakeStore.InsertJournalEntryAsync(tx, glDraft, txCt).ConfigureAwait(False)

                    Await _intakeStore.InsertActivityLogAsync(
                        tx,
                        New ActivityLogEntry() With {
                            .SourceApp = "VISTA.Procurement",
                            .UserId = SessionContext.CurrentUserId,
                            .Username = username,
                            .UserRole = CInt(SessionContext.CurrentRole),
                            .ActionType = ActivityActionTypes.PO_RECEIVED,
                            .EntityType = "Pur_GoodsReceipts",
                            .EntityId = receipt.Id.ToString(),
                            .Summary = $"Received {receiptNumber} for {po.OrderNumber} (Gross: ₱{roundedTotalGross:N2}).",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = True
                        },
                        txCt).ConfigureAwait(False)

                    Return receipt
                End Function,
                ct)
        End Function

        Private Shared Function ClampOptionalRef(value As String, maxLen As Integer) As String
            If String.IsNullOrWhiteSpace(value) Then Return Nothing
            Dim trimmed As String = value.Trim()
            Return If(trimmed.Length > maxLen, trimmed.Substring(0, maxLen), trimmed)
        End Function

        Private Shared Function ValidateReceiveInput(lines As IReadOnlyList(Of ReceiveGoodsLineDto)) As Dictionary(Of Integer, ReceiveGoodsLineDto)
            If lines Is Nothing OrElse lines.Count = 0 Then
                Throw New ArgumentException("At least one goods receipt line is required.", NameOf(lines))
            End If

            Dim map As New Dictionary(Of Integer, ReceiveGoodsLineDto)(lines.Count)
            Dim hasPositiveQty As Boolean = False

            For Each line As ReceiveGoodsLineDto In lines
                If line Is Nothing Then
                    Throw New ArgumentException("Goods receipt line cannot be null.", NameOf(lines))
                End If
                If line.PurchaseOrderLineId <= 0 Then
                    Throw New ArgumentException("PurchaseOrderLineId must be positive.")
                End If
                If Not map.TryAdd(line.PurchaseOrderLineId, line) Then
                    Throw New ArgumentException($"Duplicate PurchaseOrderLineId {line.PurchaseOrderLineId}.")
                End If
                If line.QuantityReceived < 0 Then
                    Throw New ArgumentOutOfRangeException(NameOf(lines), "Received quantity cannot be negative.")
                End If
                If line.UnitCost < 0.01D Then
                    Throw New ArgumentOutOfRangeException(NameOf(lines), "Received unit cost must be at least 0.01.")
                End If
                If line.QuantityReceived > 0 Then
                    hasPositiveQty = True
                End If
            Next

            If Not hasPositiveQty Then
                Throw New InvalidOperationException("At least one line must have a positive received quantity.")
            End If

            Return map
        End Function
    End Class
End Namespace
