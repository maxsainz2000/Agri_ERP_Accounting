Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports MySqlConnector
Imports VISTA.PointOfSale.Domain
Imports VISTA.Shared.Data

Namespace Repositories
    Friend NotInheritable Class MySqlPosTransaction
        Implements IPosTransaction, IDisposable

        Public ReadOnly Property Connection As MySqlConnection
        Public ReadOnly Property Transaction As MySqlTransaction

        Public Sub New(connection As MySqlConnection, transaction As MySqlTransaction)
            Me.Connection = connection
            Me.Transaction = transaction
        End Sub

        Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
            Return New ValueTask(DisposeInternalAsync())
        End Function

        Public Sub Dispose() Implements IDisposable.Dispose
            Transaction.Dispose()
            Connection.Dispose()
        End Sub

        Private Async Function DisposeInternalAsync() As Task
            Await Transaction.DisposeAsync().ConfigureAwait(False)
            Await Connection.DisposeAsync().ConfigureAwait(False)
        End Function
    End Class

    Friend Module PosStoreSqlHelper
        Public Function UnwrapTransaction(tx As IPosTransaction) As MySqlPosTransaction
            Dim mysqlTx As MySqlPosTransaction = TryCast(tx, MySqlPosTransaction)
            If mysqlTx Is Nothing Then
                Throw New ArgumentException("A valid MySqlPosTransaction is required.", NameOf(tx))
            End If

            Return mysqlTx
        End Function

        Public Function ToDbValue(value As Object) As Object
            Return If(value Is Nothing, DBNull.Value, value)
        End Function

        Public Function LockClause(lockMode As RowLockMode) As String
            Select Case lockMode
                Case RowLockMode.Share
                    Return " LOCK IN SHARE MODE"
                Case RowLockMode.ForUpdate
                    Return " FOR UPDATE"
                Case Else
                    Return String.Empty
            End Select
        End Function

        Public Function EscapeLikePattern(raw As String) As String
            If String.IsNullOrEmpty(raw) Then Return String.Empty
            Return raw.Replace("\", "\\", StringComparison.Ordinal).
                       Replace("%", "\%", StringComparison.Ordinal).
                       Replace("_", "\_", StringComparison.Ordinal)
        End Function

        Public Function IsTranslatableConstraintException(ex As MySqlException) As Boolean
            If ex Is Nothing Then Return False
            Return DatabaseConstraintHelper.IsDuplicateKey(ex) OrElse
                   DatabaseConstraintHelper.IsForeignKeyViolation(ex) OrElse
                   DatabaseConstraintHelper.IsSignal45000(ex)
        End Function

        Public Function TranslateConstraintException(ex As MySqlException) As InvalidOperationException
            Return New InvalidOperationException(DatabaseConstraintHelper.TranslateErrorMessage(ex), ex)
        End Function
    End Module

    Public NotInheritable Class MySqlPosTransactionRunner
        Implements IPosTransactionRunner

        Private ReadOnly _connectionFactory As DbConnectionFactory

        Public Sub New(connectionFactory As DbConnectionFactory)
            If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
            _connectionFactory = connectionFactory
        End Sub

        Public Async Function RunInTransactionAsync(Of T)(
            work As Func(Of IPosTransaction, CancellationToken, Task(Of T)),
            Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IPosTransactionRunner.RunInTransactionAsync

            If work Is Nothing Then Throw New ArgumentNullException(NameOf(work))

            Try
                Return Await DeadlockRetryHelper.ExecuteWithRetryAsync(
                    Async Function(attemptCt As CancellationToken) As Task(Of T)
                        Dim conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(attemptCt).ConfigureAwait(False)
                        Dim tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted, attemptCt).ConfigureAwait(False)
                        Using wrapper As New MySqlPosTransaction(conn, tx)
                            Dim captured As ExceptionDispatchInfo = Nothing
                            Try
                                Dim result As T = Await work(wrapper, attemptCt).ConfigureAwait(False)
                                Await tx.CommitAsync(attemptCt).ConfigureAwait(False)
                                Return result
                            Catch ex As Exception
                                captured = ExceptionDispatchInfo.Capture(ex)
                            End Try

                            Try
                                Await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(False)
                            Catch
                            End Try

                            Dim sqlEx As MySqlException = TryCast(captured.SourceException, MySqlException)
                            If sqlEx IsNot Nothing AndAlso PosStoreSqlHelper.IsTranslatableConstraintException(sqlEx) Then
                                Throw PosStoreSqlHelper.TranslateConstraintException(sqlEx)
                            End If

                            captured.Throw()
                            Throw New InvalidOperationException("Unreachable")
                        End Using
                    End Function,
                    ct).ConfigureAwait(False)
            Catch ex As MySqlException When DeadlockRetryHelper.IsTransientLockException(ex)
                Throw New InvalidOperationException(DatabaseConstraintHelper.TranslateErrorMessage(ex), ex)
            End Try
        End Function

        Public Function RunInTransactionAsync(
            work As Func(Of IPosTransaction, CancellationToken, Task),
            Optional ct As CancellationToken = Nothing) As Task Implements IPosTransactionRunner.RunInTransactionAsync

            If work Is Nothing Then Throw New ArgumentNullException(NameOf(work))

            Return RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of Boolean)
                    Await work(tx, attemptCt).ConfigureAwait(False)
                    Return True
                End Function,
                ct)
        End Function
    End Class
End Namespace
