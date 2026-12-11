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
    End Class
End Namespace
