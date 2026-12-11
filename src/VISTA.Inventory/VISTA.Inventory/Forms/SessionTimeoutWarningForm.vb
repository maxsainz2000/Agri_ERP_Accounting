Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Shared.UI

Public Class SessionTimeoutWarningForm
    Private ReadOnly _idleMonitor As WinFormsIdleMonitor

    Public Sub New(Optional idleMonitor As WinFormsIdleMonitor = Nothing)
        InitializeComponent()
        _idleMonitor = idleMonitor
        BackColor = UiThemePalette.Surface
        tlpRoot.BackColor = UiThemePalette.Surface
        flpButtons.BackColor = UiThemePalette.Surface
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.WarningText
        lblCountdown.Font = UiThemePalette.BodyFont
        lblCountdown.ForeColor = UiThemePalette.Text
        VistaControlStyling.StylePrimaryButton(btnContinue, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnLockNow, UiDensityProfile.ErpOperational)
        If _idleMonitor IsNot Nothing Then
            AddHandler _idleMonitor.WarningTick, AddressOf OnWarningTick
            AddHandler _idleMonitor.WarningCancelled, AddressOf OnWarningCancelled
            AddHandler _idleMonitor.SessionTimedOut, AddressOf OnSessionTimedOut
        End If
    End Sub

    Public Sub UpdateCountdown(secondsRemaining As Integer)
        lblCountdown.Text = $"Session will lock in {secondsRemaining} second(s) due to inactivity."
    End Sub

    Private Sub OnWarningTick(sender As Object, secondsRemaining As Integer)
        If IsDisposed Then Return
        If InvokeRequired Then
            BeginInvoke(Sub() UpdateCountdown(secondsRemaining))
        Else
            UpdateCountdown(secondsRemaining)
        End If
    End Sub

    Private Sub OnWarningCancelled(sender As Object, e As EventArgs)
        If IsDisposed Then Return
        If InvokeRequired Then
            BeginInvoke(Sub() OnWarningCancelled(sender, e))
            Return
        End If
        DialogResult = DialogResult.OK
        Close()
    End Sub

    Private Sub OnSessionTimedOut(sender As Object, e As EventArgs)
        If IsDisposed Then Return
        If InvokeRequired Then
            BeginInvoke(Sub() OnSessionTimedOut(sender, e))
            Return
        End If
        DialogResult = DialogResult.Abort
        Close()
    End Sub

    Private Sub btnContinue_Click(sender As Object, e As EventArgs) Handles btnContinue.Click
        If _idleMonitor IsNot Nothing Then _idleMonitor.ResetActivity()
        DialogResult = DialogResult.OK
        Close()
    End Sub

    Private Sub btnLockNow_Click(sender As Object, e As EventArgs) Handles btnLockNow.Click
        DialogResult = DialogResult.Abort
        Close()
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        If _idleMonitor IsNot Nothing Then
            RemoveHandler _idleMonitor.WarningTick, AddressOf OnWarningTick
            RemoveHandler _idleMonitor.WarningCancelled, AddressOf OnWarningCancelled
            RemoveHandler _idleMonitor.SessionTimedOut, AddressOf OnSessionTimedOut
        End If
        MyBase.OnFormClosed(e)
    End Sub
End Class
