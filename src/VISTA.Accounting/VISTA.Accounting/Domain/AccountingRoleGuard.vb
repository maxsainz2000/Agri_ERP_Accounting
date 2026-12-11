Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security

Namespace Domain
    ''' <summary>
    ''' Non-UI Accounting role enforcement for session entry and service-level read gates.
    ''' </summary>
    Public NotInheritable Class AccountingRoleGuard
        Private Sub New()
        End Sub

        Public Shared Function IsPermittedAccountingSession() As Boolean
            If Not SessionContext.IsAuthenticated Then
                SessionContext.ClearSession()
                Return False
            End If

            Select Case SessionContext.CurrentRole
                Case UserRole.Manager, UserRole.Owner, UserRole.SuperAdmin, UserRole.Accountant
                    Return True
                Case Else
                    SessionContext.ClearSession()
                    Return False
            End Select
        End Function

        Public Shared Sub AssertCanRead()
            If Not SessionContext.IsAuthenticated Then
                Throw New UnauthorizedAccessException("Authentication is required to access VISTA.Accounting.")
            End If

            Select Case SessionContext.CurrentRole
                Case UserRole.Manager, UserRole.Owner, UserRole.SuperAdmin, UserRole.Accountant
                    If Not SessionContext.HasPermission(PermissionCodes.ACC_VIEW) Then
                        Throw New UnauthorizedAccessException($"Role '{SessionContext.CurrentRole}' lacks required permission '{PermissionCodes.ACC_VIEW}'.")
                    End If
                    Return
                Case Else
                    Throw New UnauthorizedAccessException($"Role '{SessionContext.CurrentRole}' is not permitted to access VISTA.Accounting.")
            End Select
        End Sub

        Public Shared Sub AssertCanReadOwnerDashboard()
            If Not SessionContext.IsAuthenticated OrElse SessionContext.CurrentRole <> UserRole.Owner Then
                Throw New UnauthorizedAccessException("Owner Dashboard is restricted to authenticated Owner sessions.")
            End If
            If Not SessionContext.HasPermission(PermissionCodes.ACC_OWNER_DASHBOARD) Then
                Throw New UnauthorizedAccessException($"Owner session lacks required permission '{PermissionCodes.ACC_OWNER_DASHBOARD}'.")
            End If
        End Sub
    End Class
End Namespace
