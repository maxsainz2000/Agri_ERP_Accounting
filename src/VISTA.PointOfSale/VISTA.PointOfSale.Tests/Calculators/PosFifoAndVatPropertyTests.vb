Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.PointOfSale.Calculators
Imports VISTA.PointOfSale.Domain
Imports VISTA.Shared.Enums
Imports Xunit

Namespace Calculators
    Public Class PosFifoAndVatPropertyTests
        Private Const Seed As Integer = 20261217

        <Fact>
        Public Sub ComputeCheckoutLines_RoundingOvershoot_NeverProducesNegativeAllocatedDiscount()
            Dim lines As New List(Of CheckoutCalculationInput) From {
                New CheckoutCalculationInput() With {.ProductId = 1, .Quantity = 1, .UnitPrice = 1.00D, .Treatment = VatTreatment.Vatable},
                New CheckoutCalculationInput() With {.ProductId = 2, .Quantity = 1, .UnitPrice = 1.00D, .Treatment = VatTreatment.Vatable},
                New CheckoutCalculationInput() With {.ProductId = 3, .Quantity = 1, .UnitPrice = 1.00D, .Treatment = VatTreatment.Vatable},
                New CheckoutCalculationInput() With {.ProductId = 4, .Quantity = 1, .UnitPrice = 1.00D, .Treatment = VatTreatment.Vatable},
                New CheckoutCalculationInput() With {.ProductId = 5, .Quantity = 1, .UnitPrice = 0.01D, .Treatment = VatTreatment.Vatable}
            }
            Dim vatCfg As New VatConfiguration() With {.IsVatRegistered = True, .VatRate = 0.12D}

            Dim res = PosVatAndDiscountCalculator.ComputeCheckoutLines(lines, 0.03D, vatCfg)

            Assert.Equal(0.03D, res.Lines.Sum(Function(l) l.AllocatedDiscount))
            For Each line In res.Lines
                Assert.True(line.AllocatedDiscount >= 0D, $"Negative AllocatedDiscount {line.AllocatedDiscount} on ProductId={line.ProductId}")
                Assert.True(line.AllocatedDiscount <= line.GrossAmount, $"AllocatedDiscount {line.AllocatedDiscount} > GrossAmount {line.GrossAmount}")
            Next
        End Sub

        <Fact>
        Public Sub ComputeReturnAmounts_SequentialPartialReturns_NeverDrivesDiscountReversalNegative()
            Dim origLine As New SalesTransactionLine() With {
                .Id = 1,
                .TransactionId = 1,
                .ProductId = 10,
                .Quantity = 5,
                .UnitPrice = 10.00D,
                .DiscountAmount = 0.03D,
                .LineTotal = 49.97D,
                .Treatment = VatTreatment.Vatable,
                .VatableAmount = 44.62D,
                .OutputVat = 5.35D
            }
            Dim prior As New PriorReturnAndReversalTotals()

            For stepIdx As Integer = 1 To 5
                Dim ret = PosVatAndDiscountCalculator.ComputeReturnAmounts(origLine, True, 0.12D, 1, prior)
                Assert.True(ret.DiscountReversal >= 0D, $"Step {stepIdx}: negative DiscountReversal={ret.DiscountReversal}")
                Assert.True(ret.RefundNet >= 0D, $"Step {stepIdx}: negative RefundNet={ret.RefundNet}")
                Assert.Equal(ret.GrossReversal, ret.RefundNet + ret.DiscountReversal)

                prior.PriorReturnedQty += 1
                prior.PriorRefundedNet += ret.RefundNet
                prior.PriorRevGross += ret.GrossReversal
                prior.PriorRevDiscount += ret.DiscountReversal
                prior.PriorRevVatable += ret.VatableReversal
                prior.PriorRevExempt += ret.ExemptReversal
                prior.PriorRevZeroRated += ret.ZeroRatedReversal
                prior.PriorRevOutputVat += ret.OutputVatReversal
            Next

            Assert.Equal(49.97D, prior.PriorRefundedNet)
            Assert.Equal(50.00D, prior.PriorRevGross)
            Assert.Equal(0.03D, prior.PriorRevDiscount)
        End Sub

        Public Shared Iterator Function CheckoutCases() As IEnumerable(Of Object())
            Dim rng As New Random(Seed)
            Dim treatments = New VatTreatment() {VatTreatment.Vatable, VatTreatment.Exempt, VatTreatment.ZeroRated}
            For caseIdx As Integer = 0 To 109
                Dim lineCount As Integer = rng.Next(1, 16)
                Dim isVat As Boolean = (caseIdx Mod 3 <> 0)
                Dim vatRate As Decimal = If(caseIdx Mod 5 = 0, 0.05D, 0.12D)
                Dim inputs As New List(Of CheckoutCalculationInput)(lineCount)
                Dim subTotal As Decimal = 0D
                For i As Integer = 0 To lineCount - 1
                    Dim qty As Integer = rng.Next(1, 20)
                    Dim price As Decimal
                    If caseIdx = 0 AndAlso i = 0 Then
                        price = 0D
                    ElseIf caseIdx Mod 6 = 0 Then
                        price = CDec(rng.Next(0, 500000)) / 10000D
                    Else
                        price = CDec(rng.Next(1, 50000)) / 100D
                    End If
                    Dim tr As VatTreatment = treatments(rng.Next(0, treatments.Length))
                    inputs.Add(New CheckoutCalculationInput() With {
                        .ProductId = i + 1,
                        .Quantity = qty,
                        .UnitPrice = price,
                        .Treatment = tr
                    })
                    subTotal += Math.Round(CDec(qty) * price, 2, MidpointRounding.ToEven)
                Next

                Dim discount As Decimal = 0D
                If caseIdx Mod 11 = 1 AndAlso subTotal > 0D Then
                    discount = subTotal
                ElseIf caseIdx Mod 7 <> 0 AndAlso subTotal > 0D Then
                    Dim maxCents As Integer = CInt(Math.Min(CDec(Integer.MaxValue), subTotal * 100D))
                    discount = CDec(rng.Next(0, maxCents + 1)) / 100D
                End If

                Yield New Object() {caseIdx, inputs, discount, isVat, vatRate}
            Next
        End Function

        <Theory>
        <MemberData(NameOf(CheckoutCases))>
        Public Sub ComputeCheckoutLines_SeededCarts_ConserveDiscountAndVatTotals(
            caseIdx As Integer,
            inputs As IReadOnlyList(Of CheckoutCalculationInput),
            cartDiscount As Decimal,
            isVatRegistered As Boolean,
            vatRate As Decimal)

            Dim vatCfg As New VatConfiguration() With {.IsVatRegistered = isVatRegistered, .VatRate = vatRate}
            Dim res = PosVatAndDiscountCalculator.ComputeCheckoutLines(inputs, cartDiscount, vatCfg)

            Dim expectedSubTotal As Decimal = inputs.Sum(Function(x) Math.Round(CDec(x.Quantity) * x.UnitPrice, 2, MidpointRounding.ToEven))
            Assert.Equal(expectedSubTotal, res.SubTotal)
            Assert.Equal(cartDiscount, res.Lines.Sum(Function(l) l.AllocatedDiscount))
            Assert.Equal(res.SubTotal - cartDiscount, res.GrandTotal)
            Assert.Equal(res.GrandTotal, res.Lines.Sum(Function(l) l.NetAmount))
            Assert.Equal(res.GrandTotal, res.VatableSales + res.VatExemptSales + res.ZeroRatedSales + res.VatAmount)

            If Not isVatRegistered Then
                Assert.Equal(0D, res.VatAmount)
                Assert.Equal(0D, res.VatableSales)
                Assert.Equal(0D, res.ZeroRatedSales)
                Assert.Equal(res.GrandTotal, res.VatExemptSales)
            End If

            For Each l In res.Lines
                Assert.True(l.AllocatedDiscount >= 0D, $"Case {caseIdx}: AllocatedDiscount < 0")
                Assert.True(l.AllocatedDiscount <= l.GrossAmount, $"Case {caseIdx}: AllocatedDiscount > Gross")
                Assert.Equal(l.GrossAmount - l.AllocatedDiscount, l.NetAmount)
                Assert.Equal(l.NetAmount, l.VatableAmount + l.VatExemptAmount + l.ZeroRatedAmount + l.OutputVat)
                Assert.True(l.NetAmount >= 0D, $"Case {caseIdx}: NetAmount < 0")
            Next
        End Sub

        Public Shared Iterator Function ReturnPartitionCases() As IEnumerable(Of Object())
            Dim rng As New Random(Seed + 1)
            Dim treatments = New VatTreatment() {VatTreatment.Vatable, VatTreatment.Exempt, VatTreatment.ZeroRated}
            For caseIdx As Integer = 0 To 109
                Dim qty As Integer = If(caseIdx Mod 15 = 0, 1, rng.Next(1, 16))
                Dim unitPrice As Decimal = CDec(rng.Next(100, 20000)) / 100D
                Dim tr As VatTreatment = treatments(rng.Next(0, treatments.Length))
                Dim isVat As Boolean = (caseIdx Mod 4 <> 0)
                Dim vatRate As Decimal = 0.12D
                Dim gross As Decimal = Math.Round(CDec(qty) * unitPrice, 2, MidpointRounding.ToEven)
                Dim maxDiscCents As Integer = CInt(Math.Min(CDec(Integer.MaxValue), gross * 100D))
                Dim discount As Decimal = CDec(rng.Next(0, maxDiscCents + 1)) / 100D

                Dim chk = PosVatAndDiscountCalculator.ComputeCheckoutLines(
                    New CheckoutCalculationInput() {
                        New CheckoutCalculationInput() With {.ProductId = 1, .Quantity = qty, .UnitPrice = unitPrice, .Treatment = tr}
                    },
                    discount,
                    New VatConfiguration() With {.IsVatRegistered = isVat, .VatRate = vatRate})
                Dim chkLine = chk.Lines(0)

                Dim origLine As New SalesTransactionLine() With {
                    .Id = 1,
                    .TransactionId = 1,
                    .ProductId = 1,
                    .Quantity = qty,
                    .UnitPrice = unitPrice,
                    .DiscountAmount = chkLine.AllocatedDiscount,
                    .LineTotal = chkLine.NetAmount,
                    .Treatment = tr,
                    .VatableAmount = chkLine.VatableAmount,
                    .VatExemptAmount = chkLine.VatExemptAmount,
                    .ZeroRatedAmount = chkLine.ZeroRatedAmount,
                    .OutputVat = chkLine.OutputVat
                }

                Dim chunks As New List(Of Integer)()
                Dim remQty As Integer = qty
                While remQty > 0
                    Dim take As Integer = rng.Next(1, remQty + 1)
                    chunks.Add(take)
                    remQty -= take
                End While

                Yield New Object() {caseIdx, origLine, isVat, vatRate, chunks.ToArray()}
            Next
        End Function

        <Theory>
        <MemberData(NameOf(ReturnPartitionCases))>
        Public Sub ComputeReturnAmounts_SeededSequentialPartitions_ConserveLineAndVatTotals(
            caseIdx As Integer,
            origLine As SalesTransactionLine,
            isVatRegistered As Boolean,
            vatRate As Decimal,
            chunks As Integer())

            Dim prior As New PriorReturnAndReversalTotals()
            For Each q As Integer In chunks
                Dim res = PosVatAndDiscountCalculator.ComputeReturnAmounts(origLine, isVatRegistered, vatRate, q, prior)
                Assert.True(res.RefundNet >= 0D, $"Case {caseIdx}: RefundNet < 0")
                Assert.True(res.GrossReversal >= 0D, $"Case {caseIdx}: GrossReversal < 0")
                Assert.True(res.DiscountReversal >= 0D, $"Case {caseIdx}: DiscountReversal < 0")
                Assert.True(res.VatableReversal >= 0D, $"Case {caseIdx}: VatableReversal < 0")
                Assert.True(res.ExemptReversal >= 0D, $"Case {caseIdx}: ExemptReversal < 0")
                Assert.True(res.ZeroRatedReversal >= 0D, $"Case {caseIdx}: ZeroRatedReversal < 0")
                Assert.True(res.OutputVatReversal >= 0D, $"Case {caseIdx}: OutputVatReversal < 0")
                Assert.Equal(res.GrossReversal, res.RefundNet + res.DiscountReversal)
                Assert.Equal(res.RefundNet, res.VatableReversal + res.ExemptReversal + res.ZeroRatedReversal + res.OutputVatReversal)

                prior.PriorReturnedQty += q
                prior.PriorRefundedNet += res.RefundNet
                prior.PriorRevGross += res.GrossReversal
                prior.PriorRevDiscount += res.DiscountReversal
                prior.PriorRevVatable += res.VatableReversal
                prior.PriorRevExempt += res.ExemptReversal
                prior.PriorRevZeroRated += res.ZeroRatedReversal
                prior.PriorRevOutputVat += res.OutputVatReversal
            Next

            Dim origGross As Decimal = Math.Round(CDec(origLine.Quantity) * origLine.UnitPrice, 2, MidpointRounding.ToEven)
            Assert.Equal(origLine.Quantity, prior.PriorReturnedQty)
            Assert.Equal(origLine.LineTotal, prior.PriorRefundedNet)
            Assert.Equal(origGross, prior.PriorRevGross)
            Assert.Equal(origLine.DiscountAmount, prior.PriorRevDiscount)
            Assert.Equal(origLine.VatableAmount, prior.PriorRevVatable)
            Assert.Equal(origLine.VatExemptAmount, prior.PriorRevExempt)
            Assert.Equal(origLine.ZeroRatedAmount, prior.PriorRevZeroRated)
            Assert.Equal(origLine.OutputVat, prior.PriorRevOutputVat)
        End Sub

        Public Shared Iterator Function RestockPlanCases() As IEnumerable(Of Object())
            Dim rng As New Random(Seed + 2)
            For caseIdx As Integer = 0 To 104
                Dim batchCount As Integer = rng.Next(1, 7)
                Dim rows As New List(Of SaleCogsRecord)(batchCount)
                Dim totalQty As Integer = 0
                For b As Integer = 0 To batchCount - 1
                    Dim qtyDed As Integer = rng.Next(1, 25)
                    Dim unitCost As Decimal = CDec(rng.Next(100, 50000)) / 10000D
                    Dim cogs As Decimal = Math.Round(CDec(qtyDed) * unitCost, 4, MidpointRounding.ToEven)
                    Dim glCost As Decimal = Math.Round(cogs, 2, MidpointRounding.ToEven)
                    rows.Add(New SaleCogsRecord() With {
                        .Id = b + 1,
                        .TransactionId = 1,
                        .ProductId = 1,
                        .BatchId = 100 + b,
                        .QuantityDeducted = qtyDed,
                        .UnitCost = unitCost,
                        .Cogs = cogs,
                        .GlCostDeducted = glCost
                    })
                    totalQty += qtyDed
                Next

                Dim chunks As New List(Of Integer)()
                Dim remQty As Integer = totalQty
                While remQty > 0
                    Dim take As Integer = rng.Next(1, remQty + 1)
                    chunks.Add(take)
                    remQty -= take
                End While

                Yield New Object() {caseIdx, rows.ToArray(), chunks.ToArray()}
            Next
        End Function

        <Theory>
        <MemberData(NameOf(RestockPlanCases))>
        Public Sub BuildRestockPlan_SeededMultiBatchSequentialRestocks_ConserveQtyAndGlCost(
            caseIdx As Integer,
            saleCogsRows As SaleCogsRecord(),
            chunks As Integer())

            Dim totalDeducted As Integer = saleCogsRows.Sum(Function(r) r.QuantityDeducted)
            Dim totalOrigGl As Decimal = saleCogsRows.Sum(Function(r) r.GlCostDeducted)

            Dim priorRestocked As Integer = 0
            Dim priorGlRestored As Decimal = 0D
            Dim restoredByBatch As New Dictionary(Of Integer, Integer)()

            Dim orderedRows = saleCogsRows.OrderBy(Function(r) r.Id).ToArray()
            Dim remainingPerRow = orderedRows.Select(Function(r) r.QuantityDeducted).ToArray()
            Dim currentRowIdx As Integer = 0

            For Each q As Integer In chunks
                Dim plan = PosVatAndDiscountCalculator.BuildRestockPlan(saleCogsRows, priorRestocked, q, priorGlRestored)
                Assert.Equal(q, plan.Sum(Function(s) s.QuantityToRestore))
                For Each s In plan
                    While currentRowIdx < orderedRows.Length AndAlso remainingPerRow(currentRowIdx) = 0
                        currentRowIdx += 1
                    End While
                    Assert.True(currentRowIdx < orderedRows.Length, $"Case {caseIdx}: no remaining FIFO row")
                    Assert.Equal(orderedRows(currentRowIdx).BatchId, s.BatchId)
                    Assert.True(s.QuantityToRestore <= remainingPerRow(currentRowIdx), $"Case {caseIdx}: slice exceeded FIFO row remaining qty")
                    remainingPerRow(currentRowIdx) -= s.QuantityToRestore

                    Assert.Equal(Math.Round(CDec(s.QuantityToRestore) * s.UnitCost, 4, MidpointRounding.ToEven), s.CogsToRestore)
                    Assert.True(s.GlCostToRestore >= 0D, $"Case {caseIdx}: GlCostToRestore < 0")
                    priorGlRestored += s.GlCostToRestore
                    If Not restoredByBatch.ContainsKey(s.BatchId) Then restoredByBatch(s.BatchId) = 0
                    restoredByBatch(s.BatchId) += s.QuantityToRestore
                Next
                priorRestocked += q
            Next

            Assert.Equal(totalDeducted, priorRestocked)
            Assert.Equal(totalOrigGl, priorGlRestored)
            For Each r In saleCogsRows
                Assert.Equal(r.QuantityDeducted, restoredByBatch(r.BatchId))
            Next

            Assert.Throws(Of InvalidOperationException)(
                Function() PosVatAndDiscountCalculator.BuildRestockPlan(saleCogsRows, 0, totalDeducted + 1, 0D))
        End Sub
    End Class
End Namespace
