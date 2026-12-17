Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class LoginForm
    Private ReadOnly _authService As AuthenticationService
    Private ReadOnly _allowedRoles As UserRole()
    Private _pendingRotationUsername As String = String.Empty
    Private _pendingCurrentPassword As String = String.Empty
    Private _isRotationMode As Boolean = False

    Public Sub New(appTitle As String, Optional authService As AuthenticationService = Nothing, Optional allowedRoles As UserRole() = Nothing)
        InitializeComponent()
        _authService = authService
        _allowedRoles = allowedRoles
        lblAppTitle.Text = If(String.IsNullOrWhiteSpace(appTitle), "VISTA Point of Sale", appTitle)
        ApplyTheme()
        FitDialogHeight(recenter:=False)
    End Sub

    Friend Shared Function EnforcePosRoleGate() As Boolean
        If Not SessionContext.IsAuthenticated Then
            SessionContext.ClearSession()
            Return False
        End If

        Select Case SessionContext.CurrentRole
            Case UserRole.Manager, UserRole.Owner, UserRole.SuperAdmin, UserRole.Cashier
                Return True
            Case Else
                SessionContext.ClearSession()
                Return False
        End Select
    End Function

#If DEBUG Then
    Friend Sub ApplyPreviewState(state As String)
        Select Case If(state, String.Empty).Trim().ToLowerInvariant()
            Case "rotation"
                txtUsername.Text = "cashier"
                txtPassword.Text = "••••••••"
                txtUsername.Enabled = False
                txtPassword.Enabled = False
                pnlRotation.Visible = True
                _isRotationMode = True
                lblError.Visible = False
                btnSignIn.Text = "Update Password & Sign In"
                lblSubtitle.Text = "First-login password rotation required (>= 8 chars)."
            Case "error"
                txtUsername.Text = "cashier"
                txtPassword.Text = "••••"
                txtUsername.Enabled = True
                txtPassword.Enabled = True
                pnlRotation.Visible = False
                _isRotationMode = False
                btnSignIn.Text = "Sign In"
                lblSubtitle.Text = "Sign in with your assigned VISTA credentials."
                ShowError("Invalid username or password. 4 attempt(s) remaining before lockout.")
            Case Else
                txtUsername.Text = "cashier"
                txtPassword.Text = String.Empty
                txtUsername.Enabled = True
                txtPassword.Enabled = True
                pnlRotation.Visible = False
                _isRotationMode = False
                lblError.Visible = False
                btnSignIn.Text = "Sign In"
                lblSubtitle.Text = "Sign in with your assigned VISTA credentials."
        End Select
        ResetPasswordReveal()
        FitDialogHeight(recenter:=False)
    End Sub
