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
    Public Event DataMutated As EventHandler

    Private ReadOnly _reorderService As ReorderService
    Private ReadOnly _vendorService As VendorService
    Private ReadOnly _vendorProductService As VendorProductService
    Private _suggestions As List(Of ReorderSuggestion) = New List(Of ReorderSuggestion)()
    Private _restockRequests As List(Of RestockRequest) = New List(Of RestockRequest)()
    Private _configs As List(Of ReorderConfig) = New List(Of ReorderConfig)()
    Private _canGenerate As Boolean
    Private _canManage As Boolean

    Public Sub New()
        InitializeComponent()
        ApplyTheme()
        ConfigureGrids()
    End Sub

    Public Sub New(reorderService As ReorderService, vendorService As VendorService, Optional vendorProductService As VendorProductService = Nothing)
        Me.New()
        _reorderService = reorderService
        _vendorService = vendorService
        _vendorProductService = vendorProductService
        ApplyRolePermissions(SessionContext.CurrentRole)
    End Sub

    Public Sub ApplyRolePermissions(role As UserRole)
        Dim isOwner As Boolean = (role = UserRole.Owner)
        _canGenerate = (Not isOwner) AndAlso (role = UserRole.ProcurementClerk OrElse role = UserRole.Manager OrElse role = UserRole.SuperAdmin)
        _canManage = (Not isOwner) AndAlso (role = UserRole.Manager OrElse role = UserRole.SuperAdmin)

        btnGenerate.Visible = _canGenerate
        btnBuildPo.Visible = _canGenerate
        If dgvSuggestions.Columns.Contains("colSelect") Then dgvSuggestions.Columns("colSelect").Visible = _canGenerate
        If dgvSuggestions.Columns.Contains("colAccept") Then dgvSuggestions.Columns("colAccept").Visible = _canManage
        If dgvSuggestions.Columns.Contains("colDismiss") Then dgvSuggestions.Columns("colDismiss").Visible = _canManage
        If dgvRestockRequests.Columns.Contains("colReqSelect") Then dgvRestockRequests.Columns("colReqSelect").Visible = _canGenerate
        If dgvRestockRequests.Columns.Contains("colReqDismiss") Then dgvRestockRequests.Columns("colReqDismiss").Visible = _canManage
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
        tabRestockRequests.BackColor = UiThemePalette.Surface
        tabConfigs.BackColor = UiThemePalette.Surface
        VistaControlStyling.StyleSecondaryButton(btnBuildPo, UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnGenerate, UiDensityProfile.ErpOperational)
        dgvSuggestions.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvSuggestions.ReadOnly = False
        dgvRestockRequests.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvRestockRequests.ReadOnly = False
        dgvConfigs.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrids()
        dgvSuggestions.Columns.Clear()
        dgvSuggestions.AddNotSortableColumn(New DataGridViewCheckBoxColumn() With {.Name = "colSelect", .HeaderText = "Sel", .Width = VistaDpiHelper.ScalePx(38, Me), .ReadOnly = False}, VistaColumnKind.CriticalData)
        Dim colSuggProd = dgvSuggestions.AddNotSortableColumn("colProduct", "Product", 150, VistaColumnKind.EllipsizableText)
        colSuggProd.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colSuggProd.MinimumWidth = VistaDpiHelper.ScalePx(150, Me)
        colSuggProd.ReadOnly = True

        Dim colStock = dgvSuggestions.AddNotSortableColumn("colStock", "Stock", VistaDpiHelper.ScalePx(62, Me), VistaColumnKind.CriticalData)
        colStock.ReadOnly = True
        colStock.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colStock.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colReorderPt = dgvSuggestions.AddNotSortableColumn("colReorderPt", "Reorder Pt", VistaDpiHelper.ScalePx(86, Me), VistaColumnKind.CriticalData)
        colReorderPt.ReadOnly = True
        colReorderPt.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colReorderPt.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colSuggQty = dgvSuggestions.AddNotSortableColumn("colSuggQty", "Sugg. Qty", VistaDpiHelper.ScalePx(82, Me), VistaColumnKind.CriticalData)
        colSuggQty.ReadOnly = True
        colSuggQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colSuggQty.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colPrefSup = dgvSuggestions.AddNotSortableColumn("colVendor", "Preferred Supplier", VistaDpiHelper.ScalePx(152, Me), VistaColumnKind.EllipsizableText)
        colPrefSup.ReadOnly = True

        Dim colLead = dgvSuggestions.AddNotSortableColumn("colLead", "Lead (d)", VistaDpiHelper.ScalePx(70, Me), VistaColumnKind.CriticalData)
        colLead.ReadOnly = True
        colLead.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colLead.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        dgvSuggestions.AddNotSortableColumn("colSeasonal", "Seasonal", VistaDpiHelper.ScalePx(74, Me), VistaColumnKind.CriticalData).ReadOnly = True
        dgvSuggestions.AddNotSortableColumn("colStatus", "Status", VistaDpiHelper.ScalePx(82, Me), VistaColumnKind.CriticalData).ReadOnly = True
        dgvSuggestions.AddNotSortableColumn(New DataGridViewButtonColumn() With {.Name = "colAccept", .HeaderText = "Accept", .Text = "Accept", .UseColumnTextForButtonValue = True, .Width = VistaDpiHelper.ScalePx(66, Me)}, VistaColumnKind.CriticalData)
        dgvSuggestions.AddNotSortableColumn(New DataGridViewButtonColumn() With {.Name = "colDismiss", .HeaderText = "Dismiss", .Text = "Dismiss", .UseColumnTextForButtonValue = True, .Width = VistaDpiHelper.ScalePx(70, Me)}, VistaColumnKind.CriticalData)

        dgvRestockRequests.Columns.Clear()
        dgvRestockRequests.AddNotSortableColumn(New DataGridViewCheckBoxColumn() With {.Name = "colReqSelect", .HeaderText = "Sel", .Width = VistaDpiHelper.ScalePx(38, Me), .ReadOnly = False}, VistaColumnKind.CriticalData)
        dgvRestockRequests.AddNotSortableColumn("colReqCode", "Req #", VistaDpiHelper.ScalePx(86, Me), VistaColumnKind.CriticalData).ReadOnly = True
        Dim colReqProd = dgvRestockRequests.AddNotSortableColumn("colReqProduct", "Product", 150, VistaColumnKind.EllipsizableText)
        colReqProd.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colReqProd.MinimumWidth = VistaDpiHelper.ScalePx(140, Me)
        colReqProd.ReadOnly = True
        dgvRestockRequests.AddNotSortableColumn("colReqQty", "Qty", VistaDpiHelper.ScalePx(58, Me), VistaColumnKind.CriticalData).ReadOnly = True
        dgvRestockRequests.AddNotSortableColumn("colReqStock", "Stock", VistaDpiHelper.ScalePx(58, Me), VistaColumnKind.CriticalData).ReadOnly = True
        dgvRestockRequests.AddNotSortableColumn("colReqVel", "30d/d", VistaDpiHelper.ScalePx(60, Me), VistaColumnKind.CriticalData).ReadOnly = True
        dgvRestockRequests.AddNotSortableColumn("colReqRunway", "Runway", VistaDpiHelper.ScalePx(66, Me), VistaColumnKind.CriticalData).ReadOnly = True
        dgvRestockRequests.AddNotSortableColumn("colReqUrgency", "Urgency", VistaDpiHelper.ScalePx(74, Me), VistaColumnKind.CriticalData).ReadOnly = True
        dgvRestockRequests.AddNotSortableColumn("colReqReason", "Reason", VistaDpiHelper.ScalePx(150, Me), VistaColumnKind.EllipsizableText).ReadOnly = True
        dgvRestockRequests.AddNotSortableColumn("colReqBy", "By", VistaDpiHelper.ScalePx(76, Me), VistaColumnKind.CriticalData).ReadOnly = True
        dgvRestockRequests.AddNotSortableColumn("colReqStatus", "Status", VistaDpiHelper.ScalePx(94, Me), VistaColumnKind.CriticalData).ReadOnly = True
        dgvRestockRequests.AddNotSortableColumn(New DataGridViewButtonColumn() With {.Name = "colReqDismiss", .HeaderText = "Dismiss", .Text = "Dismiss", .UseColumnTextForButtonValue = True, .Width = VistaDpiHelper.ScalePx(68, Me)}, VistaColumnKind.CriticalData)

        dgvConfigs.Columns.Clear()
        Dim colCfgProd = dgvConfigs.AddNotSortableColumn("colProduct", "Product", 150, VistaColumnKind.EllipsizableText)
        colCfgProd.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colCfgProd.MinimumWidth = VistaDpiHelper.ScalePx(150, Me)

        Dim colMinThr = dgvConfigs.AddNotSortableColumn("colMinThr", "Min Thr", VistaDpiHelper.ScalePx(70, Me), VistaColumnKind.CriticalData)
        colMinThr.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colMinThr.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colSafety = dgvConfigs.AddNotSortableColumn("colSafety", "Safety", VistaDpiHelper.ScalePx(66, Me), VistaColumnKind.CriticalData)
        colSafety.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colSafety.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colOrderQty = dgvConfigs.AddNotSortableColumn("colOrderQty", "Order Qty", VistaDpiHelper.ScalePx(80, Me), VistaColumnKind.CriticalData)
        colOrderQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colOrderQty.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colCfgLead = dgvConfigs.AddNotSortableColumn("colLead", "Lead (d)", VistaDpiHelper.ScalePx(70, Me), VistaColumnKind.CriticalData)
        colCfgLead.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colCfgLead.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        dgvConfigs.AddNotSortableColumn("colSeasonal", "Seasonal", VistaDpiHelper.ScalePx(72, Me), VistaColumnKind.CriticalData)

        Dim colMult = dgvConfigs.AddNotSortableColumn("colMult", "Mult", VistaDpiHelper.ScalePx(62, Me), VistaColumnKind.CriticalData)
        colMult.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colMult.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        dgvConfigs.AddNotSortableColumn("colVendor", "Preferred Supplier", VistaDpiHelper.ScalePx(158, Me), VistaColumnKind.EllipsizableText)
        dgvConfigs.AddNotSortableColumn("colActive", "Active", VistaDpiHelper.ScalePx(66, Me), VistaColumnKind.CriticalData)
        dgvConfigs.AddNotSortableColumn(New DataGridViewButtonColumn() With {.Name = "colEdit", .HeaderText = "Edit", .Text = "Edit", .UseColumnTextForButtonValue = True, .Width = VistaDpiHelper.ScalePx(64, Me)}, VistaColumnKind.CriticalData)
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _reorderService Is Nothing Then Return
        _suggestions = (Await _reorderService.GetSuggestionsAsync()).ToList()
        _restockRequests = (Await _reorderService.GetRestockRequestsAsync()).ToList()
        _configs = (Await _reorderService.GetConfigurationRowsAsync()).ToList()
        BindGrids()
    End Function

    Public Sub LoadPreviewSampleData(role As UserRole)
        ApplyRolePermissions(role)
        _suggestions = New List(Of ReorderSuggestion) From {
            New ReorderSuggestion() With {.Id = 1, .ProductName = "Complete Fertilizer 14-14-14", .CurrentStock = 18, .ReorderPoint = 30, .SuggestedQuantity = 50, .PreferredVendorName = "AgriChem Supplies", .EstimatedLeadTimeDays = 5, .IsSeasonalAdjusted = True, .Status = "Pending"},
            New ReorderSuggestion() With {.Id = 2, .ProductName = "Hybrid Rice RC222", .CurrentStock = 4, .ReorderPoint = 5, .SuggestedQuantity = 20, .PreferredVendorName = "FarmFresh Seeds Corp.", .EstimatedLeadTimeDays = 7, .IsSeasonalAdjusted = False, .Status = "Accepted"}
        }
        _restockRequests = New List(Of RestockRequest) From {
            New RestockRequest() With {.Id = 1, .ProductId = 1, .ProductName = "Complete Fertilizer 14-14-14", .RequestedQuantity = 25, .CurrentStockSnapshot = 4, .AvgDailySalesSnapshot = 2.5D, .EstimatedDaysToStockout = 1.6D, .Urgency = "Critical", .Reason = "2 days stockout runway", .RequestedBy = "invclerk", .Status = "Open", .RowVersion = 1UL}
        }
        _configs = New List(Of ReorderConfig) From {
            New ReorderConfig() With {.Id = 1, .ProductId = 1, .ProductName = "Complete Fertilizer 14-14-14", .MinimumThreshold = 20, .SafetyStock = 5, .DefaultOrderQuantity = 50, .LeadTimeDays = 5, .IsSeasonalItem = True, .SeasonalMultiplier = 1.50D, .PreferredVendorName = "AgriChem Supplies", .IsActive = True}
        }
        BindGrids()
    End Sub

    Private Sub BindGrids()
        dgvSuggestions.Rows.Clear()
        For Each s As ReorderSuggestion In _suggestions
            Dim isPending As Boolean = String.Equals(s.Status, "Pending", StringComparison.OrdinalIgnoreCase)
            Dim rowIdx As Integer = dgvSuggestions.Rows.Add(
                False,
                s.ProductName,
                s.CurrentStock,
                s.ReorderPoint,
                s.SuggestedQuantity,
                If(s.PreferredVendorName, String.Empty),
                s.EstimatedLeadTimeDays,
                If(s.IsSeasonalAdjusted, "Yes", "No"),
                s.Status)
            dgvSuggestions.Rows(rowIdx).Tag = s
            dgvSuggestions.Rows(rowIdx).Cells("colSelect").ReadOnly = Not isPending
            If Not isPending Then
                For Each actionColName As String In {"colAccept", "colDismiss"}
                    Dim mutedCell As New DataGridViewTextBoxCell() With {.Value = "—"}
                    mutedCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter
                    mutedCell.Style.ForeColor = UiThemePalette.Muted
                    mutedCell.Style.SelectionForeColor = UiThemePalette.Muted
                    mutedCell.Style.BackColor = UiThemePalette.SurfaceMuted
                    dgvSuggestions.Rows(rowIdx).Cells(actionColName) = mutedCell
                    dgvSuggestions.Rows(rowIdx).Cells(actionColName).ReadOnly = True
                Next
            End If
            Dim tone As VistaStatusTone = VistaStatusTone.Info
            If isPending Then
                tone = VistaStatusTone.Warning
            ElseIf String.Equals(s.Status, "Accepted", StringComparison.OrdinalIgnoreCase) Then
                tone = VistaStatusTone.Success
            End If
            dgvSuggestions.Rows(rowIdx).Cells("colStatus").ApplyStatusCellStyle(tone)
        Next

        dgvRestockRequests.Rows.Clear()
        For Each r As RestockRequest In _restockRequests
            Dim isOpen As Boolean = String.Equals(r.Status, "Open", StringComparison.OrdinalIgnoreCase)
            Dim runwayText As String = If(r.EstimatedDaysToStockout.HasValue, $"{r.EstimatedDaysToStockout.Value:N1}d", "N/A")
            Dim rowIdx As Integer = dgvRestockRequests.Rows.Add(
                False,
                r.DisplayCode,
                r.ProductName,
                r.RequestedQuantity,
                r.CurrentStockSnapshot,
                r.AvgDailySalesSnapshot.ToString("N2"),
                runwayText,
                r.Urgency,
                r.Reason,
                r.RequestedBy,
                r.Status)
            dgvRestockRequests.Rows(rowIdx).Tag = r
            dgvRestockRequests.Rows(rowIdx).Cells("colReqSelect").ReadOnly = Not isOpen

            Dim urgTone As VistaStatusTone = If(r.Urgency = "Critical", VistaStatusTone.Danger, If(r.Urgency = "High", VistaStatusTone.Warning, VistaStatusTone.Info))
            dgvRestockRequests.Rows(rowIdx).Cells("colReqUrgency").ApplyStatusCellStyle(urgTone)
            Dim stTone As VistaStatusTone = If(r.Status = "ConvertedToPO", VistaStatusTone.Success, If(isOpen, VistaStatusTone.Warning, VistaStatusTone.Info))
            dgvRestockRequests.Rows(rowIdx).Cells("colReqStatus").ApplyStatusCellStyle(stTone)
        Next

        dgvConfigs.Rows.Clear()
        For Each c As ReorderConfig In _configs
            Dim rowIdx As Integer = dgvConfigs.Rows.Add(
                c.ProductName,
                c.MinimumThreshold,
                c.SafetyStock,
                c.DefaultOrderQuantity,
                c.LeadTimeDays,
                If(c.IsSeasonalItem, "Yes", "No"),
                c.SeasonalMultiplier.ToString("0.00"),
                If(c.PreferredVendorName, "(Auto)"),
                If(c.IsActive, "Yes", "No"))
            dgvConfigs.Rows(rowIdx).Cells("colActive").ApplyStatusCellStyle(If(c.IsActive, VistaStatusTone.Success, VistaStatusTone.Info))
        Next
    End Sub

    Private Async Sub btnBuildPo_Click(sender As Object, e As EventArgs) Handles btnBuildPo.Click
        If Not _canGenerate OrElse _reorderService Is Nothing OrElse _vendorService Is Nothing Then Return
        Dim selectedSuggestions As New List(Of ReorderSuggestion)()
        For Each row As DataGridViewRow In dgvSuggestions.Rows
            If Convert.ToBoolean(row.Cells("colSelect").Value) Then
                Dim s As ReorderSuggestion = TryCast(row.Tag, ReorderSuggestion)
                If s IsNot Nothing AndAlso String.Equals(s.Status, "Pending", StringComparison.OrdinalIgnoreCase) Then
                    selectedSuggestions.Add(s)
                End If
            End If
        Next

        Dim selectedRequests As New List(Of RestockRequest)()
        For Each row As DataGridViewRow In dgvRestockRequests.Rows
            If Convert.ToBoolean(row.Cells("colReqSelect").Value) Then
                Dim r As RestockRequest = TryCast(row.Tag, RestockRequest)
                If r IsNot Nothing AndAlso String.Equals(r.Status, "Open", StringComparison.OrdinalIgnoreCase) Then
                    selectedRequests.Add(r)
                End If
            End If
        Next

        If selectedSuggestions.Count = 0 AndAlso selectedRequests.Count = 0 Then
            ProcurementShellHelper.ShowWarning(FindForm(), "Select at least one Pending suggestion or Open inventory request using the checkboxes.")
            Return
        End If

        Try
            Dim vendors = Await _vendorService.GetAllAsync(False)
            Using dlg As New ReorderToPoDialog(_reorderService, _vendorProductService, vendors, selectedSuggestions, selectedRequests)
                If dlg.ShowDialog(FindForm()) = DialogResult.OK AndAlso dlg.CreatedOrder IsNot Nothing Then
                    MessageBox.Show($"Created Draft PO '{dlg.CreatedOrder.OrderNumber}'.", "VISTA.Procurement", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Await RefreshDataAsync()
                    RaiseEvent DataMutated(Me, EventArgs.Empty)
                End If
            End Using
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(FindForm(), ex.Message)
        End Try
    End Sub

    Private Async Sub btnGenerate_Click(sender As Object, e As EventArgs) Handles btnGenerate.Click
        If _reorderService Is Nothing Then Return
        Try
            Dim created = Await _reorderService.GenerateSuggestionsAsync()
            MessageBox.Show($"Generated {created.Count} new reorder suggestion(s).", "VISTA.Procurement", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Await RefreshDataAsync()
            RaiseEvent DataMutated(Me, EventArgs.Empty)
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(FindForm(), ex.Message)
        End Try
    End Sub

    Private Async Sub dgvSuggestions_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvSuggestions.CellContentClick
        If Not _canManage OrElse _reorderService Is Nothing Then Return
        If e.RowIndex < 0 OrElse e.RowIndex >= _suggestions.Count OrElse e.ColumnIndex < 0 Then Return

        Dim colName As String = dgvSuggestions.Columns(e.ColumnIndex).Name
        Dim suggestion As ReorderSuggestion = _suggestions(e.RowIndex)
        If (colName = "colAccept" OrElse colName = "colDismiss") AndAlso
           Not String.Equals(suggestion.Status, "Pending", StringComparison.OrdinalIgnoreCase) Then
            Return
        End If
        Try
            If colName = "colAccept" Then
                Dim po As PurchaseOrder = Await _reorderService.AcceptSuggestionAsync(suggestion.Id)
                MessageBox.Show($"Created Draft PO '{po.OrderNumber}'.", "VISTA.Procurement", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Await RefreshDataAsync()
                RaiseEvent DataMutated(Me, EventArgs.Empty)
            ElseIf colName = "colDismiss" Then
                Await _reorderService.DismissSuggestionAsync(suggestion.Id)
                Await RefreshDataAsync()
                RaiseEvent DataMutated(Me, EventArgs.Empty)
            End If
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(FindForm(), ex.Message)
        End Try
    End Sub

    Private Async Sub dgvRestockRequests_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvRestockRequests.CellContentClick
        If Not _canManage OrElse _reorderService Is Nothing Then Return
        If e.RowIndex < 0 OrElse e.RowIndex >= _restockRequests.Count Then Return
        If dgvRestockRequests.Columns(e.ColumnIndex).Name <> "colReqDismiss" Then Return

        Dim req As RestockRequest = _restockRequests(e.RowIndex)
        If Not String.Equals(req.Status, "Open", StringComparison.OrdinalIgnoreCase) Then Return
        Dim notes As String = Microsoft.VisualBasic.Interaction.InputBox(
            $"Optional reason for dismissing {req.DisplayCode} ({req.ProductName}):",
            "Dismiss Inventory Request",
            "Sufficient stock or alternative order")
        Try
            Await _reorderService.DismissRestockRequestAsync(req.Id, req.RowVersion, notes)
            Await RefreshDataAsync()
            RaiseEvent DataMutated(Me, EventArgs.Empty)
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
                RaiseEvent DataMutated(Me, EventArgs.Empty)
            End If
        End Using
    End Sub
End Class
