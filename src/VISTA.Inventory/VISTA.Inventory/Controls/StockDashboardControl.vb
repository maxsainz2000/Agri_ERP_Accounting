Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Exporting
Imports VISTA.Inventory.Services
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Exporting
Imports VISTA.Shared.UI

Public Class StockDashboardControl
    Public Event DataMutated As EventHandler

    Private ReadOnly _dashboardService As StockDashboardService
    Private ReadOnly _catalogService As ProductCatalogService
    Private ReadOnly _restockService As RestockRequestService
    Private ReadOnly _role As UserRole
    Private _refreshCts As CancellationTokenSource
    Private _lastData As StockDashboardDto

    Public Sub New(
        dashboardService As StockDashboardService,
        catalogService As ProductCatalogService,
        role As UserRole,
        Optional restockService As RestockRequestService = Nothing)

        InitializeComponent()
        _dashboardService = dashboardService
        _catalogService = catalogService
        _restockService = restockService
        _role = role

        ApplyTheme()
        ConfigureGrid()
        BindFilterDropdowns()

        If role = UserRole.Owner Then
            btnAlertSettings.Visible = False
            btnRequestRestock.Visible = False
        End If
        AddHandler dgvStock.SelectionChanged, Sub(s, e) UpdateToolbarSelectionState()
        UpdateToolbarSelectionState()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont

        pnlKpiSkus.AccentColor = UiThemePalette.Primary
        pnlKpiValue.AccentColor = UiThemePalette.PrimaryHover
        pnlKpiCritical.AccentColor = UiThemePalette.Danger
        pnlKpiLow.AccentColor = UiThemePalette.Warning
        pnlKpiNearExp.AccentColor = UiThemePalette.Warning
        pnlKpiExpired.AccentColor = UiThemePalette.Danger
        pnlKpiShrinkage.AccentColor = UiThemePalette.Warning
        For Each card As VistaCardPanel In {pnlKpiSkus, pnlKpiValue, pnlKpiCritical, pnlKpiLow, pnlKpiNearExp, pnlKpiExpired, pnlKpiShrinkage}
            card.CardPaddingLogical = 8
        Next
        For Each card As VistaCardPanel In {pnlToolbarCard, pnlGridCard}
            card.CardPaddingLogical = 10
        Next
        For Each tlp As TableLayoutPanel In {tlpKpiSkus, tlpKpiValue, tlpKpiCritical, tlpKpiLow, tlpKpiNearExp, tlpKpiExpired, tlpKpiShrinkage}
            tlp.BackColor = UiThemePalette.Surface
        Next
        tlpToolbar.BackColor = UiThemePalette.Surface
        pnlToolbarLeft.BackColor = UiThemePalette.Surface
        pnlToolbarRight.BackColor = UiThemePalette.Surface

        For Each cap As Label In {lblKpiSkusCap, lblKpiValueCap, lblKpiCriticalCap, lblKpiLowCap, lblKpiNearExpCap, lblKpiExpiredCap, lblKpiShrinkageCap}
            cap.Font = UiThemePalette.CaptionFont
            cap.ForeColor = UiThemePalette.Muted
        Next
        For Each valLbl As Label In {lblKpiSkusVal, lblKpiValueVal}
            valLbl.Font = UiThemePalette.TitleFont
            valLbl.ForeColor = UiThemePalette.Text
        Next
        lblKpiCriticalVal.Font = UiThemePalette.TitleFont
        lblKpiCriticalVal.ForeColor = UiThemePalette.DangerText
        lblKpiLowVal.Font = UiThemePalette.TitleFont
        lblKpiLowVal.ForeColor = UiThemePalette.WarningText
        lblKpiNearExpVal.Font = UiThemePalette.TitleFont
        lblKpiNearExpVal.ForeColor = UiThemePalette.WarningText
        lblKpiExpiredVal.Font = UiThemePalette.TitleFont
        lblKpiExpiredVal.ForeColor = UiThemePalette.DangerText
        lblKpiShrinkageVal.Font = UiThemePalette.TitleFont
        lblKpiShrinkageVal.ForeColor = UiThemePalette.WarningText

        VistaControlStyling.StyleSecondaryButton(btnViewDetail, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnAlertSettings, UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnRequestRestock, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnRefresh, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnExportTools, UiDensityProfile.ErpOperational)
        For Each btn As Button In {btnViewDetail, btnAlertSettings, btnRequestRestock, btnRefresh, btnExportTools}
            btn.AutoSizeMode = AutoSizeMode.GrowAndShrink
            btn.MinimumSize = New System.Drawing.Size(0, VistaDpiHelper.ScalePx(30, Me))
            btn.Padding = New Padding(VistaDpiHelper.ScalePx(8, Me), 0, VistaDpiHelper.ScalePx(8, Me), 0)
        Next

        dgvStock.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvStock.Columns.Clear()

        Dim colProduct = dgvStock.AddNotSortableColumn("colProduct", "Product", 185, VistaColumnKind.EllipsizableText)
        colProduct.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProduct.MinimumWidth = VistaDpiHelper.ScalePx(185, Me)

        dgvStock.AddNotSortableColumn("colCategory", "Category", VistaDpiHelper.ScalePx(136, Me), VistaColumnKind.EllipsizableText)

        Dim colStock = dgvStock.AddNotSortableColumn("colStock", "Stock", VistaDpiHelper.ScalePx(68, Me), VistaColumnKind.CriticalData)
        colStock.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colStock.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colRetail = dgvStock.AddNotSortableColumn("colRetail", "Retail", VistaDpiHelper.ScalePx(76, Me), VistaColumnKind.CriticalData)
        colRetail.ApplyCurrencyColumn()

        Dim colFifoCost = dgvStock.AddNotSortableColumn("colFifoCost", "FIFO Cost", VistaDpiHelper.ScalePx(76, Me), VistaColumnKind.CriticalData)
        colFifoCost.ApplyCurrencyColumn()

        Dim colValue = dgvStock.AddNotSortableColumn("colValue", "Value", VistaDpiHelper.ScalePx(88, Me), VistaColumnKind.CriticalData)
        colValue.ApplyCurrencyColumn()
        colValue.DefaultCellStyle.Padding = New Padding(0, 0, VistaDpiHelper.ScalePx(6, Me), 0)

        Dim colVelocity = dgvStock.AddNotSortableColumn("colVelocity", "Velocity (/d)", VistaDpiHelper.ScalePx(120, Me), VistaColumnKind.CriticalData)
        colVelocity.DefaultCellStyle.Padding = New Padding(VistaDpiHelper.ScalePx(6, Me), 0, 0, 0)
        dgvStock.AddNotSortableColumn("colRunway", "Runway (d)", VistaDpiHelper.ScalePx(102, Me), VistaColumnKind.CriticalData)
        dgvStock.AddNotSortableColumn("colStatus", "Status", VistaDpiHelper.ScalePx(70, Me), VistaColumnKind.CriticalData)
        dgvStock.AddNotSortableColumn("colExpiry", "Expiry", VistaDpiHelper.ScalePx(90, Me), VistaColumnKind.CriticalData)
    End Sub

    Private Sub BindFilterDropdowns()
        cboCategory.Items.Clear()
        cboCategory.Items.Add("All Categories")
        cboCategory.SelectedIndex = 0

        cboFilterMode.DataSource = New DashboardFilterMode() {
            DashboardFilterMode.All,
            DashboardFilterMode.Critical,
            DashboardFilterMode.LowOrOut,
            DashboardFilterMode.NearExpiry,
            DashboardFilterMode.Expired,
            DashboardFilterMode.VelocityFast,
            DashboardFilterMode.VelocityModerate,
            DashboardFilterMode.VelocitySlow,
            DashboardFilterMode.VelocityDead
        }
    End Sub

    Public Sub CancelPendingRefresh()
        If _refreshCts IsNot Nothing Then
            Try
                _refreshCts.Cancel()
            Catch
            End Try
            _refreshCts.Dispose()
            _refreshCts = Nothing
        End If
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _dashboardService Is Nothing OrElse IsDisposed OrElse Disposing Then Return

        CancelPendingRefresh()
        Dim cts As New CancellationTokenSource()
        _refreshCts = cts

        Try
            Dim data As StockDashboardDto = Await _dashboardService.GetDashboardDataAsync(cts.Token)
            If cts.IsCancellationRequested OrElse IsDisposed OrElse Disposing Then Return
            _lastData = data
            SyncCategoryFilter(data.Products)
            RenderDashboard(data)
        Catch ex As OperationCanceledException
            ' Expected on tab switch, idle lock, or form close
        Catch ex As Exception
            If IsDisposed OrElse Disposing Then Return
            dgvStock.Rows.Clear()
            dgvStock.Visible = False
            stateOverlay.ShowError(
                "Unable to load stock dashboard",
                ex.Message,
                "Retry",
                Sub()
                    Dim t = RefreshDataAsync()
                End Sub)
        End Try
    End Function

    Private Sub SyncCategoryFilter(products As IReadOnlyList(Of ProductDashboardRowDto))
        Dim prev As String = If(TryCast(cboCategory.SelectedItem, String), "All Categories")
        Dim cats = products.Select(Function(p) p.CategoryName).Where(Function(c) Not String.IsNullOrWhiteSpace(c)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(Function(c) c).ToList()
        cboCategory.Items.Clear()
        cboCategory.Items.Add("All Categories")
        For Each c As String In cats
            cboCategory.Items.Add(c)
        Next
        Dim idx As Integer = cboCategory.Items.IndexOf(prev)
        cboCategory.SelectedIndex = If(idx >= 0, idx, 0)
    End Sub

    Private Sub RenderDashboard(data As StockDashboardDto)
        If IsDisposed OrElse Disposing Then Return

        lblKpiSkusVal.Text = data.TotalActiveProducts.ToString("N0")
        lblKpiValueVal.Text = $"₱{data.TotalStockValue:N2}"
        lblKpiCriticalVal.Text = data.CriticalStockCount.ToString("N0")
        lblKpiLowVal.Text = data.LowStockCount.ToString("N0")
        lblKpiNearExpVal.Text = data.NearExpiryBatchCount.ToString("N0")
        lblKpiExpiredVal.Text = data.ExpiredBatchCount.ToString("N0")
        lblKpiShrinkageVal.Text = $"₱{data.MonthlyShrinkageValue:N2}"

        Dim selectedCategory As String = If(TryCast(cboCategory.SelectedItem, String), "All Categories")
        Dim mode As DashboardFilterMode = If(cboFilterMode.SelectedItem IsNot Nothing, CType(cboFilterMode.SelectedItem, DashboardFilterMode), DashboardFilterMode.All)

        dgvStock.Rows.Clear()
        For Each r As ProductDashboardRowDto In data.Products
            If selectedCategory <> "All Categories" AndAlso Not String.Equals(r.CategoryName, selectedCategory, StringComparison.OrdinalIgnoreCase) Then
                Continue For
            End If
            If Not MatchesFilter(r, mode) Then Continue For

            Dim runwayText As String = If(r.DaysUntilStockout.HasValue, $"{r.DaysUntilStockout.Value:N1} ({r.StockoutRisk})", "—")
            Dim expiryText As String = FormatExpiryBucket(r.ExpiryBucket)
            Dim idx As Integer = dgvStock.Rows.Add(
                r.ProductName,
                r.CategoryName,
                $"{r.CurrentStock} {r.Unit}",
                r.RetailPrice,
                r.FifoOldestUnitCost,
                r.StockValue,
                $"{r.VelocityTier} ({r.AvgDailySales:N2})",
                runwayText,
                r.StockStatus,
                expiryText)
            dgvStock.Rows(idx).Tag = r

            Dim runwayCell = dgvStock.Rows(idx).Cells("colRunway")
            If Not r.DaysUntilStockout.HasValue Then
                runwayCell.Style.ForeColor = UiThemePalette.Muted
                runwayCell.Style.SelectionForeColor = UiThemePalette.Muted
            ElseIf r.StockoutRisk = StockoutRiskLevel.Critical Then
                runwayCell.Style.ForeColor = UiThemePalette.DangerText
                runwayCell.Style.SelectionForeColor = UiThemePalette.DangerText
            ElseIf r.StockoutRisk = StockoutRiskLevel.Warning Then
                runwayCell.Style.ForeColor = UiThemePalette.WarningText
                runwayCell.Style.SelectionForeColor = UiThemePalette.WarningText
            End If

            Dim statusTone As VistaStatusTone = ResolveStockStatusTone(r.StockStatus)
            dgvStock.Rows(idx).Cells("colStatus").ApplyStatusCellStyle(statusTone)

            Dim expiryTone As VistaStatusTone = ResolveExpiryTone(r.ExpiryBucket)
            dgvStock.Rows(idx).Cells("colExpiry").ApplyStatusCellStyle(expiryTone)
        Next

        If dgvStock.Rows.Count = 0 Then
            dgvStock.Visible = False
            stateOverlay.ShowEmpty(
                "No inventory items match these filters",
                "Clear the category or view filter to display all active stock keeping units.",
                "Clear Filters",
                AddressOf ClearFiltersAndRender)
        Else
            dgvStock.Visible = True
            stateOverlay.HideOverlay()
        End If
    End Sub

    Private Shared Function FormatExpiryBucket(bucket As ExpiryBucket) As String
        Select Case bucket
            Case ExpiryBucket.NearExpiry
                Return "Near Expiry"
            Case ExpiryBucket.Expired
                Return "Expired"
            Case Else
                Return "Ok"
        End Select
    End Function

    Private Shared Function ResolveStockStatusTone(status As String) As VistaStatusTone
        Select Case status
            Case "Out", "Critical"
                Return VistaStatusTone.Danger
            Case "Low"
                Return VistaStatusTone.Warning
            Case "Alerts Off"
                Return VistaStatusTone.Info
            Case Else
                Return VistaStatusTone.Success
        End Select
    End Function

    Private Shared Function ResolveExpiryTone(bucket As ExpiryBucket) As VistaStatusTone
        Select Case bucket
            Case ExpiryBucket.Expired
                Return VistaStatusTone.Danger
            Case ExpiryBucket.NearExpiry
                Return VistaStatusTone.Warning
            Case Else
                Return VistaStatusTone.Success
        End Select
    End Function

    Private Sub ClearFiltersAndRender()
        cboCategory.SelectedIndex = 0
        cboFilterMode.SelectedItem = DashboardFilterMode.All
        If _lastData IsNot Nothing Then
            RenderDashboard(_lastData)
        Else
            Dim t = RefreshDataAsync()
        End If
    End Sub

    Private Shared Function MatchesFilter(r As ProductDashboardRowDto, mode As DashboardFilterMode) As Boolean
        Select Case mode
            Case DashboardFilterMode.Critical
                Return r.IsAlertEnabled AndAlso (r.CurrentStock = 0 OrElse r.StockoutRisk = StockoutRiskLevel.Critical)
            Case DashboardFilterMode.LowOrOut
                Return r.IsAlertEnabled AndAlso r.CurrentStock > 0 AndAlso r.CurrentStock <= r.MinimumThreshold AndAlso r.StockoutRisk <> StockoutRiskLevel.Critical
            Case DashboardFilterMode.NearExpiry
                Return r.ExpiryBucket = ExpiryBucket.NearExpiry
            Case DashboardFilterMode.Expired
                Return r.ExpiryBucket = ExpiryBucket.Expired
            Case DashboardFilterMode.VelocityFast
                Return r.VelocityTier = VelocityTier.Fast
            Case DashboardFilterMode.VelocityModerate
                Return r.VelocityTier = VelocityTier.Moderate
            Case DashboardFilterMode.VelocitySlow
                Return r.VelocityTier = VelocityTier.Slow
            Case DashboardFilterMode.VelocityDead
                Return r.VelocityTier = VelocityTier.Dead
            Case Else
                Return True
        End Select
    End Function

    Public Sub LoadPreviewSampleData(role As UserRole)
        Dim sample As New StockDashboardDto() With {
            .TotalActiveProducts = 20,
            .TotalStockValue = 148500.00D,
            .CriticalStockCount = 2,
            .LowStockCount = 3,
            .NearExpiryBatchCount = 2,
            .ExpiredBatchCount = 1,
            .MonthlyShrinkageValue = 2160.00D,
            .Products = New ProductDashboardRowDto() {
                New ProductDashboardRowDto() With {.ProductId = 1, .Sku = "FERT-001", .ProductName = "Complete Fertilizer 14-14-14", .CategoryName = "Fertilizers", .CurrentStock = 42, .Unit = "bag", .RetailPrice = 1250D, .FifoOldestUnitCost = 1000D, .StockValue = 42000D, .MinimumThreshold = 10, .IsAlertEnabled = True, .VelocityTier = VelocityTier.Fast, .AvgDailySales = 3.2D, .DaysUntilStockout = 13.1D, .StockoutRisk = StockoutRiskLevel.Warning, .StockStatus = "Normal", .ExpiryBucket = ExpiryBucket.Ok},
                New ProductDashboardRowDto() With {.ProductId = 6, .Sku = "PEST-001", .ProductName = "Malathion 57 EC", .CategoryName = "Pesticides/Chemicals", .CurrentStock = 4, .Unit = "bottle", .RetailPrice = 480D, .FifoOldestUnitCost = 360D, .StockValue = 1440D, .MinimumThreshold = 5, .IsAlertEnabled = True, .VelocityTier = VelocityTier.Moderate, .AvgDailySales = 0.8D, .DaysUntilStockout = 5.0D, .StockoutRisk = StockoutRiskLevel.Critical, .StockStatus = "Critical", .ExpiryBucket = ExpiryBucket.NearExpiry},
                New ProductDashboardRowDto() With {.ProductId = 11, .Sku = "SEED-001", .ProductName = "Hybrid Rice RC222", .CategoryName = "Seeds", .CurrentStock = 0, .Unit = "kg", .RetailPrice = 1950D, .FifoOldestUnitCost = 0D, .StockValue = 0D, .MinimumThreshold = 5, .IsAlertEnabled = True, .VelocityTier = VelocityTier.Dead, .AvgDailySales = 0D, .StockoutRisk = StockoutRiskLevel.Ok, .StockStatus = "Out", .ExpiryBucket = ExpiryBucket.Expired}
            }
        }
        _lastData = sample
        SyncCategoryFilter(sample.Products)
        RenderDashboard(sample)
    End Sub

#If DEBUG Then
    Friend Sub ApplyPreviewState(state As String)
        Select Case If(state, String.Empty).Trim().ToLowerInvariant()
            Case "empty"
                dgvStock.Rows.Clear()
                dgvStock.Visible = False
                stateOverlay.ShowEmpty(
                    "No inventory items match these filters",
                    "Clear the category or view filter to display all active stock keeping units.",
                    "Clear Filters",
                    AddressOf ClearFiltersAndRender)
            Case "error"
                dgvStock.Rows.Clear()
                dgvStock.Visible = False
                stateOverlay.ShowError(
                    "Unable to load stock dashboard",
                    "The inventory client could not reach the central database. Check your LAN connection and retry.",
                    "Retry",
                    Sub()
                        Dim t = RefreshDataAsync()
                    End Sub)
            Case Else
                dgvStock.Visible = True
                stateOverlay.HideOverlay()
        End Select
    End Sub
#End If

    Private Sub cboCategory_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboCategory.SelectedIndexChanged
        If _lastData IsNot Nothing Then RenderDashboard(_lastData)
    End Sub

    Private Sub cboFilterMode_Format(sender As Object, e As ListControlConvertEventArgs) Handles cboFilterMode.Format
        If TypeOf e.ListItem Is DashboardFilterMode Then
            Select Case DirectCast(e.ListItem, DashboardFilterMode)
                Case DashboardFilterMode.All
                    e.Value = "All"
                Case DashboardFilterMode.Critical
                    e.Value = "Critical"
                Case DashboardFilterMode.LowOrOut
                    e.Value = "Low Stock"
                Case DashboardFilterMode.NearExpiry
                    e.Value = "Near Expiry"
                Case DashboardFilterMode.Expired
                    e.Value = "Expired"
                Case DashboardFilterMode.VelocityFast
                    e.Value = "Fast Moving"
                Case DashboardFilterMode.VelocityModerate
                    e.Value = "Moderate"
                Case DashboardFilterMode.VelocitySlow
                    e.Value = "Slow Moving"
                Case DashboardFilterMode.VelocityDead
                    e.Value = "Dead Stock"
            End Select
        End If
    End Sub

    Private Sub cboFilterMode_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboFilterMode.SelectedIndexChanged
        If _lastData IsNot Nothing Then RenderDashboard(_lastData)
    End Sub

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await RefreshDataAsync()
    End Sub

    Private Async Sub btnViewDetail_Click(sender As Object, e As EventArgs) Handles btnViewDetail.Click
        If _dashboardService Is Nothing OrElse dgvStock.SelectedRows.Count = 0 Then Return
        Dim row = TryCast(dgvStock.SelectedRows(0).Tag, ProductDashboardRowDto)
        If row Is Nothing Then Return
        Try
            Dim detail = Await _dashboardService.GetProductDetailAsync(row.ProductId)
            Using dlg As New ProductDetailDialog(detail)
                dlg.ShowDialog(Me)
            End Using
        Catch ex As Exception
            InventoryShellHelper.ShowWarning(Me, ex.Message)
        End Try
    End Sub

    Private Async Sub btnAlertSettings_Click(sender As Object, e As EventArgs) Handles btnAlertSettings.Click
        If _catalogService Is Nothing OrElse _role = UserRole.Owner OrElse dgvStock.SelectedRows.Count = 0 Then Return
        Dim row = TryCast(dgvStock.SelectedRows(0).Tag, ProductDashboardRowDto)
        If row Is Nothing Then Return
        Try
            Dim cfg = Await _catalogService.GetAlertConfigAsync(row.ProductId)
            Using dlg As New AlertConfigDialog(_catalogService, cfg)
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    Await RefreshDataAsync()
                    RaiseEvent DataMutated(Me, EventArgs.Empty)
                End If
            End Using
        Catch ex As Exception
            InventoryShellHelper.ShowWarning(Me, ex.Message)
        End Try
    End Sub

    Private Sub UpdateToolbarSelectionState()
        Dim hasSel As Boolean = (dgvStock.SelectedRows.Count > 0) AndAlso (TryCast(dgvStock.SelectedRows(0).Tag, ProductDashboardRowDto) IsNot Nothing)
        btnViewDetail.Enabled = hasSel
        btnAlertSettings.Enabled = hasSel AndAlso (_role <> UserRole.Owner)
        btnRequestRestock.Enabled = hasSel AndAlso (_role <> UserRole.Owner)
    End Sub

    Private Async Sub btnRequestRestock_Click(sender As Object, e As EventArgs) Handles btnRequestRestock.Click
        If _role = UserRole.Owner OrElse dgvStock.SelectedRows.Count = 0 Then Return
        Dim row = TryCast(dgvStock.SelectedRows(0).Tag, ProductDashboardRowDto)
        If row Is Nothing Then Return
        Using dlg As New RequestRestockDialog(_restockService, row, _role, openHistoryTab:=False)
            dlg.ShowDialog(Me)
            If dlg.WasMutated Then
                Await RefreshDataAsync()
                RaiseEvent DataMutated(Me, EventArgs.Empty)
            End If
        End Using
    End Sub

    Private Sub btnExportTools_Click(sender As Object, e As EventArgs) Handles btnExportTools.Click
        InventoryShellHelper.ShowToolsMenu(btnExportTools, {
            ("Restock Requests...", _restockService IsNot Nothing, Sub() OpenRestockRequestsHistory()),
            ("Stock Valuation PDF...", _lastData IsNot Nothing, Sub() ExportValuationPdf())
        })
    End Sub

    Private Async Sub OpenRestockRequestsHistory()
        Using dlg As New RequestRestockDialog(_restockService, Nothing, _role, openHistoryTab:=True)
            dlg.ShowDialog(Me)
            If dlg.WasMutated Then
                Await RefreshDataAsync()
                RaiseEvent DataMutated(Me, EventArgs.Empty)
            End If
        End Using
    End Sub

    Private Sub ExportValuationPdf()
        If _lastData Is Nothing Then Return
        Try
            Dim pdf As ReportPdfResult = InventoryPdfReportExporter.GenerateStockValuationPdf(_lastData)
            Using dlg As New ReportPreviewDialog(pdf)
                dlg.ShowDialog(FindForm())
            End Using
        Catch ex As Exception
            InventoryShellHelper.ShowWarning(FindForm(), ex.Message)
        End Try
    End Sub
End Class
