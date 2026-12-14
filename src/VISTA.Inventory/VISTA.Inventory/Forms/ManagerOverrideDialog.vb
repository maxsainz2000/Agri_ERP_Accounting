Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class ManagerOverrideDialog
    Private ReadOnly _authService As AuthenticationService
    Private _overrideResult As OverrideAuthResult

    Public ReadOnly Property OverrideResult As OverrideAuthResult
        Get
            Return _overrideResult
        End Get
    End Property

    Public ReadOnly Property AuthorizedBy As String
        Get
            Return If(_overrideResult IsNot Nothing AndAlso _overrideResult.Authorized, _overrideResult.ManagerUsername, String.Empty)
        End Get
    End Property

    Public Sub New(reasonSummary As String, Optional authService As AuthenticationService = Nothing)
        InitializeComponent()
        _authService = authService
        BackColor = UiThemePalette.Surface
        tlpRoot.BackColor = UiThemePalette.Surface
        flpButtons.BackColor = UiThemePalette.Surface
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblReason.Font = UiThemePalette.BodyFont
        lblReason.ForeColor = UiThemePalette.Muted
        If Not String.IsNullOrWhiteSpace(reasonSummary) Then
            lblReason.Text = reasonSummary
        End If
        lblError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StylePrimaryButton(btnAuthorize, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Async Sub btnAuthorize_Click(sender As Object, e As EventArgs) Handles btnAuthorize.Click
        lblError.Visible = False
        If _authService Is Nothing Then
            DialogResult = DialogResult.Cancel
            Close()
            Return
        End If

        btnAuthorize.Enabled = False
        Try
            Dim res As OverrideAuthResult = Await _authService.VerifyManagerOverrideAsync(txtUsername.Text, txtPassword.Text, sourceApp:="VISTA.Inventory")
            If Not res.Authorized Then
                lblError.Text = res.ErrorMessage
                lblError.Visible = True
                Return
            End If

            _overrideResult = res
            DialogResult = DialogResult.OK
            Close()
        Finally
            btnAuthorize.Enabled = True
        End Try
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub
End Class
