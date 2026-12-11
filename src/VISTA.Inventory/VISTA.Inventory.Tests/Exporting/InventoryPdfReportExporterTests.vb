Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Text
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Exporting
Imports VISTA.Shared.Data
Imports Xunit

Namespace Exporting
    Public Class InventoryPdfReportExporterTests
        <Fact>
        Public Sub GenerateStockValuationAndAuditPdfs_ProduceValidPdfHeaders()
            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
            Dim dash As New StockDashboardDto() With {
                .TotalActiveProducts = 1,
                .TotalStockValue = 10000D,
                .LowStockCount = 0,
                .Products = New ProductDashboardRowDto() {
                    New ProductDashboardRowDto() With {.Sku = "FERT-001", .ProductName = "Complete Fertilizer", .CurrentStock = 10, .AverageUnitCost = 1000D, .RetailPrice = 1250D, .StockValue = 10000D, .StockStatus = "Healthy"}
                }
            }
            Dim valPdf = InventoryPdfReportExporter.GenerateStockValuationPdf(dash)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(valPdf.PdfBytes, 0, 5))
            Assert.NotEmpty(valPdf.PageImages)

            Dim audits As IReadOnlyList(Of StockAuditRecord) = New StockAuditRecord() {
                New StockAuditRecord() With {.AuditedAt = nowUtc, .ProductName = "Complete Fertilizer", .ExpectedQuantity = 10, .PhysicalCount = 9, .Variance = -1, .GlCostAdjusted = -1000D, .Reason = "Cycle Count"}
            }
            Dim auditPdf = InventoryPdfReportExporter.GenerateStockAuditPdf(audits)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(auditPdf.PdfBytes, 0, 5))
        End Sub
    End Class
End Namespace
