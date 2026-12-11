Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Enums

Namespace Global.VISTA.Shared.Security
    ''' <summary>
    ''' Thrown by SessionWriteGuard when an unauthenticated, Owner, or unauthorized session attempts a write.
    ''' </summary>
    Public Class UnauthorizedWriteException
        Inherits UnauthorizedAccessException

        Public ReadOnly Property AttemptedRole As UserRole?
        Public ReadOnly Property RequiredPermission As String

        Public Sub New(message As String, Optional attemptedRole As UserRole? = Nothing, Optional requiredPermission As String = Nothing)
            MyBase.New(message)
            Me.AttemptedRole = attemptedRole
            Me.RequiredPermission = requiredPermission
        End Sub
    End Class
End Namespace
