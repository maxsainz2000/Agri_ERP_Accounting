Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Text
Imports VISTA.Accounting.Domain

Namespace Calculators
    ''' <summary>
    ''' Pure plain-language financial insight generator ("What This Means") and automated early-warning engine.
    ''' </summary>
    Public NotInheritable Class WhatThisMeansCalculator
        Private Sub New()
        End Sub

        Public Shared Function ComputeOwnerDashboardSummary(
            snapshot As OperationalSnapshot,
            statement As IncomeStatementDto) As String

            If snapshot Is Nothing Then Throw New ArgumentNullException(NameOf(snapshot))
            If statement Is Nothing Then Throw New ArgumentNullException(NameOf(statement))

            Dim latestVat As String = If(snapshot.LatestVatReturnSummary, "No BIR returns generated yet")
            Dim sb As New StringBuilder()
            If statement.NetIncome >= 0D Then
                sb.Append($"Net profit is ₱{statement.NetIncome:N2} ({statement.GrossMarginPercent:N2}% gross margin). ")
            Else
                sb.Append($"Net loss is -₱{Math.Abs(statement.NetIncome):N2} ({statement.GrossMarginPercent:N2}% gross margin) after ₱{statement.TotalExpenses:N2} expenses. ")
            End If

            If snapshot.OverdueArCount > 0 Then
                sb.Append($"{snapshot.OverdueArCount} utang account(s) overdue 30+ days (AR ₱{snapshot.TotalArBalance:N2}). ")
            Else
                sb.Append($"AR ₱{snapshot.TotalArBalance:N2} (0 overdue). ")
            End If

            If snapshot.MonthGrossSales > 0D Then
                Dim creditShare As Decimal = snapshot.MonthCreditSales / snapshot.MonthGrossSales
                If creditShare > 0.30D Then
                    sb.Append($"Credit sales are {Math.Round(creditShare * 100D, 1, MidpointRounding.ToEven):N1}% of monthly gross. ")
                End If
            End If

            If snapshot.OverdueApCount > 0 AndAlso snapshot.ApproachingApDueCount > 0 Then
                sb.Append($"{snapshot.OverdueApCount} AP overdue & {snapshot.ApproachingApDueCount} due <=7d (AP ₱{snapshot.UnpaidApBalance:N2}). ")
            ElseIf snapshot.OverdueApCount > 0 Then
                sb.Append($"{snapshot.OverdueApCount} AP overdue (AP ₱{snapshot.UnpaidApBalance:N2}). ")
            ElseIf snapshot.ApproachingApDueCount > 0 Then
                sb.Append($"{snapshot.ApproachingApDueCount} AP due <=7d (AP ₱{snapshot.UnpaidApBalance:N2}). ")
            End If

            If snapshot.LowStockAlertCount > 0 Then
                sb.Append($"Inventory ₱{snapshot.TotalInventoryValuation:N2} ({snapshot.LowStockAlertCount} low-stock SKU(s)). ")
            Else
                sb.Append($"Inventory ₱{snapshot.TotalInventoryValuation:N2} ({snapshot.ActiveSkuCount} active SKUs). ")
            End If
            sb.Append($"BIR: {latestVat}.")

            Return sb.ToString().Trim()
        End Function

        Public Shared Function ComputeFinancialOverviewSummaryAndAlerts(
            snapshot As OperationalSnapshot,
            statement As IncomeStatementDto,
            periodLabel As String,
            liveTaxForm As String,
            liveTaxPayable As Decimal) As (Summary As String, Alerts As IReadOnlyList(Of FinancialAlertDto))

            If snapshot Is Nothing Then Throw New ArgumentNullException(NameOf(snapshot))
            If statement Is Nothing Then Throw New ArgumentNullException(NameOf(statement))

            Dim alerts As New List(Of FinancialAlertDto)()

            If snapshot.OverdueArCount > 0 Then
                alerts.Add(New FinancialAlertDto() With {
                    .Severity = "Critical",
                    .Category = "OverdueAr",
                    .Title = "Overdue Customer Utang (30+ Days)",
                    .Message = $"{snapshot.OverdueArCount} credit account(s) have unpaid balances inactive for 30+ days (Total AR: ₱{snapshot.TotalArBalance:N2})."
                })
            End If

            If snapshot.OverdueApCount > 0 Then
                alerts.Add(New FinancialAlertDto() With {
                    .Severity = "Critical",
                    .Category = "OverdueAp",
                    .Title = "Overdue Supplier Payables",
                    .Message = $"{snapshot.OverdueApCount} supplier AP balance(s) are past their Manila due date (Total AP: ₱{snapshot.UnpaidApBalance:N2})."
                })
            End If

            If snapshot.ApproachingApDueCount > 0 Then
                alerts.Add(New FinancialAlertDto() With {
                    .Severity = "Warning",
                    .Category = "ApproachingApDue",
                    .Title = "AP Due Within 7 Days",
                    .Message = $"{snapshot.ApproachingApDueCount} supplier invoice(s) are due within the next 7 Manila calendar days."
                })
            End If

            If snapshot.PriorMonthGrossSales > 0D Then
                Dim dropRatio As Decimal = (snapshot.PriorMonthGrossSales - snapshot.MonthGrossSales) / snapshot.PriorMonthGrossSales
                If dropRatio > 0.15D Then
                    alerts.Add(New FinancialAlertDto() With {
                        .Severity = "Warning",
                        .Category = "SalesDecline",
                        .Title = "Sales Velocity Decline (>15% MoM)",
                        .Message = $"Month-to-date gross sales (₱{snapshot.MonthGrossSales:N2}) are {Math.Round(dropRatio * 100D, 1, MidpointRounding.ToEven):N1}% below prior month (₱{snapshot.PriorMonthGrossSales:N2})."
                    })
                End If
            End If

            Dim elevatedCreditShare As Decimal? = Nothing
            If snapshot.MonthGrossSales > 0D Then
                Dim creditShare As Decimal = snapshot.MonthCreditSales / snapshot.MonthGrossSales
                If creditShare > 0.30D Then
                    elevatedCreditShare = Math.Round(creditShare * 100D, 1, MidpointRounding.ToEven)
                    alerts.Add(New FinancialAlertDto() With {
                        .Severity = "Warning",
                        .Category = "HighUtangShare",
                        .Title = "High Utang Credit Share (>30%)",
                        .Message = $"{elevatedCreditShare.Value:N1}% of this month's sales were issued on store credit."
                    })
                End If
            End If

            If snapshot.LowStockAlertCount > 0 Then
                alerts.Add(New FinancialAlertDto() With {
                    .Severity = "Warning",
                    .Category = "LowStock",
                    .Title = "Low-Stock SKUs Detected",
                    .Message = $"{snapshot.LowStockAlertCount} active SKU(s) are at or below reorder threshold."
                })
            End If

            If statement.GrossMargin < 0D OrElse statement.NetIncome < 0D Then
                alerts.Add(New FinancialAlertDto() With {
                    .Severity = "Critical",
                    .Category = "NegativeMargin",
                    .Title = "Negative Period Margin / Net Loss",
                    .Message = $"Net income for {periodLabel} is {FormatSignedPeso(statement.NetIncome)} (Gross Margin: {FormatSignedPeso(statement.GrossMargin)})."
                })
            End If

            If snapshot.CurrentPeriodIsClosed Then
                alerts.Add(New FinancialAlertDto() With {
                    .Severity = "Info",
                    .Category = "ClosedPeriod",
                    .Title = "Current Period Closed",
                    .Message = $"The current Manila accounting period ({periodLabel}) is closed; new operational postings are locked."
                })
            End If

            Dim latestVat As String = If(snapshot.LatestVatReturnSummary, String.Empty)
            Dim manilaToday As Date = AccountingDateNormalization.ToManilaDate(If(snapshot.AsOfUtc = DateTime.MinValue, DateTime.UtcNow, snapshot.AsOfUtc))
            Dim deadlineDate As Date? = ResolveUpcomingBirDeadline(manilaToday, liveTaxForm)
            Dim isPendingVatStatus As Boolean =
                String.IsNullOrWhiteSpace(latestVat) OrElse
                String.Equals(latestVat, "No BIR returns generated yet", StringComparison.OrdinalIgnoreCase) OrElse
                latestVat.Contains(": Generated", StringComparison.OrdinalIgnoreCase) OrElse
                latestVat.Contains(": Draft", StringComparison.OrdinalIgnoreCase)

            If isPendingVatStatus OrElse liveTaxPayable > 0D OrElse deadlineDate.HasValue Then
                Dim deadlineNote As String = If(deadlineDate.HasValue, $" BIR filing deadline: {deadlineDate.Value:yyyy-MM-dd} (PHT).", String.Empty)
                Dim latestDisplay As String = If(String.IsNullOrWhiteSpace(latestVat), "No BIR returns generated yet", latestVat)
                alerts.Add(New FinancialAlertDto() With {
                    .Severity = If(deadlineDate.HasValue, "Warning", "Info"),
                    .Category = "UnfiledTaxReturn",
                    .Title = $"Pending BIR Filing ({liveTaxForm})",
                    .Message = $"Estimated live {liveTaxForm} tax payable is {FormatSignedPeso(liveTaxPayable)}.{deadlineNote} Latest filing: {latestDisplay}."
                })
            End If

            Dim summary As New StringBuilder()
            If statement.NetIncome >= 0D Then
                summary.Append($"{periodLabel}: Net sales ₱{statement.NetSalesExVat:N2} ({statement.GrossMarginPercent:N2}% margin), profit ₱{statement.NetIncome:N2}. ")
            Else
                summary.Append($"{periodLabel}: Net sales ₱{statement.NetSalesExVat:N2} ({statement.GrossMarginPercent:N2}% margin), loss {FormatSignedPeso(statement.NetIncome)}. ")
            End If

            summary.Append($"AR ₱{snapshot.TotalArBalance:N2}, AP ₱{snapshot.UnpaidApBalance:N2}, inv ₱{snapshot.TotalInventoryValuation:N2} ({snapshot.LowStockAlertCount} low). ")
            If elevatedCreditShare.HasValue Then
                summary.Append($"Utang {elevatedCreditShare.Value:N1}%. ")
            End If
            summary.Append($"Live {liveTaxForm}: {FormatSignedPeso(liveTaxPayable)}. ")
            summary.Append(If(alerts.Count = 0, "No warnings.", $"{alerts.Count} warning(s)."))

            Return (summary.ToString().Trim(), alerts)
        End Function

        Public Shared Function ComputeIncomeStatementSummary(statement As IncomeStatementDto) As String
            If statement Is Nothing Then Throw New ArgumentNullException(NameOf(statement))

            Dim sb As New StringBuilder()
            sb.Append($"In {statement.PeriodLabel}, the store generated ₱{statement.NetSalesExVat:N2} in net ex-VAT revenue ")
            sb.Append($"after ₱{statement.SalesDiscounts:N2} in discounts, ₱{statement.ReturnAndVoidReversals:N2} in return/void reversals, and ₱{statement.TotalOutputVat:N2} in Output VAT. ")
            sb.Append($"Cost of goods sold was ₱{statement.TotalCOGS:N2}, leaving a gross margin of {FormatSignedPeso(statement.GrossMargin)} ({statement.GrossMarginPercent:N2}%). ")
            If statement.NetIncome >= 0D Then
                sb.Append($"After ₱{statement.ShrinkageExpenses:N2} shrinkage and ₱{statement.OperatingExpenses:N2} operating expenses, net income is ₱{statement.NetIncome:N2}.")
            Else
                sb.Append($"After ₱{statement.ShrinkageExpenses:N2} shrinkage and ₱{statement.OperatingExpenses:N2} operating expenses, net loss is {FormatSignedPeso(statement.NetIncome)}.")
            End If
            Return sb.ToString()
        End Function

        Public Shared Function ComputeSalesSummary(summary As AccountingSalesSummaryDto) As String
            If summary Is Nothing Then Throw New ArgumentNullException(NameOf(summary))

            If summary.TransactionCount = 0 AndAlso summary.TotalSales = 0D Then
                Return $"No completed POS sales transactions were recorded for {summary.PeriodLabel}."
            End If

            Dim topMethod As PaymentBreakdownRowDto = summary.PaymentBreakdown.FirstOrDefault()
            Dim topMethodText As String = If(
                topMethod IsNot Nothing AndAlso topMethod.TotalAmount > 0D,
                $"{topMethod.PaymentMethodName} led collections at {topMethod.PercentageShare:N2}% (₱{topMethod.TotalAmount:N2}). ",
                String.Empty)

            Return $"Across {summary.PeriodLabel}, {summary.TransactionCount} non-voided checkout(s) averaged ₱{summary.AverageTicket:N2} per ticket for ₱{summary.NetSalesInclVat:N2} net VAT-inclusive sales (₱{summary.NetSalesExVat:N2} ex-VAT). {topMethodText}Returns and voids reversed ₱{summary.ReturnAndVoidReversals:N2}."
        End Function

        Private Shared Function ResolveUpcomingBirDeadline(manilaToday As Date, liveTaxForm As String) As Date?
            Dim isQuarterly As Boolean =
                Not String.IsNullOrWhiteSpace(liveTaxForm) AndAlso
                (liveTaxForm.Contains("2550Q", StringComparison.OrdinalIgnoreCase) OrElse
                 liveTaxForm.Contains("2551Q", StringComparison.OrdinalIgnoreCase))

            If isQuarterly Then
                Dim isQuarterFilingMonth As Boolean = (manilaToday.Month = 1 OrElse manilaToday.Month = 4 OrElse manilaToday.Month = 7 OrElse manilaToday.Month = 10)
                If isQuarterFilingMonth AndAlso manilaToday.Day >= 18 AndAlso manilaToday.Day <= 25 Then
                    Return New Date(manilaToday.Year, manilaToday.Month, 25)
                End If
                Return Nothing
            End If

            If manilaToday.Day >= 15 AndAlso manilaToday.Day <= 20 Then
                Return New Date(manilaToday.Year, manilaToday.Month, 20)
            End If
            Return Nothing
        End Function

        Private Shared Function FormatSignedPeso(amount As Decimal) As String
            Return If(amount < 0D, $"-₱{Math.Abs(amount):N2}", $"₱{amount:N2}")
        End Function
    End Class
End Namespace
