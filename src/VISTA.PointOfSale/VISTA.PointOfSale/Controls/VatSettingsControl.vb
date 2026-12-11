Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Globalization
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.UI

Public Class VatSettingsControl
    Private ReadOnly _vatService As VatSettingsService
    Private _refreshCts As CancellationTokenSource
    Private _currentConfig As VatConfiguration

    Public Sub New(vatService As VatSettingsService)
        InitializeComponent()
        _vatService = vatService
        ApplyTheme()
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
        If _vatService Is Nothing Then Return
        CancelPendingRefresh()
        _refreshCts = New CancellationTokenSource()
        Dim ct As CancellationToken = _refreshCts.Token

        Try
            _currentConfig = Await _vatService.GetCurrentAsync(ct)
            BindConfig(_currentConfig)
        Catch ex As OperationCanceledException
        Catch ex As Exception
            ShowStatus(ex.Message, True)
        End Try
    End Function

    Public Sub LoadPreviewSampleData()
        _currentConfig = New VatConfiguration() With {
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

    Private Sub BindConfig(cfg As VatConfiguration)
        If cfg Is Nothing Then Return
        chkIsVatRegistered.Checked = cfg.IsVatRegistered
        txtTin.Text = If(cfg.BusinessTIN, String.Empty)
        nudVatRate.Value = Math.Min(nudVatRate.Maximum, Math.Max(nudVatRate.Minimum, cfg.VatRate))
        nudPctRate.Value = Math.Min(nudPctRate.Maximum, Math.Max(nudPctRate.Minimum, cfg.NonVatPercentageTaxRate))
        txtBusinessName.Text = cfg.BusinessName
        txtBusinessAddress.Text = If(cfg.BusinessAddress, String.Empty)
        lblEffectiveVal.Text = PosDateNormalization.ToManilaDateTime(cfg.EffectiveFrom).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) & " PHT"
        UpdateTinIndicator()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlCard.AccentColor = UiThemePalette.Primary
        pnlCard.CardPaddingLogical = 20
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
        ElseIf VatSettingsService.IsValidBirTinFormat(raw) Then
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
        If _vatService Is Nothing OrElse _currentConfig Is Nothing Then Return
        btnSave.Enabled = False
        Dim shouldRefreshConflict As Boolean = False
        Try
            Dim req As New UpdateVatSettingsRequest() With {
                .ExpectedRowVersion = _currentConfig.RowVersion,
                .IsVatRegistered = chkIsVatRegistered.Checked,
                .BusinessTIN = txtTin.Text,
                .VatRate = nudVatRate.Value,
                .NonVatPercentageTaxRate = nudPctRate.Value,
                .BusinessName = txtBusinessName.Text,
                .BusinessAddress = txtBusinessAddress.Text
            }
            _currentConfig = Await _vatService.UpdateAsync(req)
            BindConfig(_currentConfig)
            ShowStatus("VAT settings saved.", False)
        Catch ex As ConcurrencyConflictException
            shouldRefreshConflict = PosShellHelper.ShowConcurrencyConflict(Me, ex.Message)
        Catch ex As Exception
            ShowStatus(ex.Message, True)
        Finally
            btnSave.Enabled = True
        End Try

        If shouldRefreshConflict Then
            Await RefreshDataAsync()
        End If
    End Sub

    Private Sub ShowStatus(msg As String, isError As Boolean)
        lblStatus.Text = msg
        lblStatus.ForeColor = If(isError, UiThemePalette.DangerText, UiThemePalette.SuccessText)
        lblStatus.Visible = True
    End Sub
End Class
