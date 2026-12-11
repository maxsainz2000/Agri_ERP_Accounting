Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Text
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Exporting
Imports VISTA.Shared.Finance
Imports VISTA.Shared.UI
Imports Xunit

Namespace SharedTests
    Public Class GlAndExportPrimitivesTests
        <Fact>
        Public Sub GlAccountCodes_Exposes25SystemCodesAndSubLedgerGuards()
            Assert.Equal(25, GlAccountCodes.AllSystemCodes.Count)
            Assert.Equal(3, GlAccountCodes.SubLedgerControlCodes.Count)
            Assert.True(GlAccountCodes.IsSubLedgerControlAccount(GlAccountCodes.AccountsReceivable))
            Assert.True(GlAccountCodes.IsSubLedgerControlAccount(" 1200 "))
            Assert.True(GlAccountCodes.IsSubLedgerControlAccount(GlAccountCodes.AccountsPayable))
            Assert.False(GlAccountCodes.IsSubLedgerControlAccount(GlAccountCodes.CashOnHand))
            Assert.False(GlAccountCodes.IsSubLedgerControlAccount(" "))
            Assert.Equal(1, CInt(PaymentMethod.Cash))
            Assert.Equal(4, CInt(PaymentMethod.Credit))
        End Sub

        <Fact>
        Public Sub JournalPostingBuilder_BuildsBalancedDraftAndRejectsInvalidInputs()
            Dim utcNow As New DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc)
            Dim draft = New JournalPostingBuilder() _
                .AddDebit(GlAccountCodes.Inventory, 100.125D, "Stock receipt") _
                .AddDebit(GlAccountCodes.InputVat, 12.015D, "Input VAT") _
                .AddCredit(GlAccountCodes.AccountsPayable, 112.14D, "Vendor AP") _
                .Build(JournalEntryType.Operational, "VISTA.Procurement", "GR-2026-0001", 12, utcNow, "Receive PO-0001", "p_clerk")

            Assert.Equal(JournalEntryType.Operational, draft.EntryType)
            Assert.Equal("VISTA.Procurement", draft.SourceApp)
            Assert.Equal("GR-2026-0001", draft.SourceReference)
            Assert.Equal(12, draft.PeriodId)
            Assert.Equal(utcNow, draft.EntryDateUtc)
            Assert.Equal("Receive PO-0001", draft.Description)
            Assert.Equal("p_clerk", draft.CreatedBy)
            Assert.Equal(3, draft.Lines.Count)
            Assert.Equal(112.14D, draft.TotalDebit)
            Assert.Equal(112.14D, draft.TotalCredit)

            Assert.Throws(Of ArgumentException)(Function() New JournalPostingBuilder().AddDebit(" ", 10D))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() New JournalPostingBuilder().AddDebit(GlAccountCodes.CashOnHand, 0D))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() New JournalPostingBuilder().AddCredit(GlAccountCodes.CashOnHand, -5D))

            Dim unbalanced = New JournalPostingBuilder().AddDebit("1010", 50D).AddCredit("4010", 40D)
            Assert.Throws(Of InvalidOperationException)(Function() unbalanced.Build(JournalEntryType.Operational, "App", "Ref", 1, utcNow, "Desc", "user"))

            Dim singleLine = New JournalPostingBuilder().AddDebit("1010", 50D)
            Assert.Throws(Of InvalidOperationException)(Function() singleLine.Build(JournalEntryType.Operational, "App", "Ref", 1, utcNow, "Desc", "user"))

            Dim twoLines = New JournalPostingBuilder().AddDebit("1010", 10D).AddCredit("4010", 10D)
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() twoLines.Build(CType(99, JournalEntryType), "App", "Ref", 1, utcNow, "Desc", "user"))
            Assert.Throws(Of ArgumentException)(Function() twoLines.Build(JournalEntryType.Operational, " ", "Ref", 1, utcNow, "Desc", "user"))
            Assert.Throws(Of ArgumentException)(Function() twoLines.Build(JournalEntryType.Operational, "App", " ", 1, utcNow, "Desc", "user"))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() twoLines.Build(JournalEntryType.Operational, "App", "Ref", 0, utcNow, "Desc", "user"))
            Assert.Throws(Of ArgumentException)(Function() twoLines.Build(JournalEntryType.Operational, "App", "Ref", 1, utcNow, " ", "user"))
            Assert.Throws(Of ArgumentException)(Function() twoLines.Build(JournalEntryType.Operational, "App", "Ref", 1, utcNow, "Desc", " "))
        End Sub

        <Fact>
        Public Sub VistaA4ReportTemplate_RendersFlatAndMultiSectionPdfAndSanitizesNames()
            Assert.Throws(Of ArgumentNullException)(Function() VistaA4ReportTemplate.Render(Nothing))
            Assert.Throws(Of ArgumentException)(Function() VistaA4ReportTemplate.Render(New ReportDocumentSpec()))
            Assert.Equal("VISTA_Report.pdf", VistaA4ReportTemplate.SanitizeFileName("   "))

            Dim flatSpec As New ReportDocumentSpec() With {
                .Title = "Trial Balance",
                .Subtitle = "As of 2026-12-31",
                .SellerName = "Villon Farm Supply",
                .SellerAddress = "Bukidnon",
                .SellerTin = "123-456-789-000",
                .Columns = New String() {"Code", "Account", "Debit", "Credit"},
                .FirstRightAlignedColumn = 2,
                .Rows = New IReadOnlyList(Of String)() {
                    New String() {"1010", "Cash on Hand", "₱1,000.00", "₱0.00"},
                    New String() {"3010", "Owner's Capital", "₱0.00", "₱1,000.00"}
                },
                .SummaryLines = New String() {"Total Debit: ₱1,000.00 | Total Credit: ₱1,000.00"},
                .FooterNote = "Confidential",
                .SuggestedFileName = "Trial Balance / 2026",
                .GeneratedAtUtc = New DateTime(2026, 12, 31, 8, 0, 0, DateTimeKind.Utc)
            }

            Dim flatResult As ReportPdfResult = VistaA4ReportTemplate.Render(flatSpec)
            Assert.Equal("Trial_Balance___2026.pdf", flatResult.SuggestedFileName)
            Assert.True(flatResult.PdfBytes.Length > 100)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(flatResult.PdfBytes, 0, 5))
            Assert.NotEmpty(flatResult.PageImages)

            Dim sectionSpec As New ReportDocumentSpec() With {
                .Title = "Multi Section Report",
                .Sections = New ReportTableSection() {
                    New ReportTableSection() With {
                        .Heading = "Section A",
                        .Columns = New String() {"Item", "Amount"},
                        .ColumnWeights = New Single() {2.0F, 1.0F},
                        .FirstRightAlignedColumn = 1,
                        .Rows = New IReadOnlyList(Of String)() {
                            New String() {"Cash", "₱500.00"}
                        },
                        .BoldRowIndices = New Integer() {0}
                    }
                }
            }
            Dim secResult As ReportPdfResult = VistaA4ReportTemplate.Render(sectionSpec)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(secResult.PdfBytes, 0, 5))
            Assert.NotEmpty(secResult.PageImages)
        End Sub

        <Fact>
        Public Sub NotificationItemDto_StoresPropertiesAndSeverity()
            Dim dto As New NotificationItemDto() With {
                .Title = "Low Stock",
                .Detail = "Urea 46-0-0 below threshold",
                .Severity = NotificationSeverity.Critical,
                .TargetTabKey = "Dashboard",
                .TargetSubTabKey = "Alerts"
            }
            Assert.Equal("Low Stock", dto.Title)
            Assert.Equal("Urea 46-0-0 below threshold", dto.Detail)
            Assert.Equal(NotificationSeverity.Critical, dto.Severity)
            Assert.Equal("Dashboard", dto.TargetTabKey)
            Assert.Equal("Alerts", dto.TargetSubTabKey)
        End Sub
    End Class
End Namespace
