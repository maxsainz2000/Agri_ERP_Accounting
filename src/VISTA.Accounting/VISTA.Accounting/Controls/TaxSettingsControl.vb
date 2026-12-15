Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class TaxSettingsControl
    Implements IAccountingModuleControl

    Public Event DataMutated As EventHandler

    Private ReadOnly _vatSettingsService As AccountingVatSettingsService
    Private _loadCts As CancellationTokenSource
    Private _currentConfig As VatConfigurationSnapshot

    Public Sub New(vatSettingsService As AccountingVatSettingsService)
        InitializeComponent()
        _vatSettingsService = vatSettingsService
        ApplyTheme()
        If UiPreviewContext.IsPreviewMode Then
            LoadPreviewSampleData()
        End If
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
        Dim canEdit As Boolean =
            SessionContext.IsAuthenticated AndAlso
            SessionContext.CurrentRole <> UserRole.Owner AndAlso
            SessionContext.HasPermission(PermissionCodes.POS_VAT_CONFIG) AndAlso
            (SessionContext.CurrentRole = UserRole.Accountant OrElse
             SessionContext.CurrentRole = UserRole.Manager OrElse
             SessionContext.CurrentRole = UserRole.SuperAdmin)

        btnSave.Visible = canEdit
        btnSave.Enabled = canEdit
        chkIsVatRegistered.Enabled = canEdit
        txtTin.ReadOnly = Not canEdit
        nudVatRate.Enabled = canEdit
        nudPctRate.Enabled = canEdit
        txtBusinessName.ReadOnly = Not canEdit
        txtBusinessAddress.ReadOnly = Not canEdit
    End Sub

    Public Async Function ReloadAsync(ct As CancellationToken) As Task Implements IAccountingModuleControl.ReloadAsync
        If _vatSettingsService Is Nothing Then Return
        CancelPendingRefresh()
        _loadCts = CancellationTokenSource.CreateLinkedTokenSource(ct)
        Dim token As CancellationToken = _loadCts.Token

        Try
            _currentConfig = Await _vatSettingsService.GetCurrentAsync(token)
            If IsDisposed OrElse token.IsCancellationRequested Then Return
            BindConfig(_currentConfig)
        Catch ex As OperationCanceledException
        Catch ex As ObjectDisposedException
        Catch ex As Exception
            If Not IsDisposed Then
                ShowStatus(ex.Message, True)
            End If
        End Try
    End Function

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
        If _loadCts IsNot Nothing Then
            Try
                _loadCts.Cancel()
            Catch
            End Try
            _loadCts.Dispose()
            _loadCts = Nothing
        End If
    End Sub

    Public Sub LoadPreviewSampleData()
        _currentConfig = New VatConfigurationSnapshot() With {
            .Id = 1,
            .IsVatRegistered = True,
            .VatRate = 0.12D,
            .NonVatPercentageTaxRate = 0.03D,
            .EffectiveFrom = ManilaBusinessClock.UtcNow().AddDays(-10),
            .BusinessTIN = "123-456-789-000",
            .BusinessName = "Villon Farm Supply",
            .BusinessAddress = "National Highway, Bukidnon",
            .RowVersion = 1UL
        }
        BindConfig(_currentConfig)
    End Sub

    Private Sub BindConfig(cfg As VatConfigurationSnapshot)
        If cfg Is Nothing Then Return
        chkIsVatRegistered.Checked = cfg.IsVatRegistered
        txtTin.Text = If(cfg.BusinessTIN, String.Empty)
        nudVatRate.Value = Math.Min(nudVatRate.Maximum, Math.Max(nudVatRate.Minimum, cfg.VatRate))
        nudPctRate.Value = Math.Min(nudPctRate.Maximum, Math.Max(nudPctRate.Minimum, cfg.NonVatPercentageTaxRate))
        txtBusinessName.Text = cfg.BusinessName
        txtBusinessAddress.Text = If(cfg.BusinessAddress, String.Empty)
        lblEffectiveVal.Text = ManilaBusinessClock.ToManila(cfg.EffectiveFrom).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) & " PHT"
        UpdateTinIndicator()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlCard.AccentColor = UiThemePalette.Primary
        pnlCard.CardPaddingLogical = 18
        tlpForm.BackColor = UiThemePalette.Surface

        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblTinGuide.Font = UiThemePalette.CaptionFont
        lblTinGuide.ForeColor = UiThemePalette.Muted
        lblEffectiveVal.Font = UiThemePalette.BodyFont
        lblEffectiveVal.ForeColor = UiThemePalette.Text
        lblStatus.Font = UiThemePalette.CaptionFont

        VistaControlStyling.StylePrimaryButton(btnSave, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub UpdateTinIndicator()
        Dim raw As String = txtTin.Text.Trim()
        If String.IsNullOrEmpty(raw) Then
            lblTinGuide.Text = If(chkIsVatRegistered.Checked, "Required for VAT-registered: XXX-XXX-XXX-000 or XXX-XXX-XXX-00000", "Optional when Non-VAT; leave blank to omit TIN on receipts.")
            lblTinGuide.ForeColor = If(chkIsVatRegistered.Checked, UiThemePalette.DangerText, UiThemePalette.Muted)
        ElseIf AccountingVatSettingsService.IsValidBirTinFormat(raw) Then
            lblTinGuide.Text = "Valid BIR TIN format."
            lblTinGuide.ForeColor = UiThemePalette.SuccessText
        Else
            lblTinGuide.Text = "Invalid BIR TIN format (expected XXX-XXX-XXX, -000, or -00000)."
            lblTinGuide.ForeColor = UiThemePalette.DangerText
        End If
    End Sub

    Private Sub txtTin_TextChanged(sender As Object, e As EventArgs) Handles txtTin.TextChanged
        UpdateTinIndicator()
    End Sub

    Private Sub chkIsVatRegistered_CheckedChanged(sender As Object, e As EventArgs) Handles chkIsVatRegistered.CheckedChanged
        UpdateTinIndicator()
    End Sub

    Private Async Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        If _vatSettingsService Is Nothing OrElse _currentConfig Is Nothing Then Return
        btnSave.Enabled = False
        Dim shouldRefreshConflict As Boolean = False
        Try
            Dim req As New UpdateAccountingVatSettingsRequest() With {
                .ExpectedRowVersion = _currentConfig.RowVersion,
                .IsVatRegistered = chkIsVatRegistered.Checked,
                .BusinessTIN = txtTin.Text,
                .VatRate = nudVatRate.Value,
                .NonVatPercentageTaxRate = nudPctRate.Value,
                .BusinessName = txtBusinessName.Text,
                .BusinessAddress = txtBusinessAddress.Text
            }
            _currentConfig = Await _vatSettingsService.UpdateAsync(req)
            BindConfig(_currentConfig)
            ShowStatus("Tax settings saved.", False)
            RaiseEvent DataMutated(Me, EventArgs.Empty)
        Catch ex As ConcurrencyConflictException
            Using dlg As New ConcurrencyConflictForm(ex.Message)
                shouldRefreshConflict = (dlg.ShowDialog(FindForm()) = DialogResult.Retry)
            End Using
        Catch ex As Exception
            ShowStatus(ex.Message, True)
        Finally
            btnSave.Enabled = True
        End Try

        If shouldRefreshConflict Then
            Await ReloadAsync(CancellationToken.None)
        End If
    End Sub

    Private Sub ShowStatus(msg As String, isError As Boolean)
        lblStatus.Text = msg
        lblStatus.ForeColor = If(isError, UiThemePalette.DangerText, UiThemePalette.SuccessText)
        lblStatus.Visible = True
    End Sub
End Class
