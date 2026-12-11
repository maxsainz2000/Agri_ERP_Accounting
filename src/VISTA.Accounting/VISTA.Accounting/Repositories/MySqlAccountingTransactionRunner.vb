Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports MySqlConnector
Imports VISTA.Accounting.Domain
Imports VISTA.Shared.Data

Namespace Repositories
    Friend NotInheritable Class MySqlAccountingTransaction
        Implements IAccountingTransaction

        Public ReadOnly Property Connection As MySqlConnection
        Public ReadOnly Property Transaction As MySqlTransaction

        Public Sub New(connection As MySqlConnection, transaction As MySqlTransaction)
            Me.Connection = connection
            Me.Transaction = transaction
        End Sub

        Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
            Return New ValueTask(DisposeCoreAsync())
        End Function

        Private Async Function DisposeCoreAsync() As Task
            Await Transaction.DisposeAsync().ConfigureAwait(False)
            Await Connection.DisposeAsync().ConfigureAwait(False)
        End Function
    End Class

    Friend Module AccountingSqlHelper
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

        Public Function UnwrapTransaction(tx As IAccountingTransaction) As MySqlAccountingTransaction
            If tx Is Nothing Then Return Nothing
            Dim mysqlTx As MySqlAccountingTransaction = TryCast(tx, MySqlAccountingTransaction)
            If mysqlTx Is Nothing Then
                Throw New ArgumentException("Invalid transaction instance for MySQL store.", NameOf(tx))
            End If
            Return mysqlTx
        End Function

        Public Sub AddUtcDateTimeParam(cmd As MySqlCommand, name As String, value As DateTime)
            Dim param As MySqlParameter = cmd.Parameters.Add(name, MySqlDbType.DateTime)
            param.Value = AccountingDateNormalization.EnsureUtc(value)
        End Sub

        Public Sub AddNullableUtcDateTimeParam(cmd As MySqlCommand, name As String, value As DateTime?)
            Dim param As MySqlParameter = cmd.Parameters.Add(name, MySqlDbType.DateTime)
            param.Value = If(value.HasValue, CObj(AccountingDateNormalization.EnsureUtc(value.Value)), DBNull.Value)
        End Sub
    End Module

    Public NotInheritable Class MySqlAccountingTransactionRunner
        Implements IAccountingTransactionRunner

        Private ReadOnly _factory As DbConnectionFactory

        Public Sub New(factory As DbConnectionFactory)
            If factory Is Nothing Then Throw New ArgumentNullException(NameOf(factory))
            _factory = factory
        End Sub

        Public Async Function RunInTransactionAsync(Of T)(
            work As Func(Of IAccountingTransaction, CancellationToken, Task(Of T)),
            Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IAccountingTransactionRunner.RunInTransactionAsync

            If work Is Nothing Then Throw New ArgumentNullException(NameOf(work))

            Try
                Return Await DeadlockRetryHelper.ExecuteWithRetryAsync(
                    Async Function(token As CancellationToken) As Task(Of T)
                        Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(token).ConfigureAwait(False)
                            Using mysqlTx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted, token).ConfigureAwait(False)
                                Dim wrapper As New MySqlAccountingTransaction(conn, mysqlTx)
                                Dim committed As Boolean = False
                                Try
                                    Dim result As T = Await work(wrapper, token).ConfigureAwait(False)
                                    Await mysqlTx.CommitAsync(token).ConfigureAwait(False)
                                    committed = True
                                    Return result
                                Finally
                                    If Not committed Then
                                        Try
                                            mysqlTx.Rollback()
                                        Catch
                                        End Try
                                    End If
                                End Try
                            End Using
                        End Using
                    End Function,
                    ct).ConfigureAwait(False)
            Catch ex As MySqlException When DatabaseConstraintHelper.IsSignal45000(ex) OrElse DatabaseConstraintHelper.IsForeignKeyViolation(ex) OrElse DatabaseConstraintHelper.IsDuplicateKey(ex) OrElse DeadlockRetryHelper.IsTransientLockException(ex)
                Throw New InvalidOperationException(DatabaseConstraintHelper.TranslateErrorMessage(ex), ex)
            End Try
        End Function

        Public Function RunInTransactionAsync(
            work As Func(Of IAccountingTransaction, CancellationToken, Task),
            Optional ct As CancellationToken = Nothing) As Task Implements IAccountingTransactionRunner.RunInTransactionAsync

            If work Is Nothing Then Throw New ArgumentNullException(NameOf(work))

            Return RunInTransactionAsync(
                Async Function(tx As IAccountingTransaction, token As CancellationToken) As Task(Of Boolean)
                    Await work(tx, token).ConfigureAwait(False)
                    Return True
                End Function,
                ct)
        End Function
    End Class
End Namespace
