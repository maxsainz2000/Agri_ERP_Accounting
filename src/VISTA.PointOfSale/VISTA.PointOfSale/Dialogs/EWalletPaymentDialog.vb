Option Strict On
Option Explicit On
Option Compare Binary

Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Globalization
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.UI

Public Class EWalletPaymentDialog
    Private ReadOnly _intentService As PaymentIntentService
    Private _intent As PaymentIntent
    Private _pollCts As CancellationTokenSource

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property CompletedCheckoutResult As CheckoutResult

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property LatestIntent As PaymentIntent
        Get
            Return _intent
        End Get
    End Property

    Public Sub New(intentService As PaymentIntentService, intent As PaymentIntent)
        InitializeComponent()
        _intentService = intentService
        _intent = If(intent, New PaymentIntent())

        ApplyTheme()
        BindIntentDisplay()

        AddHandler Shown, Async Sub(s, e)
                                If _intentService IsNot Nothing AndAlso Not UiPreviewContext.IsPreviewMode Then
                                    Await PollLoopAsync()
                                End If
                            End Sub
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlCard.AccentColor = UiThemePalette.Primary
        pnlCard.CardPaddingLogical = 14
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblAmountVal.Font = UiThemePalette.KpiValueFont
        lblAmountVal.ForeColor = UiThemePalette.Primary
        lblRefVal.Font = UiThemePalette.HeaderFont
        lblStatusVal.Font = UiThemePalette.BodyFont
        lblCountdown.Font = UiThemePalette.CaptionFont
        lblCountdown.ForeColor = UiThemePalette.Muted
        lblError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StylePrimaryButton(btnOpenBrowser, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCopyLink, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleDangerButton(btnCancelPayment, UiDensityProfile.ErpOperational)
    End Sub

    Friend Shared Function FormatCountdown(totalSeconds As Integer) As String
        Dim clamped As Integer = Math.Max(0, totalSeconds)
        Dim minutes As Integer = clamped \ 60
        Dim seconds As Integer = clamped Mod 60
        Return String.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", minutes, seconds)
    End Function

    Private Sub BindIntentDisplay()
        lblAmountVal.Text = $"₱{_intent.Amount:N2} ({_intent.PaymentMethod})"
        lblRefVal.Text = $"Gateway Reference: {If(String.IsNullOrWhiteSpace(_intent.GatewayReferenceNumber), "Pending", _intent.GatewayReferenceNumber)}"
        lblStatusVal.Text = $"Status: {_intent.Status} — waiting for customer authorization (auto-checking)."
        Dim remainingSec As Integer = Math.Max(0, CInt((_intent.ExpiresAt - ManilaBusinessClock.UtcNow()).TotalSeconds))
        lblCountdown.Text = $"Expires in: {FormatCountdown(remainingSec)}"
        Dim hasUrl As Boolean = Not String.IsNullOrWhiteSpace(_intent.CheckoutUrl)
        btnOpenBrowser.Enabled = hasUrl
        btnCopyLink.Enabled = hasUrl
    End Sub

    Private Sub StopPolling()
        If _pollCts IsNot Nothing Then
            Try
                _pollCts.Cancel()
            Catch
            End Try
            _pollCts.Dispose()
            _pollCts = Nothing
        End If
    End Sub

    Private Async Function PollLoopAsync() As Task
        StopPolling()
        _pollCts = New CancellationTokenSource()
        Dim ct As CancellationToken = _pollCts.Token
        Dim startedUtc As DateTime = ManilaBusinessClock.UtcNow()
        Dim deadlineUtc As DateTime = If(_intent.ExpiresAt > DateTime.MinValue AndAlso _intent.ExpiresAt < startedUtc.AddSeconds(180), _intent.ExpiresAt, startedUtc.AddSeconds(180))

        While Not ct.IsCancellationRequested AndAlso Not IsDisposed
            Dim delayAfterError As Boolean = False
            Try
                Dim pollRes As PaymentIntentPollResult = Await _intentService.PollAndCompleteAsync(_intent.Id, ct)
                If pollRes IsNot Nothing AndAlso pollRes.Intent IsNot Nothing Then
                    _intent = pollRes.Intent
                End If
                BindIntentDisplay()

                If pollRes IsNot Nothing AndAlso pollRes.Intent IsNot Nothing AndAlso pollRes.Intent.Status = PaymentIntentStatus.PaidUnreconciled Then
                    ShowError($"Payment confirmed by gateway (Ref: {pollRes.Intent.GatewayReferenceNumber}) but local checkout failed: {pollRes.FailureMessage}. Use Transactions -> Unreconciled Intents to Retry or Refund.")
                    DialogResult = DialogResult.Abort
                    Return
                End If

                If pollRes IsNot Nothing AndAlso pollRes.IsTerminal Then
                    If pollRes.Intent.Status = PaymentIntentStatus.Completed AndAlso pollRes.CheckoutResult IsNot Nothing Then
                        CompletedCheckoutResult = pollRes.CheckoutResult
                        DialogResult = DialogResult.OK
                        Close()
                        Return
                    End If

                    ShowError(If(String.IsNullOrWhiteSpace(pollRes.FailureMessage), $"Payment ended with status: {pollRes.Intent.Status}.", pollRes.FailureMessage))
                    Return
                End If

                If ManilaBusinessClock.UtcNow() >= deadlineUtc Then
                    Try
                        Await _intentService.ExpireOrCancelIntentAsync(_intent.Id, ct)
                    Catch
                    End Try
                    ShowError("Payment session timed out after 180 seconds. Please check Transactions -> Unreconciled Intents or retry.")
                    Return
                End If

                Await Task.Delay(2500, ct)
            Catch ex As OperationCanceledException
                Exit While
            Catch ex As Exception
                ShowError($"Polling check failed: {ex.Message}")
                If ct.IsCancellationRequested Then Exit While
                delayAfterError = True
            End Try
            If delayAfterError Then
                Try
                    Await Task.Delay(2500, ct)
                Catch oce As OperationCanceledException
                    Exit While
                End Try
            End If
        End While
    End Function

    Private Sub btnOpenBrowser_Click(sender As Object, e As EventArgs) Handles btnOpenBrowser.Click
        If String.IsNullOrWhiteSpace(_intent.CheckoutUrl) Then Return
        Process.Start(New ProcessStartInfo(_intent.CheckoutUrl) With {.UseShellExecute = True})
    End Sub

    Private Sub btnCopyLink_Click(sender As Object, e As EventArgs) Handles btnCopyLink.Click
        If String.IsNullOrWhiteSpace(_intent.CheckoutUrl) Then Return
        Clipboard.SetText(_intent.CheckoutUrl)
        lblStatusVal.Text = "Checkout link copied to clipboard."
    End Sub

    Private Async Sub btnCancelPayment_Click(sender As Object, e As EventArgs) Handles btnCancelPayment.Click
        If _intentService Is Nothing Then
            DialogResult = DialogResult.Cancel
            Close()
            Return
        End If
        btnCancelPayment.Enabled = False
        StopPolling()
        Try
            _intent = Await _intentService.ExpireOrCancelIntentAsync(_intent.Id)
            DialogResult = DialogResult.Cancel
            Close()
        Catch ex As Exception
            ShowError(ex.Message)
            btnCancelPayment.Enabled = True
        End Try
    End Sub

    Private Sub ShowError(msg As String)
        lblError.Text = msg
        lblError.Visible = True
    End Sub
End Class
