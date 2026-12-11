Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms

Namespace Global.VISTA.Shared.UI
    ''' <summary>
    ''' Pure, stateless DPI scaling and WCAG 2.1 contrast calculation helpers.
    ''' </summary>
    Public NotInheritable Class VistaDpiHelper
        Private Sub New()
        End Sub

        Public Shared Function ScalePx(logicalPx As Integer, dpi As Integer) As Integer
            If logicalPx <= 0 Then Return 0
            Dim effectiveDpi As Integer = If(dpi <= 0, 96, dpi)
            Dim scaled As Integer = CInt(Math.Round(logicalPx * (effectiveDpi / 96.0R), MidpointRounding.AwayFromZero))
            Return Math.Max(1, scaled)
        End Function

        Public Shared Function ScalePx(logicalPx As Integer, ctrl As Control) As Integer
            Dim dpi As Integer = If(ctrl IsNot Nothing AndAlso ctrl.DeviceDpi > 0, ctrl.DeviceDpi, 96)
            Return ScalePx(logicalPx, dpi)
        End Function

        Public Shared Function ResolveGridRowHeight(profile As UiDensityProfile, dpi As Integer, fontHeightPx As Integer) As Integer
            Dim baseRow As Integer = If(profile = UiDensityProfile.PosCounter, 34, 30)
            Return Math.Max(ScalePx(baseRow, dpi), fontHeightPx + ScalePx(8, dpi))
        End Function

        Public Shared Function ResolveGridHeaderHeight(profile As UiDensityProfile, dpi As Integer, fontHeightPx As Integer) As Integer
            Dim baseHeader As Integer = If(profile = UiDensityProfile.PosCounter, 34, 32)
            Return Math.Max(ScalePx(baseHeader, dpi), fontHeightPx + ScalePx(10, dpi))
        End Function

        Public Shared Function ComputeContrastRatio(foreground As Color, background As Color) As Double
            Dim l1 As Double = ComputeRelativeLuminance(foreground)
            Dim l2 As Double = ComputeRelativeLuminance(background)
            Dim lighter As Double = Math.Max(l1, l2)
            Dim darker As Double = Math.Min(l1, l2)
            Return (lighter + 0.05R) / (darker + 0.05R)
        End Function

        Public Shared Function MeetsTextContrast(foreground As Color, background As Color) As Boolean
            Return ComputeContrastRatio(foreground, background) >= 4.5R
        End Function

        Public Shared Function MeetsUiContrast(foreground As Color, background As Color) As Boolean
            Return ComputeContrastRatio(foreground, background) >= 3.0R
        End Function

        Private Shared Function ComputeRelativeLuminance(c As Color) As Double
            Dim r As Double = LinearizeChannel(c.R / 255.0R)
            Dim g As Double = LinearizeChannel(c.G / 255.0R)
            Dim b As Double = LinearizeChannel(c.B / 255.0R)
            Return (0.2126R * r) + (0.7152R * g) + (0.0722R * b)
        End Function

        Private Shared Function LinearizeChannel(channel As Double) As Double
            If channel <= 0.04045R Then
                Return channel / 12.92R
            End If
            Return Math.Pow((channel + 0.055R) / 1.055R, 2.4R)
        End Function
    End Class
End Namespace
