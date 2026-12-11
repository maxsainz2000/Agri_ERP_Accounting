Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class ReorderSuggestionsControl
    Private ReadOnly _reorderService As ReorderService
    Private ReadOnly _vendorService As VendorService
    Private _suggestions As List(Of ReorderSuggestion) = New List(Of ReorderSuggestion)()
    Private _configs As List(Of ReorderConfig) = New List(Of ReorderConfig)()
    Private _canGenerate As Boolean
    Private _canManage As Boolean

    Public Sub New()
        InitializeComponent()
        ApplyTheme()
        ConfigureGrids()
    End Sub

    Public Sub New(reorderService As ReorderService, vendorService As VendorService)
        Me.New()
        _reorderService = reorderService
        _vendorService = vendorService
        ApplyRolePermissions(SessionContext.CurrentRole)
    End Sub

    Public Sub ApplyRolePermissions(role As UserRole)
        Dim isOwner As Boolean = (role = UserRole.Owner)
        _canGenerate = (Not isOwner) AndAlso (role = UserRole.ProcurementClerk OrElse role = UserRole.Manager OrElse role = UserRole.SuperAdmin)
        _canManage = (Not isOwner) AndAlso (role = UserRole.Manager OrElse role = UserRole.SuperAdmin)

        btnGenerate.Visible = _canGenerate
        If dgvSuggestions.Columns.Contains("colAccept") Then dgvSuggestions.Columns("colAccept").Visible = _canManage
        If dgvSuggestions.Columns.Contains("colDismiss") Then dgvSuggestions.Columns("colDismiss").Visible = _canManage
        If dgvConfigs.Columns.Contains("colEdit") Then dgvConfigs.Columns("colEdit").Visible = _canManage
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        pnlHeaderCard.CardPaddingLogical = 10
        tlpHeader.BackColor = UiThemePalette.Surface
        flpActions.BackColor = UiThemePalette.Surface
        lblHeading.Font = UiThemePalette.SectionHeaderFont
        lblHeading.ForeColor = UiThemePalette.Text
        tabSuggestions.BackColor = UiThemePalette.Surface
        tabConfigs.BackColor = UiThemePalette.Surface
        VistaControlStyling.StylePrimaryButton(btnGenerate, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnRefresh, UiDensityProfile.ErpOperational)
        dgvSuggestions.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvConfigs.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrids()
        dgvSuggestions.Columns.Clear()
        Dim colSuggProd = dgvSuggestions.AddNotSortableColumn("colProduct", "Product", 165, VistaColumnKind.EllipsizableText)
        colSuggProd.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colSuggProd.MinimumWidth = VistaDpiHelper.ScalePx(165, Me)

        Dim colStock = dgvSuggestions.AddNotSortableColumn("colStock", "Stock", VistaDpiHelper.ScalePx(66, Me), VistaColumnKind.CriticalData)
        colStock.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colStock.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colReorderPt = dgvSuggestions.AddNotSortableColumn("colReorderPt", "Reorder Pt", VistaDpiHelper.ScalePx(92, Me), VistaColumnKind.CriticalData)
        colReorderPt.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colReorderPt.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colSuggQty = dgvSuggestions.AddNotSortableColumn("colSuggQty", "Sugg. Qty", VistaDpiHelper.ScalePx(86, Me), VistaColumnKind.CriticalData)
        colSuggQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colSuggQty.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        dgvSuggestions.AddNotSortableColumn("colVendor", "Preferred Vendor", VistaDpiHelper.ScalePx(168, Me), VistaColumnKind.EllipsizableText)

        Dim colLead = dgvSuggestions.AddNotSortableColumn("colLead", "Lead (d)", VistaDpiHelper.ScalePx(76, Me), VistaColumnKind.CriticalData)
        colLead.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colLead.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        dgvSuggestions.AddNotSortableColumn("colSeasonal", "Seasonal", VistaDpiHelper.ScalePx(78, Me), VistaColumnKind.CriticalData)
        dgvSuggestions.AddNotSortableColumn("colStatus", "Status", VistaDpiHelper.ScalePx(86, Me), VistaColumnKind.CriticalData)
        dgvSuggestions.AddNotSortableColumn(New DataGridViewButtonColumn() With {.Name = "colAccept", .HeaderText = "Accept", .Text = "Accept", .UseColumnTextForButtonValue = True, .Width = VistaDpiHelper.ScalePx(68, Me)}, VistaColumnKind.CriticalData)
        dgvSuggestions.AddNotSortableColumn(New DataGridViewButtonColumn() With {.Name = "colDismiss", .HeaderText = "Dismiss", .Text = "Dismiss", .UseColumnTextForButtonValue = True, .Width = VistaDpiHelper.ScalePx(72, Me)}, VistaColumnKind.CriticalData)

        dgvConfigs.Columns.Clear()
        Dim colCfgProd = dgvConfigs.AddNotSortableColumn("colProduct", "Product", 180, VistaColumnKind.EllipsizableText)
        colCfgProd.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colCfgProd.MinimumWidth = VistaDpiHelper.ScalePx(180, Me)

        Dim colMinThr = dgvConfigs.AddNotSortableColumn("colMinThr", "Min Thr", VistaDpiHelper.ScalePx(76, Me), VistaColumnKind.CriticalData)
        colMinThr.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colMinThr.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colOrderQty = dgvConfigs.AddNotSortableColumn("colOrderQty", "Order Qty", VistaDpiHelper.ScalePx(86, Me), VistaColumnKind.CriticalData)
        colOrderQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colOrderQty.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colCfgLead = dgvConfigs.AddNotSortableColumn("colLead", "Lead (d)", VistaDpiHelper.ScalePx(76, Me), VistaColumnKind.CriticalData)
        colCfgLead.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colCfgLead.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        dgvConfigs.AddNotSortableColumn("colSeasonal", "Seasonal", VistaDpiHelper.ScalePx(78, Me), VistaColumnKind.CriticalData)

        Dim colMult = dgvConfigs.AddNotSortableColumn("colMult", "Mult", VistaDpiHelper.ScalePx(68, Me), VistaColumnKind.CriticalData)
        colMult.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colMult.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        dgvConfigs.AddNotSortableColumn("colVendor", "Preferred Vendor", VistaDpiHelper.ScalePx(175, Me), VistaColumnKind.EllipsizableText)
        dgvConfigs.AddNotSortableColumn("colActive", "Active", VistaDpiHelper.ScalePx(72, Me), VistaColumnKind.CriticalData)
        dgvConfigs.AddNotSortableColumn(New DataGridViewButtonColumn() With {.Name = "colEdit", .HeaderText = "Edit", .Text = "Edit", .UseColumnTextForButtonValue = True, .Width = VistaDpiHelper.ScalePx(68, Me)}, VistaColumnKind.CriticalData)
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _reorderService Is Nothing Then Return
        _suggestions = (Await _reorderService.GetSuggestionsAsync()).ToList()
        _configs = (Await _reorderService.GetConfigurationRowsAsync()).ToList()
        BindGrids()
    End Function

    Public Sub LoadPreviewSampleData(role As UserRole)
        ApplyRolePermissions(role)
        _suggestions = New List(Of ReorderSuggestion) From {
            New ReorderSuggestion() With {.Id = 1, .ProductName = "Complete Fertilizer 14-14-14", .CurrentStock = 18, .ReorderPoint = 30, .SuggestedQuantity = 50, .PreferredVendorName = "AgriChem Supplies", .EstimatedLeadTimeDays = 5, .IsSeasonalAdjusted = True, .Status = "Pending"},
            New ReorderSuggestion() With {.Id = 2, .ProductName = "Hybrid Rice RC222", .CurrentStock = 4, .ReorderPoint = 5, .SuggestedQuantity = 20, .PreferredVendorName = "FarmFresh Seeds Corp.", .EstimatedLeadTimeDays = 7, .IsSeasonalAdjusted = False, .Status = "Accepted"}
        }
        _configs = New List(Of ReorderConfig) From {
            New ReorderConfig() With {.Id = 1, .ProductId = 1, .ProductName = "Complete Fertilizer 14-14-14", .MinimumThreshold = 20, .DefaultOrderQuantity = 50, .LeadTimeDays = 5, .IsSeasonalItem = True, .SeasonalMultiplier = 1.50D, .PreferredVendorName = "AgriChem Supplies", .IsActive = True}
        }
        BindGrids()
    End Sub

    Private Sub BindGrids()
        dgvSuggestions.Rows.Clear()
        For Each s As ReorderSuggestion In _suggestions
            Dim rowIdx As Integer = dgvSuggestions.Rows.Add(
                s.ProductName,
                s.CurrentStock,
                s.ReorderPoint,
                s.SuggestedQuantity,
                If(s.PreferredVendorName, String.Empty),
                s.EstimatedLeadTimeDays,
                If(s.IsSeasonalAdjusted, "Yes", "No"),
                s.Status)
            Dim tone As VistaStatusTone = VistaStatusTone.Info
            If String.Equals(s.Status, "Pending", StringComparison.OrdinalIgnoreCase) Then
                tone = VistaStatusTone.Warning
            ElseIf String.Equals(s.Status, "Accepted", StringComparison.OrdinalIgnoreCase) Then
                tone = VistaStatusTone.Success
            End If
            dgvSuggestions.Rows(rowIdx).Cells("colStatus").ApplyStatusCellStyle(tone)
        Next

        dgvConfigs.Rows.Clear()
        For Each c As ReorderConfig In _configs
            Dim rowIdx As Integer = dgvConfigs.Rows.Add(
                c.ProductName,
                c.MinimumThreshold,
                c.DefaultOrderQuantity,
                c.LeadTimeDays,
                If(c.IsSeasonalItem, "Yes", "No"),
                c.SeasonalMultiplier.ToString("0.00"),
                If(c.PreferredVendorName, "(Auto)"),
                If(c.IsActive, "Yes", "No"))
            dgvConfigs.Rows(rowIdx).Cells("colActive").ApplyStatusCellStyle(If(c.IsActive, VistaStatusTone.Success, VistaStatusTone.Info))
        Next
    End Sub

    Private Async Sub btnGenerate_Click(sender As Object, e As EventArgs) Handles btnGenerate.Click
        If _reorderService Is Nothing Then Return
        Try
            Dim created = Await _reorderService.GenerateSuggestionsAsync()
            MessageBox.Show($"Generated {created.Count} new reorder suggestion(s).", "VISTA.Procurement", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Await RefreshDataAsync()
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(FindForm(), ex.Message)
        End Try
    End Sub

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await RefreshDataAsync()
    End Sub

    Private Async Sub dgvSuggestions_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvSuggestions.CellContentClick
        If Not _canManage OrElse _reorderService Is Nothing Then Return
        If e.RowIndex < 0 OrElse e.RowIndex >= _suggestions.Count Then Return

        Dim colName As String = dgvSuggestions.Columns(e.ColumnIndex).Name
        Dim suggestion As ReorderSuggestion = _suggestions(e.RowIndex)
        Try
            If colName = "colAccept" Then
                Dim po As PurchaseOrder = Await _reorderService.AcceptSuggestionAsync(suggestion.Id)
                MessageBox.Show($"Created Draft PO '{po.OrderNumber}'.", "VISTA.Procurement", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Await RefreshDataAsync()
            ElseIf colName = "colDismiss" Then
                Await _reorderService.DismissSuggestionAsync(suggestion.Id)
                Await RefreshDataAsync()
            End If
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(FindForm(), ex.Message)
        End Try
    End Sub

    Private Async Sub dgvConfigs_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvConfigs.CellContentClick
        If Not _canManage OrElse _reorderService Is Nothing OrElse _vendorService Is Nothing Then Return
        If e.RowIndex < 0 OrElse e.RowIndex >= _configs.Count Then Return
        If dgvConfigs.Columns(e.ColumnIndex).Name <> "colEdit" Then Return

        Dim cfg As ReorderConfig = _configs(e.RowIndex)
        Dim vendors = Await _vendorService.GetAllAsync(False)
        Using dlg As New ReorderConfigEditDialog(_reorderService, cfg, vendors)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                Await RefreshDataAsync()
            End If
        End Using
    End Sub
End Class
