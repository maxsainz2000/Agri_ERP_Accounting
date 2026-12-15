Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Procurement.Calculators
Imports VISTA.Shared.Enums
Imports Xunit

Namespace Calculators
    Public Class VendorReturnCalculatorTests
        <Fact>
        Public Sub ComputeLine_VatRegisteredVatablePartialReturn_ExtractsVatAndExVatGlCost()
            ' 3 * 112.00 = 336.00 gross -> ex-VAT = 300.00, VAT = 36.00
            Dim res = VendorReturnCalculator.ComputeLine(
                quantityReturned:=3,
                grossUnitCost:=112.00D,
                exVatUnitCost:=100.00D,
                vatClassification:=VatTreatment.Vatable,
                isVatRegistered:=True,
                vatRate:=0.12D,
                batchQuantityRemaining:=10,
                batchRemainingGlCost:=1000.00D)

            Assert.Equal(336.00D, res.GrossLineTotal)
            Assert.Equal(300.00D, res.VatableSalesReversal)
            Assert.Equal(36.00D, res.VatAmountReversal)
            Assert.Equal(300.00D, res.GlInventoryCostReversal)
            Assert.Equal(0.00D, res.RoundingVariance)
        End Sub

        <Theory>
        <InlineData(VatTreatment.Exempt)>
        <InlineData(VatTreatment.ZeroRated)>
        Public Sub ComputeLine_VatExemptAndZeroRated_HaveZeroVatReversal(treatment As VatTreatment)
            Dim res = VendorReturnCalculator.ComputeLine(
                quantityReturned:=4,
                grossUnitCost:=250.00D,
                exVatUnitCost:=250.00D,
                vatClassification:=treatment,
                isVatRegistered:=True,
                vatRate:=0.12D,
                batchQuantityRemaining:=10,
                batchRemainingGlCost:=2500.00D)

            Assert.Equal(1000.00D, res.GrossLineTotal)
            Assert.Equal(0.00D, res.VatableSalesReversal)
            Assert.Equal(0.00D, res.VatAmountReversal)
            Assert.Equal(1000.00D, res.GlInventoryCostReversal)
            Assert.Equal(0.00D, res.RoundingVariance)
        End Sub

        <Fact>
        Public Sub ComputeLine_NonVatStore_HasZeroVatReversalEvenOnVatableProduct()
            Dim res = VendorReturnCalculator.ComputeLine(
                quantityReturned:=2,
                grossUnitCost:=112.00D,
                exVatUnitCost:=112.00D,
                vatClassification:=VatTreatment.Vatable,
                isVatRegistered:=False,
                vatRate:=0.12D,
                batchQuantityRemaining:=5,
                batchRemainingGlCost:=560.00D)

            Assert.Equal(224.00D, res.GrossLineTotal)
            Assert.Equal(0.00D, res.VatableSalesReversal)
            Assert.Equal(0.00D, res.VatAmountReversal)
            Assert.Equal(224.00D, res.GlInventoryCostReversal)
            Assert.Equal(0.00D, res.RoundingVariance)
        End Sub

        <Fact>
        Public Sub ComputeLine_FullBatchExhaustion_UsesExactBatchRemainingGlCostAndCapturesRoundingVariance()
            ' Remaining batch GL is 199.98 (e.g., from prior partial rounding), returning all 2 remaining units @ 112 gross (100 ex-VAT)
            ' Gross = 224.00, VAT = 24.00, GlReversal = 199.98 -> RoundingVariance = (224.00 - 24.00) - 199.98 = +0.02
            Dim res = VendorReturnCalculator.ComputeLine(
                quantityReturned:=2,
                grossUnitCost:=112.00D,
                exVatUnitCost:=100.00D,
                vatClassification:=VatTreatment.Vatable,
                isVatRegistered:=True,
                vatRate:=0.12D,
                batchQuantityRemaining:=2,
                batchRemainingGlCost:=199.98D)

            Assert.Equal(199.98D, res.GlInventoryCostReversal)
            Assert.Equal(0.02D, res.RoundingVariance)

            ' Negative rounding variance when batch GL is higher than ex-VAT value
            Dim resNeg = VendorReturnCalculator.ComputeLine(
                quantityReturned:=2,
                grossUnitCost:=112.00D,
                exVatUnitCost:=100.00D,
                vatClassification:=VatTreatment.Vatable,
                isVatRegistered:=True,
                vatRate:=0.12D,
                batchQuantityRemaining:=2,
                batchRemainingGlCost:=200.03D)

            Assert.Equal(200.03D, resNeg.GlInventoryCostReversal)
            Assert.Equal(-0.03D, resNeg.RoundingVariance)
        End Sub

        <Fact>
        Public Sub ComputeLine_GuardsRejectInvalidArguments()
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() VendorReturnCalculator.ComputeLine(0, 100D, 100D, VatTreatment.Vatable, True, 0.12D, 5, 500D))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() VendorReturnCalculator.ComputeLine(6, 100D, 100D, VatTreatment.Vatable, True, 0.12D, 5, 500D))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() VendorReturnCalculator.ComputeLine(1, -1D, 100D, VatTreatment.Vatable, True, 0.12D, 5, 500D))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() VendorReturnCalculator.ComputeLine(1, 100D, -1D, VatTreatment.Vatable, True, 0.12D, 5, 500D))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() VendorReturnCalculator.ComputeLine(1, 100D, 100D, VatTreatment.Vatable, True, -0.1D, 5, 500D))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() VendorReturnCalculator.ComputeLine(1, 100D, 100D, VatTreatment.Vatable, True, 0.12D, 5, -1D))
        End Sub
    End Class
End Namespace
