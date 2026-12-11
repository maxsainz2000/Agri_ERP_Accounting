Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Text
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Printing
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.UI

Public Class ReceiptPreviewDialog
    Private Shared ReadOnly MonoReceiptFont As New Font("Consolas", 9.0F, FontStyle.Regular, GraphicsUnit.Point)

    Private ReadOnly _integrityService As ReceiptIntegrityService
    Private ReadOnly _printer As WinFormsReceiptPrinter
    Private ReadOnly _receiptId As Integer
    Private _loadCts As CancellationTokenSource
    Private _currentModel As ReceiptPrintModel
    Private _initialLoadTask As Task = Task.CompletedTask

    Friend ReadOnly Property InitialLoadTask As Task
        Get
            Return _initialLoadTask
        End Get
    End Property

    Public Sub New(integrityService As ReceiptIntegrityService, printer As WinFormsReceiptPrinter, receiptId As Integer)
        InitializeComponent()
        _integrityService = integrityService
        _printer = printer
        _receiptId = receiptId
        ApplyTheme()
        AddHandler Shown, Async Sub(s, e)
                                _initialLoadTask = LoadPreviewAsync()
                                Await _initialLoadTask
                            End Sub
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        pnlTamperBanner.BackColor = UiThemePalette.DangerBg
        lblTamperBanner.ForeColor = UiThemePalette.DangerText
        lblTamperBanner.Font = UiThemePalette.HeaderFont
        txtReceiptBody.Font = MonoReceiptFont
        txtReceiptBody.BackColor = UiThemePalette.Bg
        txtReceiptBody.ForeColor = UiThemePalette.Text
        VistaControlStyling.StylePrimaryButton(btnPrint, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnClose, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub CancelPendingLoad()
        If _loadCts IsNot Nothing Then
            Try
                _loadCts.Cancel()
            Catch
            End Try
            _loadCts.Dispose()
            _loadCts = Nothing
        End If
    End Sub

    Private Async Function LoadPreviewAsync() As Task
        If _integrityService Is Nothing Then Return
        CancelPendingLoad()
        _loadCts = New CancellationTokenSource()
        Dim ct As CancellationToken = _loadCts.Token
        Try
            Dim res = Await _integrityService.PrepareReceiptPreviewAsync(_receiptId, ct)
            _currentModel = res.PrintModel

            If res.Integrity.IsValid Then
                pnlTamperBanner.BackColor = UiThemePalette.SuccessBg
                lblTamperBanner.ForeColor = UiThemePalette.SuccessText
                lblTamperBanner.Text = "SHA-256 Integrity Verified — Official Receipt is authentic."
                pnlTamperBanner.Visible = True
                btnPrint.Enabled = True
            Else
                pnlTamperBanner.BackColor = UiThemePalette.DangerBg
                lblTamperBanner.ForeColor = UiThemePalette.DangerText
                lblTamperBanner.Text = $"TAMPER ALERT ({res.Integrity.FailureKind}): Reprint blocked & logged to the Tamper Audit Log."
                pnlTamperBanner.Visible = True
                btnPrint.Enabled = False
            End If

            Dim sb As New StringBuilder()
            For Each line As String In _currentModel.HeaderLines : sb.AppendLine(line) : Next
            For Each line As String In _currentModel.ItemLines : sb.AppendLine(line) : Next
            For Each line As String In _currentModel.TotalsBlock : sb.AppendLine(line) : Next
            For Each line As String In _currentModel.VatDisclosureBlock : sb.AppendLine(line) : Next
            For Each line As String In _currentModel.FooterLines : sb.AppendLine(line) : Next
            txtReceiptBody.Text = sb.ToString()
        Catch ex As OperationCanceledException
        Catch ex As Exception
            pnlTamperBanner.Visible = True
            lblTamperBanner.Text = $"Preview error: {ex.Message}"
            btnPrint.Enabled = False
        End Try
    End Function

    Private Sub btnPrint_Click(sender As Object, e As EventArgs) Handles btnPrint.Click
        If _currentModel Is Nothing OrElse _printer Is Nothing Then Return
        Try
            _printer.Print(_currentModel)
            MessageBox.Show($"Receipt {_currentModel.ReceiptNumber} sent to printer.", "Print Receipt", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, $"Printer error: {ex.Message}", "Print Failed")
        End Try
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        Close()
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        CancelPendingLoad()
        MyBase.OnFormClosed(e)
    End Sub
End Class
