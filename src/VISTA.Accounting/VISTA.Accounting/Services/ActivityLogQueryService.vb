Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Repositories

Namespace Services
    Public NotInheritable Class ActivityLogQueryService
        Private ReadOnly _activityLogStore As IActivityLogStore

        Public Sub New(activityLogStore As IActivityLogStore)
            If activityLogStore Is Nothing Then Throw New ArgumentNullException(NameOf(activityLogStore))
            _activityLogStore = activityLogStore
        End Sub

        Public Async Function GetLogsAsync(
            filter As ActivityLogFilter,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ActivityLogRecord))

            AccountingRoleGuard.AssertCanRead()
            Return Await _activityLogStore.GetLogsAsync(filter, ct).ConfigureAwait(False)
        End Function
    End Class
End Namespace
