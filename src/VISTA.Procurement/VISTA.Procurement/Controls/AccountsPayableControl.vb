Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Exporting
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Exporting
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class AccountsPayableControl
    Private ReadOnly _apService As AccountsPayableService
    Private ReadOnly _vendorService As VendorService
    Private _entries As List(Of AccountsPayableEntry) = New List(Of AccountsPayableEntry)()
    Private _vendorsLoaded As Boolean

    Public Sub New()
        InitializeComponent()
        ApplyTheme()
        ConfigureGrid()
        BindFilterCombos()
    End Sub

    Public Sub New(apService As AccountsPayableService, vendorService As VendorService)
        Me.New()
        _apService = apService
        _vendorService = vendorService
        ApplyRolePermissions(SessionContext.CurrentRole)
    End Sub

    Public Sub ApplyRolePermissions(role As UserRole)
        Dim canPay As Boolean = (role = UserRole.Manager OrElse role = UserRole.SuperAdmin)
        btnRecordPayment.Visible = canPay
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        pnlHeaderCard.CardPaddingLogical = 10
        pnlAgingStrip.CardPaddingLogical = 8
        pnlAgingStrip.Height = VistaDpiHelper.ScalePx(36, Me)
        lblAgingSummary.Font = UiThemePalette.CaptionFont
        lblAgingSummary.ForeColor = UiThemePalette.Muted
        pnlGridCard.CardPaddingLogical = 10
        tlpHeader.BackColor = UiThemePalette.Surface
        flpFilters.BackColor = UiThemePalette.Surface
        lblTotalOutstanding.Font = UiThemePalette.SectionHeaderFont
        lblTotalOutstanding.ForeColor = UiThemePalette.Primary
        VistaControlStyling.StylePrimaryButton(btnRecordPayment, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnRefresh, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnExportTools, UiDensityProfile.ErpOperational)
        dgvPayables.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvPayables.Columns.Clear()
        Dim colVendor = dgvPayables.AddNotSortableColumn("colVendor", "Vendor", 190, VistaColumnKind.EllipsizableText)
        colVendor.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colVendor.MinimumWidth = VistaDpiHelper.ScalePx(190, Me)

        dgvPayables.AddNotSortableColumn("colInvoice", "Invoice #", VistaDpiHelper.ScalePx(124, Me), VistaColumnKind.CriticalData)
        dgvPayables.AddNotSortableColumn("colPo", "PO Number", VistaDpiHelper.ScalePx(124, Me), VistaColumnKind.CriticalData)
        dgvPayables.AddNotSortableColumn("colInvDate", "Invoice Date", VistaDpiHelper.ScalePx(104, Me), VistaColumnKind.CriticalData)
        dgvPayables.AddNotSortableColumn("colDueDate", "Due Date", VistaDpiHelper.ScalePx(104, Me), VistaColumnKind.CriticalData)

        Dim colTotal = dgvPayables.AddNotSortableColumn("colTotal", "Total Amt", VistaDpiHelper.ScalePx(114, Me), VistaColumnKind.CriticalData)
        colTotal.ApplyCurrencyColumn()

        Dim colBalance = dgvPayables.AddNotSortableColumn("colBalance", "Balance", VistaDpiHelper.ScalePx(114, Me), VistaColumnKind.CriticalData)
        colBalance.ApplyCurrencyColumn()

        dgvPayables.AddNotSortableColumn("colStatus", "Status", VistaDpiHelper.ScalePx(90, Me), VistaColumnKind.CriticalData)
    End Sub

    Private Sub BindFilterCombos()
        cboFilter.Items.Clear()
        cboFilter.Items.Add("All")
        cboFilter.Items.Add("Outstanding")
        cboFilter.Items.Add("Overdue")
        cboFilter.Items.Add("Paid")
        cboFilter.SelectedIndex = 0
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _apService Is Nothing Then Return
        Try
            If Not _vendorsLoaded AndAlso _vendorService IsNot Nothing Then
                Dim vendors = Await _vendorService.GetAllAsync(False)
                Dim list As New List(Of VendorFilterItem) From {New VendorFilterItem() With {.Id = Nothing, .Name = "All Vendors"}}
                For Each v As Vendor In vendors
                    list.Add(New VendorFilterItem() With {.Id = v.Id, .Name = v.Name})
                Next
                cboVendor.DisplayMember = "Name"
                cboVendor.ValueMember = "Id"
                cboVendor.DataSource = list
                _vendorsLoaded = True
            End If

            Dim mode As AccountsPayableFilter = DirectCast([Enum].Parse(GetType(AccountsPayableFilter), cboFilter.SelectedItem.ToString()), AccountsPayableFilter)
            Dim selectedVendor As VendorFilterItem = TryCast(cboVendor.SelectedItem, VendorFilterItem)
            Dim vendorId As Integer? = If(selectedVendor IsNot Nothing, selectedVendor.Id, Nothing)
            _entries = (Await _apService.GetEntriesAsync(mode, vendorId)).ToList()
            BindGrid()
            Try
                Dim aging As ApAgingSummaryDto = Await _apService.GetAgingSummaryAsync(Nothing, vendorId)
                If aging IsNot Nothing Then
                    lblAgingSummary.Text = $"AP Aging (PHT): 0-30d: ₱{aging.Bucket0To30:N2}  |  31-60d: ₱{aging.Bucket31To60:N2}  |  61-90d: ₱{aging.Bucket61To90:N2}  |  90+d: ₱{aging.Bucket90Plus:N2}"
                End If
            Catch
            End Try
        Catch ex As Exception
            _entries.Clear()
            dgvPayables.Rows.Clear()
            dgvPayables.Visible = False
            lblTotalOutstanding.Text = "Total Outstanding: --"
            stateOverlay.ShowError(
                "Unable to load accounts payable",
                ex.Message,
                "Retry",
                Sub()
                    Dim t = RefreshDataAsync()
                End Sub)
        End Try
    End Function

    Public Sub LoadPreviewSampleData(role As UserRole)
        ApplyRolePermissions(role)
        cboVendor.DisplayMember = "Name"
        cboVendor.ValueMember = "Id"
        cboVendor.DataSource = New List(Of VendorFilterItem) From {New VendorFilterItem() With {.Id = Nothing, .Name = "All Vendors"}}

        Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
        _entries = New List(Of AccountsPayableEntry) From {
            New AccountsPayableEntry() With {.Id = 1, .VendorName = "AgriChem Supplies", .InvoiceNumber = "GR-2026-0001", .OrderNumber = "PO-2026-0001", .InvoiceDate = nowUtc.AddDays(-35), .DueDate = nowUtc.AddDays(-5), .TotalAmount = 19200D, .Balance = 19200D, .IsPaid = False},
            New AccountsPayableEntry() With {.Id = 2, .VendorName = "FarmFresh Seeds Corp.", .InvoiceNumber = "GR-2026-0002", .OrderNumber = "PO-2026-0002", .InvoiceDate = nowUtc.AddDays(-3), .DueDate = nowUtc.AddDays(27), .TotalAmount = 10500D, .Balance = 10500D, .IsPaid = False},
            New AccountsPayableEntry() With {.Id = 3, .VendorName = "Golden Feeds Trading", .InvoiceNumber = "GR-2026-0003", .OrderNumber = "PO-2026-0003", .InvoiceDate = nowUtc.AddDays(-12), .DueDate = nowUtc.AddDays(18), .TotalAmount = 8400D, .Balance = 0D, .IsPaid = True}
        }
        BindGrid()
        lblAgingSummary.Text = "AP Aging (PHT): 0-30d: ₱10,500.00  |  31-60d: ₱19,200.00  |  61-90d: ₱0.00  |  90+d: ₱0.00"
    End Sub

