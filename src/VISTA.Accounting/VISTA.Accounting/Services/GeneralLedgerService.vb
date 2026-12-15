Option Strict On
Option Explicit On
Option Compare Binary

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
    Public NotInheritable Class GeneralLedgerService
        Private ReadOnly _txRunner As IAccountingTransactionRunner
        Private ReadOnly _glStore As IGeneralLedgerStore

        Public Sub New(txRunner As IAccountingTransactionRunner, glStore As IGeneralLedgerStore)
            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If glStore Is Nothing Then Throw New ArgumentNullException(NameOf(glStore))
            _txRunner = txRunner
            _glStore = glStore
        End Sub

        Public Async Function GetChartOfAccountsAsync(
            Optional activeOnly As Boolean = False,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ChartOfAccount))

            AccountingRoleGuard.AssertCanRead()
            Return Await _glStore.GetChartOfAccountsAsync(activeOnly, ct).ConfigureAwait(False)
        End Function

        Public Async Function SaveChartOfAccountAsync(
            request As SaveChartOfAccountRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of ChartOfAccount)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.ACC_COA_MANAGE,
                UserRole.Accountant, UserRole.Manager, UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            Dim code As String = NormalizeAccountCode(request.AccountCode)
            Dim name As String = If(request.AccountName, String.Empty).Trim()
            If name.Length = 0 OrElse name.Length > 120 Then
                Throw New ArgumentException("AccountName must be between 1 and 120 characters.", NameOf(request))
            End If
            If Not [Enum].IsDefined(GetType(GlAccountType), request.AccountType) Then
                Throw New ArgumentOutOfRangeException(NameOf(request), "Invalid GlAccountType.")
            End If
            If Not [Enum].IsDefined(GetType(GlNormalBalance), request.NormalBalance) Then
                Throw New ArgumentOutOfRangeException(NameOf(request), "Invalid GlNormalBalance.")
            End If
            If Not [Enum].IsDefined(GetType(GlCashFlowCategory), request.CashFlowCategory) Then
                Throw New ArgumentOutOfRangeException(NameOf(request), "Invalid GlCashFlowCategory.")
            End If

            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IAccountingTransaction, token As CancellationToken) As Task(Of ChartOfAccount)
                    Dim existing As ChartOfAccount = Await _glStore.GetAccountByCodeAsync(code, tx, RowLockMode.ForUpdate, token).ConfigureAwait(False)

                    If request.IsEdit Then
                        If existing Is Nothing Then
                            Throw New InvalidOperationException($"Account '{code}' was not found.")
                        End If
                        If existing.IsSystem Then
                            If existing.AccountType <> request.AccountType OrElse
                               existing.NormalBalance <> request.NormalBalance OrElse
                               existing.CashFlowCategory <> request.CashFlowCategory OrElse
                               existing.AllowManualEntry <> request.AllowManualEntry OrElse
                               Not request.IsActive Then
                                Throw New InvalidOperationException($"System account '{code}' cannot be structurally altered or deactivated.")
                            End If
                        ElseIf existing.AccountType <> request.AccountType OrElse existing.NormalBalance <> request.NormalBalance Then
                            Dim hasLines As Boolean = Await _glStore.HasPostedLinesForAccountAsync(code, tx, token).ConfigureAwait(False)
                            If hasLines Then
                                Throw New InvalidOperationException($"Account '{code}' already has posted journal lines; AccountType and NormalBalance cannot be changed.")
                            End If
                        End If

                        existing.AccountName = name
                        existing.AccountType = request.AccountType
                        existing.NormalBalance = request.NormalBalance
                        existing.CashFlowCategory = request.CashFlowCategory
                        existing.AllowManualEntry = request.AllowManualEntry
                        existing.IsActive = request.IsActive
                        existing.UpdatedAt = utcNow

                        Await _glStore.UpdateChartOfAccountAsync(tx, existing, token).ConfigureAwait(False)
                        Return existing
                    Else
                        If existing IsNot Nothing Then
                            Throw New InvalidOperationException($"Account '{code}' already exists.")
                        End If

                        Dim created As New ChartOfAccount() With {
                            .AccountCode = code,
                            .AccountName = name,
                            .AccountType = request.AccountType,
                            .NormalBalance = request.NormalBalance,
                            .CashFlowCategory = request.CashFlowCategory,
                            .IsSystem = False,
                            .AllowManualEntry = request.AllowManualEntry,
                            .IsActive = request.IsActive,
                            .CreatedAt = utcNow
                        }

                        Try
                            created.Id = Await _glStore.InsertChartOfAccountAsync(tx, created, token).ConfigureAwait(False)
                        Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                            Throw New InvalidOperationException($"Account '{code}' already exists.", ex)
                        End Try
                        Return created
                    End If
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function DeactivateChartOfAccountAsync(
            accountCode As String,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.ACC_COA_MANAGE,
                UserRole.Accountant, UserRole.Manager, UserRole.SuperAdmin)

            Dim code As String = NormalizeAccountCode(accountCode)
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IAccountingTransaction, token As CancellationToken) As Task
                    Dim existing As ChartOfAccount = Await _glStore.GetAccountByCodeAsync(code, tx, RowLockMode.ForUpdate, token).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Account '{code}' was not found.")
                    End If
                    If existing.IsSystem Then
                        Throw New InvalidOperationException($"System account '{code}' cannot be deactivated.")
                    End If
                    If Not existing.IsActive Then
                        Return
                    End If
                    existing.IsActive = False
                    existing.UpdatedAt = utcNow
                    Await _glStore.UpdateChartOfAccountAsync(tx, existing, token).ConfigureAwait(False)
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function GetJournalEntriesAsync(
            filter As JournalEntryFilter,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of JournalEntry))

            AccountingRoleGuard.AssertCanRead()
            Return Await _glStore.GetJournalEntriesAsync(filter, ct).ConfigureAwait(False)
        End Function

        Public Async Function GetJournalEntryByIdAsync(
            entryId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of JournalEntry)

            AccountingRoleGuard.AssertCanRead()
            If entryId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(entryId))
            Return Await _glStore.GetJournalEntryByIdAsync(entryId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
        End Function

        Public Async Function GetAccountLedgerAsync(
            accountCode As String,
            startManilaDate As Date,
            endManilaDate As Date,
            Optional ct As CancellationToken = Nothing) As Task(Of AccountLedgerReportDto)

            AccountingRoleGuard.AssertCanRead()
            Dim code As String = NormalizeAccountCode(accountCode)
            ValidateYear(startManilaDate.Year, NameOf(startManilaDate))
            ValidateYear(endManilaDate.Year, NameOf(endManilaDate))
            If startManilaDate.Date > endManilaDate.Date Then
                Throw New ArgumentException("Start Manila date must not be after end Manila date.")
            End If

            Dim account As ChartOfAccount = Await _glStore.GetAccountByCodeAsync(code, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If account Is Nothing Then
                Throw New InvalidOperationException($"Account '{code}' was not found.")
            End If

            Dim startUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(startManilaDate.Date).StartUtc
            Dim endUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(endManilaDate.Date).EndUtcExclusive

            Dim openingBal As Decimal = Await _glStore.GetAccountOpeningBalanceAsync(code, account.NormalBalance, startUtc, ct).ConfigureAwait(False)
            Dim rawRows As IReadOnlyList(Of GlAccountLedgerRawRow) = Await _glStore.GetAccountLedgerRawRowsAsync(code, startUtc, endUtc, ct).ConfigureAwait(False)
            Return FinancialStatementArticulationCalculator.ComputeAccountLedger(account, startUtc, endUtc, openingBal, rawRows)
        End Function

        Public Async Function PostAdjustingEntryAsync(
            request As PostAdjustingEntryRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of JournalEntry)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.ACC_GL_POST,
                UserRole.Accountant, UserRole.Manager, UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            ValidateYear(request.EntryDateManila.Year, NameOf(request))
            Dim desc As String = If(request.Description, String.Empty).Trim()
            If desc.Length = 0 OrElse desc.Length > 255 Then
                Throw New ArgumentException("Description must be between 1 and 255 characters.", NameOf(request))
            End If
            Dim sourceRef As String = If(String.IsNullOrWhiteSpace(request.SourceReference), $"ADJ-{request.EntryDateManila:yyyyMMdd}", request.SourceReference.Trim())
            Dim entryDateUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(request.EntryDateManila.Date).StartUtc.AddHours(12)
            Dim currentUser As String = SessionContext.CurrentUsername

            Return Await PostManualJournalInternalAsync(
                JournalEntryType.Adjusting,
                entryDateUtc,
                request.EntryDateManila,
                sourceRef,
                desc,
                request.Lines,
                requireNoExistingOpening:=False,
                currentUser:=currentUser,
                ct:=ct).ConfigureAwait(False)
        End Function

        Public Async Function PostOpeningBalancesAsync(
            request As PostOpeningBalancesRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of JournalEntry)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.ACC_OPENING_POST,
                UserRole.Accountant, UserRole.Manager, UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            ValidateYear(request.EntryDateManila.Year, NameOf(request))
            Dim desc As String = If(String.IsNullOrWhiteSpace(request.Description), $"Opening Balances ({request.EntryDateManila:yyyy-MM-dd})", request.Description.Trim())
            If desc.Length > 255 Then
                Throw New ArgumentException("Description cannot exceed 255 characters.", NameOf(request))
            End If
            Dim entryDateUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(request.EntryDateManila.Date).StartUtc
            Dim currentUser As String = SessionContext.CurrentUsername

            Return Await PostManualJournalInternalAsync(
                JournalEntryType.Opening,
                entryDateUtc,
                request.EntryDateManila,
                $"OPEN-{request.EntryDateManila:yyyyMMdd}",
                desc,
                request.Lines,
                requireNoExistingOpening:=True,
                currentUser:=currentUser,
                ct:=ct).ConfigureAwait(False)
        End Function

        Public Async Function RecordTaxRemittanceAsync(
            request As RecordTaxRemittanceRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of JournalEntry)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.ACC_GL_POST,
                UserRole.Accountant, UserRole.Manager, UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            ValidateYear(request.RemittanceDateManila.Year, NameOf(request))
            If Not [Enum].IsDefined(GetType(BirFormType), request.FormType) Then
                Throw New ArgumentOutOfRangeException(NameOf(request), "Invalid BirFormType.")
            End If
            If request.Amount <= 0D OrElse Math.Round(request.Amount, 2, MidpointRounding.ToEven) <> request.Amount Then
                Throw New ArgumentException("Remittance amount must be positive with at most 2 decimal places.", NameOf(request))
            End If
            If request.PaymentMethod <> PaymentMethod.Cash AndAlso request.PaymentMethod <> PaymentMethod.BankTransfer Then
                Throw New ArgumentOutOfRangeException(NameOf(request), "Tax remittance must use Cash or BankTransfer.")
            End If

            Dim liabilityCode As String = If(request.FormType = BirFormType.Form2551Q, GlAccountCodes.PercentageTaxPayable, GlAccountCodes.VatPayable)
            Dim assetCode As String = If(request.PaymentMethod = PaymentMethod.Cash, GlAccountCodes.CashOnHand, GlAccountCodes.CashInBank)
            Dim refNo As String = If(String.IsNullOrWhiteSpace(request.ReferenceNumber), $"TAX-REMIT-{request.FormType}-{request.RemittanceDateManila:yyyyMMdd}", request.ReferenceNumber.Trim())
            Dim desc As String = If(String.IsNullOrWhiteSpace(request.Notes), $"BIR {request.FormType} tax remittance ({refNo})", request.Notes.Trim())
            Dim entryDateUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(request.RemittanceDateManila.Date).StartUtc.AddHours(12)
            Dim currentUser As String = SessionContext.CurrentUsername

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IAccountingTransaction, token As CancellationToken) As Task(Of JournalEntry)
                    Dim periodId As Integer? = Await _glStore.GetOpenManilaPeriodIdAsync(tx, entryDateUtc, token).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException($"The Manila financial period for {request.RemittanceDateManila:yyyy-MM} is closed or missing.")
                    End If

                    Dim builder As New JournalPostingBuilder()
                    builder.AddDebit(liabilityCode, request.Amount, $"Clear {request.FormType} payable ({refNo})")
                    builder.AddCredit(assetCode, request.Amount, $"{request.PaymentMethod} remittance ({refNo})")

                    Dim draft As JournalPostingDraft = builder.Build(
                        JournalEntryType.Operational,
                        "VISTA.Accounting",
                        refNo,
                        periodId.Value,
                        entryDateUtc,
                        desc,
                        currentUser)

                    Dim posted = Await _glStore.InsertJournalEntryAsync(tx, draft, token).ConfigureAwait(False)
                    Await _glStore.InsertActivityLogAsync(
                        tx,
                        New ActivityLogEntry() With {
                            .SourceApp = "VISTA.Accounting",
                            .UserId = SessionContext.CurrentUserId,
                            .Username = currentUser,
                            .UserRole = CInt(SessionContext.CurrentRole),
                            .ActionType = ActivityActionTypes.TAX_REMITTANCE_POSTED,
                            .EntityType = "JournalEntry",
                            .EntityId = posted.EntryId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                            .Summary = $"Recorded BIR {request.FormType} tax remittance {posted.JournalNumber} for ₱{request.Amount:N2} via {request.PaymentMethod}."
                        },
                        token).ConfigureAwait(False)
                    Return BuildJournalEntryModel(posted.EntryId, posted.JournalNumber, draft, currentUser)
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function CloseFiscalYearAsync(
            request As CloseFiscalYearRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of FiscalYearCloseResult)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.ACC_YEAR_CLOSE,
                UserRole.Accountant, UserRole.Manager, UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            ValidateYear(request.FiscalYear, NameOf(request))

            Dim fyBounds = AccountingDateNormalization.GetManilaYearBoundsUtc(request.FiscalYear)
            Dim currentUser As String = SessionContext.CurrentUsername
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
            Dim sourceRef As String = $"YEAR-CLOSE-{request.FiscalYear}"

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IAccountingTransaction, token As CancellationToken) As Task(Of FiscalYearCloseResult)
                    Dim periods = Await _glStore.LockCoveringMonthlyPeriodsAsync(tx, fyBounds.StartUtc, fyBounds.EndUtcExclusive, RowLockMode.ForUpdate, token).ConfigureAwait(False)
                    If periods.Count <> 12 Then
                        Throw New InvalidOperationException($"All 12 monthly financial periods for fiscal year {request.FiscalYear} must exist before year-end close.")
                    End If

                    Dim decPeriod As FinancialPeriod = periods.OrderBy(Function(p) p.StartDate).Last()
                    If decPeriod.IsClosed Then
                        Throw New InvalidOperationException($"December {request.FiscalYear} is already closed; fiscal year {request.FiscalYear} cannot be closed again.")
                    End If

                    Dim alreadyClosed As Boolean = Await _glStore.HasJournalEntriesWithSourcePrefixAsync(tx, sourceRef, token).ConfigureAwait(False)
                    If alreadyClosed Then
                        Throw New InvalidOperationException($"Fiscal year {request.FiscalYear} already has a closing journal entry ({sourceRef}).")
                    End If

                    Dim periodLabel As String = $"FY {request.FiscalYear} (PHT)"
                    Dim raw As PeriodCloseReadinessRawData = Await _glStore.GetPeriodCloseReadinessRawAsync(
                        fyBounds.StartUtc,
                        fyBounds.EndUtcExclusive,
                        tx,
                        token).ConfigureAwait(False)
                    Dim recon As SubLedgerReconciliationSummary = FinancialStatementArticulationCalculator.BuildSubLedgerReconciliation(
                        periodLabel,
                        fyBounds.EndUtcExclusive,
                        raw.ReconciliationRaw)
                    Dim readiness As PeriodCloseReadinessDto = PeriodCloseReadinessCalculator.Evaluate(New PeriodCloseReadinessInput() With {
                        .PeriodLabel = periodLabel,
                        .AsOfUtcExclusive = fyBounds.EndUtcExclusive,
                        .OpenCashierShiftCount = raw.OpenCashierShiftCount,
                        .UnresolvedPaymentIntentCount = raw.UnresolvedPaymentIntentCount,
                        .PendingPaymentIntentCount = raw.PendingPaymentIntentCount,
                        .UnverifiedReceivedPoCount = raw.UnverifiedReceivedPoCount,
                        .UncoveredBirPeriodCount = raw.UncoveredBirPeriodCount,
                        .Reconciliation = recon
                    })
                    If Not readiness.CanClose Then
                        Throw New InvalidOperationException($"Cannot close fiscal year {request.FiscalYear}: {String.Join(" ", readiness.Blockers)}")
                    End If

                    Dim accounts As IReadOnlyList(Of ChartOfAccount) = Await _glStore.GetChartOfAccountsAsync(False, token).ConfigureAwait(False)
                    Dim fyActivity As IReadOnlyList(Of GlAccountActivityRow) = Await _glStore.GetGlActivityByAccountAndTypeAsync(fyBounds.StartUtc, fyBounds.EndUtcExclusive, tx, token).ConfigureAwait(False)

                    Dim netByCode As New Dictionary(Of String, Decimal)(StringComparer.Ordinal)
                    For Each row As GlAccountActivityRow In fyActivity
                        If row.EntryType = JournalEntryType.Closing Then
                            Continue For
                        End If
                        Dim prev As Decimal = 0D
                        netByCode.TryGetValue(row.AccountCode, prev)
                        netByCode(row.AccountCode) = prev + (row.TotalDebit - row.TotalCredit)
                    Next

                    Dim builder As New JournalPostingBuilder()
                    Dim totalDebits As Decimal = 0D
                    Dim totalCredits As Decimal = 0D
                    Dim hasNominalLines As Boolean = False

                    For Each acct As ChartOfAccount In accounts.OrderBy(Function(a) a.AccountCode, StringComparer.Ordinal)
                        If acct.AccountType <> GlAccountType.Revenue AndAlso acct.AccountType <> GlAccountType.Expense Then
                            Continue For
                        End If
                        Dim rawNet As Decimal = 0D
                        If Not netByCode.TryGetValue(acct.AccountCode, rawNet) Then
                            Continue For
                        End If
                        Dim netDrCr As Decimal = Math.Round(rawNet, 2, MidpointRounding.ToEven)
                        If netDrCr = 0D Then
                            Continue For
                        End If

                        hasNominalLines = True
                        If netDrCr > 0D Then
                            builder.AddCredit(acct.AccountCode, netDrCr, $"Close {acct.AccountName}")
                            totalCredits += netDrCr
                        Else
                            Dim absAmt As Decimal = -netDrCr
                            builder.AddDebit(acct.AccountCode, absAmt, $"Close {acct.AccountName}")
                            totalDebits += absAmt
                        End If
                    Next

                    If Not hasNominalLines Then
                        Throw New InvalidOperationException($"Fiscal year {request.FiscalYear} has no non-zero nominal balances to close.")
                    End If

                    ' NetIncome > 0 means Revenues > Expenses (totalDebits > totalCredits) -> Credit Retained Earnings
                    Dim netIncome As Decimal = Math.Round(totalDebits - totalCredits, 2, MidpointRounding.ToEven)
                    If netIncome > 0D Then
                        builder.AddCredit(GlAccountCodes.RetainedEarnings, netIncome, $"Net income closed to Retained Earnings ({request.FiscalYear})")
                    ElseIf netIncome < 0D Then
                        builder.AddDebit(GlAccountCodes.RetainedEarnings, -netIncome, $"Net loss closed to Retained Earnings ({request.FiscalYear})")
                    End If

                    Dim closingDateUtc As DateTime = decPeriod.EndDate.AddSeconds(-1)
                    Dim draft As JournalPostingDraft = builder.Build(
                        JournalEntryType.Closing,
                        "VISTA.Accounting",
                        sourceRef,
                        decPeriod.Id,
                        closingDateUtc,
                        $"Fiscal Year {request.FiscalYear} Closing Entry",
                        currentUser)

                    Dim closedPeriodsCount As Integer = Await _glStore.CloseOpenPeriodsInYearAsync(
                        tx, fyBounds.StartUtc, fyBounds.EndUtcExclusive, currentUser, utcNow, token).ConfigureAwait(False)

                    Dim posted = Await _glStore.InsertJournalEntryAsync(tx, draft, token).ConfigureAwait(False)

                    Await _glStore.InsertActivityLogAsync(
                        tx,
                        New ActivityLogEntry() With {
                            .SourceApp = "VISTA.Accounting",
                            .UserId = SessionContext.CurrentUserId,
                            .Username = currentUser,
                            .UserRole = CInt(SessionContext.CurrentRole),
                            .ActionType = ActivityActionTypes.FISCAL_YEAR_CLOSED,
                            .EntityType = "JournalEntry",
                            .EntityId = posted.EntryId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                            .Summary = $"Closed fiscal year {request.FiscalYear} ({closedPeriodsCount} period(s) closed, closing JE {posted.JournalNumber}, net income ₱{netIncome:N2})."
                        },
                        token).ConfigureAwait(False)

                    Return New FiscalYearCloseResult() With {
                        .FiscalYear = request.FiscalYear,
                        .ClosingJournalEntryId = posted.EntryId,
                        .JournalNumber = posted.JournalNumber,
                        .NetIncomeClosed = netIncome,
                        .PeriodsClosedCount = closedPeriodsCount
                    }
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function ReverseJournalEntryAsync(
            journalEntryId As Integer,
            reason As String,
            Optional ct As CancellationToken = Nothing) As Task(Of JournalEntry)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.ACC_GL_POST,
                UserRole.Accountant, UserRole.Manager, UserRole.SuperAdmin)

            If journalEntryId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(journalEntryId))
            Dim trimmedReason As String = If(reason, String.Empty).Trim()
            If String.IsNullOrWhiteSpace(trimmedReason) Then
                Throw New ArgumentException("Reversal reason is required.", NameOf(reason))
            End If
            If trimmedReason.Length > 300 Then
                Throw New ArgumentException("Reversal reason cannot exceed 300 characters.", NameOf(reason))
            End If

            Dim currentUser As String = SessionContext.CurrentUsername
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IAccountingTransaction, token As CancellationToken) As Task(Of JournalEntry)
                    Dim target As JournalEntry = Await _glStore.GetJournalEntryByIdAsync(journalEntryId, tx, RowLockMode.Share, token).ConfigureAwait(False)
                    If target Is Nothing Then
                        Throw New InvalidOperationException($"Journal entry #{journalEntryId} was not found.")
                    End If
                    If target.EntryType <> JournalEntryType.Adjusting Then
                        Throw New InvalidOperationException("Only Adjusting journal entries can be reversed.")
                    End If
                    If target.ReversedJournalEntryId.HasValue Then
                        Throw New InvalidOperationException($"Journal entry {target.JournalNumber} is itself a reversal and cannot be reversed.")
                    End If
                    If target.IsReversed OrElse Await _glStore.HasReversalEntryAsync(tx, target.Id, token).ConfigureAwait(False) Then
                        Throw New InvalidOperationException($"Journal entry {target.JournalNumber} has already been reversed.")
                    End If
                    If target.Lines Is Nothing OrElse target.Lines.Count < 2 Then
                        Throw New InvalidOperationException($"Journal entry {target.JournalNumber} does not have valid lines to reverse.")
                    End If

                    Dim periodId As Integer? = Await _glStore.GetOpenManilaPeriodIdAsync(tx, utcNow, token).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Dim manilaToday As Date = AccountingDateNormalization.ToManilaDate(utcNow)
                        Throw New InvalidOperationException($"The Manila financial period for {manilaToday:yyyy-MM} is closed or missing.")
                    End If

                    Dim builder As New JournalPostingBuilder()
                    For Each ln As JournalEntryLine In target.Lines
                        If ln.Debit > 0D Then
                            builder.AddCredit(ln.AccountCode, ln.Debit, $"Reversal of {target.JournalNumber}")
                        ElseIf ln.Credit > 0D Then
                            builder.AddDebit(ln.AccountCode, ln.Credit, $"Reversal of {target.JournalNumber}")
                        End If
                    Next

                    Dim rawDesc As String = $"Reversal of {target.JournalNumber}: {trimmedReason}"
                    Dim clampedDesc As String = If(rawDesc.Length > 255, rawDesc.Substring(0, 255), rawDesc)
                    Dim draft As JournalPostingDraft = builder.Build(
                        JournalEntryType.Adjusting,
                        "VISTA.Accounting",
                        $"REV-{target.JournalNumber}",
                        periodId.Value,
                        utcNow,
                        clampedDesc,
                        currentUser,
                        target.Id)

                    Dim posted = Await _glStore.InsertJournalEntryAsync(tx, draft, token).ConfigureAwait(False)

                    Await _glStore.InsertActivityLogAsync(
                        tx,
                        New ActivityLogEntry() With {
                            .SourceApp = "VISTA.Accounting",
                            .UserId = SessionContext.CurrentUserId,
                            .Username = currentUser,
                            .UserRole = CInt(SessionContext.CurrentRole),
                            .ActionType = ActivityActionTypes.GL_REVERSAL_POSTED,
                            .EntityType = "JournalEntry",
                            .EntityId = posted.EntryId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                            .Summary = $"Reversed adjusting JE {target.JournalNumber} via {posted.JournalNumber}: {trimmedReason}"
                        },
                        token).ConfigureAwait(False)

                    Return BuildJournalEntryModel(posted.EntryId, posted.JournalNumber, draft, currentUser)
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Private Async Function PostManualJournalInternalAsync(
            entryType As JournalEntryType,
            entryDateUtc As DateTime,
            entryDateManila As Date,
            sourceRef As String,
            description As String,
            lines As IReadOnlyList(Of ManualJournalLineInput),
            requireNoExistingOpening As Boolean,
            currentUser As String,
            ct As CancellationToken) As Task(Of JournalEntry)

            If lines Is Nothing OrElse lines.Count < 2 Then
                Throw New InvalidOperationException("A manual journal entry requires at least two lines.")
            End If

            Dim builder As New JournalPostingBuilder()
            Dim distinctCodes As New HashSet(Of String)(StringComparer.Ordinal)

            For Each ln As ManualJournalLineInput In lines
                If ln Is Nothing Then Throw New ArgumentException("Journal line cannot be null.", NameOf(lines))
                Dim code As String = NormalizeAccountCode(ln.AccountCode)
                distinctCodes.Add(code)
                Dim dr As Decimal = Math.Round(ln.Debit, 2, MidpointRounding.ToEven)
                Dim cr As Decimal = Math.Round(ln.Credit, 2, MidpointRounding.ToEven)
                If dr <> ln.Debit OrElse cr <> ln.Credit Then
                    Throw New ArgumentException("Journal amounts cannot have more than 2 decimal places.", NameOf(lines))
                End If
                If (dr > 0D AndAlso cr > 0D) OrElse (dr <= 0D AndAlso cr <= 0D) Then
                    Throw New ArgumentException($"Line for account '{code}' must specify either a positive Debit or a positive Credit.", NameOf(lines))
                End If
                If dr > 0D Then
                    builder.AddDebit(code, dr, ln.LineMemo)
                Else
                    builder.AddCredit(code, cr, ln.LineMemo)
                End If
            Next

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IAccountingTransaction, token As CancellationToken) As Task(Of JournalEntry)
                    Dim periodId As Integer? = Await _glStore.GetOpenManilaPeriodIdAsync(tx, entryDateUtc, token).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException($"The Manila financial period for {entryDateManila:yyyy-MM} is closed or missing.")
                    End If

                    If requireNoExistingOpening Then
                        Dim hasOpening As Boolean = Await _glStore.HasOpeningBalanceEntryAsync(tx, token).ConfigureAwait(False)
                        If hasOpening Then
                            Throw New InvalidOperationException("Opening balances have already been posted.")
                        End If
                    End If

                    For Each code As String In distinctCodes
                        Dim acct As ChartOfAccount = Await _glStore.GetAccountByCodeAsync(code, tx, RowLockMode.Share, token).ConfigureAwait(False)
                        If acct Is Nothing Then
                            Throw New InvalidOperationException($"Account '{code}' does not exist in Chart of Accounts.")
                        End If
                        If Not acct.IsActive Then
                            Throw New InvalidOperationException($"Account '{code}' ({acct.AccountName}) is inactive.")
                        End If
                        If Not acct.AllowManualEntry Then
                            Throw New InvalidOperationException($"Manual entries are blocked on sub-ledger control account '{code}' ({acct.AccountName}).")
                        End If
                    Next

                    Dim draft As JournalPostingDraft = builder.Build(
                        entryType,
                        "VISTA.Accounting",
                        sourceRef,
                        periodId.Value,
                        entryDateUtc,
                        description,
                        currentUser)

                    Dim posted = Await _glStore.InsertJournalEntryAsync(tx, draft, token).ConfigureAwait(False)
                    Dim actionType As String = If(entryType = JournalEntryType.Opening, ActivityActionTypes.GL_OPENING_POSTED, ActivityActionTypes.GL_ADJUSTING_POSTED)
                    Await _glStore.InsertActivityLogAsync(
                        tx,
                        New ActivityLogEntry() With {
                            .SourceApp = "VISTA.Accounting",
                            .UserId = SessionContext.CurrentUserId,
                            .Username = currentUser,
                            .UserRole = CInt(SessionContext.CurrentRole),
                            .ActionType = actionType,
                            .EntityType = "JournalEntry",
                            .EntityId = posted.EntryId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                            .Summary = $"Posted {entryType} JE {posted.JournalNumber} ({draft.SourceReference}) for ₱{draft.TotalDebit:N2}."
                        },
                        token).ConfigureAwait(False)
                    Return BuildJournalEntryModel(posted.EntryId, posted.JournalNumber, draft, currentUser)
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Private Shared Function BuildJournalEntryModel(
            entryId As Integer,
            journalNumber As String,
            draft As JournalPostingDraft,
            createdBy As String) As JournalEntry

            Return New JournalEntry() With {
                .Id = entryId,
                .JournalNumber = journalNumber,
                .EntryType = draft.EntryType,
                .SourceApp = draft.SourceApp,
                .SourceReference = draft.SourceReference,
                .PeriodId = draft.PeriodId,
                .EntryDateUtc = draft.EntryDateUtc,
                .Description = draft.Description,
                .CreatedBy = createdBy,
                .CreatedAt = ManilaBusinessClock.UtcNow(),
                .TotalDebit = draft.TotalDebit,
                .TotalCredit = draft.TotalCredit,
                .ReversedJournalEntryId = draft.ReversedJournalEntryId,
                .Lines = draft.Lines.Select(Function(l) New JournalEntryLine() With {
                    .JournalEntryId = entryId,
                    .AccountCode = l.AccountCode,
                    .Debit = l.Debit,
                    .Credit = l.Credit,
                    .LineMemo = l.LineMemo
                }).ToArray()
            }
        End Function

        Private Shared Function NormalizeAccountCode(code As String) As String
            Dim trimmed As String = If(code, String.Empty).Trim()
            If trimmed.Length < 3 OrElse trimmed.Length > 16 Then
                Throw New ArgumentException("AccountCode must be between 3 and 16 characters.", NameOf(code))
            End If
            Return trimmed
        End Function

        Private Shared Sub ValidateYear(year As Integer, paramName As String)
            If year < 2000 OrElse year > 2100 Then
                Throw New ArgumentOutOfRangeException(paramName, "Year must be between 2000 and 2100.")
            End If
        End Sub
    End Class
End Namespace
