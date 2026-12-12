Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Security

Namespace Services
    ''' <summary>
    ''' Enforces PUR_VIEW read permission across Procurement read methods (allowing read-only Owner sessions).
    ''' </summary>
    Friend Module ProcurementAccessGuard
        Public Sub AssertCanView()
            If Not SessionContext.IsAuthenticated Then
                Throw New UnauthorizedWriteException("Authentication is required before viewing procurement data.", Nothing, PermissionCodes.PUR_VIEW)
            End If

            If Not SessionContext.HasPermission(PermissionCodes.PUR_VIEW) Then
                Throw New UnauthorizedWriteException(
                    $"Role '{SessionContext.CurrentRole}' lacks required permission '{PermissionCodes.PUR_VIEW}'.",
                    SessionContext.CurrentRole,
                    PermissionCodes.PUR_VIEW)
            End If
        End Sub
    End Module
End Namespace
