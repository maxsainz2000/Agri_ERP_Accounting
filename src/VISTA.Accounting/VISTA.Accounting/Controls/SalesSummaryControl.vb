Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.UI

Public Class SalesSummaryControl
    Implements IAccountingModuleControl

    Private ReadOnly _incomeService As IncomeStatementService
    Private _loadCts As CancellationTokenSource

    Public Sub New(incomeService As IncomeStatementService)
        InitializeComponent()
        _incomeService = incomeService
        Dim todayManila As Date = ManilaBusinessClock.TodayManila()
        dtpRefDate.Value = todayManila
        dtpCustomStart.Value = todayManila.AddDays(-7)
        dtpCustomEnd.Value = todayManila
        cmbMode.Items.AddRange(New Object() {"Daily", "Weekly", "Monthly", "Custom"})
        cmbMode.SelectedIndex = 0
        ApplyTheme()
        ConfigureGrids()
        UpdateCustomPickerVisibility()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        lblTitle.Font = UiThemePalette.TitleFont
        lblTitle.ForeColor = UiThemePalette.Text
        pnlFilters.CardPaddingLogical = 8
        pnlFilters.BackColor = UiThemePalette.Surface
        tlpFilters.BackColor = UiThemePalette.Surface
        flpFilters.BackColor = UiThemePalette.Surface
        lblMode.Font = UiThemePalette.BodyFont
        lblMode.ForeColor = UiThemePalette.Muted
        lblRefDate.Font = UiThemePalette.BodyFont
        lblRefDate.ForeColor = UiThemePalette.Muted
        lblCustomFrom.Font = UiThemePalette.BodyFont
        lblCustomFrom.ForeColor = UiThemePalette.Muted
        lblCustomTo.Font = UiThemePalette.BodyFont
        lblCustomTo.ForeColor = UiThemePalette.Muted
        VistaControlStyling.StylePrimaryButton(btnRefresh, UiDensityProfile.ErpOperational)

        For Each card As VistaCardPanel In {pnlKpi1, pnlKpi2, pnlKpi3, pnlKpi4}
            card.CardPaddingLogical = 10
        Next
        pnlKpi1.AccentColor = UiThemePalette.Primary
        pnlKpi2.AccentColor = UiThemePalette.PrimaryHover
        pnlKpi3.AccentColor = UiThemePalette.Success
        pnlKpi4.AccentColor = UiThemePalette.Warning

        pnlPayCard.CardPaddingLogical = 10
        pnlTopCard.CardPaddingLogical = 10

        For Each hdr As Label In {lblKpi1Title, lblKpi2Title, lblKpi3Title, lblKpi4Title}
            hdr.Font = UiThemePalette.CaptionFont
            hdr.ForeColor = UiThemePalette.Muted
        Next
        For Each valLbl As Label In {lblKpi1Val, lblKpi2Val, lblKpi3Val, lblKpi4Val}
            valLbl.Font = UiThemePalette.TitleFont
            valLbl.ForeColor = UiThemePalette.Text
        Next
        lblPayTitle.Font = UiThemePalette.SectionHeaderFont
        lblPayTitle.ForeColor = UiThemePalette.Text
        lblTopTitle.Font = UiThemePalette.SectionHeaderFont
        lblTopTitle.ForeColor = UiThemePalette.Text
    End Sub

    Private Sub ConfigureGrids()
        dgvPaymentBreakdown.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvPaymentBreakdown.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvPaymentBreakdown.Columns.Clear()

        Dim colMethod = dgvPaymentBreakdown.AddNotSortableColumn("colMethod", "Method", 100, VistaColumnKind.CriticalData)
        colMethod.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colMethod.MinimumWidth = VistaDpiHelper.ScalePx(110, Me)

        Dim colCount = dgvPaymentBreakdown.AddNotSortableColumn("colCount", "Count", 74, VistaColumnKind.CriticalData)
        colCount.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCount.Width = VistaDpiHelper.ScalePx(74, Me)
        colCount.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colCount.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colTotal = dgvPaymentBreakdown.AddNotSortableColumn("colTotal", "Total", 122, VistaColumnKind.CriticalData)
        colTotal.ApplyCurrencyColumn()
        colTotal.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colTotal.Width = VistaDpiHelper.ScalePx(122, Me)

        Dim colShare = dgvPaymentBreakdown.AddNotSortableColumn("colShare", "Share %", 86, VistaColumnKind.CriticalData)
        colShare.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colShare.Width = VistaDpiHelper.ScalePx(86, Me)
        colShare.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colShare.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        dgvTopProducts.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvTopProducts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvTopProducts.Columns.Clear()

        Dim colProd = dgvTopProducts.AddNotSortableColumn("colProd", "Product", 100, VistaColumnKind.EllipsizableText)
        colProd.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProd.MinimumWidth = VistaDpiHelper.ScalePx(160, Me)

        Dim colQty = dgvTopProducts.AddNotSortableColumn("colQty", "Qty", 70, VistaColumnKind.CriticalData)
        colQty.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colQty.Width = VistaDpiHelper.ScalePx(70, Me)
        colQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colQty.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colRev = dgvTopProducts.AddNotSortableColumn("colRev", "Revenue", 122, VistaColumnKind.CriticalData)
        colRev.ApplyCurrencyColumn()
        colRev.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colRev.Width = VistaDpiHelper.ScalePx(122, Me)
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
    End Sub

    Public Async Function ReloadAsync(ct As CancellationToken) As Task Implements IAccountingModuleControl.ReloadAsync
        If _incomeService Is Nothing Then Return
        CancelPendingRefresh()
        _loadCts = CancellationTokenSource.CreateLinkedTokenSource(ct)
        Dim token As CancellationToken = _loadCts.Token

        Try
            Dim mode As SalesSummaryRangeMode = CType(Math.Max(0, cmbMode.SelectedIndex), SalesSummaryRangeMode)
            Dim dto As AccountingSalesSummaryDto = Await _incomeService.GetSalesSummaryAsync(
                mode,
                dtpRefDate.Value.Date,
                If(mode = SalesSummaryRangeMode.Custom, dtpCustomStart.Value.Date, CType(Nothing, Date?)),
                If(mode = SalesSummaryRangeMode.Custom, dtpCustomEnd.Value.Date, CType(Nothing, Date?)),
                token)
            If IsDisposed OrElse token.IsCancellationRequested Then Return
            BindDto(dto)
        Catch ex As OperationCanceledException
        Catch ex As ObjectDisposedException
        Catch ex As Exception
            dgvPaymentBreakdown.Rows.Clear()
            dgvTopProducts.Rows.Clear()
            ResetSummaryForState("What This Means", "Unable to load sales summary from the database.", "--", "--", "--", "--")
            tlpGrids.Visible = False
            stateOverlay.ShowError(
                "Unable to load sales summary",
                ex.Message,
                "Retry",
                Sub()
                    Dim t = ReloadAsync(CancellationToken.None)
                End Sub)
        End Try
    End Function

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
        If _loadCts IsNot Nothing Then
            _loadCts.Cancel()
            _loadCts.Dispose()
            _loadCts = Nothing
        End If
    End Sub

