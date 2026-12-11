Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports System.Threading.Tasks
Imports MySqlConnector

Namespace Global.VISTA.Shared.Data
    ''' <summary>
    ''' Bounded exponential-backoff retry helper for MariaDB transient lock errors (1213/1205).
    ''' </summary>
    Public NotInheritable Class DeadlockRetryHelper
        Public Const MaxAttempts As Integer = 5
        Private Shared ReadOnly BaseDelayMs As Integer() = {50, 100, 200, 400}

        Private Sub New()
        End Sub

        Public Shared Function IsTransientLockError(errorNumber As Integer) As Boolean
            Return errorNumber = 1213 OrElse errorNumber = 1205
        End Function

        Public Shared Function IsTransientLockException(ex As Exception) As Boolean
            Dim current As Exception = ex
            While current IsNot Nothing
                Dim mysqlEx As MySqlException = TryCast(current, MySqlException)
                If mysqlEx IsNot Nothing AndAlso IsTransientLockError(mysqlEx.Number) Then
                    Return True
                End If
                current = current.InnerException
            End While

            Return False
        End Function

        Public Shared Function DefaultJitterFactor() As Double
            Return 0.75R + (Random.Shared.NextDouble() * 0.5R)
        End Function

        Public Shared Function ExecuteWithRetryAsync(Of T)(
            operation As Func(Of CancellationToken, Task(Of T)),
            Optional cancellationToken As CancellationToken = Nothing) As Task(Of T)

            Return ExecuteWithRetryAsync(
                operation,
                AddressOf IsTransientLockException,
                Function(delay, ct) Task.Delay(delay, ct),
                AddressOf DefaultJitterFactor,
                cancellationToken)
        End Function

        Public Shared Async Function ExecuteWithRetryAsync(
            operation As Func(Of CancellationToken, Task),
            Optional cancellationToken As CancellationToken = Nothing) As Task

            If operation Is Nothing Then Throw New ArgumentNullException(NameOf(operation))
            Await ExecuteWithRetryAsync(
                Async Function(ct)
                    Await operation(ct).ConfigureAwait(False)
                    Return True
                End Function,
                cancellationToken).ConfigureAwait(False)
        End Function

        Public Shared Async Function ExecuteWithRetryAsync(Of T)(
            operation As Func(Of CancellationToken, Task(Of T)),
            isTransient As Func(Of Exception, Boolean),
            delayAsync As Func(Of TimeSpan, CancellationToken, Task),
            jitterFactorProvider As Func(Of Double),
            Optional cancellationToken As CancellationToken = Nothing) As Task(Of T)

            If operation Is Nothing Then Throw New ArgumentNullException(NameOf(operation))
            If isTransient Is Nothing Then Throw New ArgumentNullException(NameOf(isTransient))
            If delayAsync Is Nothing Then Throw New ArgumentNullException(NameOf(delayAsync))
            If jitterFactorProvider Is Nothing Then Throw New ArgumentNullException(NameOf(jitterFactorProvider))

            For attempt As Integer = 1 To MaxAttempts
                cancellationToken.ThrowIfCancellationRequested()
                Dim retryDelay As TimeSpan? = Nothing
                Try
                    Return Await operation(cancellationToken).ConfigureAwait(False)
                Catch ex As Exception When attempt < MaxAttempts AndAlso isTransient(ex) AndAlso Not cancellationToken.IsCancellationRequested
                    Dim baseMs As Integer = BaseDelayMs(attempt - 1)
                    Dim rawFactor As Double = jitterFactorProvider.Invoke()
                    Dim clampedFactor As Double = Math.Max(0.75R, Math.Min(1.25R, rawFactor))
                    Dim delayMs As Double = Math.Max(1.0R, Math.Round(baseMs * clampedFactor))
                    retryDelay = TimeSpan.FromMilliseconds(delayMs)
                End Try

                If retryDelay.HasValue Then
                    Await delayAsync(retryDelay.Value, cancellationToken).ConfigureAwait(False)
                End If
            Next

            Throw New InvalidOperationException("Unreachable deadlock retry termination.")
        End Function
    End Class
End Namespace
