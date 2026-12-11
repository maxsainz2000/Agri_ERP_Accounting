Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.UI

Public Class CreditAccountEditorDialog
    Private ReadOnly _creditService As CreditManagementService
    Private ReadOnly _existing As CreditAccount

    Public ReadOnly Property SavedAccountId As Integer

    Public Sub New(creditService As CreditManagementService, Optional existing As CreditAccount = Nothing)
        InitializeComponent()
        _creditService = creditService
        _existing = existing

        If _existing IsNot Nothing Then
            lblTitle.Text = "Edit Credit Account"
            Text = "Edit Credit Account"
            txtName.Text = _existing.CustomerName
            txtPhone.Text = If(_existing.Phone, String.Empty)
            txtAddress.Text = If(_existing.Address, String.Empty)
            txtNotes.Text = If(_existing.Notes, String.Empty)
        End If
        ApplyTheme()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StylePrimaryButton(btnSave, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Async Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        lblError.Visible = False
        If _creditService Is Nothing Then
            DialogResult = DialogResult.Cancel
            Close()
            Return
        End If

        Dim req As New SaveCreditAccountRequest() With {
            .CustomerName = txtName.Text,
            .Phone = txtPhone.Text,
            .Address = txtAddress.Text,
            .Notes = txtNotes.Text
        }

        btnSave.Enabled = False
        Try
            If _existing Is Nothing Then
                _SavedAccountId = Await _creditService.CreateAccountAsync(req)
            Else
                Await _creditService.UpdateAccountAsync(_existing.Id, _existing.RowVersion, req)
                _SavedAccountId = _existing.Id
            End If
            DialogResult = DialogResult.OK
            Close()
        Catch ex As ConcurrencyConflictException
            PosShellHelper.ShowConcurrencyConflict(Me, ex.Message)
            DialogResult = DialogResult.Retry
            Close()
        Catch ex As Exception
            ShowError(ex.Message)
        Finally
            btnSave.Enabled = True
        End Try
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub

    Private Sub ShowError(msg As String)
        lblError.Text = msg
        lblError.Visible = True
    End Sub
End Class
