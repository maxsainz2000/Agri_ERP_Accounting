Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.PointOfSale.Domain
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance

Namespace Calculators
    ''' <summary>
    ''' Pure Decimal VAT, proportional cart discount, return, and COGS restock math (MidpointRounding.ToEven).
    ''' </summary>
    Public NotInheritable Class PosVatAndDiscountCalculator
        Private Sub New()
        End Sub

        Public Shared Function ComputeCheckoutLines(
            lines As IReadOnlyList(Of CheckoutCalculationInput),
            cartDiscountAmount As Decimal,
            vatConfig As VatConfiguration) As CheckoutCalculationResult

            If lines Is Nothing OrElse lines.Count = 0 Then
                Throw New ArgumentException("At least one checkout line is required.", NameOf(lines))
            End If
            If vatConfig Is Nothing Then
                Throw New ArgumentNullException(NameOf(vatConfig))
            End If
            If cartDiscountAmount < 0D Then
                Throw New ArgumentException("Cart discount cannot be negative.", NameOf(cartDiscountAmount))
            End If
            If Math.Round(cartDiscountAmount, 2, MidpointRounding.ToEven) <> cartDiscountAmount Then
                Throw New ArgumentException("Cart discount cannot exceed 2 decimal places.", NameOf(cartDiscountAmount))
            End If

            Dim n As Integer = lines.Count
            Dim grossAmounts(n - 1) As Decimal
            Dim subTotal As Decimal = 0D

            For i As Integer = 0 To n - 1
                Dim line As CheckoutCalculationInput = lines(i)
                If line Is Nothing Then
                    Throw New ArgumentException("Checkout line cannot be null.", NameOf(lines))
                End If
                If line.Quantity <= 0 Then
                    Throw New ArgumentException($"Quantity must be greater than zero for product #{line.ProductId}.", NameOf(lines))
                End If
                If line.UnitPrice < 0D Then
                    Throw New ArgumentException($"UnitPrice cannot be negative for product #{line.ProductId}.", NameOf(lines))
                End If

                Dim lineGross As Decimal = Math.Round(CDec(line.Quantity) * line.UnitPrice, 2, MidpointRounding.ToEven)
                grossAmounts(i) = lineGross
                subTotal += lineGross
            Next

            If cartDiscountAmount > subTotal Then
                Throw New ArgumentException("Cart discount cannot exceed transaction subtotal.", NameOf(cartDiscountAmount))
            End If

            Dim allocated(n - 1) As Decimal
            If cartDiscountAmount = 0D OrElse subTotal = 0D Then
                For i As Integer = 0 To n - 1
                    allocated(i) = 0D
                Next
            ElseIf n = 1 Then
                allocated(0) = cartDiscountAmount
            Else
                Dim allocatedSoFar As Decimal = 0D
                For i As Integer = 0 To n - 2
                    Dim rawShare As Decimal = Math.Round((cartDiscountAmount * grossAmounts(i)) / subTotal, 2, MidpointRounding.ToEven)
                    Dim clamped As Decimal = Math.Min(grossAmounts(i), rawShare)
                    allocated(i) = clamped
                    allocatedSoFar += clamped
                Next

                Dim lastRemaining As Decimal = cartDiscountAmount - allocatedSoFar
                If lastRemaining < 0D Then
                    allocated(n - 1) = 0D
                    Dim excess As Decimal = -lastRemaining
                    For j As Integer = n - 2 To 0 Step -1
                        If excess <= 0D Then Exit For
                        If allocated(j) > 0D Then
                            Dim takeBack As Decimal = Math.Min(allocated(j), excess)
                            allocated(j) -= takeBack
                            excess -= takeBack
                        End If
                    Next
                ElseIf lastRemaining <= grossAmounts(n - 1) Then
                    allocated(n - 1) = lastRemaining
                Else
                    allocated(n - 1) = grossAmounts(n - 1)
                    Dim residual As Decimal = lastRemaining - grossAmounts(n - 1)
                    For j As Integer = n - 2 To 0 Step -1
                        If residual <= 0D Then Exit For
                        Dim room As Decimal = grossAmounts(j) - allocated(j)
                        If room > 0D Then
                            Dim add As Decimal = Math.Min(room, residual)
                            allocated(j) += add
                            residual -= add
                        End If
                    Next
                End If
            End If

            Dim resultLines As New List(Of CheckoutVatLineResult)(n)
            Dim totalVatable As Decimal = 0D
            Dim totalExempt As Decimal = 0D
            Dim totalZeroRated As Decimal = 0D
            Dim totalVat As Decimal = 0D

            For i As Integer = 0 To n - 1
                Dim src As CheckoutCalculationInput = lines(i)
                Dim lineGross As Decimal = grossAmounts(i)
                Dim lineDisc As Decimal = allocated(i)
                Dim lineNet As Decimal = lineGross - lineDisc

                Dim effectiveTreatment As VatTreatment
                Dim vatableAmt As Decimal = 0D
                Dim exemptAmt As Decimal = 0D
                Dim zeroRatedAmt As Decimal = 0D
                Dim outputVatAmt As Decimal = 0D

                If Not vatConfig.IsVatRegistered Then
                    effectiveTreatment = VatTreatment.Exempt
                    exemptAmt = lineNet
                Else
                    effectiveTreatment = src.Treatment
                    Select Case src.Treatment
                        Case VatTreatment.Vatable
                            Dim decomp As VatDecomposition = VatCalculator.ExtractVatInclusive(lineNet, vatConfig.VatRate)
                            vatableAmt = decomp.NetExVat
                            outputVatAmt = decomp.VatAmount
                        Case VatTreatment.ZeroRated
                            zeroRatedAmt = lineNet
                        Case Else
                            effectiveTreatment = VatTreatment.Exempt
                            exemptAmt = lineNet
                    End Select
                End If

                totalVatable += vatableAmt
                totalExempt += exemptAmt
                totalZeroRated += zeroRatedAmt
                totalVat += outputVatAmt

                resultLines.Add(New CheckoutVatLineResult() With {
                    .ProductId = src.ProductId,
                    .Quantity = src.Quantity,
                    .UnitPrice = src.UnitPrice,
                    .GrossAmount = lineGross,
                    .AllocatedDiscount = lineDisc,
                    .NetAmount = lineNet,
                    .EffectiveTreatment = effectiveTreatment,
                    .VatableAmount = vatableAmt,
                    .VatExemptAmount = exemptAmt,
                    .ZeroRatedAmount = zeroRatedAmt,
                    .OutputVat = outputVatAmt
                })
            Next

            Return New CheckoutCalculationResult() With {
                .SubTotal = subTotal,
                .DiscountAmount = cartDiscountAmount,
                .GrandTotal = subTotal - cartDiscountAmount,
                .VatableSales = totalVatable,
                .VatExemptSales = totalExempt,
                .ZeroRatedSales = totalZeroRated,
                .VatAmount = totalVat,
                .Lines = resultLines
            }
        End Function

        Public Shared Function ComputeReturnAmounts(
            origLine As SalesTransactionLine,
            origIsVatRegistered As Boolean,
            origVatRate As Decimal,
            qtyReturned As Integer,
            priorTotals As PriorReturnAndReversalTotals) As ReturnMathResult

            If origLine Is Nothing Then Throw New ArgumentNullException(NameOf(origLine))
            If priorTotals Is Nothing Then Throw New ArgumentNullException(NameOf(priorTotals))
            If qtyReturned <= 0 Then
                Throw New ArgumentException("Quantity returned must be greater than zero.", NameOf(qtyReturned))
            End If

            Dim remainingReturnable As Integer = origLine.Quantity - priorTotals.PriorReturnedQty
            If qtyReturned > remainingReturnable Then
                Throw New ArgumentException($"Return quantity ({qtyReturned}) exceeds remaining returnable quantity ({remainingReturnable}).", NameOf(qtyReturned))
            End If

            Dim origGross As Decimal = Math.Round(CDec(origLine.Quantity) * origLine.UnitPrice, 2, MidpointRounding.ToEven)
            Dim remRefund As Decimal = origLine.LineTotal - priorTotals.PriorRefundedNet
            Dim remGross As Decimal = origGross - priorTotals.PriorRevGross
            Dim remDiscount As Decimal = origLine.DiscountAmount - priorTotals.PriorRevDiscount
            Dim remVatable As Decimal = origLine.VatableAmount - priorTotals.PriorRevVatable
            Dim remExempt As Decimal = origLine.VatExemptAmount - priorTotals.PriorRevExempt
            Dim remZeroRated As Decimal = origLine.ZeroRatedAmount - priorTotals.PriorRevZeroRated
            Dim remOutputVat As Decimal = origLine.OutputVat - priorTotals.PriorRevOutputVat

            If qtyReturned = remainingReturnable Then
                Return New ReturnMathResult() With {
                    .RefundNet = remRefund,
                    .GrossReversal = remGross,
                    .DiscountReversal = remDiscount,
                    .VatableReversal = remVatable,
                    .ExemptReversal = remExempt,
                    .ZeroRatedReversal = remZeroRated,
                    .OutputVatReversal = remOutputVat
                }
            End If

            Dim rawRefund As Decimal = Math.Round((origLine.LineTotal * CDec(qtyReturned)) / CDec(origLine.Quantity), 2, MidpointRounding.ToEven)
            Dim refundNet As Decimal = Math.Min(remRefund, rawRefund)
            Dim rawGross As Decimal = Math.Round(CDec(qtyReturned) * origLine.UnitPrice, 2, MidpointRounding.ToEven)
            Dim grossRev As Decimal = Math.Min(remGross, rawGross)
            Dim rawDiscountRev As Decimal = grossRev - refundNet
            Dim maxDiscountRev As Decimal = Math.Max(0D, Math.Min(remDiscount, grossRev))
            Dim discountRev As Decimal = Math.Max(0D, Math.Min(maxDiscountRev, rawDiscountRev))
            refundNet = Math.Max(0D, Math.Min(remRefund, grossRev - discountRev))
            discountRev = grossRev - refundNet

            Dim vatableRev As Decimal = 0D
            Dim exemptRev As Decimal = 0D
            Dim zeroRatedRev As Decimal = 0D
            Dim outputVatRev As Decimal = 0D

            If origIsVatRegistered AndAlso origLine.Treatment = VatTreatment.Vatable Then
                Dim decomp As VatDecomposition = VatCalculator.ExtractVatInclusive(refundNet, origVatRate)
                vatableRev = Math.Min(remVatable, decomp.NetExVat)
                outputVatRev = refundNet - vatableRev
                If outputVatRev > remOutputVat Then
                    outputVatRev = remOutputVat
                    vatableRev = refundNet - outputVatRev
                End If
            ElseIf origIsVatRegistered AndAlso origLine.Treatment = VatTreatment.ZeroRated Then
                zeroRatedRev = Math.Min(remZeroRated, refundNet)
            Else
                exemptRev = Math.Min(remExempt, refundNet)
            End If

            Return New ReturnMathResult() With {
                .RefundNet = refundNet,
                .GrossReversal = grossRev,
                .DiscountReversal = discountRev,
                .VatableReversal = vatableRev,
                .ExemptReversal = exemptRev,
                .ZeroRatedReversal = zeroRatedRev,
                .OutputVatReversal = outputVatRev
            }
        End Function

        Public Shared Function BuildRestockPlan(
            saleCogsRows As IReadOnlyList(Of SaleCogsRecord),
            priorRestockedQty As Integer,
            qtyToRestock As Integer,
            Optional priorGlCostRestored As Decimal = 0D) As IReadOnlyList(Of RestockPlanSlice)

            If saleCogsRows Is Nothing Then Throw New ArgumentNullException(NameOf(saleCogsRows))
            If priorRestockedQty < 0 Then
                Throw New ArgumentException("Prior restocked quantity cannot be negative.", NameOf(priorRestockedQty))
            End If
            If qtyToRestock <= 0 Then
                Throw New ArgumentException("Quantity to restock must be greater than zero.", NameOf(qtyToRestock))
            End If

            Dim totalDeductedQty As Integer = saleCogsRows.Where(Function(r) r.QuantityDeducted > 0).Sum(Function(r) r.QuantityDeducted)
            Dim totalOrigGlCost As Decimal = saleCogsRows.Sum(Function(r) If(r.GlCostDeducted > 0D, r.GlCostDeducted, Math.Round(r.Cogs, 2, MidpointRounding.ToEven)))
            Dim remainingGlCap As Decimal = Math.Max(0D, totalOrigGlCost - Math.Max(0D, priorGlCostRestored))

            Dim skipRemaining As Integer = priorRestockedQty
            Dim needRemaining As Integer = qtyToRestock
            Dim plan As New List(Of RestockPlanSlice)()

            For Each row As SaleCogsRecord In saleCogsRows.OrderBy(Function(r) r.Id)
                If needRemaining <= 0 Then Exit For
                If row.QuantityDeducted <= 0 Then Continue For

                If skipRemaining >= row.QuantityDeducted Then
                    skipRemaining -= row.QuantityDeducted
                    Continue For
                End If

                Dim availableInRow As Integer = row.QuantityDeducted - skipRemaining
                skipRemaining = 0

                Dim takeQty As Integer = Math.Min(availableInRow, needRemaining)
                needRemaining -= takeQty

                Dim rowGlCost As Decimal = If(row.GlCostDeducted > 0D, row.GlCostDeducted, Math.Round(row.Cogs, 2, MidpointRounding.ToEven))
                Dim sliceGl As Decimal
                If needRemaining = 0 AndAlso (priorRestockedQty + qtyToRestock) = totalDeductedQty Then
                    sliceGl = remainingGlCap
                ElseIf takeQty = row.QuantityDeducted Then
                    sliceGl = Math.Min(remainingGlCap, rowGlCost)
                Else
                    Dim proRataGl As Decimal = Math.Round((rowGlCost * CDec(takeQty)) / CDec(row.QuantityDeducted), 2, MidpointRounding.ToEven)
                    sliceGl = Math.Min(remainingGlCap, proRataGl)
                End If
                remainingGlCap = Math.Max(0D, remainingGlCap - sliceGl)

                plan.Add(New RestockPlanSlice() With {
                    .BatchId = row.BatchId,
                    .QuantityToRestore = takeQty,
                    .UnitCost = row.UnitCost,
                    .CogsToRestore = Math.Round(CDec(takeQty) * row.UnitCost, 4, MidpointRounding.ToEven),
                    .GlCostToRestore = sliceGl
                })
            Next

            If needRemaining > 0 Then
                Throw New InvalidOperationException($"Insufficient Inv_SaleCogs capacity to restock {qtyToRestock} unit(s); {needRemaining} unit(s) unaccounted for.")
            End If

            Return plan
        End Function
    End Class
End Namespace
