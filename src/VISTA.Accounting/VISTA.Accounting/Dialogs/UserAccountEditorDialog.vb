Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.UI

Public Class UserAccountEditorDialog
    Private ReadOnly _userAdmin As UserAdministrationService
    Private ReadOnly _existing As UserAccountSummaryDto

    Public Sub New(userAdmin As UserAdministrationService, Optional existing As UserAccountSummaryDto = Nothing)
        InitializeComponent()
        _userAdmin = userAdmin
        _existing = existing
        ApplyTheme()
        PopulateRoles()

        If _existing IsNot Nothing Then
            lblTitle.Text = $"Edit User: {_existing.Username}"
            txtUsername.Text = _existing.Username
            txtUsername.Enabled = False
            cmbRole.SelectedItem = _existing.Role
            chkActive.Checked = _existing.IsActive
            lblPassword.Text = "New Password (optional):"
            chkForceChange.Checked = False
        Else
            lblTitle.Text = "Create User Account"
            cmbRole.SelectedItem = UserRole.Accountant
            chkActive.Checked = True
            chkForceChange.Checked = True
        End If
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        lblTitle.Font = UiThemePalette.TitleFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblUsername.Font = UiThemePalette.BodyFont
        lblUsername.ForeColor = UiThemePalette.Text
        lblRole.Font = UiThemePalette.BodyFont
        lblRole.ForeColor = UiThemePalette.Text
        lblPassword.Font = UiThemePalette.BodyFont
        lblPassword.ForeColor = UiThemePalette.Text
        chkActive.Font = UiThemePalette.BodyFont
        chkActive.ForeColor = UiThemePalette.Text
        chkForceChange.Font = UiThemePalette.BodyFont
        chkForceChange.ForeColor = UiThemePalette.Text
        lblError.Font = UiThemePalette.BodyFont
        lblError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StylePrimaryButton(btnSave, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub PopulateRoles()
        cmbRole.Items.Clear()
        For Each r As UserRole In CType(System.Enum.GetValues(GetType(UserRole)), UserRole())
            cmbRole.Items.Add(r)
        Next
    End Sub

    Private Async Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        lblError.Visible = False
        If _userAdmin Is Nothing Then
            DialogResult = DialogResult.Cancel
            Close()
            Return
        End If

        Dim selectedRole As UserRole = DirectCast(cmbRole.SelectedItem, UserRole)
        btnSave.Enabled = False
        Try
            If _existing Is Nothing Then
                Await _userAdmin.CreateUserAsync(New SaveUserAccountRequest() With {
                    .Username = txtUsername.Text.Trim(),
                    .InitialOrResetPassword = txtPassword.Text,
                    .Role = selectedRole,
                    .IsActive = chkActive.Checked,
                    .ForcePasswordChange = chkForceChange.Checked
                })
            Else
                Await _userAdmin.UpdateUserAsync(New SaveUserAccountRequest() With {
                    .UserId = _existing.Id,
                    .Username = _existing.Username,
                    .Role = selectedRole,
                    .IsActive = chkActive.Checked,
                    .ExpectedRowVersion = _existing.RowVersion
                })

                If Not String.IsNullOrEmpty(txtPassword.Text) Then
                    Await _userAdmin.ResetPasswordAsync(_existing.Id, _existing.RowVersion + 1UL, txtPassword.Text, chkForceChange.Checked)
                End If
            End If

            DialogResult = DialogResult.OK
            Close()
        Catch ex As ConcurrencyConflictException
            If AccountingShellHelper.ShowConcurrencyConflict(Me, ex.Message) Then
                DialogResult = DialogResult.Retry
                Close()
            End If
        Catch ex As Exception
            lblError.Text = ex.Message
            lblError.Visible = True
        Finally
            btnSave.Enabled = True
        End Try
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub
End Class
