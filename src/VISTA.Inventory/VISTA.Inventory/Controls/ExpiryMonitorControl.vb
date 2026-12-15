Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Exporting
Imports VISTA.Inventory.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class ExpiryMonitorControl
    Public Event DataMutated As EventHandler

    Private ReadOnly _expiryService As ExpiryTrackingService
    Private ReadOnly _authService As AuthenticationService
    Private ReadOnly _shrinkageService As ShrinkageService
    Private ReadOnly _role As UserRole
    Private _refreshCts As CancellationTokenSource

    Public Sub New(
        expiryService As ExpiryTrackingService,
        authService As AuthenticationService,
        role As UserRole,
        Optional shrinkageService As ShrinkageService = Nothing)

        InitializeComponent()
        _expiryService = expiryService
        _authService = authService
        _shrinkageService = shrinkageService
        _role = role

        ApplyTheme()
        ConfigureGrid()
        cboLookahead.Items.AddRange(New Object() {7, 14, 30, 60})
        cboLookahead.SelectedItem = 30

        If role = UserRole.Owner Then
            btnWriteOff.Visible = False
        End If
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        pnlToolbarCard.CardPaddingLogical = 10
        pnlGridCard.CardPaddingLogical = 10
        pnlToolbar.BackColor = UiThemePalette.Surface

        lblAtRiskKpi.Font = UiThemePalette.SectionHeaderFont
        lblAtRiskKpi.ForeColor = UiThemePalette.DangerText

        VistaControlStyling.StyleDangerButton(btnWriteOff, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnRefresh, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnExportTools, UiDensityProfile.ErpOperational)

        dgvExpiry.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvExpiry.Columns.Clear()
        dgvExpiry.AddNotSortableColumn("colBatch", "Batch #", VistaDpiHelper.ScalePx(78, Me), VistaColumnKind.CriticalData)

        Dim colProduct = dgvExpiry.AddNotSortableColumn("colProduct", "Product", 100, VistaColumnKind.EllipsizableText)
        colProduct.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProduct.MinimumWidth = VistaDpiHelper.ScalePx(100, Me)

        dgvExpiry.AddNotSortableColumn("colPoLot", "PO / Lot", VistaDpiHelper.ScalePx(155, Me), VistaColumnKind.EllipsizableText)

        Dim colQtyRem = dgvExpiry.AddNotSortableColumn("colQtyRem", "Qty Rem.", VistaDpiHelper.ScalePx(88, Me), VistaColumnKind.CriticalData)
        colQtyRem.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colQtyRem.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colUnitCost = dgvExpiry.AddNotSortableColumn("colUnitCost", "Unit Cost", VistaDpiHelper.ScalePx(96, Me), VistaColumnKind.CriticalData)
        colUnitCost.ApplyCurrencyColumn()

        Dim colAtRisk = dgvExpiry.AddNotSortableColumn("colAtRisk", "At-Risk", VistaDpiHelper.ScalePx(100, Me), VistaColumnKind.CriticalData)
        colAtRisk.ApplyCurrencyColumn()

        dgvExpiry.AddNotSortableColumn("colExpiryDate", "Expiry Date", VistaDpiHelper.ScalePx(108, Me), VistaColumnKind.CriticalData)

        Dim colDaysLeft = dgvExpiry.AddNotSortableColumn("colDaysLeft", "Days Left", VistaDpiHelper.ScalePx(84, Me), VistaColumnKind.CriticalData)
        colDaysLeft.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colDaysLeft.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        dgvExpiry.AddNotSortableColumn("colSeverity", "Severity", VistaDpiHelper.ScalePx(92, Me), VistaColumnKind.CriticalData)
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
        If _expiryService Is Nothing OrElse IsDisposed OrElse Disposing Then Return

        CancelPendingRefresh()
        Dim cts As New CancellationTokenSource()
        _refreshCts = cts

        Try
            Dim days As Integer = If(cboLookahead.SelectedItem IsNot Nothing, CInt(cboLookahead.SelectedItem), 30)
            Dim rows As IReadOnlyList(Of ExpiryMonitorBatchDto) = Await _expiryService.GetExpiryMonitorBatchesAsync(days, Nothing, cts.Token)
            If cts.IsCancellationRequested OrElse IsDisposed OrElse Disposing Then Return
            BindGrid(rows)
        Catch ex As OperationCanceledException
            ' Expected on tab switch, idle lock, or form close
        Catch ex As Exception
            If IsDisposed OrElse Disposing Then Return
            dgvExpiry.Rows.Clear()
            dgvExpiry.Visible = False
            lblAtRiskKpi.Text = "Total At-Risk Value: ₱0.00"
            stateOverlay.ShowError(
                "Unable to load expiry monitor",
                ex.Message,
                "Retry",
                Sub()
                    Dim t = RefreshDataAsync()
                End Sub)
        End Try
    End Function

    Private Sub BindGrid(rows As IReadOnlyList(Of ExpiryMonitorBatchDto))
        If IsDisposed OrElse Disposing Then Return

        Dim totalRisk As Decimal = 0D
        dgvExpiry.Rows.Clear()
        For Each r In rows
            totalRisk += r.AtRiskValue
            Dim severityText As String = If(r.ExpiryBucket = ExpiryBucket.Expired, "Expired", "Near Expiry")
            Dim poLotText As String = FormatPoLot(r.SourcePurchaseOrderId, r.SupplierLotNumber)
            Dim idx As Integer = dgvExpiry.Rows.Add(
                $"#{r.BatchId}",
                r.ProductName,
                poLotText,
                $"{r.QuantityRemaining} {r.Unit}",
                r.UnitCost,
                r.AtRiskValue,
                InventoryDateNormalization.ToManilaDate(r.ExpiryDate).ToString("yyyy-MM-dd"),
                r.DaysUntilExpiry,
                severityText)
            dgvExpiry.Rows(idx).Tag = r

            Dim tone As VistaStatusTone = If(r.ExpiryBucket = ExpiryBucket.Expired, VistaStatusTone.Danger, VistaStatusTone.Warning)
            dgvExpiry.Rows(idx).Cells("colSeverity").ApplyStatusCellStyle(tone)
        Next

        lblAtRiskKpi.Text = $"Total At-Risk Value: ₱{totalRisk:N2}"

        If rows.Count = 0 Then
            dgvExpiry.Visible = False
            stateOverlay.ShowEmpty(
                "No expiring or expired batches in this window",
                "Try expanding the lookahead window (days) to inspect batches expiring further out.",
                "Refresh",
                Sub()
                    Dim t = RefreshDataAsync()
                End Sub)
        Else
            dgvExpiry.Visible = True
            stateOverlay.HideOverlay()
        End If
    End Sub

    Public Sub LoadPreviewSampleData(role As UserRole)
        Dim today As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()
        BindGrid(New ExpiryMonitorBatchDto() {
            New ExpiryMonitorBatchDto() With {.BatchId = 14, .ProductId = 6, .ProductName = "Malathion 57 EC", .Unit = "bottle", .QuantityRemaining = 4, .UnitCost = 360D, .AtRiskValue = 1440D, .ExpiryDate = today.AddDays(-3), .DaysUntilExpiry = -3, .ExpiryBucket = ExpiryBucket.Expired, .SourcePurchaseOrderId = 2, .SupplierLotNumber = "LOT-M57-01"},
            New ExpiryMonitorBatchDto() With {.BatchId = 21, .ProductId = 11, .ProductName = "Hybrid Rice RC222", .Unit = "kg", .QuantityRemaining = 12, .UnitCost = 1400D, .AtRiskValue = 16800D, .ExpiryDate = today.AddDays(9), .DaysUntilExpiry = 9, .ExpiryBucket = ExpiryBucket.NearExpiry, .SourcePurchaseOrderId = 5, .SupplierLotNumber = "LOT-RC222-09"}
        })
    End Sub

    Private Shared Function FormatPoLot(poId As Integer?, lotNo As String) As String
        Dim hasPo As Boolean = poId.HasValue
        Dim hasLot As Boolean = Not String.IsNullOrWhiteSpace(lotNo)
        If hasPo AndAlso hasLot Then Return $"PO #{poId.Value} / {lotNo.Trim()}"
        If hasPo Then Return $"PO #{poId.Value}"
        If hasLot Then Return lotNo.Trim()
        Return "—"
    End Function

    Private Sub btnExportTools_Click(sender As Object, e As EventArgs) Handles btnExportTools.Click
        InventoryShellHelper.ShowToolsMenu(
            btnExportTools,
            {("Shrinkage / Disposal PDF...", _shrinkageService IsNot Nothing, AddressOf ExportDisposalCertificatePdfAsync)})
    End Sub

    Private Async Sub ExportDisposalCertificatePdfAsync()
        If _shrinkageService Is Nothing Then Return
        Try
            Dim records = Await _shrinkageService.GetShrinkageHistoryAsync(Nothing, 200)
            If records Is Nothing OrElse records.Count = 0 Then
                UiPreviewContext.ShowWarning(FindForm(), "No shrinkage or disposal records found to export.", "Disposal Certificate PDF")
                Return
            End If
            Dim pdf = InventoryPdfReportExporter.GenerateShrinkageDisposalPdf(records, "Shrinkage & Expiry Disposal Log")
            Using dlg As New ReportPreviewDialog(pdf)
                dlg.ShowDialog(FindForm())
            End Using
        Catch ex As Exception
            UiPreviewContext.ShowWarning(FindForm(), ex.Message, "Disposal Certificate PDF")
        End Try
    End Sub

