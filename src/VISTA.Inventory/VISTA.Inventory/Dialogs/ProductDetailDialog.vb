Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Windows.Forms
Imports VISTA.Inventory.Domain
Imports VISTA.Shared.UI

Public Class ProductDetailDialog
    Public Sub New(detail As ProductDetailDto)
        InitializeComponent()
        If detail Is Nothing OrElse detail.Product Is Nothing Then
            Throw New ArgumentNullException(NameOf(detail))
        End If

        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        pnlHeaderCard.AccentColor = UiThemePalette.Primary
        pnlHeaderCard.CardPaddingLogical = 12
        tlpHeader.BackColor = UiThemePalette.Surface
        flpFooter.BackColor = UiThemePalette.Bg
        tabBatches.BackColor = UiThemePalette.Surface
        tabShrinkage.BackColor = UiThemePalette.Surface
        tabMovements.BackColor = UiThemePalette.Surface

        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblSummary.Font = UiThemePalette.BodyFont
        lblSummary.ForeColor = UiThemePalette.Muted

        VistaControlStyling.StyleSecondaryButton(btnClose, UiDensityProfile.ErpOperational)

        dgvBatches.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvShrinkage.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvMovements.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)

        ConfigureColumns()
        BindData(detail)
    End Sub

    Private Sub ConfigureColumns()
        dgvBatches.Columns.Clear()
        dgvBatches.AddNotSortableColumn("colBatchId", "Batch #", VistaDpiHelper.ScalePx(78, Me), VistaColumnKind.CriticalData)

        Dim colRec = dgvBatches.AddNotSortableColumn("colReceived", "Received", VistaDpiHelper.ScalePx(84, Me), VistaColumnKind.CriticalData)
        colRec.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colRec.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colRem = dgvBatches.AddNotSortableColumn("colRemaining", "Remaining", VistaDpiHelper.ScalePx(92, Me), VistaColumnKind.CriticalData)
        colRem.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colRem.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colUnitCost = dgvBatches.AddNotSortableColumn("colUnitCost", "Unit Cost", VistaDpiHelper.ScalePx(98, Me), VistaColumnKind.CriticalData)
        colUnitCost.ApplyCurrencyColumn()

        dgvBatches.AddNotSortableColumn("colReceiptDate", "Receipt Date", VistaDpiHelper.ScalePx(108, Me), VistaColumnKind.CriticalData)
        dgvBatches.AddNotSortableColumn("colExpiryDate", "Expiry Date", VistaDpiHelper.ScalePx(106, Me), VistaColumnKind.CriticalData)
        dgvBatches.AddNotSortableColumn("colLotNumber", "Lot #", VistaDpiHelper.ScalePx(156, Me), VistaColumnKind.EllipsizableText)

        Dim colSource = dgvBatches.AddNotSortableColumn("colSource", "Source / PO", 105, VistaColumnKind.EllipsizableText)
        colSource.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colSource.MinimumWidth = VistaDpiHelper.ScalePx(105, Me)

        dgvShrinkage.Columns.Clear()
        dgvShrinkage.AddNotSortableColumn("colDate", "Date (PHT)", VistaDpiHelper.ScalePx(115, Me), VistaColumnKind.CriticalData)
        dgvShrinkage.AddNotSortableColumn("colBatch", "Batch", VistaDpiHelper.ScalePx(72, Me), VistaColumnKind.CriticalData)

        Dim colQtyLost = dgvShrinkage.AddNotSortableColumn("colQtyLost", "Qty Lost", VistaDpiHelper.ScalePx(82, Me), VistaColumnKind.CriticalData)
        colQtyLost.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colQtyLost.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colTotalLoss = dgvShrinkage.AddNotSortableColumn("colTotalLoss", "Total Loss", VistaDpiHelper.ScalePx(105, Me), VistaColumnKind.CriticalData)
        colTotalLoss.ApplyCurrencyColumn()

        dgvShrinkage.AddNotSortableColumn("colReason", "Reason", VistaDpiHelper.ScalePx(100, Me), VistaColumnKind.CriticalData)
        dgvShrinkage.AddNotSortableColumn("colAuthorizedBy", "Authorized By", VistaDpiHelper.ScalePx(115, Me), VistaColumnKind.CriticalData)

        Dim colNotes = dgvShrinkage.AddNotSortableColumn("colNotes", "Notes", 160, VistaColumnKind.EllipsizableText)
        colNotes.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colNotes.MinimumWidth = VistaDpiHelper.ScalePx(160, Me)

        dgvMovements.Columns.Clear()
        dgvMovements.AddNotSortableColumn("colOccurredAt", "Date (PHT)", VistaDpiHelper.ScalePx(120, Me), VistaColumnKind.CriticalData)
        dgvMovements.AddNotSortableColumn("colType", "Type", VistaDpiHelper.ScalePx(125, Me), VistaColumnKind.CriticalData)

        Dim colQty = dgvMovements.AddNotSortableColumn("colQuantity", "Quantity", VistaDpiHelper.ScalePx(95, Me), VistaColumnKind.CriticalData)
        colQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colQty.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colSourceApp = dgvMovements.AddNotSortableColumn("colSourceApp", "Source App", 180, VistaColumnKind.EllipsizableText)
        colSourceApp.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colSourceApp.MinimumWidth = VistaDpiHelper.ScalePx(180, Me)

        dgvMovements.AddNotSortableColumn("colCreatedBy", "Created By", VistaDpiHelper.ScalePx(130, Me), VistaColumnKind.CriticalData)
    End Sub

    Private Sub BindData(detail As ProductDetailDto)
        Dim p = detail.Product
        lblTitle.Text = $"{p.Sku} — {p.Name} ({p.CategoryName})"
        lblSummary.Text = $"Unexpired Stock: {detail.CurrentStock} {p.Unit}   |   Valuation: ₱{detail.StockValue:N2}   |   Retail Price: ₱{p.RetailPrice:N2}   |   Min Threshold: {p.MinimumThreshold}"

        dgvBatches.Rows.Clear()
        For Each b In detail.StockBatches
            Dim expText As String = If(b.ExpiryDate.HasValue, InventoryDateNormalization.ToManilaDate(b.ExpiryDate.Value).ToString("yyyy-MM-dd"), "—")
            Dim lotText As String = If(String.IsNullOrWhiteSpace(b.SupplierLotNumber), "—", b.SupplierLotNumber.Trim())
            Dim sourceText As String = If(b.SourcePurchaseOrderId.HasValue, $"PO #{b.SourcePurchaseOrderId.Value}", b.SourceApp)
            dgvBatches.Rows.Add(
                $"#{b.Id}",
                b.QuantityReceived,
                b.QuantityRemaining,
                b.UnitCost,
                InventoryDateNormalization.ToManilaDate(b.ReceiptDate).ToString("yyyy-MM-dd"),
                expText,
                lotText,
                sourceText)
        Next

        dgvShrinkage.Rows.Clear()
        For Each s In detail.ShrinkageHistory
            dgvShrinkage.Rows.Add(
                InventoryDateNormalization.ToManilaDate(s.RecordedDate).ToString("yyyy-MM-dd"),
                If(s.StockBatchId.HasValue, $"#{s.StockBatchId.Value}", "FIFO"),
                s.QuantityLost,
                s.TotalValue,
                s.Reason,
                If(s.AuthorizedBy, "—"),
                s.Notes)
        Next

        dgvMovements.Rows.Clear()
        For Each m In detail.RecentMovements
            dgvMovements.Rows.Add(
                InventoryDateNormalization.ToManilaDate(m.OccurredAt).ToString("yyyy-MM-dd"),
                m.MovementType,
                If(m.Quantity > 0, $"+{m.Quantity}", m.Quantity.ToString()),
                m.SourceApp,
                m.CreatedBy)
        Next
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        Close()
    End Sub
End Class
