Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Procurement.Calculators
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports Xunit

Namespace Calculators
    Public Class VendorReturnPropertyTests
        Private Const Seed As Integer = 20261217

        Public Shared Iterator Function SequentialRtvCases() As IEnumerable(Of Object())
            Dim rng As New Random(Seed)
            Dim treatments = New VatTreatment() {VatTreatment.Vatable, VatTreatment.Exempt, VatTreatment.ZeroRated}
            For caseIdx As Integer = 0 To 104
                Dim batchQty As Integer = rng.Next(2, 40)
                Dim isVat As Boolean = (caseIdx Mod 3 <> 0)
                Dim vatRate As Decimal = 0.12D
                Dim tr As VatTreatment = treatments(caseIdx Mod treatments.Length)
                Dim exVatCost As Decimal = CDec(rng.Next(500, 50000)) / 10000D
                Dim grossCost As Decimal = If(isVat AndAlso tr = VatTreatment.Vatable,
                                              Math.Round(exVatCost * (1D + vatRate), 4, MidpointRounding.ToEven),
                                              exVatCost)
                Dim initialGlCost As Decimal = Math.Round(CDec(batchQty) * exVatCost, 2, MidpointRounding.ToEven)

                Dim chunks As New List(Of Integer)()
                Dim remQty As Integer = batchQty
                While remQty > 0
                    Dim take As Integer = rng.Next(1, remQty + 1)
                    chunks.Add(take)
                    remQty -= take
                End While

                Yield New Object() {caseIdx, batchQty, grossCost, exVatCost, tr, isVat, vatRate, initialGlCost, chunks.ToArray()}
            Next
        End Function

        <Theory>
        <MemberData(NameOf(SequentialRtvCases))>
        Public Sub ComputeLine_SequentialRtvDrains_ConserveGlCostAndRoundingVariance(
            caseIdx As Integer,
            batchQty As Integer,
            grossUnitCost As Decimal,
            exVatUnitCost As Decimal,
            vatTreatment As VatTreatment,
            isVatRegistered As Boolean,
            vatRate As Decimal,
            initialGlCost As Decimal,
            chunks As Integer())

            Dim remainingQty As Integer = batchQty
            Dim remainingGl As Decimal = initialGlCost
            Dim totalGlReversed As Decimal = 0D

            For Each qtyRet As Integer In chunks
                Dim res = VendorReturnCalculator.ComputeLine(
                    qtyRet,
                    grossUnitCost,
                    exVatUnitCost,
                    vatTreatment,
                    isVatRegistered,
                    vatRate,
                    remainingQty,
                    remainingGl)

                Dim expectedGross As Decimal = Math.Round(CDec(qtyRet) * grossUnitCost, 2, MidpointRounding.ToEven)
                Assert.Equal(expectedGross, res.GrossLineTotal)
                If isVatRegistered AndAlso vatTreatment = VatTreatment.Vatable Then
                    Dim expectedDecomp = VatCalculator.ExtractVatInclusive(res.GrossLineTotal, vatRate)
                    Assert.Equal(expectedDecomp.NetExVat, res.VatableSalesReversal)
                    Assert.Equal(expectedDecomp.VatAmount, res.VatAmountReversal)
                    Assert.Equal(res.GrossLineTotal, res.VatableSalesReversal + res.VatAmountReversal)
                Else
                    Assert.Equal(0D, res.VatableSalesReversal)
                    Assert.Equal(0D, res.VatAmountReversal)
                End If

                Dim expectedVariance As Decimal = Math.Round((res.GrossLineTotal - res.VatAmountReversal) - res.GlInventoryCostReversal, 2, MidpointRounding.ToEven)
                Assert.Equal(expectedVariance, res.RoundingVariance)
                Assert.True(res.GlInventoryCostReversal >= 0D, $"Case {caseIdx}: negative GlInventoryCostReversal")

                remainingQty -= qtyRet
                remainingGl = Math.Round(remainingGl - res.GlInventoryCostReversal, 2, MidpointRounding.ToEven)
                totalGlReversed = Math.Round(totalGlReversed + res.GlInventoryCostReversal, 2, MidpointRounding.ToEven)
                Assert.True(remainingGl >= 0D, $"Case {caseIdx}: remainingGl < 0")
            Next

            Assert.Equal(0, remainingQty)
            Assert.Equal(0D, remainingGl)
            Assert.Equal(initialGlCost, totalGlReversed)

            Assert.Throws(Of ArgumentOutOfRangeException)(
                Function() VendorReturnCalculator.ComputeLine(
                    batchQty + 1, grossUnitCost, exVatUnitCost, vatTreatment, isVatRegistered, vatRate, batchQty, initialGlCost))
        End Sub
    End Class
End Namespace
