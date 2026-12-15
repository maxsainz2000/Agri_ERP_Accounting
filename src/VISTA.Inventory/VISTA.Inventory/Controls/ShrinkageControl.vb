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
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class ShrinkageControl
    Public Event DataMutated As EventHandler

    Private NotInheritable Class BatchChoiceItem
        Public Property Batch As StockBatch
        Public Property DisplayText As String = String.Empty
        Public Overrides Function ToString() As String
            Return DisplayText
        End Function
    End Class

    Private ReadOnly _shrinkageService As ShrinkageService
    Private ReadOnly _catalogService As ProductCatalogService
    Private ReadOnly _authService As AuthenticationService
    Private ReadOnly _role As UserRole
    Private _loadingProducts As Boolean
    Private _lastRecords As IReadOnlyList(Of ShrinkageRecord) = Array.Empty(Of ShrinkageRecord)()

    Public Sub New(
        shrinkageService As ShrinkageService,
        catalogService As ProductCatalogService,
        authService As AuthenticationService,
        role As UserRole)

        InitializeComponent()
        _shrinkageService = shrinkageService
        _catalogService = catalogService
        _authService = authService
        _role = role

        ApplyTheme()
        ConfigureGrid()
        cboReason.DataSource = ShrinkageReasons.Allowed.ToList()

        If role = UserRole.Owner Then
            pnlEntryCard.Visible = False
        End If
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        pnlEntryCard.AccentColor = UiThemePalette.Danger
        pnlEntryCard.CardPaddingLogical = 10
        pnlToolbarCard.CardPaddingLogical = 10
        pnlGridCard.CardPaddingLogical = 10
        pnlEntry.BackColor = UiThemePalette.Surface
        flpEntryRow1.BackColor = UiThemePalette.Surface
        flpEntryRow2.BackColor = UiThemePalette.Surface
        pnlToolbar.BackColor = UiThemePalette.Surface

        lblMonthlyTotal.Font = UiThemePalette.SectionHeaderFont
        lblMonthlyTotal.ForeColor = UiThemePalette.DangerText

        VistaControlStyling.StyleDangerButton(btnRecord, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnRefresh, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnExportTools, UiDensityProfile.ErpOperational)
        cboBatch.DropDownWidth = VistaDpiHelper.ScalePx(420, Me)

        dgvShrinkage.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvShrinkage.Columns.Clear()
        dgvShrinkage.AddNotSortableColumn("colRecordedDate", "Recorded Date", VistaDpiHelper.ScalePx(118, Me), VistaColumnKind.CriticalData)

        Dim colProduct = dgvShrinkage.AddNotSortableColumn("colProduct", "Product", 185, VistaColumnKind.EllipsizableText)
        colProduct.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProduct.MinimumWidth = VistaDpiHelper.ScalePx(185, Me)

        dgvShrinkage.AddNotSortableColumn("colBatch", "Batch", VistaDpiHelper.ScalePx(72, Me), VistaColumnKind.CriticalData)

        Dim colQtyLost = dgvShrinkage.AddNotSortableColumn("colQtyLost", "Qty Lost", VistaDpiHelper.ScalePx(80, Me), VistaColumnKind.CriticalData)
        colQtyLost.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colQtyLost.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colUnitCost = dgvShrinkage.AddNotSortableColumn("colUnitCost", "Unit Cost", VistaDpiHelper.ScalePx(92, Me), VistaColumnKind.CriticalData)
        colUnitCost.ApplyCurrencyColumn()

        Dim colTotalLoss = dgvShrinkage.AddNotSortableColumn("colTotalLoss", "Total Loss", VistaDpiHelper.ScalePx(102, Me), VistaColumnKind.CriticalData)
        colTotalLoss.ApplyCurrencyColumn()

        dgvShrinkage.AddNotSortableColumn("colReason", "Reason", VistaDpiHelper.ScalePx(102, Me), VistaColumnKind.CriticalData)
        dgvShrinkage.AddNotSortableColumn("colRecordedBy", "Recorded By", VistaDpiHelper.ScalePx(102, Me), VistaColumnKind.CriticalData)
        dgvShrinkage.AddNotSortableColumn("colAuthorizedBy", "Authorized By", VistaDpiHelper.ScalePx(112, Me), VistaColumnKind.CriticalData)
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _shrinkageService Is Nothing OrElse _catalogService Is Nothing OrElse IsDisposed Then Return

        Try
            If _role <> UserRole.Owner Then
                Dim allProducts = Await _catalogService.GetProductsAsync(False)
                Dim active = allProducts.Where(Function(p) p.IsActive).ToList()
                _loadingProducts = True
                Try
                    Dim prevId As Integer? = If(TypeOf cboProduct.SelectedValue Is Integer, CType(cboProduct.SelectedValue, Integer?), CType(Nothing, Integer?))
                    cboProduct.DisplayMember = "Name"
                    cboProduct.ValueMember = "Id"
                    cboProduct.DataSource = active
                    If prevId.HasValue AndAlso active.Any(Function(p) p.Id = prevId.Value) Then
                        cboProduct.SelectedValue = prevId.Value
                    End If
                Finally
                    _loadingProducts = False
                End Try
                Await LoadSelectableBatchesAsync()
            End If

            Dim monthStart As DateTime = InventoryDateNormalization.GetManilaMonthStartUtc()
            Dim nextDay As DateTime = InventoryDateNormalization.GetManilaNextDayStartUtc()
            Dim monthlyLoss As Decimal = Await _shrinkageService.GetTotalShrinkageValueAsync(monthStart, nextDay)
            lblMonthlyTotal.Text = $"Current Month Total Loss: ₱{monthlyLoss:N2}"

            Dim history = Await _shrinkageService.GetShrinkageHistoryAsync(Nothing, 200)
            BindGrid(history)
        Catch ex As Exception
            If IsDisposed Then Return
            dgvShrinkage.Rows.Clear()
            dgvShrinkage.Visible = False
            stateOverlay.ShowError(
                "Unable to load shrinkage records",
                ex.Message,
                "Retry",
                Sub()
                    Dim t = RefreshDataAsync()
                End Sub)
        End Try
    End Function

    Private Async Function LoadSelectableBatchesAsync() As Task
        If _shrinkageService Is Nothing OrElse _loadingProducts Then Return
        cboBatch.Items.Clear()
        cboBatch.Items.Add(New BatchChoiceItem() With {.Batch = Nothing, .DisplayText = "(FIFO Auto-Deduct)"})

        If TypeOf cboProduct.SelectedValue Is Integer Then
            Dim pid As Integer = CInt(cboProduct.SelectedValue)
            Dim batches = Await _shrinkageService.GetSelectableBatchesAsync(pid)
            For Each b In batches
                Dim expText As String = If(b.ExpiryDate.HasValue, $"Exp {InventoryDateNormalization.ToManilaDate(b.ExpiryDate.Value):yyyy-MM-dd}", "No Expiry")
                Dim poTag As String = If(b.SourcePurchaseOrderId.HasValue, $", PO #{b.SourcePurchaseOrderId.Value}", String.Empty)
                Dim lotTag As String = If(String.IsNullOrWhiteSpace(b.SupplierLotNumber), String.Empty, $", Lot {b.SupplierLotNumber.Trim()}")
                cboBatch.Items.Add(New BatchChoiceItem() With {
                    .Batch = b,
                    .DisplayText = $"#{b.Id} — Rem {b.QuantityRemaining} @ ₱{b.UnitCost:N2} ({expText}{poTag}{lotTag})"
                })
            Next
        End If
        cboBatch.SelectedIndex = 0
    End Function

    Private Sub BindGrid(records As IReadOnlyList(Of ShrinkageRecord))
        _lastRecords = If(records, Array.Empty(Of ShrinkageRecord)())
        dgvShrinkage.Rows.Clear()
        If records.Count = 0 Then
            dgvShrinkage.Visible = False
            stateOverlay.ShowEmpty(
                "No shrinkage write-offs recorded",
                "Select a product and record damaged or spoiled stock above when shrinkage occurs.",
                "Refresh",
                Sub()
                    Dim t = RefreshDataAsync()
                End Sub)
            Return
        End If

        dgvShrinkage.Visible = True
        stateOverlay.HideOverlay()
        For Each r In records
            Dim idx As Integer = dgvShrinkage.Rows.Add(
                InventoryDateNormalization.ToManilaDate(r.RecordedDate).ToString("yyyy-MM-dd"),
                r.ProductName,
                If(r.StockBatchId.HasValue, $"#{r.StockBatchId.Value}", "FIFO"),
                r.QuantityLost,
                r.UnitCost,
                r.TotalValue,
                r.Reason,
                r.CreatedBy,
                If(r.AuthorizedBy, "—"))

            Dim tone As VistaStatusTone = ResolveReasonTone(r.Reason)
            dgvShrinkage.Rows(idx).Cells("colReason").ApplyStatusCellStyle(tone)
        Next
    End Sub

    Private Shared Function ResolveReasonTone(reason As String) As VistaStatusTone
        Select Case reason
            Case "Expiry", "Spoilage"
                Return VistaStatusTone.Danger
            Case "Damage"
                Return VistaStatusTone.Warning
            Case Else
                Return VistaStatusTone.Info
        End Select
    End Function

    Public Sub LoadPreviewSampleData(role As UserRole)
        Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
        _loadingProducts = True
        Try
            cboProduct.DisplayMember = "Name"
            cboProduct.ValueMember = "Id"
            cboProduct.DataSource = New Product() {
                New Product() With {.Id = 6, .Name = "Malathion 57 EC", .Sku = "PEST-001", .IsActive = True}
            }
        Finally
            _loadingProducts = False
        End Try
        cboBatch.Items.Clear()
        cboBatch.Items.Add(New BatchChoiceItem() With {.Batch = Nothing, .DisplayText = "(FIFO Auto-Deduct)"})
        cboBatch.SelectedIndex = 0
        lblMonthlyTotal.Text = "Current Month Total Loss: ₱2,160.00"
        BindGrid(New ShrinkageRecord() {
            New ShrinkageRecord() With {.RecordedDate = nowUtc, .ProductName = "Malathion 57 EC", .StockBatchId = 14, .QuantityLost = 2, .UnitCost = 360D, .TotalValue = 720D, .Reason = "Damage", .CreatedBy = "inv_clerk", .AuthorizedBy = "manager"},
            New ShrinkageRecord() With {.RecordedDate = nowUtc.AddDays(-1), .ProductName = "Malathion 57 EC", .StockBatchId = 12, .QuantityLost = 4, .UnitCost = 360D, .TotalValue = 1440D, .Reason = "Expiry", .CreatedBy = "inv_clerk", .AuthorizedBy = "manager"}
        })
    End Sub

    Private Async Sub cboProduct_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboProduct.SelectedIndexChanged
        If _shrinkageService IsNot Nothing AndAlso Not _loadingProducts AndAlso IsHandleCreated Then
            Await LoadSelectableBatchesAsync()
        End If
    End Sub

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await RefreshDataAsync()
    End Sub

    Private Async Sub btnRecord_Click(sender As Object, e As EventArgs) Handles btnRecord.Click
        If _shrinkageService Is Nothing OrElse _role = UserRole.Owner OrElse cboProduct.SelectedValue Is Nothing Then Return
        Dim pid As Integer = CInt(cboProduct.SelectedValue)
        Dim qty As Integer = CInt(nudQtyLost.Value)
        Dim reason As String = If(TryCast(cboReason.SelectedItem, String), "Damage")
        Dim notes As String = txtNotes.Text.Trim()
        If String.IsNullOrWhiteSpace(notes) Then
            InventoryShellHelper.ShowWarning(Me, "Notes are required when recording shrinkage.")
            txtNotes.Focus()
            Return
        End If

        Dim selectedBatch = TryCast(cboBatch.SelectedItem, BatchChoiceItem)?.Batch
        Dim authorizedBy As String = String.Empty
        If _role = UserRole.InventoryClerk Then
            Using ovr As New ManagerOverrideDialog($"Authorize {reason} shrinkage of {qty} unit(s)", _authService)
                If ovr.ShowDialog(Me) <> DialogResult.OK Then
                    Return
                End If
                authorizedBy = ovr.AuthorizedBy
            End Using
        End If

        btnRecord.Enabled = False
        Dim conflictEx As ConcurrencyConflictException = Nothing
        Try
            Await _shrinkageService.RecordShrinkageAsync(New RecordShrinkageRequest() With {
                .ProductId = pid,
                .StockBatchId = If(selectedBatch IsNot Nothing, CType(selectedBatch.Id, Integer?), CType(Nothing, Integer?)),
                .ExpectedBatchRowVersion = If(selectedBatch IsNot Nothing, CType(selectedBatch.RowVersion, ULong?), CType(Nothing, ULong?)),
                .QuantityLost = qty,
                .Reason = reason,
                .Notes = notes,
                .AuthorizedBy = authorizedBy
            })
            txtNotes.Clear()
            Await RefreshDataAsync()
            RaiseEvent DataMutated(Me, EventArgs.Empty)
        Catch ex As ConcurrencyConflictException
            conflictEx = ex
        Catch ex As Exception
            InventoryShellHelper.ShowWarning(Me, ex.Message)
        Finally
            btnRecord.Enabled = True
        End Try

        If conflictEx IsNot Nothing AndAlso InventoryShellHelper.ShowConcurrencyConflict(Me, conflictEx.Message) Then
            Await RefreshDataAsync()
        End If
    End Sub

    Private Sub btnExportTools_Click(sender As Object, e As EventArgs) Handles btnExportTools.Click
        InventoryShellHelper.ShowToolsMenu(
            btnExportTools,
            {("Shrinkage / Disposal PDF...", _lastRecords IsNot Nothing AndAlso _lastRecords.Count > 0, AddressOf ExportDisposalPdf)})
    End Sub

    Private Sub ExportDisposalPdf()
        If _lastRecords Is Nothing OrElse _lastRecords.Count = 0 Then Return
        Try
            Dim pdf = InventoryPdfReportExporter.GenerateShrinkageDisposalPdf(_lastRecords, "Shrinkage & Expiry Disposal Log")
            Using dlg As New ReportPreviewDialog(pdf)
                dlg.ShowDialog(FindForm())
            End Using
        Catch ex As Exception
            InventoryShellHelper.ShowWarning(FindForm(), ex.Message)
        End Try
    End Sub
End Class
