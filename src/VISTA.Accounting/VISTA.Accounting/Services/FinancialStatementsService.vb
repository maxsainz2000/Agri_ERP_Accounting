Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Accounting.Calculators
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Repositories
Imports VISTA.Shared.Data

Namespace Services
    Public NotInheritable Class FinancialStatementsService
        Private ReadOnly _glStore As IGeneralLedgerStore

        Public Sub New(glStore As IGeneralLedgerStore)
            If glStore Is Nothing Then Throw New ArgumentNullException(NameOf(glStore))
            _glStore = glStore
        End Sub

        Public Async Function GetTrialBalanceAsync(
            mode As TrialBalanceMode,
            asOfManilaDate As Date,
            Optional ct As CancellationToken = Nothing) As Task(Of TrialBalanceReport)

            AccountingRoleGuard.AssertCanRead()
            If Not [Enum].IsDefined(GetType(TrialBalanceMode), mode) Then
                Throw New ArgumentOutOfRangeException(NameOf(mode))
            End If
            ValidateYear(asOfManilaDate.Year, NameOf(asOfManilaDate))

            Dim fyStartUtc As DateTime = AccountingDateNormalization.GetManilaYearBoundsUtc(asOfManilaDate.Year).StartUtc
            Dim asOfUtcExclusive As DateTime = ManilaBusinessClock.GetDayBoundsUtc(asOfManilaDate.Date).EndUtcExclusive

            Dim accounts As IReadOnlyList(Of ChartOfAccount) = Await _glStore.GetChartOfAccountsAsync(False, ct).ConfigureAwait(False)
            Dim priorActivity As IReadOnlyList(Of GlAccountActivityRow) = Await _glStore.GetGlActivityByAccountAndTypeAsync(Nothing, fyStartUtc, Nothing, ct).ConfigureAwait(False)
            Dim currentActivity As IReadOnlyList(Of GlAccountActivityRow) = Await _glStore.GetGlActivityByAccountAndTypeAsync(fyStartUtc, asOfUtcExclusive, Nothing, ct).ConfigureAwait(False)

            Return FinancialStatementArticulationCalculator.ComputeTrialBalance(
                mode, asOfManilaDate.Date, asOfUtcExclusive, accounts, priorActivity, currentActivity)
        End Function

        Public Async Function GetBalanceSheetAsync(
            asOfManilaDate As Date,
            Optional ct As CancellationToken = Nothing) As Task(Of BalanceSheetReport)

            AccountingRoleGuard.AssertCanRead()
            ValidateYear(asOfManilaDate.Year, NameOf(asOfManilaDate))

            Dim asOfUtcExclusive As DateTime = ManilaBusinessClock.GetDayBoundsUtc(asOfManilaDate.Date).EndUtcExclusive
            Dim accounts As IReadOnlyList(Of ChartOfAccount) = Await _glStore.GetChartOfAccountsAsync(False, ct).ConfigureAwait(False)
            Dim cumulativeActivity As IReadOnlyList(Of GlAccountActivityRow) = Await _glStore.GetGlActivityByAccountAndTypeAsync(Nothing, asOfUtcExclusive, Nothing, ct).ConfigureAwait(False)

            Return FinancialStatementArticulationCalculator.ComputeBalanceSheet(
                asOfManilaDate.Date, asOfUtcExclusive, accounts, cumulativeActivity)
        End Function

        Public Async Function GetCashFlowStatementAsync(
            scope As ReportPeriodScope,
            year As Integer,
            Optional periodOrMonth As Integer = 1,
            Optional ct As CancellationToken = Nothing) As Task(Of CashFlowReport)

            AccountingRoleGuard.AssertCanRead()
            Dim resolved = ResolveScopeBounds(scope, year, periodOrMonth)

            Dim accounts As IReadOnlyList(Of ChartOfAccount) = Await _glStore.GetChartOfAccountsAsync(False, ct).ConfigureAwait(False)
            Dim beginningCash As Decimal = Await _glStore.GetBeginningCashBalanceAsync(resolved.StartUtc, resolved.EndUtc, ct).ConfigureAwait(False)
            Dim expectedEndingCash As Decimal = Await _glStore.GetEndingCashBalanceAsync(resolved.EndUtc, ct).ConfigureAwait(False)
            Dim periodActivity As IReadOnlyList(Of GlAccountActivityRow) = Await _glStore.GetGlActivityByAccountAndTypeAsync(resolved.StartUtc, resolved.EndUtc, Nothing, ct).ConfigureAwait(False)

            Return FinancialStatementArticulationCalculator.ComputeIndirectCashFlow(
                resolved.PeriodLabel, resolved.StartUtc, resolved.EndUtc, accounts, beginningCash, expectedEndingCash, periodActivity)
        End Function

        Public Async Function GetCashFlowStatementByRangeAsync(
            startManilaDate As Date,
            endManilaDate As Date,
            Optional ct As CancellationToken = Nothing) As Task(Of CashFlowReport)

            AccountingRoleGuard.AssertCanRead()
            Dim sDate As Date = startManilaDate.Date
            Dim eDate As Date = endManilaDate.Date
            ValidateYear(sDate.Year, NameOf(startManilaDate))
            ValidateYear(eDate.Year, NameOf(endManilaDate))
            If sDate > eDate Then
                Throw New ArgumentException("Start date must not be after end date.", NameOf(startManilaDate))
            End If

            Dim startUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(sDate).StartUtc
            Dim endUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(eDate).EndUtcExclusive
            Dim periodLabel As String = $"{sDate:yyyy-MM-dd} to {eDate:yyyy-MM-dd} (PHT)"

            Dim accounts As IReadOnlyList(Of ChartOfAccount) = Await _glStore.GetChartOfAccountsAsync(False, ct).ConfigureAwait(False)
            Dim beginningCash As Decimal = Await _glStore.GetBeginningCashBalanceAsync(startUtc, endUtc, ct).ConfigureAwait(False)
            Dim expectedEndingCash As Decimal = Await _glStore.GetEndingCashBalanceAsync(endUtc, ct).ConfigureAwait(False)
            Dim periodActivity As IReadOnlyList(Of GlAccountActivityRow) = Await _glStore.GetGlActivityByAccountAndTypeAsync(startUtc, endUtc, Nothing, ct).ConfigureAwait(False)

            Return FinancialStatementArticulationCalculator.ComputeIndirectCashFlow(
                periodLabel, startUtc, endUtc, accounts, beginningCash, expectedEndingCash, periodActivity)
        End Function

        Public Async Function GetCombinedAgingAsync(
            asOfManilaDate As Date,
            Optional ct As CancellationToken = Nothing) As Task(Of CombinedAgingReport)

            AccountingRoleGuard.AssertCanRead()
            ValidateYear(asOfManilaDate.Year, NameOf(asOfManilaDate))

            Dim asOfUtcExclusive As DateTime = ManilaBusinessClock.GetDayBoundsUtc(asOfManilaDate.Date).EndUtcExclusive
            Dim arCandidates As IReadOnlyList(Of RawArAgingCandidate) = Await _glStore.GetArAgingRawAsync(asOfUtcExclusive, ct).ConfigureAwait(False)
            Dim apCandidates As IReadOnlyList(Of RawApAgingCandidate) = Await _glStore.GetApAgingRawAsync(asOfUtcExclusive, ct).ConfigureAwait(False)

            Return FinancialStatementArticulationCalculator.ComputeAgingSchedule(asOfManilaDate.Date, arCandidates, apCandidates)
        End Function

        Public Async Function GetSubLedgerReconciliationAsync(
            scope As ReportPeriodScope,
            year As Integer,
            Optional periodOrMonth As Integer = 1,
            Optional ct As CancellationToken = Nothing) As Task(Of SubLedgerReconciliationSummary)

            AccountingRoleGuard.AssertCanRead()
            Dim resolved = ResolveScopeBounds(scope, year, periodOrMonth)
            Dim raw As SubLedgerReconciliationRawData = Await _glStore.GetSubLedgerReconciliationRawAsync(resolved.StartUtc, resolved.EndUtc, resolved.EndUtc, ct).ConfigureAwait(False)
            Return FinancialStatementArticulationCalculator.BuildSubLedgerReconciliation(resolved.PeriodLabel, resolved.EndUtc, raw)
        End Function

        Private Shared Function ResolveScopeBounds(scope As ReportPeriodScope, year As Integer, periodOrMonth As Integer) As (StartUtc As DateTime, EndUtc As DateTime, PeriodLabel As String)
            If Not [Enum].IsDefined(GetType(ReportPeriodScope), scope) Then
                Throw New ArgumentOutOfRangeException(NameOf(scope))
            End If

            Select Case scope
                Case ReportPeriodScope.Monthly
                    Dim b = AccountingDateNormalization.GetManilaMonthBoundsUtc(year, periodOrMonth)
                    Return (b.StartUtc, b.EndUtcExclusive, $"{year}-{periodOrMonth:D2} (PHT)")
                Case ReportPeriodScope.Quarterly
                    Dim b = AccountingDateNormalization.GetManilaQuarterBoundsUtc(year, periodOrMonth)
                    Return (b.StartUtc, b.EndUtcExclusive, $"{year}-Q{periodOrMonth} (PHT)")
                Case Else
                    Dim b = AccountingDateNormalization.GetManilaYearBoundsUtc(year)
                    Return (b.StartUtc, b.EndUtcExclusive, $"{year} (PHT)")
            End Select
        End Function

        Private Shared Sub ValidateYear(year As Integer, paramName As String)
            If year < 2000 OrElse year > 2100 Then
                Throw New ArgumentOutOfRangeException(paramName, "Year must be between 2000 and 2100.")
            End If
        End Sub
    End Class
End Namespace