#If DEBUG Then
    Friend Sub ApplyPreviewState(state As String)
        Select Case If(state, String.Empty).Trim().ToLowerInvariant()
            Case "empty"
                dgvPaymentBreakdown.Rows.Clear()
                dgvTopProducts.Rows.Clear()
                ResetSummaryForState("What This Means", "No completed sales were recorded in the selected period.", "₱0.00", "0", "₱0.00", "₱0.00")
                tlpGrids.Visible = False
                stateOverlay.ShowEmpty(
                    "No completed sales in this period",
                    "Select a different date range or wait for POS terminal checkouts to post.",
                    "Reset to Today",
                    AddressOf ResetToTodayAndReload)
            Case "error"
                dgvPaymentBreakdown.Rows.Clear()
                dgvTopProducts.Rows.Clear()
                ResetSummaryForState("What This Means", "Unable to load sales summary from the database.", "--", "--", "--", "--")
                tlpGrids.Visible = False
                stateOverlay.ShowError(
                    "Unable to load sales summary",
                    "The accounting client could not reach the central database. Check your LAN connection and retry.",
                    "Retry",
                    Sub()
                        Dim t = ReloadAsync(CancellationToken.None)
                    End Sub)
            Case Else
                tlpGrids.Visible = True
                stateOverlay.HideOverlay()
        End Select
    End Sub
