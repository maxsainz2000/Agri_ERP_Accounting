Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Inventory.Calculators
Imports VISTA.Inventory.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports Xunit

Namespace Calculators
    <Collection("SessionContext")>
    Public Class InventoryCalculatorTests
        Implements IDisposable

        Public Sub New()
            ManilaBusinessClock.ResetClock()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            ManilaBusinessClock.ResetClock()
        End Sub

        <Fact>
        Public Sub DateNormalization_HandlesUtcAndManilaBounds()
            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 11, 27, 16, 30, 0, DateTimeKind.Utc))

            Assert.Equal(New Date(2026, 11, 28), InventoryDateNormalization.ManilaToday())
            Assert.Equal(New DateTime(2026, 11, 27, 16, 0, 0, DateTimeKind.Utc), InventoryDateNormalization.GetManilaTodayStartUtc())
            Assert.Equal(New DateTime(2026, 11, 28, 16, 0, 0, DateTimeKind.Utc), InventoryDateNormalization.GetManilaNextDayStartUtc())
            Assert.Equal(New DateTime(2026, 10, 31, 16, 0, 0, DateTimeKind.Utc), InventoryDateNormalization.GetManilaMonthStartUtc())
            Assert.Equal(New Date(2026, 11, 28), InventoryDateNormalization.ToManilaDate(New DateTime(2026, 11, 27, 16, 0, 0, DateTimeKind.Utc)))
            Assert.Equal(New DateTime(2026, 11, 27, 16, 0, 0, DateTimeKind.Utc), InventoryDateNormalization.NormalizeManilaCalendarDateToUtcStart(New Date(2026, 11, 28)))

            Assert.Throws(Of ArgumentException)(Sub() InventoryDateNormalization.EnsureUtc(New DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Unspecified), "x"))
            Assert.Throws(Of ArgumentException)(Sub() InventoryDateNormalization.EnsureUtc(New DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Local), "x"))
        End Sub

        <Fact>
        Public Sub StockValuationCalculator_ExcludesExpiredAndZeroBatchesAndComputesFifo()
            Dim todayStart As New DateTime(2026, 11, 27, 16, 0, 0, DateTimeKind.Utc)

            Dim emptyRes = StockValuationCalculator.ComputeValuation(Nothing, todayStart)
            Assert.Equal(0, emptyRes.CurrentStock)
            Assert.Equal(0D, emptyRes.TotalStockValue)
            Assert.Equal(0D, emptyRes.WeightedAverageUnitCost)
            Assert.Equal(0D, emptyRes.FifoOldestUnitCost)

            Dim batches As New List(Of StockBatch) From {
                New StockBatch() With {.Id = 1, .QuantityRemaining = 5, .UnitCost = 100D, .ReceiptDate = todayStart.AddDays(-10), .ExpiryDate = todayStart.AddSeconds(-1)},
                New StockBatch() With {.Id = 2, .QuantityRemaining = 0, .UnitCost = 150D, .ReceiptDate = todayStart.AddDays(-9), .ExpiryDate = Nothing},
                New StockBatch() With {.Id = 4, .QuantityRemaining = 3, .UnitCost = 200D, .ReceiptDate = todayStart.AddDays(-3), .ExpiryDate = todayStart},
                New StockBatch() With {.Id = 3, .QuantityRemaining = 2, .UnitCost = 120D, .ReceiptDate = todayStart.AddDays(-3), .ExpiryDate = Nothing},
                New StockBatch() With {.Id = 5, .QuantityRemaining = 1, .UnitCost = 250D, .ReceiptDate = todayStart.AddDays(-2), .ExpiryDate = Nothing}
            }

            Dim valRes = StockValuationCalculator.ComputeValuation(batches, todayStart)
            Assert.Equal(6, valRes.CurrentStock)
            Assert.Equal(1090D, valRes.TotalStockValue)
            Assert.Equal(181.6667D, valRes.WeightedAverageUnitCost)
            Assert.Equal(120D, valRes.FifoOldestUnitCost)

            Dim onlyExpired = StockValuationCalculator.ComputeValuation({batches(0)}, todayStart)
            Assert.Equal(0, onlyExpired.CurrentStock)
            Assert.Equal(0D, onlyExpired.FifoOldestUnitCost)
        End Sub

        <Fact>
        Public Sub ExpiryCalculator_ClassifiesAllBoundaries()
            Dim todayStart As New DateTime(2026, 11, 27, 16, 0, 0, DateTimeKind.Utc)

            Assert.Equal(ExpiryBucket.Ok, ExpiryCalculator.ClassifyBatch(Nothing, todayStart, 30))
            Assert.Equal(ExpiryBucket.Expired, ExpiryCalculator.ClassifyBatch(todayStart.AddTicks(-1), todayStart, 30))
            Assert.Equal(ExpiryBucket.NearExpiry, ExpiryCalculator.ClassifyBatch(todayStart, todayStart, 30))
            Assert.Equal(ExpiryBucket.NearExpiry, ExpiryCalculator.ClassifyBatch(todayStart.AddDays(30), todayStart, 30))
            Assert.Equal(ExpiryBucket.Ok, ExpiryCalculator.ClassifyBatch(todayStart.AddDays(31), todayStart, 30))

            Assert.Throws(Of ArgumentException)(Sub() ExpiryCalculator.ClassifyBatch(Nothing, todayStart, 0))
            Assert.Throws(Of ArgumentException)(Sub() ExpiryCalculator.ClassifyBatch(New DateTime(2026, 11, 28), todayStart, 30))
        End Sub

        <Fact>
        Public Sub VelocityAndStockoutCalculator_ClassifiesTiersAndRunway()
            Assert.Throws(Of ArgumentException)(Sub() VelocityAndStockoutCalculator.ComputeVelocity(10, 0))

            Dim deadNeg = VelocityAndStockoutCalculator.ComputeVelocity(-5, 30)
            Assert.Equal(0D, deadNeg.AvgDailySales)
            Assert.Equal(VelocityTier.Dead, deadNeg.Tier)

            Dim slow = VelocityAndStockoutCalculator.ComputeVelocity(10, 30)
            Assert.Equal(0.3333D, slow.AvgDailySales)
            Assert.Equal(VelocityTier.Slow, slow.Tier)

            Dim moderate = VelocityAndStockoutCalculator.ComputeVelocity(30, 30)
            Assert.Equal(1.0000D, moderate.AvgDailySales)
            Assert.Equal(VelocityTier.Moderate, moderate.Tier)

            Dim fast = VelocityAndStockoutCalculator.ComputeVelocity(60, 30)
            Assert.Equal(2.0000D, fast.AvgDailySales)
            Assert.Equal(VelocityTier.Fast, fast.Tier)

            Dim manilaToday As New Date(2026, 11, 28)
            Assert.Throws(Of ArgumentException)(Sub() VelocityAndStockoutCalculator.EstimateStockout(-1, 1D, manilaToday))
            Assert.Throws(Of ArgumentException)(Sub() VelocityAndStockoutCalculator.EstimateStockout(10, -1D, manilaToday))

            Dim zeroVel = VelocityAndStockoutCalculator.EstimateStockout(10, 0D, manilaToday)
            Assert.Null(zeroVel.EstimatedDaysUntilStockout)
            Assert.Null(zeroVel.EstimatedStockoutDate)
            Assert.Equal(StockoutRiskLevel.Ok, zeroVel.RiskLevel)

            Dim hugeStock = VelocityAndStockoutCalculator.EstimateStockout(5000, 1D, manilaToday)
            Assert.Equal(5000.0D, hugeStock.EstimatedDaysUntilStockout)
            Assert.Null(hugeStock.EstimatedStockoutDate)
            Assert.Equal(StockoutRiskLevel.Ok, hugeStock.RiskLevel)

            Dim critical = VelocityAndStockoutCalculator.EstimateStockout(14, 2D, manilaToday)
            Assert.Equal(7.0D, critical.EstimatedDaysUntilStockout)
            Assert.Equal(manilaToday.AddDays(7), critical.EstimatedStockoutDate)
            Assert.Equal(StockoutRiskLevel.Critical, critical.RiskLevel)

            Dim warning = VelocityAndStockoutCalculator.EstimateStockout(28, 2D, manilaToday)
            Assert.Equal(14.0D, warning.EstimatedDaysUntilStockout)
            Assert.Equal(StockoutRiskLevel.Warning, warning.RiskLevel)

            Dim okRunway = VelocityAndStockoutCalculator.EstimateStockout(29, 2D, manilaToday)
            Assert.Equal(14.5D, okRunway.EstimatedDaysUntilStockout)
            Assert.Equal(manilaToday.AddDays(15), okRunway.EstimatedStockoutDate)
            Assert.Equal(StockoutRiskLevel.Ok, okRunway.RiskLevel)
        End Sub

        <Fact>
        Public Sub RetailPricingCalculator_EvaluatesVatAndMargin()
            Dim vatReg As New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = 0.12D}
            Dim nonVat As New VatConfigSnapshot() With {.IsVatRegistered = False, .VatRate = 0.12D}

            Dim below = RetailPricingCalculator.EvaluateMargin(1100D, 1000D, VatTreatment.Vatable, vatReg)
            Assert.True(below.IsBelowCost)
            Assert.Equal(982.1429D, below.ExVatRetailPrice)
            Assert.Equal(-17.8571D, below.UnitMargin)

            Dim exempt = RetailPricingCalculator.EvaluateMargin(1100D, 1000D, VatTreatment.Exempt, vatReg)
            Assert.False(exempt.IsBelowCost)
            Assert.Equal(1100D, exempt.ExVatRetailPrice)

            Dim zeroRated = RetailPricingCalculator.EvaluateMargin(1100D, 1000D, VatTreatment.ZeroRated, vatReg)
            Assert.False(zeroRated.IsBelowCost)
            Assert.Equal(1100D, zeroRated.ExVatRetailPrice)
            Assert.Equal(100D, zeroRated.UnitMargin)

            Dim nonVatRes = RetailPricingCalculator.EvaluateMargin(1100D, 1000D, VatTreatment.Vatable, nonVat)
            Assert.False(nonVatRes.IsBelowCost)

            Dim zeroStock = RetailPricingCalculator.EvaluateMargin(100D, 0D, VatTreatment.Vatable, vatReg)
            Assert.False(zeroStock.IsBelowCost)

            Assert.Throws(Of ArgumentException)(Sub() RetailPricingCalculator.EvaluateMargin(-1D, 10D, VatTreatment.Vatable, vatReg))
            Assert.Throws(Of ArgumentException)(Sub() RetailPricingCalculator.EvaluateMargin(10D, -1D, VatTreatment.Vatable, vatReg))
            Assert.Throws(Of ArgumentNullException)(Sub() RetailPricingCalculator.EvaluateMargin(10D, 1D, VatTreatment.Vatable, Nothing))
            Assert.Throws(Of ArgumentException)(Sub() RetailPricingCalculator.EvaluateMargin(10D, 1D, VatTreatment.Vatable, New VatConfigSnapshot() With {.VatRate = -0.1D}))
            Assert.Throws(Of ArgumentException)(Sub() RetailPricingCalculator.EvaluateMargin(10D, 1D, CType(99, VatTreatment), vatReg))
        End Sub
    End Class
End Namespace
