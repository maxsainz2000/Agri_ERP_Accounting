Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.IO
Imports QuestPDF.Fluent
Imports QuestPDF.Helpers
Imports QuestPDF.Infrastructure
Imports VISTA.Shared.Data

Namespace Global.VISTA.Shared.Exporting
    ''' <summary>
    ''' Shared QuestPDF 2026.5.0 (Community) A4 report renderer producing PDF bytes and 150 DPI PNG page previews.
    ''' </summary>
    Public NotInheritable Class VistaA4ReportTemplate
        Public Const MaxDetailRows As Integer = 500

        Shared Sub New()
            QuestPDF.Settings.License = LicenseType.Community
        End Sub

        Public Shared Function Render(spec As ReportDocumentSpec) As ReportPdfResult
            If spec Is Nothing Then
                Throw New ArgumentNullException(NameOf(spec))
            End If
            If String.IsNullOrWhiteSpace(spec.Title) Then
                Throw New ArgumentException("Report title is required.", NameOf(spec))
            End If

            Dim sections As New List(Of ReportTableSection)()
            If spec.Sections IsNot Nothing AndAlso spec.Sections.Count > 0 Then
                sections.AddRange(spec.Sections)
            ElseIf spec.Columns IsNot Nothing AndAlso spec.Columns.Count > 0 Then
                sections.Add(New ReportTableSection() With {
                    .Heading = spec.Title,
                    .Columns = spec.Columns,
                    .FirstRightAlignedColumn = spec.FirstRightAlignedColumn,
                    .Rows = If(spec.Rows, Array.Empty(Of IReadOnlyList(Of String))())
                })
            End If

            Dim summaryLines As IReadOnlyList(Of String) = If(spec.SummaryLines, Array.Empty(Of String)())
            Dim generatedManila As String = ManilaBusinessClock.ToManila(spec.GeneratedAtUtc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) & " PHT"
            Dim subtitleText As String = If(String.IsNullOrWhiteSpace(spec.Subtitle), generatedManila, $"{spec.Subtitle.Trim()} ({generatedManila})")

            Dim doc As IDocument = Document.Create(
                Sub(container)
                    container.Page(
                        Sub(page)
                            page.Size(PageSizes.A4)
                            page.Margin(24)
                            page.PageColor(Colors.White)
                            page.DefaultTextStyle(Function(x) x.FontSize(9).FontFamily("Segoe UI"))

                            page.Header().Element(Sub(c) ComposeHeader(c, spec, subtitleText))

                            page.Content().PaddingVertical(8).Column(
                                Sub(col)
                                    col.Spacing(10)
                                    If summaryLines.Count > 0 Then
                                        col.Item().Background("#F8FAFC").Border(0.5F).BorderColor("#CBD5E1").Padding(8).Column(
                                            Sub(sumCol)
                                                sumCol.Spacing(2)
                                                For Each sLine As String In summaryLines
                                                    sumCol.Item().Text(If(sLine, String.Empty)).FontSize(8.5F).FontColor("#0F172A")
                                                Next
                                            End Sub)
                                    End If

                                    For Each sec As ReportTableSection In sections
                                        If sec Is Nothing OrElse sec.Columns Is Nothing OrElse sec.Columns.Count = 0 Then
                                            Continue For
                                        End If
                                        If Not String.IsNullOrWhiteSpace(sec.Heading) Then
                                            col.Item().Text(sec.Heading).Bold().FontSize(11).FontColor("#1B4332")
                                        End If

                                        Dim boundedRows As IReadOnlyList(Of IReadOnlyList(Of String)) =
                                            If(sec.Rows, Array.Empty(Of IReadOnlyList(Of String))()).Take(MaxDetailRows).ToArray()
                                        Dim boldSet As New HashSet(Of Integer)(If(sec.BoldRowIndices, Array.Empty(Of Integer)()))

                                        col.Item().Table(
                                            Sub(tbl)
                                                tbl.ColumnsDefinition(
                                                    Sub(defs)
                                                        For i As Integer = 0 To sec.Columns.Count - 1
                                                            Dim weight As Single = 1.0F
                                                            If sec.ColumnWeights IsNot Nothing AndAlso i < sec.ColumnWeights.Count AndAlso sec.ColumnWeights(i) > 0F Then
                                                                weight = sec.ColumnWeights(i)
                                                            End If
                                                            defs.RelativeColumn(weight)
                                                        Next
                                                    End Sub)

                                                tbl.Header(
                                                    Sub(h)
                                                        For colIdx As Integer = 0 To sec.Columns.Count - 1
                                                            Dim cellContainer As IContainer = h.Cell().Background("#F1F5F9").BorderBottom(1).BorderColor("#CBD5E1").Padding(4)
                                                            If colIdx >= sec.FirstRightAlignedColumn Then
                                                                cellContainer = cellContainer.AlignRight()
                                                            End If
                                                            cellContainer.Text(If(sec.Columns(colIdx), String.Empty)).Bold().FontSize(8.5F)
                                                        Next
                                                    End Sub)

                                                For rowIdx As Integer = 0 To boundedRows.Count - 1
                                                    Dim rowValues As IReadOnlyList(Of String) = boundedRows(rowIdx)
                                                    Dim isBold As Boolean = boldSet.Contains(rowIdx)
                                                    For colIdx As Integer = 0 To sec.Columns.Count - 1
                                                        Dim val As String = If(rowValues IsNot Nothing AndAlso colIdx < rowValues.Count AndAlso rowValues(colIdx) IsNot Nothing, rowValues(colIdx), String.Empty)
                                                        Dim cellContainer As IContainer = tbl.Cell().BorderBottom(0.5F).BorderColor("#E2E8F0").Padding(4)
                                                        If colIdx >= sec.FirstRightAlignedColumn Then
                                                            cellContainer = cellContainer.AlignRight()
                                                        End If
                                                        Dim txt = cellContainer.Text(val).FontSize(8.5F)
                                                        If isBold Then
                                                            txt.Bold()
                                                        End If
                                                    Next
                                                Next
                                            End Sub)
                                    Next
                                End Sub)

                            page.Footer().PaddingTop(6).Row(
                                Sub(row)
                                    Dim leftText As String = If(String.IsNullOrWhiteSpace(spec.FooterNote), "Generated by VISTA Agricultural Retail ERP", spec.FooterNote.Trim())
                                    row.RelativeItem().Text(leftText).FontSize(8).FontColor("#475569")
                                    row.ConstantItem(90).AlignRight().Text(
                                        Sub(t)
                                            t.Span("Page ").FontSize(8).FontColor("#475569")
                                            t.CurrentPageNumber().FontSize(8).FontColor("#475569")
                                            t.Span(" of ").FontSize(8).FontColor("#475569")
                                            t.TotalPages().FontSize(8).FontColor("#475569")
                                        End Sub)
                                End Sub)
                        End Sub)
                End Sub)

            Dim pdfBytes As Byte() = doc.GeneratePdf()
            Dim images As IReadOnlyList(Of Byte()) = doc.GenerateImages(
                New ImageGenerationSettings() With {
                    .ImageFormat = QuestPDF.Infrastructure.ImageFormat.Png,
                    .RasterDpi = 150
                }).ToList()

            Dim rawName As String = If(String.IsNullOrWhiteSpace(spec.SuggestedFileName), $"{spec.Title}.pdf", spec.SuggestedFileName)
            Dim safeName As String = SanitizeFileName(rawName)
            If Not safeName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) Then
                safeName &= ".pdf"
            End If

            Return New ReportPdfResult() With {
                .SuggestedFileName = safeName,
                .PdfBytes = pdfBytes,
                .PageImages = images
            }
        End Function

        Private Shared Sub ComposeHeader(container As IContainer, spec As ReportDocumentSpec, subtitleText As String)
            Dim businessName As String = If(String.IsNullOrWhiteSpace(spec.SellerName), "VISTA Agricultural Retail", spec.SellerName.Trim())
            container.BorderBottom(1).BorderColor("#CBD5E1").PaddingBottom(6).Row(
                Sub(row)
                    row.RelativeItem().Column(
                        Sub(left)
                            left.Item().Text(businessName).Bold().FontSize(13).FontColor("#1B4332")
                            If Not String.IsNullOrWhiteSpace(spec.SellerAddress) Then
                                left.Item().Text(spec.SellerAddress.Trim()).FontSize(8.5F).FontColor("#475569")
                            End If
                            If Not String.IsNullOrWhiteSpace(spec.SellerTin) Then
                                left.Item().Text($"TIN: {spec.SellerTin.Trim()}").FontSize(8.5F).FontColor("#475569")
                            End If
                        End Sub)
                    row.ConstantItem(240).AlignRight().Column(
                        Sub(right)
                            right.Item().AlignRight().Text(spec.Title.Trim()).Bold().FontSize(12).FontColor("#0F172A")
                            right.Item().AlignRight().Text(subtitleText).FontSize(8.5F).FontColor("#475569")
                        End Sub)
                End Sub)
        End Sub

        Public Shared Function SanitizeFileName(raw As String) As String
            Dim value As String = If(raw, "VISTA_Report.pdf").Trim()
            If value.Length = 0 Then
                Return "VISTA_Report.pdf"
            End If

            Dim invalidChars As Char() = Path.GetInvalidFileNameChars()
            Dim sb As New System.Text.StringBuilder(value.Length)
            For Each ch As Char In value
                If Array.IndexOf(invalidChars, ch) >= 0 OrElse ch = "/"c OrElse ch = "\"c OrElse Char.IsWhiteSpace(ch) Then
                    sb.Append("_"c)
                Else
                    sb.Append(ch)
                End If
            Next
            Dim cleaned As String = sb.ToString().Trim("_"c)
            Return If(cleaned.Length = 0, "VISTA_Report.pdf", cleaned)
        End Function
    End Class
End Namespace
