Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Text
Imports MySqlConnector
Imports VISTA.Inventory.Calculators
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Exporting
Imports VISTA.Inventory.Repositories
Imports VISTA.Inventory.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports Xunit

Namespace Wave2
    <Collection("SessionContext")>
    Public Class Wave2InventoryHardeningTests
        Implements IDisposable

        Public Sub New()
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        <Fact>
        Public Sub AuditPriorityCalculator_ScoresAndRanksAllBranches()
            Assert.Throws(Of ArgumentNullException)(Function() AuditPriorityCalculator.ComputeQueue(Nothing, New Date(2026, 12, 15)))

            Dim today As New Date(2026, 12, 15)
            Dim todayStartUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(today).StartUtc

            Dim items As AuditPriorityInputItem() = {
                Nothing,
                New AuditPriorityInputItem() With {
                    .ProductId = 1, .Sku = "SKU-NEVER", .ProductName = "Alpha Never Audited",
                    .LastAuditedAtUtc = Nothing, .VelocityTier = VelocityTier.Fast, .HasRecentShrinkage30d = True, .StockValue = 12000D
                },
                New AuditPriorityInputItem() With {
                    .ProductId = 2, .Sku = "SKU-OVER", .ProductName = "Beta Overdue",
                    .LastAuditedAtUtc = todayStartUtc.AddDays(-45), .VelocityTier = VelocityTier.Moderate, .HasRecentShrinkage30d = False, .StockValue = 5000D
                },
                New AuditPriorityInputItem() With {
                    .ProductId = 3, .Sku = "SKU-RECENT", .ProductName = "Gamma Recent",
                    .LastAuditedAtUtc = todayStartUtc.AddDays(-5), .VelocityTier = VelocityTier.Dead, .HasRecentShrinkage30d = False, .StockValue = 1000D
                }
            }

            Dim queue = AuditPriorityCalculator.ComputeQueue(items, today)
            Assert.Equal(3, queue.Count)
            ' 1: Never(+50) + Fast(+30) + Shrink(+25) + HighVal(+15) = 120
            Assert.Equal(120, queue(0).PriorityScore)
            Assert.Null(queue(0).DaysSinceLastAudit)
            ' 2: Overdue(+35) + Moderate(+15) = 50
            Assert.Equal(50, queue(1).PriorityScore)
            Assert.Equal(45, queue(1).DaysSinceLastAudit)
            ' 3: 0
            Assert.Equal(0, queue(2).PriorityScore)
            Assert.Equal("Routine Cycle Check", queue(2).PriorityReason)
        End Sub

        <Fact>
        Public Async Function InventoryAuditService_GetAuditPriorityQueueAsync_IntegratesStores() As Task
            SessionContext.InitializeSession(5, "inv_clerk", UserRole.InventoryClerk, PermissionCodes.AllCodes)
            Dim todayStartUtc As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()

            Dim analytics As New Services.FakeAnalyticsStore()
            analytics.Products.Add(New Product() With {.Id = 1, .Sku = "FERT-001", .Name = "Urea", .IsActive = True})
            analytics.Batches.Add(New StockBatch() With {.Id = 10, .ProductId = 1, .QuantityRemaining = 20, .UnitCost = 600D, .ReceiptDate = todayStartUtc.AddDays(-5)})
            analytics.NetSales(1) = 90
            analytics.ShrinkageProductIds.Add(1)

            Dim ops As New Services.FakeOperationsStore()
            Dim svc As New InventoryAuditService(New Services.FakeInventoryTxRunner(), New Services.FakeCatalogStore(), ops, analytics)

            Dim queue = Await svc.GetAuditPriorityQueueAsync()
            Assert.Equal(todayStartUtc.AddDays(-29), analytics.LastWindowStartUtc)
            Assert.Equal(todayStartUtc.AddDays(1), analytics.LastWindowEndUtcExclusive)
            Dim top = Assert.Single(queue)
            Assert.Equal(1, top.ProductId)
            Assert.Equal(120, top.PriorityScore)
        End Function

        <Fact>
        Public Sub InventoryPdfReportExporter_GenerateShrinkageDisposalPdf_RendersValidPdf()
            Assert.Throws(Of ArgumentNullException)(Function() InventoryPdfReportExporter.GenerateShrinkageDisposalPdf(Nothing, "Dec 2026"))

            Dim records As ShrinkageRecord() = {
                New ShrinkageRecord() With {
                    .Id = 1,
                    .ProductId = 6,
                    .ProductName = "Malathion 57 EC",
                    .StockBatchId = 14,
                    .QuantityLost = 4,
                    .UnitCost = 360D,
                    .TotalValue = 1440D,
                    .Reason = "Expired",
                    .AuthorizedBy = "manager",
                    .RecordedDate = DateTime.UtcNow
                }
            }
            Dim pdf = InventoryPdfReportExporter.GenerateShrinkageDisposalPdf(records, "Dec 2026")
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf.PdfBytes, 0, 5))
            Assert.NotEmpty(pdf.PageImages)
        End Sub

        <Trait("Category", "CUJ")>
        <Fact>
        Public Async Function Wave2Cuj_LotVisibility_AuditPriority_And_DisposalPdf() As Task
            Dim invConn As String = Environment.GetEnvironmentVariable("VISTA_TEST_CONN_INV")
            Dim adminConn As String = Environment.GetEnvironmentVariable("VISTA_TEST_CONN_ADMIN")
            Assert.False(String.IsNullOrWhiteSpace(invConn))
            Assert.False(String.IsNullOrWhiteSpace(adminConn))

            Dim factory As New DbConnectionFactory(invConn)
            Dim txRunner As New MySqlInventoryTransactionRunner(factory)
            Dim catStore As New InventoryCatalogStore(factory)
            Dim opsStore As New StockOperationsStore(factory)
            Dim anaStore As New InventoryAnalyticsStore(factory)
            Dim audSvc As New InventoryAuditService(txRunner, catStore, opsStore, anaStore)

            Using admin As New MySqlConnection(adminConn)
                admin.Open()
                Using ins As MySqlCommand = admin.CreateCommand()
                    ins.CommandText =
                        "INSERT INTO Inv_StockBatches (ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, SupplierLotNumber, SourceApp, CreatedBy, CreatedAt, RowVersion) " &
                        "VALUES (1, 10, 10, 850.0000, 8500.00, 8500.00, UTC_TIMESTAMP(6), 'LOT-INV-W2-99', 'VISTA.Procurement', 'p_clerk', UTC_TIMESTAMP(6), 1);"
                    ins.ExecuteNonQuery()
                End Using

                Try
                    SessionContext.InitializeSession(5, "inv_clerk", UserRole.InventoryClerk, PermissionCodes.AllCodes)
                    Dim detail = Await anaStore.GetProductDetailDataAsync(1, DateTime.UtcNow.AddDays(-30))
                    Assert.Contains(detail.Batches, Function(b) b.SupplierLotNumber = "LOT-INV-W2-99")

                    Dim queue = Await audSvc.GetAuditPriorityQueueAsync()
                    Assert.NotEmpty(queue)
                Finally
                    Using del As MySqlCommand = admin.CreateCommand()
                        del.CommandText = "DELETE FROM Inv_StockBatches WHERE SupplierLotNumber = 'LOT-INV-W2-99';"
                        del.ExecuteNonQuery()
                    End Using
                End Try
            End Using
        End Function
    End Class
End Namespace
