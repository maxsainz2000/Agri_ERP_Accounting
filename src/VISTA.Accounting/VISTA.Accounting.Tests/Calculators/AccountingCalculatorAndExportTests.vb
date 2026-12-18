Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Text
Imports VISTA.Accounting.Calculators
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Exporting
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Exporting
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports Xunit

Namespace Calculators
    <Collection("SessionContext")>
    Public Class AccountingCalculatorAndExportTests
        Implements IDisposable

        Public Sub New()
            SessionContext.ClearSession()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
        End Sub

        <Fact>
        Public Sub IncomeStatementCalculator_ComputesHubCuj1BaselineAndZeroRevenue()
            Dim startUtc As DateTime = AccountingDateNormalization.GetManilaMonthBoundsUtc(2026, 11).StartUtc
            Dim endUtc As DateTime = AccountingDateNormalization.GetManilaMonthBoundsUtc(2026, 11).EndUtcExclusive

            Dim rev As New RevenueAggregateSnapshot() With {
                .GrossSales = 2500.00D,
                .SalesDiscounts = 100.00D,
                .ReturnAndVoidReversals = 1776.80D,
                .TotalOutputVat = 0.00D,
                .TotalCOGS = 500.00D
            }
            Dim exp As New ExpenseAggregateSnapshot() With {
                .ShrinkageExpenses = 600.00D,
                .OperatingExpenses = 200.00D
            }
            Dim rows As IReadOnlyList(Of ProductMarginAggregateRow) = New ProductMarginAggregateRow() {
                New ProductMarginAggregateRow() With {.ProductId = 1, .ProductName = "FERT-001", .NetUnitsSold = 0, .NetSalesExVat = 0.00D, .TotalCOGS = 0.00D},
                New ProductMarginAggregateRow() With {.ProductId = 11, .ProductName = "SEED-001", .NetUnitsSold = 1, .NetSalesExVat = 623.20D, .TotalCOGS = 500.00D}
            }

            Dim stmt As IncomeStatementDto = IncomeStatementCalculator.ComputeStatement("2026-11 (PHT)", startUtc, endUtc, rev, exp, rows)

            Assert.Equal(623.20D, stmt.NetSalesExVat)
            Assert.Equal(123.20D, stmt.GrossMargin)
            Assert.Equal(19.7689D, stmt.GrossMarginPercent)
            Assert.Equal("19.77", stmt.GrossMarginPercent.ToString("N2"))
            Assert.Equal(800.00D, stmt.TotalExpenses)
            Assert.Equal(-676.80D, stmt.NetIncome)
            Assert.Equal("SEED-001", stmt.ProductMargins(0).ProductName)
            Assert.Equal(19.7689D, stmt.ProductMargins(0).MarginPercent)
            Assert.Equal(0D, stmt.ProductMargins(1).MarginPercent)
            Assert.Contains("net loss", stmt.PlainLanguageSummary, StringComparison.OrdinalIgnoreCase)

            ' Positive net income + zero revenue branch
            Dim zeroStmt = IncomeStatementCalculator.ComputeStatement(
                "Zero", startUtc, endUtc,
                New RevenueAggregateSnapshot(), New ExpenseAggregateSnapshot(), Array.Empty(Of ProductMarginAggregateRow)())
            Assert.Equal(0D, zeroStmt.GrossMarginPercent)
            Assert.Equal(0D, zeroStmt.NetIncome)

            Assert.Throws(Of ArgumentNullException)(Function() IncomeStatementCalculator.ComputeStatement("X", startUtc, endUtc, Nothing, exp, rows))
            Assert.Throws(Of ArgumentNullException)(Function() IncomeStatementCalculator.ComputeStatement("X", startUtc, endUtc, rev, Nothing, rows))
            Assert.Throws(Of ArgumentNullException)(Function() IncomeStatementCalculator.ComputeStatement("X", startUtc, endUtc, rev, exp, Nothing))
        End Sub

        <Fact>
        Public Sub BirTaxCalculator_Handles2550M_2550Q_2551Q_AndRejectsInvalidInputs()
            Dim vatCfg As New VatConfigurationSnapshot() With {
                .Id = 1,
                .IsVatRegistered = True,
                .VatRate = 0.12D,
                .NonVatPercentageTaxRate = 0.03D,
                .BusinessName = "Villon Farm Supply",
                .BusinessTIN = "123-456-789-000"
            }

            Dim sales As IReadOnlyList(Of VatSourceSaleLine) = New VatSourceSaleLine() {
                New VatSourceSaleLine() With {.SourceRowId = 1, .TransactionDate = New DateTime(2026, 10, 15, 2, 0, 0, DateTimeKind.Utc), .Treatment = VatTreatment.Vatable, .VatableAmount = 1000D, .OutputVat = 120D, .NetAmount = 1120D},
                New VatSourceSaleLine() With {.SourceRowId = 2, .TransactionDate = New DateTime(2026, 11, 15, 2, 0, 0, DateTimeKind.Utc), .Treatment = VatTreatment.Exempt, .VatExemptAmount = 500D, .NetAmount = 500D},
                New VatSourceSaleLine() With {.SourceRowId = 3, .TransactionDate = New DateTime(2026, 12, 15, 2, 0, 0, DateTimeKind.Utc), .Treatment = VatTreatment.ZeroRated, .ZeroRatedAmount = 200D, .NetAmount = 200D}
            }
            Dim purchases As IReadOnlyList(Of VatSourcePurchaseLine) = New VatSourcePurchaseLine() {
                New VatSourcePurchaseLine() With {.SourceRowId = 10, .TransactionDate = New DateTime(2026, 11, 2, 2, 0, 0, DateTimeKind.Utc), .VatClassification = VatTreatment.Vatable, .QuantityReceived = 10, .UnitCost = 100D, .VatableSales = 1000D, .VatAmount = 120D},
                New VatSourcePurchaseLine() With {.SourceRowId = 11, .TransactionDate = New DateTime(2026, 11, 3, 2, 0, 0, DateTimeKind.Utc), .VatClassification = VatTreatment.Exempt, .QuantityReceived = 5, .UnitCost = 80D, .VatableSales = 0D, .VatAmount = 0D},
                New VatSourcePurchaseLine() With {.SourceRowId = 12, .TransactionDate = New DateTime(2026, 11, 4, 2, 0, 0, DateTimeKind.Utc), .VatClassification = VatTreatment.ZeroRated, .QuantityReceived = 2, .UnitCost = 50D, .VatableSales = 0D, .VatAmount = 0D}
            }

            Dim qtr As VatReturn = BirTaxCalculator.ComputeVatReturn(BirFormType.Form2550Q, True, vatCfg, sales, purchases)
            Assert.Equal(1000D, qtr.TotalVatableSales)
            Assert.Equal(500D, qtr.TotalVatExemptSales)
            Assert.Equal(200D, qtr.TotalZeroRatedSales)
            Assert.Equal(120D, qtr.TotalOutputVat)
            Assert.Equal(1000D, qtr.TotalVatablePurchases)
            Assert.Equal(120D, qtr.TotalInputVat)
            Assert.Equal(0D, qtr.VatPayable)
            Assert.Equal(3, qtr.MonthlySubtotals.Count)
            Assert.Equal(1000D, qtr.MonthlySubtotals(0).VatableSales)
            Assert.Equal(500D, qtr.MonthlySubtotals(1).VatExemptSales)
            Assert.Equal(200D, qtr.MonthlySubtotals(2).ZeroRatedSales)

            Dim m2550 = BirTaxCalculator.ComputeVatReturn(BirFormType.Form2550M, True, vatCfg, sales, purchases)
            Assert.Empty(m2550.MonthlySubtotals)
            Assert.Equal(0D, m2550.VatPayable)

            Dim m2550Pos = BirTaxCalculator.ComputeVatReturn(BirFormType.Form2550M, True, vatCfg, sales, Array.Empty(Of VatSourcePurchaseLine)())
            Assert.Equal(120D, m2550Pos.VatPayable)

            Dim m2550Neg = BirTaxCalculator.ComputeVatReturn(BirFormType.Form2550M, True, vatCfg, Array.Empty(Of VatSourceSaleLine)(), purchases)
            Assert.Equal(-120D, m2550Neg.VatPayable)

            ' RTV negative purchase line preserves SourceTable = "Pur_VendorReturnLines" and nets Input VAT
            Dim rtvPurchases As IReadOnlyList(Of VatSourcePurchaseLine) = New VatSourcePurchaseLine() {
                New VatSourcePurchaseLine() With {.SourceTable = "Pur_GoodsReceiptLines", .SourceRowId = 10, .TransactionDate = New DateTime(2026, 11, 2, 2, 0, 0, DateTimeKind.Utc), .VatClassification = VatTreatment.Vatable, .QuantityReceived = 10, .UnitCost = 100D, .VatableSales = 1000D, .VatAmount = 120D},
                New VatSourcePurchaseLine() With {.SourceTable = "Pur_VendorReturnLines", .SourceRowId = 20, .TransactionDate = New DateTime(2026, 11, 5, 2, 0, 0, DateTimeKind.Utc), .VatClassification = VatTreatment.Vatable, .QuantityReceived = -3, .UnitCost = 112D, .VatableSales = -300D, .VatAmount = -36D}
            }
            Dim m2550WithRtv = BirTaxCalculator.ComputeVatReturn(BirFormType.Form2550M, True, vatCfg, sales, rtvPurchases)
            Assert.Equal(700D, m2550WithRtv.TotalVatablePurchases)
            Assert.Equal(84D, m2550WithRtv.TotalInputVat)
            Assert.Equal(36D, m2550WithRtv.VatPayable)
            Assert.Contains(m2550WithRtv.Lines, Function(ln) ln.SourceTable = "Pur_VendorReturnLines" AndAlso ln.SourceRowId = 20L AndAlso ln.InputVat = -36D)

            ' 2551Q non-VAT (positive & negative signed VatPayable + VatTreatment.Exempt line projection)
            Dim nonVatSales As IReadOnlyList(Of VatSourceSaleLine) = New VatSourceSaleLine() {
                New VatSourceSaleLine() With {.SourceRowId = 5, .TransactionDate = New DateTime(2026, 7, 10, 4, 0, 0, DateTimeKind.Utc), .Treatment = VatTreatment.Exempt, .VatExemptAmount = 10000D, .NetAmount = 10000D}
            }
            Dim pct As VatReturn = BirTaxCalculator.ComputeVatReturn(BirFormType.Form2551Q, False, vatCfg, nonVatSales, purchases)
            Assert.Equal(0D, pct.TotalVatableSales)
            Assert.Equal(10000D, pct.TotalVatExemptSales)
            Assert.Equal(0D, pct.TotalVatablePurchases)
            Assert.Equal(0D, pct.TotalInputVat)
            Assert.Equal(300.00D, pct.VatPayable)
            Assert.Single(pct.Lines)
            Assert.Equal(VatTreatment.Exempt, pct.Lines(0).Treatment)
            Assert.Equal(3, pct.MonthlySubtotals.Count)

            Dim negNonVatSales As IReadOnlyList(Of VatSourceSaleLine) = New VatSourceSaleLine() {
                New VatSourceSaleLine() With {.SourceRowId = 6, .TransactionDate = New DateTime(2026, 8, 10, 4, 0, 0, DateTimeKind.Utc), .Treatment = VatTreatment.Exempt, .VatExemptAmount = -5000D, .NetAmount = -5000D}
            }
            Dim negPct As VatReturn = BirTaxCalculator.ComputeVatReturn(BirFormType.Form2551Q, False, vatCfg, negNonVatSales, purchases)
            Assert.Equal(-150.00D, negPct.VatPayable)

            ' Guard & invalid regime branches
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() BirTaxCalculator.ComputeVatReturn(CType(99, BirFormType), True, vatCfg, sales, purchases))
            Assert.Throws(Of ArgumentNullException)(Function() BirTaxCalculator.ComputeVatReturn(BirFormType.Form2550M, True, Nothing, sales, purchases))
            Assert.Throws(Of ArgumentNullException)(Function() BirTaxCalculator.ComputeVatReturn(BirFormType.Form2550M, True, vatCfg, Nothing, purchases))
            Assert.Throws(Of ArgumentNullException)(Function() BirTaxCalculator.ComputeVatReturn(BirFormType.Form2550M, True, vatCfg, sales, Nothing))
            Assert.Throws(Of InvalidOperationException)(Function() BirTaxCalculator.ComputeVatReturn(BirFormType.Form2550M, False, vatCfg, sales, purchases))
            Assert.Throws(Of InvalidOperationException)(Function() BirTaxCalculator.ComputeVatReturn(BirFormType.Form2551Q, True, vatCfg, nonVatSales, purchases))
            Assert.Throws(Of InvalidOperationException)(Function() BirTaxCalculator.ComputeVatReturn(BirFormType.Form2551Q, False, vatCfg, sales, purchases))
        End Sub

        <Fact>
        Public Sub CanonicalReceiptPayloadBuilder_AndDateNormalization_ProduceExactHashesAndBounds()
            Dim issueUtc As New DateTime(2026, 11, 2, 1, 2, 3, 456, DateTimeKind.Utc)
            Dim lines1 As IReadOnlyList(Of ReceiptChainLineRow) = New ReceiptChainLineRow() {
                New ReceiptChainLineRow() With {.ProductId = 11, .Quantity = 1, .UnitPrice = 656D, .LineTotal = 656D},
                New ReceiptChainLineRow() With {.ProductId = 1, .Quantity = 2, .UnitPrice = 1344D, .LineTotal = 2688D}
            }
            Dim lines2 As IReadOnlyList(Of ReceiptChainLineRow) = New ReceiptChainLineRow() {lines1(1), lines1(0)}

            Dim p1 As String = CanonicalReceiptPayloadBuilder.BuildCanonicalPayload("OR-2026-0001", issueUtc, 42, "  123-456  ", 3344D, 288D, lines1)
            Dim p2 As String = CanonicalReceiptPayloadBuilder.BuildCanonicalPayload("OR-2026-0001", issueUtc, 42, Nothing, 3344D, 288D, lines2)

            Assert.Contains("""Qty"":2", p1)
            Assert.Contains("""BusinessTIN"":""123-456""", p1)
            Assert.Contains("""BusinessTIN"":""""", p2)
            Assert.Equal(64, CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(p1, New String("0"c, 64)).Length)
            Assert.Equal(
                CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(p1.Replace("123-456", ""), "abc"),
                CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(p2, "abc"))

            ' Cross-app golden SHA-256 vector (shared with VISTA.PointOfSale)
            Dim goldenIssueUtc As DateTime = New DateTime(2026, 11, 29, 8, 30, 15, DateTimeKind.Utc).AddTicks(1234560)
            Dim goldenLines As IReadOnlyList(Of ReceiptChainLineRow) = New ReceiptChainLineRow() {
                New ReceiptChainLineRow() With {.ProductId = 11, .Quantity = 1, .UnitPrice = 656D, .LineTotal = 623.2D},
                New ReceiptChainLineRow() With {.ProductId = 1, .Quantity = 1, .UnitPrice = 1344D, .LineTotal = 1276.8D}
            }
            Dim goldenPayload As String = CanonicalReceiptPayloadBuilder.BuildCanonicalPayload("OR-2026-0001", goldenIssueUtc, 42, " 123-456-789-000 ", 1900D, 136.8D, goldenLines)
            Const expectedGoldenPayload As String = "{""ReceiptNumber"":""OR-2026-0001"",""IssueDate"":""2026-11-29T08:30:15.123456Z"",""TransactionId"":42,""BusinessTIN"":""123-456-789-000"",""TotalAmount"":""1900.0000"",""VatAmount"":""136.8000"",""Items"":[{""ProductId"":1,""Qty"":1,""UnitPrice"":""1344.0000"",""LineTotal"":""1276.8000""},{""ProductId"":11,""Qty"":1,""UnitPrice"":""656.0000"",""LineTotal"":""623.2000""}]}"
            Assert.Equal(expectedGoldenPayload, goldenPayload)
            Assert.Equal(
                "232eb73881754d131844566824aec53a25c8edd895d01f0894414a518410a148",
                CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(goldenPayload, New String("0"c, 64)))

            Assert.Throws(Of ArgumentNullException)(Function() CanonicalReceiptPayloadBuilder.BuildCanonicalPayload("OR", issueUtc, 1, "", 0D, 0D, Nothing))
            Assert.Throws(Of ArgumentNullException)(Function() CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(Nothing, "a"))
            Assert.Throws(Of ArgumentNullException)(Function() CanonicalReceiptPayloadBuilder.ComputeIntegrityHash("a", Nothing))

            ' Date normalization
            Assert.Throws(Of ArgumentException)(Function() AccountingDateNormalization.EnsureUtc(New DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified)))
            Assert.Equal(DateTimeKind.Utc, AccountingDateNormalization.SpecifyUtc(New DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local)).Kind)
            Assert.Equal(DateTimeKind.Utc, AccountingDateNormalization.SpecifyUtc(New DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified)).Kind)

            Dim wk = AccountingDateNormalization.GetManilaWeekBoundsUtc(New Date(2026, 11, 4)) ' Wednesday -> Mon 2026-11-02 to Mon 2026-11-09
            Assert.Equal(New DateTime(2026, 11, 1, 16, 0, 0, DateTimeKind.Utc), wk.StartUtc)
            Assert.Equal(New DateTime(2026, 11, 8, 16, 0, 0, DateTimeKind.Utc), wk.EndUtcExclusive)

            Assert.Throws(Of ArgumentOutOfRangeException)(Function() AccountingDateNormalization.GetManilaMonthBoundsUtc(1999, 1))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() AccountingDateNormalization.GetManilaMonthBoundsUtc(2026, 13))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() AccountingDateNormalization.GetManilaQuarterBoundsUtc(2026, 5))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() AccountingDateNormalization.GetManilaYearBoundsUtc(2101))
            Assert.Equal(2, AccountingDateNormalization.GetManilaMonthNumberInQuarter(New DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc)))
            Assert.Equal(New DateTime(2026, 10, 2, 16, 0, 0, DateTimeKind.Utc), AccountingDateNormalization.GetManila30DaysAgoStartUtc(New DateTime(2026, 11, 1, 16, 0, 0, DateTimeKind.Utc)))
        End Sub

        <Fact>
        Public Sub WhatThisMeansCalculator_GeneratesSummariesAndAllEarlyWarningAlerts()
            Dim snap As New OperationalSnapshot() With {
                .AsOfUtc = DateTime.UtcNow,
                .UnpaidApBalance = 15000D,
                .OverdueApCount = 2,
                .ApproachingApDueCount = 1,
                .OpenPoCount = 3,
                .TotalInventoryValuation = 50000D,
                .ActiveSkuCount = 20,
                .LowStockAlertCount = 4,
                .TodayGrossSales = 1000D,
                .MonthGrossSales = 5000D,
                .PriorMonthGrossSales = 10000D,
                .MonthCreditSales = 2000D,
                .TotalArBalance = 4000D,
                .OverdueArCount = 1,
                .CurrentPeriodIsClosed = True,
                .LatestVatReturnSummary = "No BIR returns generated yet"
            }
            Dim stmt As New IncomeStatementDto() With {
                .PeriodLabel = "2026-11 (PHT)",
                .NetSalesExVat = 4000D,
                .GrossMargin = -200D,
                .GrossMarginPercent = -5D,
                .ShrinkageExpenses = 500D,
                .OperatingExpenses = 300D,
                .TotalExpenses = 800D,
                .NetIncome = -1000D
            }

            Dim ownerText = WhatThisMeansCalculator.ComputeOwnerDashboardSummary(snap, stmt)
            Assert.Contains("net loss", ownerText, StringComparison.OrdinalIgnoreCase)

            Dim overview = WhatThisMeansCalculator.ComputeFinancialOverviewSummaryAndAlerts(snap, stmt, "2026-11 (PHT)", "2550M", 250D)
            Assert.True(overview.Alerts.Count >= 8)
            Assert.Contains("2550M", overview.Summary)

            ' Healthy / positive / zero-alert branches
            Dim healthySnap As New OperationalSnapshot() With {
                .AsOfUtc = New DateTime(2026, 11, 10, 4, 0, 0, DateTimeKind.Utc),
                .UnpaidApBalance = 0D,
                .OverdueApCount = 0,
                .ApproachingApDueCount = 1,
                .TotalInventoryValuation = 50000D,
                .ActiveSkuCount = 20,
                .LowStockAlertCount = 0,
                .MonthGrossSales = 10000D,
                .PriorMonthGrossSales = 10000D,
                .MonthCreditSales = 1000D,
                .TotalArBalance = 500D,
                .OverdueArCount = 0,
                .CurrentPeriodIsClosed = False,
                .LatestVatReturnSummary = "Form 2550M (2026-11, Rev #0): Filed — ₱0.00"
            }
            Dim healthyStmt As New IncomeStatementDto() With {
                .PeriodLabel = "2026-11 (PHT)",
                .NetSalesExVat = 8928.57D,
                .GrossMargin = 2000D,
                .GrossMarginPercent = 22.40D,
                .NetIncome = 1500D
            }
            Dim healthyOwner = WhatThisMeansCalculator.ComputeOwnerDashboardSummary(healthySnap, healthyStmt)
            Assert.Contains("net profit", healthyOwner, StringComparison.OrdinalIgnoreCase)
            Assert.Contains("due <=7d", healthyOwner, StringComparison.OrdinalIgnoreCase)
            Assert.Contains("0 overdue", healthyOwner, StringComparison.OrdinalIgnoreCase)

            healthySnap.ApproachingApDueCount = 0
            Dim healthyOverview = WhatThisMeansCalculator.ComputeFinancialOverviewSummaryAndAlerts(healthySnap, healthyStmt, "2026-11 (PHT)", "2550M", 0D)
            Assert.Empty(healthyOverview.Alerts)
            Assert.Contains("No warnings.", healthyOverview.Summary)

            ' Generated / Draft BIR summary branches
            healthySnap.LatestVatReturnSummary = "Form 2550M (2026-11, Rev #0): Generated — ₱0.00"
            Assert.Single(WhatThisMeansCalculator.ComputeFinancialOverviewSummaryAndAlerts(healthySnap, healthyStmt, "2026-11 (PHT)", "2550M", 0D).Alerts)
            healthySnap.LatestVatReturnSummary = "Form 2550M (2026-11, Rev #0): Draft — ₱0.00"
            Assert.Single(WhatThisMeansCalculator.ComputeFinancialOverviewSummaryAndAlerts(healthySnap, healthyStmt, "2026-11 (PHT)", "2550M", 0D).Alerts)

            Dim healthySummary = WhatThisMeansCalculator.ComputeIncomeStatementSummary(healthyStmt)
            Assert.Contains("2026-11 (PHT)", healthySummary)
            Assert.Contains("₱8,928.57", healthySummary)
            Assert.Contains("₱2,000.00 gross margin (22.40%)", healthySummary)
            Assert.Contains("net income is ₱1,500.00", healthySummary)

            Dim lossSummary = WhatThisMeansCalculator.ComputeIncomeStatementSummary(stmt)
            Assert.Contains("net loss is -₱", lossSummary)

            ' Null LatestVatReturnSummary safety + BIR calendar deadline windows (2550M day 15-20, 2550Q/2551Q day 18-25 in Jan/Apr/Jul/Oct)
            Dim nullVatSnap As New OperationalSnapshot() With {
                .AsOfUtc = New DateTime(2026, 11, 18, 2, 0, 0, DateTimeKind.Utc),
                .LatestVatReturnSummary = Nothing,
                .OverdueArCount = 1,
                .OverdueApCount = 1,
                .ApproachingApDueCount = 2,
                .LowStockAlertCount = 1,
                .PriorMonthGrossSales = 10000D,
                .MonthGrossSales = 5000D,
                .MonthCreditSales = 2000D,
                .CurrentPeriodIsClosed = True
            }
            Dim deadlineOverview = WhatThisMeansCalculator.ComputeFinancialOverviewSummaryAndAlerts(nullVatSnap, stmt, "2026-11 (PHT)", "2550M", 0D)
            Assert.Equal(9, deadlineOverview.Alerts.Count)
            Assert.Contains(deadlineOverview.Alerts, Function(a) a.Category = "OverdueAr")
            Assert.Contains(deadlineOverview.Alerts, Function(a) a.Category = "OverdueAp")
            Assert.Contains(deadlineOverview.Alerts, Function(a) a.Category = "ApproachingApDue")
            Assert.Contains(deadlineOverview.Alerts, Function(a) a.Category = "SalesDecline")
            Assert.Contains(deadlineOverview.Alerts, Function(a) a.Category = "HighUtangShare")
            Assert.Contains(deadlineOverview.Alerts, Function(a) a.Category = "LowStock")
            Assert.Contains(deadlineOverview.Alerts, Function(a) a.Category = "NegativeMargin")
            Assert.Contains(deadlineOverview.Alerts, Function(a) a.Category = "ClosedPeriod")
            Assert.Contains(deadlineOverview.Alerts, Function(a) a.Category = "UnfiledTaxReturn" AndAlso a.Message.Contains("2026-11-20"))
            Assert.Contains("margin", deadlineOverview.Summary)
            Assert.Contains("Utang 40.0%", deadlineOverview.Summary)

            Dim ownerNegativeSummary = WhatThisMeansCalculator.ComputeOwnerDashboardSummary(nullVatSnap, stmt)
            Assert.Contains("gross margin", ownerNegativeSummary)
            Assert.Contains("2 due <=7d", ownerNegativeSummary)
            Assert.Contains("low-stock", ownerNegativeSummary)

            Dim qtrDeadlineSnap As New OperationalSnapshot() With {
                .AsOfUtc = New DateTime(2026, 10, 22, 2, 0, 0, DateTimeKind.Utc),
                .LatestVatReturnSummary = "Form 2551Q (2026-Q3, Rev #0): Filed — ₱300.00"
            }
            Dim qtrOverview = WhatThisMeansCalculator.ComputeFinancialOverviewSummaryAndAlerts(qtrDeadlineSnap, healthyStmt, "2026-10 (PHT)", "2551Q", 0D)
            Assert.Contains(qtrOverview.Alerts, Function(a) a.Category = "UnfiledTaxReturn" AndAlso a.Message.Contains("2026-10-25"))

            ' Null argument guards
            Assert.Throws(Of ArgumentNullException)(Function() WhatThisMeansCalculator.ComputeOwnerDashboardSummary(Nothing, stmt))
            Assert.Throws(Of ArgumentNullException)(Function() WhatThisMeansCalculator.ComputeOwnerDashboardSummary(snap, Nothing))
            Assert.Throws(Of ArgumentNullException)(Function() WhatThisMeansCalculator.ComputeFinancialOverviewSummaryAndAlerts(Nothing, stmt, "P", "2550M", 0D))
            Assert.Throws(Of ArgumentNullException)(Function() WhatThisMeansCalculator.ComputeFinancialOverviewSummaryAndAlerts(snap, Nothing, "P", "2550M", 0D))
            Assert.Throws(Of ArgumentNullException)(Function() WhatThisMeansCalculator.ComputeIncomeStatementSummary(Nothing))
            Assert.Throws(Of ArgumentNullException)(Function() WhatThisMeansCalculator.ComputeSalesSummary(Nothing))

            Dim salesDto As New AccountingSalesSummaryDto() With {
                .PeriodLabel = "2026-11 (PHT)",
                .TransactionCount = 5,
                .AverageTicket = 1000D,
                .NetSalesInclVat = 5000D,
                .NetSalesExVat = 4464.29D,
                .PaymentBreakdown = New PaymentBreakdownRowDto() {
                    New PaymentBreakdownRowDto() With {.PaymentMethod = PaymentMethod.Cash, .PaymentMethodName = "Cash", .TotalAmount = 5000D, .PercentageShare = 100D}
                }
            }
            Assert.Contains("Cash led collections", WhatThisMeansCalculator.ComputeSalesSummary(salesDto))
            salesDto.PaymentBreakdown = Array.Empty(Of PaymentBreakdownRowDto)()
            Assert.Contains("5 non-voided checkout(s)", WhatThisMeansCalculator.ComputeSalesSummary(salesDto))
            Assert.Contains("No completed POS sales", WhatThisMeansCalculator.ComputeSalesSummary(New AccountingSalesSummaryDto() With {.PeriodLabel = "Empty"}))
        End Sub

        <Fact>
        Public Sub Exporters_WriteUtf8BomCsvWithFormulaNeutralization_AndValidPdfWithPngPages()
            Dim seller As New VatConfigurationSnapshot() With {
                .BusinessName = "=SUM(A1)",
                .BusinessAddress = "Bukidnon",
                .BusinessTIN = "123-456-789-000"
            }
            Dim stmt As New IncomeStatementDto() With {
                .PeriodLabel = "2026-11 (PHT)",
                .GrossSales = 2500D,
                .NetSalesExVat = 623.20D,
                .TotalCOGS = 500D,
                .GrossMargin = 123.20D,
                .GrossMarginPercent = 19.7689D,
                .TotalExpenses = 800D,
                .NetIncome = -676.80D,
                .ProductMargins = Enumerable.Range(1, 505).Select(
                    Function(idx) New ProductMarginDto() With {
                        .ProductName = If(idx = 1, "+FormulaProd", If(idx = 2, "@At, ""Quote""" & vbLf & "Line2", $"Prod {idx}")),
                        .NetUnitsSold = 1,
                        .NetSalesExVat = 623.20D,
                        .TotalCOGS = 500D,
                        .GrossProfit = 123.20D,
                        .MarginPercent = 19.7689D
                    }).ToArray()
            }
            Dim manyExpenses As New List(Of ExpenseRecord)()
            For i As Integer = 1 To 505
                Dim desc As String = If(i = 2, vbTab & "TabInjection", If(i = 3, vbCr & "CrInjection", $"-Item ₱{i}"))
                manyExpenses.Add(New ExpenseRecord() With {.RecordDate = DateTime.UtcNow, .Category = "Operating", .SourceApp = "VISTA.Accounting", .Description = desc, .Amount = 10D, .CreatedBy = "accountant"})
            Next

            Dim csvStmt As Byte() = CsvReportExporter.ExportIncomeStatementCsv(stmt, manyExpenses, seller)
            Assert.Equal(&HEF, csvStmt(0))
            Assert.Equal(&HBB, csvStmt(1))
            Assert.Equal(&HBF, csvStmt(2))
            Dim csvText As String = Encoding.UTF8.GetString(csvStmt, 3, csvStmt.Length - 3)
            Assert.Contains("'=SUM(A1)", csvText)
            Assert.Contains("'+FormulaProd", csvText)
            Assert.Contains("'@At, """"Quote""""", csvText)
            Assert.Contains("'" & vbTab & "TabInjection", csvText)
            Assert.Contains("'" & vbCr & "CrInjection", csvText)
            Assert.Contains("'-Item ₱1", csvText)
            Assert.Contains(",-676.80", csvText)
            Assert.DoesNotContain("'-676.80", csvText)
            Assert.Contains("₱", csvText)

            ' Truncation when ProductMargins > 500 even if expenses <= 500
            Dim fewExpenses As IReadOnlyList(Of ExpenseRecord) = manyExpenses.Take(2).ToArray()
            Dim pdfMarginsTrunc As ReportPdfResult = QuestPdfReportExporter.GenerateIncomeStatementPdf(stmt, fewExpenses, seller)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfMarginsTrunc.PdfBytes, 0, 5))

            Dim pdfStmt As ReportPdfResult = QuestPdfReportExporter.GenerateIncomeStatementPdf(stmt, manyExpenses, seller)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfStmt.PdfBytes, 0, 5))
            Assert.NotEmpty(pdfStmt.PageImages)
            Assert.Equal(&H89, pdfStmt.PageImages(0)(0))
            Assert.Equal(&H50, pdfStmt.PageImages(0)(1))
            Assert.Equal(&H4E, pdfStmt.PageImages(0)(2))
            Assert.Equal(&H47, pdfStmt.PageImages(0)(3))

            ' VAT Return (2550Q + 2551Q) & RELIEF & Tamper Audit (with auditResult = Nothing)
            Dim vatRet As New VatReturn() With {
                .Year = 2026, .Period = 4, .PeriodType = VatReturnPeriodType.Quarterly, .FormType = BirFormType.Form2550Q,
                .TotalLineCount = 600,
                .VatPayable = -1063.20D,
                .MonthlySubtotals = New VatReturnMonthSubtotal() {
                    New VatReturnMonthSubtotal() With {.MonthNumber = 1, .VatableSales = 100D, .OutputVat = 12D},
                    New VatReturnMonthSubtotal() With {.MonthNumber = 2, .VatableSales = 200D, .OutputVat = 24D},
                    New VatReturnMonthSubtotal() With {.MonthNumber = 3, .VatableSales = 300D, .OutputVat = 36D}
                },
                .Lines = New VatReturnLine() {
                    New VatReturnLine() With {.SourceModule = "POS", .SourceTable = "Acc_RevenueRecords", .SourceRowId = 1, .TransactionDate = DateTime.UtcNow, .VatableAmount = 100D, .OutputVat = 12D, .Treatment = VatTreatment.Vatable}
                }
            }
            Dim csvVat As String = Encoding.UTF8.GetString(CsvReportExporter.ExportVatReturnCsv(vatRet, seller))
            Assert.Contains("Month 1", csvVat)
            Assert.Contains("Month 3", csvVat)
            Assert.Contains(",-1063.20", csvVat)
            Assert.DoesNotContain("'-1063.20", csvVat)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(QuestPdfReportExporter.GenerateVatReturnPdf(vatRet, seller).PdfBytes, 0, 5))

            Dim pctRet As New VatReturn() With {
                .Year = 2026, .Period = 3, .PeriodType = VatReturnPeriodType.Quarterly, .FormType = BirFormType.Form2551Q,
                .TotalVatExemptSales = 10000D,
                .VatPayable = 300D,
                .TotalLineCount = 1,
                .MonthlySubtotals = New VatReturnMonthSubtotal() {
                    New VatReturnMonthSubtotal() With {.MonthNumber = 1, .VatExemptSales = 4000D},
                    New VatReturnMonthSubtotal() With {.MonthNumber = 2, .VatExemptSales = 6000D},
                    New VatReturnMonthSubtotal() With {.MonthNumber = 3, .VatExemptSales = 0D}
                },
                .Lines = New VatReturnLine() {
                    New VatReturnLine() With {.SourceModule = "POS", .SourceTable = "Acc_RevenueRecords", .SourceRowId = 10, .TransactionDate = DateTime.UtcNow, .VatExemptAmount = 10000D, .Treatment = VatTreatment.Exempt}
                }
            }
            Dim csv2551Q As String = Encoding.UTF8.GetString(CsvReportExporter.ExportVatReturnCsv(pctRet, seller))
            Assert.Contains("Month #,VAT-Exempt Sales", csv2551Q)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(QuestPdfReportExporter.GenerateVatReturnPdf(pctRet, seller).PdfBytes, 0, 5))

            Dim relief As New VatReliefSummaryDto() With {
                .ReliefType = VatReliefType.SalesSls,
                .PeriodLabel = "2026-11 (PHT)",
                .BusinessName = "Villon Farm Supply",
                .TotalLineCount = 1,
                .TotalVatableAmount = 1000D,
                .TotalVatExemptAmount = 623.20D,
                .TotalVatAmount = 120D,
                .Lines = New VatReliefRowDto() {New VatReliefRowDto() With {.TransactionDateManila = New Date(2026, 11, 2), .ReferenceNumber = "OR-1", .PartyName = "Walk-in", .Treatment = VatTreatment.Vatable, .VatableAmount = 1000D, .VatAmount = 120D}},
                .MonthlyTrend = New VatReliefTrendRowDto() {New VatReliefTrendRowDto() With {.Year = 2026, .Month = 11, .PeriodLabel = "2026-11", .TotalVatableAmount = 1000D, .TotalVatAmount = 120D, .RecordCount = 1}}
            }
            Assert.NotEmpty(CsvReportExporter.ExportVatReliefCsv(relief))
            Dim reliefPdf = QuestPdfReportExporter.GenerateVatReliefPdf(relief)
            Assert.Equal("RELIEF_SalesSls_2026-11.pdf", reliefPdf.SuggestedFileName)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(reliefPdf.PdfBytes, 0, 5))

            Dim incidents As IReadOnlyList(Of TamperAuditLogEntry) = New TamperAuditLogEntry() {
                New TamperAuditLogEntry() With {.DetectedAt = DateTime.UtcNow, .ReceiptId = 1, .ReceiptNumber = "OR-1", .TamperKind = "HashMismatch", .DetectedByService = "Svc", .SourceApp = "VISTA.Accounting", .OperatingUser = "accountant", .MachineName = "PC"}
            }
            Dim csvTamper As String = Encoding.UTF8.GetString(CsvReportExporter.ExportTamperAuditCsv(Nothing, incidents, seller))
            Assert.Contains("No chain scan executed in current session", csvTamper)
            Dim tamperPdf = QuestPdfReportExporter.GenerateTamperAuditPdf(Nothing, incidents, seller)
            Assert.Equal("TamperAudit_All_Logged_Incidents.pdf", tamperPdf.SuggestedFileName)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(tamperPdf.PdfBytes, 0, 5))
        End Sub

        <Fact>
        Public Sub AccountingRoleGuard_EnforcesAllowedRolesAndOwnerDashboardGate()
            Assert.False(AccountingRoleGuard.IsPermittedAccountingSession())
            Assert.Throws(Of UnauthorizedAccessException)(Sub() AccountingRoleGuard.AssertCanRead())

            SessionContext.InitializeSession(6, "cashier", UserRole.Cashier, PermissionCodes.AllCodes)
            Assert.Throws(Of UnauthorizedAccessException)(Sub() AccountingRoleGuard.AssertCanRead())
            Assert.False(AccountingRoleGuard.IsPermittedAccountingSession())
            Assert.False(SessionContext.IsAuthenticated)

            SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
            Assert.True(AccountingRoleGuard.IsPermittedAccountingSession())
            AccountingRoleGuard.AssertCanRead()
            Assert.Throws(Of UnauthorizedAccessException)(Sub() AccountingRoleGuard.AssertCanReadOwnerDashboard())

            SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.ACC_VIEW, PermissionCodes.ACC_OWNER_DASHBOARD})
            Assert.True(AccountingRoleGuard.IsPermittedAccountingSession())
            AccountingRoleGuard.AssertCanReadOwnerDashboard()
        End Sub

        <Fact>
        Public Sub IncomeStatementCalculator_ComputeGlStatement_HandlesAllBucketsAndClosingExclusion()
            Dim startUtc As DateTime = AccountingDateNormalization.GetManilaMonthBoundsUtc(2026, 11).StartUtc
            Dim endUtc As DateTime = AccountingDateNormalization.GetManilaMonthBoundsUtc(2026, 11).EndUtcExclusive

            Dim accounts As IReadOnlyList(Of ChartOfAccount) = BuildSampleCoA()
            Dim activity As IReadOnlyList(Of GlAccountActivityRow) = New GlAccountActivityRow() {
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.SalesRevenue, .EntryType = JournalEntryType.Operational, .TotalCredit = 10000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.SalesReturns, .EntryType = JournalEntryType.Operational, .TotalDebit = 500D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.CostOfGoodsSold, .EntryType = JournalEntryType.Operational, .TotalDebit = 6000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.ShrinkageExpense, .EntryType = JournalEntryType.Operational, .TotalDebit = 300D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.AuditVariance, .EntryType = JournalEntryType.Operational, .TotalDebit = 100D, .TotalCredit = 50D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.OperatingExpenses, .EntryType = JournalEntryType.Operational, .TotalDebit = 1200D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.CashShortOver, .EntryType = JournalEntryType.Operational, .TotalDebit = 25D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.SalesRevenue, .EntryType = JournalEntryType.Closing, .TotalDebit = 9500D}
            }
            Dim subRev As New RevenueAggregateSnapshot() With {.GrossSales = 11200D, .SalesDiscounts = 0D, .ReturnAndVoidReversals = 560D, .TotalOutputVat = 1140D}
            Dim prodRows As IReadOnlyList(Of ProductMarginAggregateRow) = New ProductMarginAggregateRow() {
                New ProductMarginAggregateRow() With {.ProductId = 1, .ProductName = "FERT-001", .NetUnitsSold = 5, .NetSalesExVat = 9500D, .TotalCOGS = 6000D}
            }

            Dim stmt = IncomeStatementCalculator.ComputeGlStatement("2026-11 (PHT)", startUtc, endUtc, accounts, activity, subRev, prodRows)
            Assert.Equal(9500D, stmt.NetSalesExVat)
            Assert.Equal(6000D, stmt.TotalCOGS)
            Assert.Equal(3500D, stmt.GrossMargin)
            Assert.Equal(350D, stmt.ShrinkageExpenses)
            Assert.Equal(1225D, stmt.OperatingExpenses)
            Assert.Equal(1575D, stmt.TotalExpenses)
            Assert.Equal(1925D, stmt.NetIncome)
            Assert.Equal(2, stmt.RevenueLines.Count)
            Assert.Single(stmt.CogsLines)
            Assert.Equal(4, stmt.ExpenseLines.Count)

            ' Zero revenue branch
            Dim zeroStmt = IncomeStatementCalculator.ComputeGlStatement(
                "Empty", startUtc, endUtc, accounts, Array.Empty(Of GlAccountActivityRow)(), New RevenueAggregateSnapshot(), Array.Empty(Of ProductMarginAggregateRow)())
            Assert.Equal(0D, zeroStmt.GrossMarginPercent)
            Assert.Equal(0D, zeroStmt.NetIncome)

            Assert.Throws(Of ArgumentNullException)(Function() IncomeStatementCalculator.ComputeGlStatement("X", startUtc, endUtc, Nothing, activity, subRev, prodRows))
            Assert.Throws(Of ArgumentNullException)(Function() IncomeStatementCalculator.ComputeGlStatement("X", startUtc, endUtc, accounts, Nothing, subRev, prodRows))
            Assert.Throws(Of ArgumentNullException)(Function() IncomeStatementCalculator.ComputeGlStatement("X", startUtc, endUtc, accounts, activity, Nothing, prodRows))
            Assert.Throws(Of ArgumentNullException)(Function() IncomeStatementCalculator.ComputeGlStatement("X", startUtc, endUtc, accounts, activity, subRev, Nothing))
        End Sub

        <Fact>
        Public Sub FinancialStatementArticulationCalculator_ArticulatesAllStatements_AndHandlesEdgeBranches()
            Dim accounts As IReadOnlyList(Of ChartOfAccount) = BuildSampleCoA()
            Dim asOfManila As New Date(2026, 12, 31)
            Dim asOfUtc As DateTime = AccountingDateNormalization.GetManilaMonthBoundsUtc(2026, 12).EndUtcExclusive

            ' Prior year unclosed profit (2025): Dr Cash 1000 / Cr Sales 1000
            Dim priorProfit As IReadOnlyList(Of GlAccountActivityRow) = New GlAccountActivityRow() {
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.CashOnHand, .EntryType = JournalEntryType.Operational, .TotalDebit = 1000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.SalesRevenue, .EntryType = JournalEntryType.Operational, .TotalCredit = 1000D}
            }
            ' Current year (2026): Opening Capital 5000, Operational Sales 2000, Adjusting Depreciation 300
            Dim currActivity As IReadOnlyList(Of GlAccountActivityRow) = New GlAccountActivityRow() {
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.CashInBank, .EntryType = JournalEntryType.Opening, .TotalDebit = 5000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.OwnersCapital, .EntryType = JournalEntryType.Opening, .TotalCredit = 5000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.CashOnHand, .EntryType = JournalEntryType.Operational, .TotalDebit = 2000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.SalesRevenue, .EntryType = JournalEntryType.Operational, .TotalCredit = 2000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.OperatingExpenses, .EntryType = JournalEntryType.Adjusting, .TotalDebit = 300D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.AccumulatedDepreciation, .EntryType = JournalEntryType.Adjusting, .TotalCredit = 300D}
            }

            Dim unadj = FinancialStatementArticulationCalculator.ComputeTrialBalance(TrialBalanceMode.Unadjusted, asOfManila, asOfUtc, accounts, priorProfit, currActivity)
            Assert.True(unadj.IsBalanced)
            Assert.Equal(1000D, unadj.PriorYearUnclosedNetIncome)
            Assert.Contains(unadj.Rows, Function(r) r.AccountCode = "3020-PY" AndAlso r.CreditBalance = 1000D)

            Dim adj = FinancialStatementArticulationCalculator.ComputeTrialBalance(TrialBalanceMode.Adjusted, asOfManila, asOfUtc, accounts, priorProfit, currActivity)
            Assert.True(adj.IsBalanced)
            Assert.Contains(adj.Rows, Function(r) r.AccountCode = GlAccountCodes.OperatingExpenses AndAlso r.DebitBalance = 300D)

            Dim postUnclosed = FinancialStatementArticulationCalculator.ComputeTrialBalance(TrialBalanceMode.PostClosing, asOfManila, asOfUtc, accounts, priorProfit, currActivity)
            Assert.True(postUnclosed.IsBalanced)
            Assert.False(postUnclosed.IsYearClosed)
            Assert.Equal(2700D, postUnclosed.CurrentPeriodUnclosedNetIncome)

            ' Prior year unclosed LOSS branch (Dr Expense 400 / Cr Cash 400) + PostClosing closed branch
            Dim priorLoss As IReadOnlyList(Of GlAccountActivityRow) = New GlAccountActivityRow() {
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.OperatingExpenses, .EntryType = JournalEntryType.Operational, .TotalDebit = 400D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.CashOnHand, .EntryType = JournalEntryType.Operational, .TotalCredit = 400D}
            }
            Dim unadjLoss = FinancialStatementArticulationCalculator.ComputeTrialBalance(TrialBalanceMode.Unadjusted, asOfManila, asOfUtc, accounts, priorLoss, Array.Empty(Of GlAccountActivityRow)())
            Assert.True(unadjLoss.IsBalanced)
            Assert.Equal(-400D, unadjLoss.PriorYearUnclosedNetIncome)

            Dim postLoss = FinancialStatementArticulationCalculator.ComputeTrialBalance(TrialBalanceMode.PostClosing, asOfManila, asOfUtc, accounts, priorLoss, Array.Empty(Of GlAccountActivityRow)())
            Assert.True(postLoss.IsBalanced)
            Assert.Equal(-400D, postLoss.CurrentPeriodUnclosedNetIncome)

            Dim closedActivity As IReadOnlyList(Of GlAccountActivityRow) = New GlAccountActivityRow() {
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.CashOnHand, .EntryType = JournalEntryType.Opening, .TotalDebit = 1000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.OwnersCapital, .EntryType = JournalEntryType.Opening, .TotalCredit = 1000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.SalesRevenue, .EntryType = JournalEntryType.Operational, .TotalCredit = 500D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.CashOnHand, .EntryType = JournalEntryType.Operational, .TotalDebit = 500D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.SalesRevenue, .EntryType = JournalEntryType.Closing, .TotalDebit = 500D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.RetainedEarnings, .EntryType = JournalEntryType.Closing, .TotalCredit = 500D}
            }
            Dim postClosed = FinancialStatementArticulationCalculator.ComputeTrialBalance(TrialBalanceMode.PostClosing, asOfManila, asOfUtc, accounts, Array.Empty(Of GlAccountActivityRow)(), closedActivity)
            Assert.True(postClosed.IsBalanced)
            Assert.True(postClosed.IsYearClosed)

            ' Balance Sheet with contra-asset 1590, liability, equity, and unclosed net income
            Dim bsRows As New List(Of GlAccountActivityRow)(currActivity)
            bsRows.Add(New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.AccountsPayable, .EntryType = JournalEntryType.Operational, .TotalCredit = 800D})
            bsRows.Add(New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.Inventory, .EntryType = JournalEntryType.Operational, .TotalDebit = 800D})
            Dim bs = FinancialStatementArticulationCalculator.ComputeBalanceSheet(asOfManila, asOfUtc, accounts, bsRows)
            Assert.True(bs.IsBalanced)
            Assert.Equal(7500D, bs.TotalAssets)
            Assert.Equal(800D, bs.TotalLiabilities)
            Assert.Equal(6700D, bs.TotalEquity)
            Assert.Equal(1700D, bs.UnclosedNetIncome)

            ' Indirect Cash Flow across all categories + non-nominal Excluded branch
            Dim cfStart As DateTime = AccountingDateNormalization.GetManilaMonthBoundsUtc(2026, 12).StartUtc
            Dim cfActivity As IReadOnlyList(Of GlAccountActivityRow) = New GlAccountActivityRow() {
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.CashOnHand, .EntryType = JournalEntryType.Operational, .TotalDebit = 1500D, .TotalCredit = 1000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.SalesRevenue, .EntryType = JournalEntryType.Operational, .TotalCredit = 2000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.OperatingExpenses, .EntryType = JournalEntryType.Adjusting, .TotalDebit = 300D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.AccumulatedDepreciation, .EntryType = JournalEntryType.Adjusting, .TotalCredit = 300D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.AccountsReceivable, .EntryType = JournalEntryType.Operational, .TotalDebit = 500D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.StoreEquipment, .EntryType = JournalEntryType.Operational, .TotalDebit = 1000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.OwnersCapital, .EntryType = JournalEntryType.Operational, .TotalCredit = 2000D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.RetainedEarnings, .EntryType = JournalEntryType.Adjusting, .TotalDebit = 100D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.SalesRevenue, .EntryType = JournalEntryType.Closing, .TotalDebit = 2000D}
            }
            ' NetIncome=1700, NonCash=+300, WC=-500 -> OpCF=1500; Inv=-1000; Fin=+1900 -> NetChange=+2400 (Beg 500 -> End 2900)
            Dim cf = FinancialStatementArticulationCalculator.ComputeIndirectCashFlow("2026-12 (PHT)", cfStart, asOfUtc, accounts, 500D, 2900D, cfActivity)
            Assert.True(cf.IsReconciled)
            Assert.Equal(1500D, cf.NetOperatingCashFlow)
            Assert.Equal(-1000D, cf.NetInvestingCashFlow)
            Assert.Equal(1900D, cf.NetFinancingCashFlow)
            Assert.Equal(2900D, cf.EndingCash)

            ' Account Ledger (Debit-normal and Credit-normal)
            Dim cashAcct = accounts.First(Function(a) a.AccountCode = GlAccountCodes.CashOnHand)
            Dim apAcct = accounts.First(Function(a) a.AccountCode = GlAccountCodes.AccountsPayable)
            Dim ledgerRaw As IReadOnlyList(Of GlAccountLedgerRawRow) = New GlAccountLedgerRawRow() {
                New GlAccountLedgerRawRow() With {.JournalEntryId = 1, .JournalNumber = "JE-ACC-2026-0001", .EntryType = JournalEntryType.Operational, .EntryDateUtc = cfStart, .Debit = 500D},
                New GlAccountLedgerRawRow() With {.JournalEntryId = 2, .JournalNumber = "JE-ACC-2026-0002", .EntryType = JournalEntryType.Operational, .EntryDateUtc = cfStart.AddDays(1), .Credit = 150D}
            }
            Dim cashLedger = FinancialStatementArticulationCalculator.ComputeAccountLedger(cashAcct, cfStart, asOfUtc, 100D, ledgerRaw)
            Assert.Equal(450D, cashLedger.ClosingBalance)
            Dim apLedger = FinancialStatementArticulationCalculator.ComputeAccountLedger(apAcct, cfStart, asOfUtc, 1000D, ledgerRaw)
            Assert.Equal(650D, apLedger.ClosingBalance)

            ' Combined Aging across all 4 buckets (0-30, 31-60, 61-90, 90+)
            Dim refDate As New Date(2026, 12, 31)
            Dim arRaw As IReadOnlyList(Of RawArAgingCandidate) = New RawArAgingCandidate() {
                New RawArAgingCandidate() With {.CreditAccountId = 1, .CustomerName = "C1", .CurrentBalance = 100D, .AnchorDateUtc = New DateTime(2026, 12, 20, 4, 0, 0, DateTimeKind.Utc)},
                New RawArAgingCandidate() With {.CreditAccountId = 2, .CustomerName = "C2", .CurrentBalance = 200D, .AnchorDateUtc = New DateTime(2026, 11, 15, 4, 0, 0, DateTimeKind.Utc)},
                New RawArAgingCandidate() With {.CreditAccountId = 3, .CustomerName = "C3", .CurrentBalance = 300D, .AnchorDateUtc = New DateTime(2026, 10, 15, 4, 0, 0, DateTimeKind.Utc)},
                New RawArAgingCandidate() With {.CreditAccountId = 4, .CustomerName = "C4", .CurrentBalance = 400D, .AnchorDateUtc = New DateTime(2026, 9, 1, 4, 0, 0, DateTimeKind.Utc)},
                New RawArAgingCandidate() With {.CreditAccountId = 5, .CustomerName = "C5", .CurrentBalance = 50D, .AnchorDateUtc = Nothing}
            }
            Dim apRaw As IReadOnlyList(Of RawApAgingCandidate) = New RawApAgingCandidate() {
                New RawApAgingCandidate() With {.AccountsPayableId = 1, .VendorId = 1, .VendorName = "V1", .ReferenceNumber = "INV-1", .InvoiceDateUtc = New DateTime(2026, 12, 20, 4, 0, 0, DateTimeKind.Utc), .DueDateUtc = New DateTime(2027, 1, 19, 4, 0, 0, DateTimeKind.Utc), .BalanceAsOfDate = 1000D}
            }
            Dim aging = FinancialStatementArticulationCalculator.ComputeAgingSchedule(refDate, arRaw, apRaw)
            Assert.Equal(150D, aging.ArBucket0To30)
            Assert.Equal(200D, aging.ArBucket31To60)
            Assert.Equal(300D, aging.ArBucket61To90)
            Assert.Equal(400D, aging.ArBucket90Plus)
            Assert.Equal(1050D, aging.ArTotal)
            Assert.Equal(1000D, aging.ApTotal)

            ' Sub-Ledger Reconciliation (reconciled + drifted)
            Dim reconOk = FinancialStatementArticulationCalculator.BuildSubLedgerReconciliation("2026-12", asOfUtc, New SubLedgerReconciliationRawData() With {
                .GlArBalance = 100D, .SubLedgerArBalance = 100D,
                .GlApBalance = 200D, .SubLedgerApBalance = 200D,
                .GlInventoryBalance = 300D, .SubLedgerInventoryBalance = 300D,
                .GlUnfiledNetVat = 12D, .SubLedgerUnfiledNetVat = 12D,
                .GlOperationalRevenue = 500D, .SubLedgerRevenue = 500D,
                .GlOperationalExpenses = 50D, .SubLedgerExpenses = 50D
            })
            Assert.True(reconOk.IsReconciled)
            Dim reconDrift = FinancialStatementArticulationCalculator.BuildSubLedgerReconciliation("2026-12", asOfUtc, New SubLedgerReconciliationRawData() With {
                .GlInventoryBalance = 300D, .SubLedgerInventoryBalance = 299.99D
            })
            Assert.False(reconDrift.IsReconciled)

            ' Guard exceptions
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() FinancialStatementArticulationCalculator.ComputeTrialBalance(CType(99, TrialBalanceMode), asOfManila, asOfUtc, accounts, priorProfit, currActivity))
            Assert.Throws(Of ArgumentNullException)(Function() FinancialStatementArticulationCalculator.ComputeTrialBalance(TrialBalanceMode.Adjusted, asOfManila, asOfUtc, Nothing, priorProfit, currActivity))
            Assert.Throws(Of ArgumentNullException)(Function() FinancialStatementArticulationCalculator.ComputeTrialBalance(TrialBalanceMode.Adjusted, asOfManila, asOfUtc, accounts, Nothing, currActivity))
            Assert.Throws(Of ArgumentNullException)(Function() FinancialStatementArticulationCalculator.ComputeTrialBalance(TrialBalanceMode.Adjusted, asOfManila, asOfUtc, accounts, priorProfit, Nothing))
            Assert.Throws(Of ArgumentNullException)(Function() FinancialStatementArticulationCalculator.ComputeBalanceSheet(asOfManila, asOfUtc, Nothing, bsRows))
            Assert.Throws(Of ArgumentNullException)(Function() FinancialStatementArticulationCalculator.ComputeBalanceSheet(asOfManila, asOfUtc, accounts, Nothing))
            Assert.Throws(Of ArgumentNullException)(Function() FinancialStatementArticulationCalculator.ComputeIndirectCashFlow("X", cfStart, asOfUtc, Nothing, 0D, 0D, cfActivity))
            Assert.Throws(Of ArgumentNullException)(Function() FinancialStatementArticulationCalculator.ComputeIndirectCashFlow("X", cfStart, asOfUtc, accounts, 0D, 0D, Nothing))
            Assert.Throws(Of ArgumentNullException)(Function() FinancialStatementArticulationCalculator.ComputeAccountLedger(Nothing, cfStart, asOfUtc, 0D, ledgerRaw))
            Assert.Throws(Of ArgumentNullException)(Function() FinancialStatementArticulationCalculator.ComputeAccountLedger(cashAcct, cfStart, asOfUtc, 0D, Nothing))
            Assert.Throws(Of ArgumentNullException)(Function() FinancialStatementArticulationCalculator.ComputeAgingSchedule(refDate, Nothing, apRaw))
            Assert.Throws(Of ArgumentNullException)(Function() FinancialStatementArticulationCalculator.ComputeAgingSchedule(refDate, arRaw, Nothing))
            Assert.Throws(Of ArgumentNullException)(Function() FinancialStatementArticulationCalculator.BuildSubLedgerReconciliation("X", asOfUtc, Nothing))
        End Sub

        <Fact>
        Public Sub WhatThisMeansCalculator_MinValueAsOfUtc_HonorsManilaBusinessClockOverride()
            ' 2026-11-18 04:00:00 UTC == 2026-11-18 12:00:00 Manila (2 days before 2026-11-20 2550M deadline)
            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 11, 18, 4, 0, 0, DateTimeKind.Utc))
            Try
                Dim snapshot As New OperationalSnapshot() With {
                    .AsOfUtc = DateTime.MinValue,
                    .LatestVatReturnSummary = "No BIR returns generated yet"
                }
                Dim stmt As New IncomeStatementDto() With {
                    .NetSalesExVat = 1000D,
                    .TotalExpenses = 200D,
                    .NetIncome = 800D
                }
                Dim res = WhatThisMeansCalculator.ComputeFinancialOverviewSummaryAndAlerts(
                    snapshot, stmt, "2026-11 (PHT)", "BIR Form 2550M", 1000D)

                Dim vatAlert = res.Alerts.FirstOrDefault(Function(a) a.Category = "UnfiledTaxReturn")
                Assert.NotNull(vatAlert)
                Assert.Equal("Warning", vatAlert.Severity)
                Assert.Contains("2026-11-20", vatAlert.Message)
            Finally
                ManilaBusinessClock.ResetClock()
            End Try
        End Sub

        Private Shared Function BuildSampleCoA() As IReadOnlyList(Of ChartOfAccount)
            Return New ChartOfAccount() {
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.CashOnHand, .AccountName = "Cash on Hand", .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Cash, .IsSystem = True},
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.CashInBank, .AccountName = "Cash in Bank", .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Cash, .IsSystem = True},
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.AccountsReceivable, .AccountName = "Accounts Receivable", .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.OperatingWC, .IsSystem = True, .AllowManualEntry = False},
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.Inventory, .AccountName = "Inventory", .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.OperatingWC, .IsSystem = True, .AllowManualEntry = False},
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.StoreEquipment, .AccountName = "Store Equipment", .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Investing, .IsSystem = True},
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.AccumulatedDepreciation, .AccountName = "Accumulated Depreciation", .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Credit, .CashFlowCategory = GlCashFlowCategory.NonCashAdjustment, .IsSystem = True},
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.AccountsPayable, .AccountName = "Accounts Payable", .AccountType = GlAccountType.Liability, .NormalBalance = GlNormalBalance.Credit, .CashFlowCategory = GlCashFlowCategory.OperatingWC, .IsSystem = True, .AllowManualEntry = False},
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.OwnersCapital, .AccountName = "Owner's Capital", .AccountType = GlAccountType.Equity, .NormalBalance = GlNormalBalance.Credit, .CashFlowCategory = GlCashFlowCategory.Financing, .IsSystem = True},
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.RetainedEarnings, .AccountName = "Retained Earnings", .AccountType = GlAccountType.Equity, .NormalBalance = GlNormalBalance.Credit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True},
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.SalesRevenue, .AccountName = "Sales Revenue", .AccountType = GlAccountType.Revenue, .NormalBalance = GlNormalBalance.Credit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True},
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.SalesReturns, .AccountName = "Sales Returns & Allowances", .AccountType = GlAccountType.Revenue, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True},
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.CostOfGoodsSold, .AccountName = "Cost of Goods Sold", .AccountType = GlAccountType.Expense, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True},
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.ShrinkageExpense, .AccountName = "Inventory Shrinkage Expense", .AccountType = GlAccountType.Expense, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True},
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.AuditVariance, .AccountName = "Inventory Audit Variance", .AccountType = GlAccountType.Expense, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True},
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.OperatingExpenses, .AccountName = "Operating Expenses", .AccountType = GlAccountType.Expense, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True},
                New ChartOfAccount() With {.AccountCode = GlAccountCodes.CashShortOver, .AccountName = "Cash Short/Over", .AccountType = GlAccountType.Expense, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True}
            }
        End Function
    End Class
End Namespace
