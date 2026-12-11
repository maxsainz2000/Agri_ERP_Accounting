Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Text
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Exporting
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports Xunit

Namespace Exporting
    Public Class AccountingPdfExporterTests
        Private Shared Function SampleSeller() As VatConfigurationSnapshot
            Return New VatConfigurationSnapshot() With {
                .BusinessName = "Villon Farm Supply",
                .BusinessAddress = "National Highway, Bukidnon",
                .BusinessTIN = "123-456-789-000",
                .IsVatRegistered = True,
                .VatRate = 0.12D
            }
        End Function

        <Fact>
        Public Sub GenerateGlAndStatementPdfs_ProduceValidPdfHeadersAndImages()
            Dim seller = SampleSeller()
            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
            Dim todayManila As Date = ManilaBusinessClock.TodayManila()

            Dim tb As New TrialBalanceReport() With {
                .Mode = TrialBalanceMode.Adjusted,
                .AsOfManilaDate = todayManila,
                .TotalDebit = 50000D,
                .TotalCredit = 50000D,
                .IsBalanced = True,
                .Rows = New TrialBalanceRow() {
                    New TrialBalanceRow() With {.AccountCode = "1010", .AccountName = "Cash on Hand", .AccountType = GlAccountType.Asset, .DebitBalance = 50000D},
                    New TrialBalanceRow() With {.AccountCode = "3010", .AccountName = "Owner's Capital", .AccountType = GlAccountType.Equity, .CreditBalance = 50000D}
                }
            }
            Dim tbPdf = QuestPdfReportExporter.GenerateTrialBalancePdf(tb, seller)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(tbPdf.PdfBytes, 0, 5))
            Assert.NotEmpty(tbPdf.PageImages)

            Dim bs As New BalanceSheetReport() With {
                .AsOfManilaDate = todayManila,
                .TotalAssets = 50000D,
                .TotalLiabilities = 0D,
                .TotalEquity = 50000D,
                .IsBalanced = True,
                .Assets = New FinancialStatementLineDto() {New FinancialStatementLineDto() With {.AccountCode = "1010", .AccountName = "Cash on Hand", .Amount = 50000D}},
                .Equity = New FinancialStatementLineDto() {New FinancialStatementLineDto() With {.AccountCode = "3010", .AccountName = "Owner's Capital", .Amount = 50000D}}
            }
            Dim bsPdf = QuestPdfReportExporter.GenerateBalanceSheetPdf(bs, seller)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(bsPdf.PdfBytes, 0, 5))

            Dim cf As New CashFlowReport() With {
                .PeriodLabel = "2026-12 (PHT)",
                .NetIncome = 5000D,
                .NetOperatingCashFlow = 5000D,
                .NetChangeInCash = 5000D,
                .BeginningCash = 45000D,
                .EndingCash = 50000D,
                .ExpectedEndingCash = 50000D,
                .IsReconciled = True
            }
            Dim cfPdf = QuestPdfReportExporter.GenerateCashFlowPdf(cf, seller)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(cfPdf.PdfBytes, 0, 5))

            Dim aging As New CombinedAgingReport() With {
                .AsOfManilaDate = todayManila,
                .ArTotal = 1500D,
                .ArBucket0To30 = 1500D,
                .ArRows = New CombinedAgingRow() {New CombinedAgingRow() With {.PartyName = "Juan", .AgeDays = 10, .Bucket0To30 = 1500D, .Balance = 1500D}},
                .ApTotal = 2500D,
                .ApBucket31To60 = 2500D,
                .ApRows = New CombinedAgingRow() {New CombinedAgingRow() With {.PartyName = "AgriChem", .ReferenceNumber = "GR-001", .AgeDays = 35, .Bucket31To60 = 2500D, .Balance = 2500D}}
            }
            Dim agingPdf = QuestPdfReportExporter.GenerateCombinedAgingPdf(aging, seller)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(agingPdf.PdfBytes, 0, 5))

            Dim ledger As New AccountLedgerReportDto() With {
                .AccountCode = "1010",
                .AccountName = "Cash on Hand",
                .AccountType = GlAccountType.Asset,
                .NormalBalance = GlNormalBalance.Debit,
                .StartUtc = nowUtc.AddDays(-7),
                .EndUtcExclusive = nowUtc,
                .OpeningBalance = 0D,
                .ClosingBalance = 1000D,
                .TotalDebit = 1000D,
                .Rows = New AccountLedgerRowDto() {New AccountLedgerRowDto() With {.EntryDateUtc = nowUtc, .JournalNumber = "JE-POS-2026-0001", .SourceReference = "OR-001", .Description = "Cash Sale", .Debit = 1000D, .RunningBalance = 1000D}}
            }
            Dim ledgerPdf = QuestPdfReportExporter.GenerateAccountLedgerPdf(ledger, seller)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(ledgerPdf.PdfBytes, 0, 5))
        End Sub
    End Class
End Namespace
