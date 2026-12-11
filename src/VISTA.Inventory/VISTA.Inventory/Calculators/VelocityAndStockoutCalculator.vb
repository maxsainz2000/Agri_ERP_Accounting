Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Inventory.Domain

Namespace Calculators
    Public NotInheritable Class VelocityAndStockoutCalculator
        Private Sub New()
        End Sub

        Public Shared Function ComputeVelocity(netPosUnitsSold As Integer, lookbackDays As Integer) As VelocityClassificationResult
            If lookbackDays < 1 Then
                Throw New ArgumentException("Lookback days must be at least 1.", NameOf(lookbackDays))
            End If

            Dim clamped As Integer = Math.Max(0, netPosUnitsSold)
            Dim avgDaily As Decimal = Math.Round(CDec(clamped) / CDec(lookbackDays), 4, MidpointRounding.ToEven)

            Dim tier As VelocityTier
            If avgDaily = 0D Then
                tier = VelocityTier.Dead
            ElseIf avgDaily < 0.5D Then
                tier = VelocityTier.Slow
            ElseIf avgDaily < 2.0D Then
                tier = VelocityTier.Moderate
            Else
                tier = VelocityTier.Fast
            End If

            Return New VelocityClassificationResult() With {
                .AvgDailySales = avgDaily,
                .Tier = tier
            }
        End Function

        Public Shared Function EstimateStockout(
            currentStock As Integer,
            avgDailySales As Decimal,
            manilaToday As DateTime) As StockoutForecastResult

            If currentStock < 0 Then
                Throw New ArgumentException("Current stock cannot be negative.", NameOf(currentStock))
            End If
            If avgDailySales < 0D Then
                Throw New ArgumentException("Average daily sales cannot be negative.", NameOf(avgDailySales))
            End If

            If avgDailySales = 0D Then
                Return New StockoutForecastResult() With {
                    .EstimatedDaysUntilStockout = Nothing,
                    .EstimatedStockoutDate = Nothing,
                    .RiskLevel = StockoutRiskLevel.Ok
                }
            End If

            Dim days As Decimal = Math.Round(CDec(currentStock) / avgDailySales, 1, MidpointRounding.ToEven)
            If days > 3650D Then
                Return New StockoutForecastResult() With {
                    .EstimatedDaysUntilStockout = days,
                    .EstimatedStockoutDate = Nothing,
                    .RiskLevel = StockoutRiskLevel.Ok
                }
            End If

            Dim ceilDays As Integer = CInt(Math.Ceiling(days))
            Dim estDate As DateTime = DateTime.SpecifyKind(manilaToday.Date.AddDays(ceilDays), DateTimeKind.Unspecified)
            Dim risk As StockoutRiskLevel
            If days <= 7.0D Then
                risk = StockoutRiskLevel.Critical
            ElseIf days <= 14.0D Then
                risk = StockoutRiskLevel.Warning
            Else
                risk = StockoutRiskLevel.Ok
            End If

            Return New StockoutForecastResult() With {
                .EstimatedDaysUntilStockout = days,
                .EstimatedStockoutDate = estDate,
                .RiskLevel = risk
            }
        End Function
    End Class
End Namespace
