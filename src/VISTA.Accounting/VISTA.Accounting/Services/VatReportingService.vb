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
    Public NotInheritable Class VatReportingService
        Private ReadOnly _txRunner As IAccountingTransactionRunner
        Private ReadOnly _vatStore As IVatReportingStore
        Private ReadOnly _glStore As IGeneralLedgerStore

        Public Sub New(txRunner As IAccountingTransactionRunner, vatStore As IVatReportingStore, glStore As IGeneralLedgerStore)
            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If vatStore Is Nothing Then Throw New ArgumentNullException(NameOf(vatStore))
            If glStore Is Nothing Then Throw New ArgumentNullException(NameOf(glStore))
            _txRunner = txRunner
            _vatStore = vatStore
            _glStore = glStore
        End Sub

        Public Async Function GetAvailableFiscalYearsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Integer))
            AccountingRoleGuard.AssertCanRead()
            Return Await _glStore.GetAvailableFiscalYearsAsync(ct).ConfigureAwait(False)
        End Function

        Public Async Function GetVatConfigurationAsync(Optional ct As CancellationToken = Nothing) As Task(Of VatConfigurationSnapshot)
            AccountingRoleGuard.AssertCanRead()
            Dim cfg As VatConfigurationSnapshot = Await _vatStore.GetVatConfigurationAsync(Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If cfg Is Nothing Then
                Throw New InvalidOperationException("Pos_VatConfiguration (Id = 1) is missing.")
            End If
            Return cfg
        End Function

        Public Async Function PreviewReturnAsync(
            request As GenerateVatReturnRequest,
            Optional includeLines As Boolean = True,
            Optional ct As CancellationToken = Nothing) As Task(Of VatReturn)

            AccountingRoleGuard.AssertCanRead()
            Dim resolved = ResolveReturnPeriod(request)

            Dim vatConfig As VatConfigurationSnapshot = Await GetVatConfigurationAsync(ct).ConfigureAwait(False)
            Dim expectedIsVat As Boolean = Await ResolveEffectiveVatStatusAsync(resolved.StartUtc, resolved.EndUtc, vatConfig, Nothing, ct).ConfigureAwait(False)

            Dim sales As IReadOnlyList(Of VatSourceSaleLine) = Await _vatStore.GetSourceSalesForVatPeriodAsync(resolved.StartUtc, resolved.EndUtc, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            Dim purchases As IReadOnlyList(Of VatSourcePurchaseLine) = If(
                request.FormType = BirFormType.Form2551Q,
                Array.Empty(Of VatSourcePurchaseLine)(),
                Await _vatStore.GetSourcePurchasesForVatPeriodAsync(resolved.StartUtc, resolved.EndUtc, Nothing, RowLockMode.None, ct).ConfigureAwait(False))

            Dim computed As VatReturn = BirTaxCalculator.ComputeVatReturn(request.FormType, expectedIsVat, vatConfig, sales, purchases)
            computed.Id = 0
            computed.Year = request.Year
            computed.Period = request.Period
            computed.PeriodType = resolved.PeriodType
            computed.FilingStatus = VatFilingStatus.Draft
            computed.GeneratedAt = ManilaBusinessClock.UtcNow()
            If Not includeLines Then
                computed.Lines = Array.Empty(Of VatReturnLine)()
            End If
            Return computed
        End Function

        Public Async Function GetReturnWithLinesAsync(
            vatReturnId As Integer,
            Optional lineLimit As Integer? = 500,
            Optional ct As CancellationToken = Nothing) As Task(Of VatReturn)

            AccountingRoleGuard.AssertCanRead()
            Dim header As VatReturn = Await _vatStore.GetVatReturnByIdAsync(vatReturnId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If header Is Nothing Then Return Nothing

            Dim lines As IReadOnlyList(Of VatReturnLine) = Await _vatStore.GetVatReturnLinesAsync(vatReturnId, lineLimit, Nothing, ct).ConfigureAwait(False)
            Dim subInfo = Await _vatStore.GetVatReturnMonthlySubtotalsAsync(vatReturnId, Nothing, ct).ConfigureAwait(False)
            header.Lines = lines
            header.TotalLineCount = subInfo.TotalLineCount
            header.MonthlySubtotals = If(
                header.FormType = BirFormType.Form2550M,
                Array.Empty(Of VatReturnMonthSubtotal)(),
                subInfo.MonthlySubtotals)
            Return header
        End Function

        Public Async Function GetReturnHistoryAsync(
            year As Integer,
            period As Integer,
            formType As BirFormType,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReturnVersionOption))

            AccountingRoleGuard.AssertCanRead()
            Dim resolved = ResolveReturnPeriod(New GenerateVatReturnRequest() With {
                .Year = year,
                .Period = period,
                .FormType = formType
            })
            Return Await _vatStore.GetVatReturnHistoryAsync(year, period, resolved.PeriodType, formType, Nothing, ct).ConfigureAwait(False)
        End Function

        Public Async Function GetVatReliefAsync(
            reliefType As VatReliefType,
            year As Integer,
            month As Integer,
            Optional includeAllLines As Boolean = False,
            Optional ct As CancellationToken = Nothing) As Task(Of VatReliefSummaryDto)

            AccountingRoleGuard.AssertCanRead()
            If Not System.Enum.IsDefined(GetType(VatReliefType), reliefType) Then
                Throw New ArgumentOutOfRangeException(NameOf(reliefType))
            End If

            Dim bounds = AccountingDateNormalization.GetManilaMonthBoundsUtc(year, month)
            Dim cfg As VatConfigurationSnapshot = Await GetVatConfigurationAsync(ct).ConfigureAwait(False)

            Dim limit As Integer? = If(includeAllLines, CType(Nothing, Integer?), 500)
            Dim lines As IReadOnlyList(Of VatReliefRowDto) = If(
                reliefType = VatReliefType.SalesSls,
                Await _vatStore.GetVatReliefSalesAsync(bounds.StartUtc, bounds.EndUtcExclusive, limit, ct).ConfigureAwait(False),
                Await _vatStore.GetVatReliefPurchasesAsync(bounds.StartUtc, bounds.EndUtcExclusive, limit, ct).ConfigureAwait(False))

            Dim totals As VatReliefPeriodTotals = Await _vatStore.GetVatReliefPeriodTotalsAsync(bounds.StartUtc, bounds.EndUtcExclusive, reliefType, ct).ConfigureAwait(False)
            Dim start12MonthDate As Date = New Date(year, month, 1).AddMonths(-11)
            Dim start12Utc As DateTime = AccountingDateNormalization.GetManilaMonthBoundsUtc(start12MonthDate.Year, start12MonthDate.Month).StartUtc
            Dim trend As IReadOnlyList(Of VatReliefTrendRowDto) = Await _vatStore.GetVatReliefMonthlyTrendAsync(start12Utc, bounds.EndUtcExclusive, reliefType, ct).ConfigureAwait(False)

            Return New VatReliefSummaryDto() With {
                .ReliefType = reliefType,
                .PeriodLabel = $"{year}-{month:D2} (PHT)",
                .BusinessName = If(cfg.BusinessName, String.Empty),
                .BusinessAddress = If(cfg.BusinessAddress, String.Empty),
                .BusinessTIN = If(cfg.BusinessTIN, String.Empty),
                .TotalLineCount = totals.TotalRecordCount,
                .TotalVatableAmount = totals.TotalVatableAmount,
                .TotalVatExemptAmount = totals.TotalVatExemptAmount,
                .TotalZeroRatedAmount = totals.TotalZeroRatedAmount,
                .TotalVatAmount = totals.TotalVatAmount,
                .Lines = lines,
                .MonthlyTrend = trend
            }
        End Function

        Public Async Function GenerateReturnAsync(
            request As GenerateVatReturnRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of VatReturn)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.ACC_VAT_FILE,
                UserRole.Accountant, UserRole.Manager, UserRole.SuperAdmin)

            Dim resolved = ResolveReturnPeriod(request)
            Dim currentUser As String = SessionContext.CurrentUsername
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IAccountingTransaction, token As CancellationToken) As Task(Of VatReturn)
                    Dim periods = Await _vatStore.LockCoveringMonthlyPeriodsAsync(tx, resolved.StartUtc, resolved.EndUtc, RowLockMode.Share, token).ConfigureAwait(False)
                    If periods.Count <> resolved.ExpectedMonths Then
                        Throw New InvalidOperationException($"Covering monthly financial periods ({resolved.ExpectedMonths} required) do not exist for {request.Year}-{request.Period}.")
                    End If

                    Dim existing As VatReturn = Await _vatStore.GetLatestVatReturnAsync(
                        request.Year, request.Period, resolved.PeriodType, request.FormType, tx, RowLockMode.ForUpdate, token).ConfigureAwait(False)
                    If existing IsNot Nothing AndAlso (existing.AmendmentNumber > 0 OrElse existing.FilingStatus >= VatFilingStatus.Filed) Then
                        Throw New InvalidOperationException("This period already has a filed return. Use Amend Return to create an amendment.")
                    End If

                    Dim vatConfig As VatConfigurationSnapshot = Await _vatStore.GetVatConfigurationAsync(tx, RowLockMode.Share, token).ConfigureAwait(False)
                    If vatConfig Is Nothing Then
                        Throw New InvalidOperationException("Pos_VatConfiguration (Id = 1) is missing.")
                    End If

                    Dim expectedIsVat As Boolean = Await ResolveEffectiveVatStatusAsync(resolved.StartUtc, resolved.EndUtc, vatConfig, tx, token).ConfigureAwait(False)
                    Dim sales = Await _vatStore.GetSourceSalesForVatPeriodAsync(resolved.StartUtc, resolved.EndUtc, tx, RowLockMode.Share, token).ConfigureAwait(False)
                    Dim purchases = If(
                        request.FormType = BirFormType.Form2551Q,
                        Array.Empty(Of VatSourcePurchaseLine)(),
                        Await _vatStore.GetSourcePurchasesForVatPeriodAsync(resolved.StartUtc, resolved.EndUtc, tx, RowLockMode.Share, token).ConfigureAwait(False))

                    Dim computed As VatReturn = BirTaxCalculator.ComputeVatReturn(request.FormType, expectedIsVat, vatConfig, sales, purchases)
                    computed.Year = request.Year
                    computed.Period = request.Period
                    computed.PeriodType = resolved.PeriodType
                    computed.AmendmentNumber = 0
                    computed.FilingStatus = VatFilingStatus.Generated
                    computed.GeneratedAt = utcNow

                    If existing Is Nothing Then
                        computed.CreatedBy = currentUser
                        computed.CreatedAt = utcNow
                        Dim newId As Integer
                        Try
                            newId = Await _vatStore.InsertVatReturnAsync(tx, computed, token).ConfigureAwait(False)
                        Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                            Throw New ConcurrencyConflictException("VatReturn", $"{request.Year}-{request.Period}", "A BIR return for this period was created concurrently.", ex)
                        End Try
                        computed.Id = newId
                        computed.RowVersion = 1UL
                        StampLineAudit(computed.Lines, newId, currentUser, utcNow)
                        Await _vatStore.InsertVatReturnLinesAsync(tx, computed.Lines, token).ConfigureAwait(False)
                    Else
                        computed.Id = existing.Id
                        computed.CreatedBy = existing.CreatedBy
                        computed.CreatedAt = existing.CreatedAt
                        computed.ModifiedBy = currentUser
                        computed.ModifiedAt = utcNow
                        Await _vatStore.DeleteVatReturnLinesAsync(tx, existing.Id, token).ConfigureAwait(False)
                        Dim updated As Integer = Await _vatStore.UpdateVatReturnAsync(tx, computed, existing.RowVersion, token).ConfigureAwait(False)
                        If updated <> 1 Then
                            Throw New ConcurrencyConflictException("VatReturn", existing.Id.ToString(), "The BIR return was modified concurrently.")
                        End If
                        computed.RowVersion = existing.RowVersion + 1UL
                        StampLineAudit(computed.Lines, existing.Id, currentUser, utcNow)
                        Await _vatStore.InsertVatReturnLinesAsync(tx, computed.Lines, token).ConfigureAwait(False)
                    End If

                    Return computed
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function FileReturnAsync(
            request As FileVatReturnRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of VatReturn)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.ACC_VAT_FILE,
                UserRole.Accountant, UserRole.Manager, UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            Dim extRef As String = NormalizeExternalFilingReference(request.ExternalFilingReference)

            Dim preRead As VatReturn = Await _vatStore.GetVatReturnByIdAsync(request.VatReturnId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If preRead Is Nothing Then
                Throw New InvalidOperationException($"BIR return #{request.VatReturnId} was not found.")
            End If

            Dim resolved = ResolveReturnPeriod(New GenerateVatReturnRequest() With {
                .Year = preRead.Year,
                .Period = preRead.Period,
                .FormType = preRead.FormType
            })
            Dim currentUser As String = SessionContext.CurrentUsername
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IAccountingTransaction, token As CancellationToken) As Task(Of VatReturn)
                    Dim periods = Await _vatStore.LockCoveringMonthlyPeriodsAsync(tx, resolved.StartUtc, resolved.EndUtc, RowLockMode.ForUpdate, token).ConfigureAwait(False)
                    If periods.Count <> resolved.ExpectedMonths Then
                        Throw New InvalidOperationException("Covering monthly financial periods are missing.")
                    End If
                    Dim postingPeriod As FinancialPeriod = periods.OrderBy(Function(p) p.StartDate).Last()
                    If postingPeriod.IsClosed Then
                        Throw New InvalidOperationException($"Cannot file BIR return for closed financial period ({preRead.Year}-{preRead.Period}).")
                    End If

                    Dim locked As VatReturn = Await _vatStore.GetVatReturnByIdAsync(request.VatReturnId, tx, RowLockMode.ForUpdate, token).ConfigureAwait(False)
                    If locked Is Nothing Then
                        Throw New InvalidOperationException($"BIR return #{request.VatReturnId} was not found.")
                    End If
                    If locked.RowVersion <> request.ExpectedRowVersion Then
                        Throw New ConcurrencyConflictException("VatReturn", request.VatReturnId.ToString(), $"BIR return #{request.VatReturnId} was modified by another user.")
                    End If
                    If locked.FilingStatus >= VatFilingStatus.Filed Then
                        Throw New InvalidOperationException($"BIR return #{request.VatReturnId} is already {locked.FilingStatus}.")
                    End If

                    Dim vatConfig As VatConfigurationSnapshot = Await _vatStore.GetVatConfigurationAsync(tx, RowLockMode.Share, token).ConfigureAwait(False)
                    If vatConfig Is Nothing Then
                        Throw New InvalidOperationException("Pos_VatConfiguration (Id = 1) is missing.")
                    End If

                    Dim expectedIsVat As Boolean = Await ResolveEffectiveVatStatusAsync(resolved.StartUtc, resolved.EndUtc, vatConfig, tx, token).ConfigureAwait(False)
                    Dim sales = Await _vatStore.GetSourceSalesForVatPeriodAsync(resolved.StartUtc, resolved.EndUtc, tx, RowLockMode.Share, token).ConfigureAwait(False)
                    Dim purchases = If(
                        locked.FormType = BirFormType.Form2551Q,
                        Array.Empty(Of VatSourcePurchaseLine)(),
                        Await _vatStore.GetSourcePurchasesForVatPeriodAsync(resolved.StartUtc, resolved.EndUtc, tx, RowLockMode.Share, token).ConfigureAwait(False))

                    Dim computed As VatReturn = BirTaxCalculator.ComputeVatReturn(locked.FormType, expectedIsVat, vatConfig, sales, purchases)
                    computed.Id = locked.Id
                    computed.Year = locked.Year
                    computed.Period = locked.Period
                    computed.PeriodType = locked.PeriodType
                    computed.AmendmentNumber = locked.AmendmentNumber
                    computed.FilingStatus = VatFilingStatus.Filed
                    computed.FiledAt = utcNow
                    computed.FiledBy = currentUser
                    computed.ExternalFilingReference = extRef
                    computed.GeneratedAt = locked.GeneratedAt
                    computed.CreatedBy = locked.CreatedBy
                    computed.CreatedAt = locked.CreatedAt
                    computed.ModifiedBy = currentUser
                    computed.ModifiedAt = utcNow

                    Await _vatStore.DeleteVatReturnLinesAsync(tx, locked.Id, token).ConfigureAwait(False)
                    Dim updated As Integer = Await _vatStore.UpdateVatReturnAsync(tx, computed, request.ExpectedRowVersion, token).ConfigureAwait(False)
                    If updated <> 1 Then
                        Throw New ConcurrencyConflictException("VatReturn", request.VatReturnId.ToString(), $"BIR return #{request.VatReturnId} was modified concurrently.")
                    End If
                    computed.RowVersion = request.ExpectedRowVersion + 1UL
                    StampLineAudit(computed.Lines, locked.Id, currentUser, utcNow)
                    Await _vatStore.InsertVatReturnLinesAsync(tx, computed.Lines, token).ConfigureAwait(False)

                    Dim baseRef As String = BuildTaxSourceReference(computed.FormType, computed.Year, computed.Period)
                    Await PostBirTaxClearingGlAsync(tx, computed, postingPeriod, baseRef, currentUser, token).ConfigureAwait(False)

                    Dim refSuffix As String = If(String.IsNullOrWhiteSpace(extRef), String.Empty, $" (Ref: {extRef})")
                    Await _vatStore.InsertActivityLogAsync(
                        tx,
                        New ActivityLogEntry() With {
                            .SourceApp = "VISTA.Accounting",
                            .UserId = SessionContext.CurrentUserId,
                            .Username = currentUser,
                            .UserRole = CInt(SessionContext.CurrentRole),
                            .ActionType = ActivityActionTypes.VAT_RETURN_FILED,
                            .EntityType = "VatReturn",
                            .EntityId = computed.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                            .Summary = $"Filed {computed.FormType} for {computed.Year}-{computed.Period}{refSuffix}."
                        },
                        token).ConfigureAwait(False)

                    Return computed
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function AmendReturnAsync(
            request As AmendVatReturnRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of VatReturn)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.ACC_VAT_FILE,
                UserRole.Accountant, UserRole.Manager, UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            Dim extRef As String = NormalizeExternalFilingReference(request.ExternalFilingReference)

            Dim preRead As VatReturn = Await _vatStore.GetVatReturnByIdAsync(request.SourceVatReturnId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If preRead Is Nothing Then
                Throw New InvalidOperationException($"Source BIR return #{request.SourceVatReturnId} was not found.")
            End If

            Dim resolved = ResolveReturnPeriod(New GenerateVatReturnRequest() With {
                .Year = preRead.Year,
                .Period = preRead.Period,
                .FormType = preRead.FormType
            })
            Dim currentUser As String = SessionContext.CurrentUsername
            Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IAccountingTransaction, token As CancellationToken) As Task(Of VatReturn)
                    Dim periods = Await _vatStore.LockCoveringMonthlyPeriodsAsync(tx, resolved.StartUtc, resolved.EndUtc, RowLockMode.ForUpdate, token).ConfigureAwait(False)
                    If periods.Count <> resolved.ExpectedMonths Then
                        Throw New InvalidOperationException("Covering monthly financial periods are missing.")
                    End If
                    Dim postingPeriod As FinancialPeriod = periods.OrderBy(Function(p) p.StartDate).Last()
                    If postingPeriod.IsClosed Then
                        Throw New InvalidOperationException($"Cannot amend BIR return for closed financial period ({preRead.Year}-{preRead.Period}).")
                    End If

                    Dim source As VatReturn = Await _vatStore.GetVatReturnByIdAsync(request.SourceVatReturnId, tx, RowLockMode.ForUpdate, token).ConfigureAwait(False)
                    If source Is Nothing Then
                        Throw New InvalidOperationException($"Source BIR return #{request.SourceVatReturnId} was not found.")
                    End If
                    If source.FilingStatus < VatFilingStatus.Filed Then
                        Throw New InvalidOperationException("Only Filed or Amended returns can be amended.")
                    End If

                    Dim latest As VatReturn = Await _vatStore.GetLatestVatReturnAsync(
                        source.Year, source.Period, source.PeriodType, source.FormType, tx, RowLockMode.ForUpdate, token).ConfigureAwait(False)
                    Dim nextAmend As Integer = If(latest IsNot Nothing, latest.AmendmentNumber + 1, source.AmendmentNumber + 1)

                    Dim vatConfig As VatConfigurationSnapshot = Await _vatStore.GetVatConfigurationAsync(tx, RowLockMode.Share, token).ConfigureAwait(False)
                    If vatConfig Is Nothing Then
                        Throw New InvalidOperationException("Pos_VatConfiguration (Id = 1) is missing.")
                    End If

                    Dim sales = Await _vatStore.GetSourceSalesForVatPeriodAsync(resolved.StartUtc, resolved.EndUtc, tx, RowLockMode.Share, token).ConfigureAwait(False)
                    Dim purchases = If(
                        source.FormType = BirFormType.Form2551Q,
                        Array.Empty(Of VatSourcePurchaseLine)(),
                        Await _vatStore.GetSourcePurchasesForVatPeriodAsync(resolved.StartUtc, resolved.EndUtc, tx, RowLockMode.Share, token).ConfigureAwait(False))

                    Dim computed As VatReturn = BirTaxCalculator.ComputeVatReturn(source.FormType, source.IsVatRegisteredSnapshot, vatConfig, sales, purchases)
                    computed.Year = source.Year
                    computed.Period = source.Period
                    computed.PeriodType = source.PeriodType
                    computed.AmendmentNumber = nextAmend
                    computed.FilingStatus = VatFilingStatus.Amended
                    computed.FiledAt = utcNow
                    computed.FiledBy = currentUser
                    computed.ExternalFilingReference = extRef
                    computed.GeneratedAt = utcNow
                    computed.CreatedBy = currentUser
                    computed.CreatedAt = utcNow

                    Dim newId As Integer
                    Try
                        newId = Await _vatStore.InsertVatReturnAsync(tx, computed, token).ConfigureAwait(False)
                    Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                        Throw New ConcurrencyConflictException("VatReturn", $"{source.Year}-{source.Period}", "An amendment for this BIR return was created concurrently.", ex)
                    End Try
                    computed.Id = newId
                    computed.RowVersion = 1UL
                    StampLineAudit(computed.Lines, newId, currentUser, utcNow)
                    Await _vatStore.InsertVatReturnLinesAsync(tx, computed.Lines, token).ConfigureAwait(False)

                    Dim baseRef As String = BuildTaxSourceReference(computed.FormType, computed.Year, computed.Period)
                    Dim priorEntry As JournalEntry = Await _glStore.GetLatestJournalEntryBySourcePrefixAsync(tx, baseRef, token).ConfigureAwait(False)
                    If priorEntry IsNot Nothing AndAlso priorEntry.Lines IsNot Nothing AndAlso priorEntry.Lines.Count >= 2 Then
                        Dim revBuilder As New JournalPostingBuilder()
                        For Each ln As JournalEntryLine In priorEntry.Lines
                            If ln.Debit > 0D Then
                                revBuilder.AddCredit(ln.AccountCode, ln.Debit, $"Reverse {priorEntry.JournalNumber}")
                            ElseIf ln.Credit > 0D Then
                                revBuilder.AddDebit(ln.AccountCode, ln.Credit, $"Reverse {priorEntry.JournalNumber}")
                            End If
                        Next
                        Dim revDraft As JournalPostingDraft = revBuilder.Build(
                            JournalEntryType.Operational,
                            "VISTA.Accounting",
                            $"{baseRef}-REV{nextAmend}",
                            postingPeriod.Id,
                            postingPeriod.EndDate.AddSeconds(-1),
                            $"Reverse {computed.FormType} GL clearing ({priorEntry.JournalNumber}) for Amendment #{nextAmend}",
                            currentUser)
                        Await _glStore.InsertJournalEntryAsync(tx, revDraft, token).ConfigureAwait(False)
                    End If

                    Await PostBirTaxClearingGlAsync(tx, computed, postingPeriod, $"{baseRef}-A{nextAmend}", currentUser, token).ConfigureAwait(False)

                    Dim refSuffix As String = If(String.IsNullOrWhiteSpace(extRef), String.Empty, $" (Ref: {extRef})")
                    Await _vatStore.InsertActivityLogAsync(
                        tx,
                        New ActivityLogEntry() With {
                            .SourceApp = "VISTA.Accounting",
                            .UserId = SessionContext.CurrentUserId,
                            .Username = currentUser,
                            .UserRole = CInt(SessionContext.CurrentRole),
                            .ActionType = ActivityActionTypes.VAT_RETURN_AMENDED,
                            .EntityType = "VatReturn",
                            .EntityId = computed.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                            .Summary = $"Filed Amendment #{nextAmend} of {computed.FormType} for {computed.Year}-{computed.Period}{refSuffix}."
                        },
                        token).ConfigureAwait(False)

                    Return computed
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Private Shared Function NormalizeExternalFilingReference(raw As String) As String
            If String.IsNullOrWhiteSpace(raw) Then
                Return Nothing
            End If
            Dim trimmed As String = raw.Trim()
            If trimmed.Length > 128 Then
                Throw New ArgumentException("External filing reference cannot exceed 128 characters.", NameOf(raw))
            End If
            Return trimmed
        End Function

        Private Async Function PostBirTaxClearingGlAsync(
            tx As IAccountingTransaction,
            computed As VatReturn,
            postingPeriod As FinancialPeriod,
            sourceRef As String,
            currentUser As String,
            ct As CancellationToken) As Task

            Dim entryDateUtc As DateTime = postingPeriod.EndDate.AddSeconds(-1)

            If computed.FormType = BirFormType.Form2551Q Then
                Dim pctTax As Decimal = Math.Round(computed.VatPayable, 2, MidpointRounding.ToEven)
                If pctTax <= 0D Then
                    Return
                End If
                Dim pctBuilder As New JournalPostingBuilder()
                pctBuilder.AddDebit(GlAccountCodes.PercentageTaxExpense, pctTax, $"BIR 2551Q {computed.Year}-Q{computed.Period}")
                pctBuilder.AddCredit(GlAccountCodes.PercentageTaxPayable, pctTax, $"BIR 2551Q payable {computed.Year}-Q{computed.Period}")
                Dim pctDraft As JournalPostingDraft = pctBuilder.Build(
                    JournalEntryType.Operational,
                    "VISTA.Accounting",
                    sourceRef,
                    postingPeriod.Id,
                    entryDateUtc,
                    $"BIR 2551Q Percentage Tax accrual ({computed.Year}-Q{computed.Period})",
                    currentUser)
                Await _glStore.InsertJournalEntryAsync(tx, pctDraft, ct).ConfigureAwait(False)
                Return
            End If

            Dim outputVatToClear As Decimal = Math.Round(computed.TotalOutputVat, 2, MidpointRounding.ToEven)
            Dim inputVatToClear As Decimal = Math.Round(computed.TotalInputVat, 2, MidpointRounding.ToEven)

            If computed.FormType = BirFormType.Form2550Q Then
                Dim startMonth As Integer = ((computed.Period - 1) * 3) + 1
                Dim unclearedMonths As New HashSet(Of Integer)()
                For m As Integer = startMonth To startMonth + 2
                    Dim monthlyPrefix As String = $"VAT-2550M-{computed.Year}-{m:D2}"
                    Dim alreadyCleared As Boolean = Await _glStore.HasJournalEntriesWithSourcePrefixAsync(tx, monthlyPrefix, ct).ConfigureAwait(False)
                    If Not alreadyCleared Then
                        unclearedMonths.Add(m)
                    End If
                Next

                If unclearedMonths.Count = 0 Then
                    Return
                End If

                If unclearedMonths.Count < 3 Then
                    outputVatToClear = 0D
                    inputVatToClear = 0D
                    For Each ln As VatReturnLine In computed.Lines
                        Dim m As Integer = AccountingDateNormalization.ToManilaDateTime(ln.TransactionDate).Month
                        If unclearedMonths.Contains(m) Then
                            outputVatToClear += ln.OutputVat
                            inputVatToClear += ln.InputVat
                        End If
                    Next
                    outputVatToClear = Math.Round(outputVatToClear, 2, MidpointRounding.ToEven)
                    inputVatToClear = Math.Round(inputVatToClear, 2, MidpointRounding.ToEven)
                End If
            End If

            If outputVatToClear = 0D AndAlso inputVatToClear = 0D Then
                Return
            End If

            Dim netPayable As Decimal = Math.Round(outputVatToClear - inputVatToClear, 2, MidpointRounding.ToEven)
            Dim builder As New JournalPostingBuilder()
            If outputVatToClear > 0D Then
                builder.AddDebit(GlAccountCodes.OutputVat, outputVatToClear, $"Clear Output VAT ({sourceRef})")
            ElseIf outputVatToClear < 0D Then
                builder.AddCredit(GlAccountCodes.OutputVat, -outputVatToClear, $"Clear negative Output VAT ({sourceRef})")
            End If

            If inputVatToClear > 0D Then
                builder.AddCredit(GlAccountCodes.InputVat, inputVatToClear, $"Clear Input VAT ({sourceRef})")
            ElseIf inputVatToClear < 0D Then
                builder.AddDebit(GlAccountCodes.InputVat, -inputVatToClear, $"Clear negative Input VAT ({sourceRef})")
            End If

            If netPayable > 0D Then
                builder.AddCredit(GlAccountCodes.VatPayable, netPayable, $"Net VAT Payable ({sourceRef})")
            ElseIf netPayable < 0D Then
                builder.AddDebit(GlAccountCodes.ExcessInputVatCarryover, -netPayable, $"Excess Input VAT Carryover ({sourceRef})")
            End If

            Dim draft As JournalPostingDraft = builder.Build(
                JournalEntryType.Operational,
                "VISTA.Accounting",
                sourceRef,
                postingPeriod.Id,
                entryDateUtc,
                $"BIR {computed.FormType} VAT clearing ({sourceRef})",
                currentUser)
            Await _glStore.InsertJournalEntryAsync(tx, draft, ct).ConfigureAwait(False)
        End Function

        Private Shared Function BuildTaxSourceReference(formType As BirFormType, year As Integer, period As Integer) As String
            Select Case formType
                Case BirFormType.Form2550M
                    Return $"VAT-2550M-{year}-{period:D2}"
                Case BirFormType.Form2550Q
                    Return $"VAT-2550Q-{year}-Q{period}"
                Case Else
                    Return $"VAT-2551Q-{year}-Q{period}"
            End Select
        End Function

        Private Async Function ResolveEffectiveVatStatusAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            vatConfig As VatConfigurationSnapshot,
            tx As IAccountingTransaction,
            ct As CancellationToken) As Task(Of Boolean)

            If endUtcExclusive <= vatConfig.EffectiveFrom Then
                Dim historical As Boolean? = Await _vatStore.GetHistoricalVatRegistrationSnapshotAsync(startUtc, endUtcExclusive, tx, ct).ConfigureAwait(False)
                If historical.HasValue Then
                    Return historical.Value
                End If
            End If
            Return vatConfig.IsVatRegistered
        End Function

        Private Shared Sub StampLineAudit(lines As IReadOnlyList(Of VatReturnLine), vatReturnId As Integer, user As String, utcNow As DateTime)
            For Each ln As VatReturnLine In lines
                ln.VatReturnId = vatReturnId
                ln.CreatedBy = user
                ln.CreatedAt = utcNow
            Next
        End Sub

        Private Shared Function ResolveReturnPeriod(request As GenerateVatReturnRequest) As (PeriodType As VatReturnPeriodType, StartUtc As DateTime, EndUtc As DateTime, ExpectedMonths As Integer)
            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If Not System.Enum.IsDefined(GetType(BirFormType), request.FormType) Then
                Throw New ArgumentOutOfRangeException(NameOf(request))
            End If

            If request.FormType = BirFormType.Form2550M Then
                Dim bounds = AccountingDateNormalization.GetManilaMonthBoundsUtc(request.Year, request.Period)
                Return (VatReturnPeriodType.Monthly, bounds.StartUtc, bounds.EndUtcExclusive, 1)
            Else
                Dim bounds = AccountingDateNormalization.GetManilaQuarterBoundsUtc(request.Year, request.Period)
                Return (VatReturnPeriodType.Quarterly, bounds.StartUtc, bounds.EndUtcExclusive, 3)
            End If
        End Function
    End Class
End Namespace
