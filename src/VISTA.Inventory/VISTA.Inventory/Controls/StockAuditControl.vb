Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Exporting
Imports VISTA.Inventory.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Exporting
Imports VISTA.Shared.UI

Public Class StockAuditControl
    Public Event DataMutated As EventHandler

    Private ReadOnly _auditService As InventoryAuditService
    Private ReadOnly _catalogService As ProductCatalogService
    Private ReadOnly _role As UserRole
    Private _activeProducts As IReadOnlyList(Of Product) = Array.Empty(Of Product)()
    Private _currentPrep As AuditPreparationDto
    Private _loadingPrep As Boolean
    Private _lastRecords As IReadOnlyList(Of StockAuditRecord) = Array.Empty(Of StockAuditRecord)()

    Public Sub New(auditService As InventoryAuditService, catalogService As ProductCatalogService, role As UserRole)
        InitializeComponent()
        _auditService = auditService
        _catalogService = catalogService
        _role = role

        ApplyTheme()
        ConfigureGrid()

        If role = UserRole.Owner Then
            pnlEntryCard.Visible = False
            btnSuggestedAudits.Visible = False
        End If
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        pnlEntryCard.AccentColor = UiThemePalette.Primary
        pnlEntryCard.CardPaddingLogical = 10
        pnlToolbarCard.CardPaddingLogical = 10
        pnlGridCard.CardPaddingLogical = 10
        pnlEntry.BackColor = UiThemePalette.Surface
        flpEntryRow1.BackColor = UiThemePalette.Surface
        flpEntryRow2.BackColor = UiThemePalette.Surface
        pnlToolbar.BackColor = UiThemePalette.Surface

        lblExpectedVal.Font = UiThemePalette.HeaderFont
        lblExpectedVal.ForeColor = UiThemePalette.Text
        lblVariancePreview.Font = UiThemePalette.CaptionFont
        lblBatchHistoryStatus.Font = UiThemePalette.CaptionFont
        lblBatchHistoryStatus.ForeColor = UiThemePalette.Muted

        VistaControlStyling.StylePrimaryButton(btnPostCount, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnSuggestedAudits, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnRefresh, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnExportTools, UiDensityProfile.ErpOperational)

        dgvAudit.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvAudit.Columns.Clear()
        dgvAudit.AddNotSortableColumn("colAuditDate", "Audit Date", VistaDpiHelper.ScalePx(115, Me), VistaColumnKind.CriticalData)

        Dim colProduct = dgvAudit.AddNotSortableColumn("colProduct", "Product", 210, VistaColumnKind.EllipsizableText)
        colProduct.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProduct.MinimumWidth = VistaDpiHelper.ScalePx(210, Me)
        colProduct.FillWeight = 55.0F

        Dim colExpected = dgvAudit.AddNotSortableColumn("colExpected", "Expected", VistaDpiHelper.ScalePx(90, Me), VistaColumnKind.CriticalData)
        colExpected.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colExpected.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colCounted = dgvAudit.AddNotSortableColumn("colCounted", "Counted", VistaDpiHelper.ScalePx(90, Me), VistaColumnKind.CriticalData)
        colCounted.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colCounted.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colVariance = dgvAudit.AddNotSortableColumn("colVariance", "Variance", VistaDpiHelper.ScalePx(88, Me), VistaColumnKind.CriticalData)
        colVariance.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colVariance.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        dgvAudit.AddNotSortableColumn("colPerformedBy", "Performed By", VistaDpiHelper.ScalePx(115, Me), VistaColumnKind.CriticalData)

        Dim colNotes = dgvAudit.AddNotSortableColumn("colNotes", "Notes", 180, VistaColumnKind.EllipsizableText)
        colNotes.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colNotes.MinimumWidth = VistaDpiHelper.ScalePx(180, Me)
        colNotes.FillWeight = 45.0F
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _auditService Is Nothing OrElse _catalogService Is Nothing OrElse IsDisposed Then Return

        Try
            If _role <> UserRole.Owner Then
                Dim allProducts = Await _catalogService.GetProductsAsync(False)
                _activeProducts = allProducts.Where(Function(p) p.IsActive).ToList()
                _loadingPrep = True
                Try
                    Dim prevId As Integer? = If(TypeOf cboProduct.SelectedValue Is Integer, CType(cboProduct.SelectedValue, Integer?), CType(Nothing, Integer?))
                    cboProduct.DisplayMember = "Name"
                    cboProduct.ValueMember = "Id"
                    cboProduct.DataSource = _activeProducts.ToList()
                    If prevId.HasValue AndAlso _activeProducts.Any(Function(p) p.Id = prevId.Value) Then
                        cboProduct.SelectedValue = prevId.Value
                    End If
                Finally
                    _loadingPrep = False
                End Try
                Await LoadPreparationAsync()
            End If

            Await LoadAuditGridAsync()
        Catch ex As Exception
            If IsDisposed Then Return
            dgvAudit.Rows.Clear()
            dgvAudit.Visible = False
            stateOverlay.ShowError(
                "Unable to load stock audits",
                ex.Message,
                "Retry",
                Sub()
                    Dim t = RefreshDataAsync()
                End Sub)
        End Try
    End Function

    Private Async Function LoadPreparationAsync() As Task
        If _auditService Is Nothing OrElse _loadingPrep OrElse cboProduct.SelectedValue Is Nothing Then Return
        Dim pid As Integer = CInt(cboProduct.SelectedValue)
        _currentPrep = Await _auditService.GetAuditPreparationAsync(pid)
        lblExpectedVal.Text = _currentPrep.ExpectedQuantity.ToString("N0")
        nudCounted.Value = _currentPrep.ExpectedQuantity
        If _currentPrep.LatestRecordedUnitCost.HasValue Then
            nudSurplusCost.Value = _currentPrep.LatestRecordedUnitCost.Value
        Else
            nudSurplusCost.Value = 0D
        End If
        dtpSurplusExpiry.Value = InventoryDateNormalization.ManilaToday().AddMonths(6)
        UpdateConditionalInputs()
    End Function

    Public Shared Function FormatVariancePreview(variance As Integer) As String
        If variance = 0 Then Return "Var: 0"
        If variance > 0 Then Return $"+{variance} Surplus"
        Return $"{variance} Shortage"
    End Function

    Private Sub UpdateConditionalInputs()
        If _currentPrep Is Nothing Then
            nudSurplusCost.Enabled = False
            dtpSurplusExpiry.Enabled = False
            lblVariancePreview.Text = String.Empty
            lblVariancePreview.Visible = False
            lblBatchHistoryStatus.Text = String.Empty
            Return
        End If
        Dim variance As Integer = CInt(nudCounted.Value) - _currentPrep.ExpectedQuantity
        lblVariancePreview.Visible = True
        lblVariancePreview.Text = FormatVariancePreview(variance)
        If variance = 0 Then
            lblVariancePreview.BackColor = UiThemePalette.SuccessBg
            lblVariancePreview.ForeColor = UiThemePalette.SuccessText
        ElseIf variance > 0 Then
            lblVariancePreview.BackColor = UiThemePalette.InfoBg
            lblVariancePreview.ForeColor = UiThemePalette.InfoText
        Else
            lblVariancePreview.BackColor = UiThemePalette.DangerBg
            lblVariancePreview.ForeColor = UiThemePalette.DangerText
        End If

        Dim isSurplus As Boolean = (variance > 0)
        nudSurplusCost.Enabled = (isSurplus AndAlso Not _currentPrep.HasPriorBatchHistory)
        dtpSurplusExpiry.Enabled = (isSurplus AndAlso _currentPrep.HasExpiry)
        If _currentPrep.HasPriorBatchHistory AndAlso _currentPrep.LatestRecordedUnitCost.HasValue Then
            lblBatchHistoryStatus.Text = $"Prior Cost: ₱{_currentPrep.LatestRecordedUnitCost.Value:N2}"
        Else
            lblBatchHistoryStatus.Text = "No prior cost (enter)"
        End If
    End Sub

    Private Async Function LoadAuditGridAsync() As Task
        If _auditService Is Nothing Then Return
        Dim records As IReadOnlyList(Of StockAuditRecord) = If(
            chkLatestPerSku.Checked,
            Await _auditService.GetLatestAuditPerProductAsync(),
            Await _auditService.GetAuditHistoryAsync(Nothing, 100))
        BindGrid(records)
    End Function

    Private Sub BindGrid(records As IReadOnlyList(Of StockAuditRecord))
        _lastRecords = If(records, Array.Empty(Of StockAuditRecord)())
        dgvAudit.Rows.Clear()
        If records.Count = 0 Then
            dgvAudit.Visible = False
            stateOverlay.ShowEmpty(
                "No cycle-count audit records yet",
                "Post a physical stock count above to record your first audit entry.",
                "Refresh",
                Sub()
                    Dim t = RefreshDataAsync()
                End Sub)
            Return
        End If

        dgvAudit.Visible = True
        stateOverlay.HideOverlay()
        For Each r In records
            Dim varText As String = If(r.Variance > 0, $"+{r.Variance}", r.Variance.ToString())
            Dim idx As Integer = dgvAudit.Rows.Add(
                InventoryDateNormalization.ToManilaDate(r.AuditedAt).ToString("yyyy-MM-dd"),
                r.ProductName,
                r.ExpectedQuantity,
                r.PhysicalCount,
                varText,
                r.PerformedBy,
                r.Notes)
            Dim tone As VistaStatusTone = If(r.Variance = 0, VistaStatusTone.Success, If(r.Variance > 0, VistaStatusTone.Info, VistaStatusTone.Danger))
            dgvAudit.Rows(idx).Cells("colVariance").ApplyStatusCellStyle(tone)
        Next
    End Sub

    Public Sub LoadPreviewSampleData(role As UserRole)
        Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
        _loadingPrep = True
        Try
            cboProduct.DisplayMember = "Name"
            cboProduct.ValueMember = "Id"
            cboProduct.DataSource = New Product() {
                New Product() With {.Id = 1, .Name = "Complete Fertilizer 14-14-14", .Sku = "FERT-001", .IsActive = True}
            }
        Finally
            _loadingPrep = False
        End Try
        _currentPrep = New AuditPreparationDto() With {.ProductId = 1, .ExpectedQuantity = 42, .LatestRecordedUnitCost = 1000D, .HasPriorBatchHistory = True, .HasExpiry = False}
        lblExpectedVal.Text = "42"
        nudCounted.Value = 42
        nudSurplusCost.Value = 1000D
        dtpSurplusExpiry.Value = InventoryDateNormalization.ManilaToday().AddMonths(6)
        UpdateConditionalInputs()
        BindGrid(New StockAuditRecord() {
            New StockAuditRecord() With {.AuditedAt = nowUtc, .ProductName = "Complete Fertilizer 14-14-14", .ExpectedQuantity = 42, .PhysicalCount = 42, .Variance = 0, .PerformedBy = "inv_clerk", .Notes = "Monthly cycle count"},
            New StockAuditRecord() With {.AuditedAt = nowUtc.AddDays(-2), .ProductName = "Malathion 57 EC", .ExpectedQuantity = 10, .PhysicalCount = 8, .Variance = -2, .PerformedBy = "inv_clerk", .Notes = "2 broken bottles found in storage"}
        })
    End Sub

    Private Async Sub cboProduct_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboProduct.SelectedIndexChanged
        If _auditService IsNot Nothing AndAlso Not _loadingPrep AndAlso IsHandleCreated Then
            Await LoadPreparationAsync()
        End If
    End Sub

    Private Sub nudCounted_ValueChanged(sender As Object, e As EventArgs) Handles nudCounted.ValueChanged
        UpdateConditionalInputs()
    End Sub

    Private Async Sub chkLatestPerSku_CheckedChanged(sender As Object, e As EventArgs) Handles chkLatestPerSku.CheckedChanged
        If _auditService IsNot Nothing AndAlso IsHandleCreated Then
            Await LoadAuditGridAsync()
        End If
    End Sub

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await RefreshDataAsync()
    End Sub

    Private Async Sub btnPostCount_Click(sender As Object, e As EventArgs) Handles btnPostCount.Click
        If _auditService Is Nothing OrElse _currentPrep Is Nothing OrElse _role = UserRole.Owner Then Return
        btnPostCount.Enabled = False
        Dim conflictEx As ConcurrencyConflictException = Nothing
        Try
            Dim counted As Integer = CInt(nudCounted.Value)
            Dim isSurplus As Boolean = (counted > _currentPrep.ExpectedQuantity)
            Dim subReq As New StockCountSubmission() With {
                .ProductId = _currentPrep.ProductId,
                .ExpectedSystemQuantity = _currentPrep.ExpectedQuantity,
                .PhysicalCount = counted,
                .SurplusUnitCost = If(isSurplus AndAlso Not _currentPrep.HasPriorBatchHistory, CType(nudSurplusCost.Value, Decimal?), CType(Nothing, Decimal?)),
                .SurplusExpiryDate = If(isSurplus AndAlso _currentPrep.HasExpiry, CType(dtpSurplusExpiry.Value.Date, DateTime?), CType(Nothing, DateTime?)),
                .Notes = txtNotes.Text
            }
            Await _auditService.PerformStockCountAsync(subReq)
            txtNotes.Clear()
            Await RefreshDataAsync()
            RaiseEvent DataMutated(Me, EventArgs.Empty)
        Catch ex As ConcurrencyConflictException
            conflictEx = ex
        Catch ex As Exception
            InventoryShellHelper.ShowWarning(Me, ex.Message)
        Finally
            btnPostCount.Enabled = True
        End Try

        If conflictEx IsNot Nothing AndAlso InventoryShellHelper.ShowConcurrencyConflict(Me, conflictEx.Message) Then
            Await RefreshDataAsync()
        End If
    End Sub

    Private Sub btnExportTools_Click(sender As Object, e As EventArgs) Handles btnExportTools.Click
        InventoryShellHelper.ShowToolsMenu(btnExportTools, {
            ("Stock Audit PDF...", _lastRecords.Count > 0, Sub() ExportAuditPdf())
        })
    End Sub

    Private Sub ExportAuditPdf()
        If _lastRecords Is Nothing OrElse _lastRecords.Count = 0 Then Return
        Try
            Dim pdf As ReportPdfResult = InventoryPdfReportExporter.GenerateStockAuditPdf(_lastRecords)
            Using dlg As New ReportPreviewDialog(pdf)
                dlg.ShowDialog(FindForm())
            End Using
        Catch ex As Exception
            InventoryShellHelper.ShowWarning(FindForm(), ex.Message)
        End Try
    End Sub

    Private Sub btnSuggestedAudits_Click(sender As Object, e As EventArgs) Handles btnSuggestedAudits.Click
        If _auditService Is Nothing Then Return
        Using dlg As New AuditPriorityDialog(_auditService)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK AndAlso dlg.SelectedProductId.HasValue Then
                If _activeProducts.Any(Function(p) p.Id = dlg.SelectedProductId.Value) Then
                    cboProduct.SelectedValue = dlg.SelectedProductId.Value
                End If
            End If
        End Using
    End Sub
End Class
