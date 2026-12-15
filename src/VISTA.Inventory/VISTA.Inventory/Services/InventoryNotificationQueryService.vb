Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Inventory.Domain
Imports VISTA.Shared.UI

Namespace Services
    Public NotInheritable Class InventoryNotificationQueryService
        Private ReadOnly _dashboardService As StockDashboardService
        Private ReadOnly _expiryService As ExpiryTrackingService

        Public Sub New(
            dashboardService As StockDashboardService,
            expiryService As ExpiryTrackingService)

            If dashboardService Is Nothing Then Throw New ArgumentNullException(NameOf(dashboardService))
            If expiryService Is Nothing Then Throw New ArgumentNullException(NameOf(expiryService))
            _dashboardService = dashboardService
            _expiryService = expiryService
        End Sub

        Public Async Function GetNotificationsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of NotificationItemDto))
            Dim items As New List(Of NotificationItemDto)()

            Dim dash As StockDashboardDto = Await _dashboardService.GetDashboardDataAsync(ct).ConfigureAwait(False)
            If dash IsNot Nothing Then
                If dash.ExpiredBatchCount > 0 Then
                    items.Add(New NotificationItemDto() With {
                        .Severity = NotificationSeverity.Critical,
                        .Title = $"Expired Batches ({dash.ExpiredBatchCount})",
                        .Detail = "Write off expired FIFO batches to keep valuation accurate.",
                        .TargetTabKey = "Expiry & Shrinkage",
                        .TargetSubTabKey = "Expiry Monitor"
                    })
                End If

                If dash.NearExpiryBatchCount > 0 Then
                    items.Add(New NotificationItemDto() With {
                        .Severity = NotificationSeverity.Warning,
                        .Title = $"Near-Expiry Batches ({dash.NearExpiryBatchCount})",
                        .Detail = "Batches within their configured expiry alert window require attention.",
                        .TargetTabKey = "Expiry & Shrinkage",
                        .TargetSubTabKey = "Expiry Monitor"
                    })
                End If

                If dash.CriticalStockCount > 0 OrElse dash.LowStockCount > 0 Then
                    items.Add(New NotificationItemDto() With {
                        .Severity = If(dash.CriticalStockCount > 0, NotificationSeverity.Critical, NotificationSeverity.Warning),
                        .Title = If(dash.CriticalStockCount > 0, $"Critical / Low-Stock SKUs ({dash.CriticalStockCount + dash.LowStockCount})", $"Low-Stock SKUs ({dash.LowStockCount})"),
                        .Detail = $"Critical: {dash.CriticalStockCount}, Low: {dash.LowStockCount}. Review Stock Dashboard for restocking.",
                        .TargetTabKey = "Stock Dashboard",
                        .TargetSubTabKey = String.Empty
                    })
                End If
            End If

            Return items.OrderByDescending(Function(i) CInt(i.Severity)).ToArray()
        End Function
    End Class
End Namespace
