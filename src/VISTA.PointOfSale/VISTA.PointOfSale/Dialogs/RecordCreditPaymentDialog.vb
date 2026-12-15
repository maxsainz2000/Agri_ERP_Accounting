Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Exporting
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class RecordCreditPaymentDialog
    Private ReadOnly _creditService As CreditManagementService
    Private ReadOnly _account As CreditAccount
    Private ReadOnly _currentShiftId As Integer?
    Private ReadOnly _vatService As VatSettingsService

    Public Sub New(creditService As CreditManagementService,
                   account As CreditAccount,
                   Optional currentShiftId As Integer? = Nothing,
                   Optional vatService As VatSettingsService = Nothing)
        InitializeComponent()
        _creditService = creditService
        _account = account
        _currentShiftId = currentShiftId
        _vatService = vatService

        cboMethod.Items.AddRange(New Object() {"Cash", "GCash", "Bank Transfer"})
        cboMethod.SelectedIndex = 0

        If account IsNot Nothing Then
            lblCustomer.Text = $"Customer: {account.CustomerName}"
            lblBalance.Text = $"Current Balance: ₱{account.CurrentBalance:N2}"
            nudAmount.Maximum = Math.Max(0.01D, account.CurrentBalance)
            nudAmount.Value = Math.Max(0.01D, Math.Round(account.CurrentBalance, 2, MidpointRounding.ToEven))
        End If
        ApplyTheme()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblCustomer.Font = UiThemePalette.BodyFont
        lblCustomer.ForeColor = UiThemePalette.Muted
        lblBalance.Font = UiThemePalette.HeaderFont
        lblBalance.ForeColor = UiThemePalette.Text
        lblError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StylePrimaryButton(btnRecord, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Function SelectedMethod() As PaymentMethod
        Select Case cboMethod.SelectedIndex
            Case 1
                Return PaymentMethod.GCash
            Case 2
                Return PaymentMethod.BankTransfer
            Case Else
                Return PaymentMethod.Cash
        End Select
    End Function

    Private Async Sub btnRecord_Click(sender As Object, e As EventArgs) Handles btnRecord.Click
        lblError.Visible = False
        If _creditService Is Nothing OrElse _account Is Nothing Then
            DialogResult = DialogResult.Cancel
            Close()
            Return
        End If

        btnRecord.Enabled = False
        Try
            Dim req As New RecordCreditPaymentRequest() With {
                .CreditAccountId = _account.Id,
                .ExpectedRowVersion = _account.RowVersion,
                .ShiftId = _currentShiftId,
                .Amount = nudAmount.Value,
                .PaymentMethod = SelectedMethod(),
                .Notes = txtNotes.Text
            }
            Dim paymentId As Integer = Await _creditService.RecordPaymentAsync(req)
            If Not UiPreviewContext.IsPreviewMode Then
                Dim printAns = MessageBox.Show(
                    Me,
                    "Payment recorded. Print Utang Payment Receipt PDF?",
                    "Utang Payment Receipt",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question)
                If printAns = DialogResult.Yes Then
                    Dim vatCfg As VatConfiguration = If(_vatService IsNot Nothing, Await _vatService.GetCurrentAsync(), Nothing)
                    Dim prevBal As Decimal = _account.CurrentBalance
                    Dim newBal As Decimal = Math.Max(0D, Math.Round(prevBal - req.Amount, 2, MidpointRounding.ToEven))
                    Dim receiptDto As New CreditPaymentReceiptDto() With {
                        .PaymentId = paymentId,
                        .CustomerName = _account.CustomerName,
                        .PaymentDate = ManilaBusinessClock.UtcNow(),
                        .PaymentMethod = req.PaymentMethod,
                        .PaymentAmount = req.Amount,
                        .PreviousBalance = prevBal,
                        .NewBalance = newBal,
                        .ReceivedBy = SessionContext.CurrentUsername,
                        .Notes = req.Notes
                    }
                    Dim pdf = PosPdfReportExporter.GenerateCreditPaymentReceiptPdf(receiptDto, vatCfg)
                    Using previewDlg As New ReportPreviewDialog(pdf)
                        previewDlg.ShowDialog(Me)
                    End Using
                End If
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
            btnRecord.Enabled = True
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
