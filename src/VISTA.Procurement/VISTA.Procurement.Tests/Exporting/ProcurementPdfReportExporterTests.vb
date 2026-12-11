Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Text
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Exporting
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports Xunit

Namespace Exporting
    Public Class ProcurementPdfReportExporterTests
        <Fact>
        Public Sub GeneratePurchaseOrderAndApAgingPdfs_ProduceValidPdfHeaders()
            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
            Dim po As New PurchaseOrder() With {
                .Id = 1,
                .OrderNumber = "PO-2026-0001",
                .VendorName = "AgriChem Supplies",
                .Status = PurchaseOrderStatus.Submitted,
                .OrderDate = nowUtc,
                .ExpectedDeliveryDate = nowUtc.AddDays(3),
                .TotalAmount = 10500D,
                .Lines = New List(Of PurchaseOrderLine) From {
                    New PurchaseOrderLine() With {.ProductName = "Complete Fertilizer 14-14-14", .DefaultVatTreatment = VatTreatment.Vatable, .QuantityOrdered = 10, .UnitCost = 1050D, .LineTotal = 10500D}
                }
            }
            Dim poPdf = ProcurementPdfReportExporter.GeneratePurchaseOrderPdf(po)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(poPdf.PdfBytes, 0, 5))
            Assert.NotEmpty(poPdf.PageImages)

            Dim aging As New ApAgingSummaryDto() With {
                .AsOfDateUtc = ManilaBusinessClock.GetDayBoundsUtc(New Date(2026, 12, 15)).StartUtc,
                .TotalOutstanding = 10500D,
                .Bucket0To30 = 10500D,
                .Rows = New ApAgingRowDto() {
                    New ApAgingRowDto() With {.VendorName = "AgriChem Supplies", .InvoiceNumber = "GR-2026-0001", .AgeDays = 10, .AgingBucket = "0-30", .BalanceAsOfDate = 10500D}
                }
            }
            Dim agingPdf = ProcurementPdfReportExporter.GenerateApAgingPdf(aging)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(agingPdf.PdfBytes, 0, 5))
            Assert.Equal("ApAging_20261215.pdf", agingPdf.SuggestedFileName)
        End Sub
    End Class
End Namespace
