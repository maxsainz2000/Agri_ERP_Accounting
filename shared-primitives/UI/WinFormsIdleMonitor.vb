Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Windows.Forms

Namespace Global.VISTA.Shared.UI
    ''' <summary>
    ''' WinForms IMessageFilter idle monitor with 20-minute timeout and 60-second warning countdown.
    ''' </summary>
    Public NotInheritable Class WinFormsIdleMonitor
        Implements IMessageFilter, IDisposable

        Private Const WM_KEYDOWN As Integer = &H100
        Private Const WM_MOUSEMOVE As Integer = &H200
        Private Const WM_LBUTTONDOWN As Integer = &H201
        Private Const WM_RBUTTONDOWN As Integer = &H204
        Private Const WM_MOUSEWHEEL As Integer = &H20A

        Private ReadOnly _idleTimeout As TimeSpan
        Private ReadOnly _warningDuration As TimeSpan
        Private ReadOnly _timer As System.Windows.Forms.Timer

        Private _lastActivityUtc As DateTime = DateTime.UtcNow
        Private _warningActive As Boolean
        Private _timedOut As Boolean
        Private _running As Boolean
        Private _disposed As Boolean

        Public Event WarningTick(sender As Object, secondsRemaining As Integer)
        Public Event WarningCancelled(sender As Object, e As EventArgs)
        Public Event SessionTimedOut(sender As Object, e As EventArgs)

        Public Sub New(Optional idleTimeout As TimeSpan? = Nothing, Optional warningDuration As TimeSpan? = Nothing)
            _idleTimeout = If(idleTimeout.HasValue, idleTimeout.Value, TimeSpan.FromMinutes(20))
            _warningDuration = If(warningDuration.HasValue, warningDuration.Value, TimeSpan.FromSeconds(60))
            _timer = New System.Windows.Forms.Timer() With {.Interval = 1000}
            AddHandler _timer.Tick, AddressOf OnTimerTick
        End Sub

        Public Sub Start()
            If _disposed Then Throw New ObjectDisposedException(NameOf(WinFormsIdleMonitor))
            If _running Then Return

            _lastActivityUtc = DateTime.UtcNow
            _warningActive = False
            _timedOut = False
            _running = True
            Application.AddMessageFilter(Me)
            _timer.Start()
        End Sub

        Public Sub StopMonitoring()
            If Not _running Then Return
            _running = False
            _timer.Stop()
            Application.RemoveMessageFilter(Me)
        End Sub

        Public Sub ResetActivity()
            _lastActivityUtc = DateTime.UtcNow
            _timedOut = False
            If _warningActive Then
                _warningActive = False
                RaiseEvent WarningCancelled(Me, EventArgs.Empty)
            End If
        End Sub

        Public Function PreFilterMessage(ByRef m As Message) As Boolean Implements IMessageFilter.PreFilterMessage
            If Not _running OrElse _timedOut OrElse _warningActive Then Return False

            If m.Msg = WM_MOUSEMOVE OrElse m.Msg = WM_KEYDOWN OrElse m.Msg = WM_LBUTTONDOWN OrElse m.Msg = WM_RBUTTONDOWN OrElse m.Msg = WM_MOUSEWHEEL Then
                ResetActivity()
            End If

            Return False
        End Function

        Private Sub OnTimerTick(sender As Object, e As EventArgs)
            If Not _running OrElse _timedOut Then Return

            Dim elapsed As TimeSpan = DateTime.UtcNow - _lastActivityUtc
            If elapsed >= _idleTimeout Then
                _timedOut = True
                _warningActive = False
                _timer.Stop()
                RaiseEvent SessionTimedOut(Me, EventArgs.Empty)
                Return
            End If

            Dim remaining As TimeSpan = _idleTimeout - elapsed
            If remaining <= _warningDuration Then
                _warningActive = True
                Dim secondsLeft As Integer = Math.Max(1, CInt(Math.Ceiling(remaining.TotalSeconds)))
                RaiseEvent WarningTick(Me, secondsLeft)
            End If
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            If _disposed Then Return
            _disposed = True
            StopMonitoring()
            RemoveHandler _timer.Tick, AddressOf OnTimerTick
            _timer.Dispose()
        End Sub
    End Class
End Namespace
