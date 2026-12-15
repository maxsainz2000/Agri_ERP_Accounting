Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.IO
Imports System.Text
Imports VISTA.Accounting.Domain

Namespace Exporting
    ''' <summary>
    ''' UTF-8 BOM RFC-4180 CSV exporter with spreadsheet formula-injection neutralization.
    ''' </summary>
    Public NotInheritable Class CsvReportExporter
        Private Sub New()
        End Sub

        Public Shared Function SanitizeFileName(raw As String) As String
            If String.IsNullOrWhiteSpace(raw) Then Return "VISTA_Report"
            Dim invalid As Char() = Path.GetInvalidFileNameChars()
            Dim sb As New StringBuilder(raw.Length)
            For Each ch As Char In raw.Trim()
                If Array.IndexOf(invalid, ch) >= 0 OrElse ch = " "c Then
                    sb.Append("_"c)
                Else
                    sb.Append(ch)
                End If
            Next
            Dim cleaned As String = sb.ToString().Trim("_"c)
            Return If(String.IsNullOrWhiteSpace(cleaned), "VISTA_Report", cleaned)
        End Function

        Public Shared Function ExportIncomeStatementCsv(
            statement As IncomeStatementDto,
            expenses As IReadOnlyList(Of ExpenseRecord),
            sellerConfig As VatConfigurationSnapshot) As Byte()

            If statement Is Nothing Then Throw New ArgumentNullException(NameOf(statement))
            If expenses Is Nothing Then Throw New ArgumentNullException(NameOf(expenses))
            If sellerConfig Is Nothing Then Throw New ArgumentNullException(NameOf(sellerConfig))

            Return WriteCsvBytes(
                Sub(writer)
                    WriteSellerHeader(writer, "Income Statement (P&L)", statement.PeriodLabel, sellerConfig)
                    WriteRow(writer, "P&L SUMMARY")
                    WriteRow(writer, "Line Item", "Formula / Basis", "Amount (PHP)")
                    WriteCells(writer, CsvCell.Text("Gross Sales"), CsvCell.Text("Sum(GrossAmount where Qty > 0)"), CsvCell.Raw(FormatMoney(statement.GrossSales)))
                    WriteCells(writer, CsvCell.Text("Less: Sales Discounts"), CsvCell.Text("Sum(DiscountAmount where Qty > 0)"), CsvCell.Raw(FormatMoney(statement.SalesDiscounts)))
                    WriteCells(writer, CsvCell.Text("Less: Return & Void Reversals"), CsvCell.Text("Sum(-NetAmount where Qty < 0)"), CsvCell.Raw(FormatMoney(statement.ReturnAndVoidReversals)))
                    WriteCells(writer, CsvCell.Text("Less: Output VAT"), CsvCell.Text("Sum(OutputVat)"), CsvCell.Raw(FormatMoney(statement.TotalOutputVat)))
                    WriteCells(writer, CsvCell.Text("Net Sales (Ex-VAT)"), CsvCell.Text("Gross - Discounts - Reversals - Output VAT"), CsvCell.Raw(FormatMoney(statement.NetSalesExVat)))
                    WriteCells(writer, CsvCell.Text("Less: Cost of Goods Sold (COGS)"), CsvCell.Text("FIFO Sum(COGS)"), CsvCell.Raw(FormatMoney(statement.TotalCOGS)))
                    WriteCells(writer, CsvCell.Text("Gross Margin"), CsvCell.Text("Net Sales Ex-VAT - COGS"), CsvCell.Raw(FormatMoney(statement.GrossMargin)))
                    WriteCells(writer, CsvCell.Text("Gross Margin %"), CsvCell.Text("Gross Margin / Net Sales Ex-VAT"), CsvCell.Raw(statement.GrossMarginPercent.ToString("0.00", CultureInfo.InvariantCulture)))
                    WriteCells(writer, CsvCell.Text("Less: Shrinkage Expenses"), CsvCell.Text("GL 5020/5030 (Shrinkage & Audit Variance)"), CsvCell.Raw(FormatMoney(statement.ShrinkageExpenses)))
                    WriteCells(writer, CsvCell.Text("Less: Operating Expenses"), CsvCell.Text("GL 6xxx (Operating, Tax & Cash Short/Over)"), CsvCell.Raw(FormatMoney(statement.OperatingExpenses)))
                    WriteCells(writer, CsvCell.Text("Total Expenses"), CsvCell.Text("Shrinkage + Operating"), CsvCell.Raw(FormatMoney(statement.TotalExpenses)))
                    WriteCells(writer, CsvCell.Text("Net Income"), CsvCell.Text("Gross Margin - Total Expenses"), CsvCell.Raw(FormatMoney(statement.NetIncome)))
                    writer.WriteLine()

                    WriteRow(writer, "PER-PRODUCT MARGINS")
                    WriteRow(writer, "Product", "Net Units Sold", "Net Sales Ex-VAT", "COGS", "Gross Profit", "Margin %")
                    For Each p As ProductMarginDto In statement.ProductMargins
                        WriteCells(
                            writer,
                            CsvCell.Text(p.ProductName),
                            CsvCell.Raw(p.NetUnitsSold.ToString(CultureInfo.InvariantCulture)),
                            CsvCell.Raw(FormatMoney(p.NetSalesExVat)),
                            CsvCell.Raw(FormatMoney(p.TotalCOGS)),
                            CsvCell.Raw(FormatMoney(p.GrossProfit)),
                            CsvCell.Raw(p.MarginPercent.ToString("0.00", CultureInfo.InvariantCulture)))
                    Next
                    writer.WriteLine()

                    WriteRow(writer, "EXPENSE SCHEDULE")
                    WriteRow(writer, "Date (PHT)", "Category", "Source", "Description", "Amount", "Recorded By")
                    For Each exp As ExpenseRecord In expenses
                        WriteCells(
                            writer,
                            CsvCell.Raw(FormatManilaTimestamp(exp.RecordDate)),
                            CsvCell.Text(exp.Category),
                            CsvCell.Text(exp.SourceApp),
                            CsvCell.Text(exp.Description),
                            CsvCell.Raw(FormatMoney(exp.Amount)),
                            CsvCell.Text(exp.CreatedBy))
                    Next
                End Sub)
        End Function

        Public Shared Function ExportVatReturnCsv(
            vatReturn As VatReturn,
            sellerConfig As VatConfigurationSnapshot) As Byte()

            If vatReturn Is Nothing Then Throw New ArgumentNullException(NameOf(vatReturn))
            If sellerConfig Is Nothing Then Throw New ArgumentNullException(NameOf(sellerConfig))

            Return WriteCsvBytes(
                Sub(writer)
                    Dim periodText As String = If(
                        vatReturn.PeriodType = VatReturnPeriodType.Monthly,
                        $"{vatReturn.Year}-{vatReturn.Period:D2}",
                        $"{vatReturn.Year}-Q{vatReturn.Period}")

                    WriteSellerHeader(writer, $"BIR {vatReturn.FormType}", periodText, sellerConfig)
                    WriteRow(writer, "FormType", "Year", "Period", "AmendmentNumber", "FilingStatus", "FiledAt (PHT)", "FiledBy", "ExternalFilingReference")
                    WriteCells(
                        writer,
                        CsvCell.Text(vatReturn.FormType.ToString()),
                        CsvCell.Raw(vatReturn.Year.ToString(CultureInfo.InvariantCulture)),
                        CsvCell.Raw(vatReturn.Period.ToString(CultureInfo.InvariantCulture)),
                        CsvCell.Raw(vatReturn.AmendmentNumber.ToString(CultureInfo.InvariantCulture)),
                        CsvCell.Text(vatReturn.FilingStatus.ToString()),
                        CsvCell.Raw(If(vatReturn.FiledAt.HasValue, FormatManilaTimestamp(vatReturn.FiledAt.Value), String.Empty)),
                        CsvCell.Text(If(vatReturn.FiledBy, String.Empty)),
                        CsvCell.Text(If(vatReturn.ExternalFilingReference, String.Empty)))
                    writer.WriteLine()

                    WriteRow(writer, "BIR TOTALS")
                    WriteRow(writer, "Total Vatable Sales", "Total VAT-Exempt Sales", "Total Zero-Rated Sales", "Total Output VAT", "Total Vatable Purchases", "Total Input VAT", "VAT Payable")
                    WriteCells(
                        writer,
                        CsvCell.Raw(FormatMoney(vatReturn.TotalVatableSales)),
                        CsvCell.Raw(FormatMoney(vatReturn.TotalVatExemptSales)),
                        CsvCell.Raw(FormatMoney(vatReturn.TotalZeroRatedSales)),
                        CsvCell.Raw(FormatMoney(vatReturn.TotalOutputVat)),
                        CsvCell.Raw(FormatMoney(vatReturn.TotalVatablePurchases)),
                        CsvCell.Raw(FormatMoney(vatReturn.TotalInputVat)),
                        CsvCell.Raw(FormatMoney(vatReturn.VatPayable)))
                    writer.WriteLine()

                    If vatReturn.MonthlySubtotals IsNot Nothing AndAlso vatReturn.MonthlySubtotals.Count > 0 Then
                        WriteRow(writer, "QUARTERLY MONTH 1-3 SUBTOTALS")
                        If vatReturn.FormType = BirFormType.Form2551Q Then
                            WriteRow(writer, "Month #", "VAT-Exempt Sales")
                            For Each subRow As VatReturnMonthSubtotal In vatReturn.MonthlySubtotals.OrderBy(Function(m) m.MonthNumber)
                                WriteCells(
                                    writer,
                                    CsvCell.Text($"Month {subRow.MonthNumber}"),
                                    CsvCell.Raw(FormatMoney(subRow.VatExemptSales)))
                            Next
                        Else
                            WriteRow(writer, "Month #", "Vatable Sales", "VAT-Exempt Sales", "Zero-Rated Sales", "Output VAT")
                            For Each subRow As VatReturnMonthSubtotal In vatReturn.MonthlySubtotals.OrderBy(Function(m) m.MonthNumber)
                                WriteCells(
                                    writer,
                                    CsvCell.Text($"Month {subRow.MonthNumber}"),
                                    CsvCell.Raw(FormatMoney(subRow.VatableSales)),
                                    CsvCell.Raw(FormatMoney(subRow.VatExemptSales)),
                                    CsvCell.Raw(FormatMoney(subRow.ZeroRatedSales)),
                                    CsvCell.Raw(FormatMoney(subRow.OutputVat)))
                            Next
                        End If
                        writer.WriteLine()
                    End If

                    WriteRow(writer, "RETURN LINES")
                    WriteRow(writer, "Date (PHT)", "Module", "Source Table", "Source Row Id", "Treatment", "Vatable", "Exempt", "Zero-Rated", "Output VAT", "Input VAT")
                    If vatReturn.Lines IsNot Nothing Then
                        For Each ln As VatReturnLine In vatReturn.Lines
                            WriteCells(
                                writer,
                                CsvCell.Raw(FormatManilaTimestamp(ln.TransactionDate)),
                                CsvCell.Text(ln.SourceModule),
                                CsvCell.Text(ln.SourceTable),
                                CsvCell.Raw(ln.SourceRowId.ToString(CultureInfo.InvariantCulture)),
                                CsvCell.Text(ln.Treatment.ToString()),
                                CsvCell.Raw(FormatMoney(ln.VatableAmount)),
                                CsvCell.Raw(FormatMoney(ln.VatExemptAmount)),
                                CsvCell.Raw(FormatMoney(ln.ZeroRatedAmount)),
                                CsvCell.Raw(FormatMoney(ln.OutputVat)),
                                CsvCell.Raw(FormatMoney(ln.InputVat)))
                        Next
                    End If
                End Sub)
        End Function

        Public Shared Function ExportVatReliefCsv(summary As VatReliefSummaryDto) As Byte()
            If summary Is Nothing Then Throw New ArgumentNullException(NameOf(summary))

            Return WriteCsvBytes(
                Sub(writer)
                    Dim seller As New VatConfigurationSnapshot() With {
                        .BusinessName = summary.BusinessName,
                        .BusinessAddress = summary.BusinessAddress,
                        .BusinessTIN = summary.BusinessTIN
                    }
                    WriteSellerHeader(writer, $"BIR RELIEF ({summary.ReliefType})", summary.PeriodLabel, seller)
                    WriteRow(writer, "RELIEF TOTALS")
                    WriteRow(writer, "Record Count", "Total Vatable", "Total VAT-Exempt", "Total Zero-Rated", "Total VAT")
                    WriteCells(
                        writer,
                        CsvCell.Raw(summary.TotalLineCount.ToString(CultureInfo.InvariantCulture)),
                        CsvCell.Raw(FormatMoney(summary.TotalVatableAmount)),
                        CsvCell.Raw(FormatMoney(summary.TotalVatExemptAmount)),
                        CsvCell.Raw(FormatMoney(summary.TotalZeroRatedAmount)),
                        CsvCell.Raw(FormatMoney(summary.TotalVatAmount)))
                    writer.WriteLine()

                    WriteRow(writer, "PERIOD TRANSACTIONS")
                    WriteRow(writer, "Date (PHT)", "Reference #", "Party Name", "Treatment", "Vatable", "Exempt", "Zero-Rated", "VAT")
                    For Each row As VatReliefRowDto In summary.Lines
                        WriteCells(
                            writer,
                            CsvCell.Raw(row.TransactionDateManila.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                            CsvCell.Text(row.ReferenceNumber),
                            CsvCell.Text(row.PartyName),
                            CsvCell.Text(row.Treatment.ToString()),
                            CsvCell.Raw(FormatMoney(row.VatableAmount)),
                            CsvCell.Raw(FormatMoney(row.VatExemptAmount)),
                            CsvCell.Raw(FormatMoney(row.ZeroRatedAmount)),
                            CsvCell.Raw(FormatMoney(row.VatAmount)))
                    Next
                    writer.WriteLine()

                    WriteRow(writer, "TRAILING 12-MONTH TREND")
                    WriteRow(writer, "Period", "Records", "Total Vatable", "Total VAT")
                    For Each tr As VatReliefTrendRowDto In summary.MonthlyTrend
                        WriteCells(
                            writer,
                            CsvCell.Text(tr.PeriodLabel),
                            CsvCell.Raw(tr.RecordCount.ToString(CultureInfo.InvariantCulture)),
                            CsvCell.Raw(FormatMoney(tr.TotalVatableAmount)),
                            CsvCell.Raw(FormatMoney(tr.TotalVatAmount)))
                    Next
                End Sub)
        End Function

        Public Shared Function ExportTamperAuditCsv(
            auditResult As ChainAuditRunResult,
            incidents As IReadOnlyList(Of TamperAuditLogEntry),
            sellerConfig As VatConfigurationSnapshot) As Byte()

            If incidents Is Nothing Then Throw New ArgumentNullException(NameOf(incidents))
            If sellerConfig Is Nothing Then Throw New ArgumentNullException(NameOf(sellerConfig))

            Return WriteCsvBytes(
                Sub(writer)
                    Dim scope As String = If(auditResult IsNot Nothing, auditResult.ScopeLabel, "All Logged Incidents")
                    WriteSellerHeader(writer, "Receipt Integrity Tamper Audit", scope, sellerConfig)
                    If auditResult Is Nothing Then
                        WriteRow(writer, "Scan Summary", "No chain scan executed in current session")
                    Else
                        WriteRow(writer, "Scope", "Scanned", "Valid", "Missing Integrity", "Chain Breaks", "Hash Mismatches", "Payload Mismatches", "Logged")
                        WriteCells(
                            writer,
                            CsvCell.Text(auditResult.ScopeLabel),
                            CsvCell.Raw(auditResult.TotalReceiptsScanned.ToString(CultureInfo.InvariantCulture)),
                            CsvCell.Raw(auditResult.ValidCount.ToString(CultureInfo.InvariantCulture)),
                            CsvCell.Raw(auditResult.MissingIntegrityCount.ToString(CultureInfo.InvariantCulture)),
                            CsvCell.Raw(auditResult.ChainBreakCount.ToString(CultureInfo.InvariantCulture)),
                            CsvCell.Raw(auditResult.HashMismatchCount.ToString(CultureInfo.InvariantCulture)),
                            CsvCell.Raw(auditResult.PayloadMismatchCount.ToString(CultureInfo.InvariantCulture)),
                            CsvCell.Raw(auditResult.IncidentsLoggedCount.ToString(CultureInfo.InvariantCulture)))
                    End If
                    writer.WriteLine()

                    WriteRow(writer, "TAMPER INCIDENTS")
                    WriteRow(writer, "Detected (PHT)", "Receipt Id", "Receipt #", "Tamper Kind", "Service", "Expected Value", "Actual Value", "Additional Context JSON", "Source App", "Operating User", "Machine Name")
                    For Each entry As TamperAuditLogEntry In incidents
                        WriteCells(
                            writer,
                            CsvCell.Raw(FormatManilaTimestamp(entry.DetectedAt)),
                            CsvCell.Raw(entry.ReceiptId.ToString(CultureInfo.InvariantCulture)),
                            CsvCell.Text(entry.ReceiptNumber),
                            CsvCell.Text(entry.TamperKind),
                            CsvCell.Text(entry.DetectedByService),
                            CsvCell.Text(If(entry.ExpectedValue, String.Empty)),
                            CsvCell.Text(If(entry.ActualValue, String.Empty)),
                            CsvCell.Text(If(entry.AdditionalContextJson, String.Empty)),
                            CsvCell.Text(entry.SourceApp),
                            CsvCell.Text(entry.OperatingUser),
                            CsvCell.Text(entry.MachineName))
                    Next
                End Sub)
        End Function

        Private Shared Function WriteCsvBytes(writeAction As Action(Of StreamWriter)) As Byte()
            Using ms As New MemoryStream()
                Using writer As New StreamWriter(ms, New UTF8Encoding(encoderShouldEmitUTF8Identifier:=True), bufferSize:=4096, leaveOpen:=True)
                    writeAction(writer)
                    writer.Flush()
                End Using
                Return ms.ToArray()
            End Using
        End Function

        Private Shared Sub WriteSellerHeader(
            writer As StreamWriter,
            reportTitle As String,
            periodLabel As String,
            sellerConfig As VatConfigurationSnapshot)

            WriteRow(writer, "Report", reportTitle)
            WriteRow(writer, "Period / Scope", periodLabel)
            WriteRow(writer, "Business Name", If(sellerConfig.BusinessName, String.Empty))
            WriteRow(writer, "Business TIN", If(sellerConfig.BusinessTIN, String.Empty))
            WriteRow(writer, "Business Address", If(sellerConfig.BusinessAddress, String.Empty))
            writer.WriteLine()
        End Sub

        Private Structure CsvCell
            Public ReadOnly Value As String
            Public ReadOnly NeutralizeFormula As Boolean

            Private Sub New(rawValue As String, neutralize As Boolean)
                Value = If(rawValue, String.Empty)
                NeutralizeFormula = neutralize
            End Sub

            Public Shared Function Text(rawValue As String) As CsvCell
                Return New CsvCell(rawValue, True)
            End Function

            Public Shared Function Raw(rawValue As String) As CsvCell
                Return New CsvCell(rawValue, False)
            End Function
        End Structure

        Private Shared Sub WriteRow(writer As StreamWriter, ParamArray fields As String())
            Dim cells(fields.Length - 1) As CsvCell
            For i As Integer = 0 To fields.Length - 1
                cells(i) = CsvCell.Text(fields(i))
            Next
            WriteCells(writer, cells)
        End Sub

        Private Shared Sub WriteCells(writer As StreamWriter, ParamArray cells As CsvCell())
            Dim escaped(cells.Length - 1) As String
            For i As Integer = 0 To cells.Length - 1
                escaped(i) = EscapeCsvField(cells(i).Value, cells(i).NeutralizeFormula)
            Next
            writer.WriteLine(String.Join(",", escaped))
        End Sub

        Private Shared Function EscapeCsvField(raw As String, Optional neutralizeFormula As Boolean = True) As String
            Dim value As String = If(raw, String.Empty)
            If neutralizeFormula AndAlso value.Length > 0 Then
                Dim first As Char = value(0)
                If first = "="c OrElse first = "+"c OrElse first = "-"c OrElse first = "@"c OrElse first = ControlChars.Tab OrElse first = ControlChars.Cr Then
                    value = "'" & value
                End If
            End If

            If value.Contains(","c) OrElse value.Contains(""""c) OrElse value.Contains(ControlChars.Lf) OrElse value.Contains(ControlChars.Cr) Then
                Return """" & value.Replace("""", """""") & """"
            End If

            Return value
        End Function

        Private Shared Function FormatMoney(amount As Decimal) As String
            Return amount.ToString("0.00", CultureInfo.InvariantCulture)
        End Function

        Private Shared Function FormatManilaTimestamp(utc As DateTime) As String
            Return AccountingDateNormalization.ToManilaDateTime(utc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
        End Function
    End Class
End Namespace
