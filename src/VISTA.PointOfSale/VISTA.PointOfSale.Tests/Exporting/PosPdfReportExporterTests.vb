Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Text
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Exporting
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports Xunit

Namespace Exporting
    Public Class PosPdfReportExporterTests
        <Fact>
        Public Sub GenerateZReadingXReadingAndSoaPdfs_ProduceValidPdfHeaders()
            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
            Dim vatCfg As New VatConfiguration() With {
                .BusinessName = "Villon Farm Supply",
                .BusinessAddress = "National Highway, Bukidnon",
                .BusinessTIN = "123-456-789-000"
            }
            Dim shift As New CashierShift() With {
                .Id = 1,
                .TerminalId = "POS-01",
                .CashierUsername = "cashier",
                .ClosedByUsername = "cashier",
                .OpeningFloat = 2000D,
                .OpenedAtUtc = nowUtc.AddHours(-8),
                .ClosedAtUtc = nowUtc,
                .Status = CashierShiftStatus.Closed
            }
            Dim act As New ShiftCashActivityTotals() With {
                .CashSalesCount = 5,
                .CashSalesTotal = 5500D,
                .GCashSalesCount = 2,
                .GCashSalesTotal = 1800D
            }

            Dim zPdf = PosPdfReportExporter.GenerateZReadingPdf(New ZReadingReport() With {
                .Shift = shift,
                .Activity = act,
                .ExpectedCash = 7500D,
                .ClosingFloat = 7500D,
                .CashVariance = 0D,
                .GrossSalesTotal = 7300D,
                .GeneratedAtUtc = nowUtc
            }, vatCfg)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(zPdf.PdfBytes, 0, 5))
            Assert.NotEmpty(zPdf.PageImages)

            Dim xPdf = PosPdfReportExporter.GenerateXReadingPdf(New XReadingReport() With {
                .Shift = shift,
                .Activity = act,
                .ExpectedCash = 7500D,
                .GrossSalesTotal = 7300D,
                .GeneratedAtUtc = nowUtc
            }, vatCfg)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(xPdf.PdfBytes, 0, 5))

            Dim soaPdf = PosPdfReportExporter.GenerateCustomerSoaPdf(
                New CreditAccount() With {.Id = 1, .CustomerName = "Maria Santos", .Phone = "09181234567", .TotalCreditExtended = 2000D, .TotalPaymentsReceived = 500D, .CurrentBalance = 1500D},
                New CreditTransactionHistoryItem() {New CreditTransactionHistoryItem() With {.TransactionNumber = "TX-001", .ReceiptNumber = "OR-001", .TransactionDate = nowUtc.AddDays(-5), .TotalAmount = 2000D}},
                New CreditPayment() {New CreditPayment() With {.PaymentDate = nowUtc.AddDays(-2), .PaymentMethod = PaymentMethod.Cash, .PaymentAmount = 500D, .ReceivedBy = "cashier"}},
                vatCfg)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(soaPdf.PdfBytes, 0, 5))
        End Sub
    End Class
End Namespace
