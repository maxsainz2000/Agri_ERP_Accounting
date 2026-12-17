Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.IO
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Exporting
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class TamperAuditControl
    Implements IAccountingModuleControl

    Private ReadOnly _auditService As ReceiptChainAuditService
    Private ReadOnly _vatService As VatReportingService
    Private _loadCts As CancellationTokenSource
    Private _lastRun As ChainAuditRunResult
    Private _currentLogs As IReadOnlyList(Of TamperAuditLogEntry) = Array.Empty(Of TamperAuditLogEntry)()

    Public Sub New(auditService As ReceiptChainAuditService, vatService As VatReportingService)
        InitializeComponent()
        _auditService = auditService
        _vatService = vatService
        PopulateFiscalYears()
        ApplyTheme()
        ConfigureGrid()
        ApplyRoleAccess()
    End Sub

    Private Sub PopulateFiscalYears()
        cmbFiscalYear.Items.Clear()
        cmbFiscalYear.Items.Add("All Years")
        Dim curYear As Integer = Math.Max(2024, ManilaBusinessClock.TodayManila().Year)
        For yr As Integer = curYear To 2024 Step -1
            cmbFiscalYear.Items.Add(yr.ToString(CultureInfo.InvariantCulture))
        Next
        cmbFiscalYear.SelectedIndex = 0
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        lblTitle.Font = UiThemePalette.TitleFont
        lblTitle.ForeColor = UiThemePalette.Text
        pnlToolbar.CardPaddingLogical = 8
        pnlToolbar.BackColor = UiThemePalette.Surface
        tlpToolbar.BackColor = UiThemePalette.Surface
        flpLeft.BackColor = UiThemePalette.Surface
        flpRight.BackColor = UiThemePalette.Surface
        lblYear.Font = UiThemePalette.BodyFont
        lblYear.ForeColor = UiThemePalette.Muted

        pnlStatusStrip.CardPaddingLogical = 10
        pnlStatusStrip.AccentColor = UiThemePalette.Primary
        lblStatus.Font = UiThemePalette.BodyFont
        lblStatus.ForeColor = UiThemePalette.Text
        pnlGridCard.CardPaddingLogical = 1

        VistaControlStyling.StylePrimaryButton(btnVerifyChain, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnViewDetails, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnExportCsv, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnExportPdf, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvAudit.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvAudit.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvAudit.Columns.Clear()

        Dim colDetected = dgvAudit.AddNotSortableColumn("colDetected", "Detected (PHT)", 142, VistaColumnKind.CriticalData)
        colDetected.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colDetected.Width = VistaDpiHelper.ScalePx(142, Me)

        Dim colReceipt = dgvAudit.AddNotSortableColumn("colReceipt", "Receipt #", 122, VistaColumnKind.CriticalData)
        colReceipt.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colReceipt.Width = VistaDpiHelper.ScalePx(122, Me)

        Dim colKind = dgvAudit.AddNotSortableColumn("colKind", "Tamper Kind", 170, VistaColumnKind.CriticalData)
        colKind.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colKind.Width = VistaDpiHelper.ScalePx(170, Me)

        Dim colService = dgvAudit.AddNotSortableColumn("colService", "Check Source", 100, VistaColumnKind.EllipsizableText)
        colService.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colService.MinimumWidth = VistaDpiHelper.ScalePx(160, Me)

        Dim colApp = dgvAudit.AddNotSortableColumn("colApp", "Source App", 136, VistaColumnKind.CriticalData)
        colApp.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colApp.Width = VistaDpiHelper.ScalePx(136, Me)

        Dim colUser = dgvAudit.AddNotSortableColumn("colUser", "User", 104, VistaColumnKind.CriticalData)
        colUser.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colUser.Width = VistaDpiHelper.ScalePx(104, Me)

        Dim colMachine = dgvAudit.AddNotSortableColumn("colMachine", "Machine", 112, VistaColumnKind.CriticalData)
        colMachine.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colMachine.Width = VistaDpiHelper.ScalePx(112, Me)
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
        Dim isOwner As Boolean = SessionContext.IsAuthenticated AndAlso SessionContext.CurrentRole = UserRole.Owner
        btnVerifyChain.Visible = Not isOwner
        btnVerifyChain.Enabled = Not isOwner
    End Sub

    Public Async Function ReloadAsync(ct As CancellationToken) As Task Implements IAccountingModuleControl.ReloadAsync
        If _auditService Is Nothing Then Return
        CancelPendingRefresh()
        _loadCts = CancellationTokenSource.CreateLinkedTokenSource(ct)
        Dim token As CancellationToken = _loadCts.Token

        Try
            Dim logs = Await _auditService.GetTamperAuditLogsAsync(limit:=500, ct:=token)
            If IsDisposed OrElse token.IsCancellationRequested Then Return
            _currentLogs = logs
            BindLogs(logs)
        Catch ex As OperationCanceledException
        Catch ex As ObjectDisposedException
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(Me, ex.Message, "Tamper Audit")
        End Try
    End Function

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
        If _loadCts IsNot Nothing Then
            _loadCts.Cancel()
            _loadCts.Dispose()
            _loadCts = Nothing
        End If
    End Sub

    Private Sub BindLogs(logs As IReadOnlyList(Of TamperAuditLogEntry))
        dgvAudit.Rows.Clear()
        For Each entry As TamperAuditLogEntry In logs
            Dim rowIdx As Integer = dgvAudit.Rows.Add(
                AccountingDateNormalization.ToManilaDateTime(entry.DetectedAt).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                entry.ReceiptNumber,
                FormatTamperKindDisplay(entry.TamperKind),
                entry.DetectedByService,
                entry.SourceApp,
                entry.OperatingUser,
                entry.MachineName)
            dgvAudit.Rows(rowIdx).Tag = entry
            dgvAudit.Rows(rowIdx).Cells("colKind").ApplyStatusCellStyle(VistaStatusTone.Danger)
        Next

        If _lastRun Is Nothing Then
            pnlStatusStrip.AccentColor = If(logs.Count > 0, UiThemePalette.Danger, UiThemePalette.Primary)
            Dim suffix As String = $"(Showing {logs.Count} logged incident(s))"
            lblStatus.Text = If(btnVerifyChain.Visible,
                $"No scan run this session — click Verify Chain & Log Tamper to check. {suffix}",
                $"No scan run this session. {suffix}")
        Else
            Dim breaks As Integer = _lastRun.ChainBreakCount + _lastRun.MissingIntegrityCount
            Dim mismatches As Integer = _lastRun.HashMismatchCount + _lastRun.PayloadMismatchCount
            pnlStatusStrip.AccentColor = If(breaks + mismatches > 0, UiThemePalette.Danger, UiThemePalette.Success)
            lblStatus.Text = $"Scope: {_lastRun.ScopeLabel}  |  Scanned: {_lastRun.TotalReceiptsScanned}  |  Valid: {_lastRun.ValidCount}  |  Breaks: {breaks}  |  Mismatches: {mismatches}  |  Newly Logged: {_lastRun.IncidentsLoggedCount}"
        End If
    End Sub

    Private Shared Function FormatTamperKindDisplay(rawKind As String) As String
        Select Case rawKind
            Case "MissingIntegrityRecord"
                Return "Missing Integrity Record"
            Case "ChainBreak"
                Return "Chain Break"
            Case "HashMismatch"
                Return "Hash Mismatch"
            Case "PayloadMismatch"
                Return "Payload Mismatch"
            Case Else
                Return rawKind
        End Select
    End Function

    Private Async Sub btnVerifyChain_Click(sender As Object, e As EventArgs) Handles btnVerifyChain.Click
        If _auditService Is Nothing Then Return
        Dim fiscalYear As Integer? = Nothing
        If cmbFiscalYear.SelectedIndex > 0 Then
            Dim parsed As Integer
            If Integer.TryParse(Convert.ToString(cmbFiscalYear.SelectedItem), parsed) Then
                fiscalYear = parsed
            End If
        End If

        btnVerifyChain.Enabled = False
        Try
            _lastRun = Await _auditService.VerifyChainAndPersistTamperAsync(fiscalYear)
            Await ReloadAsync(CancellationToken.None)
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "Verify Receipt Chain")
        Finally
            ApplyRoleAccess()
        End Try
    End Sub

    Private Sub btnViewDetails_Click(sender As Object, e As EventArgs) Handles btnViewDetails.Click
        If dgvAudit.SelectedRows.Count = 0 Then Return
        Dim entry As TamperAuditLogEntry = TryCast(dgvAudit.SelectedRows(0).Tag, TamperAuditLogEntry)
        If entry Is Nothing Then Return
        Using dlg As New TamperDetailDialog(entry)
            dlg.ShowDialog(FindForm())
        End Using
    End Sub

    Private Async Sub btnExportCsv_Click(sender As Object, e As EventArgs) Handles btnExportCsv.Click
        If _auditService Is Nothing OrElse _vatService Is Nothing Then Return
        Try
            Dim allLogs = Await _auditService.GetTamperAuditLogsAsync(limit:=Nothing)
            Dim seller = Await _vatService.GetVatConfigurationAsync()
            Dim csvBytes = CsvReportExporter.ExportTamperAuditCsv(_lastRun, allLogs, seller)
            Using sfd As New SaveFileDialog()
                sfd.Filter = "CSV Files (*.csv)|*.csv"
                sfd.FileName = CsvReportExporter.SanitizeFileName($"TamperAudit_{If(_lastRun?.ScopeLabel, "All")}.csv")
                If sfd.ShowDialog(FindForm()) = DialogResult.OK Then
                    File.WriteAllBytes(sfd.FileName, csvBytes)
                    MessageBox.Show(FindForm(), $"Exported CSV to {sfd.FileName}.", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End Using
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "Export CSV")
        End Try
    End Sub

    Private Async Sub btnExportPdf_Click(sender As Object, e As EventArgs) Handles btnExportPdf.Click
        If _auditService Is Nothing OrElse _vatService Is Nothing Then Return
        Try
            Dim pdfLogs = Await _auditService.GetTamperAuditLogsAsync(limit:=501)
            Dim seller = Await _vatService.GetVatConfigurationAsync()
            Dim pdfRes = QuestPdfReportExporter.GenerateTamperAuditPdf(_lastRun, pdfLogs, seller)
            Using dlg As New ReportPreviewDialog(pdfRes)
                dlg.ShowDialog(FindForm())
            End Using
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "Export PDF")
        End Try
    End Sub
End Class
