Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Shared.Data
Imports Xunit

Namespace SharedTests
    Public Class DeadlockRetryHelperTests
        <Theory>
        <InlineData(1213, True)>
        <InlineData(1205, True)>
        <InlineData(1062, False)>
        <InlineData(1146, False)>
        Public Sub IsTransientLockError_Recognizes1213And1205Only(errorNumber As Integer, expected As Boolean)
            Assert.Equal(expected, DeadlockRetryHelper.IsTransientLockError(errorNumber))
        End Sub

        <Fact>
        Public Async Function ExecuteWithRetryAsync_RetriesUpToMaxAttemptsAndAppliesJitteredBackoff() As Task
            Dim attempts As Integer = 0
            Dim recordedDelays As New List(Of Integer)()

            Dim result As String = Await DeadlockRetryHelper.ExecuteWithRetryAsync(
                Function(ct)
                    attempts += 1
                    If attempts < 5 Then
                        Throw New TimeoutException("transient")
                    End If
                    Return Task.FromResult("ok")
                End Function,
                Function(ex) TypeOf ex Is TimeoutException,
                Function(delay, ct)
                    recordedDelays.Add(CInt(delay.TotalMilliseconds))
                    Return Task.CompletedTask
                End Function,
                Function() 1.0R)

            Assert.Equal("ok", result)
            Assert.Equal(5, attempts)
            Assert.Equal(New Integer() {50, 100, 200, 400}, recordedDelays.ToArray())
        End Function

        <Fact>
        Public Async Function ExecuteWithRetryAsync_NonTransientError_DoesNotRetry() As Task
            Dim attempts As Integer = 0

            Await Assert.ThrowsAsync(Of InvalidOperationException)(
                Async Function()
                    Await DeadlockRetryHelper.ExecuteWithRetryAsync(Of Integer)(
                        Function(ct) As Task(Of Integer)
                            attempts += 1
                            Throw New InvalidOperationException("fatal")
                        End Function,
                        Function(ex) False,
                        Function(delay, ct) Task.CompletedTask,
                        Function() 1.0R)
                End Function)

            Assert.Equal(1, attempts)
        End Function

        <Fact>
        Public Async Function ExecuteWithRetryAsync_ExhaustedAttempts_RethrowsFinalException() As Task
            Dim attempts As Integer = 0

            Await Assert.ThrowsAsync(Of TimeoutException)(
                Async Function()
                    Await DeadlockRetryHelper.ExecuteWithRetryAsync(Of Integer)(
                        Function(ct) As Task(Of Integer)
                            attempts += 1
                            Throw New TimeoutException("still locked")
                        End Function,
                        Function(ex) True,
                        Function(delay, ct) Task.CompletedTask,
                        Function() 0.5R)
                End Function)

            Assert.Equal(DeadlockRetryHelper.MaxAttempts, attempts)
        End Function

        <Fact>
        Public Async Function ExecuteWithRetryAsync_VoidOverload_Succeeds() As Task
            Dim ran As Boolean = False
            Await DeadlockRetryHelper.ExecuteWithRetryAsync(
                Function(ct)
                    ran = True
                    Return Task.CompletedTask
                End Function,
                CancellationToken.None)
            Assert.True(ran)
        End Function

        <Fact>
        Public Sub IsTransientLockException_HandlesNullAndNonMySqlHierarchy()
            Assert.False(DeadlockRetryHelper.IsTransientLockException(Nothing))
            Assert.False(DeadlockRetryHelper.IsTransientLockException(New InvalidOperationException("outer", New TimeoutException("inner"))))
        End Sub

        <Fact>
        Public Sub DefaultJitterFactor_StaysWithin25PercentBand()
            For i As Integer = 1 To 20
                Dim factor As Double = DeadlockRetryHelper.DefaultJitterFactor()
                Assert.InRange(factor, 0.75R, 1.25R)
            Next
        End Sub

        <Fact>
        Public Async Function ExecuteWithRetryAsync_NullDelegates_ThrowArgumentNullException() As Task
            Dim value As Integer = Await DeadlockRetryHelper.ExecuteWithRetryAsync(Function(ct) Task.FromResult(42), CancellationToken.None)
            Assert.Equal(42, value)

            Await Assert.ThrowsAsync(Of ArgumentNullException)(
                Function() DeadlockRetryHelper.ExecuteWithRetryAsync(CType(Nothing, Func(Of CancellationToken, Task))))
            Await Assert.ThrowsAsync(Of ArgumentNullException)(
                Function() DeadlockRetryHelper.ExecuteWithRetryAsync(Of Integer)(Nothing, Function(ex) False, Function(d, ct) Task.CompletedTask, Function() 1.0R))
            Await Assert.ThrowsAsync(Of ArgumentNullException)(
                Function() DeadlockRetryHelper.ExecuteWithRetryAsync(Of Integer)(Function(ct) Task.FromResult(1), Nothing, Function(d, ct) Task.CompletedTask, Function() 1.0R))
            Await Assert.ThrowsAsync(Of ArgumentNullException)(
                Function() DeadlockRetryHelper.ExecuteWithRetryAsync(Of Integer)(Function(ct) Task.FromResult(1), Function(ex) False, Nothing, Function() 1.0R))
            Await Assert.ThrowsAsync(Of ArgumentNullException)(
                Function() DeadlockRetryHelper.ExecuteWithRetryAsync(Of Integer)(Function(ct) Task.FromResult(1), Function(ex) False, Function(d, ct) Task.CompletedTask, Nothing))
        End Function
    End Class
End Namespace
