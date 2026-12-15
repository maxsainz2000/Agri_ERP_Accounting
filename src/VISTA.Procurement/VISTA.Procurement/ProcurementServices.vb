Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Procurement.Services

Public NotInheritable Class ProcurementServices
    Public ReadOnly Property Vendors As VendorService
    Public ReadOnly Property VendorProducts As VendorProductService
    Public ReadOnly Property PurchaseOrders As PurchaseOrderService
    Public ReadOnly Property GoodsReceiving As GoodsReceivingService
    Public ReadOnly Property AccountsPayable As AccountsPayableService
    Public ReadOnly Property Reorder As ReorderService
    Public ReadOnly Property Notifications As ProcurementNotificationQueryService
    Public ReadOnly Property VendorReturns As VendorReturnService

    Public Sub New(
        vendors As VendorService,
        vendorProducts As VendorProductService,
        purchaseOrders As PurchaseOrderService,
        goodsReceiving As GoodsReceivingService,
        accountsPayable As AccountsPayableService,
        reorder As ReorderService,
        Optional notifications As ProcurementNotificationQueryService = Nothing,
        Optional vendorReturns As VendorReturnService = Nothing)

        Me.Vendors = vendors
        Me.VendorProducts = vendorProducts
        Me.PurchaseOrders = purchaseOrders
        Me.GoodsReceiving = goodsReceiving
        Me.AccountsPayable = accountsPayable
        Me.Reorder = reorder
        Me.Notifications = notifications
        Me.VendorReturns = vendorReturns
    End Sub
End Class
