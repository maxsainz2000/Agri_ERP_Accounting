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

            Dim batches As IReadOnlyList(Of ExpiryMonitorBatchDto) = Await _expiryService.GetExpiryMonitorBatchesAsync(30, Nothing, ct).ConfigureAwait(False)
            If batches IsNot Nothing Then
                Dim expiredCount As Integer = batches.Where(Function(b) b.ExpiryBucket = ExpiryBucket.Expired).Count()
                If expiredCount > 0 Then
                    items.Add(New NotificationItemDto() With {
                        .Severity = NotificationSeverity.Critical,
                        .Title = $"Expired Batches ({expiredCount})",
                        .Detail = "Write off expired FIFO batches to keep valuation accurate.",
                        .TargetTabKey = "Expiry & Shrinkage",
                        .TargetSubTabKey = "Expiry Monitor"
                    })
                End If

                Dim nearExpiryCount As Integer = batches.Where(Function(b) b.ExpiryBucket = ExpiryBucket.NearExpiry).Count()
                If nearExpiryCount > 0 Then
                    items.Add(New NotificationItemDto() With {
                        .Severity = NotificationSeverity.Warning,
                        .Title = $"Near-Expiry Batches ({nearExpiryCount})",
                        .Detail = "Batches expiring within 30 days require attention.",
                        .TargetTabKey = "Expiry & Shrinkage",
                        .TargetSubTabKey = "Expiry Monitor"
                    })
                End If
            End If

            Dim dash As StockDashboardDto = Await _dashboardService.GetDashboardDataAsync(ct).ConfigureAwait(False)
            If dash IsNot Nothing AndAlso dash.LowStockCount > 0 Then
                items.Add(New NotificationItemDto() With {
                    .Severity = NotificationSeverity.Warning,
                    .Title = $"Low / Out-of-Stock SKUs ({dash.LowStockCount})",
                    .Detail = "Stock levels fell below configured minimum thresholds.",
                    .TargetTabKey = "Stock Dashboard",
                    .TargetSubTabKey = String.Empty
                })
            End If

            Return items.OrderByDescending(Function(i) CInt(i.Severity)).ToArray()
        End Function
    End Class
End Namespace
