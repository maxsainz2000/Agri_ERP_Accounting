Option Strict On
Option Explicit On
Option Compare Binary

Namespace Global.VISTA.Shared.Data
    ''' <summary>
    ''' Raised when a monotonic RowVersion optimistic concurrency check updates zero rows.
    ''' </summary>
    Public Class ConcurrencyConflictException
        Inherits Exception

        Public ReadOnly Property EntityName As String
        Public ReadOnly Property EntityId As String

        Public Sub New(entityName As String, entityId As String, Optional message As String = Nothing, Optional innerException As Exception = Nothing)
            MyBase.New(
                If(String.IsNullOrWhiteSpace(message),
                   $"Record '{entityName}' ({entityId}) was modified by another user. Refresh and try again.",
                   message),
                innerException)
            Me.EntityName = entityName
            Me.EntityId = entityId
        End Sub
    End Class
End Namespace
