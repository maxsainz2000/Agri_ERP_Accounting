Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms

Namespace Global.VISTA.Shared.UI
    ''' <summary>
    ''' Code-only actionable notification bell control for shell top bars.
    ''' </summary>
    Public Class NotificationBellControl
        Inherits UserControl

        Private ReadOnly _btnBell As Button
        Private ReadOnly _menu As ContextMenuStrip
        Private _provider As Func(Of Task(Of IReadOnlyList(Of NotificationItemDto)))
        Private _onNavigate As Action(Of NotificationItemDto)
        Private _items As IReadOnlyList(Of NotificationItemDto) = Array.Empty(Of NotificationItemDto)()
        Private _refreshTimer As System.Windows.Forms.Timer
        Private _isEligible As Func(Of Boolean)
        Private _isRefreshing As Boolean

        Public Sub New()
            SuspendLayout()
            AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            AutoScaleMode = AutoScaleMode.Dpi
            AutoSize = True
            AutoSizeMode = AutoSizeMode.GrowAndShrink
            Margin = New Padding(0, 0, 12, 0)
            Name = "NotificationBellControl"

            _menu = New ContextMenuStrip()
            _menu.Name = "cmsNotifications"

            _btnBell = New Button()
            _btnBell.Name = "btnNotificationsBell"
            _btnBell.AutoSize = True
            _btnBell.Text = "Alerts (0)"
            _btnBell.Margin = New Padding(0)
            VistaControlStyling.StyleSecondaryButton(_btnBell, UiDensityProfile.ErpOperational)
            AddHandler _btnBell.Click, AddressOf OnBellClick

            Controls.Add(_btnBell)
            ResumeLayout(False)
            PerformLayout()
        End Sub

        Public Sub BindProvider(
            provider As Func(Of Task(Of IReadOnlyList(Of NotificationItemDto))),
            onNavigate As Action(Of NotificationItemDto))

            _provider = provider
            _onNavigate = onNavigate
        End Sub

        Public Sub StartAutoRefresh(intervalMs As Integer, Optional isEligible As Func(Of Boolean) = Nothing)
            If UiPreviewContext.IsPreviewMode OrElse IsDisposed OrElse Disposing Then Return

            StopAutoRefresh()
            _isEligible = isEligible

            Dim clampedMs As Integer = Math.Max(5000, intervalMs)
            _refreshTimer = New System.Windows.Forms.Timer()
            _refreshTimer.Interval = clampedMs
            AddHandler _refreshTimer.Tick, AddressOf OnRefreshTimerTick
            _refreshTimer.Start()
        End Sub

        Public Sub StopAutoRefresh()
            If _refreshTimer IsNot Nothing Then
                RemoveHandler _refreshTimer.Tick, AddressOf OnRefreshTimerTick
                _refreshTimer.Stop()
                _refreshTimer.Dispose()
                _refreshTimer = Nothing
            End If
            _isEligible = Nothing
        End Sub

        Private Async Sub OnRefreshTimerTick(sender As Object, e As EventArgs)
            If IsDisposed OrElse Disposing OrElse _isRefreshing Then Return
            If _isEligible IsNot Nothing Then
                Try
                    If Not _isEligible.Invoke() Then Return
                Catch
                    Return
                End Try
            End If
            Await RefreshAsync()
        End Sub

        Public Async Function RefreshAsync() As Task
            If _isRefreshing OrElse IsDisposed OrElse Disposing Then Return
            If _provider Is Nothing Then
                ApplyItems(Array.Empty(Of NotificationItemDto)())
                Return
            End If

            _isRefreshing = True
            Try
                Dim fetched As IReadOnlyList(Of NotificationItemDto) = Await _provider.Invoke()
                ApplyItems(If(fetched, Array.Empty(Of NotificationItemDto)()))
            Catch
                ApplyItems(Array.Empty(Of NotificationItemDto)())
            Finally
                _isRefreshing = False
            End Try
        End Function

        Private Sub ApplyItems(items As IReadOnlyList(Of NotificationItemDto))
            If IsDisposed OrElse Disposing Then Return
            If InvokeRequired Then
                BeginInvoke(Sub() ApplyItems(items))
                Return
            End If

            _items = items
            Dim count As Integer = _items.Count
            _btnBell.Text = If(count > 0, $"Alerts ({count})", "Alerts")
            _btnBell.ForeColor = If(
                _items.Any(Function(x) x.Severity = NotificationSeverity.Critical),
                UiThemePalette.Danger,
                If(count > 0, UiThemePalette.WarningText, UiThemePalette.Muted))
        End Sub

        Private Sub OnBellClick(sender As Object, e As EventArgs)
            _menu.Items.Clear()
            If _items Is Nothing OrElse _items.Count = 0 Then
                Dim emptyItem As New ToolStripMenuItem("No active alerts")
                emptyItem.Enabled = False
                _menu.Items.Add(emptyItem)
            Else
                For Each item As NotificationItemDto In _items
                    Dim captured As NotificationItemDto = item
                    Dim prefix As String = If(
                        captured.Severity = NotificationSeverity.Critical, "[!] ",
                        If(captured.Severity = NotificationSeverity.Warning, "[*] ", ""))
                    Dim label As String = If(
                        String.IsNullOrWhiteSpace(captured.Detail),
                        $"{prefix}{captured.Title}",
                        $"{prefix}{captured.Title} — {captured.Detail}")
                    Dim menuItem As New ToolStripMenuItem(label)
                    AddHandler menuItem.Click,
                        Sub(s, ev)
                            _onNavigate?.Invoke(captured)
                        End Sub
                    _menu.Items.Add(menuItem)
                Next
            End If

            _menu.Show(_btnBell, New Point(0, _btnBell.Height))
        End Sub

        Protected Overrides Sub Dispose(disposing As Boolean)
            If disposing Then
                StopAutoRefresh()
                _menu.Dispose()
            End If
            MyBase.Dispose(disposing)
        End Sub
    End Class
End Namespace
