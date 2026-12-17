Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.UI

Public Class VoidTransactionDialog
    Private ReadOnly _voidService As VoidTransactionService
    Private ReadOnly _transaction As TransactionSummaryRow
    Private ReadOnly _currentShiftId As Integer?

    Public Sub New(voidService As VoidTransactionService,
                   transaction As TransactionSummaryRow,
                   Optional currentShiftId As Integer? = Nothing)
        InitializeComponent()
        _voidService = voidService
        _transaction = transaction
        _currentShiftId = currentShiftId

        If transaction IsNot Nothing Then
            lblSummary.Text = $"TX #: {transaction.TransactionNumber}   |   OR #: {transaction.ReceiptNumber}   |   Total: ₱{transaction.TotalAmount:N2}"
        End If
        lblCustomerMethod.Text = FormatCustomerAndMethod(transaction)
        ApplyTheme()
    End Sub

    Friend Shared Function FormatCustomerAndMethod(transaction As TransactionSummaryRow) As String
        Dim customer As String = If(transaction IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(transaction.CustomerName),
                                    transaction.CustomerName.Trim(),
                                    "Walk-in")
        Dim methodText As String = If(transaction IsNot Nothing AndAlso transaction.PaymentMethod = PaymentMethod.Credit,
                                      "Credit (Utang)",
                                      If(transaction IsNot Nothing, transaction.PaymentMethod.ToString(), PaymentMethod.Cash.ToString()))
        Return $"Customer: {customer}   |   Method: {methodText}"
    End Function

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.DangerText
        lblSummary.Font = UiThemePalette.HeaderFont
        lblSummary.ForeColor = UiThemePalette.Text
        lblCustomerMethod.Font = UiThemePalette.BodyFont
        lblCustomerMethod.ForeColor = UiThemePalette.Muted
        lblWarning.Font = UiThemePalette.CaptionFont
        lblWarning.ForeColor = UiThemePalette.Muted
        lblReason.Font = UiThemePalette.BodyFont
        lblReason.ForeColor = UiThemePalette.Text
        lblError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StyleDangerButton(btnVoid, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Async Sub btnVoid_Click(sender As Object, e As EventArgs) Handles btnVoid.Click
        lblError.Visible = False
        If _voidService Is Nothing OrElse _transaction Is Nothing Then
            DialogResult = DialogResult.Cancel
            Close()
            Return
        End If

        Dim reason As String = txtReason.Text.Trim()
        If String.IsNullOrEmpty(reason) Then
            ShowError("Void reason is required.")
            Return
        End If

        btnVoid.Enabled = False
        Try
            Await _voidService.VoidTransactionAsync(_transaction.Id, _transaction.RowVersion, reason, _currentShiftId)
            DialogResult = DialogResult.OK
            Close()
        Catch ex As ConcurrencyConflictException
            PosShellHelper.ShowConcurrencyConflict(Me, ex.Message)
            DialogResult = DialogResult.Retry
            Close()
        Catch ex As Exception
            ShowError(ex.Message)
        Finally
            btnVoid.Enabled = True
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
