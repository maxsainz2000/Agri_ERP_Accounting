Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Threading
Imports VISTA.Accounting.Calculators
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Repositories
Imports VISTA.Shared.Data

Namespace Services
    Public NotInheritable Class FinancialDashboardService
        Private ReadOnly _ledgerStore As ILedgerAndPeriodStore
        Private ReadOnly _vatStore As IVatReportingStore
        Private ReadOnly _glStore As IGeneralLedgerStore

        Public Sub New(ledgerStore As ILedgerAndPeriodStore, vatStore As IVatReportingStore, glStore As IGeneralLedgerStore)
            If ledgerStore Is Nothing Then Throw New ArgumentNullException(NameOf(ledgerStore))
            If vatStore Is Nothing Then Throw New ArgumentNullException(NameOf(vatStore))
            If glStore Is Nothing Then Throw New ArgumentNullException(NameOf(glStore))
            _ledgerStore = ledgerStore
            _vatStore = vatStore
            _glStore = glStore
        End Sub

        Public Async Function GetOwnerDashboardAsync(Optional ct As CancellationToken = Nothing) As Task(Of OwnerDashboardSummaryDto)
            AccountingRoleGuard.AssertCanReadOwnerDashboard()

            Dim bounds = ResolveCurrentManilaBounds()
            Dim snapshot As OperationalSnapshot = Await _ledgerStore.GetOperationalSnapshotAsync(
                bounds.TodayStartUtc,
                bounds.TodayEndUtc,
                bounds.MonthStartUtc,
                bounds.MonthEndUtc,
                bounds.ThirtyDaysAgoUtc,
                bounds.YearStartUtc,
                bounds.PriorMonthStartUtc,
                bounds.ApproachingApDueEndUtc,
                ct).ConfigureAwait(False)

            Dim accounts As IReadOnlyList(Of ChartOfAccount) = Await _glStore.GetChartOfAccountsAsync(False, ct).ConfigureAwait(False)
            Dim glActivity As IReadOnlyList(Of GlAccountActivityRow) = Await _glStore.GetGlActivityByAccountAndTypeAsync(bounds.MonthStartUtc, bounds.MonthEndUtc, Nothing, ct).ConfigureAwait(False)
            Dim agg = Await _ledgerStore.GetIncomeStatementAggregatesAsync(bounds.MonthStartUtc, bounds.MonthEndUtc, ct).ConfigureAwait(False)
            Dim statement As IncomeStatementDto = IncomeStatementCalculator.ComputeGlStatement(
                bounds.PeriodLabel,
                bounds.MonthStartUtc,
                bounds.MonthEndUtc,
                accounts,
                glActivity,
                agg.Revenue,
                agg.ProductMargins)

            Dim taxPreview As TaxPreviewScalarResult = Await _vatStore.GetLiveTaxPreviewScalarAsync(
                bounds.MonthStartUtc,
                bounds.MonthEndUtc,
                bounds.QuarterStartUtc,
                bounds.QuarterEndUtc,
                ct).ConfigureAwait(False)
            Dim alertsResult = WhatThisMeansCalculator.ComputeFinancialOverviewSummaryAndAlerts(
                snapshot, statement, bounds.PeriodLabel, taxPreview.FormLabel, taxPreview.TaxPayable)

            Return New OwnerDashboardSummaryDto() With {
                .AsOfUtc = snapshot.AsOfUtc,
                .UnpaidApBalance = snapshot.UnpaidApBalance,
                .OverdueApCount = snapshot.OverdueApCount,
                .ApproachingApDueCount = snapshot.ApproachingApDueCount,
                .OpenPoCount = snapshot.OpenPoCount,
                .TotalInventoryValuation = snapshot.TotalInventoryValuation,
                .ActiveSkuCount = snapshot.ActiveSkuCount,
                .LowStockAlertCount = snapshot.LowStockAlertCount,
                .TodayGrossSales = snapshot.TodayGrossSales,
                .MonthGrossSales = snapshot.MonthGrossSales,
                .YtdGrossSales = snapshot.YtdGrossSales,
                .TotalArBalance = snapshot.TotalArBalance,
                .OverdueArCount = snapshot.OverdueArCount,
                .MonthNetIncome = statement.NetIncome,
                .MonthShrinkageExpenses = statement.ShrinkageExpenses,
                .MonthOperatingExpenses = statement.OperatingExpenses,
                .LatestVatReturnSummary = snapshot.LatestVatReturnSummary,
                .Alerts = alertsResult.Alerts,
                .PlainLanguageSummary = WhatThisMeansCalculator.ComputeOwnerDashboardSummary(snapshot, statement)
            }
        End Function

        Public Async Function GetFinancialOverviewAsync(Optional ct As CancellationToken = Nothing) As Task(Of FinancialOverviewDto)
            AccountingRoleGuard.AssertCanRead()

            Dim bounds = ResolveCurrentManilaBounds()
            Dim snapshot As OperationalSnapshot = Await _ledgerStore.GetOperationalSnapshotAsync(
                bounds.TodayStartUtc,
                bounds.TodayEndUtc,
                bounds.MonthStartUtc,
                bounds.MonthEndUtc,
                bounds.ThirtyDaysAgoUtc,
                bounds.YearStartUtc,
                bounds.PriorMonthStartUtc,
                bounds.ApproachingApDueEndUtc,
                ct).ConfigureAwait(False)

            Dim accounts As IReadOnlyList(Of ChartOfAccount) = Await _glStore.GetChartOfAccountsAsync(False, ct).ConfigureAwait(False)
            Dim glActivity As IReadOnlyList(Of GlAccountActivityRow) = Await _glStore.GetGlActivityByAccountAndTypeAsync(bounds.MonthStartUtc, bounds.MonthEndUtc, Nothing, ct).ConfigureAwait(False)
            Dim agg = Await _ledgerStore.GetIncomeStatementAggregatesAsync(bounds.MonthStartUtc, bounds.MonthEndUtc, ct).ConfigureAwait(False)
            Dim statement As IncomeStatementDto = IncomeStatementCalculator.ComputeGlStatement(
                bounds.PeriodLabel,
                bounds.MonthStartUtc,
                bounds.MonthEndUtc,
                accounts,
                glActivity,
                agg.Revenue,
                agg.ProductMargins)

            Dim trend As IReadOnlyList(Of SixMonthTrendPointDto) = Await _ledgerStore.GetSixMonthTrendAsync(bounds.MonthStartUtc, ct).ConfigureAwait(False)
            Dim topProducts As IReadOnlyList(Of TopProductSalesRowDto) = Await _ledgerStore.GetTopProductsAsync(bounds.MonthStartUtc, bounds.MonthEndUtc, 5, ct).ConfigureAwait(False)
            Dim taxPreview As TaxPreviewScalarResult = Await _vatStore.GetLiveTaxPreviewScalarAsync(
                bounds.MonthStartUtc,
                bounds.MonthEndUtc,
                bounds.QuarterStartUtc,
                bounds.QuarterEndUtc,
                ct).ConfigureAwait(False)

            Dim overviewInsight = WhatThisMeansCalculator.ComputeFinancialOverviewSummaryAndAlerts(
                snapshot,
                statement,
                bounds.PeriodLabel,
                taxPreview.FormLabel,
                taxPreview.TaxPayable)

            Return New FinancialOverviewDto() With {
                .PeriodLabel = bounds.PeriodLabel,
                .IsVatRegistered = taxPreview.IsVatRegistered,
                .ActiveTaxRate = taxPreview.ActiveTaxRate,
                .CurrentPeriodIsClosed = snapshot.CurrentPeriodIsClosed,
                .TodayGrossSales = snapshot.TodayGrossSales,
                .YtdGrossSales = snapshot.YtdGrossSales,
                .NetSalesExVat = statement.NetSalesExVat,
                .TotalCOGS = statement.TotalCOGS,
                .GrossMargin = statement.GrossMargin,
                .ShrinkageExpenses = statement.ShrinkageExpenses,
                .OperatingExpenses = statement.OperatingExpenses,
                .NetIncome = statement.NetIncome,
                .TotalArBalance = snapshot.TotalArBalance,
                .OverdueArCount = snapshot.OverdueArCount,
                .TotalApBalance = snapshot.UnpaidApBalance,
                .OverdueApCount = snapshot.OverdueApCount,
                .ApproachingApDueCount = snapshot.ApproachingApDueCount,
                .InventoryValuation = snapshot.TotalInventoryValuation,
                .PreviewTaxFormLabel = taxPreview.FormLabel,
                .PreviewTaxPayable = taxPreview.TaxPayable,
                .SixMonthTrend = trend,
                .TopProducts = topProducts,
                .Alerts = overviewInsight.Alerts,
                .PlainLanguageSummary = overviewInsight.Summary
            }
        End Function

        Private Shared Function ResolveCurrentManilaBounds() As (
            TodayStartUtc As DateTime,
            TodayEndUtc As DateTime,
            MonthStartUtc As DateTime,
            MonthEndUtc As DateTime,
            QuarterStartUtc As DateTime,
            QuarterEndUtc As DateTime,
            ThirtyDaysAgoUtc As DateTime,
            YearStartUtc As DateTime,
            PriorMonthStartUtc As DateTime,
            ApproachingApDueEndUtc As DateTime,
            PeriodLabel As String)

            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
            Dim manilaToday As Date = AccountingDateNormalization.ToManilaDate(utcNow)
            Dim dayBounds = ManilaBusinessClock.GetDayBoundsUtc(manilaToday)
            Dim monthBounds = AccountingDateNormalization.GetManilaMonthBoundsUtc(manilaToday.Year, manilaToday.Month)
            Dim quarter As Integer = ((manilaToday.Month - 1) \ 3) + 1
            Dim quarterBounds = AccountingDateNormalization.GetManilaQuarterBoundsUtc(manilaToday.Year, quarter)
            Dim yearBounds = AccountingDateNormalization.GetManilaYearBoundsUtc(manilaToday.Year)
            Dim priorMonthDate As Date = New Date(manilaToday.Year, manilaToday.Month, 1).AddMonths(-1)
            Dim priorMonthStartUtc As DateTime = AccountingDateNormalization.GetManilaMonthBoundsUtc(priorMonthDate.Year, priorMonthDate.Month).StartUtc
            Dim thirtyDaysAgoUtc As DateTime = AccountingDateNormalization.GetManila30DaysAgoStartUtc(utcNow)
            Dim approachingApDueEndUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(manilaToday.AddDays(7)).EndUtcExclusive
            Dim periodLabel As String = String.Format(CultureInfo.InvariantCulture, "{0:yyyy-MM} (PHT)", New Date(manilaToday.Year, manilaToday.Month, 1))

            Return (
                dayBounds.StartUtc,
                dayBounds.EndUtcExclusive,
                monthBounds.StartUtc,
                monthBounds.EndUtcExclusive,
                quarterBounds.StartUtc,
                quarterBounds.EndUtcExclusive,
                thirtyDaysAgoUtc,
                yearBounds.StartUtc,
                priorMonthStartUtc,
                approachingApDueEndUtc,
                periodLabel)
        End Function

        Public Async Function GetTamperIncidentCountAsync(Optional ct As CancellationToken = Nothing) As Task(Of Integer)
            AccountingRoleGuard.AssertCanRead()
            Return Await _ledgerStore.GetTamperIncidentCountAsync(ct).ConfigureAwait(False)
        End Function

        Public Async Function GetUnclosedPriorMonthlyPeriodCountAsync(Optional ct As CancellationToken = Nothing) As Task(Of Integer)
            AccountingRoleGuard.AssertCanRead()
            Dim manilaTodayStartUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(ManilaBusinessClock.TodayManila()).StartUtc
            Return Await _ledgerStore.GetUnclosedPriorMonthlyPeriodCountAsync(manilaTodayStartUtc, ct).ConfigureAwait(False)
        End Function
    End Class
End Namespace
