Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Threading
Imports MySqlConnector
Imports VISTA.Accounting.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security

Namespace Repositories
    Public NotInheritable Class UserAdministrationStore
        Implements IUserAdministrationStore

        Private ReadOnly _factory As DbConnectionFactory

        Public Sub New(factory As DbConnectionFactory)
            If factory Is Nothing Then Throw New ArgumentNullException(NameOf(factory))
            _factory = factory
        End Sub

        Public Async Function GetAllUsersAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of UserAccountSummaryDto)) Implements IUserAdministrationStore.GetAllUsersAsync
            Dim list As New List(Of UserAccountSummaryDto)()
            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT Id, Username, Role, IsActive, FailedLoginAttempts, LockedUntil, LastPasswordChangeAt, RowVersion " &
                        "FROM Sys_UserAccounts ORDER BY Role ASC, Username ASC;"
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            list.Add(New UserAccountSummaryDto() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .Username = reader.GetString("Username"),
                                .Role = CType(reader.GetInt32Safe("Role"), UserRole),
                                .IsActive = reader.GetBooleanSafe("IsActive"),
                                .FailedLoginAttempts = reader.GetInt32Safe("FailedLoginAttempts"),
                                .LockedUntil = reader.GetNullableUtcDateTime("LockedUntil"),
                                .LastPasswordChangeAt = reader.GetNullableUtcDateTime("LastPasswordChangeAt"),
                                .RowVersion = reader.GetUInt64Safe("RowVersion")
                            })
                        End While
                    End Using
                End Using
            End Using

            Return list
        End Function

        Private Async Function RunInAuditTransactionAsync(Of T)(
            work As Func(Of MySqlConnection, MySqlTransaction, CancellationToken, Task(Of T)),
            ct As CancellationToken) As Task(Of T)

            Try
                Return Await DeadlockRetryHelper.ExecuteWithRetryAsync(
                    Async Function(token As CancellationToken) As Task(Of T)
                        Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(token).ConfigureAwait(False)
                            Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted, token).ConfigureAwait(False)
                                Dim committed As Boolean = False
                                Try
                                    Dim result As T = Await work(conn, tx, token).ConfigureAwait(False)
                                    Await tx.CommitAsync(token).ConfigureAwait(False)
                                    committed = True
                                    Return result
                                Finally
                                    If Not committed Then
                                        Try
                                            tx.Rollback()
                                        Catch
                                        End Try
                                    End If
                                End Try
                            End Using
                        End Using
                    End Function,
                    ct).ConfigureAwait(False)
            Catch ex As MySqlException When DatabaseConstraintHelper.IsSignal45000(ex) OrElse DatabaseConstraintHelper.IsForeignKeyViolation(ex)
                Throw New InvalidOperationException(DatabaseConstraintHelper.TranslateErrorMessage(ex), ex)
            End Try
        End Function

        Public Async Function CreateUserAsync(
            request As SaveUserAccountRequest,
            passwordHash As String,
            Optional activityEntry As ActivityLogEntry = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IUserAdministrationStore.CreateUserAsync

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))

            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
            Dim lastChangeUtc As DateTime? = If(request.ForcePasswordChange, CType(Nothing, DateTime?), nowUtc)

            Return Await RunInAuditTransactionAsync(
                Async Function(conn As MySqlConnection, tx As MySqlTransaction, token As CancellationToken) As Task(Of Integer)
                    Dim newUserId As Integer
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.Transaction = tx
                        cmd.CommandText =
                            "INSERT INTO Sys_UserAccounts " &
                            "(Username, PasswordHash, Role, IsActive, FailedLoginAttempts, LockedUntil, LastPasswordChangeAt, CreatedAt, RowVersion) " &
                            "VALUES (@uname, @hash, @role, @active, 0, NULL, @lastChange, @createdAt, 1); " &
                            "SELECT LAST_INSERT_ID();"
                        cmd.Parameters.AddWithValue("@uname", request.Username.Trim())
                        cmd.Parameters.AddWithValue("@hash", passwordHash)
                        cmd.Parameters.AddWithValue("@role", CInt(request.Role))
                        cmd.Parameters.AddWithValue("@active", If(request.IsActive, 1, 0))
                        AddNullableUtcDateTimeParam(cmd, "@lastChange", lastChangeUtc)
                        AddUtcDateTimeParam(cmd, "@createdAt", nowUtc)

                        newUserId = Convert.ToInt32(Await cmd.ExecuteScalarAsync(token).ConfigureAwait(False), CultureInfo.InvariantCulture)
                    End Using

                    If activityEntry IsNot Nothing Then
                        activityEntry.EntityId = newUserId.ToString(CultureInfo.InvariantCulture)
                        Await ActivityLogWriter.InsertInTransactionAsync(conn, tx, activityEntry, token).ConfigureAwait(False)
                    End If

                    Return newUserId
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function UpdateUserAsync(
            request As SaveUserAccountRequest,
            Optional activityEntry As ActivityLogEntry = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IUserAdministrationStore.UpdateUserAsync

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If Not request.UserId.HasValue OrElse Not request.ExpectedRowVersion.HasValue Then
                Throw New ArgumentException("UserId and ExpectedRowVersion are required for updates.")
            End If

            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
            Return Await RunInAuditTransactionAsync(
                Async Function(conn As MySqlConnection, tx As MySqlTransaction, token As CancellationToken) As Task(Of Integer)
                    Dim affected As Integer
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.Transaction = tx
                        cmd.CommandText =
                            "UPDATE Sys_UserAccounts " &
                            "SET Role = @role, IsActive = @active, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                            "WHERE Id = @id AND RowVersion = @rv;"
                        cmd.Parameters.AddWithValue("@role", CInt(request.Role))
                        cmd.Parameters.AddWithValue("@active", If(request.IsActive, 1, 0))
                        AddUtcDateTimeParam(cmd, "@modAt", nowUtc)
                        cmd.Parameters.AddWithValue("@id", request.UserId.Value)
                        cmd.Parameters.AddWithValue("@rv", request.ExpectedRowVersion.Value)

                        affected = Await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(False)
                    End Using

                    If affected = 1 AndAlso activityEntry IsNot Nothing Then
                        Await ActivityLogWriter.InsertInTransactionAsync(conn, tx, activityEntry, token).ConfigureAwait(False)
                    End If

                    Return affected
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function ResetUserPasswordAsync(
            userId As Integer,
            expectedRowVersion As ULong,
            newPasswordHash As String,
            forcePasswordChange As Boolean,
            Optional activityEntry As ActivityLogEntry = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IUserAdministrationStore.ResetUserPasswordAsync

            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
            Dim lastChangeUtc As DateTime? = If(forcePasswordChange, CType(Nothing, DateTime?), nowUtc)

            Return Await RunInAuditTransactionAsync(
                Async Function(conn As MySqlConnection, tx As MySqlTransaction, token As CancellationToken) As Task(Of Integer)
                    Dim affected As Integer
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.Transaction = tx
                        cmd.CommandText =
                            "UPDATE Sys_UserAccounts " &
                            "SET PasswordHash = @hash, FailedLoginAttempts = 0, LockedUntil = NULL, " &
                            "LastPasswordChangeAt = @lastChange, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                            "WHERE Id = @id AND RowVersion = @rv;"
                        cmd.Parameters.AddWithValue("@hash", newPasswordHash)
                        AddNullableUtcDateTimeParam(cmd, "@lastChange", lastChangeUtc)
                        AddUtcDateTimeParam(cmd, "@modAt", nowUtc)
                        cmd.Parameters.AddWithValue("@id", userId)
                        cmd.Parameters.AddWithValue("@rv", expectedRowVersion)

                        affected = Await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(False)
                    End Using

                    If affected = 1 AndAlso activityEntry IsNot Nothing Then
                        Await ActivityLogWriter.InsertInTransactionAsync(conn, tx, activityEntry, token).ConfigureAwait(False)
                    End If

                    Return affected
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function UnlockUserAsync(
            userId As Integer,
            expectedRowVersion As ULong,
            Optional activityEntry As ActivityLogEntry = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IUserAdministrationStore.UnlockUserAsync

            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
            Return Await RunInAuditTransactionAsync(
                Async Function(conn As MySqlConnection, tx As MySqlTransaction, token As CancellationToken) As Task(Of Integer)
                    Dim affected As Integer
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.Transaction = tx
                        cmd.CommandText =
                            "UPDATE Sys_UserAccounts " &
                            "SET FailedLoginAttempts = 0, LockedUntil = NULL, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                            "WHERE Id = @id AND RowVersion = @rv;"
                        AddUtcDateTimeParam(cmd, "@modAt", nowUtc)
                        cmd.Parameters.AddWithValue("@id", userId)
                        cmd.Parameters.AddWithValue("@rv", expectedRowVersion)

                        affected = Await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(False)
                    End Using

                    If affected = 1 AndAlso activityEntry IsNot Nothing Then
                        Await ActivityLogWriter.InsertInTransactionAsync(conn, tx, activityEntry, token).ConfigureAwait(False)
                    End If

                    Return affected
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function GetRolePermissionsMatrixAsync(
            role As UserRole,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RolePermissionMatrixRowDto)) Implements IUserAdministrationStore.GetRolePermissionsMatrixAsync

            Dim rows As New List(Of RolePermissionMatrixRowDto)()
            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT p.Id AS PermissionId, p.PermissionCode, p.ModuleName, p.DisplayName, p.Description, " &
                        "COALESCE(rp.IsAllowed, 0) AS IsAllowed " &
                        "FROM Sys_Permissions p " &
                        "LEFT JOIN Sys_RolePermissions rp ON rp.PermissionId = p.Id AND rp.Role = @role " &
                        "ORDER BY p.ModuleName ASC, p.Id ASC;"
                    cmd.Parameters.AddWithValue("@role", CInt(role))

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            rows.Add(New RolePermissionMatrixRowDto() With {
                                .Role = role,
                                .PermissionId = reader.GetInt32Safe("PermissionId"),
                                .PermissionCode = reader.GetString("PermissionCode"),
                                .ModuleName = reader.GetString("ModuleName"),
                                .DisplayName = reader.GetString("DisplayName"),
                                .Description = If(reader.GetNullableString("Description"), String.Empty),
                                .IsAllowed = reader.GetBooleanSafe("IsAllowed")
                            })
                        End While
                    End Using
                End Using
            End Using

            Return rows
        End Function

        Public Async Function UpsertRolePermissionsAsync(
            role As UserRole,
            grants As IReadOnlyDictionary(Of Integer, Boolean),
            modifiedBy As String,
            Optional activityEntry As ActivityLogEntry = Nothing,
            Optional ct As CancellationToken = Nothing) As Task Implements IUserAdministrationStore.UpsertRolePermissionsAsync

            If grants Is Nothing OrElse grants.Count = 0 Then Return

            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
            Await RunInAuditTransactionAsync(
                Async Function(conn As MySqlConnection, tx As MySqlTransaction, token As CancellationToken) As Task(Of Integer)
                    For Each kv As KeyValuePair(Of Integer, Boolean) In grants
                        Using cmd As MySqlCommand = conn.CreateCommand()
                            cmd.Transaction = tx
                            cmd.CommandText =
                                "INSERT INTO Sys_RolePermissions (Role, PermissionId, IsAllowed, ModifiedBy, ModifiedAt) " &
                                "VALUES (@role, @pid, @allowed, @modBy, @modAt) " &
                                "ON DUPLICATE KEY UPDATE IsAllowed = VALUES(IsAllowed), ModifiedBy = VALUES(ModifiedBy), ModifiedAt = VALUES(ModifiedAt);"
                            cmd.Parameters.AddWithValue("@role", CInt(role))
                            cmd.Parameters.AddWithValue("@pid", kv.Key)
                            cmd.Parameters.AddWithValue("@allowed", If(kv.Value, 1, 0))
                            cmd.Parameters.AddWithValue("@modBy", modifiedBy)
                            AddUtcDateTimeParam(cmd, "@modAt", nowUtc)
                            Await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(False)
                        End Using
                    Next

                    If grants.Count > 0 AndAlso activityEntry IsNot Nothing Then
                        Await ActivityLogWriter.InsertInTransactionAsync(conn, tx, activityEntry, token).ConfigureAwait(False)
                    End If

                    Return grants.Count
                End Function,
                ct).ConfigureAwait(False)
        End Function
    End Class
End Namespace
