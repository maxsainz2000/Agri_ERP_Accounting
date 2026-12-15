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
            analyticsStore.Products.Add(New Product() With {.Id = 2, .Sku = "SEED-001", .Name = "Seed A", .MinimumThreshold = 1, .IsActive = True})
            analyticsStore.Products.Add(New Product() With {.Id = 3, .Sku = "SEED-002", .Name = "Seed B", .MinimumThreshold = 1, .IsActive = True})
            analyticsStore.Batches.Add(New StockBatch() With {.Id = 1, .ProductId = 1, .QuantityRemaining = 2, .UnitCost = 100D, .ReceiptDate = nowUtc.AddDays(-10)})
            analyticsStore.Batches.Add(New StockBatch() With {.Id = 10, .ProductId = 2, .QuantityRemaining = 3, .UnitCost = 100D, .ReceiptDate = nowUtc.AddDays(-20), .ExpiryDate = nowUtc.AddDays(-2)})
            analyticsStore.Batches.Add(New StockBatch() With {.Id = 11, .ProductId = 3, .QuantityRemaining = 5, .UnitCost = 100D, .ReceiptDate = nowUtc.AddDays(-10), .ExpiryDate = nowUtc.AddDays(7)})

            Dim opsStore As New FakeOperationsStore()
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

        <Fact>
        Public Async Function GetNotificationsAsync_HonorsPerSkuExpiryAlertDaysParityWithDashboard() As Task
            SessionContext.InitializeSession(5, "inv_clerk", UserRole.InventoryClerk, PermissionCodes.AllCodes)

            Dim todayStartUtc As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()
            Dim analyticsStore As New FakeAnalyticsStore()
            analyticsStore.Products.Add(New Product() With {.Id = 1, .Sku = "PEST-007", .Name = "Short Window", .MinimumThreshold = 1, .IsActive = True})
            analyticsStore.Products.Add(New Product() With {.Id = 2, .Sku = "PEST-045", .Name = "Long Window", .MinimumThreshold = 1, .IsActive = True})
            analyticsStore.AlertConfigs(1) = New StockAlertConfig() With {.ProductId = 1, .ExpiryAlertDays = 7, .IsAlertEnabled = True}
            analyticsStore.AlertConfigs(2) = New StockAlertConfig() With {.ProductId = 2, .ExpiryAlertDays = 45, .IsAlertEnabled = True}
            analyticsStore.Batches.Add(New StockBatch() With {.Id = 1, .ProductId = 1, .QuantityRemaining = 5, .UnitCost = 50D, .ReceiptDate = todayStartUtc.AddDays(-10), .ExpiryDate = todayStartUtc.AddDays(15)})
            analyticsStore.Batches.Add(New StockBatch() With {.Id = 2, .ProductId = 2, .QuantityRemaining = 5, .UnitCost = 50D, .ReceiptDate = todayStartUtc.AddDays(-10), .ExpiryDate = todayStartUtc.AddDays(40)})

            Dim dashSvc As New StockDashboardService(analyticsStore)
            Dim expSvc As New ExpiryTrackingService(New FakeInventoryTxRunner(), New FakeCatalogStore(), New FakeOperationsStore())
            Dim svc As New InventoryNotificationQueryService(dashSvc, expSvc)

            Dim dash = Await dashSvc.GetDashboardDataAsync()
            Dim items = Await svc.GetNotificationsAsync()

            Assert.Equal(1, dash.NearExpiryBatchCount)
            Dim nearAlert = Assert.Single(items)
            Assert.Equal("Near-Expiry Batches (1)", nearAlert.Title)
        End Function
    End Class
End Namespace
