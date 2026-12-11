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

Public Class PurchaseOrderListControl
    Private ReadOnly _poService As PurchaseOrderService
    Private ReadOnly _vendorService As VendorService
    Private ReadOnly _catalogService As VendorProductService
    Private _orders As List(Of PurchaseOrder) = New List(Of PurchaseOrder)()
    Private _canDraft As Boolean
    Private _canApprove As Boolean

    Public Sub New()
        InitializeComponent()
        ApplyTheme()
        ConfigureGrid()
        BindStatusFilter()
    End Sub

    Public Sub New(poService As PurchaseOrderService, vendorService As VendorService, catalogService As VendorProductService)
        Me.New()
        _poService = poService
        _vendorService = vendorService
        _catalogService = catalogService
        ApplyRolePermissions(SessionContext.CurrentRole)
    End Sub

    Public Sub ApplyRolePermissions(role As UserRole)
        Dim isOwner As Boolean = (role = UserRole.Owner)
        _canDraft = (Not isOwner) AndAlso (role = UserRole.ProcurementClerk OrElse role = UserRole.Manager OrElse role = UserRole.SuperAdmin)
        _canApprove = (Not isOwner) AndAlso (role = UserRole.Manager OrElse role = UserRole.SuperAdmin)

        btnNew.Visible = _canDraft
        btnEdit.Visible = _canDraft
        btnSubmit.Visible = _canDraft
        btnVerify.Visible = _canApprove
        btnClosePo.Visible = _canApprove
        btnDelete.Visible = _canApprove
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        pnlToolbarCard.CardPaddingLogical = 10
        pnlGridCard.CardPaddingLogical = 10
        flpToolbar.BackColor = UiThemePalette.Surface

        dgvOrders.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnNew, UiDensityProfile.ErpOperational)
        For Each btn As Button In {btnEdit, btnSubmit, btnVerify, btnClosePo, btnRefresh, btnExportTools}
            VistaControlStyling.StyleSecondaryButton(btn, UiDensityProfile.ErpOperational)
        Next
        VistaControlStyling.StyleDangerButton(btnDelete, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvOrders.Columns.Clear()
        dgvOrders.AddNotSortableColumn("colOrderNum", "PO Number", VistaDpiHelper.ScalePx(130, Me), VistaColumnKind.CriticalData)
        Dim colVendor = dgvOrders.AddNotSortableColumn("colVendor", "Vendor", 240, VistaColumnKind.EllipsizableText)
        colVendor.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colVendor.MinimumWidth = VistaDpiHelper.ScalePx(240, Me)

        dgvOrders.AddNotSortableColumn("colStatus", "Status", VistaDpiHelper.ScalePx(100, Me), VistaColumnKind.CriticalData)
        dgvOrders.AddNotSortableColumn("colOrderDate", "Order Date", VistaDpiHelper.ScalePx(104, Me), VistaColumnKind.CriticalData)
        dgvOrders.AddNotSortableColumn("colExpected", "Expected Delivery", VistaDpiHelper.ScalePx(140, Me), VistaColumnKind.CriticalData)

        Dim colTotal = dgvOrders.AddNotSortableColumn("colTotal", "Total Amount", VistaDpiHelper.ScalePx(132, Me), VistaColumnKind.CriticalData)
        colTotal.ApplyCurrencyColumn()
    End Sub

    Private Sub BindStatusFilter()
        cboStatus.Items.Clear()
        cboStatus.Items.Add("All")
        cboStatus.Items.Add(PurchaseOrderStatus.Draft.ToString())
        cboStatus.Items.Add(PurchaseOrderStatus.Submitted.ToString())
        cboStatus.Items.Add(PurchaseOrderStatus.Received.ToString())
        cboStatus.Items.Add(PurchaseOrderStatus.Verified.ToString())
        cboStatus.Items.Add(PurchaseOrderStatus.Closed.ToString())
        cboStatus.SelectedIndex = 0
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _poService Is Nothing Then Return
        Try
            Dim statusFilter As PurchaseOrderStatus? = Nothing
            If cboStatus.SelectedIndex > 0 Then
                statusFilter = DirectCast([Enum].Parse(GetType(PurchaseOrderStatus), cboStatus.SelectedItem.ToString()), PurchaseOrderStatus)
            End If
            _orders = (Await _poService.GetAllAsync(statusFilter, txtSearch.Text)).ToList()
            BindGrid()
        Catch ex As Exception
            _orders.Clear()
            dgvOrders.Rows.Clear()
            dgvOrders.Visible = False
            stateOverlay.ShowError(
                "Unable to load purchase orders",
                ex.Message,
                "Retry",
                Sub()
                    Dim t = RefreshDataAsync()
                End Sub)
        End Try
    End Function

    Public Sub LoadPreviewSampleData(role As UserRole)
        ApplyRolePermissions(role)
        Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
        _orders = New List(Of PurchaseOrder) From {
            New PurchaseOrder() With {.Id = 1, .OrderNumber = "PO-2026-0001", .VendorName = "AgriChem Supplies", .Status = PurchaseOrderStatus.Draft, .OrderDate = nowUtc, .ExpectedDeliveryDate = nowUtc.AddDays(5), .TotalAmount = 10500D},
            New PurchaseOrder() With {.Id = 2, .OrderNumber = "PO-2026-0002", .VendorName = "FarmFresh Seeds Corp.", .Status = PurchaseOrderStatus.Submitted, .OrderDate = nowUtc.AddDays(-2), .ExpectedDeliveryDate = nowUtc.AddDays(3), .TotalAmount = 19200D},
            New PurchaseOrder() With {.Id = 3, .OrderNumber = "PO-2026-0003", .VendorName = "Golden Feeds Trading", .Status = PurchaseOrderStatus.Verified, .OrderDate = nowUtc.AddDays(-7), .ExpectedDeliveryDate = nowUtc.AddDays(-2), .TotalAmount = 24800D}
        }
        BindGrid()
    End Sub

#If DEBUG Then
    Friend Sub ApplyPreviewState(state As String)
        Select Case If(state, String.Empty).Trim().ToLowerInvariant()
            Case "empty"
                _orders.Clear()
                dgvOrders.Rows.Clear()
                dgvOrders.Visible = False
                stateOverlay.ShowEmpty(
                    "No purchase orders match these filters",
                    "Clear the status filter or search box to view all purchase orders.",
                    "Clear Filters",
                    AddressOf ClearFiltersAndReload)
            Case "error"
                _orders.Clear()
                dgvOrders.Rows.Clear()
                dgvOrders.Visible = False
                stateOverlay.ShowError(
                    "Unable to load purchase orders",
                    "The procurement client could not reach the central database. Check your LAN connection and retry.",
                    "Retry",
                    Sub()
                        Dim t = RefreshDataAsync()
                    End Sub)
            Case Else
                dgvOrders.Visible = True
                stateOverlay.HideOverlay()
        End Select
    End Sub
#End If

    Private Sub ClearFiltersAndReload()
        cboStatus.SelectedIndex = 0
        txtSearch.Clear()
        Dim t = RefreshDataAsync()
    End Sub

    Private Sub BindGrid()
        dgvOrders.Rows.Clear()
        If _orders.Count = 0 Then
            dgvOrders.Visible = False
            stateOverlay.ShowEmpty(
                "No purchase orders match these filters",
                "Clear the status filter or search box to view all purchase orders.",
                "Clear Filters",
                AddressOf ClearFiltersAndReload)
            Return
        End If

        dgvOrders.Visible = True
        stateOverlay.HideOverlay()
        For Each po As PurchaseOrder In _orders
            Dim rowIdx As Integer = dgvOrders.Rows.Add(
                po.OrderNumber,
                po.VendorName,
                po.Status.ToString(),
                ProcurementDateNormalization.FormatManilaDate(po.OrderDate),
                ProcurementDateNormalization.FormatNullableManilaDate(po.ExpectedDeliveryDate),
                po.TotalAmount)
            Dim tone As VistaStatusTone = VistaStatusTone.Info
            Select Case po.Status
                Case PurchaseOrderStatus.Submitted
                    tone = VistaStatusTone.Warning
                Case PurchaseOrderStatus.Verified, PurchaseOrderStatus.Closed
                    tone = VistaStatusTone.Success
                Case Else
                    tone = VistaStatusTone.Info
            End Select
            dgvOrders.Rows(rowIdx).Cells("colStatus").ApplyStatusCellStyle(tone)
        Next
    End Sub

    Private Function GetSelectedOrder() As PurchaseOrder
        If dgvOrders.CurrentRow Is Nothing OrElse dgvOrders.CurrentRow.Index < 0 OrElse dgvOrders.CurrentRow.Index >= _orders.Count Then
            Return Nothing
        End If
        Return _orders(dgvOrders.CurrentRow.Index)
    End Function

    Private Async Sub btnNew_Click(sender As Object, e As EventArgs) Handles btnNew.Click
        If _poService Is Nothing OrElse _vendorService Is Nothing OrElse _catalogService Is Nothing Then Return
        Dim vendors = Await _vendorService.GetAllAsync(False)
        Dim products = Await _catalogService.GetActiveProductsLookupAsync()
        Using dlg As New PurchaseOrderEditorDialog(_poService, vendors, products)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                Await RefreshDataAsync()
            End If
        End Using
    End Sub

    Private Async Sub btnEdit_Click(sender As Object, e As EventArgs) Handles btnEdit.Click
        Dim selected As PurchaseOrder = GetSelectedOrder()
        If selected Is Nothing OrElse _poService Is Nothing Then Return
        If selected.Status <> PurchaseOrderStatus.Draft Then
            ProcurementShellHelper.ShowWarning(FindForm(), "Only Draft purchase orders can be edited.")
            Return
        End If

        Dim fullPo As PurchaseOrder = Await _poService.GetByIdAsync(selected.Id)
        Dim vendors = Await _vendorService.GetAllAsync(False)
        Dim products = Await _catalogService.GetActiveProductsLookupAsync()
        Using dlg As New PurchaseOrderEditorDialog(_poService, vendors, products, fullPo)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                Await RefreshDataAsync()
            End If
        End Using
    End Sub

    Private Async Sub btnSubmit_Click(sender As Object, e As EventArgs) Handles btnSubmit.Click
        Dim selected As PurchaseOrder = GetSelectedOrder()
        If selected Is Nothing OrElse _poService Is Nothing Then Return
        Await ExecutePoActionAsync(Function() _poService.SubmitAsync(selected.Id, selected.RowVersion))
    End Sub

    Private Async Sub btnVerify_Click(sender As Object, e As EventArgs) Handles btnVerify.Click
        Dim selected As PurchaseOrder = GetSelectedOrder()
        If selected Is Nothing OrElse _poService Is Nothing Then Return
        Await ExecutePoActionAsync(Function() _poService.VerifyAsync(selected.Id, selected.RowVersion))
    End Sub

    Private Async Sub btnClosePo_Click(sender As Object, e As EventArgs) Handles btnClosePo.Click
        Dim selected As PurchaseOrder = GetSelectedOrder()
        If selected Is Nothing OrElse _poService Is Nothing Then Return
        Await ExecutePoActionAsync(Function() _poService.CloseAsync(selected.Id, selected.RowVersion))
    End Sub

    Private Async Sub btnDelete_Click(sender As Object, e As EventArgs) Handles btnDelete.Click
        Dim selected As PurchaseOrder = GetSelectedOrder()
        If selected Is Nothing OrElse _poService Is Nothing Then Return
        If MessageBox.Show($"Delete draft PO '{selected.OrderNumber}'?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then
            Return
        End If
        Await ExecutePoActionAsync(Function() _poService.DeleteDraftAsync(selected.Id, selected.RowVersion))
    End Sub

    Private Sub btnExportTools_Click(sender As Object, e As EventArgs) Handles btnExportTools.Click
        Dim hasSelected As Boolean = GetSelectedOrder() IsNot Nothing
        ProcurementShellHelper.ShowToolsMenu(btnExportTools, {
            ("Purchase Order PDF...", hasSelected, Sub()
                                                       Dim t = ExportSelectedPoPdfAsync()
                                                   End Sub)
        })
    End Sub

    Private Async Function ExportSelectedPoPdfAsync() As Task
        Dim selected As PurchaseOrder = GetSelectedOrder()
        If selected Is Nothing OrElse _poService Is Nothing Then Return
        Try
            Dim fullPo As PurchaseOrder = Await _poService.GetByIdAsync(selected.Id)
            If fullPo Is Nothing Then fullPo = selected
            Dim pdf As ReportPdfResult = ProcurementPdfReportExporter.GeneratePurchaseOrderPdf(fullPo)
            Using dlg As New ReportPreviewDialog(pdf)
                dlg.ShowDialog(FindForm())
            End Using
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(FindForm(), ex.Message, "Purchase Order PDF Error")
        End Try
    End Function

    Private Async Function ExecutePoActionAsync(action As Func(Of Task)) As Task
        Dim conflictEx As ConcurrencyConflictException = Nothing
        Try
            Await action()
            Await RefreshDataAsync()
            Return
        Catch ex As ConcurrencyConflictException
            conflictEx = ex
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(FindForm(), ex.Message)
            Return
        End Try

        If conflictEx IsNot Nothing Then
            Using conflict As New ConcurrencyConflictForm(conflictEx.Message)
                conflict.ShowDialog(FindForm())
            End Using
            Await RefreshDataAsync()
        End If
    End Function

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await RefreshDataAsync()
    End Sub

    Private Async Sub cboStatus_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboStatus.SelectedIndexChanged
        If _poService IsNot Nothing Then
            Await RefreshDataAsync()
        End If
    End Sub
End Class
