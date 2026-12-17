Option Strict On
Option Explicit On
Option Compare Binary

Imports System.ComponentModel
Imports System.Globalization
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Services
Imports VISTA.Shared.UI

Public Class VendorReturnDialog
    Private NotInheritable Class SettlementChoice
        Public Property Code As String = String.Empty
        Public Property Label As String = String.Empty
        Public Overrides Function ToString() As String
            Return Label
        End Function
    End Class

    Private ReadOnly _returnService As VendorReturnService
    Private ReadOnly _po As PurchaseOrder
    Private _lines As IReadOnlyList(Of ReturnableReceiptLineDto) = Array.Empty(Of ReturnableReceiptLineDto)()

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property PostedReturn As VendorReturn

    Public Sub New(returnService As VendorReturnService, po As PurchaseOrder)
        InitializeComponent()
        _returnService = returnService
        _po = po

        ApplyTheme()
        ConfigureGrid()
        BindDropdowns()

        AddHandler dgvLines.CellEndEdit, Sub(s, e) RecalculateTotal()
        AddHandler Shown, Async Sub(s, e)
                                If _returnService IsNot Nothing AndAlso _po IsNot Nothing Then
                                    Await LoadLinesAsync()
                                Else
                                    LoadPreviewSampleData()
                                End If
                            End Sub
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        ForeColor = UiThemePalette.Text
        Font = UiThemePalette.BodyFont
        tlpRoot.BackColor = UiThemePalette.Bg
        pnlMetaCard.CardPaddingLogical = 10
        tlpMeta.BackColor = UiThemePalette.Surface
        tlpFooter.BackColor = UiThemePalette.Bg
        flpButtons.BackColor = UiThemePalette.Bg
        lblHeading.Font = UiThemePalette.SectionHeaderFont
        lblTotal.Font = UiThemePalette.SectionHeaderFont
        lblTotal.ForeColor = UiThemePalette.Primary

        If _po IsNot Nothing Then
            lblHeading.Text = $"Return to Supplier (RTV) — {_po.OrderNumber} ({_po.VendorName})"
        End If

        dgvLines.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvLines.AlternatingRowsDefaultCellStyle = New DataGridViewCellStyle()
        dgvLines.ReadOnly = False
        dgvLines.EditMode = DataGridViewEditMode.EditOnEnter

        VistaControlStyling.StyleDangerButton(btnPostReturn, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvLines.Columns.Clear()
        Dim colProd = dgvLines.AddNotSortableColumn("colProduct", "Product", 200, VistaColumnKind.EllipsizableText)
        colProd.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProd.MinimumWidth = VistaDpiHelper.ScalePx(200, Me)
        colProd.ReadOnly = True

        Dim colRec = dgvLines.AddNotSortableColumn("colReceived", "Received", VistaDpiHelper.ScalePx(76, Me), VistaColumnKind.CriticalData)
        colRec.ReadOnly = True
        colRec.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colPrior = dgvLines.AddNotSortableColumn("colPrior", "Prior Ret", VistaDpiHelper.ScalePx(76, Me), VistaColumnKind.CriticalData)
        colPrior.ReadOnly = True
        colPrior.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colAvail = dgvLines.AddNotSortableColumn("colAvail", "Batch Avail", VistaDpiHelper.ScalePx(98, Me), VistaColumnKind.CriticalData)
        colAvail.ReadOnly = True
        colAvail.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colCost = dgvLines.AddNotSortableColumn("colUnitCost", "Unit Cost", VistaDpiHelper.ScalePx(96, Me), VistaColumnKind.CriticalData)
        colCost.ReadOnly = True
        colCost.ApplyCurrencyColumn()

        Dim colRetQty = dgvLines.AddNotSortableColumn("colReturnQty", "Return Qty", VistaDpiHelper.ScalePx(86, Me), VistaColumnKind.CriticalData)
        colRetQty.ReadOnly = False
        colRetQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colRetTot = dgvLines.AddNotSortableColumn("colReturnTotal", "Return Total", VistaDpiHelper.ScalePx(106, Me), VistaColumnKind.CriticalData)
        colRetTot.ReadOnly = True
        colRetTot.ApplyCurrencyColumn()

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

    Private Sub BindDropdowns()
        cboReason.Items.AddRange(New Object() {"Damaged on Arrival", "Defective / Contaminated", "Expired / Near-Expiry", "Wrong Item Delivered", "Quality Recall"})
        cboReason.SelectedIndex = 0

        cboSettlement.Items.AddRange(New Object() {
            New SettlementChoice() With {.Code = VendorReturnSettlementModes.ApCredit, .Label = "AP Credit (Reduce Payable)"},
            New SettlementChoice() With {.Code = VendorReturnSettlementModes.CashRefund, .Label = "Cash Refund"},
            New SettlementChoice() With {.Code = VendorReturnSettlementModes.BankRefund, .Label = "Bank Refund"}
        })
        cboSettlement.SelectedIndex = 0
    End Sub

    Private Async Function LoadLinesAsync() As Task
        Try
            _lines = Await _returnService.GetReturnableLinesAsync(_po.Id)
            BindGrid()
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(Me, ex.Message)
        End Try
    End Function

    Private Sub BindGrid()
        dgvLines.Rows.Clear()
        For Each ln As ReturnableReceiptLineDto In _lines
            Dim idx As Integer = dgvLines.Rows.Add(
                ln.ProductName,
                ln.QuantityReceived,
                ln.PriorReturnedQuantity,
                ln.BatchQuantityRemaining,
                ln.GrossUnitCost.ToString("N2"),
                0,
                "0.00")
            dgvLines.Rows(idx).Tag = ln
        Next
        RecalculateTotal()
    End Sub

    Private Sub RecalculateTotal()
        Dim total As Decimal = 0D
        Dim anyQty As Boolean = False
        For Each row As DataGridViewRow In dgvLines.Rows
            Dim ln As ReturnableReceiptLineDto = TryCast(row.Tag, ReturnableReceiptLineDto)
            If ln Is Nothing Then Continue For
            Dim qty As Integer = 0
            Integer.TryParse(Convert.ToString(row.Cells("colReturnQty").Value, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, qty)
            qty = Math.Max(0, Math.Min(ln.MaxReturnableQuantity, qty))
            row.Cells("colReturnQty").Value = qty
            Dim lineTot As Decimal = Math.Round(CDec(qty) * ln.GrossUnitCost, 2, MidpointRounding.ToEven)
            row.Cells("colReturnTotal").Value = lineTot.ToString("N2")
            total += lineTot
            If qty > 0 Then anyQty = True
        Next
        lblTotal.Text = $"Estimated Return Credit: ₱{total:N2}"
        btnPostReturn.Enabled = anyQty AndAlso _lines.Count > 0
    End Sub

    Private Async Sub btnPostReturn_Click(sender As Object, e As EventArgs) Handles btnPostReturn.Click
        If _returnService Is Nothing OrElse _po Is Nothing OrElse _lines.Count = 0 Then Return
        Dim selectedLines As New List(Of PostVendorReturnLineDto)()
        For Each row As DataGridViewRow In dgvLines.Rows
            Dim ln As ReturnableReceiptLineDto = TryCast(row.Tag, ReturnableReceiptLineDto)
            If ln Is Nothing Then Continue For
            Dim qty As Integer = 0
            Integer.TryParse(Convert.ToString(row.Cells("colReturnQty").Value, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, qty)
            If qty > 0 Then
                selectedLines.Add(New PostVendorReturnLineDto() With {
                    .GoodsReceiptLineId = ln.GoodsReceiptLineId,
                    .StockBatchId = ln.StockBatchId,
                    .QuantityReturned = qty
                })
            End If
        Next
        If selectedLines.Count = 0 Then
            ProcurementShellHelper.ShowWarning(Me, "Enter a positive Return Qty for at least one line.")
            Return
        End If

        Dim settlement As SettlementChoice = TryCast(cboSettlement.SelectedItem, SettlementChoice)
        btnPostReturn.Enabled = False
        Try
            PostedReturn = Await _returnService.PostVendorReturnAsync(New PostVendorReturnRequest() With {
                .PurchaseOrderId = _po.Id,
                .GoodsReceiptId = _lines(0).GoodsReceiptId,
                .Reason = If(cboReason.SelectedItem?.ToString(), "Damaged on Arrival"),
                .SettlementMode = If(settlement?.Code, VendorReturnSettlementModes.ApCredit),
                .SupplierCreditMemoRef = txtMemoRef.Text,
                .Notes = txtNotes.Text,
                .Lines = selectedLines
            })
            DialogResult = DialogResult.OK
            Close()
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(Me, ex.Message)
            btnPostReturn.Enabled = True
        End Try
    End Sub

    Public Sub LoadPreviewSampleData()
        _lines = {
            New ReturnableReceiptLineDto() With {
                .GoodsReceiptId = 1, .ReceiptNumber = "GR-2026-0001", .PurchaseOrderId = 1, .OrderNumber = "PO-2026-0001",
                .VendorId = 1, .VendorName = "AgriChem Supplies", .GoodsReceiptLineId = 1, .StockBatchId = 1,
                .ProductId = 1, .ProductName = "Complete Fertilizer (14-14-14)", .QuantityReceived = 10,
                .PriorReturnedQuantity = 0, .BatchQuantityRemaining = 8, .BatchRemainingGlCost = 7500D,
                .GrossUnitCost = 1050D, .ExVatUnitCost = 937.5D
            }
        }
        BindGrid()
    End Sub
End Class
