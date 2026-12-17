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
    Public Event DataMutated As EventHandler

    Private ReadOnly _poService As PurchaseOrderService
    Private ReadOnly _vendorService As VendorService
    Private ReadOnly _catalogService As VendorProductService
    Private ReadOnly _returnService As VendorReturnService
    Private ReadOnly _receivingService As GoodsReceivingService
    Private _allOrders As List(Of PurchaseOrder) = New List(Of PurchaseOrder)()
    Private _displayedOrders As List(Of PurchaseOrder) = New List(Of PurchaseOrder)()
    Private _sortColumnName As String = "colOrderDate"
    Private _sortDirection As SortOrder = SortOrder.Descending
    Private _searchDebounceTimer As System.Windows.Forms.Timer
    Private _suppressSearchTextChanged As Boolean
    Private _suppressSupplierChanged As Boolean
    Private _canDraft As Boolean
    Private _canApprove As Boolean

    Public Sub New()
        InitializeComponent()
        ApplyTheme()
        ConfigureGrid()
        BindStatusFilter()
        BindSupplierFilter(Nothing)
        InitializeSearchTimer()
    End Sub

    Public Sub New(
        poService As PurchaseOrderService,
        vendorService As VendorService,
        catalogService As VendorProductService,
        Optional returnService As VendorReturnService = Nothing,
        Optional receivingService As GoodsReceivingService = Nothing)

        Me.New()
        _poService = poService
        _vendorService = vendorService
        _catalogService = catalogService
        _returnService = returnService
        _receivingService = receivingService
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
        btnCancelPo.Visible = _canApprove
        btnReturnToSupplier.Visible = _canApprove
        btnDelete.Visible = _canApprove
        flpDangerActions.Visible = _canApprove
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        pnlToolbarCard.CardPaddingLogical = 10
        pnlGridCard.CardPaddingLogical = 10
        tlpToolbar.BackColor = UiThemePalette.Surface
        flpFilters.BackColor = UiThemePalette.Surface
        tlpActions.BackColor = UiThemePalette.Surface
        flpPrimaryActions.BackColor = UiThemePalette.Surface
        flpDangerActions.BackColor = UiThemePalette.Surface
        For Each lbl As Label In {lblStatusFilter, lblSupplierFilter, lblSearchFilter}
            lbl.Font = UiThemePalette.BodyFont
            lbl.ForeColor = UiThemePalette.Muted
        Next

        dgvOrders.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnNew, UiDensityProfile.ErpOperational)
        For Each btn As Button In {btnEdit, btnSubmit, btnVerify, btnClosePo, btnReturnToSupplier, btnExportTools}
            VistaControlStyling.StyleSecondaryButton(btn, UiDensityProfile.ErpOperational)
        Next
        VistaControlStyling.StyleDangerButton(btnCancelPo, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleDangerButton(btnDelete, UiDensityProfile.ErpOperational)
        For Each btn As Button In {btnEdit, btnSubmit, btnVerify, btnClosePo, btnCancelPo, btnReturnToSupplier, btnDelete, btnExportTools}
            btn.AutoSizeMode = AutoSizeMode.GrowAndShrink
            btn.MinimumSize = New System.Drawing.Size(0, VistaDpiHelper.ScalePx(30, Me))
            btn.Padding = New Padding(VistaDpiHelper.ScalePx(5, Me), 0, VistaDpiHelper.ScalePx(5, Me), 0)
        Next
    End Sub

    Private Sub ConfigureGrid()
        dgvOrders.Columns.Clear()
        Dim colOrderNum = dgvOrders.AddNotSortableColumn("colOrderNum", "PO Number", VistaDpiHelper.ScalePx(128, Me), VistaColumnKind.CriticalData)
        colOrderNum.SortMode = DataGridViewColumnSortMode.Programmatic

        Dim colVendor = dgvOrders.AddNotSortableColumn("colVendor", "Supplier", 200, VistaColumnKind.EllipsizableText)
        colVendor.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colVendor.MinimumWidth = VistaDpiHelper.ScalePx(200, Me)
        colVendor.SortMode = DataGridViewColumnSortMode.Programmatic

        Dim colStatus = dgvOrders.AddNotSortableColumn("colStatus", "Status", VistaDpiHelper.ScalePx(98, Me), VistaColumnKind.CriticalData)
        colStatus.SortMode = DataGridViewColumnSortMode.Programmatic

        Dim colOrderDate = dgvOrders.AddNotSortableColumn("colOrderDate", "Order Date", VistaDpiHelper.ScalePx(120, Me), VistaColumnKind.CriticalData)
        colOrderDate.SortMode = DataGridViewColumnSortMode.Programmatic

        Dim colExpected = dgvOrders.AddNotSortableColumn("colExpected", "Expected Delivery", VistaDpiHelper.ScalePx(154, Me), VistaColumnKind.CriticalData)
        colExpected.SortMode = DataGridViewColumnSortMode.Programmatic

        Dim colTotal = dgvOrders.AddNotSortableColumn("colTotal", "Total Amount", VistaDpiHelper.ScalePx(138, Me), VistaColumnKind.CriticalData)
        colTotal.ApplyCurrencyColumn()
        colTotal.SortMode = DataGridViewColumnSortMode.Programmatic
    End Sub

    Private Sub BindStatusFilter()
        cboStatus.Items.Clear()
        cboStatus.Items.Add("All")
        cboStatus.Items.Add(PurchaseOrderStatus.Draft.ToString())
        cboStatus.Items.Add(PurchaseOrderStatus.Submitted.ToString())
        cboStatus.Items.Add(PurchaseOrderStatus.Received.ToString())
        cboStatus.Items.Add(PurchaseOrderStatus.Verified.ToString())
        cboStatus.Items.Add(PurchaseOrderStatus.Closed.ToString())
        cboStatus.Items.Add(PurchaseOrderStatus.Cancelled.ToString())
        cboStatus.SelectedIndex = 0
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _poService Is Nothing Then Return
        Try
            Dim statusFilter As PurchaseOrderStatus? = Nothing
            If cboStatus.SelectedIndex > 0 Then
                statusFilter = DirectCast([Enum].Parse(GetType(PurchaseOrderStatus), cboStatus.SelectedItem.ToString()), PurchaseOrderStatus)
            End If
            If _vendorService IsNot Nothing Then
                Dim activeSuppliers = Await _vendorService.GetAllAsync(False)
                BindSupplierFilter(activeSuppliers)
            End If
            _allOrders = (Await _poService.GetAllAsync(statusFilter, txtSearch.Text)).ToList()
            ApplySupplierFilterAndSort()
        Catch ex As Exception
            _allOrders.Clear()
            _displayedOrders.Clear()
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
        BindSupplierFilter(New Vendor() {
            New Vendor() With {.Id = 1, .Name = "AgriChem Supplies"},
            New Vendor() With {.Id = 2, .Name = "FarmFresh Seeds Corp."},
            New Vendor() With {.Id = 3, .Name = "Golden Feeds Trading"}
        })
        _allOrders = New List(Of PurchaseOrder) From {
            New PurchaseOrder() With {.Id = 1, .OrderNumber = "PO-2026-0001", .VendorId = 1, .VendorName = "AgriChem Supplies", .Status = PurchaseOrderStatus.Draft, .OrderDate = nowUtc, .ExpectedDeliveryDate = Nothing, .TotalAmount = 10500D},
            New PurchaseOrder() With {.Id = 2, .OrderNumber = "PO-2026-0002", .VendorId = 2, .VendorName = "FarmFresh Seeds Corp.", .Status = PurchaseOrderStatus.Submitted, .OrderDate = nowUtc.AddDays(-2), .ExpectedDeliveryDate = nowUtc.AddDays(3), .TotalAmount = 19200D},
            New PurchaseOrder() With {.Id = 3, .OrderNumber = "PO-2026-0003", .VendorId = 3, .VendorName = "Golden Feeds Trading", .Status = PurchaseOrderStatus.Verified, .OrderDate = nowUtc.AddDays(-7), .ExpectedDeliveryDate = nowUtc.AddDays(-2), .TotalAmount = 24800D}
        }
        ApplySupplierFilterAndSort()
    End Sub

#If DEBUG Then
    Friend Sub ApplyPreviewState(state As String)
        Select Case If(state, String.Empty).Trim().ToLowerInvariant()
            Case "empty"
                _allOrders.Clear()
                _displayedOrders.Clear()
                dgvOrders.Rows.Clear()
                dgvOrders.Visible = False
                stateOverlay.ShowEmpty(
                    "No purchase orders match these filters",
                    "Clear the status, supplier, or search filter to view all purchase orders.",
                    "Clear Filters",
                    AddressOf ClearFiltersAndReload)
            Case "error"
                _allOrders.Clear()
                _displayedOrders.Clear()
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
        _suppressSupplierChanged = True
        Try
            cboStatus.SelectedIndex = 0
            cboSupplier.SelectedIndex = 0
        Finally
            _suppressSupplierChanged = False
        End Try
        _suppressSearchTextChanged = True
        Try
            If _searchDebounceTimer IsNot Nothing Then _searchDebounceTimer.Stop()
            txtSearch.Clear()
        Finally
            _suppressSearchTextChanged = False
        End Try
        Dim t = RefreshDataAsync()
    End Sub

    Private Sub BindSupplierFilter(suppliers As IEnumerable(Of Vendor))
        Dim prevId As Integer = 0
        Dim prevOpt = TryCast(cboSupplier.SelectedItem, SupplierFilterOption)
        If prevOpt IsNot Nothing Then prevId = prevOpt.VendorId

        _suppressSupplierChanged = True
        Try
            cboSupplier.Items.Clear()
            cboSupplier.Items.Add(New SupplierFilterOption(0, "All Suppliers"))
            If suppliers IsNot Nothing Then
                For Each s As Vendor In suppliers.OrderBy(Function(v) v.Name, StringComparer.OrdinalIgnoreCase)
                    cboSupplier.Items.Add(New SupplierFilterOption(s.Id, s.Name))
                Next
            End If
            Dim restoreIdx As Integer = 0
            If prevId > 0 Then
                For i As Integer = 1 To cboSupplier.Items.Count - 1
                    Dim opt = TryCast(cboSupplier.Items(i), SupplierFilterOption)
                    If opt IsNot Nothing AndAlso opt.VendorId = prevId Then
                        restoreIdx = i
                        Exit For
                    End If
                Next
            End If
            cboSupplier.SelectedIndex = restoreIdx
        Finally
            _suppressSupplierChanged = False
        End Try
    End Sub

    Private Sub ApplySupplierFilterAndSort()
        Dim selectedSupplierId As Integer = 0
        Dim opt = TryCast(cboSupplier.SelectedItem, SupplierFilterOption)
        If opt IsNot Nothing Then selectedSupplierId = opt.VendorId

        Dim filtered As IEnumerable(Of PurchaseOrder) = _allOrders
        If selectedSupplierId > 0 Then
            filtered = filtered.Where(Function(po) po.VendorId = selectedSupplierId)
        End If

        Dim sorted As List(Of PurchaseOrder) = filtered.ToList()
        sorted.Sort(Function(a As PurchaseOrder, b As PurchaseOrder) As Integer
                        Return CompareOrders(a, b, _sortColumnName, _sortDirection)
                    End Function)
        _displayedOrders = sorted
        BindGrid()
        UpdateSortGlyphs()
    End Sub

    Private Shared Function CompareOrders(a As PurchaseOrder, b As PurchaseOrder, colName As String, dir As SortOrder) As Integer
        If ReferenceEquals(a, b) Then Return 0
        If a Is Nothing Then Return -1
        If b Is Nothing Then Return 1

        Dim ascSign As Integer = If(dir = SortOrder.Descending, -1, 1)
        Dim cmp As Integer = 0

        Select Case colName
            Case "colOrderNum"
                cmp = StringComparer.OrdinalIgnoreCase.Compare(a.OrderNumber, b.OrderNumber) * ascSign
            Case "colVendor"
                cmp = StringComparer.OrdinalIgnoreCase.Compare(a.VendorName, b.VendorName) * ascSign
            Case "colStatus"
                cmp = StringComparer.OrdinalIgnoreCase.Compare(a.Status.ToString(), b.Status.ToString()) * ascSign
            Case "colExpected"
                ' Null ExpectedDeliveryDate always sorts last in both directions.
                If Not a.ExpectedDeliveryDate.HasValue AndAlso Not b.ExpectedDeliveryDate.HasValue Then
                    cmp = 0
                ElseIf Not a.ExpectedDeliveryDate.HasValue Then
                    Return 1
                ElseIf Not b.ExpectedDeliveryDate.HasValue Then
                    Return -1
                Else
                    cmp = DateTime.Compare(a.ExpectedDeliveryDate.Value, b.ExpectedDeliveryDate.Value) * ascSign
                End If
            Case "colTotal"
                cmp = Decimal.Compare(a.TotalAmount, b.TotalAmount) * ascSign
            Case Else
                cmp = DateTime.Compare(a.OrderDate, b.OrderDate) * ascSign
        End Select

        If cmp <> 0 Then Return cmp
        Return StringComparer.OrdinalIgnoreCase.Compare(a.OrderNumber, b.OrderNumber)
    End Function

    Private Sub UpdateSortGlyphs()
        For Each col As DataGridViewColumn In dgvOrders.Columns
            col.HeaderCell.SortGlyphDirection = If(
                String.Equals(col.Name, _sortColumnName, StringComparison.Ordinal),
                _sortDirection,
                SortOrder.None)
        Next
    End Sub

    Private Sub BindGrid()
        dgvOrders.Rows.Clear()
        If _displayedOrders.Count = 0 Then
            dgvOrders.Visible = False
            stateOverlay.ShowEmpty(
                "No purchase orders match these filters",
                "Clear the status, supplier, or search filter to view all purchase orders.",
                "Clear Filters",
                AddressOf ClearFiltersAndReload)
            Return
        End If

        dgvOrders.Visible = True
        stateOverlay.HideOverlay()
        For Each po As PurchaseOrder In _displayedOrders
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
                Case PurchaseOrderStatus.Cancelled
                    tone = VistaStatusTone.Danger
                Case Else
                    tone = VistaStatusTone.Info
            End Select
            dgvOrders.Rows(rowIdx).Cells("colStatus").ApplyStatusCellStyle(tone)
        Next
    End Sub

    Private Function GetSelectedOrder() As PurchaseOrder
        If dgvOrders.CurrentRow Is Nothing OrElse dgvOrders.CurrentRow.Index < 0 OrElse dgvOrders.CurrentRow.Index >= _displayedOrders.Count Then
            Return Nothing
        End If
        Return _displayedOrders(dgvOrders.CurrentRow.Index)
    End Function

    Private Async Sub btnNew_Click(sender As Object, e As EventArgs) Handles btnNew.Click
        If _poService Is Nothing OrElse _vendorService Is Nothing OrElse _catalogService Is Nothing Then Return
        Dim vendors = Await _vendorService.GetAllAsync(False)
        Dim products = Await _catalogService.GetActiveProductsLookupAsync()
        Using dlg As New PurchaseOrderEditorDialog(_poService, vendors, products, Nothing, _catalogService)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                Await RefreshDataAsync()
                RaiseEvent DataMutated(Me, EventArgs.Empty)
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
        Using dlg As New PurchaseOrderEditorDialog(_poService, vendors, products, fullPo, _catalogService)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                Await RefreshDataAsync()
                RaiseEvent DataMutated(Me, EventArgs.Empty)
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

    Private Async Sub btnCancelPo_Click(sender As Object, e As EventArgs) Handles btnCancelPo.Click
        Dim selected As PurchaseOrder = GetSelectedOrder()
        If selected Is Nothing OrElse _poService Is Nothing Then Return
        If selected.Status <> PurchaseOrderStatus.Submitted Then
            ProcurementShellHelper.ShowWarning(FindForm(), "Only Submitted purchase orders can be cancelled.")
            Return
        End If
        Using dlg As New CancelPurchaseOrderDialog(_poService, selected)
            Dim dr As DialogResult = dlg.ShowDialog(FindForm())
            If dr = DialogResult.OK OrElse dr = DialogResult.Retry Then
                Await RefreshDataAsync()
                If dr = DialogResult.OK Then RaiseEvent DataMutated(Me, EventArgs.Empty)
            End If
        End Using
    End Sub

    Private Async Sub btnReturnToSupplier_Click(sender As Object, e As EventArgs) Handles btnReturnToSupplier.Click
        Dim selected As PurchaseOrder = GetSelectedOrder()
        If selected Is Nothing OrElse _returnService Is Nothing Then Return
        If selected.Status <> PurchaseOrderStatus.Received AndAlso
           selected.Status <> PurchaseOrderStatus.Verified AndAlso
           selected.Status <> PurchaseOrderStatus.Closed Then
            ProcurementShellHelper.ShowWarning(FindForm(), "Only Received, Verified, or Closed purchase orders can be returned to supplier.")
            Return
        End If
        Using dlg As New VendorReturnDialog(_returnService, selected)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                Await RefreshDataAsync()
                RaiseEvent DataMutated(Me, EventArgs.Empty)
            End If
        End Using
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
            ("Print Selected PO...", hasSelected, Sub()
                                                      Dim t = ExportSelectedPoPdfAsync()
                                                  End Sub),
            ("Supplier Returns...", _returnService IsNot Nothing, Sub()
                                                                       Using dlg As New VendorReturnHistoryDialog(_returnService, _vendorService, _receivingService, SessionContext.CurrentRole)
                                                                           dlg.ShowDialog(FindForm())
                                                                       End Using
                                                                   End Sub)
        })
    End Sub

    Private Async Function ExportSelectedPoPdfAsync() As Task
        Dim selected As PurchaseOrder = GetSelectedOrder()
        If selected Is Nothing OrElse _poService Is Nothing Then Return
        Try
            Dim fullPo As PurchaseOrder = Await _poService.GetByIdAsync(selected.Id)
            If fullPo Is Nothing Then fullPo = selected
            Dim vendor As Vendor = If(_vendorService IsNot Nothing, Await _vendorService.GetByIdAsync(fullPo.VendorId), Nothing)
            Dim vatCfg As VatConfigSnapshot = If(_receivingService IsNot Nothing, Await _receivingService.GetVatConfigurationAsync(), Nothing)
            Dim pdf As ReportPdfResult = ProcurementPdfReportExporter.GeneratePurchaseOrderPdf(fullPo, vendor, vatCfg)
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
            RaiseEvent DataMutated(Me, EventArgs.Empty)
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

    Private Async Sub cboStatus_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboStatus.SelectedIndexChanged
        If _poService IsNot Nothing Then
            Await RefreshDataAsync()
        End If
    End Sub

    Private Sub cboSupplier_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboSupplier.SelectedIndexChanged
        If _suppressSupplierChanged Then Return
        ApplySupplierFilterAndSort()
    End Sub

    Private Sub dgvOrders_ColumnHeaderMouseClick(sender As Object, e As DataGridViewCellMouseEventArgs) Handles dgvOrders.ColumnHeaderMouseClick
        If e.ColumnIndex < 0 OrElse e.ColumnIndex >= dgvOrders.Columns.Count Then Return
        Dim clickedCol As String = dgvOrders.Columns(e.ColumnIndex).Name
        If String.Equals(_sortColumnName, clickedCol, StringComparison.Ordinal) Then
            _sortDirection = If(_sortDirection = SortOrder.Ascending, SortOrder.Descending, SortOrder.Ascending)
        Else
            _sortColumnName = clickedCol
            _sortDirection = If(String.Equals(clickedCol, "colOrderDate", StringComparison.Ordinal), SortOrder.Descending, SortOrder.Ascending)
        End If
        ApplySupplierFilterAndSort()
    End Sub

    Private Sub InitializeSearchTimer()
        _searchDebounceTimer = New System.Windows.Forms.Timer() With {.Interval = 250}
        AddHandler _searchDebounceTimer.Tick, AddressOf OnSearchDebounceTick
    End Sub

    Private Sub DisposeSearchTimer()
        If _searchDebounceTimer IsNot Nothing Then
            RemoveHandler _searchDebounceTimer.Tick, AddressOf OnSearchDebounceTick
            _searchDebounceTimer.Stop()
            _searchDebounceTimer.Dispose()
            _searchDebounceTimer = Nothing
        End If
    End Sub

    Protected Overrides Sub OnHandleDestroyed(e As EventArgs)
        DisposeSearchTimer()
        MyBase.OnHandleDestroyed(e)
    End Sub

    Private Sub txtSearch_TextChanged(sender As Object, e As EventArgs) Handles txtSearch.TextChanged
        If _suppressSearchTextChanged OrElse _poService Is Nothing OrElse _searchDebounceTimer Is Nothing OrElse IsDisposed Then Return
        _searchDebounceTimer.Stop()
        _searchDebounceTimer.Start()
    End Sub

    Private Async Sub txtSearch_KeyDown(sender As Object, e As KeyEventArgs) Handles txtSearch.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            If _searchDebounceTimer IsNot Nothing Then _searchDebounceTimer.Stop()
            If _poService IsNot Nothing Then
                Await RefreshDataAsync()
            End If
        End If
    End Sub

    Private Async Sub OnSearchDebounceTick(sender As Object, e As EventArgs)
        If _searchDebounceTimer IsNot Nothing Then _searchDebounceTimer.Stop()
        If IsDisposed OrElse Not IsHandleCreated OrElse _poService Is Nothing Then Return
        Await RefreshDataAsync()
    End Sub

    Private NotInheritable Class SupplierFilterOption
        Public ReadOnly VendorId As Integer
        Public ReadOnly DisplayName As String

        Public Sub New(vendorId As Integer, displayName As String)
            Me.VendorId = vendorId
            Me.DisplayName = displayName
        End Sub

        Public Overrides Function ToString() As String
            Return DisplayName
        End Function
    End Class
End Class
