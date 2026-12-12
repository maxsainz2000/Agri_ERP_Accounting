Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Procurement.Domain
Imports VISTA.Shared.UI

Namespace Services
    Public NotInheritable Class ProcurementNotificationQueryService
        Private ReadOnly _apService As AccountsPayableService
        Private ReadOnly _receivingService As GoodsReceivingService
        Private ReadOnly _reorderService As ReorderService

        Public Sub New(
            apService As AccountsPayableService,
            receivingService As GoodsReceivingService,
            reorderService As ReorderService)

            If apService Is Nothing Then Throw New ArgumentNullException(NameOf(apService))
            If receivingService Is Nothing Then Throw New ArgumentNullException(NameOf(receivingService))
            If reorderService Is Nothing Then Throw New ArgumentNullException(NameOf(reorderService))
            _apService = apService
            _receivingService = receivingService
            _reorderService = reorderService
        End Sub

        Public Async Function GetNotificationsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of NotificationItemDto))
            ProcurementAccessGuard.AssertCanView()
            Dim items As New List(Of NotificationItemDto)()

            Dim overdueAp As IReadOnlyList(Of AccountsPayableEntry) = Await _apService.GetEntriesAsync(AccountsPayableFilter.Overdue, Nothing, ct).ConfigureAwait(False)
            If overdueAp IsNot Nothing AndAlso overdueAp.Count > 0 Then
                Dim overdueTotal As Decimal = overdueAp.Sum(Function(a) a.Balance)
                items.Add(New NotificationItemDto() With {
                    .Severity = NotificationSeverity.Critical,
                    .Title = $"Overdue Supplier Payables ({overdueAp.Count})",
                    .Detail = $"₱{overdueTotal:N2} total overdue across {overdueAp.Count} invoice(s).",
                    .TargetTabKey = "Accounts Payable",
                    .TargetSubTabKey = String.Empty
                })
            End If

            Dim priceAlerts As IReadOnlyList(Of PriceChangeAlert) = Await _receivingService.GetPriceChangeAlertsAsync(True, ct).ConfigureAwait(False)
            If priceAlerts IsNot Nothing AndAlso priceAlerts.Count > 0 Then
                items.Add(New NotificationItemDto() With {
                    .Severity = NotificationSeverity.Warning,
                    .Title = $"Unacknowledged Cost Alerts ({priceAlerts.Count})",
                    .Detail = "Supplier unit cost changes detected during goods receiving.",
                    .TargetTabKey = "Goods Receiving",
                    .TargetSubTabKey = String.Empty
                })
            End If

            Dim suggestions As IReadOnlyList(Of ReorderSuggestion) = Await _reorderService.GetSuggestionsAsync("Pending", ct).ConfigureAwait(False)
            If suggestions IsNot Nothing AndAlso suggestions.Count > 0 Then
                items.Add(New NotificationItemDto() With {
                    .Severity = NotificationSeverity.Warning,
                    .Title = $"Pending Reorder Suggestions ({suggestions.Count})",
                    .Detail = "Low-stock items ready for draft Purchase Order review.",
                    .TargetTabKey = "Suppliers & Reorder",
                    .TargetSubTabKey = "Reorder Suggestions"
                })
            End If

            Return items.OrderByDescending(Function(i) CInt(i.Severity)).ToArray()
        End Function
    End Class
End Namespace
