Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Threading
Imports MySqlConnector
Imports VISTA.Accounting.Calculators
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class IncomeStatementService
        Private ReadOnly _txRunner As IAccountingTransactionRunner
        Private ReadOnly _ledgerStore As ILedgerAndPeriodStore
        Private ReadOnly _glStore As IGeneralLedgerStore

        Public Sub New(txRunner As IAccountingTransactionRunner, ledgerStore As ILedgerAndPeriodStore, glStore As IGeneralLedgerStore)
            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If ledgerStore Is Nothing Then Throw New ArgumentNullException(NameOf(ledgerStore))
            If glStore Is Nothing Then Throw New ArgumentNullException(NameOf(glStore))
            _txRunner = txRunner
            _ledgerStore = ledgerStore
            _glStore = glStore
        End Sub

        Public Async Function GetAvailableFiscalYearsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Integer))
            AccountingRoleGuard.AssertCanRead()
            Return Await _glStore.GetAvailableFiscalYearsAsync(ct).ConfigureAwait(False)
        End Function

        Public Async Function GetIncomeStatementAsync(
            scope As ReportPeriodScope,
            year As Integer,
            Optional periodOrMonth As Integer = 1,
            Optional ct As CancellationToken = Nothing) As Task(Of IncomeStatementDto)

            AccountingRoleGuard.AssertCanRead()
            Dim resolved = ResolveScopeBounds(scope, year, periodOrMonth)
            Dim accounts As IReadOnlyList(Of ChartOfAccount) = Await _glStore.GetChartOfAccountsAsync(False, ct).ConfigureAwait(False)
            Dim glActivity As IReadOnlyList(Of GlAccountActivityRow) = Await _glStore.GetGlActivityByAccountAndTypeAsync(resolved.StartUtc, resolved.EndUtc, Nothing, ct).ConfigureAwait(False)
            Dim agg = Await _ledgerStore.GetIncomeStatementAggregatesAsync(resolved.StartUtc, resolved.EndUtc, ct).ConfigureAwait(False)
            Return IncomeStatementCalculator.ComputeGlStatement(
                resolved.PeriodLabel,
                resolved.StartUtc,
                resolved.EndUtc,
                accounts,
                glActivity,
                agg.Revenue,
                agg.ProductMargins)
        End Function

        Public Async Function GetSalesSummaryAsync(
            mode As SalesSummaryRangeMode,
            manilaDate As Date,
            Optional customStartManila As Date? = Nothing,
            Optional customEndManila As Date? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of AccountingSalesSummaryDto)

            AccountingRoleGuard.AssertCanRead()
            If Not System.Enum.IsDefined(GetType(SalesSummaryRangeMode), mode) Then
                Throw New ArgumentOutOfRangeException(NameOf(mode))
            End If

            Dim startUtc As DateTime
            Dim endUtc As DateTime
            Dim label As String

            Select Case mode
                Case SalesSummaryRangeMode.Daily
                    ValidateYear(manilaDate.Year, NameOf(manilaDate))
                    Dim b = ManilaBusinessClock.GetDayBoundsUtc(manilaDate.Date)
                    startUtc = b.StartUtc
                    endUtc = b.EndUtcExclusive
                    label = manilaDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) & " (PHT)"
                Case SalesSummaryRangeMode.Weekly
                    Dim b = AccountingDateNormalization.GetManilaWeekBoundsUtc(manilaDate.Date)
                    startUtc = b.StartUtc
                    endUtc = b.EndUtcExclusive
                    Dim dayIdx As Integer = (CInt(manilaDate.DayOfWeek) + 6) Mod 7
                    Dim mon As Date = manilaDate.Date.AddDays(-dayIdx)
                    Dim sun As Date = mon.AddDays(6)
                    label = $"{mon:yyyy-MM-dd} to {sun:yyyy-MM-dd} (PHT)"
                Case SalesSummaryRangeMode.Monthly
                    Dim b = AccountingDateNormalization.GetManilaMonthBoundsUtc(manilaDate.Year, manilaDate.Month)
                    startUtc = b.StartUtc
                    endUtc = b.EndUtcExclusive
                    label = manilaDate.ToString("yyyy-MM", CultureInfo.InvariantCulture) & " (PHT)"
                Case Else
                    If Not customStartManila.HasValue OrElse Not customEndManila.HasValue Then
                        Throw New ArgumentException("Custom start and end Manila dates are required.")
                    End If
                    Dim sDate As Date = customStartManila.Value.Date
                    Dim eDate As Date = customEndManila.Value.Date
                    ValidateYear(sDate.Year, NameOf(customStartManila))
                    ValidateYear(eDate.Year, NameOf(customEndManila))
                    If sDate > eDate Then
                        Throw New ArgumentException("Custom start date must not be after custom end date.")
                    End If
                    startUtc = ManilaBusinessClock.GetDayBoundsUtc(sDate).StartUtc
                    endUtc = ManilaBusinessClock.GetDayBoundsUtc(eDate).EndUtcExclusive
                    label = $"{sDate:yyyy-MM-dd} to {eDate:yyyy-MM-dd} (PHT)"
            End Select

            Dim agg = Await _ledgerStore.GetSalesSummaryAggregatesAsync(startUtc, endUtc, ct).ConfigureAwait(False)
            Dim rev As RevenueAggregateSnapshot = agg.Revenue
            Dim netInclVat As Decimal = rev.GrossSales - rev.SalesDiscounts - rev.ReturnAndVoidReversals
            Dim netExVat As Decimal = netInclVat - rev.TotalOutputVat
            Dim totalSales As Decimal = agg.PaymentBuckets.Sum(Function(b) b.TotalAmount)
            Dim avgTicket As Decimal = If(
                agg.TxCount = 0,
                0D,
                Math.Round(totalSales / agg.TxCount, 2, MidpointRounding.ToEven))

            Dim dto As New AccountingSalesSummaryDto() With {
                .PeriodLabel = label,
                .TotalSales = totalSales,
                .GrossSales = rev.GrossSales,
                .SalesDiscounts = rev.SalesDiscounts,
                .ReturnAndVoidReversals = rev.ReturnAndVoidReversals,
                .NetSalesInclVat = netInclVat,
                .TotalOutputVat = rev.TotalOutputVat,
                .NetSalesExVat = netExVat,
                .TransactionCount = agg.TxCount,
                .AverageTicket = avgTicket,
                .PaymentBreakdown = agg.PaymentBuckets,
                .TopProducts = agg.TopProducts
            }
            dto.PlainLanguageSummary = WhatThisMeansCalculator.ComputeSalesSummary(dto)
            Return dto
        End Function

        Public Async Function GetExpenseRecordsAsync(
            scope As ReportPeriodScope,
            year As Integer,
            periodOrMonth As Integer,
            categoryFilter As ExpenseCategoryFilter,
            Optional limit As Integer? = 500,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpenseRecord))

            AccountingRoleGuard.AssertCanRead()
            Dim resolved = ResolveScopeBounds(scope, year, periodOrMonth)
            Return Await _ledgerStore.GetExpenseRecordsAsync(resolved.StartUtc, resolved.EndUtc, categoryFilter, limit, ct).ConfigureAwait(False)
        End Function

        Public Async Function GetFinancialPeriodsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod))
            AccountingRoleGuard.AssertCanRead()
            Return Await _ledgerStore.GetFinancialPeriodsAsync(ct).ConfigureAwait(False)
        End Function

        Public Async Function GetPostableOperatingExpenseAccountsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ChartOfAccount))
            AccountingRoleGuard.AssertCanRead()
            Dim allAccounts As IReadOnlyList(Of ChartOfAccount) = Await _glStore.GetChartOfAccountsAsync(True, ct).ConfigureAwait(False)
            Return allAccounts.Where(
                Function(a) a.IsActive AndAlso
                            a.AllowManualEntry AndAlso
                            a.AccountType = GlAccountType.Expense AndAlso
                            Not String.Equals(a.AccountCode, GlAccountCodes.CostOfGoodsSold, StringComparison.Ordinal) AndAlso
                            Not String.Equals(a.AccountCode, GlAccountCodes.ShrinkageExpense, StringComparison.Ordinal) AndAlso
                            Not String.Equals(a.AccountCode, GlAccountCodes.AuditVariance, StringComparison.Ordinal) AndAlso
                            Not String.Equals(a.AccountCode, GlAccountCodes.PercentageTaxExpense, StringComparison.Ordinal) AndAlso
                            Not String.Equals(a.AccountCode, GlAccountCodes.CashShortOver, StringComparison.Ordinal)).
                OrderBy(Function(a) a.AccountCode, StringComparer.Ordinal).
                ToArray()
        End Function

        Public Async Function RecordOperatingExpenseAsync(
            request As RecordOperatingExpenseRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.ACC_EXPENSE_POST,
                UserRole.Accountant, UserRole.Manager, UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            ValidateYear(request.RecordDateManila.Year, NameOf(request))
            Dim desc As String = If(request.Description, String.Empty).Trim()
            If desc.Length = 0 OrElse desc.Length > 500 Then
                Throw New ArgumentException("Description must be between 1 and 500 characters.", NameOf(request))
            End If
            If request.Amount <= 0D OrElse Math.Round(request.Amount, 2, MidpointRounding.ToEven) <> request.Amount Then
                Throw New ArgumentException("Amount must be greater than 0 and rounded to at most 2 decimal places.", NameOf(request))
            End If

            Dim creditCode As String
            Select Case request.PaymentMethod
                Case PaymentMethod.Cash
                    creditCode = GlAccountCodes.CashOnHand
                Case PaymentMethod.BankTransfer
                    creditCode = GlAccountCodes.CashInBank
                Case PaymentMethod.GCash
                    creditCode = GlAccountCodes.EWalletClearing
                Case Else
                    Throw New ArgumentOutOfRangeException(NameOf(request), "Operating expenses must be paid via Cash, BankTransfer, or GCash.")
            End Select

            Dim expenseCode As String = If(String.IsNullOrWhiteSpace(request.ExpenseAccountCode), GlAccountCodes.OperatingExpenses, request.ExpenseAccountCode.Trim())
            If String.Equals(expenseCode, GlAccountCodes.CostOfGoodsSold, StringComparison.Ordinal) OrElse
               String.Equals(expenseCode, GlAccountCodes.ShrinkageExpense, StringComparison.Ordinal) OrElse
               String.Equals(expenseCode, GlAccountCodes.AuditVariance, StringComparison.Ordinal) OrElse
               String.Equals(expenseCode, GlAccountCodes.PercentageTaxExpense, StringComparison.Ordinal) OrElse
               String.Equals(expenseCode, GlAccountCodes.CashShortOver, StringComparison.Ordinal) Then
                Throw New InvalidOperationException($"Account '{expenseCode}' cannot be used for manual operating expenses.")
            End If

            Dim recordDateUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(request.RecordDateManila.Date).StartUtc
            Dim currentUser As String = SessionContext.CurrentUsername
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IAccountingTransaction, token As CancellationToken) As Task(Of Integer)
                    Dim periodId As Integer? = Await _glStore.GetOpenManilaPeriodIdAsync(tx, recordDateUtc, token).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException($"The Manila financial period for {request.RecordDateManila:yyyy-MM} is closed or missing.")
                    End If

                    Dim expAcct As ChartOfAccount = Await _glStore.GetAccountByCodeAsync(expenseCode, tx, RowLockMode.Share, token).ConfigureAwait(False)
                    If expAcct Is Nothing OrElse Not expAcct.IsActive OrElse Not expAcct.AllowManualEntry OrElse expAcct.AccountType <> GlAccountType.Expense Then
                        Throw New InvalidOperationException($"Expense account '{expenseCode}' is invalid, inactive, or not an Expense account.")
                    End If

                    Dim entity As New ExpenseRecord() With {
                        .RecordDate = recordDateUtc,
                        .Category = "Operating",
                        .Description = desc,
                        .Amount = request.Amount,
                        .SourceApp = "VISTA.Accounting",
                        .CreatedBy = currentUser,
                        .CreatedAt = utcNow
                    }
                    Dim expenseId As Integer = Await _ledgerStore.InsertOperatingExpenseAsync(tx, entity, token).ConfigureAwait(False)

                    Dim builder As New JournalPostingBuilder()
                    builder.AddDebit(expenseCode, request.Amount, desc)
                    builder.AddCredit(creditCode, request.Amount, $"Paid via {request.PaymentMethod}")

                    Dim draft As JournalPostingDraft = builder.Build(
                        JournalEntryType.Operational,
                        "VISTA.Accounting",
                        $"EXP-{expenseId}",
                        periodId.Value,
                        recordDateUtc,
                        $"Operating Expense: {desc}",
                        currentUser)
                    Await _glStore.InsertJournalEntryAsync(tx, draft, token).ConfigureAwait(False)

                    Await _glStore.InsertActivityLogAsync(
                        tx,
                        New ActivityLogEntry() With {
                            .SourceApp = "VISTA.Accounting",
                            .UserId = SessionContext.CurrentUserId,
                            .Username = currentUser,
                            .UserRole = CInt(SessionContext.CurrentRole),
                            .ActionType = ActivityActionTypes.EXPENSE_POSTED,
                            .EntityType = "ExpenseRecord",
                            .EntityId = expenseId.ToString(CultureInfo.InvariantCulture),
                            .Summary = $"Posted {entity.Category} expense '{desc}' for ₱{request.Amount:N2} via {request.PaymentMethod}."
                        },
                        token).ConfigureAwait(False)

                    Return expenseId
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function CreateFinancialPeriodAsync(
            request As CreateFinancialPeriodRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of FinancialPeriod)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.ACC_PERIOD_MANAGE,
                UserRole.Accountant, UserRole.Manager, UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            Dim bounds = AccountingDateNormalization.GetManilaMonthBoundsUtc(request.Year, request.Month)
            Dim currentUser As String = SessionContext.CurrentUsername
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IAccountingTransaction, token As CancellationToken) As Task(Of FinancialPeriod)
                    Dim period As New FinancialPeriod() With {
                        .PeriodType = "Monthly",
                        .StartDate = bounds.StartUtc,
                        .EndDate = bounds.EndUtcExclusive,
                        .IsClosed = False,
                        .CreatedBy = currentUser,
                        .CreatedAt = utcNow,
                        .RowVersion = 1UL
                    }

                    Try
                        Dim id As Integer = Await _ledgerStore.InsertFinancialPeriodAsync(tx, period, token).ConfigureAwait(False)
                        period.Id = id
                        Return period
                    Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                        Throw New InvalidOperationException($"Financial period {request.Year}-{request.Month:D2} already exists.", ex)
                    End Try
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function GetPeriodCloseReadinessAsync(
            periodId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of PeriodCloseReadinessDto)

            AccountingRoleGuard.AssertCanRead()
            If periodId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(periodId))

            Dim period As FinancialPeriod = Await _ledgerStore.GetFinancialPeriodByIdAsync(periodId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If period Is Nothing Then
                Throw New InvalidOperationException($"Financial period #{periodId} was not found.")
            End If

            Dim manilaStart As Date = AccountingDateNormalization.ToManilaDate(period.StartDate)
            Dim periodLabel As String = $"{manilaStart:yyyy-MM} (PHT)"
            Dim raw As PeriodCloseReadinessRawData = Await _glStore.GetPeriodCloseReadinessRawAsync(
                period.StartDate,
                period.EndDate,
                Nothing,
                ct).ConfigureAwait(False)
            Dim recon As SubLedgerReconciliationSummary = FinancialStatementArticulationCalculator.BuildSubLedgerReconciliation(
                periodLabel,
                period.EndDate,
                raw.ReconciliationRaw)

            Return PeriodCloseReadinessCalculator.Evaluate(New PeriodCloseReadinessInput() With {
                .PeriodLabel = periodLabel,
                .AsOfUtcExclusive = period.EndDate,
                .OpenCashierShiftCount = raw.OpenCashierShiftCount,
                .UnresolvedPaymentIntentCount = raw.UnresolvedPaymentIntentCount,
                .PendingPaymentIntentCount = raw.PendingPaymentIntentCount,
                .UnverifiedReceivedPoCount = raw.UnverifiedReceivedPoCount,
                .UncoveredBirPeriodCount = raw.UncoveredBirPeriodCount,
                .Reconciliation = recon
            })
        End Function

        Public Async Function CloseFinancialPeriodAsync(
            request As CloseFinancialPeriodRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of FinancialPeriod)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.ACC_PERIOD_MANAGE,
                UserRole.Accountant, UserRole.Manager, UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If request.PeriodId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(request))

            Dim currentUser As String = SessionContext.CurrentUsername
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IAccountingTransaction, token As CancellationToken) As Task(Of FinancialPeriod)
                    Dim locked As FinancialPeriod = Await _ledgerStore.GetFinancialPeriodByIdAsync(request.PeriodId, tx, RowLockMode.ForUpdate, token).ConfigureAwait(False)
                    If locked Is Nothing Then
                        Throw New InvalidOperationException($"Financial period #{request.PeriodId} was not found.")
                    End If
                    If locked.RowVersion <> request.ExpectedRowVersion Then
                        Throw New ConcurrencyConflictException("FinancialPeriod", request.PeriodId.ToString(), $"Financial period #{request.PeriodId} was modified by another user.")
                    End If
                    If locked.IsClosed Then
                        Throw New InvalidOperationException($"Financial period #{request.PeriodId} is already closed.")
                    End If

                    Dim manilaStart As Date = AccountingDateNormalization.ToManilaDate(locked.StartDate)
                    Dim periodLabel As String = $"{manilaStart:yyyy-MM} (PHT)"
                    Dim raw As PeriodCloseReadinessRawData = Await _glStore.GetPeriodCloseReadinessRawAsync(
                        locked.StartDate,
                        locked.EndDate,
                        tx,
                        token).ConfigureAwait(False)
                    Dim recon As SubLedgerReconciliationSummary = FinancialStatementArticulationCalculator.BuildSubLedgerReconciliation(
                        periodLabel,
                        locked.EndDate,
                        raw.ReconciliationRaw)
                    Dim readiness As PeriodCloseReadinessDto = PeriodCloseReadinessCalculator.Evaluate(New PeriodCloseReadinessInput() With {
                        .PeriodLabel = periodLabel,
                        .AsOfUtcExclusive = locked.EndDate,
                        .OpenCashierShiftCount = raw.OpenCashierShiftCount,
                        .UnresolvedPaymentIntentCount = raw.UnresolvedPaymentIntentCount,
                        .PendingPaymentIntentCount = raw.PendingPaymentIntentCount,
                        .UnverifiedReceivedPoCount = raw.UnverifiedReceivedPoCount,
                        .UncoveredBirPeriodCount = raw.UncoveredBirPeriodCount,
                        .Reconciliation = recon
                    })
                    If Not readiness.CanClose Then
                        Throw New InvalidOperationException($"Cannot close period {periodLabel}: {String.Join(" ", readiness.Blockers)}")
                    End If

                    Dim affected As Integer = Await _ledgerStore.CloseFinancialPeriodAsync(
                        tx,
                        locked.Id,
                        request.ExpectedRowVersion,
                        currentUser,
                        utcNow,
                        token).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("FinancialPeriod", request.PeriodId.ToString(), $"Financial period #{request.PeriodId} was modified concurrently.")
                    End If

                    Await _glStore.InsertActivityLogAsync(
                        tx,
                        New ActivityLogEntry() With {
                            .SourceApp = "VISTA.Accounting",
                            .UserId = SessionContext.CurrentUserId,
                            .Username = currentUser,
                            .UserRole = CInt(SessionContext.CurrentRole),
                            .ActionType = ActivityActionTypes.PERIOD_CLOSED,
                            .EntityType = "FinancialPeriod",
                            .EntityId = locked.Id.ToString(CultureInfo.InvariantCulture),
                            .Summary = $"Closed financial period {periodLabel} (#{locked.Id})."
                        },
                        token).ConfigureAwait(False)

                    Return Await _ledgerStore.GetFinancialPeriodByIdAsync(locked.Id, tx, RowLockMode.None, token).ConfigureAwait(False)
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Private Shared Function ResolveScopeBounds(scope As ReportPeriodScope, year As Integer, periodOrMonth As Integer) As (StartUtc As DateTime, EndUtc As DateTime, PeriodLabel As String)
            If Not System.Enum.IsDefined(GetType(ReportPeriodScope), scope) Then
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
