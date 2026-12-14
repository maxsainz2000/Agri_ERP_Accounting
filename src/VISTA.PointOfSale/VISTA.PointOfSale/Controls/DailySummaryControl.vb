Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Globalization
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.UI

Public Class DailySummaryControl
    Private ReadOnly _summaryService As DailySummaryService
    Private _refreshCts As CancellationTokenSource
    Private _isInitializing As Boolean = True

    Private _lblKpiNetSalesVal As Label
    Private _lblKpiTxCountVal As Label
    Private _lblKpiAvgTicketVal As Label
    Private _lblKpiReturnsVal As Label
    Private _lblKpiReturnsSub As Label

    Public Sub New(summaryService As DailySummaryService)
        InitializeComponent()
        _summaryService = summaryService

        BuildKpiCards()

        cboMode.Items.AddRange(New Object() {"Daily", "Weekly", "Monthly"})
        cboMode.SelectedIndex = 0
        dtpDate.Value = ManilaBusinessClock.TodayManila()
        nudYear.Value = dtpDate.Value.Year
        nudMonth.Value = dtpDate.Value.Month

        ApplyTheme()
        ConfigureGrids()
        UpdatePeriodSelectors()
        _isInitializing = False
    End Sub

    Private Sub BuildKpiCards()
        tblKpis.Controls.Clear()

        Dim cardNet = VistaControlStyling.CreateMetricCard("kpiNetSales", "Net Sales (After Returns)", "₱0.00", "Manila (UTC+8)", UiThemePalette.Primary)
        cardNet.Margin = New Padding(0, 0, 5, 0)
        cardNet.CardPaddingLogical = 12
        _lblKpiNetSalesVal = TryCast(cardNet.Controls.Find("kpiNetSalesValue", True).FirstOrDefault(), Label)
        If _lblKpiNetSalesVal IsNot Nothing Then _lblKpiNetSalesVal.ForeColor = UiThemePalette.Primary

        Dim cardTx = VistaControlStyling.CreateMetricCard("kpiTxCount", "Transactions", "0", "Completed sales", UiThemePalette.PrimaryHover)
        cardTx.Margin = New Padding(3, 0, 3, 0)
        cardTx.CardPaddingLogical = 12
        _lblKpiTxCountVal = TryCast(cardTx.Controls.Find("kpiTxCountValue", True).FirstOrDefault(), Label)

        Dim cardAvg = VistaControlStyling.CreateMetricCard("kpiAvgTicket", "Average Ticket", "₱0.00", "Per transaction", UiThemePalette.InfoText)
        cardAvg.Margin = New Padding(3, 0, 3, 0)
        cardAvg.CardPaddingLogical = 12
        _lblKpiAvgTicketVal = TryCast(cardAvg.Controls.Find("kpiAvgTicketValue", True).FirstOrDefault(), Label)

        Dim cardRet = VistaControlStyling.CreateMetricCard("kpiReturns", "Returns", "₱0.00", "0 return(s)", UiThemePalette.Warning)
        cardRet.Margin = New Padding(5, 0, 0, 0)
        cardRet.CardPaddingLogical = 12
        _lblKpiReturnsVal = TryCast(cardRet.Controls.Find("kpiReturnsValue", True).FirstOrDefault(), Label)
        _lblKpiReturnsSub = TryCast(cardRet.Controls.Find("kpiReturnsSubtitle", True).FirstOrDefault(), Label)

        tblKpis.Controls.Add(cardNet, 0, 0)
        tblKpis.Controls.Add(cardTx, 1, 0)
        tblKpis.Controls.Add(cardAvg, 2, 0)
        tblKpis.Controls.Add(cardRet, 3, 0)
    End Sub

    Public Sub CancelPendingRefresh()
        If _refreshCts IsNot Nothing Then
            Try
                _refreshCts.Cancel()
            Catch
            End Try
            _refreshCts.Dispose()
            _refreshCts = Nothing
        End If
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _summaryService Is Nothing Then Return
        CancelPendingRefresh()
        _refreshCts = New CancellationTokenSource()
        Dim ct As CancellationToken = _refreshCts.Token

        Try
            Dim report As PosSummaryReportDto
            Select Case cboMode.SelectedIndex
                Case 1
                    report = Await _summaryService.GetWeeklySummaryAsync(dtpDate.Value.Date, ct)
                Case 2
                    report = Await _summaryService.GetMonthlySummaryAsync(CInt(nudYear.Value), CInt(nudMonth.Value), ct)
                Case Else
                    report = Await _summaryService.GetDailySummaryAsync(dtpDate.Value.Date, ct)
            End Select

            BindReport(report)
        Catch ex As OperationCanceledException
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Daily Summary")
        End Try
    End Function

    Public Sub LoadPreviewSampleData()
        Dim sample As New PosSummaryReportDto() With {
            .PeriodLabel = "2026-12-01 (PHT)",
            .TotalSales = 18500D,
            .ReturnValue = 500D,
            .NetSales = 18000D,
            .TransactionCount = 12,
            .AverageTicket = 1541.67D,
            .ReturnCount = 1,
            .PaymentBreakdown = New PaymentBreakdownDto() {
                New PaymentBreakdownDto() With {.PaymentMethod = PaymentMethod.Cash, .TransactionCount = 7, .TotalAmount = 10500D, .PercentageShare = 56.76D},
                New PaymentBreakdownDto() With {.PaymentMethod = PaymentMethod.GCash, .TransactionCount = 3, .TotalAmount = 4500D, .PercentageShare = 24.32D},
                New PaymentBreakdownDto() With {.PaymentMethod = PaymentMethod.Credit, .TransactionCount = 1, .TotalAmount = 2000D, .PercentageShare = 10.81D},
                New PaymentBreakdownDto() With {.PaymentMethod = PaymentMethod.BankTransfer, .TransactionCount = 1, .TotalAmount = 1500D, .PercentageShare = 8.11D}
            },
            .TopProducts = New TopProductSalesDto() {
                New TopProductSalesDto() With {.ProductId = 1, .ProductName = "Complete Fertilizer 14-14-14", .QuantitySold = 8, .TotalRevenue = 10752D},
                New TopProductSalesDto() With {.ProductId = 11, .ProductName = "Hybrid Rice RC222", .QuantitySold = 4, .TotalRevenue = 7800D}
            },
            .RecentReferences = New DailySummaryReferenceRowDto() {
                New DailySummaryReferenceRowDto() With {.TransactionNumber = "TX-POS-01-2026-0012", .ReceiptNumber = "OR-2026-0012", .PaymentMethod = PaymentMethod.GCash, .GatewayReferenceNumber = "xnd_ref_2026_0012", .TotalAmount = 2500D, .OccurredAtUtc = ManilaBusinessClock.UtcNow().AddMinutes(-18)},
                New DailySummaryReferenceRowDto() With {.TransactionNumber = "TX-POS-01-2026-0011", .ReceiptNumber = "OR-2026-0011", .PaymentMethod = PaymentMethod.Cash, .GatewayReferenceNumber = String.Empty, .TotalAmount = 1344D, .OccurredAtUtc = ManilaBusinessClock.UtcNow().AddMinutes(-42)},
                New DailySummaryReferenceRowDto() With {.TransactionNumber = "TX-POS-01-2026-0010", .ReceiptNumber = "OR-2026-0010", .PaymentMethod = PaymentMethod.BankTransfer, .GatewayReferenceNumber = "xnd_ref_2026_0010", .TotalAmount = 3900D, .OccurredAtUtc = ManilaBusinessClock.UtcNow().AddHours(-2)}
            }
        }
        BindReport(sample)
    End Sub

    Private Sub BindReport(report As PosSummaryReportDto)
        lblPeriodLabel.Text = $"Period: {report.PeriodLabel}"
        If _lblKpiNetSalesVal IsNot Nothing Then _lblKpiNetSalesVal.Text = $"₱{report.NetSales:N2}"
        If _lblKpiTxCountVal IsNot Nothing Then _lblKpiTxCountVal.Text = report.TransactionCount.ToString(CultureInfo.InvariantCulture)
        If _lblKpiAvgTicketVal IsNot Nothing Then _lblKpiAvgTicketVal.Text = $"₱{report.AverageTicket:N2}"
        If _lblKpiReturnsVal IsNot Nothing Then _lblKpiReturnsVal.Text = $"₱{report.ReturnValue:N2}"
        If _lblKpiReturnsSub IsNot Nothing Then _lblKpiReturnsSub.Text = $"{report.ReturnCount} return(s)"

        dgvBreakdown.Rows.Clear()
        For Each b As PaymentBreakdownDto In report.PaymentBreakdown
            dgvBreakdown.Rows.Add(b.PaymentMethod.ToString(), b.TransactionCount, b.TotalAmount, $"{b.PercentageShare:N2}%")
        Next

        dgvTopProducts.Rows.Clear()
        For Each p As TopProductSalesDto In report.TopProducts
            dgvTopProducts.Rows.Add(p.ProductName, p.QuantitySold, p.TotalRevenue)
        Next

        dgvReferences.Rows.Clear()
        If report.RecentReferences IsNot Nothing Then
            For Each r As DailySummaryReferenceRowDto In report.RecentReferences
                Dim gwRef As String = If(String.IsNullOrWhiteSpace(r.GatewayReferenceNumber), "—", r.GatewayReferenceNumber)
                Dim phtTime As String = ManilaBusinessClock.ToManila(r.OccurredAtUtc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                dgvReferences.Rows.Add(r.TransactionNumber, r.ReceiptNumber, r.PaymentMethod.ToString(), gwRef, r.TotalAmount, phtTime)
            Next
        End If
    End Sub

    Public Sub SelectReferencesTab()
        tabSummary.SelectedTab = tpReferences
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        tlpRoot.RowStyles(1).Height = VistaDpiHelper.ScalePx(106, Me)
        pnlToolbar.CardPaddingLogical = 10
        pnlToolbar.Height = VistaDpiHelper.ScalePx(54, Me)
        pnlLeftCard.CardPaddingLogical = 12
        pnlRightCard.CardPaddingLogical = 12
        pnlReferencesCard.CardPaddingLogical = 12
        tpBreakdown.BackColor = UiThemePalette.Bg
        tpReferences.BackColor = UiThemePalette.Bg

        lblPeriodLabel.Font = UiThemePalette.BodyFont
        lblPeriodLabel.ForeColor = UiThemePalette.Muted

        lblBreakdownTitle.Font = UiThemePalette.SectionHeaderFont
        lblBreakdownTitle.ForeColor = UiThemePalette.Primary
        lblTopTitle.Font = UiThemePalette.SectionHeaderFont
        lblTopTitle.ForeColor = UiThemePalette.Primary

        dgvBreakdown.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvBreakdown.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvTopProducts.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvTopProducts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvReferences.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvReferences.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

        VistaControlStyling.StylePrimaryButton(btnRefresh, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrids()
        dgvBreakdown.Columns.Clear()
        Dim colBMethod = dgvBreakdown.AddNotSortableColumn("colBMethod", "Method", 115, VistaColumnKind.CriticalData)
        colBMethod.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colBMethod.MinimumWidth = VistaDpiHelper.ScalePx(115, Me)

        Dim colBCount = dgvBreakdown.AddNotSortableColumn("colBCount", "Count", 70, VistaColumnKind.CriticalData)
        colBCount.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colBCount.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
        colBCount.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colBCount.Width = VistaDpiHelper.ScalePx(70, Me)

        Dim colBTotal = dgvBreakdown.AddNotSortableColumn("colBTotal", "Total", 115, VistaColumnKind.CriticalData)
        colBTotal.ApplyCurrencyColumn()
        colBTotal.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colBTotal.Width = VistaDpiHelper.ScalePx(115, Me)

        Dim colBShare = dgvBreakdown.AddNotSortableColumn("colBShare", "Share %", 85, VistaColumnKind.CriticalData)
        colBShare.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colBShare.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
        colBShare.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colBShare.Width = VistaDpiHelper.ScalePx(85, Me)

        dgvTopProducts.Columns.Clear()
        Dim colTProd = dgvTopProducts.AddNotSortableColumn("colTProd", "Product", 150, VistaColumnKind.EllipsizableText)
        colTProd.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colTProd.MinimumWidth = VistaDpiHelper.ScalePx(150, Me)

        Dim colTQty = dgvTopProducts.AddNotSortableColumn("colTQty", "Qty", 65, VistaColumnKind.CriticalData)
        colTQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colTQty.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
        colTQty.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colTQty.Width = VistaDpiHelper.ScalePx(65, Me)

        Dim colTRev = dgvTopProducts.AddNotSortableColumn("colTRev", "Revenue", 120, VistaColumnKind.CriticalData)
        colTRev.ApplyCurrencyColumn()
        colTRev.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colTRev.Width = VistaDpiHelper.ScalePx(120, Me)

        dgvReferences.Columns.Clear()
        Dim colRefTx = dgvReferences.AddNotSortableColumn("colRefTx", "Transaction #", 180, VistaColumnKind.CriticalData)
        colRefTx.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colRefTx.Width = VistaDpiHelper.ScalePx(180, Me)

        Dim colRefOr = dgvReferences.AddNotSortableColumn("colRefOr", "Receipt #", 170, VistaColumnKind.CriticalData)
        colRefOr.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colRefOr.Width = VistaDpiHelper.ScalePx(170, Me)

        Dim colRefMethod = dgvReferences.AddNotSortableColumn("colRefMethod", "Method", 110, VistaColumnKind.CriticalData)
        colRefMethod.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colRefMethod.Width = VistaDpiHelper.ScalePx(110, Me)

        Dim colRefGateway = dgvReferences.AddNotSortableColumn("colRefGateway", "Gateway Ref", 190, VistaColumnKind.EllipsizableText)
        colRefGateway.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colRefGateway.MinimumWidth = VistaDpiHelper.ScalePx(190, Me)

        Dim colRefTotal = dgvReferences.AddNotSortableColumn("colRefTotal", "Total", 120, VistaColumnKind.CriticalData)
        colRefTotal.ApplyCurrencyColumn()
        colRefTotal.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colRefTotal.Width = VistaDpiHelper.ScalePx(120, Me)

        Dim colRefTime = dgvReferences.AddNotSortableColumn("colRefTime", "Time (PHT)", 155, VistaColumnKind.CriticalData)
        colRefTime.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colRefTime.Width = VistaDpiHelper.ScalePx(155, Me)
    End Sub

    Private Sub UpdatePeriodSelectors()
        Dim isMonthly As Boolean = (cboMode.SelectedIndex = 2)
        dtpDate.Visible = Not isMonthly
        nudYear.Visible = isMonthly
        nudMonth.Visible = isMonthly
    End Sub

    Private Async Sub cboMode_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboMode.SelectedIndexChanged
        If _isInitializing Then Return
        UpdatePeriodSelectors()
        Await RefreshDataAsync()
    End Sub

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await RefreshDataAsync()
    End Sub
End Class
