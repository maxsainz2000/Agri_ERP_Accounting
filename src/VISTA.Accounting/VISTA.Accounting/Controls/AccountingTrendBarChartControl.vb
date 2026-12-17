Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Shared.UI

Public NotInheritable Class AccountingTrendChartLayout
    Public Property TitleRect As Rectangle
    Public Property LegendRect As Rectangle
    Public Property PlotRect As Rectangle
    Public Property XAxisRect As Rectangle
    Public Property YAxisLabelWidth As Integer
    Public Property SlotWidth As Integer
    Public Property BarWidth As Integer
End Class

Public Structure NiceYAxisScale
    Public ReadOnly Ceiling As Decimal
    Public ReadOnly StepValue As Decimal
    Public ReadOnly Ticks As IReadOnlyList(Of Decimal)

    Public Sub New(ceiling As Decimal, stepValue As Decimal, ticks As IReadOnlyList(Of Decimal))
        Me.Ceiling = ceiling
        Me.StepValue = stepValue
        Me.Ticks = ticks
    End Sub
End Structure

Public Class AccountingTrendBarChartControl
    Private _points As IReadOnlyList(Of SixMonthTrendPointDto) = Array.Empty(Of SixMonthTrendPointDto)()

    Public Sub New()
        InitializeComponent()
        DoubleBuffered = True
        ResizeRedraw = True
        BackColor = UiThemePalette.Surface
    End Sub

    Public Sub SetData(points As IReadOnlyList(Of SixMonthTrendPointDto))
        _points = If(points, Array.Empty(Of SixMonthTrendPointDto)())
        Invalidate()
    End Sub

    Public Shared Function ComputeChartLayout(
        bounds As Size,
        dpi As Integer,
        pointCount As Integer,
        titleHeightPx As Integer,
        legendHeightPx As Integer,
        captionHeightPx As Integer) As AccountingTrendChartLayout

        Dim effectiveDpi As Integer = If(dpi > 0, dpi, 96)
        Dim padX As Integer = VistaDpiHelper.ScalePx(12, effectiveDpi)
        Dim padTop As Integer = VistaDpiHelper.ScalePx(8, effectiveDpi)
        Dim padBottom As Integer = VistaDpiHelper.ScalePx(8, effectiveDpi)
        Dim gapTitleLegend As Integer = VistaDpiHelper.ScalePx(4, effectiveDpi)
        Dim gapLegendPlot As Integer = VistaDpiHelper.ScalePx(8, effectiveDpi)
        Dim gapPlotXAxis As Integer = VistaDpiHelper.ScalePx(4, effectiveDpi)
        Dim yAxisW As Integer = VistaDpiHelper.ScalePx(62, effectiveDpi)

        Dim safeW As Integer = Math.Max(padX * 2 + yAxisW + 40, bounds.Width)
        Dim contentW As Integer = Math.Max(40, safeW - (padX * 2))

        Dim safeTitleH As Integer = Math.Max(14, titleHeightPx)
        Dim safeLegendH As Integer = Math.Max(14, legendHeightPx)
        Dim safeCaptionH As Integer = Math.Max(12, captionHeightPx)

        Dim titleRect As New Rectangle(padX, padTop, contentW, safeTitleH)
        Dim legendY As Integer = titleRect.Bottom + gapTitleLegend
        Dim legendRect As New Rectangle(padX, legendY, contentW, safeLegendH)

        Dim plotTop As Integer = legendRect.Bottom + gapLegendPlot
        Dim xAxisY As Integer = Math.Max(plotTop + VistaDpiHelper.ScalePx(36, effectiveDpi) + gapPlotXAxis, bounds.Height - padBottom - safeCaptionH)
        Dim plotHeight As Integer = Math.Max(VistaDpiHelper.ScalePx(36, effectiveDpi), xAxisY - gapPlotXAxis - plotTop)
        Dim plotLeft As Integer = padX + yAxisW
        Dim plotWidth As Integer = Math.Max(60, safeW - padX - plotLeft)

        Dim plotRect As New Rectangle(plotLeft, plotTop, plotWidth, plotHeight)
        Dim xAxisRect As New Rectangle(plotLeft, plotRect.Bottom + gapPlotXAxis, plotWidth, safeCaptionH)

        Dim slotW As Integer = 0
        Dim barW As Integer = 0
        If pointCount > 0 Then
            slotW = Math.Max(16, plotWidth \ pointCount)
            Dim slotPad As Integer = VistaDpiHelper.ScalePx(14, effectiveDpi)
            Dim maxBar As Integer = VistaDpiHelper.ScalePx(20, effectiveDpi)
            barW = Math.Max(4, Math.Min(maxBar, (slotW - slotPad) \ 3))
        End If

        Return New AccountingTrendChartLayout() With {
            .TitleRect = titleRect,
            .LegendRect = legendRect,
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
        g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias

        Using borderPen As New Pen(UiThemePalette.Border, 1.0F)
            g.DrawRectangle(borderPen, 0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1))
        End Using

        Dim dpi As Integer = If(DeviceDpi > 0, DeviceDpi, 96)
        Dim titleH As Integer = UiThemePalette.HeaderFont.Height
        Dim legendH As Integer = UiThemePalette.CaptionFont.Height
        Dim captionH As Integer = UiThemePalette.CaptionFont.Height

        Dim layout As AccountingTrendChartLayout = ComputeChartLayout(ClientSize, dpi, _points.Count, titleH, legendH, captionH)

        Using titleBrush As New SolidBrush(UiThemePalette.Text)
            g.DrawString("6-Month Revenue, COGS & Gross Profit (₱)", UiThemePalette.HeaderFont, titleBrush, layout.TitleRect.X, layout.TitleRect.Y)
        End Using

        Dim swatchSize As Integer = VistaDpiHelper.ScalePx(10, dpi)
        Dim swatchGap As Integer = VistaDpiHelper.ScalePx(4, dpi)
        Dim itemGap As Integer = VistaDpiHelper.ScalePx(16, dpi)
        Dim curX As Integer = layout.LegendRect.X
        curX = DrawLegendItem(g, curX, layout.LegendRect.Y, swatchSize, swatchGap, itemGap, UiThemePalette.Primary, "Revenue")
        curX = DrawLegendItem(g, curX, layout.LegendRect.Y, swatchSize, swatchGap, itemGap, UiThemePalette.Warning, "COGS")
        DrawLegendItem(g, curX, layout.LegendRect.Y, swatchSize, swatchGap, itemGap, UiThemePalette.PrimaryHover, "Profit")

        If _points.Count = 0 Then
            Using mutedBrush As New SolidBrush(UiThemePalette.Muted)
                g.DrawString("No 6-month trend data available.", UiThemePalette.BodyFont, mutedBrush, layout.PlotRect.X, layout.PlotRect.Y + VistaDpiHelper.ScalePx(8, dpi))
            End Using
            Return
        End If

        Dim rawMax As Decimal = 0D
        For Each pt As SixMonthTrendPointDto In _points
            rawMax = Math.Max(rawMax, Math.Max(pt.NetSalesExVat, Math.Max(pt.TotalCOGS, Math.Max(0D, pt.GrossProfit))))
        Next
        Dim yAxis As NiceYAxisScale = ComputeNiceYAxis(rawMax)

        Using axisPen As New Pen(UiThemePalette.Border),
              gridPen As New Pen(UiThemePalette.InfoBg),
              revBrush As New SolidBrush(UiThemePalette.Primary),
              cogsBrush As New SolidBrush(UiThemePalette.Warning),
              profBrush As New SolidBrush(UiThemePalette.PrimaryHover),
              textBrush As New SolidBrush(UiThemePalette.Muted)

            Dim baseY As Integer = layout.PlotRect.Bottom
            Dim yLabelLeft As Integer = VistaDpiHelper.ScalePx(6, dpi)
            Dim yLabelW As Integer = Math.Max(20, layout.PlotRect.Left - yLabelLeft - VistaDpiHelper.ScalePx(4, dpi))
            Using fmt As New StringFormat() With {.Alignment = StringAlignment.Far}
                For Each tick As Decimal In yAxis.Ticks
                    Dim ratio As Decimal = If(yAxis.Ceiling <= 0D, 0D, tick / yAxis.Ceiling)
                    Dim tickY As Integer = baseY - CInt(Math.Round(ratio * CDec(layout.PlotRect.Height), MidpointRounding.ToEven))
                    If tick > 0D Then
                        g.DrawLine(gridPen, layout.PlotRect.Left, tickY, layout.PlotRect.Right, tickY)
                    End If
                    Dim labelTop As Integer = If(tick = 0D, baseY - captionH, Math.Max(layout.PlotRect.Top - 2, tickY - (captionH \ 2)))
                    g.DrawString($"₱{tick:N0}", UiThemePalette.CaptionFont, textBrush, New RectangleF(yLabelLeft, labelTop, yLabelW, captionH + 2), fmt)
                Next
            End Using

            g.DrawLine(axisPen, layout.PlotRect.Left, layout.PlotRect.Top, layout.PlotRect.Left, baseY)
            g.DrawLine(axisPen, layout.PlotRect.Left, baseY, layout.PlotRect.Right, baseY)

            Dim barGap As Integer = VistaDpiHelper.ScalePx(2, dpi)
            Dim slotPadLeft As Integer = VistaDpiHelper.ScalePx(6, dpi)

            For i As Integer = 0 To _points.Count - 1
                Dim pt As SixMonthTrendPointDto = _points(i)
                Dim slotX As Integer = layout.PlotRect.Left + (i * layout.SlotWidth) + slotPadLeft

                DrawBar(g, revBrush, slotX, baseY, layout.PlotRect.Height, layout.BarWidth, pt.NetSalesExVat, yAxis.Ceiling)
                DrawBar(g, cogsBrush, slotX + layout.BarWidth + barGap, baseY, layout.PlotRect.Height, layout.BarWidth, pt.TotalCOGS, yAxis.Ceiling)
                DrawBar(g, profBrush, slotX + (layout.BarWidth + barGap) * 2, baseY, layout.PlotRect.Height, layout.BarWidth, Math.Max(0D, pt.GrossProfit), yAxis.Ceiling)

                g.DrawString(pt.PeriodLabel, UiThemePalette.CaptionFont, textBrush, slotX, layout.XAxisRect.Y)
            Next
        End Using
    End Sub

    Public Shared Function ComputeNiceYAxis(rawMax As Decimal) As NiceYAxisScale
        If rawMax <= 0D Then
            Return New NiceYAxisScale(100D, 50D, New Decimal() {0D, 50D, 100D})
        End If

        Dim roughStep As Decimal = rawMax / 3D
        Dim magnitude As Decimal = 1D
        While magnitude * 10D <= roughStep
            magnitude *= 10D
        End While

        Dim niceStep As Decimal = 10D * magnitude
        For Each mult As Decimal In New Decimal() {1D, 2D, 2.5D, 5D, 10D}
            Dim candidate As Decimal = mult * magnitude
            If candidate >= roughStep Then
                niceStep = candidate
                Exit For
            End If
        Next

        Dim tickCount As Integer = Math.Max(1, CInt(Math.Ceiling(rawMax / niceStep)))
        Dim ceiling As Decimal = niceStep * CDec(tickCount)
        Dim ticks As New List(Of Decimal)(tickCount + 1)
        For i As Integer = 0 To tickCount
            ticks.Add(niceStep * CDec(i))
        Next
        Return New NiceYAxisScale(ceiling, niceStep, ticks)
    End Function

    Private Shared Function DrawLegendItem(
        g As Graphics,
        x As Integer,
        y As Integer,
        swatchSize As Integer,
        swatchGap As Integer,
        itemGap As Integer,
        c As Color,
        text As String) As Integer

        Dim swatchY As Integer = y + Math.Max(1, (UiThemePalette.CaptionFont.Height - swatchSize) \ 2)
        Using b As New SolidBrush(c), tb As New SolidBrush(UiThemePalette.Muted)
            g.FillRectangle(b, x, swatchY, swatchSize, swatchSize)
            g.DrawString(text, UiThemePalette.CaptionFont, tb, x + swatchSize + swatchGap, y)
        End Using
        Dim textW As Integer = TextRenderer.MeasureText(text, UiThemePalette.CaptionFont, Size.Empty, TextFormatFlags.NoPrefix).Width
        Return x + swatchSize + swatchGap + textW + itemGap
    End Function

    Private Shared Sub DrawBar(
        g As Graphics,
        brush As Brush,
        x As Integer,
        baseY As Integer,
        chartHeight As Integer,
        barWidth As Integer,
        val As Decimal,
        maxVal As Decimal)

        If val <= 0D OrElse maxVal <= 0D Then Return
        Dim ratio As Decimal = Math.Min(1D, val / maxVal)
        Dim h As Integer = Math.Max(2, CInt(Math.Round(ratio * chartHeight, MidpointRounding.ToEven)))
        g.FillRectangle(brush, x, baseY - h, barWidth, h)
    End Sub
End Class