#If DEBUG Then
    Friend Sub ApplyPreviewState(state As String)
        Select Case If(state, String.Empty).Trim().ToLowerInvariant()
            Case "empty"
                dgvExpiry.Rows.Clear()
                dgvExpiry.Visible = False
                lblAtRiskKpi.Text = "Total At-Risk Value: ₱0.00"
                stateOverlay.ShowEmpty(
                    "No expiring or expired batches in this window",
                    "Try expanding the lookahead window (days) to inspect batches expiring further out.",
                    "Refresh",
                    Sub()
                        Dim t = RefreshDataAsync()
                    End Sub)
            Case "error"
                dgvExpiry.Rows.Clear()
                dgvExpiry.Visible = False
                lblAtRiskKpi.Text = "Total At-Risk Value: ₱0.00"
                stateOverlay.ShowError(
                    "Unable to load expiry monitor",
                    "The inventory client could not reach the central database. Check your LAN connection and retry.",
                    "Retry",
                    Sub()
                        Dim t = RefreshDataAsync()
                    End Sub)
            Case Else
                dgvExpiry.Visible = True
                stateOverlay.HideOverlay()
        End Select
    End Sub
#End If

    Private Async Sub cboLookahead_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboLookahead.SelectedIndexChanged
        If _expiryService IsNot Nothing AndAlso IsHandleCreated AndAlso Visible Then
            Await RefreshDataAsync()
        End If
    End Sub

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await RefreshDataAsync()
    End Sub

    Private Async Sub btnWriteOff_Click(sender As Object, e As EventArgs) Handles btnWriteOff.Click
        If _expiryService Is Nothing OrElse _role = UserRole.Owner OrElse dgvExpiry.SelectedRows.Count = 0 Then Return
        Dim selected = TryCast(dgvExpiry.SelectedRows(0).Tag, ExpiryMonitorBatchDto)
        If selected Is Nothing Then Return

        If selected.ExpiryBucket <> ExpiryBucket.Expired Then
            InventoryShellHelper.ShowWarning(Me, "Only expired batches (prior to today's Manila business date) can be written off here.")
            Return
        End If

        If MessageBox.Show(Me, $"Write off expired batch #{selected.BatchId} of '{selected.ProductName}' ({selected.QuantityRemaining} {selected.Unit}, ₱{selected.AtRiskValue:N2})?", "Confirm Expired Write-Off", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then
            Return
        End If

        Dim authorizedBy As String = String.Empty
        If _role = UserRole.InventoryClerk Then
            Using ovr As New ManagerOverrideDialog($"Authorize expired batch #{selected.BatchId} write-off (₱{selected.AtRiskValue:N2})", _authService)
                If ovr.ShowDialog(Me) <> DialogResult.OK Then
                    Return
                End If
                authorizedBy = ovr.AuthorizedBy
            End Using
        End If

        btnWriteOff.Enabled = False
        Dim conflictEx As ConcurrencyConflictException = Nothing
        Try
            Await _expiryService.WriteOffExpiredBatchAsync(New WriteOffExpiredBatchRequest() With {
                .ProductId = selected.ProductId,
                .BatchId = selected.BatchId,
                .ExpectedBatchRowVersion = selected.RowVersion,
                .Notes = $"Expired batch #{selected.BatchId} write-off",
                .AuthorizedBy = authorizedBy
            })
            Await RefreshDataAsync()
            RaiseEvent DataMutated(Me, EventArgs.Empty)
        Catch ex As ConcurrencyConflictException
            conflictEx = ex
        Catch ex As Exception
            InventoryShellHelper.ShowWarning(Me, ex.Message)
        Finally
            btnWriteOff.Enabled = True
        End Try

        If conflictEx IsNot Nothing AndAlso InventoryShellHelper.ShowConcurrencyConflict(Me, conflictEx.Message) Then
            Await RefreshDataAsync()
        End If
    End Sub
End Class
