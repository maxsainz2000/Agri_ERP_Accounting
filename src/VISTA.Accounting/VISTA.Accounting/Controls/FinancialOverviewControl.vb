Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Globalization
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class FinancialOverviewControl
    Implements IAccountingModuleControl

    Private ReadOnly _dashboardService As FinancialDashboardService
    Private ReadOnly _isOnlineProvider As Func(Of Boolean)
    Private _loadCts As CancellationTokenSource
    Private _autoRefreshTimer As System.Windows.Forms.Timer
    Private _isRefreshing As Boolean

    Public Sub New(
        dashboardService As FinancialDashboardService,
        Optional isOnlineProvider As Func(Of Boolean) = Nothing)

        InitializeComponent()
        _dashboardService = dashboardService
        _isOnlineProvider = If(isOnlineProvider, Function() True)
        ApplyTheme()
        ConfigureTopProductsGrid()
        InitializeAutoRefreshTimer()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        lblTitle.Font = UiThemePalette.TitleFont
        lblTitle.ForeColor = UiThemePalette.Text
        lblPeriodBanner.Font = UiThemePalette.HeaderFont
        lblPeriodBanner.BackColor = UiThemePalette.SuccessBg
        lblPeriodBanner.ForeColor = UiThemePalette.SuccessText
        lblPeriodBanner.Margin = New Padding(0)

        For Each card As VistaCardPanel In {pnlCard1, pnlCard2, pnlCard3, pnlCard4, pnlCard5, pnlCard6}
            card.CardPaddingLogical = 8
        Next
        pnlCard1.AccentColor = UiThemePalette.Primary
        pnlCard2.AccentColor = UiThemePalette.PrimaryHover
        pnlCard3.AccentColor = UiThemePalette.Success
        pnlCard4.AccentColor = UiThemePalette.Warning
        pnlCard5.AccentColor = UiThemePalette.Warning
        pnlCard6.AccentColor = UiThemePalette.Primary

        pnlTopProducts.CardPaddingLogical = 10
        pnlAlerts.CardPaddingLogical = 10

        For Each hdr As Label In {lblKpi1Title, lblKpi2Title, lblKpi3Title, lblKpi4Title, lblKpi5Title, lblKpi6Title}
            hdr.Font = UiThemePalette.CaptionFont
            hdr.ForeColor = UiThemePalette.Muted
        Next
        For Each subLbl As Label In {lblKpi1Sub, lblKpi2Sub, lblKpi3Sub, lblKpi4Sub, lblKpi5Sub, lblKpi6Sub}
            subLbl.Font = UiThemePalette.CaptionFont
            subLbl.ForeColor = UiThemePalette.Muted
        Next
        For Each valLbl As Label In {lblKpi1Val, lblKpi2Val, lblKpi3Val, lblKpi4Val, lblKpi5Val, lblKpi6Val}
            valLbl.Font = UiThemePalette.TitleFont
            valLbl.ForeColor = UiThemePalette.Text
        Next

        lblTopTitle.Font = UiThemePalette.SectionHeaderFont
        lblTopTitle.ForeColor = UiThemePalette.Text
        lblAlertsTitle.Font = UiThemePalette.SectionHeaderFont
        lblAlertsTitle.ForeColor = UiThemePalette.Text
        lstAlerts.ItemHeight = VistaDpiHelper.ScalePx(24, Me)
        lstAlerts.BackColor = UiThemePalette.Surface
    End Sub

    Private Sub ConfigureTopProductsGrid()
        dgvTopProducts.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvTopProducts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvTopProducts.Columns.Clear()

        Dim colProd = dgvTopProducts.AddNotSortableColumn("colProduct", "Top Product", 100, VistaColumnKind.EllipsizableText)
        colProd.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProd.MinimumWidth = VistaDpiHelper.ScalePx(120, Me)

        Dim colQty = dgvTopProducts.AddNotSortableColumn("colQty", "Qty", 56, VistaColumnKind.CriticalData)
        colQty.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colQty.Width = VistaDpiHelper.ScalePx(56, Me)
        colQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colQty.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colRev = dgvTopProducts.AddNotSortableColumn("colRev", "Revenue", 112, VistaColumnKind.CriticalData)
        colRev.ApplyCurrencyColumn()
        colRev.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colRev.Width = VistaDpiHelper.ScalePx(112, Me)
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
    End Sub

    Public Async Function ReloadAsync(ct As CancellationToken) As Task Implements IAccountingModuleControl.ReloadAsync
        If _dashboardService Is Nothing Then Return
        CancelPendingRefresh()
        _loadCts = CancellationTokenSource.CreateLinkedTokenSource(ct)
        Dim token As CancellationToken = _loadCts.Token
        _isRefreshing = True

        Try
            Dim dto As FinancialOverviewDto = Await _dashboardService.GetFinancialOverviewAsync(token)
            If IsDisposed OrElse token.IsCancellationRequested Then Return
            BindDto(dto)
        Catch ex As OperationCanceledException
        Catch ex As ObjectDisposedException
        Finally
            _isRefreshing = False
        End Try
    End Function

    Private Sub InitializeAutoRefreshTimer()
        If UiPreviewContext.IsPreviewMode OrElse _dashboardService Is Nothing Then Return
        _autoRefreshTimer = New System.Windows.Forms.Timer() With {.Interval = 60000}
        AddHandler _autoRefreshTimer.Tick, AddressOf OnAutoRefreshTick
        _autoRefreshTimer.Start()
    End Sub

    Private Sub StopAutoRefreshTimer()
        If _autoRefreshTimer IsNot Nothing Then
            RemoveHandler _autoRefreshTimer.Tick, AddressOf OnAutoRefreshTick
            _autoRefreshTimer.Stop()
            _autoRefreshTimer.Dispose()
            _autoRefreshTimer = Nothing
        End If
    End Sub

    Protected Overrides Sub OnHandleDestroyed(e As EventArgs)
        StopAutoRefreshTimer()
        CancelPendingRefresh()
        MyBase.OnHandleDestroyed(e)
    End Sub

    Private Async Sub OnAutoRefreshTick(sender As Object, e As EventArgs)
        If IsDisposed OrElse Not Visible OrElse _isRefreshing Then Return
        If Not SessionContext.IsAuthenticated OrElse Not _isOnlineProvider() Then Return
        Await ReloadAsync(CancellationToken.None)
    End Sub

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
        If _loadCts IsNot Nothing Then
            _loadCts.Cancel()
            _loadCts.Dispose()
            _loadCts = Nothing
        End If
    End Sub

    Private Sub BindDto(dto As FinancialOverviewDto)
        lblTitle.Text = $"Financial Overview — {dto.PeriodLabel}"
        Dim effectiveRate As Decimal = If(dto.ActiveTaxRate > 0D, dto.ActiveTaxRate, If(dto.IsVatRegistered, 0.12D, 0.03D))
        Dim rateLabel As String = (effectiveRate * 100D).ToString("0.##", CultureInfo.InvariantCulture)
        Dim taxLabel As String = If(dto.IsVatRegistered, $"VAT ({rateLabel}%)", $"Non-VAT ({rateLabel}%)")
        lblPeriodBanner.Text = If(
            dto.CurrentPeriodIsClosed,
            $"Period: CLOSED | {taxLabel}",
            $"Period: OPEN | {taxLabel}")
        lblPeriodBanner.BackColor = If(dto.CurrentPeriodIsClosed, UiThemePalette.WarningBg, UiThemePalette.SuccessBg)
        lblPeriodBanner.ForeColor = If(dto.CurrentPeriodIsClosed, UiThemePalette.WarningText, UiThemePalette.SuccessText)

        insightBanner.SetInsight("What This Means", dto.PlainLanguageSummary)

        lblKpi1Val.Text = AccountingShellHelper.FormatSignedPeso(dto.NetSalesExVat)
        lblKpi1Sub.Text = $"Today Gross: {AccountingShellHelper.FormatSignedPeso(dto.TodayGrossSales)}"

        Dim marginPct As Decimal = If(dto.NetSalesExVat = 0D, 0D, Math.Round((dto.GrossMargin / dto.NetSalesExVat) * 100D, 2, MidpointRounding.ToEven))
        lblKpi2Val.Text = AccountingShellHelper.FormatSignedPeso(dto.GrossMargin)
        lblKpi2Sub.Text = $"{marginPct:N2}% margin · YTD Sales: {AccountingShellHelper.FormatSignedPeso(dto.YtdGrossSales)}"

        lblKpi3Val.Text = AccountingShellHelper.FormatSignedPeso(dto.NetIncome)
        lblKpi3Val.ForeColor = If(dto.NetIncome < 0D, UiThemePalette.DangerText, UiThemePalette.Text)
        lblKpi3Sub.Text = $"Total Expenses: {AccountingShellHelper.FormatSignedPeso(dto.ShrinkageExpenses + dto.OperatingExpenses)}"

        pnlCard4.AccentColor = AccountingShellHelper.ResolveCategorySeverityAccent(dto.Alerts, UiThemePalette.Success, "OverdueAr")
        lblKpi4Val.Text = AccountingShellHelper.FormatSignedPeso(dto.TotalArBalance)
        lblKpi4Sub.Text = $"{dto.OverdueArCount} overdue (30d+)"

        pnlCard5.AccentColor = AccountingShellHelper.ResolveCategorySeverityAccent(dto.Alerts, UiThemePalette.Success, "OverdueAp", "ApproachingApDue")
        lblKpi5Val.Text = AccountingShellHelper.FormatSignedPeso(dto.TotalApBalance)
        lblKpi5Sub.Text = $"{dto.OverdueApCount} overdue | {dto.ApproachingApDueCount} due <= 7d"

        lblKpi6Title.Text = $"Live BIR Tax ({dto.PreviewTaxFormLabel})"
        lblKpi6Val.Text = AccountingShellHelper.FormatSignedPeso(dto.PreviewTaxPayable)
        lblKpi6Sub.Text = If(dto.IsVatRegistered, "Monthly 2550M estimate", "Quarterly 2551Q estimate")

        trendChart.SetData(dto.SixMonthTrend)

        dgvTopProducts.Rows.Clear()
        For Each prod As TopProductSalesRowDto In dto.TopProducts
            dgvTopProducts.Rows.Add(prod.ProductName, prod.QuantitySold, prod.TotalRevenue)
        Next

        Dim totalAlerts As Integer = dto.Alerts.Count
        Dim criticalAlerts As Integer = AccountingShellHelper.CountCriticalAlerts(dto.Alerts)
        lblAlertsTitle.Text = If(totalAlerts = 0,
            "Automated Early-Warning Alerts (0)",
            If(criticalAlerts > 0,
                $"Automated Early-Warning Alerts ({totalAlerts} — {criticalAlerts} Critical)",
                $"Automated Early-Warning Alerts ({totalAlerts})"))

        lstAlerts.Items.Clear()
        If dto.Alerts.Count = 0 Then
            lstAlerts.Items.Add(New AlertListItem("OK", "[OK] No urgent financial or BIR compliance warnings."))
        Else
            For Each al As FinancialAlertDto In dto.Alerts
                lstAlerts.Items.Add(New AlertListItem(al.Severity, $"[{al.Severity.ToUpperInvariant()}] {al.Title}: {al.Message}"))
            Next
        End If
    End Sub

    Private Sub lstAlerts_DrawItem(sender As Object, e As DrawItemEventArgs) Handles lstAlerts.DrawItem
        If e.Index < 0 OrElse e.Index >= lstAlerts.Items.Count Then Return

        Dim item As AlertListItem = TryCast(lstAlerts.Items(e.Index), AlertListItem)
        Dim text As String = If(item IsNot Nothing, item.DisplayText, Convert.ToString(lstAlerts.Items(e.Index)))
        Dim severity As String = If(item IsNot Nothing, item.Severity, "Info")

        Dim accentColor As Color = AccountingShellHelper.ResolveSeverityAccent(severity)
        Dim textColor As Color = ResolveSeverityTextColor(severity)
        Dim bgColor As Color = If((e.State And DrawItemState.Selected) = DrawItemState.Selected, UiThemePalette.SelectionTint, UiThemePalette.Surface)
        Using bgBrush As New SolidBrush(bgColor), accentBrush As New SolidBrush(accentColor)
            e.Graphics.FillRectangle(bgBrush, e.Bounds)
            e.Graphics.FillRectangle(accentBrush, New Rectangle(e.Bounds.Left + 2, e.Bounds.Top + 3, 4, Math.Max(4, e.Bounds.Height - 6)))
        End Using

        Dim textRect As New Rectangle(e.Bounds.Left + 10, e.Bounds.Top, Math.Max(10, e.Bounds.Width - 12), e.Bounds.Height)
        TextRenderer.DrawText(
            e.Graphics,
            text,
            UiThemePalette.BodyFont,
            textRect,
            textColor,
            TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
    End Sub

    Private Shared Function ResolveSeverityTextColor(severity As String) As Color
        If String.Equals(severity, "Critical", StringComparison.OrdinalIgnoreCase) Then Return UiThemePalette.DangerText
        If String.Equals(severity, "Warning", StringComparison.OrdinalIgnoreCase) Then Return UiThemePalette.WarningText
        If String.Equals(severity, "OK", StringComparison.OrdinalIgnoreCase) Then Return UiThemePalette.SuccessText
        Return UiThemePalette.Text
    End Function

    Private NotInheritable Class AlertListItem
        Public ReadOnly Severity As String
        Public ReadOnly DisplayText As String

        Public Sub New(sev As String, text As String)
            Severity = sev
            DisplayText = text
        End Sub

        Public Overrides Function ToString() As String
            Return DisplayText
        End Function
    End Class
End Class
