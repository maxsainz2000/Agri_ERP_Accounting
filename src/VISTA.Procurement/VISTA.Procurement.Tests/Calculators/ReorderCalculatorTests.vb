Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Procurement.Calculators
Imports VISTA.Procurement.Domain
Imports Xunit

Namespace CalculatorsTests
    Public Class ReorderCalculatorTests
        <Fact>
        Public Sub ComputeBaseMinimum_UsesConfigWhenPresentElseViewThreshold()
            Dim cfg As New ReorderConfig() With {.MinimumThreshold = 25}
            Assert.Equal(25, ReorderCalculator.ComputeBaseMinimum(cfg, 10))
            Assert.Equal(10, ReorderCalculator.ComputeBaseMinimum(Nothing, 10))
        End Sub

        <Fact>
        Public Sub ComputeReorderPoint_AppliesCeilingWhenSeasonalAndMultiplierAboveOne()
            Dim seasonalCfg As New ReorderConfig() With {.IsSeasonalItem = True, .SeasonalMultiplier = 1.50D}
            Assert.Equal(8, ReorderCalculator.ComputeReorderPoint(5, seasonalCfg))

            Dim nonSeasonalCfg As New ReorderConfig() With {.IsSeasonalItem = False, .SeasonalMultiplier = 1.50D}
            Assert.Equal(5, ReorderCalculator.ComputeReorderPoint(5, nonSeasonalCfg))

            Dim unitMultCfg As New ReorderConfig() With {.IsSeasonalItem = True, .SeasonalMultiplier = 1.00D}
            Assert.Equal(5, ReorderCalculator.ComputeReorderPoint(5, unitMultCfg))
            Assert.Equal(5, ReorderCalculator.ComputeReorderPoint(5, Nothing))
        End Sub

        <Fact>
        Public Sub ShouldTriggerReorder_InclusiveAtReorderPoint()
            Assert.True(ReorderCalculator.ShouldTriggerReorder(30L, 30))
            Assert.True(ReorderCalculator.ShouldTriggerReorder(18L, 30))
            Assert.False(ReorderCalculator.ShouldTriggerReorder(31L, 30))
        End Sub

        <Fact>
        Public Sub ComputeSuggestedQuantity_UsesDefaultOrderQuantityOrDifferenceWithFloorOne()
            Dim withDefault As New ReorderConfig() With {.DefaultOrderQuantity = 50}
            Assert.Equal(50, ReorderCalculator.ComputeSuggestedQuantity(18L, 30, withDefault))

            Dim zeroDefault As New ReorderConfig() With {.DefaultOrderQuantity = 0}
            Assert.Equal(12, ReorderCalculator.ComputeSuggestedQuantity(18L, 30, zeroDefault))
            Assert.Equal(1, ReorderCalculator.ComputeSuggestedQuantity(30L, 30, Nothing))
        End Sub

        <Fact>
        Public Sub ShouldSuppressSuggestion_EvaluatesAllStatusesCorrectly()
            Dim openPos As New HashSet(Of Integer) From {100}

            Assert.False(ReorderCalculator.ShouldSuppressSuggestion(5L, Nothing, openPos))
            Assert.True(ReorderCalculator.ShouldSuppressSuggestion(5L, New ReorderSuggestion() With {.Status = "Pending"}, openPos))

            Assert.True(ReorderCalculator.ShouldSuppressSuggestion(5L, New ReorderSuggestion() With {.Status = "Accepted", .ConvertedToPOId = 100}, openPos))
            Assert.False(ReorderCalculator.ShouldSuppressSuggestion(5L, New ReorderSuggestion() With {.Status = "Accepted", .ConvertedToPOId = 999}, openPos))
            Assert.False(ReorderCalculator.ShouldSuppressSuggestion(5L, New ReorderSuggestion() With {.Status = "Accepted", .ConvertedToPOId = Nothing}, openPos))

            Assert.True(ReorderCalculator.ShouldSuppressSuggestion(8L, New ReorderSuggestion() With {.Status = "Dismissed", .CurrentStock = 8}, openPos))
            Assert.True(ReorderCalculator.ShouldSuppressSuggestion(10L, New ReorderSuggestion() With {.Status = "Dismissed", .CurrentStock = 8}, openPos))
            Assert.False(ReorderCalculator.ShouldSuppressSuggestion(7L, New ReorderSuggestion() With {.Status = "Dismissed", .CurrentStock = 8}, openPos))

            Assert.False(ReorderCalculator.ShouldSuppressSuggestion(5L, New ReorderSuggestion() With {.Status = "Unknown"}, openPos))
        End Sub
    End Class
End Namespace
