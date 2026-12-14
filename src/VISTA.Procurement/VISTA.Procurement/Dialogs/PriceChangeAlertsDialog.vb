Option Strict On
Option Explicit On
Option Compare Binary

Imports System.ComponentModel
Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class PriceChangeAlertsDialog
    Private ReadOnly _receivingService As GoodsReceivingService
    Private ReadOnly _canAcknowledge As Boolean
    Private _alerts As List(Of PriceChangeAlert) = New List(Of PriceChangeAlert)()

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property AlertsChanged As Boolean

#If DEBUG Then
    Friend ReadOnly Property InitialLoadTask As Task
        Get
            Return _initialLoadTask
        End Get
    End Property
    Private _initialLoadTask As Task = Task.CompletedTask
#End If

    Public Sub New(receivingService As GoodsReceivingService)
        InitializeComponent()
        _receivingService = receivingService
        _canAcknowledge = SessionContext.IsAuthenticated AndAlso
                          (SessionContext.CurrentRole = UserRole.Manager OrElse SessionContext.CurrentRole = UserRole.SuperAdmin) AndAlso
                          SessionContext.HasPermission(PermissionCodes.PUR_PO_APPROVE)
        ApplyTheme()
        ConfigureGrid()
        AddHandler Shown, AddressOf OnDialogShown
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        ForeColor = UiThemePalette.Text
        Font = UiThemePalette.BodyFont
        tlpRoot.BackColor = UiThemePalette.Bg
        pnlGridCard.CardPaddingLogical = 10
        tlpFooter.BackColor = UiThemePalette.Bg
        lblHeading.Font = UiThemePalette.SectionHeaderFont
        lblHeading.ForeColor = UiThemePalette.Text
        lblError.ForeColor = UiThemePalette.DangerText
        dgvAlerts.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnClose, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvAlerts.Columns.Clear()
        Dim colProd = dgvAlerts.AddNotSortableColumn("colProduct", "Product", 150, VistaColumnKind.EllipsizableText)
        colProd.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProd.MinimumWidth = VistaDpiHelper.ScalePx(150, Me)

        dgvAlerts.AddNotSortableColumn("colVendor", "Supplier", VistaDpiHelper.ScalePx(140, Me), VistaColumnKind.EllipsizableText)

        Dim colPrev = dgvAlerts.AddNotSortableColumn("colPrev", "Prev Cost", VistaDpiHelper.ScalePx(92, Me), VistaColumnKind.CriticalData)
        colPrev.ApplyCurrencyColumn()

        Dim colNew = dgvAlerts.AddNotSortableColumn("colNew", "New Cost", VistaDpiHelper.ScalePx(92, Me), VistaColumnKind.CriticalData)
        colNew.ApplyCurrencyColumn()

        Dim colPct = dgvAlerts.AddNotSortableColumn("colPct", "Change %", VistaDpiHelper.ScalePx(86, Me), VistaColumnKind.CriticalData)
        colPct.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colPct.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        dgvAlerts.AddNotSortableColumn("colDir", "Direction", VistaDpiHelper.ScalePx(86, Me), VistaColumnKind.CriticalData)
        dgvAlerts.AddNotSortableColumn("colDate", "Detected", VistaDpiHelper.ScalePx(94, Me), VistaColumnKind.CriticalData)

        Dim ackCol As New DataGridViewButtonColumn() With {
            .Name = "colAck",
            .HeaderText = "Action",
            .Text = "Acknowledge",
            .UseColumnTextForButtonValue = True,
            .Width = VistaDpiHelper.ScalePx(100, Me),
            .Visible = _canAcknowledge
        }
        dgvAlerts.AddNotSortableColumn(ackCol, VistaColumnKind.CriticalData)
    End Sub

    Private Async Sub OnDialogShown(sender As Object, e As EventArgs)
        Dim t As Task = LoadAlertsAsync()
#If DEBUG Then
        _initialLoadTask = t
#End If
        Await t
    End Sub

    Private Async Function LoadAlertsAsync() As Task
        lblError.Visible = False
        Try
            _alerts = (Await _receivingService.GetPriceChangeAlertsAsync(True)).ToList()
            dgvAlerts.Rows.Clear()
            For Each a As PriceChangeAlert In _alerts
                Dim rowIdx As Integer = dgvAlerts.Rows.Add(
                    a.ProductName,
                    a.VendorName,
                    a.PreviousUnitCost,
                    a.NewUnitCost,
                    $"{a.ChangePercent:N2}%",
                    a.ChangeDirection,
                    ProcurementDateNormalization.FormatManilaDate(a.CreatedAt))
                Dim isIncrease As Boolean = String.Equals(a.ChangeDirection, "Increase", StringComparison.OrdinalIgnoreCase)
                dgvAlerts.Rows(rowIdx).Cells("colDir").ApplyStatusCellStyle(If(isIncrease, VistaStatusTone.Danger, VistaStatusTone.Success))
            Next
        Catch ex As Exception
            lblError.Text = ex.Message
            lblError.Visible = True
        End Try
    End Function

    Private Async Sub dgvAlerts_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvAlerts.CellContentClick
        If e.RowIndex < 0 OrElse e.RowIndex >= _alerts.Count Then Return
        If dgvAlerts.Columns(e.ColumnIndex).Name <> "colAck" OrElse Not _canAcknowledge Then Return

        lblError.Visible = False
        Try
            Await _receivingService.AcknowledgePriceAlertAsync(_alerts(e.RowIndex).Id)
            AlertsChanged = True
            Await LoadAlertsAsync()
        Catch ex As Exception
            lblError.Text = ex.Message
            lblError.Visible = True
        End Try
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        DialogResult = If(AlertsChanged, DialogResult.OK, DialogResult.Cancel)
        Close()
    End Sub
End Class
