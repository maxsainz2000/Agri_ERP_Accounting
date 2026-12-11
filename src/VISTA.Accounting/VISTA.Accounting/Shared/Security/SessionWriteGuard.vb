Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Enums

Namespace Global.VISTA.Shared.Security
    ''' <summary>
    ''' Enforces role and permission write boundaries prior to opening write transactions.
    ''' </summary>
    Public NotInheritable Class SessionWriteGuard
        Private Sub New()
        End Sub

        Public Shared Sub AssertCanWrite(ParamArray allowedRoles As UserRole())
            If Not SessionContext.IsAuthenticated Then
                Throw New UnauthorizedWriteException("Authentication is required before performing write operations.")
            End If

            Dim currentRole As UserRole = SessionContext.CurrentRole
            If currentRole = UserRole.Owner Then
                Throw New UnauthorizedWriteException("Owner sessions are strictly read-only across all VISTA modules.", currentRole)
            End If

            If allowedRoles Is Nothing OrElse allowedRoles.Length = 0 Then
                Throw New UnauthorizedWriteException("No roles are permitted for this write operation.", currentRole)
            End If

            For Each allowed As UserRole In allowedRoles
                If allowed = currentRole Then
                    Return
                End If
            Next

            Throw New UnauthorizedWriteException($"Role '{currentRole}' is not permitted to perform this write operation.", currentRole)
        End Sub

        Public Shared Sub AssertHasPermission(permissionCode As String)
            If Not SessionContext.IsAuthenticated Then
                Throw New UnauthorizedWriteException("Authentication is required before performing this operation.", Nothing, permissionCode)
            End If

            If String.IsNullOrWhiteSpace(permissionCode) Then
                Throw New ArgumentException("Permission code cannot be empty.", NameOf(permissionCode))
            End If

            Dim currentRole As UserRole = SessionContext.CurrentRole
            If currentRole = UserRole.Owner Then
                Throw New UnauthorizedWriteException("Owner sessions are strictly read-only across all VISTA modules.", currentRole, permissionCode)
            End If

            If Not SessionContext.HasPermission(permissionCode) Then
                Throw New UnauthorizedWriteException(
                    $"Role '{currentRole}' lacks required permission '{permissionCode}'.",
                    currentRole,
                    permissionCode)
            End If
        End Sub

        Public Shared Sub AssertCanWriteWithPermission(permissionCode As String, ParamArray allowedRoles As UserRole())
            AssertCanWrite(allowedRoles)
            AssertHasPermission(permissionCode)
        End Sub
    End Class
End Namespace
