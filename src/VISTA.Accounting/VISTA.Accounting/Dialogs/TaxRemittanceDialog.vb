Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.UI

Public Class TaxRemittanceDialog
    Private ReadOnly _glService As GeneralLedgerService

    Public Sub New(glService As GeneralLedgerService)
        InitializeComponent()
        _glService = glService
        dtpDate.Value = ManilaBusinessClock.TodayManila()
        PopulateSelectors()
        ApplyTheme()
    End Sub

    Private Sub PopulateSelectors()
        cmbFormType.Items.Clear()
        cmbFormType.Items.Add(New FormOption(BirFormType.Form2550M, "Form 2550M (Monthly VAT — 2130)"))
        cmbFormType.Items.Add(New FormOption(BirFormType.Form2550Q, "Form 2550Q (Quarterly VAT — 2130)"))
        cmbFormType.Items.Add(New FormOption(BirFormType.Form2551Q, "Form 2551Q (3% Pct Tax — 2120)"))
        cmbFormType.SelectedIndex = 0

        cmbPaymentMethod.Items.Clear()
        cmbPaymentMethod.Items.Add(New MethodOption(PaymentMethod.BankTransfer, "Bank Transfer (1020)"))
        cmbPaymentMethod.Items.Add(New MethodOption(PaymentMethod.Cash, "Cash on Hand (1010)"))
        cmbPaymentMethod.SelectedIndex = 0
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        lblTitle.Font = UiThemePalette.TitleFont
        lblTitle.ForeColor = UiThemePalette.Primary
        For Each lbl As Label In {lblFormType, lblDate, lblPaymentMethod, lblAmount, lblReference, lblNotes}
            lbl.Font = UiThemePalette.BodyFont
            lbl.ForeColor = UiThemePalette.Text
        Next
        lblError.Font = UiThemePalette.BodyFont
        lblError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StylePrimaryButton(btnSave, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Async Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        lblError.Visible = False
        If _glService Is Nothing Then
            DialogResult = DialogResult.Cancel
            Close()
            Return
        End If

        Dim amount As Decimal
        If Not Decimal.TryParse(txtAmount.Text.Trim(), amount) OrElse amount <= 0D OrElse Math.Round(amount, 2, MidpointRounding.ToEven) <> amount Then
            ShowError("Enter a valid positive remittance amount (up to 2 decimal places).")
            Return
        End If

        Dim selectedForm As FormOption = TryCast(cmbFormType.SelectedItem, FormOption)
        Dim selectedMethod As MethodOption = TryCast(cmbPaymentMethod.SelectedItem, MethodOption)

        btnSave.Enabled = False
        Try
            Await _glService.RecordTaxRemittanceAsync(New RecordTaxRemittanceRequest() With {
                .FormType = If(selectedForm IsNot Nothing, selectedForm.Value, BirFormType.Form2550M),
                .RemittanceDateManila = dtpDate.Value.Date,
                .PaymentMethod = If(selectedMethod IsNot Nothing, selectedMethod.Value, PaymentMethod.BankTransfer),
                .Amount = amount,
                .ReferenceNumber = txtReference.Text.Trim(),
                .Notes = txtNotes.Text.Trim()
            })
            DialogResult = DialogResult.OK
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

    Private NotInheritable Class FormOption
        Public ReadOnly Value As BirFormType
        Public ReadOnly Display As String
        Public Sub New(value As BirFormType, display As String)
            Me.Value = value
            Me.Display = display
        End Sub
        Public Overrides Function ToString() As String
            Return Display
        End Function
    End Class

    Private NotInheritable Class MethodOption
        Public ReadOnly Value As PaymentMethod
        Public ReadOnly Display As String
        Public Sub New(value As PaymentMethod, display As String)
            Me.Value = value
            Me.Display = display
        End Sub
        Public Overrides Function ToString() As String
            Return Display
        End Function
    End Class
End Class
