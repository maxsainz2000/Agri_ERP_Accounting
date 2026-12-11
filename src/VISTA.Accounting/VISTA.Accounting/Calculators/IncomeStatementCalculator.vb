Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Accounting.Domain
Imports VISTA.Shared.Finance

Namespace Calculators
    ''' <summary>
    ''' Pure P&amp;L and per-product margin calculator using MidpointRounding.ToEven.
    ''' </summary>
    Public NotInheritable Class IncomeStatementCalculator
        Private Sub New()
        End Sub

        Public Shared Function ComputeStatement(
            periodLabel As String,
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            revenue As RevenueAggregateSnapshot,
            expenses As ExpenseAggregateSnapshot,
            productRows As IReadOnlyList(Of ProductMarginAggregateRow)) As IncomeStatementDto

            If revenue Is Nothing Then Throw New ArgumentNullException(NameOf(revenue))
            If expenses Is Nothing Then Throw New ArgumentNullException(NameOf(expenses))
            If productRows Is Nothing Then Throw New ArgumentNullException(NameOf(productRows))

            Dim netSalesExVat As Decimal = revenue.GrossSales - revenue.SalesDiscounts - revenue.ReturnAndVoidReversals - revenue.TotalOutputVat
            Dim grossMargin As Decimal = netSalesExVat - revenue.TotalCOGS
            Dim grossMarginPercent As Decimal = If(
                netSalesExVat = 0D,
                0D,
                Math.Round((grossMargin / netSalesExVat) * 100D, 4, MidpointRounding.ToEven))

            Dim totalExpenses As Decimal = expenses.ShrinkageExpenses + expenses.OperatingExpenses
            Dim netIncome As Decimal = grossMargin - totalExpenses

            Dim margins As IReadOnlyList(Of ProductMarginDto) = BuildOrderedProductMargins(productRows)

            Dim dto As New IncomeStatementDto() With {
                .PeriodLabel = If(periodLabel, String.Empty),
                .StartUtc = AccountingDateNormalization.EnsureUtc(startUtc),
                .EndUtcExclusive = AccountingDateNormalization.EnsureUtc(endUtcExclusive),
                .GrossSales = revenue.GrossSales,
                .SalesDiscounts = revenue.SalesDiscounts,
                .ReturnAndVoidReversals = revenue.ReturnAndVoidReversals,
                .TotalOutputVat = revenue.TotalOutputVat,
                .NetSalesExVat = netSalesExVat,
                .TotalCOGS = revenue.TotalCOGS,
                .GrossMargin = grossMargin,
                .GrossMarginPercent = grossMarginPercent,
                .ShrinkageExpenses = expenses.ShrinkageExpenses,
                .OperatingExpenses = expenses.OperatingExpenses,
                .TotalExpenses = totalExpenses,
                .NetIncome = netIncome,
                .ProductMargins = margins
            }

            dto.PlainLanguageSummary = WhatThisMeansCalculator.ComputeIncomeStatementSummary(dto)
            Return dto
        End Function

        Public Shared Function ComputeGlStatement(
            periodLabel As String,
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            accounts As IReadOnlyList(Of ChartOfAccount),
            glPeriodActivity As IReadOnlyList(Of GlAccountActivityRow),
            subLedgerRevenue As RevenueAggregateSnapshot,
            productRows As IReadOnlyList(Of ProductMarginAggregateRow)) As IncomeStatementDto

            If accounts Is Nothing Then Throw New ArgumentNullException(NameOf(accounts))
            If glPeriodActivity Is Nothing Then Throw New ArgumentNullException(NameOf(glPeriodActivity))
            If subLedgerRevenue Is Nothing Then Throw New ArgumentNullException(NameOf(subLedgerRevenue))
            If productRows Is Nothing Then Throw New ArgumentNullException(NameOf(productRows))

            Dim accountMap As New Dictionary(Of String, ChartOfAccount)(StringComparer.Ordinal)
            For Each acct As ChartOfAccount In accounts
                accountMap(acct.AccountCode) = acct
            Next

            Dim netByCode As New Dictionary(Of String, Decimal)(StringComparer.Ordinal)
            For Each row As GlAccountActivityRow In glPeriodActivity
                If row.EntryType = JournalEntryType.Closing Then
                    Continue For
                End If
                Dim prev As Decimal = 0D
                netByCode.TryGetValue(row.AccountCode, prev)
                netByCode(row.AccountCode) = prev + (row.TotalDebit - row.TotalCredit)
            Next

            Dim revenueLines As New List(Of FinancialStatementLineDto)()
            Dim cogsLines As New List(Of FinancialStatementLineDto)()
            Dim expenseLines As New List(Of FinancialStatementLineDto)()

            Dim netSalesExVat As Decimal = 0D
            Dim totalCogs As Decimal = 0D
            Dim shrinkageExpenses As Decimal = 0D
            Dim operatingExpenses As Decimal = 0D

            For Each acct As ChartOfAccount In accounts.OrderBy(Function(a) a.AccountCode, StringComparer.Ordinal)
                Dim netDrCr As Decimal = 0D
                If Not netByCode.TryGetValue(acct.AccountCode, netDrCr) OrElse netDrCr = 0D Then
                    Continue For
                End If

                If acct.AccountType = GlAccountType.Revenue Then
                    Dim revAmt As Decimal = Math.Round(-netDrCr, 2, MidpointRounding.ToEven)
                    netSalesExVat += revAmt
                    revenueLines.Add(New FinancialStatementLineDto() With {
                        .AccountCode = acct.AccountCode,
                        .AccountName = acct.AccountName,
                        .Amount = revAmt
                    })
                ElseIf acct.AccountType = GlAccountType.Expense Then
                    Dim expAmt As Decimal = Math.Round(netDrCr, 2, MidpointRounding.ToEven)
                    If String.Equals(acct.AccountCode, GlAccountCodes.CostOfGoodsSold, StringComparison.Ordinal) Then
                        totalCogs += expAmt
                        cogsLines.Add(New FinancialStatementLineDto() With {
                            .AccountCode = acct.AccountCode,
                            .AccountName = acct.AccountName,
                            .Amount = expAmt
                        })
                    Else
                        If String.Equals(acct.AccountCode, GlAccountCodes.ShrinkageExpense, StringComparison.Ordinal) OrElse
                           String.Equals(acct.AccountCode, GlAccountCodes.AuditVariance, StringComparison.Ordinal) Then
                            shrinkageExpenses += expAmt
                        Else
                            operatingExpenses += expAmt
                        End If
                        expenseLines.Add(New FinancialStatementLineDto() With {
                            .AccountCode = acct.AccountCode,
                            .AccountName = acct.AccountName,
                            .Amount = expAmt
                        })
                    End If
                End If
            Next

            netSalesExVat = Math.Round(netSalesExVat, 2, MidpointRounding.ToEven)
            totalCogs = Math.Round(totalCogs, 2, MidpointRounding.ToEven)
            shrinkageExpenses = Math.Round(shrinkageExpenses, 2, MidpointRounding.ToEven)
            operatingExpenses = Math.Round(operatingExpenses, 2, MidpointRounding.ToEven)

            Dim grossMargin As Decimal = netSalesExVat - totalCogs
            Dim grossMarginPercent As Decimal = If(
                netSalesExVat = 0D,
                0D,
                Math.Round((grossMargin / netSalesExVat) * 100D, 4, MidpointRounding.ToEven))
            Dim totalExpenses As Decimal = shrinkageExpenses + operatingExpenses
            Dim netIncome As Decimal = grossMargin - totalExpenses

            Dim dto As New IncomeStatementDto() With {
                .PeriodLabel = If(periodLabel, String.Empty),
                .StartUtc = AccountingDateNormalization.EnsureUtc(startUtc),
                .EndUtcExclusive = AccountingDateNormalization.EnsureUtc(endUtcExclusive),
                .GrossSales = subLedgerRevenue.GrossSales,
                .SalesDiscounts = subLedgerRevenue.SalesDiscounts,
                .ReturnAndVoidReversals = subLedgerRevenue.ReturnAndVoidReversals,
                .TotalOutputVat = subLedgerRevenue.TotalOutputVat,
                .NetSalesExVat = netSalesExVat,
                .TotalCOGS = totalCogs,
                .GrossMargin = grossMargin,
                .GrossMarginPercent = grossMarginPercent,
                .ShrinkageExpenses = shrinkageExpenses,
                .OperatingExpenses = operatingExpenses,
                .TotalExpenses = totalExpenses,
                .NetIncome = netIncome,
                .ProductMargins = BuildOrderedProductMargins(productRows),
                .RevenueLines = revenueLines,
                .CogsLines = cogsLines,
                .ExpenseLines = expenseLines
            }

            dto.PlainLanguageSummary = WhatThisMeansCalculator.ComputeIncomeStatementSummary(dto)
            Return dto
        End Function

        Private Shared Function BuildOrderedProductMargins(productRows As IReadOnlyList(Of ProductMarginAggregateRow)) As IReadOnlyList(Of ProductMarginDto)
            Dim margins As New List(Of ProductMarginDto)(productRows.Count)
            For Each row As ProductMarginAggregateRow In productRows
                Dim profit As Decimal = row.NetSalesExVat - row.TotalCOGS
                Dim marginPct As Decimal = If(
                    row.NetSalesExVat = 0D,
                    0D,
                    Math.Round((profit / row.NetSalesExVat) * 100D, 4, MidpointRounding.ToEven))
                margins.Add(New ProductMarginDto() With {
                    .ProductId = row.ProductId,
                    .ProductName = row.ProductName,
                    .NetUnitsSold = row.NetUnitsSold,
                    .NetSalesExVat = row.NetSalesExVat,
                    .TotalCOGS = row.TotalCOGS,
                    .GrossProfit = profit,
                    .MarginPercent = marginPct
                })
            Next

            Return margins _
                .OrderByDescending(Function(m) m.NetSalesExVat) _
                .ThenBy(Function(m) m.ProductName, StringComparer.OrdinalIgnoreCase) _
                .ToArray()
        End Function
    End Class
End Namespace
