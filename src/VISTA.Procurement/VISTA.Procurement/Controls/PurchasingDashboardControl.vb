Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.UI

Public Class PurchasingDashboardControl
    Private ReadOnly _poService As PurchaseOrderService
    Private ReadOnly _receivingService As GoodsReceivingService

    Public Sub New()
        InitializeComponent()
        ApplyTheme()
        ConfigureGrids()
    End Sub

    Public Sub New(poService As PurchaseOrderService, receivingService As GoodsReceivingService)
        Me.New()
        _poService = poService
        _receivingService = receivingService
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        tlpHeader.BackColor = UiThemePalette.Bg
        flpHeaderActions.BackColor = UiThemePalette.Bg

        pnlKpiAp.AccentColor = UiThemePalette.Primary
        pnlKpiOverdue.AccentColor = UiThemePalette.Danger
        pnlKpiPending.AccentColor = UiThemePalette.Warning
        pnlKpiReorders.AccentColor = UiThemePalette.PrimaryHover
        pnlKpiVendors.AccentColor = UiThemePalette.Success
        For Each card As VistaCardPanel In {pnlKpiAp, pnlKpiOverdue, pnlKpiPending, pnlKpiReorders, pnlKpiVendors, pnlTopVendorsCard, pnlPendingCard}
            card.CardPaddingLogical = 10
        Next
        For Each tlp As TableLayoutPanel In {tlpKpiAp, tlpKpiOverdue, tlpKpiPending, tlpKpiReorders, tlpKpiVendors, tlpTopVendors, tlpPending}
            tlp.BackColor = UiThemePalette.Surface
        Next

        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Text
        lblTopVendors.Font = UiThemePalette.SectionHeaderFont
        lblTopVendors.ForeColor = UiThemePalette.Text
        lblPendingDeliveries.Font = UiThemePalette.SectionHeaderFont
        lblPendingDeliveries.ForeColor = UiThemePalette.Text

        For Each cap As Label In {lblKpiApCap, lblKpiOverdueCap, lblKpiPendingCap, lblKpiReordersCap, lblKpiVendorsCap}
            cap.Font = UiThemePalette.CaptionFont
            cap.ForeColor = UiThemePalette.Muted
        Next
        For Each valLbl As Label In {lblKpiApVal, lblKpiPendingVal, lblKpiReordersVal, lblKpiVendorsVal}
            valLbl.Font = UiThemePalette.TitleFont
            valLbl.ForeColor = UiThemePalette.Text
        Next
        lblKpiOverdueVal.Font = UiThemePalette.TitleFont
        lblKpiOverdueVal.ForeColor = UiThemePalette.DangerText

        btnCostAlerts.BackColor = UiThemePalette.WarningBg
        btnCostAlerts.ForeColor = UiThemePalette.WarningText
        btnCostAlerts.FlatStyle = FlatStyle.Flat
        btnCostAlerts.FlatAppearance.BorderSize = 1
        btnCostAlerts.FlatAppearance.BorderColor = UiThemePalette.Warning
        btnCostAlerts.FlatAppearance.MouseOverBackColor = UiThemePalette.ReadOnlyBannerBg
        btnCostAlerts.Font = UiThemePalette.HeaderFont
        btnCostAlerts.UseMnemonic = False
        btnCostAlerts.AutoEllipsis = False
        btnCostAlerts.Cursor = Cursors.Hand
        Dim alertPadX As Integer = VistaDpiHelper.ScalePx(14, Me)
        btnCostAlerts.Padding = New Padding(alertPadX, 0, alertPadX, 0)
        btnCostAlerts.Height = VistaDpiHelper.ScalePx(32, Me)

        VistaControlStyling.StyleSecondaryButton(btnRefresh, UiDensityProfile.ErpOperational)
        btnRefresh.Height = VistaDpiHelper.ScalePx(32, Me)

        dgvTopVendors.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvPendingDeliveries.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrids()
        dgvTopVendors.Columns.Clear()
        Dim colTopVendor = dgvTopVendors.AddNotSortableColumn("colVendor", "Vendor", 185, VistaColumnKind.EllipsizableText)
        colTopVendor.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colTopVendor.MinimumWidth = VistaDpiHelper.ScalePx(185, Me)

        Dim colOrders = dgvTopVendors.AddNotSortableColumn("colOrders", "Purchase Orders", VistaDpiHelper.ScalePx(130, Me), VistaColumnKind.CriticalData)
        colOrders.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colOrders.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colSpend = dgvTopVendors.AddNotSortableColumn("colSpend", "Total Spend", VistaDpiHelper.ScalePx(132, Me), VistaColumnKind.CriticalData)
        colSpend.ApplyCurrencyColumn()

        dgvPendingDeliveries.Columns.Clear()
        dgvPendingDeliveries.AddNotSortableColumn("colPo", "PO Number", VistaDpiHelper.ScalePx(130, Me), VistaColumnKind.CriticalData)
        dgvPendingDeliveries.AddNotSortableColumn("colOrderDate", "Order Date", VistaDpiHelper.ScalePx(104, Me), VistaColumnKind.CriticalData)
        dgvPendingDeliveries.AddNotSortableColumn("colExpDate", "Expected Delivery", VistaDpiHelper.ScalePx(140, Me), VistaColumnKind.CriticalData)

        Dim colPendVendor = dgvPendingDeliveries.AddNotSortableColumn("colVendor", "Vendor", 210, VistaColumnKind.EllipsizableText)
        colPendVendor.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colPendVendor.MinimumWidth = VistaDpiHelper.ScalePx(210, Me)

        dgvPendingDeliveries.AddNotSortableColumn("colStatus", "Status", VistaDpiHelper.ScalePx(96, Me), VistaColumnKind.CriticalData)
        dgvPendingDeliveries.AddNotSortableColumn("colState", "State", VistaDpiHelper.ScalePx(96, Me), VistaColumnKind.CriticalData)

        Dim colTotal = dgvPendingDeliveries.AddNotSortableColumn("colTotal", "Total Amount", VistaDpiHelper.ScalePx(130, Me), VistaColumnKind.CriticalData)
        colTotal.ApplyCurrencyColumn()
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _poService Is Nothing Then Return
        Dim summary As PurchasingDashboardSummaryDto = Await _poService.GetDashboardSummaryAsync()
        BindSummary(summary)
    End Function

    Public Sub LoadPreviewSampleData(role As UserRole)
        Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
        Dim summary As New PurchasingDashboardSummaryDto() With {
            .TotalOutstandingAp = 48500D,
            .OverdueApAmount = 12200D,
            .PendingDeliveriesCount = 2,
            .PendingReordersCount = 3,
            .UnacknowledgedPriceAlertsCount = 2,
            .ActiveVendorsCount = 3,
            .MonthlyTrend = New MonthlySpendPointDto() {
                New MonthlySpendPointDto() With {.MonthKey = "2026-07", .MonthLabel = "Jul 2026", .TotalSpend = 32000D, .OrderCount = 3},
                New MonthlySpendPointDto() With {.MonthKey = "2026-08", .MonthLabel = "Aug 2026", .TotalSpend = 45000D, .OrderCount = 4},
                New MonthlySpendPointDto() With {.MonthKey = "2026-09", .MonthLabel = "Sep 2026", .TotalSpend = 38500D, .OrderCount = 3},
                New MonthlySpendPointDto() With {.MonthKey = "2026-10", .MonthLabel = "Oct 2026", .TotalSpend = 54000D, .OrderCount = 5},
                New MonthlySpendPointDto() With {.MonthKey = "2026-11", .MonthLabel = "Nov 2026", .TotalSpend = 61200D, .OrderCount = 6},
                New MonthlySpendPointDto() With {.MonthKey = "2026-12", .MonthLabel = "Dec 2026", .TotalSpend = 29400D, .OrderCount = 2}
            },
            .TopVendors = New TopVendorSpendDto() {
                New TopVendorSpendDto() With {.VendorId = 1, .VendorName = "AgriChem Supplies", .OrderCount = 8, .TotalSpend = 128500D},
                New TopVendorSpendDto() With {.VendorId = 2, .VendorName = "FarmFresh Seeds Corp.", .OrderCount = 5, .TotalSpend = 84200D},
                New TopVendorSpendDto() With {.VendorId = 3, .VendorName = "Golden Feeds Trading", .OrderCount = 4, .TotalSpend = 47400D}
            },
            .PendingDeliveries = New PendingDeliveryRowDto() {
                New PendingDeliveryRowDto() With {.PurchaseOrderId = 1, .OrderNumber = "PO-2026-0001", .VendorName = "AgriChem Supplies", .OrderDate = nowUtc.AddDays(-6), .ExpectedDeliveryDate = nowUtc.AddDays(-1), .Status = PurchaseOrderStatus.Submitted, .TotalAmount = 19200D, .IsOverdue = True},
                New PendingDeliveryRowDto() With {.PurchaseOrderId = 2, .OrderNumber = "PO-2026-0002", .VendorName = "FarmFresh Seeds Corp.", .OrderDate = nowUtc.AddDays(-1), .ExpectedDeliveryDate = nowUtc.AddDays(4), .Status = PurchaseOrderStatus.Submitted, .TotalAmount = 10500D, .IsOverdue = False}
            }
        }
        BindSummary(summary)
    End Sub

    Private Sub BindSummary(summary As PurchasingDashboardSummaryDto)
        lblKpiApVal.Text = $"₱{summary.TotalOutstandingAp:N2}"
        lblKpiOverdueVal.Text = $"₱{summary.OverdueApAmount:N2}"
        lblKpiPendingVal.Text = summary.PendingDeliveriesCount.ToString()
        lblKpiReordersVal.Text = summary.PendingReordersCount.ToString()
        lblKpiVendorsVal.Text = summary.ActiveVendorsCount.ToString()
        btnCostAlerts.Text = $"Cost Alerts ({summary.UnacknowledgedPriceAlertsCount})"

        spendBarChart.SetData(summary.MonthlyTrend)

        dgvTopVendors.Rows.Clear()
        For Each tv As TopVendorSpendDto In summary.TopVendors
            dgvTopVendors.Rows.Add(tv.VendorName, tv.OrderCount, tv.TotalSpend)
        Next

        dgvPendingDeliveries.Rows.Clear()
        For Each pd As PendingDeliveryRowDto In summary.PendingDeliveries
            Dim rowIdx As Integer = dgvPendingDeliveries.Rows.Add(
                pd.OrderNumber,
                ProcurementDateNormalization.FormatManilaDate(pd.OrderDate),
                ProcurementDateNormalization.FormatNullableManilaDate(pd.ExpectedDeliveryDate),
                pd.VendorName,
                pd.Status.ToString(),
                If(pd.IsOverdue, "Overdue", "On Track"),
                pd.TotalAmount)
            dgvPendingDeliveries.Rows(rowIdx).Cells("colStatus").ApplyStatusCellStyle(VistaStatusTone.Warning)
            dgvPendingDeliveries.Rows(rowIdx).Cells("colState").ApplyStatusCellStyle(If(pd.IsOverdue, VistaStatusTone.Danger, VistaStatusTone.Success))
        Next
    End Sub

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await RefreshDataAsync()
    End Sub

    Private Async Sub btnCostAlerts_Click(sender As Object, e As EventArgs) Handles btnCostAlerts.Click
        If _receivingService Is Nothing Then Return
        Using dlg As New PriceChangeAlertsDialog(_receivingService)
            dlg.ShowDialog(FindForm())
            If dlg.AlertsChanged Then
                Await RefreshDataAsync()
            End If
        End Using
    End Sub
End Class
