Option Strict On
Option Explicit On
Option Compare Binary

Namespace Global.VISTA.Shared.UI
    Public Enum NotificationSeverity
        Info = 0
        Warning = 1
        Critical = 2
    End Enum

    Public Class NotificationItemDto
        Public Property Title As String = String.Empty
        Public Property Detail As String = String.Empty
        Public Property Severity As NotificationSeverity = NotificationSeverity.Info
        Public Property TargetTabKey As String = String.Empty
        Public Property TargetSubTabKey As String = String.Empty
    End Class
End Namespace
