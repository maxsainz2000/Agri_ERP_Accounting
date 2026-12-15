Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Windows.Forms
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Services
Imports VISTA.Shared.UI

Public Class AuditPriorityDialog
    Private ReadOnly _auditService As InventoryAuditService
    Private _initialLoadTask As Task = Task.CompletedTask

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property SelectedProductId As Integer?

    Friend ReadOnly Property InitialLoadTask As Task
        Get
            Return _initialLoadTask
        End Get
    End Property

    Public Sub New(auditService As InventoryAuditService)
        InitializeComponent()
        _auditService = auditService
        ApplyTheme()
        ConfigureGrid()

        AddHandler Shown, Async Sub(s, e)
                                _initialLoadTask = LoadQueueAsync()
                                Await _initialLoadTask
                            End Sub
    End Sub

    Friend Sub New(preloadedItems As IReadOnlyList(Of AuditPriorityItemDto))
        InitializeComponent()
        ApplyTheme()
        ConfigureGrid()
        BindQueue(If(preloadedItems, Array.Empty(Of AuditPriorityItemDto)()))
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        pnlHeaderCard.AccentColor = UiThemePalette.Primary
        pnlHeaderCard.CardPaddingLogical = 12
        pnlGridCard.CardPaddingLogical = 10
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblSubtitle.Font = UiThemePalette.BodyFont
        lblSubtitle.ForeColor = UiThemePalette.Muted

        VistaControlStyling.StylePrimaryButton(btnSelect, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnClose, UiDensityProfile.ErpOperational)
        dgvQueue.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvQueue.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells
    End Sub

    Private Sub ConfigureGrid()
        dgvQueue.Columns.Clear()
        dgvQueue.AddNotSortableColumn("colSku", "SKU", VistaDpiHelper.ScalePx(96, Me), VistaColumnKind.CriticalData)

        Dim colProduct = dgvQueue.AddNotSortableColumn("colProduct", "Product", 150, VistaColumnKind.EllipsizableText)
        colProduct.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProduct.MinimumWidth = VistaDpiHelper.ScalePx(150, Me)
        colProduct.FillWeight = 40.0F

        dgvQueue.AddNotSortableColumn("colLastAudit", "Last Audit", VistaDpiHelper.ScalePx(96, Me), VistaColumnKind.CriticalData)
        dgvQueue.AddNotSortableColumn("colVelocity", "Velocity", VistaDpiHelper.ScalePx(82, Me), VistaColumnKind.CriticalData)

        Dim colValue = dgvQueue.AddNotSortableColumn("colValue", "Stock Value", VistaDpiHelper.ScalePx(96, Me), VistaColumnKind.CriticalData)
        colValue.ApplyCurrencyColumn()

        Dim colScore = dgvQueue.AddNotSortableColumn("colScore", "Score", VistaDpiHelper.ScalePx(64, Me), VistaColumnKind.CriticalData)
        colScore.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colScore.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colReason = dgvQueue.AddNotSortableColumn("colReason", "Priority Reason", 180, VistaColumnKind.EllipsizableText)
        colReason.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colReason.MinimumWidth = VistaDpiHelper.ScalePx(180, Me)
        colReason.FillWeight = 60.0F
        colReason.DefaultCellStyle.WrapMode = DataGridViewTriState.True
    End Sub

    Private Async Function LoadQueueAsync() As Task
        If _auditService Is Nothing OrElse IsDisposed OrElse Disposing Then Return
        Try
            Dim items = Await _auditService.GetAuditPriorityQueueAsync()
            If IsDisposed OrElse Disposing Then Return
            BindQueue(items)
        Catch ex As Exception
            If IsDisposed OrElse Disposing Then Return
            dgvQueue.Visible = False
            btnSelect.Enabled = False
            stateOverlay.ShowError("Unable to load suggested audits", ex.Message, Nothing, Nothing)
        End Try
    End Function

    Private Sub BindQueue(items As IReadOnlyList(Of AuditPriorityItemDto))
        dgvQueue.Rows.Clear()
        If items Is Nothing OrElse items.Count = 0 Then
            dgvQueue.Visible = False
            btnSelect.Enabled = False
            stateOverlay.ShowEmpty("No active SKUs found", "Add active products in Products & Pricing to schedule cycle counts.", Nothing, Nothing)
            Return
        End If

        dgvQueue.Visible = True
        stateOverlay.HideOverlay()
        For Each item As AuditPriorityItemDto In items
            Dim lastAuditText As String = If(
                item.LastAuditedAtUtc.HasValue,
                InventoryDateNormalization.ToManilaDate(item.LastAuditedAtUtc.Value).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                "Never")
            Dim idx As Integer = dgvQueue.Rows.Add(
                item.Sku,
                item.ProductName,
                lastAuditText,
                item.VelocityTier.ToString(),
                item.StockValue,
                item.PriorityScore,
                item.PriorityReason)
            dgvQueue.Rows(idx).Tag = item

            Dim tone As VistaStatusTone = If(item.PriorityScore >= 70, VistaStatusTone.Danger, If(item.PriorityScore >= 40, VistaStatusTone.Warning, VistaStatusTone.Info))
            dgvQueue.Rows(idx).Cells("colScore").ApplyStatusCellStyle(tone)
        Next

        If dgvQueue.Rows.Count > 0 Then
            dgvQueue.Rows(0).Selected = True
        End If
        btnSelect.Enabled = (dgvQueue.SelectedRows.Count > 0)
    End Sub

    Private Sub ConfirmSelection()
        If dgvQueue.SelectedRows.Count = 0 Then Return
        Dim item = TryCast(dgvQueue.SelectedRows(0).Tag, AuditPriorityItemDto)
        If item Is Nothing Then Return
        SelectedProductId = item.ProductId
        DialogResult = DialogResult.OK
        Close()
    End Sub

    Private Sub btnSelect_Click(sender As Object, e As EventArgs) Handles btnSelect.Click
        ConfirmSelection()
    End Sub

    Private Sub dgvQueue_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvQueue.CellDoubleClick
        If e.RowIndex >= 0 Then
            ConfirmSelection()
        End If
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub
End Class
