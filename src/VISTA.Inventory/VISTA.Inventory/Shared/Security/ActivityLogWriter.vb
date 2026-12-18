Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Diagnostics
Imports System.Threading
Imports System.Threading.Tasks
Imports MySqlConnector
Imports VISTA.Shared.Data

Namespace Global.VISTA.Shared.Security
    Public Module ActivityActionTypes
        Public Const LOGIN_SUCCESS As String = "LOGIN_SUCCESS"
        Public Const LOGIN_FAILED As String = "LOGIN_FAILED"
        Public Const LOGIN_LOCKED As String = "LOGIN_LOCKED"
        Public Const LOGIN_DENIED_ROLE As String = "LOGIN_DENIED_ROLE"
        Public Const LOGOUT As String = "LOGOUT"
        Public Const PASSWORD_CHANGED As String = "PASSWORD_CHANGED"
        Public Const MANAGER_OVERRIDE_SUCCESS As String = "MANAGER_OVERRIDE_SUCCESS"
        Public Const MANAGER_OVERRIDE_FAILED As String = "MANAGER_OVERRIDE_FAILED"
        Public Const USER_CREATED As String = "USER_CREATED"
        Public Const USER_UPDATED As String = "USER_UPDATED"
        Public Const USER_PASSWORD_RESET As String = "USER_PASSWORD_RESET"
        Public Const USER_UNLOCKED As String = "USER_UNLOCKED"
        Public Const ROLE_PERMISSIONS_UPDATED As String = "ROLE_PERMISSIONS_UPDATED"
        Public Const VAT_CONFIG_UPDATED As String = "VAT_CONFIG_UPDATED"
        Public Const DB_BACKUP As String = "DB_BACKUP"
        Public Const PO_SUBMITTED As String = "PO_SUBMITTED"
        Public Const PO_RECEIVED As String = "PO_RECEIVED"
        Public Const PO_CANCELLED As String = "PO_CANCELLED"
        Public Const VENDOR_RETURN_POSTED As String = "VENDOR_RETURN_POSTED"
        Public Const RESTOCK_REQUESTED As String = "RESTOCK_REQUESTED"
        Public Const RESTOCK_REQUEST_RESOLVED As String = "RESTOCK_REQUEST_RESOLVED"
        Public Const SHRINKAGE_RECORDED As String = "SHRINKAGE_RECORDED"
        Public Const INVENTORY_AUDIT_POSTED As String = "INVENTORY_AUDIT_POSTED"
        Public Const POS_CHECKOUT As String = "POS_CHECKOUT"
        Public Const POS_RETURN As String = "POS_RETURN"
        Public Const POS_VOID As String = "POS_VOID"
        Public Const GL_ADJUSTING_POSTED As String = "GL_ADJUSTING_POSTED"
        Public Const GL_REVERSAL_POSTED As String = "GL_REVERSAL_POSTED"
        Public Const GL_OPENING_POSTED As String = "GL_OPENING_POSTED"
        Public Const TAX_REMITTANCE_POSTED As String = "TAX_REMITTANCE_POSTED"
        Public Const EXPENSE_POSTED As String = "EXPENSE_POSTED"
        Public Const PERIOD_CLOSED As String = "PERIOD_CLOSED"
        Public Const FISCAL_YEAR_CLOSED As String = "FISCAL_YEAR_CLOSED"
        Public Const VAT_RETURN_FILED As String = "VAT_RETURN_FILED"
        Public Const VAT_RETURN_AMENDED As String = "VAT_RETURN_AMENDED"
    End Module

    Public NotInheritable Class ActivityLogEntry
        Public Property SourceApp As String = "VISTA"
        Public Property UserId As Integer?
        Public Property Username As String = String.Empty
        Public Property UserRole As Integer?
        Public Property ActionType As String = String.Empty
        Public Property EntityType As String = Nothing
        Public Property EntityId As String = Nothing
        Public Property Summary As String = String.Empty
        Public Property MachineName As String = Environment.MachineName
        Public Property OccurredAtUtc As DateTime = ManilaBusinessClock.UtcNow()
        Public Property IsSuccess As Boolean = True
    End Class

    ''' <summary>
    ''' Append-only Sys_ActivityLogs writer supporting best-effort autocommit and atomic transactional inserts.
    ''' </summary>
    Public Module ActivityLogWriter
        Private Const InsertSql As String =
            "INSERT INTO Sys_ActivityLogs " &
            "(OccurredAt, SourceApp, UserId, Username, UserRole, ActionType, EntityType, EntityId, Summary, MachineName, IsSuccess) " &
            "VALUES (@occurredAt, @sourceApp, @userId, @username, @userRole, @actionType, @entityType, @entityId, @summary, @machineName, @isSuccess);"

        Friend Function Clamp(value As String, maxLength As Integer, Optional allowNull As Boolean = False) As String
            If value Is Nothing Then
                Return If(allowNull, Nothing, String.Empty)
            End If

            Dim trimmed As String = value.Trim()
            If allowNull AndAlso trimmed.Length = 0 Then
                Return Nothing
            End If

            If trimmed.Length <= maxLength Then
                Return trimmed
            End If

            Return trimmed.Substring(0, maxLength)
        End Function

        Public Async Function WriteAutocommitAsync(
            factory As DbConnectionFactory,
            entry As ActivityLogEntry,
            Optional ct As CancellationToken = Nothing) As Task

            If factory Is Nothing OrElse entry Is Nothing Then Return

            Try
                Using connection As MySqlConnection = Await factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Await ExecuteInsertAsync(connection, Nothing, entry, ct).ConfigureAwait(False)
                End Using
            Catch ex As Exception
                Trace.WriteLine($"[ActivityLogWriter] Autocommit write skipped: {ex.Message}")
            End Try
        End Function

        Public Async Function WriteAutocommitAsync(
            connection As MySqlConnection,
            entry As ActivityLogEntry,
            Optional ct As CancellationToken = Nothing) As Task

            If connection Is Nothing OrElse entry Is Nothing Then Return

            Try
                Await ExecuteInsertAsync(connection, Nothing, entry, ct).ConfigureAwait(False)
            Catch ex As Exception
                Trace.WriteLine($"[ActivityLogWriter] Connection write skipped: {ex.Message}")
            End Try
        End Function

        Public Async Function InsertInTransactionAsync(
            connection As MySqlConnection,
            transaction As MySqlTransaction,
            entry As ActivityLogEntry,
            Optional ct As CancellationToken = Nothing) As Task

            If connection Is Nothing Then Throw New ArgumentNullException(NameOf(connection))
            If transaction Is Nothing Then Throw New ArgumentNullException(NameOf(transaction))
            If entry Is Nothing Then Throw New ArgumentNullException(NameOf(entry))

            Await ExecuteInsertAsync(connection, transaction, entry, ct).ConfigureAwait(False)
        End Function

        Private Async Function ExecuteInsertAsync(
            connection As MySqlConnection,
            transaction As MySqlTransaction,
            entry As ActivityLogEntry,
            ct As CancellationToken) As Task

            Dim occurredAtUtc As DateTime = entry.OccurredAtUtc
            If occurredAtUtc.Kind = DateTimeKind.Local Then
                occurredAtUtc = occurredAtUtc.ToUniversalTime()
            ElseIf occurredAtUtc.Kind = DateTimeKind.Unspecified Then
                occurredAtUtc = DateTime.SpecifyKind(occurredAtUtc, DateTimeKind.Utc)
            End If

            Using cmd As MySqlCommand = connection.CreateCommand()
                cmd.Transaction = transaction
                cmd.CommandText = InsertSql
                cmd.Parameters.AddWithValue("@occurredAt", occurredAtUtc)
                cmd.Parameters.AddWithValue("@sourceApp", Clamp(If(String.IsNullOrWhiteSpace(entry.SourceApp), "VISTA", entry.SourceApp), 32))
                cmd.Parameters.AddWithValue("@userId", If(entry.UserId.HasValue, CObj(entry.UserId.Value), DBNull.Value))
                cmd.Parameters.AddWithValue("@username", Clamp(entry.Username, 64))
                cmd.Parameters.AddWithValue("@userRole", If(entry.UserRole.HasValue, CObj(entry.UserRole.Value), DBNull.Value))
                cmd.Parameters.AddWithValue("@actionType", Clamp(entry.ActionType, 64))
                Dim entityTypeVal As String = Clamp(entry.EntityType, 64, True)
                Dim entityIdVal As String = Clamp(entry.EntityId, 64, True)
                cmd.Parameters.AddWithValue("@entityType", If(entityTypeVal IsNot Nothing, CObj(entityTypeVal), DBNull.Value))
                cmd.Parameters.AddWithValue("@entityId", If(entityIdVal IsNot Nothing, CObj(entityIdVal), DBNull.Value))
                cmd.Parameters.AddWithValue("@summary", Clamp(entry.Summary, 500))
                cmd.Parameters.AddWithValue("@machineName", Clamp(If(String.IsNullOrWhiteSpace(entry.MachineName), Environment.MachineName, entry.MachineName), 128))
                cmd.Parameters.AddWithValue("@isSuccess", If(entry.IsSuccess, 1, 0))
                Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function
    End Module
End Namespace
