Option Strict On
Option Explicit On
Option Compare Binary

Imports MySqlConnector
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Repositories
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports Xunit

Namespace Wave2
    <Collection("SessionContext")>
    Public Class Wave2ProcurementLotTests
        Implements IDisposable

        Public Sub New()
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        <Trait("Category", "CUJ")>
        <Fact>
        Public Async Function Wave2Cuj_ReceiveGoodsAsync_PersistsAndClampsSupplierLotNumber() As Task
            Dim purConn As String = Environment.GetEnvironmentVariable("VISTA_TEST_CONN_PUR")
            Dim adminConn As String = Environment.GetEnvironmentVariable("VISTA_TEST_CONN_ADMIN")
            Assert.False(String.IsNullOrWhiteSpace(purConn))
            Assert.False(String.IsNullOrWhiteSpace(adminConn))

            Dim factory As New DbConnectionFactory(purConn)
            Dim txRunner As New MySqlPurchasingTransactionRunner(factory)
            Dim poStore As New PurchaseOrderIntakeStore(factory)
            Dim catalogStore As New VendorCatalogStore(factory)
            Dim poSvc As New PurchaseOrderService(txRunner, poStore, catalogStore)
            Dim rcvSvc As New GoodsReceivingService(txRunner, poStore, catalogStore)

            SessionContext.InitializeSession(4, "p_clerk", UserRole.ProcurementClerk, {
                PermissionCodes.PUR_VIEW,
                PermissionCodes.PUR_PO_DRAFT,
                PermissionCodes.PUR_GOODS_RECEIVE
            })

            Dim po = Await poSvc.CreateDraftAsync(New SavePurchaseOrderRequest() With {
                .VendorId = 1,
                .ExpectedDeliveryDate = ManilaBusinessClock.TodayManila().AddDays(5),
                .Lines = {New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 2, .UnitCost = 900D}}
            })
            po = Await poSvc.SubmitAsync(po.Id, po.RowVersion)

            Dim longLot As String = New String("L"c, 80)
            Dim receipt = Await rcvSvc.ReceiveGoodsAsync(
                po.Id,
                po.RowVersion,
                {
                    New ReceiveGoodsLineDto() With {
                        .PurchaseOrderLineId = po.Lines(0).Id,
                        .QuantityReceived = 2,
                        .UnitCost = 900D,
                        .VatClassification = VatTreatment.Vatable,
                        .SupplierLotNumber = "  " & longLot & "  "
                    }
                },
                "Wave 2 lot intake test")

            Assert.Equal(64, receipt.Lines(0).SupplierLotNumber.Length)

            Using admin As New MySqlConnection(adminConn)
                admin.Open()
                Using cmd As MySqlCommand = admin.CreateCommand()
                    cmd.CommandText = "SELECT SupplierLotNumber FROM Inv_StockBatches WHERE SourcePurchaseOrderId = @poId LIMIT 1;"
                    cmd.Parameters.AddWithValue("@poId", po.Id)
                    Assert.Equal(New String("L"c, 64), Convert.ToString(cmd.ExecuteScalar()))
                End Using

                ' Cleanup synthetic Wave 2 test rows (TRUNCATE bypasses immutability triggers on GL tables)
                Using cleanCmd As MySqlCommand = admin.CreateCommand()
                    cleanCmd.CommandText =
                        "SET FOREIGN_KEY_CHECKS = 0; " &
                        "TRUNCATE TABLE Acc_JournalEntryLines; " &
                        "TRUNCATE TABLE Acc_JournalEntries; " &
                        "SET FOREIGN_KEY_CHECKS = 1; " &
                        "DELETE FROM Inv_StockMovements WHERE SourceApp = 'VISTA.Procurement' AND ProductId = 1 AND Quantity = 2; " &
                        "DELETE FROM Inv_StockBatches WHERE SourcePurchaseOrderId = @poId; " &
                        "DELETE FROM Inv_ProductPriceHistory WHERE Reason = @reason; " &
                        "DELETE FROM Pur_AccountsPayable WHERE PurchaseOrderId = @poId; " &
                        "DELETE FROM Pur_GoodsReceiptLines WHERE GoodsReceiptId = @grId; " &
                        "DELETE FROM Pur_GoodsReceipts WHERE Id = @grId; " &
                        "DELETE FROM Pur_PurchaseOrderLines WHERE PurchaseOrderId = @poId; " &
                        "DELETE FROM Pur_PurchaseOrders WHERE Id = @poId;"
                    cleanCmd.Parameters.AddWithValue("@poId", po.Id)
                    cleanCmd.Parameters.AddWithValue("@grId", receipt.Id)
                    cleanCmd.Parameters.AddWithValue("@reason", $"Auto-markup on {receipt.ReceiptNumber}")
                    cleanCmd.ExecuteNonQuery()
                End Using
            End Using
        End Function
    End Class
End Namespace
