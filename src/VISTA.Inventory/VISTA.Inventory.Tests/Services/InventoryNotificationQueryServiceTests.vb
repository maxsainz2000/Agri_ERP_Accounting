Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI
Imports Xunit

Namespace Services
    <Collection("SessionContext")>
    Public Class InventoryNotificationQueryServiceTests
        Implements IDisposable

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
        End Sub

        <Fact>
        Public Async Function GetNotificationsAsync_MapsExpiredNearExpiryAndLowStock() As Task
            SessionContext.InitializeSession(5, "inv_clerk", UserRole.InventoryClerk, PermissionCodes.AllCodes)

            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
            Dim analyticsStore As New FakeAnalyticsStore()
            analyticsStore.Products.Add(New Product() With {.Id = 1, .Sku = "FERT-001", .Name = "Urea", .MinimumThreshold = 10, .IsActive = True})
            analyticsStore.Batches.Add(New StockBatch() With {.Id = 1, .ProductId = 1, .QuantityRemaining = 2, .UnitCost = 100D, .ReceiptDate = nowUtc.AddDays(-10)})

            Dim opsStore As New FakeOperationsStore()
            opsStore.ExpiryCandidates.Add(New ExpiryCandidateRow() With {.BatchId = 10, .ProductId = 2, .ProductName = "Seed A", .QuantityRemaining = 3, .ExpiryDate = nowUtc.AddDays(-2)})
            opsStore.ExpiryCandidates.Add(New ExpiryCandidateRow() With {.BatchId = 11, .ProductId = 3, .ProductName = "Seed B", .QuantityRemaining = 5, .ExpiryDate = nowUtc.AddDays(7)})

            Dim dashSvc As New StockDashboardService(analyticsStore)
            Dim expSvc As New ExpiryTrackingService(New FakeInventoryTxRunner(), New FakeCatalogStore(), opsStore)
            Dim svc As New InventoryNotificationQueryService(dashSvc, expSvc)

            Dim items = Await svc.GetNotificationsAsync()
            Assert.Equal(3, items.Count)
            Assert.Equal(NotificationSeverity.Critical, items(0).Severity)
            Assert.Equal("Expiry & Shrinkage", items(0).TargetTabKey)
            Assert.Equal("Expiry Monitor", items(0).TargetSubTabKey)
            Assert.Contains(items, Function(i) i.Title.StartsWith("Near-Expiry Batches", StringComparison.Ordinal))
            Assert.Contains(items, Function(i) i.TargetTabKey = "Stock Dashboard")
        End Function

        <Fact>
        Public Async Function GetNotificationsAsync_AlertsWhenOnlyCriticalStockExists() As Task
            SessionContext.InitializeSession(5, "inv_clerk", UserRole.InventoryClerk, PermissionCodes.AllCodes)

            Dim analyticsStore As New FakeAnalyticsStore()
            analyticsStore.Products.Add(New Product() With {.Id = 1, .Sku = "FERT-001", .Name = "Zero Stock Item", .MinimumThreshold = 10, .IsActive = True})

            Dim dashSvc As New StockDashboardService(analyticsStore)
            Dim expSvc As New ExpiryTrackingService(New FakeInventoryTxRunner(), New FakeCatalogStore(), New FakeOperationsStore())
            Dim svc As New InventoryNotificationQueryService(dashSvc, expSvc)

            Dim items = Await svc.GetNotificationsAsync()
            Dim stockAlert = Assert.Single(items)
            Assert.Equal(NotificationSeverity.Critical, stockAlert.Severity)
            Assert.Contains("Critical: 1, Low: 0", stockAlert.Detail, StringComparison.Ordinal)
        End Function

        <Fact>
        Public Async Function GetNotificationsAsync_ReturnsEmptyWhenHealthy() As Task
            SessionContext.InitializeSession(5, "inv_clerk", UserRole.InventoryClerk, PermissionCodes.AllCodes)
            Dim dashSvc As New StockDashboardService(New FakeAnalyticsStore())
            Dim expSvc As New ExpiryTrackingService(New FakeInventoryTxRunner(), New FakeCatalogStore(), New FakeOperationsStore())
            Dim svc As New InventoryNotificationQueryService(dashSvc, expSvc)

            Dim items = Await svc.GetNotificationsAsync()
            Assert.Empty(items)
        End Function

        <Fact>
        Public Sub Constructor_ThrowsOnNullDependencies()
            Dim dashSvc As New StockDashboardService(New FakeAnalyticsStore())
            Dim expSvc As New ExpiryTrackingService(New FakeInventoryTxRunner(), New FakeCatalogStore(), New FakeOperationsStore())
            Assert.Throws(Of ArgumentNullException)(Function() New InventoryNotificationQueryService(Nothing, expSvc))
            Assert.Throws(Of ArgumentNullException)(Function() New InventoryNotificationQueryService(dashSvc, Nothing))
        End Sub
    End Class
End Namespace
