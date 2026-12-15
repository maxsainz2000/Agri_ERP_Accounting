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
        Private ReadOnly _poService As PurchaseOrderService

        Public Sub New(
            apService As AccountsPayableService,
            receivingService As GoodsReceivingService,
            reorderService As ReorderService,
            Optional poService As PurchaseOrderService = Nothing)

            If apService Is Nothing Then Throw New ArgumentNullException(NameOf(apService))
            If receivingService Is Nothing Then Throw New ArgumentNullException(NameOf(receivingService))
            If reorderService Is Nothing Then Throw New ArgumentNullException(NameOf(reorderService))
            _apService = apService
            _receivingService = receivingService
            _reorderService = reorderService
            _poService = poService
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
                    .Detail = "Supplier unit cost changes detected during receiving.",
                    .TargetTabKey = "Receiving",
                    .TargetSubTabKey = String.Empty
                })
            End If

            Dim liveSummary As LiveReorderAlertSummaryDto = Await _reorderService.GetLiveReorderAlertSummaryAsync(ct).ConfigureAwait(False)
            If liveSummary IsNot Nothing Then
                If liveSummary.OpenRestockRequestsCount > 0 Then
                    Dim reqSeverity As NotificationSeverity = If(liveSummary.CriticalRestockRequestsCount > 0, NotificationSeverity.Critical, NotificationSeverity.Warning)
                    items.Add(New NotificationItemDto() With {
                        .Severity = reqSeverity,
                        .Title = $"Open Inventory Restock Requests ({liveSummary.OpenRestockRequestsCount})",
                        .Detail = If(liveSummary.CriticalRestockRequestsCount > 0,
                                     $"{liveSummary.CriticalRestockRequestsCount} critical request(s) awaiting Draft PO conversion.",
                                     "Inventory restock signals awaiting Draft PO review."),
                        .TargetTabKey = "Suppliers & Reorder",
                        .TargetSubTabKey = "Reorder Suggestions"
                    })
                End If

                Dim totalLowCount As Integer = liveSummary.PendingSuggestionsCount + liveSummary.LiveLowStockWithoutSuggestionCount
                If totalLowCount > 0 Then
                    items.Add(New NotificationItemDto() With {
                        .Severity = NotificationSeverity.Warning,
                        .Title = $"Low-Stock / Reorder Alerts ({totalLowCount})",
                        .Detail = $"{liveSummary.PendingSuggestionsCount} pending suggestion(s), {liveSummary.LiveLowStockWithoutSuggestionCount} live threshold breach(es).",
                        .TargetTabKey = "Suppliers & Reorder",
                        .TargetSubTabKey = "Reorder Suggestions"
                    })
                End If
            End If

            If _poService IsNot Nothing Then
                Dim dash As PurchasingDashboardSummaryDto = Await _poService.GetDashboardSummaryAsync(ct).ConfigureAwait(False)
                Dim overduePoCount As Integer = If(dash?.PendingDeliveries IsNot Nothing, dash.PendingDeliveries.Where(Function(d) d.IsOverdue).Count(), 0)
                If overduePoCount > 0 Then
                    items.Add(New NotificationItemDto() With {
                        .Severity = NotificationSeverity.Warning,
                        .Title = $"Overdue Pending Deliveries ({overduePoCount})",
                        .Detail = $"{overduePoCount} submitted PO(s) past expected delivery date.",
                        .TargetTabKey = "Receiving",
                        .TargetSubTabKey = String.Empty
                    })
                End If
            End If

            Return items.OrderByDescending(Function(i) CInt(i.Severity)).ToArray()
        End Function
    End Class
End Namespace
