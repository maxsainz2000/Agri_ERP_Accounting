Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Procurement.Calculators
Imports VISTA.Procurement.Domain
Imports Xunit

Namespace Calculators
    Public Class ReorderCalculatorTests
        <Fact>
        Public Sub ComputeDemandDrivenBreakdown_AccountsForExpiringOnOrderVelocityAndSafetyStock()
            Dim cfg As New ReorderConfig() With {
                .ProductId = 1,
                .MinimumThreshold = 10,
                .SafetyStock = 6,
                .LeadTimeDays = 5,
                .DefaultOrderQuantity = 0,
                .IsSeasonalItem = True,
                .SeasonalMultiplier = 1.50D,
                .IsActive = True
            }

            ' current=20, expiringWithinLeadTime=8 -> effective=12; onOrder=5 -> netPos=17
            ' demandDuringLeadTime = Ceil(2.0 * 5 * 1.5) = 15; + safety 6 = 21 (>= staticFloor Ceil(10 * 1.5) = 15)
            ' cycleCover = Ceil(2.0 * 14 * 1.5) = 42; target = 21 + 42 = 63; suggested = 63 - 17 = 46
            Dim b = ReorderCalculator.ComputeDemandDrivenBreakdown(
                productId:=1,
                productName:="Complete Fertilizer",
                currentQty:=20L,
                expiringWithinLeadTimeQty:=8,
                onOrderQty:=5,
                avgDailySales:=2.0D,
                leadTimeDays:=5,
                baseMin:=10,
                config:=cfg)

            Assert.Equal(12L, b.EffectiveAvailableStock)
            Assert.Equal(5, b.OnOrderQty)
            Assert.Equal(17L, b.NetInventoryPosition)
            Assert.Equal(21, b.ReorderPoint)
            Assert.Equal(46, b.SuggestedQuantity)
            Assert.True(b.ShouldTrigger)
        End Sub

        <Fact>
        Public Sub ComputeDemandDrivenSuggestedQuantity_RespectsFixedDefaultOrderQuantity()
            Dim cfg As New ReorderConfig() With {
                .ProductId = 2,
                .MinimumThreshold = 15,
                .SafetyStock = 5,
                .LeadTimeDays = 3,
                .DefaultOrderQuantity = 30,
                .IsSeasonalItem = False,
                .SeasonalMultiplier = 1.00D,
                .IsActive = True
            }

            Dim qtyWhenSmallGap As Integer = ReorderCalculator.ComputeDemandDrivenSuggestedQuantity(10L, 20, 1.0D, cfg)
            Assert.Equal(30, qtyWhenSmallGap)

            Dim qtyWhenHugeGap As Integer = ReorderCalculator.ComputeDemandDrivenSuggestedQuantity(0L, 45, 1.0D, cfg)
            Assert.Equal(45, qtyWhenHugeGap)
        End Sub

        <Fact>
        Public Sub ComputeDemandDrivenBreakdown_ZeroVelocityFallsBackToStaticFloor()
            Dim b = ReorderCalculator.ComputeDemandDrivenBreakdown(
                productId:=3,
                productName:="Seeds",
                currentQty:=5L,
                expiringWithinLeadTimeQty:=10,
                onOrderQty:=-2,
                avgDailySales:=0D,
                leadTimeDays:=7,
                baseMin:=12,
                config:=Nothing)

            Assert.Equal(0L, b.EffectiveAvailableStock)
            Assert.Equal(0, b.OnOrderQty)
            Assert.Equal(12, b.ReorderPoint)
            Assert.Equal(12, b.SuggestedQuantity)
            Assert.True(b.ShouldTrigger)
        End Sub

        <Fact>
        Public Sub ComputeDemandDrivenBreakdown_CoversNonSeasonalAndAboveReorderPointBranches()
            Dim nonSeasonalCfg As New ReorderConfig() With {
                .ProductId = 4,
                .MinimumThreshold = 5,
                .SafetyStock = 3,
                .LeadTimeDays = 4,
                .DefaultOrderQuantity = 0,
                .IsSeasonalItem = False,
                .SeasonalMultiplier = 1.50D,
                .IsActive = True
            }

            ' NetPos = 40 > ReorderPoint (Max(5, Ceil(1*4)+3) = 7) -> ShouldTrigger = False
            Dim above = ReorderCalculator.ComputeDemandDrivenBreakdown(
                productId:=4,
                productName:=Nothing,
                currentQty:=40L,
                expiringWithinLeadTimeQty:=0,
                onOrderQty:=0,
                avgDailySales:=1.0D,
                leadTimeDays:=4,
                baseMin:=5,
                config:=nonSeasonalCfg)
            Assert.Equal(String.Empty, above.ProductName)
            Assert.False(above.ShouldTrigger)
            Assert.Equal(7, above.ReorderPoint)

            ' Seasonal with multiplier <= 1.0D treats effectiveMultiplier as 1.0D
            Dim flatSeasonalCfg As New ReorderConfig() With {
                .ProductId = 5,
                .MinimumThreshold = 5,
                .SafetyStock = 2,
                .LeadTimeDays = 2,
                .DefaultOrderQuantity = 0,
                .IsSeasonalItem = True,
                .SeasonalMultiplier = 0.80D,
                .IsActive = True
            }
            Dim flat = ReorderCalculator.ComputeDemandDrivenBreakdown(
                productId:=5,
                productName:="Mulch",
                currentQty:=-3L,
                expiringWithinLeadTimeQty:=-1,
                onOrderQty:=0,
                avgDailySales:=-2.0D,
                leadTimeDays:=-1,
                baseMin:=-4,
                config:=flatSeasonalCfg)
            Assert.Equal(0L, flat.CurrentStock)
            Assert.Equal(1.0D, flat.SeasonalMultiplier)
            Assert.Equal(2, flat.ReorderPoint)
        End Sub

        <Fact>
        Public Sub LegacyHelpers_CoverComputeReorderPointSuggestedQuantityAndSuppression()
            Assert.Equal(10, ReorderCalculator.ComputeReorderPoint(10, Nothing))
            Dim seasonalCfg As New ReorderConfig() With {.IsSeasonalItem = True, .SeasonalMultiplier = 1.5D, .DefaultOrderQuantity = 25}
            Assert.Equal(15, ReorderCalculator.ComputeReorderPoint(10, seasonalCfg))

            Assert.Equal(25, ReorderCalculator.ComputeSuggestedQuantity(5L, 15, seasonalCfg))
            Assert.Equal(10, ReorderCalculator.ComputeSuggestedQuantity(5L, 15, Nothing))
            Assert.Equal(1, ReorderCalculator.ComputeSuggestedQuantity(20L, 15, Nothing))

            Dim openPoIds As IReadOnlySet(Of Integer) = New HashSet(Of Integer) From {42}
            Assert.False(ReorderCalculator.ShouldSuppressSuggestion(5L, Nothing, openPoIds))
            Assert.True(ReorderCalculator.ShouldSuppressSuggestion(5L, New ReorderSuggestion() With {.Status = "Pending"}, openPoIds))
            Assert.True(ReorderCalculator.ShouldSuppressSuggestion(5L, New ReorderSuggestion() With {.Status = "Accepted", .ConvertedToPOId = 42}, openPoIds))
            Assert.False(ReorderCalculator.ShouldSuppressSuggestion(5L, New ReorderSuggestion() With {.Status = "Accepted", .ConvertedToPOId = 99}, openPoIds))
            Assert.False(ReorderCalculator.ShouldSuppressSuggestion(5L, New ReorderSuggestion() With {.Status = "Accepted", .ConvertedToPOId = Nothing}, openPoIds))
            Assert.True(ReorderCalculator.ShouldSuppressSuggestion(10L, New ReorderSuggestion() With {.Status = "Dismissed", .CurrentStock = 10}, openPoIds))
            Assert.False(ReorderCalculator.ShouldSuppressSuggestion(8L, New ReorderSuggestion() With {.Status = "Dismissed", .CurrentStock = 10}, openPoIds))
            Assert.False(ReorderCalculator.ShouldSuppressSuggestion(8L, New ReorderSuggestion() With {.Status = "Other"}, openPoIds))
        End Sub
    End Class
End Namespace
