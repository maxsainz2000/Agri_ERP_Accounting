Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Security

Namespace Services
    ''' <summary>
    ''' Enforces INV_VIEW read permission across Inventory read methods (allowing read-only Owner sessions).
    ''' </summary>
    Friend Module InventoryAccessGuard
        Public Sub AssertCanView()
            If Not SessionContext.IsAuthenticated Then
                Throw New UnauthorizedWriteException("Authentication is required before viewing inventory data.", Nothing, PermissionCodes.INV_VIEW)
            End If

            If Not SessionContext.HasPermission(PermissionCodes.INV_VIEW) Then
                Throw New UnauthorizedWriteException(
                    $"Role '{SessionContext.CurrentRole}' lacks required permission '{PermissionCodes.INV_VIEW}'.",
                    SessionContext.CurrentRole,
                    PermissionCodes.INV_VIEW)
            End If
        End Sub
    End Module
End Namespace
