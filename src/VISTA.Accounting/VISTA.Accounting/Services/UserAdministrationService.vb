Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports MySqlConnector
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class UserAdministrationService
        Private Shared ReadOnly OwnerAllowedPermissionCodes As New HashSet(Of String)(StringComparer.Ordinal) From {
            PermissionCodes.PUR_VIEW,
            PermissionCodes.INV_VIEW,
            PermissionCodes.POS_VIEW,
            PermissionCodes.ACC_VIEW,
            PermissionCodes.ACC_OWNER_DASHBOARD
        }

        Private ReadOnly _userStore As IUserAdministrationStore

        Public Sub New(userStore As IUserAdministrationStore)
            If userStore Is Nothing Then Throw New ArgumentNullException(NameOf(userStore))
            _userStore = userStore
        End Sub

        Public Async Function GetUsersAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of UserAccountSummaryDto))
            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.SYS_USER_MANAGE, UserRole.SuperAdmin)
            Return Await _userStore.GetAllUsersAsync(ct).ConfigureAwait(False)
        End Function

        Public Async Function CreateUserAsync(
            request As SaveUserAccountRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer)

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.SYS_USER_MANAGE, UserRole.SuperAdmin)
            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))

            Dim username As String = If(request.Username, String.Empty).Trim()
            If username.Length = 0 OrElse username.Length > 64 Then
                Throw New ArgumentException("Username must be between 1 and 64 characters.", NameOf(request))
            End If
            If Not System.Enum.IsDefined(GetType(UserRole), request.Role) Then
                Throw New ArgumentOutOfRangeException(NameOf(request))
            End If
            If String.IsNullOrEmpty(request.InitialOrResetPassword) OrElse request.InitialOrResetPassword.Length < 8 Then
                Throw New ArgumentException("Initial password must be at least 8 characters.", NameOf(request))
            End If

            Dim hash As String = Argon2PasswordHasher.HashPassword(request.InitialOrResetPassword)
            Dim auditEntry As New ActivityLogEntry() With {
                .SourceApp = "VISTA.Accounting",
                .UserId = SessionContext.CurrentUserId,
                .Username = SessionContext.CurrentUsername,
                .UserRole = CInt(SessionContext.CurrentRole),
                .ActionType = ActivityActionTypes.USER_CREATED,
                .EntityType = "Sys_UserAccounts",
                .Summary = $"Created user '{username}' with role {request.Role}.",
                .OccurredAtUtc = ManilaBusinessClock.UtcNow(),
                .IsSuccess = True
            }
            Try
                Return Await _userStore.CreateUserAsync(request, hash, auditEntry, ct).ConfigureAwait(False)
            Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                Throw New InvalidOperationException($"Username '{username}' already exists.", ex)
            End Try
        End Function

        Public Async Function UpdateUserAsync(
            request As SaveUserAccountRequest,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.SYS_USER_MANAGE, UserRole.SuperAdmin)
            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If Not request.UserId.HasValue OrElse Not request.ExpectedRowVersion.HasValue Then
                Throw New ArgumentException("UserId and ExpectedRowVersion are required.")
            End If
            If Not System.Enum.IsDefined(GetType(UserRole), request.Role) Then
                Throw New ArgumentOutOfRangeException(NameOf(request))
            End If

            If request.UserId.Value = SessionContext.CurrentUserId Then
                If Not request.IsActive Then
                    Throw New InvalidOperationException("You cannot deactivate your own active SuperAdmin account.")
                End If
                If request.Role <> UserRole.SuperAdmin Then
                    Throw New InvalidOperationException("You cannot demote your own active SuperAdmin role.")
                End If
            End If

            Dim auditEntry As New ActivityLogEntry() With {
                .SourceApp = "VISTA.Accounting",
                .UserId = SessionContext.CurrentUserId,
                .Username = SessionContext.CurrentUsername,
                .UserRole = CInt(SessionContext.CurrentRole),
                .ActionType = ActivityActionTypes.USER_UPDATED,
                .EntityType = "Sys_UserAccounts",
                .EntityId = request.UserId.Value.ToString(),
                .Summary = $"Updated user #{request.UserId.Value} ({request.Username.Trim()}): Role={request.Role}, Active={request.IsActive}.",
                .OccurredAtUtc = ManilaBusinessClock.UtcNow(),
                .IsSuccess = True
            }

            Dim affected As Integer = Await _userStore.UpdateUserAsync(request, auditEntry, ct).ConfigureAwait(False)
            If affected <> 1 Then
                Throw New ConcurrencyConflictException("UserAccount", request.UserId.Value.ToString(), $"User account #{request.UserId.Value} was modified concurrently.")
            End If
        End Function

        Public Async Function ResetPasswordAsync(
            userId As Integer,
            expectedRowVersion As ULong,
            newPassword As String,
            forcePasswordChange As Boolean,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.SYS_USER_MANAGE, UserRole.SuperAdmin)
            If String.IsNullOrEmpty(newPassword) OrElse newPassword.Length < 8 Then
                Throw New ArgumentException("New password must be at least 8 characters.", NameOf(newPassword))
            End If

            Dim hash As String = Argon2PasswordHasher.HashPassword(newPassword)
            Dim auditEntry As New ActivityLogEntry() With {
                .SourceApp = "VISTA.Accounting",
                .UserId = SessionContext.CurrentUserId,
                .Username = SessionContext.CurrentUsername,
                .UserRole = CInt(SessionContext.CurrentRole),
                .ActionType = ActivityActionTypes.USER_PASSWORD_RESET,
                .EntityType = "Sys_UserAccounts",
                .EntityId = userId.ToString(),
                .Summary = $"Reset password for user #{userId} (ForceChange={forcePasswordChange}).",
                .OccurredAtUtc = ManilaBusinessClock.UtcNow(),
                .IsSuccess = True
            }
            Dim affected As Integer = Await _userStore.ResetUserPasswordAsync(userId, expectedRowVersion, hash, forcePasswordChange, auditEntry, ct).ConfigureAwait(False)
            If affected <> 1 Then
                Throw New ConcurrencyConflictException("UserAccount", userId.ToString(), $"User account #{userId} was modified concurrently.")
            End If
        End Function

        Public Async Function UnlockUserAsync(
            userId As Integer,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.SYS_USER_MANAGE, UserRole.SuperAdmin)
            Dim auditEntry As New ActivityLogEntry() With {
                .SourceApp = "VISTA.Accounting",
                .UserId = SessionContext.CurrentUserId,
                .Username = SessionContext.CurrentUsername,
                .UserRole = CInt(SessionContext.CurrentRole),
                .ActionType = ActivityActionTypes.USER_UNLOCKED,
                .EntityType = "Sys_UserAccounts",
                .EntityId = userId.ToString(),
                .Summary = $"Unlocked user #{userId} and cleared failed login attempts.",
                .OccurredAtUtc = ManilaBusinessClock.UtcNow(),
                .IsSuccess = True
            }
            Dim affected As Integer = Await _userStore.UnlockUserAsync(userId, expectedRowVersion, auditEntry, ct).ConfigureAwait(False)
            If affected <> 1 Then
                Throw New ConcurrencyConflictException("UserAccount", userId.ToString(), $"User account #{userId} was modified concurrently.")
            End If
        End Function

        Public Async Function GetRolePermissionsMatrixAsync(
            role As UserRole,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RolePermissionMatrixRowDto))

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.SYS_PERMISSION_MANAGE, UserRole.SuperAdmin)
            If Not System.Enum.IsDefined(GetType(UserRole), role) Then
                Throw New ArgumentOutOfRangeException(NameOf(role))
            End If
            Return Await _userStore.GetRolePermissionsMatrixAsync(role, ct).ConfigureAwait(False)
        End Function

        Public Async Function SaveRolePermissionsAsync(
            role As UserRole,
            grants As IReadOnlyDictionary(Of Integer, Boolean),
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.SYS_PERMISSION_MANAGE, UserRole.SuperAdmin)
            If Not System.Enum.IsDefined(GetType(UserRole), role) Then
                Throw New ArgumentOutOfRangeException(NameOf(role))
            End If
            If grants Is Nothing Then Throw New ArgumentNullException(NameOf(grants))

            Dim matrix As IReadOnlyList(Of RolePermissionMatrixRowDto) = Await _userStore.GetRolePermissionsMatrixAsync(role, ct).ConfigureAwait(False)
            Dim codeById As Dictionary(Of Integer, String) = matrix.ToDictionary(Function(m) m.PermissionId, Function(m) m.PermissionCode)

            If role = UserRole.Owner Then
                For Each kv As KeyValuePair(Of Integer, Boolean) In grants
                    Dim code As String = Nothing
                    If kv.Value AndAlso codeById.TryGetValue(kv.Key, code) AndAlso Not OwnerAllowedPermissionCodes.Contains(code) Then
                        Throw New InvalidOperationException($"Owner role is strictly read-only and cannot be granted '{code}'.")
                    End If
                Next
            End If

            If role = UserRole.SuperAdmin Then
                For Each kv As KeyValuePair(Of Integer, Boolean) In grants
                    Dim code As String = Nothing
                    If Not kv.Value AndAlso codeById.TryGetValue(kv.Key, code) AndAlso
                       (String.Equals(code, PermissionCodes.SYS_USER_MANAGE, StringComparison.Ordinal) OrElse
                        String.Equals(code, PermissionCodes.SYS_PERMISSION_MANAGE, StringComparison.Ordinal)) Then
                        Throw New InvalidOperationException($"Cannot revoke '{code}' from SuperAdmin.")
                    End If
                Next
            End If

            Dim auditEntry As New ActivityLogEntry() With {
                .SourceApp = "VISTA.Accounting",
                .UserId = SessionContext.CurrentUserId,
                .Username = SessionContext.CurrentUsername,
                .UserRole = CInt(SessionContext.CurrentRole),
                .ActionType = ActivityActionTypes.ROLE_PERMISSIONS_UPDATED,
                .EntityType = "Sys_RolePermissions",
                .EntityId = CInt(role).ToString(),
                .Summary = $"Updated {grants.Count} permission(s) for role {role}.",
                .OccurredAtUtc = ManilaBusinessClock.UtcNow(),
                .IsSuccess = True
            }

            Await _userStore.UpsertRolePermissionsAsync(role, grants, SessionContext.CurrentUsername, auditEntry, ct).ConfigureAwait(False)
        End Function
    End Class
End Namespace
