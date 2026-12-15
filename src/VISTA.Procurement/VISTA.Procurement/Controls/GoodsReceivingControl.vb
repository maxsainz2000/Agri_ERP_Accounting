Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Globalization
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.UI

Public Class GoodsReceivingControl
    Public Event DataMutated As EventHandler

    Private ReadOnly _poService As PurchaseOrderService
    Private ReadOnly _receivingService As GoodsReceivingService
    Private _submittedOrders As List(Of PurchaseOrder) = New List(Of PurchaseOrder)()
    Private _activePo As PurchaseOrder
    Private _vatConfig As VatConfigSnapshot = New VatConfigSnapshot() With {.IsVatRegistered = False, .VatRate = 0.1200D}
    Private _suppressCellEvents As Boolean

    Public Sub New()
        InitializeComponent()
        ApplyTheme()
        ConfigureGrid()
    End Sub

    Public Sub New(poService As PurchaseOrderService, receivingService As GoodsReceivingService)
        Me.New()
        _poService = poService
        _receivingService = receivingService
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        pnlHeaderCard.CardPaddingLogical = 10
        pnlGridCard.CardPaddingLogical = 10
        flpHeader.BackColor = UiThemePalette.Surface
        lblSelectPo.ForeColor = UiThemePalette.Text
        VistaControlStyling.StyleReadOnlyBanner(pnlLegend, lblLegend)
        lblLegend.Font = UiThemePalette.CaptionFont
        VistaControlStyling.StylePrimaryButton(btnConfirm, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnTools, UiDensityProfile.ErpOperational)
        dgvIntake.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvIntake.ReadOnly = False
        dgvIntake.EditMode = DataGridViewEditMode.EditOnEnter
    End Sub

    Private Sub ConfigureGrid()
        dgvIntake.Columns.Clear()
        Dim colProduct = dgvIntake.AddNotSortableColumn("colProduct", "Product", 145, VistaColumnKind.EllipsizableText)
        colProduct.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProduct.FillWeight = 65.0F
        colProduct.MinimumWidth = VistaDpiHelper.ScalePx(145, Me)
        colProduct.ReadOnly = True

        Dim colOrdered = dgvIntake.AddNotSortableColumn("colOrdered", "Ordered", VistaDpiHelper.ScalePx(66, Me), VistaColumnKind.CriticalData)
        colOrdered.ReadOnly = True
        colOrdered.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colOrdered.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colReceived = dgvIntake.AddNotSortableColumn("colReceived", "Received", VistaDpiHelper.ScalePx(72, Me), VistaColumnKind.CriticalData)
        colReceived.ReadOnly = False
        colReceived.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colReceived.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colCost = dgvIntake.AddNotSortableColumn("colCost", "Unit Cost", VistaDpiHelper.ScalePx(92, Me), VistaColumnKind.CriticalData)
        colCost.ApplyCurrencyColumn()
        colCost.ReadOnly = False

        Dim colLotNumber = TryCast(dgvIntake.AddNotSortableColumn("colLotNumber", "Lot #", VistaDpiHelper.ScalePx(130, Me), VistaColumnKind.EllipsizableText), DataGridViewTextBoxColumn)
        colLotNumber.ReadOnly = False
        colLotNumber.MaxInputLength = 64

        Dim colExpiry = dgvIntake.AddNotSortableColumn("colExpiry", "Expiry Date", VistaDpiHelper.ScalePx(96, Me), VistaColumnKind.CriticalData)
        colExpiry.ReadOnly = False

        Dim vatCol As New DataGridViewComboBoxColumn() With {
            .Name = "colVat",
            .HeaderText = "VAT Class",
            .Width = VistaDpiHelper.ScalePx(96, Me),
            .ReadOnly = False
        }
        vatCol.Items.AddRange(VatTreatment.Vatable.ToString(), VatTreatment.Exempt.ToString(), VatTreatment.ZeroRated.ToString())
        dgvIntake.AddNotSortableColumn(vatCol, VistaColumnKind.CriticalData)

        Dim colVatAmt = dgvIntake.AddNotSortableColumn("colVatAmt", "VAT Amt", VistaDpiHelper.ScalePx(83, Me), VistaColumnKind.CriticalData)
        colVatAmt.ApplyCurrencyColumn()
        colVatAmt.ReadOnly = True

        Dim colDisc = dgvIntake.AddNotSortableColumn("colDiscrepancy", "Discrepancy Notes", 115, VistaColumnKind.EllipsizableText)
        colDisc.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colDisc.FillWeight = 35.0F
        colDisc.MinimumWidth = VistaDpiHelper.ScalePx(115, Me)
        colDisc.ReadOnly = False
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _poService Is Nothing OrElse _receivingService Is Nothing Then Return
        _vatConfig = Await _receivingService.GetVatConfigurationAsync()
        _submittedOrders = (Await _poService.GetAllAsync(PurchaseOrderStatus.Submitted)).ToList()
        BindSubmittedSelector()
        If _submittedOrders.Count > 0 Then
            Await LoadSelectedOrderAsync(_submittedOrders(0).Id)
        Else
            _activePo = Nothing
            dgvIntake.Rows.Clear()
        End If
    End Function

    Public Sub LoadPreviewSampleData(role As UserRole)
        _vatConfig = New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = 0.1200D}
        Dim po As New PurchaseOrder() With {
            .Id = 2,
            .OrderNumber = "PO-2026-0002",
            .VendorName = "AgriChem Supplies",
            .Status = PurchaseOrderStatus.Submitted,
            .Lines = New List(Of PurchaseOrderLine) From {
                New PurchaseOrderLine() With {.Id = 10, .ProductId = 1, .ProductName = "Complete Fertilizer 14-14-14", .QuantityOrdered = 10, .UnitCost = 1050D, .DefaultVatTreatment = VatTreatment.Vatable, .HasExpiry = False},
                New PurchaseOrderLine() With {.Id = 11, .ProductId = 11, .ProductName = "Hybrid Rice RC222", .QuantityOrdered = 10, .UnitCost = 1000D, .DefaultVatTreatment = VatTreatment.Exempt, .HasExpiry = True}
            }
        }
        _submittedOrders = New List(Of PurchaseOrder) From {po}
        BindSubmittedSelector()
        BindOrderLines(po)
        dgvIntake.Rows(0).Cells("colLotNumber").Value = "LOT-2026-A1"
        dgvIntake.Rows(1).Cells("colReceived").Value = "8"
        dgvIntake.Rows(1).Cells("colLotNumber").Value = "LOT-RC222-09"
        dgvIntake.Rows(1).Cells("colExpiry").Value = "2027-06-30"
        dgvIntake.Rows(1).Cells("colDiscrepancy").Value = "2 kg torn sacks rejected"
        UpdateRowVisuals(1)
    End Sub

    Private Sub BindSubmittedSelector()
        cboSubmittedPo.DataSource = Nothing
        cboSubmittedPo.DisplayMember = "OrderNumber"
        cboSubmittedPo.ValueMember = "Id"
        cboSubmittedPo.DataSource = _submittedOrders
    End Sub

    Private Async Function LoadSelectedOrderAsync(poId As Integer) As Task
        If _poService Is Nothing Then Return
        _activePo = Await _poService.GetByIdAsync(poId)
        BindOrderLines(_activePo)
    End Function

    Private Sub BindOrderLines(po As PurchaseOrder)
        _suppressCellEvents = True
        Try
            dgvIntake.Rows.Clear()
            If po Is Nothing Then Return
            For Each l As PurchaseOrderLine In po.Lines
                Dim vatClass As VatTreatment = If(_vatConfig.IsVatRegistered, l.DefaultVatTreatment, VatTreatment.Exempt)
                Dim rowIdx As Integer = dgvIntake.Rows.Add(
                    l.ProductName,
                    l.QuantityOrdered,
                    l.QuantityOrdered.ToString(CultureInfo.InvariantCulture),
                    l.UnitCost.ToString("0.00", CultureInfo.InvariantCulture),
                    String.Empty,
                    If(l.HasExpiry, ManilaBusinessClock.TodayManila().AddMonths(6).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), String.Empty),
                    vatClass.ToString(),
                    "0.00",
                    String.Empty)
                dgvIntake.Rows(rowIdx).Cells("colVat").ReadOnly = Not _vatConfig.IsVatRegistered
                UpdateRowVisuals(rowIdx)
            Next
        Finally
            _suppressCellEvents = False
        End Try
    End Sub

    Private Sub dgvIntake_CellValueChanged(sender As Object, e As DataGridViewCellEventArgs) Handles dgvIntake.CellValueChanged
        If _suppressCellEvents OrElse e.RowIndex < 0 Then Return
        UpdateRowVisuals(e.RowIndex)
    End Sub

    Private Sub UpdateRowVisuals(rowIdx As Integer)
        If rowIdx < 0 OrElse rowIdx >= dgvIntake.Rows.Count Then Return
        Dim row As DataGridViewRow = dgvIntake.Rows(rowIdx)

        Dim ordered As Integer = Convert.ToInt32(row.Cells("colOrdered").Value, CultureInfo.InvariantCulture)
        Dim received As Integer = 0
        Integer.TryParse(Convert.ToString(row.Cells("colReceived").Value, CultureInfo.InvariantCulture), received)
        Dim unitCost As Decimal = 0D
        Decimal.TryParse(Convert.ToString(row.Cells("colCost").Value, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, unitCost)

        Dim vatClass As VatTreatment = VatTreatment.Exempt
        Dim vatText As String = Convert.ToString(row.Cells("colVat").Value, CultureInfo.InvariantCulture)
        [Enum].TryParse(vatText, vatClass)

        Dim vatAmt As Decimal = 0D
        If _vatConfig.IsVatRegistered AndAlso vatClass = VatTreatment.Vatable AndAlso received > 0 AndAlso unitCost > 0D Then
            Dim gross As Decimal = Math.Round(CDec(received) * unitCost, 2, MidpointRounding.ToEven)
            vatAmt = VatCalculator.ExtractVatInclusive(gross, _vatConfig.VatRate).VatAmount
        End If
        row.Cells("colVatAmt").Value = vatAmt.ToString("N2", CultureInfo.InvariantCulture)

        If received <> ordered Then
            row.DefaultCellStyle.BackColor = UiThemePalette.WarningBg
        Else
            row.DefaultCellStyle.BackColor = If(rowIdx Mod 2 = 0, UiThemePalette.Surface, UiThemePalette.SurfaceMuted)
        End If
    End Sub

    Private Async Sub cboSubmittedPo_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboSubmittedPo.SelectedIndexChanged
        If _poService Is Nothing Then Return
        Dim selected As PurchaseOrder = TryCast(cboSubmittedPo.SelectedItem, PurchaseOrder)
        If selected IsNot Nothing Then
            Await LoadSelectedOrderAsync(selected.Id)
        End If
    End Sub

    Private Async Sub btnConfirm_Click(sender As Object, e As EventArgs) Handles btnConfirm.Click
        If _activePo Is Nothing OrElse _receivingService Is Nothing Then Return

        Try
            Dim dtos As New List(Of ReceiveGoodsLineDto)(_activePo.Lines.Count)
            For i As Integer = 0 To _activePo.Lines.Count - 1
                Dim poLine As PurchaseOrderLine = _activePo.Lines(i)
                Dim row As DataGridViewRow = dgvIntake.Rows(i)

                Dim qtyRec As Integer
                If Not Integer.TryParse(Convert.ToString(row.Cells("colReceived").Value, CultureInfo.InvariantCulture), qtyRec) OrElse qtyRec < 0 Then
                    Throw New ArgumentException($"Invalid received quantity on '{poLine.ProductName}'.")
                End If

                Dim cost As Decimal
                If Not Decimal.TryParse(Convert.ToString(row.Cells("colCost").Value, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, cost) OrElse cost < 0.01D Then
                    Throw New ArgumentException($"Invalid unit cost on '{poLine.ProductName}'.")
                End If

                Dim expiryDate As DateTime? = Nothing
                Dim expText As String = Convert.ToString(row.Cells("colExpiry").Value, CultureInfo.InvariantCulture)
                If Not String.IsNullOrWhiteSpace(expText) Then
                    Dim parsedExp As DateTime
                    If Not DateTime.TryParseExact(expText.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, parsedExp) Then
                        Throw New ArgumentException($"Expiry date on '{poLine.ProductName}' must use yyyy-MM-dd format.")
                    End If
                    expiryDate = parsedExp
                ElseIf poLine.HasExpiry AndAlso qtyRec > 0 Then
                    Throw New ArgumentException($"Expiry date (yyyy-MM-dd) is required for perishable '{poLine.ProductName}'.")
                End If

                Dim vatClass As VatTreatment = VatTreatment.Exempt
                [Enum].TryParse(Convert.ToString(row.Cells("colVat").Value, CultureInfo.InvariantCulture), vatClass)

                dtos.Add(New ReceiveGoodsLineDto() With {
                    .PurchaseOrderLineId = poLine.Id,
                    .QuantityReceived = qtyRec,
                    .UnitCost = cost,
                    .ExpiryDate = expiryDate,
                    .SupplierLotNumber = Convert.ToString(row.Cells("colLotNumber").Value, CultureInfo.InvariantCulture),
                    .DiscrepancyNotes = Convert.ToString(row.Cells("colDiscrepancy").Value, CultureInfo.InvariantCulture),
                    .VatClassification = vatClass
                })
            Next

            Dim receipt As GoodsReceipt = Await _receivingService.ReceiveGoodsAsync(
                _activePo.Id,
                _activePo.RowVersion,
                dtos,
                txtNotes.Text,
                Nothing,
                txtSupplierInvoice.Text,
                txtSupplierDr.Text)
            MessageBox.Show($"Goods receipt '{receipt.ReceiptNumber}' posted.", "VISTA.Procurement", MessageBoxButtons.OK, MessageBoxIcon.Information)
            txtNotes.Clear()
            txtSupplierInvoice.Clear()
            txtSupplierDr.Clear()
            Await RefreshDataAsync()
            RaiseEvent DataMutated(Me, EventArgs.Empty)
            Return
        Catch ex As ConcurrencyConflictException
            Using conflict As New ConcurrencyConflictForm(ex.Message)
                conflict.ShowDialog(FindForm())
            End Using
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(FindForm(), ex.Message)
            Return
        End Try

        Await RefreshDataAsync()
    End Sub

    Private Sub btnTools_Click(sender As Object, e As EventArgs) Handles btnTools.Click
        ProcurementShellHelper.ShowToolsMenu(btnTools, {
            ("Price Change Alerts...", _receivingService IsNot Nothing, Sub()
                                                                            Using dlg As New PriceChangeAlertsDialog(_receivingService)
                                                                                dlg.ShowDialog(FindForm())
                                                                            End Using
                                                                            RaiseEvent DataMutated(Me, EventArgs.Empty)
                                                                        End Sub)
        })
    End Sub
End Class
