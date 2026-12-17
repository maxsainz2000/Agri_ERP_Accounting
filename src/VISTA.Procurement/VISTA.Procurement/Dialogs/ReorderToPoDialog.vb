Option Strict On
Option Explicit On
Option Compare Binary

Imports System.ComponentModel
Imports System.Globalization
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.UI

Public Class ReorderToPoDialog
    Private NotInheritable Class BuilderRow
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property SourceLabel As String = String.Empty
        Public Property SuggestionId As Integer?
        Public Property RestockRequestId As Integer?
        Public Property Breakdown As ReorderCalculationBreakdownDto
        Public Property QuantityOrdered As Integer
        Public Property UnitCost As Decimal
    End Class

    Private ReadOnly _reorderService As ReorderService
    Private ReadOnly _vendorProductService As VendorProductService
    Private ReadOnly _vendors As List(Of Vendor)
    Private ReadOnly _rows As New List(Of BuilderRow)()
    Private _catalogCostByProductId As New Dictionary(Of Integer, Decimal)()

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property CreatedOrder As PurchaseOrder

    Public Sub New(
        reorderService As ReorderService,
        vendorProductService As VendorProductService,
        activeVendors As IReadOnlyList(Of Vendor),
        Optional selectedSuggestions As IReadOnlyList(Of ReorderSuggestion) = Nothing,
        Optional selectedRequests As IReadOnlyList(Of RestockRequest) = Nothing)

        InitializeComponent()
        _reorderService = reorderService
        _vendorProductService = vendorProductService
        _vendors = If(activeVendors, Array.Empty(Of Vendor)()).Where(Function(v) Not v.IsDeleted).OrderBy(Function(v) v.Name).ToList()

        BuildInitialRows(selectedSuggestions, selectedRequests)
        ApplyTheme()
        ConfigureGrid()
        BindSuppliers()

        AddHandler cboSupplier.SelectedIndexChanged, AddressOf OnSupplierChangedAsync
        AddHandler dgvLines.CellEndEdit, AddressOf OnGridCellEndEdit
        AddHandler Shown, AddressOf OnDialogShownAsync
    End Sub

    Private Sub BuildInitialRows(
        suggestions As IReadOnlyList(Of ReorderSuggestion),
        requests As IReadOnlyList(Of RestockRequest))

        _rows.Clear()
        If suggestions IsNot Nothing Then
            For Each s As ReorderSuggestion In suggestions
                _rows.Add(New BuilderRow() With {
                    .ProductId = s.ProductId,
                    .ProductName = s.ProductName,
                    .SourceLabel = $"Suggestion #{s.Id}",
                    .SuggestionId = s.Id,
                    .QuantityOrdered = Math.Max(1, s.SuggestedQuantity),
                    .UnitCost = 100.00D
                })
            Next
        End If
        If requests IsNot Nothing Then
            For Each r As RestockRequest In requests
                _rows.Add(New BuilderRow() With {
                    .ProductId = r.ProductId,
                    .ProductName = r.ProductName,
                    .SourceLabel = r.DisplayCode,
                    .RestockRequestId = r.Id,
                    .QuantityOrdered = Math.Max(1, r.RequestedQuantity),
                    .UnitCost = 100.00D
                })
            Next
        End If
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        ForeColor = UiThemePalette.Text
        Font = UiThemePalette.BodyFont
        tlpRoot.BackColor = UiThemePalette.Bg
        pnlHeaderCard.CardPaddingLogical = 10
        tlpHeader.BackColor = UiThemePalette.Surface
        tlpFooter.BackColor = UiThemePalette.Bg
        flpButtons.BackColor = UiThemePalette.Bg
        lblHeading.Font = UiThemePalette.SectionHeaderFont
        lblTotal.Font = UiThemePalette.SectionHeaderFont
        lblTotal.ForeColor = UiThemePalette.Primary

        dgvLines.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvLines.AlternatingRowsDefaultCellStyle = New DataGridViewCellStyle()
        dgvLines.ReadOnly = False
        dgvLines.EditMode = DataGridViewEditMode.EditOnEnter

        VistaControlStyling.StylePrimaryButton(btnCreatePo, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvLines.Columns.Clear()
        Dim colProd = dgvLines.AddNotSortableColumn("colProduct", "Product", 180, VistaColumnKind.EllipsizableText)
        colProd.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProd.MinimumWidth = VistaDpiHelper.ScalePx(180, Me)
        colProd.ReadOnly = True

        Dim colSrc = dgvLines.AddNotSortableColumn("colSource", "Source", VistaDpiHelper.ScalePx(120, Me), VistaColumnKind.CriticalData)
        colSrc.ReadOnly = True

        Dim colStock = dgvLines.AddNotSortableColumn("colStock", "Stock", VistaDpiHelper.ScalePx(62, Me), VistaColumnKind.CriticalData)
        colStock.ReadOnly = True
        colStock.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colOnOrd = dgvLines.AddNotSortableColumn("colOnOrder", "On Ord", VistaDpiHelper.ScalePx(62, Me), VistaColumnKind.CriticalData)
        colOnOrd.ReadOnly = True
        colOnOrd.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colVel = dgvLines.AddNotSortableColumn("colVelocity", "30d/d", VistaDpiHelper.ScalePx(62, Me), VistaColumnKind.CriticalData)
        colVel.ReadOnly = True
        colVel.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colRop = dgvLines.AddNotSortableColumn("colRop", "ROP", VistaDpiHelper.ScalePx(62, Me), VistaColumnKind.CriticalData)
        colRop.ReadOnly = True
        colRop.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colQty = dgvLines.AddNotSortableColumn("colQty", "Order Qty", VistaDpiHelper.ScalePx(84, Me), VistaColumnKind.CriticalData)
        colQty.ReadOnly = False
        colQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colCost = dgvLines.AddNotSortableColumn("colCost", "Unit Cost", VistaDpiHelper.ScalePx(96, Me), VistaColumnKind.CriticalData)
        colCost.ReadOnly = False
        colCost.ApplyCurrencyColumn()

        Dim colTotal = dgvLines.AddNotSortableColumn("colLineTotal", "Line Total", VistaDpiHelper.ScalePx(106, Me), VistaColumnKind.CriticalData)
        colTotal.ReadOnly = True
        colTotal.ApplyCurrencyColumn()

        For Each col As DataGridViewColumn In dgvLines.Columns
            If col.ReadOnly Then
                col.DefaultCellStyle.BackColor = UiThemePalette.SurfaceMuted
                col.DefaultCellStyle.ForeColor = UiThemePalette.Muted
            Else
                col.DefaultCellStyle.BackColor = UiThemePalette.Surface
                col.DefaultCellStyle.ForeColor = UiThemePalette.Text
                col.DefaultCellStyle.Font = UiThemePalette.HeaderFont
            End If
        Next
    End Sub

    Private Sub BindSuppliers()
        cboSupplier.DisplayMember = "Name"
        cboSupplier.ValueMember = "Id"
        cboSupplier.DataSource = _vendors
        If _vendors.Count > 0 Then
            cboSupplier.SelectedIndex = 0
            ApplyDefaultDeliveryDate()
        End If
    End Sub

    Private Async Sub OnDialogShownAsync(sender As Object, e As EventArgs)
        Await LoadBreakdownsAndCatalogAsync()
        BindGrid()
    End Sub

    Private Async Sub OnSupplierChangedAsync(sender As Object, e As EventArgs)
        ApplyDefaultDeliveryDate()
        Await LoadCatalogCostsForSelectedSupplierAsync()
        For Each r As BuilderRow In _rows
            Dim cost As Decimal = 0D
            If _catalogCostByProductId.TryGetValue(r.ProductId, cost) AndAlso cost > 0D Then
                r.UnitCost = cost
            End If
        Next
        BindGrid()
    End Sub

    Private Sub ApplyDefaultDeliveryDate()
        Dim v As Vendor = TryCast(cboSupplier.SelectedItem, Vendor)
        If v Is Nothing Then Return
        dtpExpected.Value = ManilaBusinessClock.TodayManila().AddDays(Math.Max(0, v.DefaultLeadTimeDays))
    End Sub

    Private Async Function LoadBreakdownsAndCatalogAsync() As Task
        If _reorderService IsNot Nothing AndAlso _rows.Count > 0 Then
            Try
                Dim breakdowns = Await _reorderService.GetCalculationBreakdownsAsync(_rows.Select(Function(r) r.ProductId).Distinct())
                For Each r As BuilderRow In _rows
                    Dim bd As ReorderCalculationBreakdownDto = Nothing
                    If breakdowns.TryGetValue(r.ProductId, bd) Then
                        r.Breakdown = bd
                    End If
                Next
            Catch
            End Try
        End If
        Await LoadCatalogCostsForSelectedSupplierAsync()
        For Each r As BuilderRow In _rows
            Dim cost As Decimal = 0D
            If _catalogCostByProductId.TryGetValue(r.ProductId, cost) AndAlso cost > 0D Then
                r.UnitCost = cost
            End If
        Next
    End Function

    Private Async Function LoadCatalogCostsForSelectedSupplierAsync() As Task
        _catalogCostByProductId.Clear()
        If _vendorProductService Is Nothing Then Return
        Dim v As Vendor = TryCast(cboSupplier.SelectedItem, Vendor)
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

    Private Sub BindGrid()
        dgvLines.Rows.Clear()
        Dim total As Decimal = 0D
        For Each r As BuilderRow In _rows
            Dim lineTotal As Decimal = Math.Round(CDec(r.QuantityOrdered) * r.UnitCost, 2, MidpointRounding.ToEven)
            total += lineTotal
            Dim stockText As String = If(r.Breakdown IsNot Nothing, r.Breakdown.CurrentStock.ToString("N0"), "-")
            Dim onOrdText As String = If(r.Breakdown IsNot Nothing, r.Breakdown.OnOrderQty.ToString("N0"), "-")
            Dim velText As String = If(r.Breakdown IsNot Nothing, r.Breakdown.AvgDailySales.ToString("N2"), "-")
            Dim ropText As String = If(r.Breakdown IsNot Nothing, r.Breakdown.ReorderPoint.ToString("N0"), "-")
            Dim idx As Integer = dgvLines.Rows.Add(
                r.ProductName,
                r.SourceLabel,
                stockText,
                onOrdText,
                velText,
                ropText,
                r.QuantityOrdered,
                r.UnitCost.ToString("N2"),
                lineTotal.ToString("N2"))
            dgvLines.Rows(idx).Tag = r
        Next
        lblTotal.Text = $"Estimated Draft PO Total: ₱{total:N2}"
        btnCreatePo.Enabled = (_vendors.Count > 0 AndAlso _rows.Count > 0)
    End Sub

    Private Sub OnGridCellEndEdit(sender As Object, e As DataGridViewCellEventArgs)
        If e.RowIndex < 0 OrElse e.RowIndex >= _rows.Count Then Return
        Dim row As DataGridViewRow = dgvLines.Rows(e.RowIndex)
        Dim item As BuilderRow = _rows(e.RowIndex)

        Dim qtyParsed As Integer
        If Integer.TryParse(Convert.ToString(row.Cells("colQty").Value, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, qtyParsed) AndAlso qtyParsed > 0 Then
            item.QuantityOrdered = qtyParsed
        End If

        Dim rawCost As String = Convert.ToString(row.Cells("colCost").Value, CultureInfo.InvariantCulture)?.Replace("₱", "").Replace(",", "").Trim()
        Dim costParsed As Decimal
        If Decimal.TryParse(rawCost, NumberStyles.Number, CultureInfo.InvariantCulture, costParsed) AndAlso costParsed >= 0.01D Then
            item.UnitCost = Math.Round(costParsed, 4, MidpointRounding.ToEven)
        End If

        Dim lineTotal As Decimal = Math.Round(CDec(item.QuantityOrdered) * item.UnitCost, 2, MidpointRounding.ToEven)
        row.Cells("colQty").Value = item.QuantityOrdered
        row.Cells("colCost").Value = item.UnitCost.ToString("N2")
        row.Cells("colLineTotal").Value = lineTotal.ToString("N2")

        Dim sumTotal As Decimal = _rows.Sum(Function(x) Math.Round(CDec(x.QuantityOrdered) * x.UnitCost, 2, MidpointRounding.ToEven))
        lblTotal.Text = $"Estimated Draft PO Total: ₱{sumTotal:N2}"
    End Sub

    Private Async Sub btnCreatePo_Click(sender As Object, e As EventArgs) Handles btnCreatePo.Click
        Dim v As Vendor = TryCast(cboSupplier.SelectedItem, Vendor)
        If _reorderService Is Nothing OrElse v Is Nothing OrElse _rows.Count = 0 Then Return

        btnCreatePo.Enabled = False
        Try
            Dim req As New ConvertReorderToPoRequest() With {
                .VendorId = v.Id,
                .ExpectedDeliveryDate = dtpExpected.Value.Date,
                .Notes = txtNotes.Text,
                .Lines = _rows.Select(Function(r) New ConvertReorderToPoLineDto() With {
                    .ProductId = r.ProductId,
                    .QuantityOrdered = r.QuantityOrdered,
                    .UnitCost = r.UnitCost,
                    .SuggestionId = r.SuggestionId,
                    .RestockRequestId = r.RestockRequestId
                }).ToList()
            }
            CreatedOrder = Await _reorderService.ConvertToDraftPoAsync(req)
            DialogResult = DialogResult.OK
            Close()
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(Me, ex.Message)
            btnCreatePo.Enabled = True
        End Try
    End Sub

    Public Sub LoadPreviewSampleData()
        _rows.Clear()
        _rows.Add(New BuilderRow() With {
            .ProductId = 1,
            .ProductName = "Complete Fertilizer (14-14-14)",
            .SourceLabel = "REQ-0001",
            .QuantityOrdered = 25,
            .UnitCost = 1050.00D,
            .Breakdown = New ReorderCalculationBreakdownDto() With {
                .CurrentStock = 4, .OnOrderQty = 0, .AvgDailySales = 2.5D, .ReorderPoint = 20
            }
        })
        _rows.Add(New BuilderRow() With {
            .ProductId = 2,
            .ProductName = "Hybrid Corn Seeds 5kg",
            .SourceLabel = "Suggestion #4",
            .QuantityOrdered = 15,
            .UnitCost = 880.00D,
            .Breakdown = New ReorderCalculationBreakdownDto() With {
                .CurrentStock = 3, .OnOrderQty = 5, .AvgDailySales = 1.2D, .ReorderPoint = 12
            }
        })
        BindGrid()
    End Sub
End Class
