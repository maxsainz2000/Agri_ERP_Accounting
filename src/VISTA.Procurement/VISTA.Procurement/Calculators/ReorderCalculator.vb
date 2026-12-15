Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Procurement.Domain

Namespace Calculators
    ''' <summary>
    ''' Pure reorder threshold, seasonal adjustment, quantity, and suggestion-suppression rules.
    ''' </summary>
    Public NotInheritable Class ReorderCalculator
        Private Sub New()
        End Sub

        Public Shared Function ComputeBaseMinimum(config As ReorderConfig, vCurrentStockMinThreshold As Integer) As Integer
            If config IsNot Nothing Then
                Return config.MinimumThreshold
            End If

            Return vCurrentStockMinThreshold
        End Function

        Public Shared Function ComputeReorderPoint(baseMin As Integer, config As ReorderConfig) As Integer
            If config IsNot Nothing AndAlso config.IsSeasonalItem AndAlso config.SeasonalMultiplier > 1.0D Then
                Return CInt(Math.Ceiling(CDec(baseMin) * config.SeasonalMultiplier))
            End If

            Return baseMin
        End Function

        Public Shared Function ShouldTriggerReorder(currentQty As Long, reorderPoint As Integer) As Boolean
            Return currentQty <= CLng(reorderPoint)
        End Function

        Public Shared Function ComputeSuggestedQuantity(currentQty As Long, reorderPoint As Integer, config As ReorderConfig) As Integer
            If config IsNot Nothing AndAlso config.DefaultOrderQuantity > 0 Then
                Return config.DefaultOrderQuantity
            End If

            Dim clampedQty As Integer = CInt(Math.Max(CLng(Integer.MinValue), Math.Min(CLng(Integer.MaxValue), currentQty)))
            Return Math.Max(reorderPoint - clampedQty, 1)
        End Function

        Public Shared Function ShouldSuppressSuggestion(
            currentQty As Long,
            latestSuggestion As ReorderSuggestion,
            openPoIds As IReadOnlySet(Of Integer)) As Boolean

            If latestSuggestion Is Nothing Then
                Return False
            End If

            If String.Equals(latestSuggestion.Status, "Pending", StringComparison.OrdinalIgnoreCase) Then
                Return True
            End If

            If String.Equals(latestSuggestion.Status, "Accepted", StringComparison.OrdinalIgnoreCase) Then
                Return latestSuggestion.ConvertedToPOId.HasValue AndAlso
                       openPoIds IsNot Nothing AndAlso
                       openPoIds.Contains(latestSuggestion.ConvertedToPOId.Value)
            End If

            If String.Equals(latestSuggestion.Status, "Dismissed", StringComparison.OrdinalIgnoreCase) Then
                Return currentQty >= CLng(latestSuggestion.CurrentStock)
            End If

            Return False
        End Function

        Public Shared Function ComputeEffectiveAvailableStock(currentQty As Long, expiringWithinLeadTimeQty As Integer) As Long
            Dim clampedCurrent As Long = Math.Max(0L, currentQty)
            Dim clampedExpiring As Long = Math.Max(0L, CLng(expiringWithinLeadTimeQty))
            Return Math.Max(0L, clampedCurrent - clampedExpiring)
        End Function

        Public Shared Function ComputeDemandDrivenReorderPoint(
            baseMin As Integer,
            avgDailySales As Decimal,
            leadTimeDays As Integer,
            safetyStock As Integer,
            config As ReorderConfig) As Integer

            Dim effectiveMultiplier As Decimal = If(
                config IsNot Nothing AndAlso config.IsSeasonalItem AndAlso config.SeasonalMultiplier > 1.0D,
                config.SeasonalMultiplier,
                1.0D)
            Dim clampedSales As Decimal = Math.Max(0D, avgDailySales)
            Dim clampedLead As Integer = Math.Max(0, leadTimeDays)
            Dim clampedSafety As Integer = Math.Max(0, safetyStock)
            Dim clampedMin As Integer = Math.Max(0, baseMin)

            Dim demandDuringLeadTime As Integer = CInt(Math.Ceiling(clampedSales * CDec(clampedLead) * effectiveMultiplier))
            Dim staticFloor As Integer = CInt(Math.Ceiling(CDec(clampedMin) * effectiveMultiplier))
            Return Math.Max(staticFloor, demandDuringLeadTime + clampedSafety)
        End Function

        Public Shared Function ComputeDemandDrivenSuggestedQuantity(
            netInventoryPosition As Long,
            reorderPoint As Integer,
            avgDailySales As Decimal,
            config As ReorderConfig) As Integer

            Dim clampedNetPos As Integer = CInt(Math.Min(CLng(Integer.MaxValue), Math.Max(0L, netInventoryPosition)))
            If config IsNot Nothing AndAlso config.DefaultOrderQuantity > 0 Then
                Return Math.Max(config.DefaultOrderQuantity, reorderPoint - clampedNetPos)
            End If

            Dim effectiveMultiplier As Decimal = If(
                config IsNot Nothing AndAlso config.IsSeasonalItem AndAlso config.SeasonalMultiplier > 1.0D,
                config.SeasonalMultiplier,
                1.0D)
            Dim clampedSales As Decimal = Math.Max(0D, avgDailySales)
            Dim cycleCover As Integer = CInt(Math.Ceiling(clampedSales * 14D * effectiveMultiplier))
            Dim targetStock As Integer = reorderPoint + cycleCover
            Return Math.Max(1, targetStock - clampedNetPos)
        End Function

        Public Shared Function ComputeDemandDrivenBreakdown(
            productId As Integer,
            productName As String,
            currentQty As Long,
            expiringWithinLeadTimeQty As Integer,
            onOrderQty As Integer,
            avgDailySales As Decimal,
            leadTimeDays As Integer,
            baseMin As Integer,
            config As ReorderConfig) As ReorderCalculationBreakdownDto

            Dim effectiveAvailable As Long = ComputeEffectiveAvailableStock(currentQty, expiringWithinLeadTimeQty)
            Dim clampedOnOrder As Integer = Math.Max(0, onOrderQty)
            Dim netPos As Long = effectiveAvailable + CLng(clampedOnOrder)
            Dim safetyStock As Integer = If(config IsNot Nothing, Math.Max(0, config.SafetyStock), 0)
            Dim effectiveMultiplier As Decimal = If(
                config IsNot Nothing AndAlso config.IsSeasonalItem AndAlso config.SeasonalMultiplier > 1.0D,
                config.SeasonalMultiplier,
                1.0D)

            Dim reorderPoint As Integer = ComputeDemandDrivenReorderPoint(baseMin, avgDailySales, leadTimeDays, safetyStock, config)
            Dim suggestedQty As Integer = ComputeDemandDrivenSuggestedQuantity(netPos, reorderPoint, avgDailySales, config)

            Return New ReorderCalculationBreakdownDto() With {
                .ProductId = productId,
                .ProductName = If(productName, String.Empty),
                .CurrentStock = Math.Max(0L, currentQty),
                .ExpiringWithinLeadTime = Math.Max(0, expiringWithinLeadTimeQty),
                .EffectiveAvailableStock = effectiveAvailable,
                .OnOrderQty = clampedOnOrder,
                .NetInventoryPosition = netPos,
                .AvgDailySales = Math.Max(0D, avgDailySales),
                .LeadTimeDays = Math.Max(0, leadTimeDays),
                .SafetyStock = safetyStock,
                .SeasonalMultiplier = effectiveMultiplier,
                .ReorderPoint = reorderPoint,
                .SuggestedQuantity = suggestedQty,
                .ShouldTrigger = (netPos <= CLng(reorderPoint))
            }
        End Function
    End Class
End Namespace