#End If

    Private Sub ResetSummaryForState(insightTitle As String, insightText As String, kpi1 As String, kpi2 As String, kpi3 As String, kpi4 As String)
        insightBanner.SetInsight(insightTitle, insightText)
        lblKpi1Val.Text = kpi1
        lblKpi2Val.Text = kpi2
        lblKpi3Val.Text = kpi3
        lblKpi4Val.Text = kpi4
    End Sub

    Private Sub ResetToTodayAndReload()
        cmbMode.SelectedIndex = 0
        dtpRefDate.Value = ManilaBusinessClock.TodayManila()
        Dim t = ReloadAsync(CancellationToken.None)
    End Sub

    Private Sub BindDto(dto As AccountingSalesSummaryDto)
        lblTitle.Text = $"Sales & Payment Summary — {dto.PeriodLabel}"
        insightBanner.SetInsight("What This Means", dto.PlainLanguageSummary)

        lblKpi1Val.Text = AccountingShellHelper.FormatSignedPeso(dto.TotalSales)
        lblKpi2Val.Text = dto.TransactionCount.ToString()
        lblKpi3Val.Text = AccountingShellHelper.FormatSignedPeso(dto.NetSalesExVat)
        lblKpi4Val.Text = AccountingShellHelper.FormatSignedPeso(dto.AverageTicket)

        dgvPaymentBreakdown.Rows.Clear()
        For Each pb As PaymentBreakdownRowDto In dto.PaymentBreakdown
            dgvPaymentBreakdown.Rows.Add(
                pb.PaymentMethodName,
                pb.TransactionCount,
                pb.TotalAmount,
                $"{pb.PercentageShare:N2}%")
        Next

        dgvTopProducts.Rows.Clear()
        For Each tp As TopProductSalesRowDto In dto.TopProducts
            dgvTopProducts.Rows.Add(tp.ProductName, tp.QuantitySold, tp.TotalRevenue)
        Next

        If dto.TransactionCount = 0 AndAlso dto.TopProducts.Count = 0 Then
            tlpGrids.Visible = False
            stateOverlay.ShowEmpty(
                "No completed sales in this period",
                "Select a different date range or wait for POS terminal checkouts to post.",
                "Reset to Today",
                AddressOf ResetToTodayAndReload)
        Else
            tlpGrids.Visible = True
            stateOverlay.HideOverlay()
        End If
    End Sub

    Private Sub UpdateCustomPickerVisibility()
        Dim isCustom As Boolean = (cmbMode.SelectedIndex = CInt(SalesSummaryRangeMode.Custom))
        lblRefDate.Visible = Not isCustom
        dtpRefDate.Visible = Not isCustom
        lblCustomFrom.Visible = isCustom
        dtpCustomStart.Visible = isCustom
        dtpCustomStart.Enabled = isCustom
        lblCustomTo.Visible = isCustom
        dtpCustomEnd.Visible = isCustom
        dtpCustomEnd.Enabled = isCustom
    End Sub

    Private Sub cmbMode_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbMode.SelectedIndexChanged
        UpdateCustomPickerVisibility()
    End Sub

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await ReloadAsync(CancellationToken.None)
    End Sub
End Class
