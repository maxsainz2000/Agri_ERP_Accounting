Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Shared.UI

Public NotInheritable Class SpendChartLayout
    Public Property TitleRect As Rectangle
    Public Property PlotRect As Rectangle
    Public Property XAxisRect As Rectangle
    Public Property YAxisLabelWidth As Integer
    Public Property SlotWidth As Integer
    Public Property BarWidth As Integer
End Class

Public Class SpendBarChartControl
    Inherits UserControl

    Private _points As IReadOnlyList(Of MonthlySpendPointDto) = Array.Empty(Of MonthlySpendPointDto)()

    Public Sub New()
        InitializeComponent()
        DoubleBuffered = True
        ResizeRedraw = True
        BackColor = UiThemePalette.Surface
    End Sub

    Public Sub SetData(points As IReadOnlyList(Of MonthlySpendPointDto))
        _points = If(points, Array.Empty(Of MonthlySpendPointDto)())
        Invalidate()
    End Sub

    Public Shared Function ComputeChartLayout(
        bounds As Size,
        dpi As Integer,
        pointCount As Integer,
        titleHeightPx As Integer,
        captionHeightPx As Integer) As SpendChartLayout

        Dim effectiveDpi As Integer = If(dpi > 0, dpi, 96)
        Dim padX As Integer = VistaDpiHelper.ScalePx(12, effectiveDpi)
        Dim padTop As Integer = VistaDpiHelper.ScalePx(8, effectiveDpi)
        Dim padBottom As Integer = VistaDpiHelper.ScalePx(8, effectiveDpi)
        Dim gapTitlePlot As Integer = VistaDpiHelper.ScalePx(10, effectiveDpi)
        Dim gapPlotXAxis As Integer = VistaDpiHelper.ScalePx(6, effectiveDpi)
        Dim yAxisW As Integer = VistaDpiHelper.ScalePx(68, effectiveDpi)

        Dim safeW As Integer = Math.Max(padX * 2 + yAxisW + 40, bounds.Width)
        Dim contentW As Integer = Math.Max(40, safeW - (padX * 2))

        Dim safeTitleH As Integer = Math.Max(14, titleHeightPx)
        Dim safeCaptionH As Integer = Math.Max(12, captionHeightPx)

        Dim titleRect As New Rectangle(padX, padTop, contentW, safeTitleH)
        Dim plotTop As Integer = titleRect.Bottom + gapTitlePlot
        Dim minPlotH As Integer = VistaDpiHelper.ScalePx(36, effectiveDpi)
        Dim xAxisY As Integer = Math.Max(plotTop + minPlotH + gapPlotXAxis, bounds.Height - padBottom - safeCaptionH)
        Dim plotHeight As Integer = Math.Max(minPlotH, xAxisY - gapPlotXAxis - plotTop)
        Dim plotLeft As Integer = padX + yAxisW
        Dim plotWidth As Integer = Math.Max(60, safeW - padX - plotLeft)

        Dim plotRect As New Rectangle(plotLeft, plotTop, plotWidth, plotHeight)
        Dim xAxisRect As New Rectangle(plotLeft, plotRect.Bottom + gapPlotXAxis, plotWidth, safeCaptionH)

        Dim slotW As Integer = 0
        Dim barW As Integer = 0
        If pointCount > 0 Then
            slotW = Math.Max(16, plotWidth \ pointCount)
            Dim maxBar As Integer = VistaDpiHelper.ScalePx(42, effectiveDpi)
            Dim minBar As Integer = VistaDpiHelper.ScalePx(10, effectiveDpi)
            barW = Math.Max(minBar, Math.Min(maxBar, CInt(Math.Floor(slotW * 0.52))))
        End If

        Return New SpendChartLayout() With {
            .TitleRect = titleRect,
            .PlotRect = plotRect,
            .XAxisRect = xAxisRect,
            .YAxisLabelWidth = yAxisW,
            .SlotWidth = slotW,
            .BarWidth = barW
        }
    End Function

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)
        Dim g As Graphics = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        g.Clear(UiThemePalette.Surface)

        Using borderPen As New Pen(UiThemePalette.Border, 1.0F)
            g.DrawRectangle(borderPen, 0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1))
        End Using

        Dim dpi As Integer = If(DeviceDpi > 0, DeviceDpi, 96)
        Dim titleH As Integer = UiThemePalette.HeaderFont.Height
        Dim captionH As Integer = UiThemePalette.CaptionFont.Height
        Dim layout As SpendChartLayout = ComputeChartLayout(ClientSize, dpi, _points.Count, titleH, captionH)

        Using titleBrush As New SolidBrush(UiThemePalette.Text)
            g.DrawString("6-Month Purchasing Spend (Manila)", UiThemePalette.HeaderFont, titleBrush, layout.TitleRect.X, layout.TitleRect.Y)
        End Using

        If _points.Count = 0 Then
            Using mutedBrush As New SolidBrush(UiThemePalette.Muted)
                g.DrawString("No spend data available.", UiThemePalette.BodyFont, mutedBrush, layout.PlotRect.X, layout.PlotRect.Y + VistaDpiHelper.ScalePx(8, dpi))
            End Using
            Return
        End If

        Dim maxSpend As Decimal = _points.Max(Function(p) p.TotalSpend)
        If maxSpend <= 0D Then maxSpend = 1000D

        Using gridPen As New Pen(UiThemePalette.InfoBg, 1.0F),
              axisBrush As New SolidBrush(UiThemePalette.Muted),
              barBrush As New SolidBrush(UiThemePalette.Primary),
              labelBrush As New SolidBrush(UiThemePalette.Text),
              yFmt As New StringFormat() With {.Alignment = StringAlignment.Far, .LineAlignment = StringAlignment.Center},
              xFmt As New StringFormat() With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Near}

            Dim yLabelLeft As Integer = VistaDpiHelper.ScalePx(6, dpi)
            Dim yLabelW As Integer = Math.Max(20, layout.PlotRect.Left - yLabelLeft - VistaDpiHelper.ScalePx(6, dpi))
            For stepIdx As Integer = 0 To 4
                Dim ratio As Single = CSng(stepIdx) / 4.0F
                Dim y As Integer = layout.PlotRect.Bottom - CInt(Math.Round(ratio * layout.PlotRect.Height, MidpointRounding.ToEven))
                g.DrawLine(gridPen, layout.PlotRect.Left, y, layout.PlotRect.Right, y)
                Dim tickVal As Decimal = maxSpend * CDec(ratio)
                Dim tickLabel As String = $"₱{tickVal:N0}"
                g.DrawString(tickLabel, UiThemePalette.CaptionFont, axisBrush, New RectangleF(yLabelLeft, y - (captionH / 2.0F) - 1.0F, yLabelW, captionH + 4.0F), yFmt)
            Next

            For i As Integer = 0 To _points.Count - 1
                Dim pt As MonthlySpendPointDto = _points(i)
                Dim ratio As Decimal = Math.Min(1D, Math.Max(0D, pt.TotalSpend / maxSpend))
                Dim barH As Integer = Math.Max(2, CInt(Math.Round(ratio * layout.PlotRect.Height, MidpointRounding.ToEven)))
                Dim slotLeft As Integer = layout.PlotRect.Left + (i * layout.SlotWidth)
                Dim x As Integer = slotLeft + ((layout.SlotWidth - layout.BarWidth) \ 2)
                Dim y As Integer = layout.PlotRect.Bottom - barH
                g.FillRectangle(barBrush, x, y, layout.BarWidth, barH)

                g.DrawString(pt.MonthLabel, UiThemePalette.CaptionFont, labelBrush, New RectangleF(slotLeft, layout.XAxisRect.Y, layout.SlotWidth, layout.XAxisRect.Height + 2.0F), xFmt)
            Next
        End Using
    End Sub
End Class
