Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports System.Threading.Tasks
Imports MySqlConnector
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums

Namespace Global.VISTA.Shared.Security
    Public NotInheritable Class AuthResult
        Public ReadOnly Property Succeeded As Boolean
        Public ReadOnly Property RequiresPasswordChange As Boolean
        Public ReadOnly Property UserId As Integer
        Public ReadOnly Property Username As String
        Public ReadOnly Property Role As UserRole
        Public ReadOnly Property Permissions As IReadOnlyList(Of String)
        Public ReadOnly Property IsLockedOut As Boolean
        Public ReadOnly Property ErrorMessage As String

        Public Sub New(
            succeeded As Boolean,
            requiresPasswordChange As Boolean,
            userId As Integer,
            username As String,
            role As UserRole,
            permissions As IReadOnlyList(Of String),
            isLockedOut As Boolean,
            errorMessage As String)

            Me.Succeeded = succeeded
            Me.RequiresPasswordChange = requiresPasswordChange
            Me.UserId = userId
            Me.Username = username
            Me.Role = role
            Me.Permissions = permissions
            Me.IsLockedOut = isLockedOut
            Me.ErrorMessage = errorMessage
        End Sub

        Public Shared Function Failure(message As String, Optional isLockedOut As Boolean = False) As AuthResult
            Return New AuthResult(False, False, 0, String.Empty, Nothing, Array.Empty(Of String)(), isLockedOut, message)
        End Function
    End Class

    Public NotInheritable Class OverrideAuthResult
        Public ReadOnly Property Authorized As Boolean
        Public ReadOnly Property ManagerUsername As String
        Public ReadOnly Property ManagerRole As UserRole
        Public ReadOnly Property IsLockedOut As Boolean
        Public ReadOnly Property ErrorMessage As String

        Public Sub New(authorized As Boolean, managerUsername As String, managerRole As UserRole, isLockedOut As Boolean, errorMessage As String)
            Me.Authorized = authorized
            Me.ManagerUsername = managerUsername
            Me.ManagerRole = managerRole
            Me.IsLockedOut = isLockedOut
            Me.ErrorMessage = errorMessage
        End Sub

        Public Shared Function Denied(message As String, Optional isLockedOut As Boolean = False) As OverrideAuthResult
            Return New OverrideAuthResult(False, String.Empty, Nothing, isLockedOut, message)
        End Function
    End Class

    ''' <summary>
    ''' Authenticates Sys_UserAccounts with Argon2id, lockouts, DB-backed permissions, and Manager overrides.
    ''' </summary>
    Public NotInheritable Class AuthenticationService
        Public Const MaxFailedAttempts As Integer = 5
        Public Const LockoutMinutes As Integer = 15

        Private ReadOnly _connectionFactory As DbConnectionFactory

        Public Sub New(connectionFactory As DbConnectionFactory)
            If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
            _connectionFactory = connectionFactory
        End Sub

        Public Async Function AuthenticateAsync(
            username As String,
            password As String,
            Optional allowedRoles As IReadOnlyCollection(Of UserRole) = Nothing,
            Optional cancellationToken As CancellationToken = Nothing,
            Optional sourceApp As String = "VISTA") As Task(Of AuthResult)

            If String.IsNullOrWhiteSpace(username) OrElse String.IsNullOrEmpty(password) Then
                Return AuthResult.Failure("Username and password are required.")
            End If

            Dim trimmedUsername As String = username.Trim()
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Using connection As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(False)
                Dim userId As Integer = 0
                Dim dbUsername As String = String.Empty
                Dim passwordHash As String = String.Empty
                Dim roleValue As Integer = 0
                Dim isActive As Boolean = False
                Dim failedAttempts As Integer = 0
                Dim lockedUntil As DateTime? = Nothing
                Dim lastPasswordChangeAt As DateTime? = Nothing
                Dim found As Boolean = False

                Using cmd As MySqlCommand = connection.CreateCommand()
                    cmd.CommandText =
                        "SELECT Id, Username, PasswordHash, Role, IsActive, FailedLoginAttempts, LockedUntil, LastPasswordChangeAt " &
                        "FROM Sys_UserAccounts WHERE Username = @username LIMIT 1;"
                    cmd.Parameters.AddWithValue("@username", trimmedUsername)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(False)
                        If Await reader.ReadAsync(cancellationToken).ConfigureAwait(False) Then
                            found = True
                            userId = reader.GetInt32Safe("Id")
                            dbUsername = If(reader.GetNullableString("Username"), trimmedUsername)
                            passwordHash = If(reader.GetNullableString("PasswordHash"), String.Empty)
                            roleValue = reader.GetInt32Safe("Role")
                            isActive = reader.GetBooleanSafe("IsActive")
                            failedAttempts = reader.GetInt32Safe("FailedLoginAttempts")
                            lockedUntil = reader.GetNullableUtcDateTime("LockedUntil")
                            lastPasswordChangeAt = reader.GetNullableUtcDateTime("LastPasswordChangeAt")
                        End If
                    End Using
                End Using

                If Not found Then
                    Await ActivityLogWriter.WriteAutocommitAsync(
                        connection,
                        New ActivityLogEntry() With {
                            .SourceApp = sourceApp,
                            .Username = trimmedUsername,
                            .ActionType = ActivityActionTypes.LOGIN_FAILED,
                            .Summary = "Sign-in failed: unknown username.",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = False
                        },
                        cancellationToken).ConfigureAwait(False)
                    Return AuthResult.Failure("Invalid username or password.")
                End If

                If Not isActive Then
                    Await ActivityLogWriter.WriteAutocommitAsync(
                        connection,
                        New ActivityLogEntry() With {
                            .SourceApp = sourceApp,
                            .UserId = userId,
                            .Username = dbUsername,
                            .UserRole = roleValue,
                            .ActionType = ActivityActionTypes.LOGIN_FAILED,
                            .Summary = "Sign-in failed: account deactivated.",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = False
                        },
                        cancellationToken).ConfigureAwait(False)
                    Return AuthResult.Failure("This user account is deactivated. Contact your SuperAdmin.")
                End If

                If lockedUntil.HasValue AndAlso lockedUntil.Value > utcNow Then
                    Dim minutesLeft As Integer = Math.Max(1, CInt(Math.Ceiling((lockedUntil.Value - utcNow).TotalMinutes)))
                    Await ActivityLogWriter.WriteAutocommitAsync(
                        connection,
                        New ActivityLogEntry() With {
                            .SourceApp = sourceApp,
                            .UserId = userId,
                            .Username = dbUsername,
                            .UserRole = roleValue,
                            .ActionType = ActivityActionTypes.LOGIN_LOCKED,
                            .Summary = $"Sign-in blocked: account locked ({minutesLeft} minute(s) remaining).",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = False
                        },
                        cancellationToken).ConfigureAwait(False)
                    Return AuthResult.Failure($"Account is locked. Try again in {minutesLeft} minute(s).", True)
                End If

                If Not Argon2PasswordHasher.VerifyPassword(password, passwordHash) Then
                    Dim nextFailed As Integer = failedAttempts + 1
                    Dim newLockUntil As DateTime? = If(nextFailed >= MaxFailedAttempts, utcNow.AddMinutes(LockoutMinutes), CType(Nothing, DateTime?))
                    Await RecordFailedLoginAsync(connection, userId, newLockUntil, utcNow, cancellationToken).ConfigureAwait(False)

                    If newLockUntil.HasValue Then
                        Await ActivityLogWriter.WriteAutocommitAsync(
                            connection,
                            New ActivityLogEntry() With {
                                .SourceApp = sourceApp,
                                .UserId = userId,
                                .Username = dbUsername,
                                .UserRole = roleValue,
                                .ActionType = ActivityActionTypes.LOGIN_LOCKED,
                                .Summary = $"Account locked for {LockoutMinutes} minutes after {nextFailed} failed attempts.",
                                .OccurredAtUtc = utcNow,
                                .IsSuccess = False
                            },
                            cancellationToken).ConfigureAwait(False)
                        Return AuthResult.Failure($"Too many failed attempts. Account locked for {LockoutMinutes} minutes.", True)
                    End If

                    Await ActivityLogWriter.WriteAutocommitAsync(
                        connection,
                        New ActivityLogEntry() With {
                            .SourceApp = sourceApp,
                            .UserId = userId,
                            .Username = dbUsername,
                            .UserRole = roleValue,
                            .ActionType = ActivityActionTypes.LOGIN_FAILED,
                            .Summary = $"Sign-in failed: incorrect password (attempt {nextFailed}/{MaxFailedAttempts}).",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = False
                        },
                        cancellationToken).ConfigureAwait(False)
                    Return AuthResult.Failure("Invalid username or password.")
                End If

                If failedAttempts > 0 OrElse lockedUntil.HasValue Then
                    Await ResetFailedLoginsAsync(connection, userId, utcNow, cancellationToken).ConfigureAwait(False)
                End If

                If Not System.Enum.IsDefined(GetType(UserRole), roleValue) Then
                    SessionContext.ClearSession()
                    Await ActivityLogWriter.WriteAutocommitAsync(
                        connection,
                        New ActivityLogEntry() With {
                            .SourceApp = sourceApp,
                            .UserId = userId,
                            .Username = dbUsername,
                            .UserRole = roleValue,
                            .ActionType = ActivityActionTypes.LOGIN_DENIED_ROLE,
                            .Summary = $"Sign-in denied: unrecognized role {roleValue}.",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = False
                        },
                        cancellationToken).ConfigureAwait(False)
                    Return AuthResult.Failure("User account has an unrecognized role.")
                End If

                Dim role As UserRole = CType(roleValue, UserRole)
                If allowedRoles IsNot Nothing AndAlso allowedRoles.Count > 0 AndAlso Not allowedRoles.Contains(role) Then
                    SessionContext.ClearSession()
                    Await ActivityLogWriter.WriteAutocommitAsync(
                        connection,
                        New ActivityLogEntry() With {
                            .SourceApp = sourceApp,
                            .UserId = userId,
                            .Username = dbUsername,
                            .UserRole = roleValue,
                            .ActionType = ActivityActionTypes.LOGIN_DENIED_ROLE,
                            .Summary = $"Sign-in denied: role '{role}' is not permitted for {sourceApp}.",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = False
                        },
                        cancellationToken).ConfigureAwait(False)
                    Return AuthResult.Failure($"Role '{role}' is not permitted to sign into this application.")
                End If

                Dim permissions As List(Of String) = Await LoadRolePermissionsAsync(connection, roleValue, cancellationToken).ConfigureAwait(False)
                SessionContext.InitializeSession(userId, dbUsername, role, permissions)

                Dim requiresRotation As Boolean = Not lastPasswordChangeAt.HasValue
                Await ActivityLogWriter.WriteAutocommitAsync(
                    connection,
                    New ActivityLogEntry() With {
                        .SourceApp = sourceApp,
                        .UserId = userId,
                        .Username = dbUsername,
                        .UserRole = roleValue,
                        .ActionType = ActivityActionTypes.LOGIN_SUCCESS,
                        .Summary = If(requiresRotation, "Authenticated; password rotation required", "Authenticated successfully."),
                        .OccurredAtUtc = utcNow,
                        .IsSuccess = True
                    },
                    cancellationToken).ConfigureAwait(False)
                Return New AuthResult(True, requiresRotation, userId, dbUsername, role, permissions, False, String.Empty)
            End Using
        End Function

        Public Async Function ChangePasswordAsync(
            username As String,
            currentPassword As String,
            newPassword As String,
            Optional cancellationToken As CancellationToken = Nothing,
            Optional sourceApp As String = "VISTA") As Task(Of AuthResult)

            If String.IsNullOrWhiteSpace(username) Then
                Return AuthResult.Failure("Username is required.")
            End If

            Dim policy = Argon2PasswordHasher.ValidatePasswordPolicy(newPassword, currentPassword)
            If Not policy.IsValid Then
                Return AuthResult.Failure(policy.ErrorMessage)
            End If

            Dim trimmedUsername As String = username.Trim()
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Using connection As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(False)
                Dim userId As Integer = 0
                Dim dbUsername As String = String.Empty
                Dim passwordHash As String = String.Empty
                Dim roleValue As Integer = 0
                Dim isActive As Boolean = False
                Dim rowVersion As ULong = 0UL
                Dim found As Boolean = False

                Using cmd As MySqlCommand = connection.CreateCommand()
                    cmd.CommandText =
                        "SELECT Id, Username, PasswordHash, Role, IsActive, RowVersion " &
                        "FROM Sys_UserAccounts WHERE Username = @username LIMIT 1;"
                    cmd.Parameters.AddWithValue("@username", trimmedUsername)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(False)
                        If Await reader.ReadAsync(cancellationToken).ConfigureAwait(False) Then
                            found = True
                            userId = reader.GetInt32Safe("Id")
                            dbUsername = If(reader.GetNullableString("Username"), trimmedUsername)
                            passwordHash = If(reader.GetNullableString("PasswordHash"), String.Empty)
                            roleValue = reader.GetInt32Safe("Role")
                            isActive = reader.GetBooleanSafe("IsActive")
                            rowVersion = reader.GetUInt64Safe("RowVersion")
                        End If
                    End Using
                End Using

                If Not found OrElse Not isActive Then
                    Return AuthResult.Failure("User account is unavailable.")
                End If

                If Not Argon2PasswordHasher.VerifyPassword(currentPassword, passwordHash) Then
                    Return AuthResult.Failure("Current password is incorrect.")
                End If

                Dim nextHash As String = Argon2PasswordHasher.HashPassword(newPassword)

                Using updateCmd As MySqlCommand = connection.CreateCommand()
                    updateCmd.CommandText =
                        "UPDATE Sys_UserAccounts " &
                        "SET PasswordHash = @passwordHash, LastPasswordChangeAt = @utcNow, ModifiedAt = @utcNow, " &
                        "FailedLoginAttempts = 0, LockedUntil = NULL, RowVersion = RowVersion + 1 " &
                        "WHERE Id = @id AND RowVersion = @expectedRowVersion;"
                    updateCmd.Parameters.AddWithValue("@passwordHash", nextHash)
                    updateCmd.Parameters.AddWithValue("@utcNow", utcNow)
                    updateCmd.Parameters.AddWithValue("@id", userId)
                    updateCmd.Parameters.AddWithValue("@expectedRowVersion", rowVersion)

                    Dim affected As Integer = Await updateCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Sys_UserAccounts", userId.ToString())
                    End If
                End Using

                Dim role As UserRole = CType(roleValue, UserRole)
                Dim permissions As List(Of String) = Await LoadRolePermissionsAsync(connection, roleValue, cancellationToken).ConfigureAwait(False)
                SessionContext.InitializeSession(userId, dbUsername, role, permissions)
                Await ActivityLogWriter.WriteAutocommitAsync(
                    connection,
                    New ActivityLogEntry() With {
                        .SourceApp = sourceApp,
                        .UserId = userId,
                        .Username = dbUsername,
                        .UserRole = roleValue,
                        .ActionType = ActivityActionTypes.PASSWORD_CHANGED,
                        .EntityType = "Sys_UserAccounts",
                        .EntityId = userId.ToString(),
                        .Summary = "User rotated/changed account password.",
                        .OccurredAtUtc = utcNow,
                        .IsSuccess = True
                    },
                    cancellationToken).ConfigureAwait(False)
                Return New AuthResult(True, False, userId, dbUsername, role, permissions, False, String.Empty)
            End Using
        End Function

        Public Async Function VerifyManagerOverrideAsync(
            username As String,
            password As String,
            Optional cancellationToken As CancellationToken = Nothing,
            Optional sourceApp As String = "VISTA") As Task(Of OverrideAuthResult)

            If String.IsNullOrWhiteSpace(username) OrElse String.IsNullOrEmpty(password) Then
                Return OverrideAuthResult.Denied("Manager username and password are required.")
            End If

            Dim trimmedUsername As String = username.Trim()
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Using connection As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(False)
                Dim userId As Integer = 0
                Dim dbUsername As String = String.Empty
                Dim passwordHash As String = String.Empty
                Dim roleValue As Integer = 0
                Dim isActive As Boolean = False
                Dim failedAttempts As Integer = 0
                Dim lockedUntil As DateTime? = Nothing
                Dim lastPasswordChangeAt As DateTime? = Nothing
                Dim found As Boolean = False

                Using cmd As MySqlCommand = connection.CreateCommand()
                    cmd.CommandText =
                        "SELECT Id, Username, PasswordHash, Role, IsActive, FailedLoginAttempts, LockedUntil, LastPasswordChangeAt " &
                        "FROM Sys_UserAccounts WHERE Username = @username LIMIT 1;"
                    cmd.Parameters.AddWithValue("@username", trimmedUsername)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(False)
                        If Await reader.ReadAsync(cancellationToken).ConfigureAwait(False) Then
                            found = True
                            userId = reader.GetInt32Safe("Id")
                            dbUsername = If(reader.GetNullableString("Username"), trimmedUsername)
                            passwordHash = If(reader.GetNullableString("PasswordHash"), String.Empty)
                            roleValue = reader.GetInt32Safe("Role")
                            isActive = reader.GetBooleanSafe("IsActive")
                            failedAttempts = reader.GetInt32Safe("FailedLoginAttempts")
                            lockedUntil = reader.GetNullableUtcDateTime("LockedUntil")
                            lastPasswordChangeAt = reader.GetNullableUtcDateTime("LastPasswordChangeAt")
                        End If
                    End Using
                End Using

                If Not found OrElse Not isActive Then
                    Await ActivityLogWriter.WriteAutocommitAsync(
                        connection,
                        New ActivityLogEntry() With {
                            .SourceApp = sourceApp,
                            .UserId = If(found, CType(userId, Integer?), Nothing),
                            .Username = If(found, dbUsername, trimmedUsername),
                            .UserRole = If(found, CType(roleValue, Integer?), Nothing),
                            .ActionType = ActivityActionTypes.MANAGER_OVERRIDE_FAILED,
                            .Summary = "Manager override denied: unknown or inactive account.",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = False
                        },
                        cancellationToken).ConfigureAwait(False)
                    Return OverrideAuthResult.Denied("Manager authorization failed.")
                End If

                If roleValue <> CInt(UserRole.Manager) AndAlso roleValue <> CInt(UserRole.SuperAdmin) Then
                    Await ActivityLogWriter.WriteAutocommitAsync(
                        connection,
                        New ActivityLogEntry() With {
                            .SourceApp = sourceApp,
                            .UserId = userId,
                            .Username = dbUsername,
                            .UserRole = roleValue,
                            .ActionType = ActivityActionTypes.MANAGER_OVERRIDE_FAILED,
                            .Summary = "Manager override denied: account lacks Manager or SuperAdmin role.",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = False
                        },
                        cancellationToken).ConfigureAwait(False)
                    Return OverrideAuthResult.Denied("Override requires a Manager or SuperAdmin account.")
                End If

                If Not lastPasswordChangeAt.HasValue Then
                    Await ActivityLogWriter.WriteAutocommitAsync(
                        connection,
                        New ActivityLogEntry() With {
                            .SourceApp = sourceApp,
                            .UserId = userId,
                            .Username = dbUsername,
                            .UserRole = roleValue,
                            .ActionType = ActivityActionTypes.MANAGER_OVERRIDE_FAILED,
                            .Summary = "Manager override denied: initial password rotation incomplete.",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = False
                        },
                        cancellationToken).ConfigureAwait(False)
                    Return OverrideAuthResult.Denied("Manager account must complete initial password rotation before authorizing overrides.")
                End If

                If lockedUntil.HasValue AndAlso lockedUntil.Value > utcNow Then
                    Await ActivityLogWriter.WriteAutocommitAsync(
                        connection,
                        New ActivityLogEntry() With {
                            .SourceApp = sourceApp,
                            .UserId = userId,
                            .Username = dbUsername,
                            .UserRole = roleValue,
                            .ActionType = ActivityActionTypes.MANAGER_OVERRIDE_FAILED,
                            .Summary = "Manager override denied: account is temporarily locked.",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = False
                        },
                        cancellationToken).ConfigureAwait(False)
                    Return OverrideAuthResult.Denied("Manager account is temporarily locked due to failed attempts.", True)
                End If

                If Not Argon2PasswordHasher.VerifyPassword(password, passwordHash) Then
                    Dim nextFailed As Integer = failedAttempts + 1
                    Dim newLockUntil As DateTime? = If(nextFailed >= MaxFailedAttempts, utcNow.AddMinutes(LockoutMinutes), CType(Nothing, DateTime?))
                    Await RecordFailedLoginAsync(connection, userId, newLockUntil, utcNow, cancellationToken).ConfigureAwait(False)
                    Await ActivityLogWriter.WriteAutocommitAsync(
                        connection,
                        New ActivityLogEntry() With {
                            .SourceApp = sourceApp,
                            .UserId = userId,
                            .Username = dbUsername,
                            .UserRole = roleValue,
                            .ActionType = ActivityActionTypes.MANAGER_OVERRIDE_FAILED,
                            .Summary = If(newLockUntil.HasValue, $"Manager override failed and locked account for {LockoutMinutes} minutes.", "Manager override denied: invalid credentials."),
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = False
                        },
                        cancellationToken).ConfigureAwait(False)
                    Return OverrideAuthResult.Denied(
                        If(newLockUntil.HasValue, $"Manager account locked for {LockoutMinutes} minutes.", "Invalid manager credentials."),
                        newLockUntil.HasValue)
                End If

                If failedAttempts > 0 OrElse lockedUntil.HasValue Then
                    Await ResetFailedLoginsAsync(connection, userId, utcNow, cancellationToken).ConfigureAwait(False)
                End If

                Await ActivityLogWriter.WriteAutocommitAsync(
                    connection,
                    New ActivityLogEntry() With {
                        .SourceApp = sourceApp,
                        .UserId = userId,
                        .Username = dbUsername,
                        .UserRole = roleValue,
                        .ActionType = ActivityActionTypes.MANAGER_OVERRIDE_SUCCESS,
                        .Summary = "Manager override authorized.",
                        .OccurredAtUtc = utcNow,
                        .IsSuccess = True
                    },
                    cancellationToken).ConfigureAwait(False)
                Return New OverrideAuthResult(True, dbUsername, CType(roleValue, UserRole), False, String.Empty)
            End Using
        End Function

        Private Shared Async Function RecordFailedLoginAsync(
            connection As MySqlConnection,
            userId As Integer,
            lockedUntil As DateTime?,
            utcNow As DateTime,
            cancellationToken As CancellationToken) As Task

            Using cmd As MySqlCommand = connection.CreateCommand()
                cmd.CommandText =
                    "UPDATE Sys_UserAccounts " &
                    "SET FailedLoginAttempts = FailedLoginAttempts + 1, " &
                    "LockedUntil = COALESCE(@lockedUntil, LockedUntil), " &
                    "ModifiedAt = @utcNow " &
                    "WHERE Id = @id;"
                cmd.Parameters.AddWithValue("@lockedUntil", If(lockedUntil.HasValue, CObj(lockedUntil.Value), DBNull.Value))
                cmd.Parameters.AddWithValue("@utcNow", utcNow)
                cmd.Parameters.AddWithValue("@id", userId)
                Await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function ResetFailedLoginsAsync(
            connection As MySqlConnection,
            userId As Integer,
            utcNow As DateTime,
            cancellationToken As CancellationToken) As Task

            Using cmd As MySqlCommand = connection.CreateCommand()
                cmd.CommandText =
                    "UPDATE Sys_UserAccounts " &
                    "SET FailedLoginAttempts = 0, LockedUntil = NULL, ModifiedAt = @utcNow " &
                    "WHERE Id = @id;"
                cmd.Parameters.AddWithValue("@utcNow", utcNow)
                cmd.Parameters.AddWithValue("@id", userId)
                Await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function LoadRolePermissionsAsync(
            connection As MySqlConnection,
            roleValue As Integer,
            cancellationToken As CancellationToken) As Task(Of List(Of String))

            Dim codes As New List(Of String)()
            Using cmd As MySqlCommand = connection.CreateCommand()
                cmd.CommandText =
                    "SELECT p.PermissionCode " &
                    "FROM Sys_RolePermissions rp " &
                    "INNER JOIN Sys_Permissions p ON p.Id = rp.PermissionId " &
                    "WHERE rp.Role = @role AND rp.IsAllowed = 1 " &
                    "ORDER BY p.PermissionCode ASC;"
                cmd.Parameters.AddWithValue("@role", roleValue)

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(False)
                    While Await reader.ReadAsync(cancellationToken).ConfigureAwait(False)
                        Dim code As String = reader.GetNullableString("PermissionCode")
                        If Not String.IsNullOrWhiteSpace(code) Then
                            codes.Add(code)
                        End If
                    End While
                End Using
            End Using

            Return codes
        End Function
    End Class
End Namespace
