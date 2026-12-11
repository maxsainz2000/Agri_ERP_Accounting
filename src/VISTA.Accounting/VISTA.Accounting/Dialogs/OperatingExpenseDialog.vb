Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.UI

Public Class OperatingExpenseDialog
    Private ReadOnly _incomeService As IncomeStatementService

    Public Sub New(
        incomeService As IncomeStatementService,
        Optional expenseAccounts As IReadOnlyList(Of ChartOfAccount) = Nothing)

        InitializeComponent()
        _incomeService = incomeService
        dtpDate.Value = ManilaBusinessClock.TodayManila()
        PopulateSelectors(expenseAccounts)
        ApplyTheme()
    End Sub

    Private Sub PopulateSelectors(expenseAccounts As IReadOnlyList(Of ChartOfAccount))
        cmbPaymentMethod.Items.Clear()
        cmbPaymentMethod.Items.Add(New MethodOption(PaymentMethod.Cash, "Cash (1010)"))
        cmbPaymentMethod.Items.Add(New MethodOption(PaymentMethod.BankTransfer, "Bank Transfer (1020)"))
        cmbPaymentMethod.Items.Add(New MethodOption(PaymentMethod.GCash, "GCash / E-Wallet (1030)"))
        cmbPaymentMethod.SelectedIndex = 0

        cmbExpenseAccount.Items.Clear()
        If expenseAccounts IsNot Nothing AndAlso expenseAccounts.Count > 0 Then
            For Each acct As ChartOfAccount In expenseAccounts
                cmbExpenseAccount.Items.Add(New AccountOption(acct.AccountCode, $"{acct.AccountCode} — {acct.AccountName}"))
            Next
        End If
        If cmbExpenseAccount.Items.Count = 0 Then
            cmbExpenseAccount.Items.Add(New AccountOption(GlAccountCodes.OperatingExpenses, $"{GlAccountCodes.OperatingExpenses} — Operating Expenses"))
        End If
        cmbExpenseAccount.SelectedIndex = 0
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        lblTitle.Font = UiThemePalette.TitleFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblDate.Font = UiThemePalette.BodyFont
        lblDate.ForeColor = UiThemePalette.Text
        lblPaymentMethod.Font = UiThemePalette.BodyFont
        lblPaymentMethod.ForeColor = UiThemePalette.Text
        lblExpenseAccount.Font = UiThemePalette.BodyFont
        lblExpenseAccount.ForeColor = UiThemePalette.Text
        lblAmount.Font = UiThemePalette.BodyFont
        lblAmount.ForeColor = UiThemePalette.Text
        lblDescription.Font = UiThemePalette.BodyFont
        lblDescription.ForeColor = UiThemePalette.Text
        lblError.Font = UiThemePalette.BodyFont
        lblError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StylePrimaryButton(btnSave, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Async Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        lblError.Visible = False
        If _incomeService Is Nothing Then
            DialogResult = DialogResult.Cancel
            Close()
            Return
        End If

        Dim amount As Decimal
        If Not Decimal.TryParse(txtAmount.Text.Trim(), amount) OrElse amount <= 0D OrElse Math.Round(amount, 2, MidpointRounding.ToEven) <> amount Then
            ShowError("Enter a valid positive amount (up to 2 decimal places).")
            Return
        End If

        Dim desc As String = txtDescription.Text.Trim()
        If desc.Length = 0 OrElse desc.Length > 500 Then
            ShowError("Description must be between 1 and 500 characters.")
            Return
        End If

        Dim selectedMethod As MethodOption = TryCast(cmbPaymentMethod.SelectedItem, MethodOption)
        Dim selectedAcct As AccountOption = TryCast(cmbExpenseAccount.SelectedItem, AccountOption)

        btnSave.Enabled = False
        Try
            Await _incomeService.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {
                .RecordDateManila = dtpDate.Value.Date,
                .Amount = amount,
                .Description = desc,
                .PaymentMethod = If(selectedMethod IsNot Nothing, selectedMethod.Value, PaymentMethod.Cash),
                .ExpenseAccountCode = If(selectedAcct IsNot Nothing, selectedAcct.Code, GlAccountCodes.OperatingExpenses)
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

    Private NotInheritable Class AccountOption
        Public ReadOnly Code As String
        Public ReadOnly Display As String
        Public Sub New(code As String, display As String)
            Me.Code = code
            Me.Display = display
        End Sub
        Public Overrides Function ToString() As String
            Return Display
        End Function
    End Class
End Class
