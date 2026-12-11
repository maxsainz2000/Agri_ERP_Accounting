Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Shared.UI

Public Class InsightBannerControl
    Public Sub New()
        InitializeComponent()
        ApplyTheme()
        UpdatePreferredHeight()
    End Sub

    Public Sub SetInsight(title As String, summaryText As String)
        lblTitle.Text = If(String.IsNullOrWhiteSpace(title), "What This Means", title)
        lblSummary.Text = If(String.IsNullOrWhiteSpace(summaryText), "No financial summary available yet.", summaryText)
        UpdatePreferredHeight()
    End Sub

    Protected Overrides Sub OnSizeChanged(e As EventArgs)
        MyBase.OnSizeChanged(e)
        UpdatePreferredHeight()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.SelectionTint
        pnlCard.AccentColor = UiThemePalette.Primary
        pnlCard.CardPaddingLogical = 10
        pnlCard.BackColor = UiThemePalette.SelectionTint
        tlpBody.BackColor = UiThemePalette.SelectionTint
        lblTitle.Font = UiThemePalette.HeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblSummary.Font = UiThemePalette.BodyFont
        lblSummary.ForeColor = UiThemePalette.Text
    End Sub

    Private Sub UpdatePreferredHeight()
        If IsDisposed Then Return
        Dim innerW As Integer = Math.Max(160, ClientSize.Width - pnlCard.Padding.Horizontal - 6)
        If lblSummary.MaximumSize.Width <> innerW Then
            lblSummary.MaximumSize = New Size(innerW, 0)
        End If
        Dim titleH As Integer = lblTitle.GetPreferredSize(New Size(innerW, 0)).Height + lblTitle.Margin.Vertical
        Dim summaryH As Integer = lblSummary.GetPreferredSize(New Size(innerW, 0)).Height + lblSummary.Margin.Vertical
        Dim minH As Integer = VistaDpiHelper.ScalePx(62, Me)
        Dim neededH As Integer = Math.Max(minH, pnlCard.Padding.Vertical + titleH + summaryH + VistaDpiHelper.ScalePx(8, Me))
        If Height <> neededH Then
            Height = neededH
        End If
    End Sub
End Class
