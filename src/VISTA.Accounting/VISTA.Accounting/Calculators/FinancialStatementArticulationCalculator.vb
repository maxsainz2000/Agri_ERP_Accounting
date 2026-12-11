Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Accounting.Domain
Imports VISTA.Shared.Finance

Namespace Calculators
    ''' <summary>
    ''' Pure double-entry financial statement articulation calculator (Trial Balance, Balance Sheet, Indirect Cash Flow, Ledger, Aging, Reconciliation).
    ''' </summary>
    Public NotInheritable Class FinancialStatementArticulationCalculator
        Private Sub New()
        End Sub

        Public Shared Function ComputeTrialBalance(
            mode As TrialBalanceMode,
            asOfManilaDate As Date,
            asOfUtcExclusive As DateTime,
            accounts As IReadOnlyList(Of ChartOfAccount),
            priorYearAllActivity As IReadOnlyList(Of GlAccountActivityRow),
            currentYearActivity As IReadOnlyList(Of GlAccountActivityRow)) As TrialBalanceReport

            If Not [Enum].IsDefined(GetType(TrialBalanceMode), mode) Then
                Throw New ArgumentOutOfRangeException(NameOf(mode), "Invalid TrialBalanceMode.")
            End If
            If accounts Is Nothing Then Throw New ArgumentNullException(NameOf(accounts))
            If priorYearAllActivity Is Nothing Then Throw New ArgumentNullException(NameOf(priorYearAllActivity))
            If currentYearActivity Is Nothing Then Throw New ArgumentNullException(NameOf(currentYearActivity))

            Dim normalizedAsOfUtc As DateTime = AccountingDateNormalization.EnsureUtc(asOfUtcExclusive)

            Dim priorByCode As New Dictionary(Of String, Decimal)(StringComparer.Ordinal)
            For Each row As GlAccountActivityRow In priorYearAllActivity
                Accumulate(priorByCode, row.AccountCode, row.TotalDebit - row.TotalCredit)
            Next

            Dim currFilteredByCode As New Dictionary(Of String, Decimal)(StringComparer.Ordinal)
            Dim currAllByCode As New Dictionary(Of String, Decimal)(StringComparer.Ordinal)
            For Each row As GlAccountActivityRow In currentYearActivity
                Dim net As Decimal = row.TotalDebit - row.TotalCredit
                Accumulate(currAllByCode, row.AccountCode, net)
                If IncludeInTrialBalanceMode(mode, row.EntryType) Then
                    Accumulate(currFilteredByCode, row.AccountCode, net)
                End If
            Next

            Dim rows As New List(Of TrialBalanceRow)()
            Dim priorNominalNetDrCr As Decimal = 0D
            Dim allNominalNetDrCr As Decimal = 0D

            For Each acct As ChartOfAccount In accounts.OrderBy(Function(a) a.AccountCode, StringComparer.Ordinal)
                Dim priorNet As Decimal = GetAmount(priorByCode, acct.AccountCode)
                Dim currFilteredNet As Decimal = GetAmount(currFilteredByCode, acct.AccountCode)
                Dim currAllNet As Decimal = GetAmount(currAllByCode, acct.AccountCode)
                Dim isNominal As Boolean = (acct.AccountType = GlAccountType.Revenue OrElse acct.AccountType = GlAccountType.Expense)

                Dim displayNetDrCr As Decimal
                If isNominal Then
                    priorNominalNetDrCr += priorNet
                    allNominalNetDrCr += (priorNet + currAllNet)
                    displayNetDrCr = If(mode = TrialBalanceMode.PostClosing, 0D, currFilteredNet)
                Else
                    displayNetDrCr = priorNet + currFilteredNet
                End If

                Dim rounded As Decimal = Math.Round(displayNetDrCr, 2, MidpointRounding.ToEven)
                If rounded <> 0D Then
                    rows.Add(CreateTrialBalanceRow(acct.AccountCode, acct.AccountName, acct.AccountType, acct.NormalBalance, rounded, False))
                End If
            Next

            Dim priorYearUnclosedIncome As Decimal = 0D
            Dim currentPeriodUnclosedIncome As Decimal = 0D
            Dim isYearClosed As Boolean = (Math.Round(allNominalNetDrCr, 2, MidpointRounding.ToEven) = 0D)

            If mode = TrialBalanceMode.PostClosing Then
                Dim roundedAllNominal As Decimal = Math.Round(allNominalNetDrCr, 2, MidpointRounding.ToEven)
                If roundedAllNominal <> 0D Then
                    currentPeriodUnclosedIncome = -roundedAllNominal
                    rows.Add(CreateTrialBalanceRow(
                        "3020-CY",
                        "Current Period Net Income (Unclosed)",
                        GlAccountType.Equity,
                        GlNormalBalance.Credit,
                        roundedAllNominal,
                        True))
                End If
            Else
                Dim roundedPriorNominal As Decimal = Math.Round(priorNominalNetDrCr, 2, MidpointRounding.ToEven)
                If roundedPriorNominal <> 0D Then
                    priorYearUnclosedIncome = -roundedPriorNominal
                    rows.Add(CreateTrialBalanceRow(
                        "3020-PY",
                        "Prior Year Unclosed Net Income",
                        GlAccountType.Equity,
                        GlNormalBalance.Credit,
                        roundedPriorNominal,
                        True))
                End If
            End If

            Dim totalDebit As Decimal = Math.Round(rows.Sum(Function(r) r.DebitBalance), 2, MidpointRounding.ToEven)
            Dim totalCredit As Decimal = Math.Round(rows.Sum(Function(r) r.CreditBalance), 2, MidpointRounding.ToEven)

            Return New TrialBalanceReport() With {
                .Mode = mode,
                .AsOfManilaDate = asOfManilaDate.Date,
                .AsOfUtcExclusive = normalizedAsOfUtc,
                .Rows = rows,
                .TotalDebit = totalDebit,
                .TotalCredit = totalCredit,
                .IsBalanced = (totalDebit = totalCredit),
                .IsYearClosed = isYearClosed,
                .PriorYearUnclosedNetIncome = priorYearUnclosedIncome,
                .CurrentPeriodUnclosedNetIncome = currentPeriodUnclosedIncome
            }
        End Function

        Public Shared Function ComputeBalanceSheet(
            asOfManilaDate As Date,
            asOfUtcExclusive As DateTime,
            accounts As IReadOnlyList(Of ChartOfAccount),
            cumulativeAllActivity As IReadOnlyList(Of GlAccountActivityRow)) As BalanceSheetReport

            If accounts Is Nothing Then Throw New ArgumentNullException(NameOf(accounts))
            If cumulativeAllActivity Is Nothing Then Throw New ArgumentNullException(NameOf(cumulativeAllActivity))

            Dim normalizedAsOfUtc As DateTime = AccountingDateNormalization.EnsureUtc(asOfUtcExclusive)
            Dim netByCode As New Dictionary(Of String, Decimal)(StringComparer.Ordinal)
            For Each row As GlAccountActivityRow In cumulativeAllActivity
                Accumulate(netByCode, row.AccountCode, row.TotalDebit - row.TotalCredit)
            Next

            Dim assets As New List(Of FinancialStatementLineDto)()
            Dim liabilities As New List(Of FinancialStatementLineDto)()
            Dim equity As New List(Of FinancialStatementLineDto)()
            Dim unclosedNetIncome As Decimal = 0D

            For Each acct As ChartOfAccount In accounts.OrderBy(Function(a) a.AccountCode, StringComparer.Ordinal)
                Dim netDrCr As Decimal = Math.Round(GetAmount(netByCode, acct.AccountCode), 2, MidpointRounding.ToEven)
                If netDrCr = 0D Then
                    Continue For
                End If

                Select Case acct.AccountType
                    Case GlAccountType.Asset
                        assets.Add(New FinancialStatementLineDto() With {
                            .AccountCode = acct.AccountCode,
                            .AccountName = acct.AccountName,
                            .Amount = netDrCr
                        })
                    Case GlAccountType.Liability
                        liabilities.Add(New FinancialStatementLineDto() With {
                            .AccountCode = acct.AccountCode,
                            .AccountName = acct.AccountName,
                            .Amount = -netDrCr
                        })
                    Case GlAccountType.Equity
                        equity.Add(New FinancialStatementLineDto() With {
                            .AccountCode = acct.AccountCode,
                            .AccountName = acct.AccountName,
                            .Amount = -netDrCr
                        })
                    Case Else
                        unclosedNetIncome += (-netDrCr)
                End Select
            Next

            unclosedNetIncome = Math.Round(unclosedNetIncome, 2, MidpointRounding.ToEven)
            If unclosedNetIncome <> 0D Then
                equity.Add(New FinancialStatementLineDto() With {
                    .AccountCode = "3020-CY",
                    .AccountName = "Current Period Net Income (Unclosed)",
                    .Amount = unclosedNetIncome,
                    .IsSynthetic = True
                })
            End If

            Dim totalAssets As Decimal = Math.Round(assets.Sum(Function(x) x.Amount), 2, MidpointRounding.ToEven)
            Dim totalLiabilities As Decimal = Math.Round(liabilities.Sum(Function(x) x.Amount), 2, MidpointRounding.ToEven)
            Dim totalEquity As Decimal = Math.Round(equity.Sum(Function(x) x.Amount), 2, MidpointRounding.ToEven)

            Return New BalanceSheetReport() With {
                .AsOfManilaDate = asOfManilaDate.Date,
                .AsOfUtcExclusive = normalizedAsOfUtc,
                .Assets = assets,
                .Liabilities = liabilities,
                .Equity = equity,
                .TotalAssets = totalAssets,
                .TotalLiabilities = totalLiabilities,
                .TotalEquity = totalEquity,
                .UnclosedNetIncome = unclosedNetIncome,
                .IsBalanced = (totalAssets = totalLiabilities + totalEquity)
            }
        End Function

        Public Shared Function ComputeIndirectCashFlow(
            periodLabel As String,
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            accounts As IReadOnlyList(Of ChartOfAccount),
            beginningCash As Decimal,
            expectedEndingCash As Decimal,
            periodActivity As IReadOnlyList(Of GlAccountActivityRow)) As CashFlowReport

            If accounts Is Nothing Then Throw New ArgumentNullException(NameOf(accounts))
            If periodActivity Is Nothing Then Throw New ArgumentNullException(NameOf(periodActivity))

            Dim normStart As DateTime = AccountingDateNormalization.EnsureUtc(startUtc)
            Dim normEnd As DateTime = AccountingDateNormalization.EnsureUtc(endUtcExclusive)

            Dim cashEffectByCode As New Dictionary(Of String, Decimal)(StringComparer.Ordinal)
            For Each row As GlAccountActivityRow In periodActivity
                If row.EntryType = JournalEntryType.Operational OrElse row.EntryType = JournalEntryType.Adjusting Then
                    Accumulate(cashEffectByCode, row.AccountCode, row.TotalCredit - row.TotalDebit)
                End If
            Next

            Dim netIncome As Decimal = 0D
            Dim nonCash As New List(Of CashFlowLineDto)()
            Dim workingCapital As New List(Of CashFlowLineDto)()
            Dim investing As New List(Of CashFlowLineDto)()
            Dim financing As New List(Of CashFlowLineDto)()

            For Each acct As ChartOfAccount In accounts.OrderBy(Function(a) a.AccountCode, StringComparer.Ordinal)
                Dim effect As Decimal = Math.Round(GetAmount(cashEffectByCode, acct.AccountCode), 2, MidpointRounding.ToEven)
                If effect = 0D Then
                    Continue For
                End If

                If acct.AccountType = GlAccountType.Revenue OrElse acct.AccountType = GlAccountType.Expense Then
                    netIncome += effect
                Else
                    Select Case acct.CashFlowCategory
                        Case GlCashFlowCategory.Cash
                            ' Target cash accounts (1010, 1020, 1030) are reconciled, not listed as adjustments.
                        Case GlCashFlowCategory.NonCashAdjustment
                            nonCash.Add(New CashFlowLineDto() With {
                                .AccountCode = acct.AccountCode,
                                .Label = $"Add back: {acct.AccountName}",
                                .Amount = effect
                            })
                        Case GlCashFlowCategory.OperatingWC
                            workingCapital.Add(New CashFlowLineDto() With {
                                .AccountCode = acct.AccountCode,
                                .Label = $"Change in {acct.AccountName}",
                                .Amount = effect
                            })
                        Case GlCashFlowCategory.Investing
                            investing.Add(New CashFlowLineDto() With {
                                .AccountCode = acct.AccountCode,
                                .Label = acct.AccountName,
                                .Amount = effect
                            })
                        Case GlCashFlowCategory.Financing
                            financing.Add(New CashFlowLineDto() With {
                                .AccountCode = acct.AccountCode,
                                .Label = acct.AccountName,
                                .Amount = effect
                            })
                        Case Else
                            Dim target As List(Of CashFlowLineDto) = If(acct.AccountType = GlAccountType.Asset, investing, financing)
                            target.Add(New CashFlowLineDto() With {
                                .AccountCode = acct.AccountCode,
                                .Label = acct.AccountName,
                                .Amount = effect
                            })
                    End Select
                End If
            Next

            netIncome = Math.Round(netIncome, 2, MidpointRounding.ToEven)
            Dim netOperating As Decimal = Math.Round(
                netIncome + nonCash.Sum(Function(x) x.Amount) + workingCapital.Sum(Function(x) x.Amount),
                2,
                MidpointRounding.ToEven)
            Dim netInvesting As Decimal = Math.Round(investing.Sum(Function(x) x.Amount), 2, MidpointRounding.ToEven)
            Dim netFinancing As Decimal = Math.Round(financing.Sum(Function(x) x.Amount), 2, MidpointRounding.ToEven)
            Dim netChange As Decimal = Math.Round(netOperating + netInvesting + netFinancing, 2, MidpointRounding.ToEven)

            Dim normBeginningCash As Decimal = Math.Round(beginningCash, 2, MidpointRounding.ToEven)
            Dim endingCash As Decimal = Math.Round(normBeginningCash + netChange, 2, MidpointRounding.ToEven)
            Dim normExpectedEnding As Decimal = Math.Round(expectedEndingCash, 2, MidpointRounding.ToEven)

            Return New CashFlowReport() With {
                .PeriodLabel = If(periodLabel, String.Empty),
                .StartUtc = normStart,
                .EndUtcExclusive = normEnd,
                .NetIncome = netIncome,
                .NonCashAdjustments = nonCash,
                .WorkingCapitalChanges = workingCapital,
                .NetOperatingCashFlow = netOperating,
                .InvestingActivities = investing,
                .NetInvestingCashFlow = netInvesting,
                .FinancingActivities = financing,
                .NetFinancingCashFlow = netFinancing,
                .NetChangeInCash = netChange,
                .BeginningCash = normBeginningCash,
                .EndingCash = endingCash,
                .ExpectedEndingCash = normExpectedEnding,
                .IsReconciled = (endingCash = normExpectedEnding)
            }
        End Function

        Public Shared Function ComputeAccountLedger(
            account As ChartOfAccount,
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            openingBalance As Decimal,
            rawRows As IReadOnlyList(Of GlAccountLedgerRawRow)) As AccountLedgerReportDto

            If account Is Nothing Then Throw New ArgumentNullException(NameOf(account))
            If rawRows Is Nothing Then Throw New ArgumentNullException(NameOf(rawRows))

            Dim normStart As DateTime = AccountingDateNormalization.EnsureUtc(startUtc)
            Dim normEnd As DateTime = AccountingDateNormalization.EnsureUtc(endUtcExclusive)
            Dim running As Decimal = Math.Round(openingBalance, 2, MidpointRounding.ToEven)
            Dim totalDr As Decimal = 0D
            Dim totalCr As Decimal = 0D
            Dim rows As New List(Of AccountLedgerRowDto)(rawRows.Count)

            For Each r As GlAccountLedgerRawRow In rawRows
                Dim dr As Decimal = Math.Round(r.Debit, 2, MidpointRounding.ToEven)
                Dim cr As Decimal = Math.Round(r.Credit, 2, MidpointRounding.ToEven)
                Dim delta As Decimal = If(account.NormalBalance = GlNormalBalance.Debit, dr - cr, cr - dr)
                running = Math.Round(running + delta, 2, MidpointRounding.ToEven)
                totalDr += dr
                totalCr += cr

                rows.Add(New AccountLedgerRowDto() With {
                    .JournalEntryId = r.JournalEntryId,
                    .JournalNumber = r.JournalNumber,
                    .EntryType = r.EntryType,
                    .EntryDateUtc = r.EntryDateUtc,
                    .SourceApp = r.SourceApp,
                    .SourceReference = r.SourceReference,
                    .Description = r.Description,
                    .LineMemo = r.LineMemo,
                    .Debit = dr,
                    .Credit = cr,
                    .RunningBalance = running
                })
            Next

            Return New AccountLedgerReportDto() With {
                .AccountCode = account.AccountCode,
                .AccountName = account.AccountName,
                .AccountType = account.AccountType,
                .NormalBalance = account.NormalBalance,
                .StartUtc = normStart,
                .EndUtcExclusive = normEnd,
                .OpeningBalance = Math.Round(openingBalance, 2, MidpointRounding.ToEven),
                .ClosingBalance = running,
                .TotalDebit = Math.Round(totalDr, 2, MidpointRounding.ToEven),
                .TotalCredit = Math.Round(totalCr, 2, MidpointRounding.ToEven),
                .Rows = rows
            }
        End Function

        Public Shared Function ComputeAgingSchedule(
            asOfManilaDate As Date,
            arCandidates As IReadOnlyList(Of RawArAgingCandidate),
            apCandidates As IReadOnlyList(Of RawApAgingCandidate)) As CombinedAgingReport

            If arCandidates Is Nothing Then Throw New ArgumentNullException(NameOf(arCandidates))
            If apCandidates Is Nothing Then Throw New ArgumentNullException(NameOf(apCandidates))

            Dim effectiveDate As Date = asOfManilaDate.Date
            Dim arRows As New List(Of CombinedAgingRow)(arCandidates.Count)
            Dim arB0 As Decimal = 0D, arB31 As Decimal = 0D, arB61 As Decimal = 0D, arB90 As Decimal = 0D

            For Each c As RawArAgingCandidate In arCandidates
                Dim bal As Decimal = Math.Round(c.CurrentBalance, 2, MidpointRounding.ToEven)
                Dim anchorManila As Date = If(c.AnchorDateUtc.HasValue, AccountingDateNormalization.ToManilaDate(c.AnchorDateUtc.Value), effectiveDate)
                Dim row = BuildAgingRow(
                    AgingPartyType.AccountsReceivable,
                    c.CreditAccountId,
                    c.CustomerName,
                    If(c.Phone, String.Empty),
                    c.AnchorDateUtc,
                    Nothing,
                    effectiveDate,
                    anchorManila,
                    bal)
                arRows.Add(row)
                arB0 += row.Bucket0To30
                arB31 += row.Bucket31To60
                arB61 += row.Bucket61To90
                arB90 += row.Bucket90Plus
            Next

            Dim apRows As New List(Of CombinedAgingRow)(apCandidates.Count)
            Dim apB0 As Decimal = 0D, apB31 As Decimal = 0D, apB61 As Decimal = 0D, apB90 As Decimal = 0D

            For Each ap As RawApAgingCandidate In apCandidates
                Dim bal As Decimal = Math.Round(ap.BalanceAsOfDate, 2, MidpointRounding.ToEven)
                Dim anchorManila As Date = AccountingDateNormalization.ToManilaDate(ap.InvoiceDateUtc)
                Dim row = BuildAgingRow(
                    AgingPartyType.AccountsPayable,
                    ap.AccountsPayableId,
                    ap.VendorName,
                    ap.ReferenceNumber,
                    ap.InvoiceDateUtc,
                    ap.DueDateUtc,
                    effectiveDate,
                    anchorManila,
                    bal)
                apRows.Add(row)
                apB0 += row.Bucket0To30
                apB31 += row.Bucket31To60
                apB61 += row.Bucket61To90
                apB90 += row.Bucket90Plus
            Next

            Return New CombinedAgingReport() With {
                .AsOfManilaDate = effectiveDate,
                .ArRows = arRows,
                .ApRows = apRows,
                .ArBucket0To30 = Math.Round(arB0, 2, MidpointRounding.ToEven),
                .ArBucket31To60 = Math.Round(arB31, 2, MidpointRounding.ToEven),
                .ArBucket61To90 = Math.Round(arB61, 2, MidpointRounding.ToEven),
                .ArBucket90Plus = Math.Round(arB90, 2, MidpointRounding.ToEven),
                .ArTotal = Math.Round(arB0 + arB31 + arB61 + arB90, 2, MidpointRounding.ToEven),
                .ApBucket0To30 = Math.Round(apB0, 2, MidpointRounding.ToEven),
                .ApBucket31To60 = Math.Round(apB31, 2, MidpointRounding.ToEven),
                .ApBucket61To90 = Math.Round(apB61, 2, MidpointRounding.ToEven),
                .ApBucket90Plus = Math.Round(apB90, 2, MidpointRounding.ToEven),
                .ApTotal = Math.Round(apB0 + apB31 + apB61 + apB90, 2, MidpointRounding.ToEven)
            }
        End Function

        Public Shared Function BuildSubLedgerReconciliation(
            periodLabel As String,
            asOfUtcExclusive As DateTime,
            raw As SubLedgerReconciliationRawData) As SubLedgerReconciliationSummary

            If raw Is Nothing Then Throw New ArgumentNullException(NameOf(raw))
            Dim normAsOf As DateTime = AccountingDateNormalization.EnsureUtc(asOfUtcExclusive)

            Dim items As SubLedgerReconciliationItemDto() = {
                BuildReconItem("Accounts Receivable", "GL 1120 vs Utang Balances", raw.GlArBalance, raw.SubLedgerArBalance),
                BuildReconItem("Accounts Payable", "GL 2010 vs Unpaid AP", raw.GlApBalance, raw.SubLedgerApBalance),
                BuildReconItem("Inventory Valuation", "GL 1200 vs Stock Batch GL Cost", raw.GlInventoryBalance, raw.SubLedgerInventoryBalance),
                BuildReconItem("Unfiled Net VAT", "GL (2110 - 1150) vs Unfiled BIR VAT", raw.GlUnfiledNetVat, raw.SubLedgerUnfiledNetVat),
                BuildReconItem("Operational Revenue", "GL 4010/4020 vs Acc_RevenueRecords", raw.GlOperationalRevenue, raw.SubLedgerRevenue),
                BuildReconItem("Operational Expenses", "GL 5020/6xxx vs Acc_ExpenseRecords", raw.GlOperationalExpenses, raw.SubLedgerExpenses)
            }

            Return New SubLedgerReconciliationSummary() With {
                .PeriodLabel = If(periodLabel, String.Empty),
                .AsOfUtcExclusive = normAsOf,
                .Items = items,
                .IsReconciled = items.All(Function(i) i.IsReconciled)
            }
        End Function

        Private Shared Sub Accumulate(map As Dictionary(Of String, Decimal), code As String, delta As Decimal)
            Dim prev As Decimal = 0D
            map.TryGetValue(code, prev)
            map(code) = prev + delta
        End Sub

        Private Shared Function GetAmount(map As Dictionary(Of String, Decimal), code As String) As Decimal
            Dim val As Decimal = 0D
            map.TryGetValue(code, val)
            Return val
        End Function

        Private Shared Function IncludeInTrialBalanceMode(mode As TrialBalanceMode, entryType As JournalEntryType) As Boolean
            Select Case mode
                Case TrialBalanceMode.Unadjusted
                    Return entryType = JournalEntryType.Opening OrElse entryType = JournalEntryType.Operational
                Case TrialBalanceMode.Adjusted
                    Return entryType = JournalEntryType.Opening OrElse entryType = JournalEntryType.Operational OrElse entryType = JournalEntryType.Adjusting
                Case Else
                    Return True
            End Select
        End Function

        Private Shared Function CreateTrialBalanceRow(
            code As String,
            name As String,
            accountType As GlAccountType,
            normalBalance As GlNormalBalance,
            netDrCr As Decimal,
            isSynthetic As Boolean) As TrialBalanceRow

            Return New TrialBalanceRow() With {
                .AccountCode = code,
                .AccountName = name,
                .AccountType = accountType,
                .NormalBalance = normalBalance,
                .DebitBalance = If(netDrCr > 0D, netDrCr, 0D),
                .CreditBalance = If(netDrCr < 0D, -netDrCr, 0D),
                .IsSynthetic = isSynthetic
            }
        End Function

        Private Shared Function BuildAgingRow(
            partyType As AgingPartyType,
            partyId As Integer,
            partyName As String,
            referenceNumber As String,
            anchorDateUtc As DateTime?,
            dueDateUtc As DateTime?,
            effectiveDate As Date,
            anchorManila As Date,
            balance As Decimal) As CombinedAgingRow

            Dim ageDays As Integer = Math.Max(0, (effectiveDate - anchorManila).Days)
            Dim bucket As String
            Dim b0 As Decimal = 0D, b31 As Decimal = 0D, b61 As Decimal = 0D, b90 As Decimal = 0D

            If ageDays <= 30 Then
                bucket = "0-30"
                b0 = balance
            ElseIf ageDays <= 60 Then
                bucket = "31-60"
                b31 = balance
            ElseIf ageDays <= 90 Then
                bucket = "61-90"
                b61 = balance
            Else
                bucket = "90+"
                b90 = balance
            End If

            Return New CombinedAgingRow() With {
                .PartyType = partyType,
                .PartyId = partyId,
                .PartyName = partyName,
                .ReferenceNumber = referenceNumber,
                .AnchorDateUtc = anchorDateUtc,
                .DueDateUtc = dueDateUtc,
                .AgeDays = ageDays,
                .AgingBucket = bucket,
                .Bucket0To30 = b0,
                .Bucket31To60 = b31,
                .Bucket61To90 = b61,
                .Bucket90Plus = b90,
                .Balance = balance
            }
        End Function

        Private Shared Function BuildReconItem(checkName As String, glLabel As String, glBal As Decimal, subBal As Decimal) As SubLedgerReconciliationItemDto
            Dim normGl As Decimal = Math.Round(glBal, 2, MidpointRounding.ToEven)
            Dim normSub As Decimal = Math.Round(subBal, 2, MidpointRounding.ToEven)
            Dim variance As Decimal = Math.Round(normGl - normSub, 2, MidpointRounding.ToEven)
            Return New SubLedgerReconciliationItemDto() With {
                .CheckName = checkName,
                .GlAccountLabel = glLabel,
                .GlBalance = normGl,
                .SubLedgerBalance = normSub,
                .Variance = variance,
                .IsReconciled = (variance = 0D)
            }
        End Function
    End Class
End Namespace