#If DEBUG Then
    Friend Sub ApplyPreviewState(state As String)
        Select Case If(state, String.Empty).Trim().ToLowerInvariant()
            Case "empty"
                _entries.Clear()
                dgvPayables.Rows.Clear()
                dgvPayables.Visible = False
                lblTotalOutstanding.Text = "Total Outstanding: ₱0.00"
                stateOverlay.ShowEmpty(
                    "No accounts payable entries match these filters",
                    "Reset the status or vendor filter to view all supplier invoices.",
                    "Clear Filters",
                    AddressOf ClearFiltersAndReload)
            Case "error"
                _entries.Clear()
                dgvPayables.Rows.Clear()
                dgvPayables.Visible = False
                lblTotalOutstanding.Text = "Total Outstanding: --"
                stateOverlay.ShowError(
                    "Unable to load accounts payable",
                    "The procurement client could not reach the central database. Check your LAN connection and retry.",
                    "Retry",
                    Sub()
                        Dim t = RefreshDataAsync()
                    End Sub)
            Case Else
                dgvPayables.Visible = True
                stateOverlay.HideOverlay()
        End Select
    End Sub
#End If

    Private Sub ClearFiltersAndReload()
        cboFilter.SelectedIndex = 0
        If cboVendor.Items.Count > 0 Then cboVendor.SelectedIndex = 0
        Dim t = RefreshDataAsync()
    End Sub

    Private Sub BindGrid()
        Dim manilaTodayStartUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(ManilaBusinessClock.TodayManila()).StartUtc
        Dim totalOutstanding As Decimal = _entries.Where(Function(x) Not x.IsPaid).Sum(Function(x) x.Balance)
        lblTotalOutstanding.Text = $"Total Outstanding: ₱{totalOutstanding:N2}"

        dgvPayables.Rows.Clear()
        If _entries.Count = 0 Then
            dgvPayables.Visible = False
            stateOverlay.ShowEmpty(
                "No accounts payable entries match these filters",
                "Reset the status or vendor filter to view all supplier invoices.",
                "Clear Filters",
                AddressOf ClearFiltersAndReload)
            Return
        End If

        dgvPayables.Visible = True
        stateOverlay.HideOverlay()
        For Each ap As AccountsPayableEntry In _entries
            Dim isOverdue As Boolean = (Not ap.IsPaid) AndAlso ap.DueDate < manilaTodayStartUtc
            Dim statusText As String = If(ap.IsPaid, "Paid", If(isOverdue, "Overdue", "Open"))
            Dim rowIdx As Integer = dgvPayables.Rows.Add(
                ap.VendorName,
                If(ap.InvoiceNumber, String.Empty),
                ap.OrderNumber,
                ProcurementDateNormalization.FormatManilaDate(ap.InvoiceDate),
                ProcurementDateNormalization.FormatManilaDate(ap.DueDate),
                ap.TotalAmount,
                ap.Balance,
                statusText)
            Dim tone As VistaStatusTone = If(ap.IsPaid, VistaStatusTone.Success, If(isOverdue, VistaStatusTone.Danger, VistaStatusTone.Info))
            dgvPayables.Rows(rowIdx).Cells("colStatus").ApplyStatusCellStyle(tone)
        Next
    End Sub

    Private Async Sub btnRecordPayment_Click(sender As Object, e As EventArgs) Handles btnRecordPayment.Click
        If _apService Is Nothing OrElse dgvPayables.CurrentRow Is Nothing Then Return
        Dim idx As Integer = dgvPayables.CurrentRow.Index
        If idx < 0 OrElse idx >= _entries.Count Then Return
        Dim selected As AccountsPayableEntry = _entries(idx)
        If selected.IsPaid Then
            ProcurementShellHelper.ShowWarning(FindForm(), "This invoice is already fully paid.")
            Return
        End If

        Using dlg As New RecordPaymentDialog(_apService, selected)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                Await RefreshDataAsync()
            End If
        End Using
    End Sub

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await RefreshDataAsync()
    End Sub

    Private Sub btnExportTools_Click(sender As Object, e As EventArgs) Handles btnExportTools.Click
        Dim hasSelected As Boolean = (dgvPayables.CurrentRow IsNot Nothing AndAlso dgvPayables.CurrentRow.Index >= 0 AndAlso dgvPayables.CurrentRow.Index < _entries.Count)
        ProcurementShellHelper.ShowToolsMenu(btnExportTools, {
            ("Payment History...", hasSelected, Sub()
                                                    Dim t = ShowPaymentHistoryAsync()
                                                End Sub),
            ("AP Aging PDF...", _apService IsNot Nothing, Sub()
                                                               Dim t = ExportApAgingPdfAsync()
                                                           End Sub)
        })
    End Sub

    Private Async Function ShowPaymentHistoryAsync() As Task
        If _apService Is Nothing OrElse dgvPayables.CurrentRow Is Nothing Then Return
        Dim idx As Integer = dgvPayables.CurrentRow.Index
        If idx < 0 OrElse idx >= _entries.Count Then Return
        Dim entry As AccountsPayableEntry = _entries(idx)
        Try
            Dim history = Await _apService.GetPaymentHistoryAsync(entry.Id)
            Using dlg As New Form()
                dlg.Text = $"Payment History — {entry.InvoiceNumber}"
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog
                dlg.MaximizeBox = False
                dlg.MinimizeBox = False
                dlg.StartPosition = FormStartPosition.CenterParent
                dlg.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
                dlg.AutoScaleMode = AutoScaleMode.Dpi
                dlg.ClientSize = New Size(720, 420)
                dlg.BackColor = UiThemePalette.Bg
                dlg.Padding = New Padding(16)
                Dim grid As New DataGridView() With {.Dock = DockStyle.Fill, .Name = "dgvPaymentHistory"}
                grid.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
                grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
                grid.AddNotSortableColumn("colPayDate", "Date (PHT)", 135, VistaColumnKind.CriticalData)
                Dim colAmt = grid.AddNotSortableColumn("colPayAmt", "Amount", 110, VistaColumnKind.CriticalData)
                colAmt.ApplyCurrencyColumn()
                grid.AddNotSortableColumn("colPayMethod", "Method", 110, VistaColumnKind.CriticalData)
                grid.AddNotSortableColumn("colPayRef", "Reference #", 150, VistaColumnKind.EllipsizableText)
                grid.AddNotSortableColumn("colPayBy", "Recorded By", 110, VistaColumnKind.CriticalData)
                For Each p As AccountsPayablePayment In history
                    grid.Rows.Add(
                        ProcurementDateNormalization.FormatManilaDate(p.PaymentDateUtc),
                        p.AmountPaid,
                        p.PaymentMethod.ToString(),
                        If(String.IsNullOrWhiteSpace(p.ReferenceNumber), "-", p.ReferenceNumber),
                        p.CreatedBy)
                Next
                dlg.Controls.Add(grid)
                dlg.ShowDialog(FindForm())
            End Using
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(FindForm(), ex.Message, "Payment History Error")
        End Try
    End Function

    Private Async Function ExportApAgingPdfAsync() As Task
        If _apService Is Nothing Then Return
        Try
            Dim selectedVendor As VendorFilterItem = TryCast(cboVendor.SelectedItem, VendorFilterItem)
            Dim vendorId As Integer? = If(selectedVendor IsNot Nothing, selectedVendor.Id, Nothing)
            Dim summary As ApAgingSummaryDto = Await _apService.GetAgingSummaryAsync(Nothing, vendorId)
            Dim pdf As ReportPdfResult = ProcurementPdfReportExporter.GenerateApAgingPdf(summary)
            Using dlg As New ReportPreviewDialog(pdf)
                dlg.ShowDialog(FindForm())
            End Using
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(FindForm(), ex.Message, "AP Aging PDF Error")
        End Try
    End Function

    Private Async Sub cboFilter_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboFilter.SelectedIndexChanged
        If _apService IsNot Nothing Then
            Await RefreshDataAsync()
        End If
    End Sub

    Private Async Sub cboVendor_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboVendor.SelectedIndexChanged
        If _apService IsNot Nothing AndAlso _vendorsLoaded Then
            Await RefreshDataAsync()
        End If
    End Sub

    Private NotInheritable Class VendorFilterItem
        Public Property Id As Integer?
        Public Property Name As String = String.Empty
    End Class
End Class
