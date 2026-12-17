Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Services
Imports VISTA.Shared.UI

Public Class OwnerDashboardControl
    Implements IAccountingModuleControl

    Private ReadOnly _dashboardService As FinancialDashboardService
    Private _loadCts As CancellationTokenSource

    Public Sub New(dashboardService As FinancialDashboardService)
        InitializeComponent()
        _dashboardService = dashboardService
        ApplyTheme()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        lblHeader.Font = UiThemePalette.TitleFont
        lblHeader.ForeColor = UiThemePalette.Text
        lblAsOf.Font = UiThemePalette.CaptionFont
        lblAsOf.ForeColor = UiThemePalette.Muted
        VistaControlStyling.StylePrimaryButton(btnRefresh, UiDensityProfile.ErpOperational)

        pnlPur.AccentColor = UiThemePalette.Warning
        pnlInv.AccentColor = UiThemePalette.Primary
        pnlSales.AccentColor = UiThemePalette.Success
        pnlAcc.AccentColor = UiThemePalette.PrimaryHover

        For Each lbl As Label In {lblPurTitle, lblInvTitle, lblSalesTitle, lblAccTitle}
            lbl.Font = UiThemePalette.SectionHeaderFont
            lbl.ForeColor = UiThemePalette.Primary
        Next
        For Each headline As Label In {lblPurHeadline, lblInvHeadline, lblSalesHeadline, lblAccHeadline}
            headline.Font = UiThemePalette.KpiValueFont
            headline.ForeColor = UiThemePalette.Text
        Next
        For Each body As Label In {lblPurBody, lblInvBody, lblSalesBody, lblAccBody}
            body.Font = UiThemePalette.BodyFont
            body.ForeColor = UiThemePalette.Muted
        Next

        pnlAlertBar.CardPaddingLogical = 10
        pnlAlertBar.AccentColor = UiThemePalette.Warning
        pnlAlertBar.BackColor = UiThemePalette.ReadOnlyBannerBg
        lblAlertsSummary.Font = UiThemePalette.HeaderFont
        lblAlertsSummary.ForeColor = UiThemePalette.ReadOnlyBannerText
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
        ' OwnerDashboardControl is strictly read-only.
    End Sub

    Public Async Function ReloadAsync(ct As CancellationToken) As Task Implements IAccountingModuleControl.ReloadAsync
        If _dashboardService Is Nothing Then Return
        CancelPendingRefresh()
        _loadCts = CancellationTokenSource.CreateLinkedTokenSource(ct)
        Dim token As CancellationToken = _loadCts.Token

        Try
            Dim dto As OwnerDashboardSummaryDto = Await _dashboardService.GetOwnerDashboardAsync(token)
            If IsDisposed OrElse token.IsCancellationRequested Then Return
            BindDto(dto)
        Catch ex As OperationCanceledException
        Catch ex As ObjectDisposedException
        End Try
    End Function

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
        If _loadCts IsNot Nothing Then
            _loadCts.Cancel()
            _loadCts.Dispose()
            _loadCts = Nothing
        End If
    End Sub

    Private Sub BindDto(dto As OwnerDashboardSummaryDto)
        lblAsOf.Text = $"As of {AccountingDateNormalization.ToManilaDateTime(dto.AsOfUtc):yyyy-MM-dd HH:mm} PHT"
        insightBanner.SetInsight("What This Means (Executive Summary)", dto.PlainLanguageSummary)

        lblPurHeadline.Text = AccountingShellHelper.FormatSignedPeso(dto.UnpaidApBalance)
        lblPurBody.Text =
            $"Unpaid AP Balance{Environment.NewLine}" &
            $"Overdue AP Invoices: {dto.OverdueApCount}  |  Due <= 7d: {dto.ApproachingApDueCount}{Environment.NewLine}" &
            $"Open Purchase Orders: {dto.OpenPoCount}"

        lblInvHeadline.Text = AccountingShellHelper.FormatSignedPeso(dto.TotalInventoryValuation)
        lblInvBody.Text =
            $"Total Inventory Valuation{Environment.NewLine}" &
            $"Active SKUs in Stock: {dto.ActiveSkuCount}{Environment.NewLine}" &
            $"Low-Stock Alerts: {dto.LowStockAlertCount}"

        lblSalesHeadline.Text = AccountingShellHelper.FormatSignedPeso(dto.TodayGrossSales)
        lblSalesBody.Text =
            $"Today Gross Sales (Manila){Environment.NewLine}" &
            $"Month: {AccountingShellHelper.FormatSignedPeso(dto.MonthGrossSales)}  |  YTD: {AccountingShellHelper.FormatSignedPeso(dto.YtdGrossSales)}{Environment.NewLine}" &
            $"Utang AR: {AccountingShellHelper.FormatSignedPeso(dto.TotalArBalance)} ({dto.OverdueArCount} overdue 30d+)"

        lblAccHeadline.Text = AccountingShellHelper.FormatSignedPeso(dto.MonthNetIncome)
        lblAccHeadline.ForeColor = If(dto.MonthNetIncome < 0D, UiThemePalette.DangerText, UiThemePalette.Text)
        lblAccBody.Text =
            $"Month Net Income{Environment.NewLine}" &
            $"Shrinkage: {AccountingShellHelper.FormatSignedPeso(dto.MonthShrinkageExpenses)}  |  Operating: {AccountingShellHelper.FormatSignedPeso(dto.MonthOperatingExpenses)}{Environment.NewLine}" &
            $"Latest BIR: {dto.LatestVatReturnSummary}"

        pnlPur.AccentColor = AccountingShellHelper.ResolveCategorySeverityAccent(dto.Alerts, UiThemePalette.Success, "OverdueAp", "ApproachingApDue")
        pnlInv.AccentColor = AccountingShellHelper.ResolveCategorySeverityAccent(dto.Alerts, UiThemePalette.Success, "LowStock")
        pnlSales.AccentColor = AccountingShellHelper.ResolveCategorySeverityAccent(dto.Alerts, UiThemePalette.Success, "OverdueAr", "SalesDecline", "HighUtangShare")
        pnlAcc.AccentColor = AccountingShellHelper.ResolveCategorySeverityAccent(dto.Alerts, UiThemePalette.Success, "NegativeMargin", "UnfiledTaxReturn")

        Dim criticalCount As Integer = AccountingShellHelper.CountCriticalAlerts(dto.Alerts)
        If dto.Alerts.Count = 0 Then
            pnlAlertBar.AccentColor = UiThemePalette.Success
            pnlAlertBar.BackColor = UiThemePalette.SuccessBg
            lblAlertsSummary.ForeColor = UiThemePalette.SuccessText
            lblAlertsSummary.Text = "Alerts: All store indicators nominal."
        Else
            pnlAlertBar.AccentColor = If(criticalCount > 0, UiThemePalette.Danger, UiThemePalette.Warning)
            pnlAlertBar.BackColor = If(criticalCount > 0, UiThemePalette.DangerBg, UiThemePalette.ReadOnlyBannerBg)
            lblAlertsSummary.ForeColor = If(criticalCount > 0, UiThemePalette.DangerText, UiThemePalette.ReadOnlyBannerText)
            lblAlertsSummary.Text = $"Alerts: {dto.Alerts.Count} active warning(s) ({criticalCount} critical). Open the 6-Month Trend tab for details."
        End If
    End Sub

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await ReloadAsync(CancellationToken.None)
    End Sub
End Class
