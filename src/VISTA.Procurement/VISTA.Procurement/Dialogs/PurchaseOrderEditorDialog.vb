Option Strict On
Option Explicit On
Option Compare Binary

Imports System.ComponentModel
Imports System.Drawing
Imports System.Globalization
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.UI

Public Class PurchaseOrderEditorDialog
    Private ReadOnly _poService As PurchaseOrderService
    Private ReadOnly _vendorProductService As VendorProductService
    Private ReadOnly _vendors As List(Of Vendor)
    Private ReadOnly _products As List(Of ProductLookupDto)
    Private _existing As PurchaseOrder
    Private ReadOnly _lines As New List(Of CreatePOLineDto)()
    Private _catalogCostByProductId As New Dictionary(Of Integer, Decimal)()

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property SavedOrder As PurchaseOrder

    Public Sub New(
        poService As PurchaseOrderService,
        activeVendors As IReadOnlyList(Of Vendor),
        activeProducts As IReadOnlyList(Of ProductLookupDto),
        Optional existing As PurchaseOrder = Nothing,
        Optional vendorProductService As VendorProductService = Nothing)

        InitializeComponent()
        _poService = poService
        _vendorProductService = vendorProductService
        _vendors = If(activeVendors, Array.Empty(Of Vendor)()).Where(Function(v) Not v.IsDeleted).OrderBy(Function(v) v.Name).ToList()
        _products = If(activeProducts, Array.Empty(Of ProductLookupDto)()).OrderBy(Function(p) p.Name).ToList()
        _existing = existing

        ApplyTheme()
        ConfigureGrid()
        BindLookups()
        BindExisting()

        AddHandler cboVendor.SelectedIndexChanged, AddressOf OnVendorChangedAsync
        AddHandler cboProduct.SelectedIndexChanged, Sub(s, e) ApplyCatalogDefaultCost()
        AddHandler Shown, AddressOf OnDialogShownAsync
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        ForeColor = UiThemePalette.Text
        Font = UiThemePalette.BodyFont
        tlpRoot.BackColor = UiThemePalette.Bg
        tlpHeaderFields.BackColor = UiThemePalette.Bg
        pnlAddLineCard.CardPaddingLogical = 10
        pnlLinesCard.CardPaddingLogical = 10
        tlpAddLine.BackColor = UiThemePalette.Surface
        tlpFooter.BackColor = UiThemePalette.Bg
        flpButtons.BackColor = UiThemePalette.Bg
        lblHeading.Font = UiThemePalette.SectionHeaderFont
        lblHeading.ForeColor = UiThemePalette.Text
        lblTotal.Font = UiThemePalette.SectionHeaderFont
        lblTotal.ForeColor = UiThemePalette.Primary
        lblError.ForeColor = UiThemePalette.DangerText
        dgvLines.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvLines.ReadOnly = False
        dgvLines.EditMode = DataGridViewEditMode.EditOnEnter
        VistaControlStyling.StyleSecondaryButton(btnAddLine, UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnSave, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvLines.Columns.Clear()
        Dim colProd = dgvLines.AddNotSortableColumn("colProduct", "Product", 220, VistaColumnKind.EllipsizableText)
        colProd.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProd.MinimumWidth = VistaDpiHelper.ScalePx(220, Me)
        colProd.ReadOnly = True

        Dim colQty = dgvLines.AddNotSortableColumn("colQty", "Qty", VistaDpiHelper.ScalePx(80, Me), VistaColumnKind.CriticalData)
        colQty.ReadOnly = False
        colQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colQty.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colCost = dgvLines.AddNotSortableColumn("colUnitCost", "Unit Cost", VistaDpiHelper.ScalePx(110, Me), VistaColumnKind.CriticalData)
        colCost.ReadOnly = False
        colCost.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colCost.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colLineTotal = dgvLines.AddNotSortableColumn("colLineTotal", "Line Total", VistaDpiHelper.ScalePx(120, Me), VistaColumnKind.CriticalData)
        colLineTotal.ReadOnly = True
        colLineTotal.ApplyCurrencyColumn()

        dgvLines.AddNotSortableColumn(New DataGridViewButtonColumn() With {.Name = "colRemove", .HeaderText = "Action", .Text = "Remove", .UseColumnTextForButtonValue = True, .Width = VistaDpiHelper.ScalePx(85, Me)}, VistaColumnKind.CriticalData)
    End Sub

    Private Sub BindLookups()
        cboVendor.DisplayMember = "Name"
        cboVendor.ValueMember = "Id"
        cboVendor.DataSource = _vendors

        cboProduct.DisplayMember = "Name"
        cboProduct.ValueMember = "Id"
        cboProduct.DataSource = _products
    End Sub

    Private Sub BindExisting()
        _lines.Clear()
        If _existing Is Nothing Then
            Text = "New Purchase Order"
            lblHeading.Text = "New Draft Purchase Order"
            dtpExpected.Checked = True
            dtpExpected.Value = ManilaBusinessClock.TodayManila().AddDays(5)
        Else
            Text = $"Edit Draft PO — {_existing.OrderNumber}"
            lblHeading.Text = $"Edit Draft PO — {_existing.OrderNumber}"
            Dim vIdx As Integer = _vendors.FindIndex(Function(v) v.Id = _existing.VendorId)
            If vIdx >= 0 Then cboVendor.SelectedIndex = vIdx
            If _existing.ExpectedDeliveryDate.HasValue Then
                dtpExpected.Checked = True
                dtpExpected.Value = ProcurementDateNormalization.ToManilaDate(_existing.ExpectedDeliveryDate.Value)
            Else
                dtpExpected.Checked = False
            End If
            txtNotes.Text = If(_existing.Notes, String.Empty)
            For Each line As PurchaseOrderLine In _existing.Lines
                _lines.Add(New CreatePOLineDto() With {
                    .ProductId = line.ProductId,
                    .ProductName = line.ProductName,
                    .QuantityOrdered = line.QuantityOrdered,
                    .UnitCost = line.UnitCost
                })
            Next
        End If
        RefreshLinesGrid()
    End Sub

    Private Async Sub OnDialogShownAsync(sender As Object, e As EventArgs)
        Await LoadVendorCatalogCostsAsync()
        If _existing Is Nothing Then
            ApplyVendorDefaultLeadTime()
        End If
        ApplyCatalogDefaultCost()
    End Sub

    Private Async Sub OnVendorChangedAsync(sender As Object, e As EventArgs)
        If _existing Is Nothing Then
            ApplyVendorDefaultLeadTime()
        End If
        Await LoadVendorCatalogCostsAsync()
        ApplyCatalogDefaultCost()
    End Sub

    Private Sub ApplyVendorDefaultLeadTime()
        Dim v As Vendor = TryCast(cboVendor.SelectedItem, Vendor)
        If v Is Nothing Then Return
        dtpExpected.Checked = True
        dtpExpected.Value = ManilaBusinessClock.TodayManila().AddDays(Math.Max(0, v.DefaultLeadTimeDays))
    End Sub

    Private Async Function LoadVendorCatalogCostsAsync() As Task
        _catalogCostByProductId.Clear()
        If _vendorProductService Is Nothing Then Return
        Dim v As Vendor = TryCast(cboVendor.SelectedItem, Vendor)
        If v Is Nothing Then Return
        Try
            Dim entries = Await _vendorProductService.GetByVendorAsync(v.Id, includeDeleted:=False)
            For Each entry As VendorProduct In entries
                If entry.LastUnitCost > 0D Then
                    _catalogCostByProductId(entry.ProductId) = entry.LastUnitCost
                End If
            Next
        Catch
        End Try
    End Function

    Private Sub ApplyCatalogDefaultCost()
        Dim prod As ProductLookupDto = TryCast(cboProduct.SelectedItem, ProductLookupDto)
        If prod Is Nothing Then Return
        Dim lastCost As Decimal = 0D
        If _catalogCostByProductId.TryGetValue(prod.Id, lastCost) AndAlso lastCost > 0D Then
            nudCost.Value = Math.Max(nudCost.Minimum, Math.Min(nudCost.Maximum, lastCost))
        End If
    End Sub

    Private Sub RefreshLinesGrid()
        dgvLines.Rows.Clear()
        For Each l As CreatePOLineDto In _lines
            Dim lineTotal As Decimal = Math.Round(CDec(l.QuantityOrdered) * l.UnitCost, 2, MidpointRounding.ToEven)
            dgvLines.Rows.Add(
                l.ProductName,
                l.QuantityOrdered.ToString(CultureInfo.InvariantCulture),
                l.UnitCost.ToString("0.00", CultureInfo.InvariantCulture),
                $"₱{lineTotal:N2}")
        Next
        UpdateOrderTotalLabel()
    End Sub

    Private Sub UpdateOrderTotalLabel()
        Dim total As Decimal = _lines.Sum(Function(l) Math.Round(CDec(l.QuantityOrdered) * l.UnitCost, 2, MidpointRounding.ToEven))
        lblTotal.Text = $"Total: ₱{Math.Round(total, 2, MidpointRounding.ToEven):N2}"
    End Sub

    Private Sub dgvLines_CellEndEdit(sender As Object, e As DataGridViewCellEventArgs) Handles dgvLines.CellEndEdit
        If e.RowIndex < 0 OrElse e.RowIndex >= _lines.Count Then Return
        Dim colName As String = dgvLines.Columns(e.ColumnIndex).Name
        Dim line As CreatePOLineDto = _lines(e.RowIndex)
        Dim row As DataGridViewRow = dgvLines.Rows(e.RowIndex)
        lblError.Visible = False

        If colName = "colQty" Then
            Dim parsedQty As Integer
            If Not Integer.TryParse(Convert.ToString(row.Cells("colQty").Value, CultureInfo.InvariantCulture), parsedQty) OrElse parsedQty <= 0 Then
                lblError.Text = "Quantity must be a positive integer."
                lblError.Visible = True
                row.Cells("colQty").Value = line.QuantityOrdered.ToString(CultureInfo.InvariantCulture)
                Return
            End If
            line.QuantityOrdered = parsedQty
        ElseIf colName = "colUnitCost" Then
            Dim parsedCost As Decimal
            If Not Decimal.TryParse(Convert.ToString(row.Cells("colUnitCost").Value, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, parsedCost) OrElse parsedCost < 0.01D Then
                lblError.Text = "Unit cost must be at least 0.01."
                lblError.Visible = True
                row.Cells("colUnitCost").Value = line.UnitCost.ToString("0.00", CultureInfo.InvariantCulture)
                Return
            End If
            line.UnitCost = Math.Round(parsedCost, 4, MidpointRounding.ToEven)
            row.Cells("colUnitCost").Value = line.UnitCost.ToString("0.00", CultureInfo.InvariantCulture)
        Else
            Return
        End If

        Dim lineTotal As Decimal = Math.Round(CDec(line.QuantityOrdered) * line.UnitCost, 2, MidpointRounding.ToEven)
        row.Cells("colLineTotal").Value = $"₱{lineTotal:N2}"
        UpdateOrderTotalLabel()
    End Sub

    Private Sub btnAddLine_Click(sender As Object, e As EventArgs) Handles btnAddLine.Click
        lblError.Visible = False
        Dim prod As ProductLookupDto = TryCast(cboProduct.SelectedItem, ProductLookupDto)
        If prod Is Nothing Then
            lblError.Text = "Select an active product."
            lblError.Visible = True
            Return
        End If
        If _lines.Any(Function(x) x.ProductId = prod.Id) Then
            lblError.Text = $"'{prod.Name}' is already on this purchase order."
            lblError.Visible = True
            Return
        End If

        _lines.Add(New CreatePOLineDto() With {
            .ProductId = prod.Id,
            .ProductName = prod.Name,
            .QuantityOrdered = CInt(nudQty.Value),
            .UnitCost = Math.Round(nudCost.Value, 4, MidpointRounding.ToEven)
        })
        RefreshLinesGrid()
    End Sub

    Private Sub dgvLines_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvLines.CellContentClick
        If e.RowIndex < 0 OrElse e.RowIndex >= _lines.Count Then Return
        If dgvLines.Columns(e.ColumnIndex).Name = "colRemove" Then
            _lines.RemoveAt(e.RowIndex)
            RefreshLinesGrid()
        End If
    End Sub

    Private Async Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        lblError.Visible = False
        Dim vendor As Vendor = TryCast(cboVendor.SelectedItem, Vendor)
        If vendor Is Nothing Then
            lblError.Text = "Select an active supplier."
            lblError.Visible = True
            Return
        End If
        If _lines.Count = 0 Then
            lblError.Text = "Add at least one line item."
            lblError.Visible = True
            Return
        End If

        btnSave.Enabled = False
        Dim conflictEx As ConcurrencyConflictException = Nothing
        Try
            Dim req As New SavePurchaseOrderRequest() With {
                .PurchaseOrderId = If(_existing IsNot Nothing, CType(_existing.Id, Integer?), Nothing),
                .VendorId = vendor.Id,
                .ExpectedDeliveryDate = If(dtpExpected.Checked, CType(dtpExpected.Value.Date, DateTime?), Nothing),
                .Notes = txtNotes.Text,
                .ExpectedRowVersion = If(_existing IsNot Nothing, CType(_existing.RowVersion, ULong?), Nothing),
                .Lines = _lines.ToList()
            }

            If _existing Is Nothing Then
                SavedOrder = Await _poService.CreateDraftAsync(req)
            Else
                SavedOrder = Await _poService.UpdateDraftAsync(req)
            End If

            DialogResult = DialogResult.OK
            Close()
            Return
        Catch ex As ConcurrencyConflictException
            conflictEx = ex
        Catch ex As Exception
            lblError.Text = ex.Message
            lblError.Visible = True
        Finally
            If Not IsDisposed Then
                btnSave.Enabled = True
            End If
        End Try

        If conflictEx IsNot Nothing Then
            Using conflict As New ConcurrencyConflictForm(conflictEx.Message)
                If conflict.ShowDialog(Me) = DialogResult.Retry AndAlso _existing IsNot Nothing Then
                    Dim fresh As PurchaseOrder = Await _poService.GetByIdAsync(_existing.Id)
                    If fresh IsNot Nothing AndAlso fresh.Status = PurchaseOrderStatus.Draft AndAlso Not fresh.IsDeleted Then
                        _existing = fresh
                        BindExisting()
                    Else
                        DialogResult = DialogResult.Cancel
                        Close()
                    End If
                Else
                    DialogResult = DialogResult.Cancel
                    Close()
                End If
            End Using
        End If
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub
End Class
