Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports MySqlConnector
Imports VISTA.Shared.Data

Namespace Global.VISTA.Shared.UI
    ''' <summary>
    ''' Background MariaDB connectivity monitor (15s healthy probe, 2..32s exponential backoff).
    ''' </summary>
    Public NotInheritable Class ConnectionHealthMonitor
        Implements IDisposable

        Private Shared ReadOnly BackoffSeconds As Integer() = {2, 4, 8, 16, 32}
        Private Const HealthyIntervalSeconds As Integer = 15

        Private ReadOnly _connectionFactory As DbConnectionFactory
        Private ReadOnly _syncLock As New Object()
        Private _syncControl As Control
        Private _cts As CancellationTokenSource
        Private _isOnline As Boolean = True
        Private _disposed As Boolean

        Public Event ConnectionStateChanged(sender As Object, isOnline As Boolean)

        Public Sub New(connectionFactory As DbConnectionFactory, Optional syncControl As Control = Nothing)
            If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
            _connectionFactory = connectionFactory
            _syncControl = syncControl
        End Sub

        Public Sub AttachSyncControl(syncControl As Control)
            SyncLock _syncLock
                _syncControl = syncControl
            End SyncLock
        End Sub

        Public ReadOnly Property IsOnline As Boolean
            Get
                Return _isOnline
            End Get
        End Property

        Public Sub Start()
            If _disposed Then Throw New ObjectDisposedException(NameOf(ConnectionHealthMonitor))
            If _cts IsNot Nothing Then Return

            _cts = New CancellationTokenSource()
            Dim token As CancellationToken = _cts.Token
            Dim unused = Task.Run(Function() ProbeLoopAsync(token), token)
        End Sub

        Public Sub StopMonitoring()
            If _cts IsNot Nothing Then
                _cts.Cancel()
                _cts.Dispose()
                _cts = Nothing
            End If
        End Sub

        Private Async Function ProbeLoopAsync(token As CancellationToken) As Task
            Dim failureCount As Integer = 0

            While Not token.IsCancellationRequested
                Dim reachable As Boolean = Await ProbeOnceAsync(token).ConfigureAwait(False)
                If token.IsCancellationRequested Then Exit While

                If reachable Then
                    failureCount = 0
                    UpdateState(True)
                    Await DelayQuietlyAsync(TimeSpan.FromSeconds(HealthyIntervalSeconds), token).ConfigureAwait(False)
                Else
                    Dim idx As Integer = Math.Min(failureCount, BackoffSeconds.Length - 1)
                    Dim waitSec As Integer = BackoffSeconds(idx)
                    failureCount += 1
                    UpdateState(False)
                    Await DelayQuietlyAsync(TimeSpan.FromSeconds(waitSec), token).ConfigureAwait(False)
                End If
            End While
        End Function

        Private Async Function ProbeOnceAsync(token As CancellationToken) As Task(Of Boolean)
            Try
                Using connection As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(token).ConfigureAwait(False)
                    Using cmd As MySqlCommand = connection.CreateCommand()
                        cmd.CommandText = "SELECT 1;"
                        Await cmd.ExecuteScalarAsync(token).ConfigureAwait(False)
                        Return True
                    End Using
                End Using
            Catch ex As OperationCanceledException
                Return _isOnline
            Catch
                Return False
            End Try
        End Function

        Private Shared Async Function DelayQuietlyAsync(delay As TimeSpan, token As CancellationToken) As Task
            Try
                Await Task.Delay(delay, token).ConfigureAwait(False)
            Catch ex As OperationCanceledException
            End Try
        End Function

        Private Sub UpdateState(online As Boolean)
            If _isOnline = online Then Return
            _isOnline = online

            Dim syncCtrl As Control
            SyncLock _syncLock
                syncCtrl = _syncControl
            End SyncLock

            If syncCtrl IsNot Nothing AndAlso syncCtrl.IsHandleCreated AndAlso Not syncCtrl.IsDisposed Then
                Try
                    syncCtrl.BeginInvoke(Sub() RaiseEvent ConnectionStateChanged(Me, online))
                Catch
                End Try
            Else
                RaiseEvent ConnectionStateChanged(Me, online)
            End If
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            If _disposed Then Return
            _disposed = True
            StopMonitoring()
        End Sub
    End Class
End Namespace
