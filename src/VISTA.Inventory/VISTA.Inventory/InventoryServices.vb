Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Inventory.Services
Imports VISTA.Shared.Security

Public NotInheritable Class InventoryServices
    Public ReadOnly Property Catalog As ProductCatalogService
    Public ReadOnly Property Expiry As ExpiryTrackingService
    Public ReadOnly Property Shrinkage As ShrinkageService
    Public ReadOnly Property Audit As InventoryAuditService
    Public ReadOnly Property Dashboard As StockDashboardService
    Public ReadOnly Property Auth As AuthenticationService
    Public ReadOnly Property Notifications As InventoryNotificationQueryService

    Public Sub New(
        catalog As ProductCatalogService,
        expiry As ExpiryTrackingService,
        shrinkage As ShrinkageService,
        audit As InventoryAuditService,
        dashboard As StockDashboardService,
        auth As AuthenticationService,
        Optional notifications As InventoryNotificationQueryService = Nothing)

        Me.Catalog = catalog
        Me.Expiry = expiry
        Me.Shrinkage = shrinkage
        Me.Audit = audit
        Me.Dashboard = dashboard
        Me.Auth = auth
        Me.Notifications = notifications
    End Sub
End Class
