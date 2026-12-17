Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.IO
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class DatabaseBackupControl
    Implements IAccountingModuleControl

    Private ReadOnly _backupService As DatabaseBackupService
    Private _backupCts As CancellationTokenSource

    Public Sub New(backupService As DatabaseBackupService)
        InitializeComponent()
        _backupService = backupService
        ApplyTheme()
        PopulateRunbookText()
        If UiPreviewContext.IsPreviewMode Then
            LoadPreviewSampleData()
        End If
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlCard.AccentColor = UiThemePalette.Primary
        pnlCard.CardPaddingLogical = 18

        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblSubtitle.Font = UiThemePalette.BodyFont
        lblSubtitle.ForeColor = UiThemePalette.Muted

        lblWarning.Font = UiThemePalette.CaptionFont
        lblWarning.BackColor = UiThemePalette.WarningBg
        lblWarning.ForeColor = UiThemePalette.WarningText

        lblStatus.Font = UiThemePalette.BodyFont
        lblStatus.ForeColor = UiThemePalette.Text

        tlpRunbookHeader.BackColor = UiThemePalette.Surface
        lblRunbookHeader.Font = UiThemePalette.HeaderFont
        lblRunbookHeader.ForeColor = UiThemePalette.Text

        txtRunbook.Font = UiThemePalette.CaptionFont
        txtRunbook.BackColor = UiThemePalette.Bg
        txtRunbook.ForeColor = UiThemePalette.Text

        VistaControlStyling.StylePrimaryButton(btnExportBackup, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCopyRunbook, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub PopulateRunbookText()
        txtRunbook.Text =
            "1. Import the .sql snapshot into a clean empty schema." & Environment.NewLine &
            "2. Existing DB accounts: powershell -ExecutionPolicy Bypass -File scripts/provision_db.ps1 -PostRestore -Database <db> -ViewsAndTriggersOnly" & Environment.NewLine &
            "3. Fresh server: powershell -ExecutionPolicy Bypass -File scripts/provision_db.ps1 -PostRestore -Database vista_central -CredentialMap @{ vista_pur='...'; vista_inv='...'; vista_pos='...'; vista_acc='...' }"
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
        Dim isSuperAdmin As Boolean =
            SessionContext.IsAuthenticated AndAlso
            SessionContext.CurrentRole = UserRole.SuperAdmin AndAlso
            SessionContext.HasPermission(PermissionCodes.SYS_USER_MANAGE)

        btnExportBackup.Visible = isSuperAdmin
        btnExportBackup.Enabled = isSuperAdmin
        btnCopyRunbook.Visible = isSuperAdmin
        btnCopyRunbook.Enabled = isSuperAdmin
        If Not isSuperAdmin Then
            lblStatus.Text = "Restricted: Only SuperAdmin may export database backups."
            lblStatus.ForeColor = UiThemePalette.DangerText
        End If
    End Sub

    Public Function ReloadAsync(ct As CancellationToken) As Task Implements IAccountingModuleControl.ReloadAsync
        Return Task.CompletedTask
    End Function

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
        If _backupCts IsNot Nothing Then
            Try
                _backupCts.Cancel()
            Catch
            End Try
            _backupCts.Dispose()
            _backupCts = Nothing
        End If
    End Sub

    Public Sub LoadPreviewSampleData()
        lblStatus.Text = "Last snapshot: vista_backup_20261214_100000.sql | Engine: MySqlConnector | 48 base tables | 142.8 KB | 2026-12-14 10:00 PHT"
        lblStatus.ForeColor = UiThemePalette.SuccessText
    End Sub

    Private Sub btnCopyRunbook_Click(sender As Object, e As EventArgs) Handles btnCopyRunbook.Click
        If String.IsNullOrWhiteSpace(txtRunbook.Text) Then Return
        Try
            Clipboard.SetText(txtRunbook.Text)
            lblStatus.Text = "Post-restore runbook copied to clipboard."
            lblStatus.ForeColor = UiThemePalette.SuccessText
        Catch ex As Exception
            lblStatus.Text = $"Unable to copy runbook: {ex.Message}"
            lblStatus.ForeColor = UiThemePalette.DangerText
        End Try
    End Sub

    Private Async Sub btnExportBackup_Click(sender As Object, e As EventArgs) Handles btnExportBackup.Click
        If _backupService Is Nothing Then Return

        Dim confirm As DialogResult = MessageBox.Show(
            FindForm(),
            "This backup includes user accounts, Argon2id password hashes, and BIR financial records. Continue to select a save location?",
            "Confirm Sensitive Database Backup",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning)
        If confirm <> DialogResult.Yes Then Return

        Dim manilaNow As DateTime = ManilaBusinessClock.ToManila(ManilaBusinessClock.UtcNow())
        Using sfd As New SaveFileDialog()
            sfd.Title = "Export VISTA SQL Backup"
            sfd.Filter = "SQL Backup Files (*.sql)|*.sql"
            sfd.DefaultExt = "sql"
            sfd.FileName = $"vista_backup_{manilaNow.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)}.sql"
            If sfd.ShowDialog(FindForm()) <> DialogResult.OK Then Return

            btnExportBackup.Enabled = False
            lblStatus.Text = "Exporting consistent SQL snapshot..."
            lblStatus.ForeColor = UiThemePalette.Muted

            CancelPendingRefresh()
            _backupCts = New CancellationTokenSource()
            Try
                Dim result As DatabaseBackupResult = Await _backupService.ExecuteBackupAsync(sfd.FileName, True, _backupCts.Token)
                Dim completedPht As String = ManilaBusinessClock.ToManila(result.CompletedAtUtc).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
                Dim sizeKb As Decimal = Math.Round(CDec(result.FileSizeBytes) / 1024D, 1, MidpointRounding.ToEven)
                lblStatus.Text =
                    $"Backup saved: {Path.GetFileName(result.OutputPath)} | Engine: {result.EngineUsed} | " &
                    $"{result.TableCount} base tables | {sizeKb.ToString("0.0", CultureInfo.InvariantCulture)} KB | {completedPht} PHT"
                lblStatus.ForeColor = UiThemePalette.SuccessText
            Catch ex As OperationCanceledException
                lblStatus.Text = "Backup cancelled."
                lblStatus.ForeColor = UiThemePalette.WarningText
            Catch ex As Exception
                lblStatus.Text = $"Backup failed: {ex.Message}"
                lblStatus.ForeColor = UiThemePalette.DangerText
            Finally
                btnExportBackup.Enabled = True
            End Try
        End Using
    End Sub
End Class
