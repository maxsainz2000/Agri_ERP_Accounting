Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Procurement.Calculators
Imports VISTA.Procurement.Domain
Imports VISTA.Shared.Enums
Imports Xunit

Namespace CalculatorsTests
    Public Class PurchasePriceCalculatorTests
        <Fact>
        Public Sub ComputeBatchUnitCost_VatRegisteredAndVatable_DividesByOnePlusRate()
            Dim vatConfig As New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = 0.1200D}
            Dim result As Decimal = PurchasePriceCalculator.ComputeBatchUnitCost(1120.00D, VatTreatment.Vatable, vatConfig)
            Assert.Equal(1000.0000D, result)
        End Sub

        <Theory>
        <InlineData(True, VatTreatment.Exempt)>
        <InlineData(True, VatTreatment.ZeroRated)>
        <InlineData(False, VatTreatment.Vatable)>
        <InlineData(False, VatTreatment.Exempt)>
        Public Sub ComputeBatchUnitCost_NonVatOrNonVatable_ReturnsGrossRounded(isVatReg As Boolean, treatment As VatTreatment)
            Dim vatConfig As New VatConfigSnapshot() With {.IsVatRegistered = isVatReg, .VatRate = 0.1200D}
            Dim result As Decimal = PurchasePriceCalculator.ComputeBatchUnitCost(1000.12345D, treatment, vatConfig)
            Assert.Equal(1000.1234D, result)
        End Sub

        <Fact>
        Public Sub ComputeBatchUnitCost_InvalidInputs_Throw()
            Dim vatConfig As New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = 0.12D}
            Assert.Throws(Of ArgumentNullException)(Function() PurchasePriceCalculator.ComputeBatchUnitCost(10D, VatTreatment.Vatable, Nothing))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() PurchasePriceCalculator.ComputeBatchUnitCost(0D, VatTreatment.Vatable, vatConfig))
            Dim badRate As New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = -0.01D}
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() PurchasePriceCalculator.ComputeBatchUnitCost(10D, VatTreatment.Vatable, badRate))
        End Sub

        <Fact>
        Public Sub EvaluateRetailAutoMarkup_VatRegisteredVatableBelowCost_UpdatesRetailWith20PercentExVatMarkup()
            Dim vatConfig As New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = 0.1200D}
            Dim decision As IntakePricingDecision = PurchasePriceCalculator.EvaluateRetailAutoMarkup(
                1100.0000D, 1000.0000D, VatTreatment.Vatable, vatConfig)

            Assert.True(decision.ShouldUpdateRetailPrice)
            Assert.Equal(1000.0000D, decision.BatchUnitCost)
            Assert.Equal(1100.0000D, decision.OldRetailPrice)
            Assert.Equal(1344.00D, decision.NewRetailPrice)
        End Sub

        <Fact>
        Public Sub EvaluateRetailAutoMarkup_VatRegisteredVatableAtOrAboveCost_LeavesRetailUnchanged()
            Dim vatConfig As New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = 0.1200D}
            Dim decision As IntakePricingDecision = PurchasePriceCalculator.EvaluateRetailAutoMarkup(
                1120.0000D, 1000.0000D, VatTreatment.Vatable, vatConfig)

            Assert.False(decision.ShouldUpdateRetailPrice)
            Assert.Equal(1120.0000D, decision.OldRetailPrice)
            Assert.Equal(1120.0000D, decision.NewRetailPrice)
        End Sub

        <Fact>
        Public Sub EvaluateRetailAutoMarkup_ExemptProductOrNonVatStore_ComparesDirectlyAndApplies20Percent()
            Dim vatConfig As New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = 0.1200D}
            Dim exemptBelow = PurchasePriceCalculator.EvaluateRetailAutoMarkup(950.00D, 1000.00D, VatTreatment.Exempt, vatConfig)
            Assert.True(exemptBelow.ShouldUpdateRetailPrice)
            Assert.Equal(1200.00D, exemptBelow.NewRetailPrice)

            Dim nonVatConfig As New VatConfigSnapshot() With {.IsVatRegistered = False, .VatRate = 0.1200D}
            Dim nonVatAbove = PurchasePriceCalculator.EvaluateRetailAutoMarkup(1050.00D, 1000.00D, VatTreatment.Vatable, nonVatConfig)
            Assert.False(nonVatAbove.ShouldUpdateRetailPrice)
            Assert.Equal(1050.00D, nonVatAbove.NewRetailPrice)
        End Sub

        <Fact>
        Public Sub EvaluateRetailAutoMarkup_InvalidInputs_Throw()
            Dim vatConfig As New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = 0.12D}
            Assert.Throws(Of ArgumentNullException)(Function() PurchasePriceCalculator.EvaluateRetailAutoMarkup(10D, 10D, VatTreatment.Vatable, Nothing))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() PurchasePriceCalculator.EvaluateRetailAutoMarkup(-1D, 10D, VatTreatment.Vatable, vatConfig))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() PurchasePriceCalculator.EvaluateRetailAutoMarkup(10D, 0D, VatTreatment.Vatable, vatConfig))
            Dim badRate As New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = -0.1D}
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() PurchasePriceCalculator.EvaluateRetailAutoMarkup(10D, 10D, VatTreatment.Vatable, badRate))
        End Sub
    End Class
End Namespace