#End If

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlCard.AccentColor = UiThemePalette.Primary
        pnlCard.CardPaddingLogical = 20
        tlpCard.BackColor = UiThemePalette.Surface
        pnlRotation.BackColor = UiThemePalette.Surface
        tlpButtons.BackColor = UiThemePalette.Surface

        lblAppTitle.Font = UiThemePalette.TitleFont
        lblAppTitle.ForeColor = UiThemePalette.Primary
        lblSubtitle.Font = UiThemePalette.BodyFont
        lblSubtitle.ForeColor = UiThemePalette.Muted
        lblUsername.Font = UiThemePalette.HeaderFont
        lblUsername.ForeColor = UiThemePalette.Text
        lblPassword.Font = UiThemePalette.HeaderFont
        lblPassword.ForeColor = UiThemePalette.Text
        lblNewPassword.Font = UiThemePalette.HeaderFont
        lblNewPassword.ForeColor = UiThemePalette.Text
        lblConfirmPassword.Font = UiThemePalette.HeaderFont
        lblConfirmPassword.ForeColor = UiThemePalette.Text
        lblError.Font = UiThemePalette.BodyFont
        lblError.ForeColor = UiThemePalette.DangerText
        chkShowPassword.Font = UiThemePalette.BodyFont
        chkShowPassword.ForeColor = UiThemePalette.Muted

        VistaControlStyling.StylePrimaryButton(btnSignIn, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Async Sub btnSignIn_Click(sender As Object, e As EventArgs) Handles btnSignIn.Click
        If lblError.Visible Then
            lblError.Visible = False
            FitDialogHeight(recenter:=True)
        End If
        If _authService Is Nothing Then
            DialogResult = DialogResult.Cancel
            Close()
            Return
        End If

        btnSignIn.Enabled = False
        Try
            If _isRotationMode Then
                If Not String.Equals(txtNewPassword.Text, txtConfirmPassword.Text, StringComparison.Ordinal) Then
                    ShowError("New password and confirmation do not match.")
                    Return
                End If

                Dim rotResult As AuthResult = Await _authService.ChangePasswordAsync(_pendingRotationUsername, _pendingCurrentPassword, txtNewPassword.Text, sourceApp:="VISTA.PointOfSale")
                If Not rotResult.Succeeded Then
                    ShowError(rotResult.ErrorMessage)
                    Return
                End If

                If Not EnforcePosRoleGate() Then
                    ShowError("This role is not permitted in VISTA.PointOfSale.")
                    Return
                End If

                DialogResult = DialogResult.OK
                Close()
                Return
            End If

            Dim result As AuthResult = Await _authService.AuthenticateAsync(txtUsername.Text, txtPassword.Text, _allowedRoles, sourceApp:="VISTA.PointOfSale")
            If Not result.Succeeded Then
                ShowError(result.ErrorMessage)
                Return
            End If

            If Not EnforcePosRoleGate() Then
                ShowError($"Role '{result.Role}' is not permitted to sign into VISTA.PointOfSale.")
                Return
            End If

            If result.RequiresPasswordChange Then
                _pendingRotationUsername = result.Username
                _pendingCurrentPassword = txtPassword.Text
                pnlRotation.Visible = True
                _isRotationMode = True
                txtUsername.Enabled = False
                txtPassword.Enabled = False
                btnSignIn.Text = "Update Password & Sign In"
                lblSubtitle.Text = "First-login password rotation required (>= 8 chars)."
                ResetPasswordReveal()
                FitDialogHeight(recenter:=True)
                txtNewPassword.Focus()
                Return
            End If

            DialogResult = DialogResult.OK
            Close()
        Finally
            btnSignIn.Enabled = True
        End Try
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        SessionContext.ClearSession()
        DialogResult = DialogResult.Cancel
        Close()
    End Sub

    Protected Overrides Sub OnDeactivate(e As EventArgs)
        MyBase.OnDeactivate(e)
        ResetPasswordReveal()
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        ResetPasswordReveal()
        If DialogResult <> DialogResult.OK Then
            SessionContext.ClearSession()
        End If
        MyBase.OnFormClosed(e)
    End Sub

    Private Sub chkShowPassword_CheckedChanged(sender As Object, e As EventArgs) Handles chkShowPassword.CheckedChanged
        ApplyPasswordMasking()
    End Sub

    Private Sub ApplyPasswordMasking()
        Dim show As Boolean = chkShowPassword.Checked
        If _isRotationMode Then
            chkShowPassword.Text = "Show passwords"
            txtPassword.PasswordChar = "*"c
            txtNewPassword.PasswordChar = If(show, ControlChars.NullChar, "*"c)
            txtConfirmPassword.PasswordChar = If(show, ControlChars.NullChar, "*"c)
        Else
            chkShowPassword.Text = "Show password"
            txtPassword.PasswordChar = If(show, ControlChars.NullChar, "*"c)
            txtNewPassword.PasswordChar = "*"c
            txtConfirmPassword.PasswordChar = "*"c
        End If
    End Sub

    Private Sub ResetPasswordReveal()
        If chkShowPassword.Checked Then
            chkShowPassword.Checked = False
        Else
            ApplyPasswordMasking()
        End If
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        FitDialogHeight(recenter:=False)
    End Sub

    Protected Overrides Sub OnDpiChanged(e As DpiChangedEventArgs)
        MyBase.OnDpiChanged(e)
        FitDialogHeight(recenter:=False)
    End Sub

    Private Sub FitDialogHeight(Optional recenter As Boolean = False)
        Dim innerW As Integer = Math.Max(1, Me.ClientSize.Width - Me.Padding.Horizontal - pnlCard.Padding.Horizontal)
        lblError.MaximumSize = New Size(innerW, 0)
        lblSubtitle.MaximumSize = New Size(innerW, 0)
        tlpCard.PerformLayout()
        Dim contentH As Integer = tlpCard.GetPreferredSize(New Size(innerW, 0)).Height
        Dim targetH As Integer = Me.Padding.Vertical + pnlCard.Padding.Vertical + contentH
        If Me.ClientSize.Height <> targetH Then
            Me.ClientSize = New Size(Me.ClientSize.Width, targetH)
        End If
        If recenter AndAlso Me.Visible AndAlso Me.IsHandleCreated AndAlso Not UiPreviewContext.IsPreviewMode AndAlso Me.StartPosition <> FormStartPosition.Manual Then
            If Me.Owner IsNot Nothing Then
                Me.CenterToParent()
            Else
                Me.CenterToScreen()
            End If
        End If
    End Sub

    Private Sub ShowError(message As String)
        ResetPasswordReveal()
        lblError.Text = message
        lblError.Visible = True
        FitDialogHeight(recenter:=True)
    End Sub
End Class
