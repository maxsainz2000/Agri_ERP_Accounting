#If DEBUG Then
Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Exporting
Imports VISTA.Accounting.Repositories
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Exporting
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Namespace Preview
    Friend Module PreviewHarness
        Public Function TryGetBatchManifestPath(args As String()) As String
            If args Is Nothing OrElse args.Length = 0 Then Return String.Empty
            For Each arg As String In args
                If arg.StartsWith("--preview-batch=", StringComparison.OrdinalIgnoreCase) Then
                    Return arg.Substring("--preview-batch=".Length).Trim(""""c)
                End If
            Next
            Return String.Empty
        End Function

        Public Function RunBatch(manifestPath As String) As Integer
            Return VistaLayoutAuditor.RunBatch(manifestPath, AddressOf CreatePreviewForm, AddressOf AwaitPreviewInitialLoad)
        End Function

        Private NotInheritable Class PreviewAccountingTx
            Implements IAccountingTransaction

            Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
                Return ValueTask.CompletedTask
            End Function
        End Class

        Private NotInheritable Class PreviewAccountingTransactionRunner
            Implements IAccountingTransactionRunner

            Public Async Function RunInTransactionAsync(Of T)(
                work As Func(Of IAccountingTransaction, CancellationToken, Task(Of T)),
                Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IAccountingTransactionRunner.RunInTransactionAsync

                Return Await work(New PreviewAccountingTx(), ct)
            End Function

            Public Function RunInTransactionAsync(
                work As Func(Of IAccountingTransaction, CancellationToken, Task),
                Optional ct As CancellationToken = Nothing) As Task Implements IAccountingTransactionRunner.RunInTransactionAsync

                Return work(New PreviewAccountingTx(), ct)
            End Function
        End Class

        Private NotInheritable Class PreviewLedgerAndPeriodStore
            Implements ILedgerAndPeriodStore

            Public Function GetOperationalSnapshotAsync(todayStartUtc As DateTime, todayEndUtcExclusive As DateTime, monthStartUtc As DateTime, monthEndUtcExclusive As DateTime, thirtyDaysAgoUtc As DateTime, yearStartUtc As DateTime, priorMonthStartUtc As DateTime, approachingApDueEndUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of OperationalSnapshot) Implements ILedgerAndPeriodStore.GetOperationalSnapshotAsync
                Return Task.FromResult(New OperationalSnapshot() With {
                    .AsOfUtc = ManilaBusinessClock.UtcNow(),
                    .UnpaidApBalance = 24500D,
                    .OverdueApCount = 1,
                    .ApproachingApDueCount = 2,
                    .OpenPoCount = 3,
                    .TotalInventoryValuation = 185400D,
                    .ActiveSkuCount = 20,
                    .LowStockAlertCount = 2,
                    .TodayGrossSales = 6420D,
                    .MonthGrossSales = 148200D,
                    .PriorMonthGrossSales = 135000D,
                    .YtdGrossSales = 982500D,
                    .MonthCreditSales = 28400D,
                    .TotalArBalance = 14200D,
                    .OverdueArCount = 1,
                    .CurrentPeriodIsClosed = False,
                    .LatestVatReturnSummary = "Form 2550M (2026-11, Rev #0): Filed — ₱4,210.00"
                })
            End Function

            Public Function GetSixMonthTrendAsync(manilaEndMonthStartUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SixMonthTrendPointDto)) Implements ILedgerAndPeriodStore.GetSixMonthTrendAsync
                Dim list As IReadOnlyList(Of SixMonthTrendPointDto) = New SixMonthTrendPointDto() {
                    New SixMonthTrendPointDto() With {.Year = 2026, .Month = 7, .PeriodLabel = "2026-07", .NetSalesExVat = 95000D, .TotalCOGS = 72000D, .GrossProfit = 23000D},
                    New SixMonthTrendPointDto() With {.Year = 2026, .Month = 8, .PeriodLabel = "2026-08", .NetSalesExVat = 108000D, .TotalCOGS = 81000D, .GrossProfit = 27000D},
                    New SixMonthTrendPointDto() With {.Year = 2026, .Month = 9, .PeriodLabel = "2026-09", .NetSalesExVat = 112000D, .TotalCOGS = 84000D, .GrossProfit = 28000D},
                    New SixMonthTrendPointDto() With {.Year = 2026, .Month = 10, .PeriodLabel = "2026-10", .NetSalesExVat = 121000D, .TotalCOGS = 89000D, .GrossProfit = 32000D},
                    New SixMonthTrendPointDto() With {.Year = 2026, .Month = 11, .PeriodLabel = "2026-11", .NetSalesExVat = 132000D, .TotalCOGS = 96000D, .GrossProfit = 36000D},
                    New SixMonthTrendPointDto() With {.Year = 2026, .Month = 12, .PeriodLabel = "2026-12", .NetSalesExVat = 141000D, .TotalCOGS = 101000D, .GrossProfit = 40000D}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetTopProductsAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer = 5, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of TopProductSalesRowDto)) Implements ILedgerAndPeriodStore.GetTopProductsAsync
                Dim list As IReadOnlyList(Of TopProductSalesRowDto) = New TopProductSalesRowDto() {
                    New TopProductSalesRowDto() With {.ProductId = 1, .ProductName = "Complete Fertilizer 14-14-14", .QuantitySold = 42, .TotalRevenue = 56448D},
                    New TopProductSalesRowDto() With {.ProductId = 11, .ProductName = "Hybrid Rice RC222", .QuantitySold = 24, .TotalRevenue = 46800D},
                    New TopProductSalesRowDto() With {.ProductId = 6, .ProductName = "Malathion 57 EC", .QuantitySold = 18, .TotalRevenue = 8640D}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetIncomeStatementAggregatesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (Revenue As RevenueAggregateSnapshot, Expenses As ExpenseAggregateSnapshot, ProductMargins As IReadOnlyList(Of ProductMarginAggregateRow))) Implements ILedgerAndPeriodStore.GetIncomeStatementAggregatesAsync
                Dim rev As New RevenueAggregateSnapshot() With {.GrossSales = 152000D, .SalesDiscounts = 3200D, .ReturnAndVoidReversals = 1800D, .TotalOutputVat = 11200D, .TotalCOGS = 98500D}
                Dim exp As New ExpenseAggregateSnapshot() With {.ShrinkageExpenses = 1200D, .OperatingExpenses = 6400D}
                Dim pm As IReadOnlyList(Of ProductMarginAggregateRow) = New ProductMarginAggregateRow() {
                    New ProductMarginAggregateRow() With {.ProductId = 1, .ProductName = "Complete Fertilizer 14-14-14", .NetUnitsSold = 42, .NetSalesExVat = 50400D, .TotalCOGS = 42000D},
                    New ProductMarginAggregateRow() With {.ProductId = 11, .ProductName = "Hybrid Rice RC222", .NetUnitsSold = 24, .NetSalesExVat = 46800D, .TotalCOGS = 36000D}
                }
                Return Task.FromResult((rev, exp, pm))
            End Function

            Public Function GetSalesSummaryAggregatesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (Revenue As RevenueAggregateSnapshot, TxCount As Integer, PaymentBuckets As IReadOnlyList(Of PaymentBreakdownRowDto), TopProducts As IReadOnlyList(Of TopProductSalesRowDto))) Implements ILedgerAndPeriodStore.GetSalesSummaryAggregatesAsync
                Dim rev As New RevenueAggregateSnapshot() With {.GrossSales = 28500D, .SalesDiscounts = 500D, .ReturnAndVoidReversals = 656D, .TotalOutputVat = 2100D, .TotalCOGS = 19200D}
                Dim buckets As IReadOnlyList(Of PaymentBreakdownRowDto) = New PaymentBreakdownRowDto() {
                    New PaymentBreakdownRowDto() With {.PaymentMethod = PaymentMethod.Cash, .PaymentMethodName = "Cash", .TransactionCount = 14, .TotalAmount = 16500D, .PercentageShare = 60.34D},
                    New PaymentBreakdownRowDto() With {.PaymentMethod = PaymentMethod.GCash, .PaymentMethodName = "GCash", .TransactionCount = 5, .TotalAmount = 6844D, .PercentageShare = 25.03D},
                    New PaymentBreakdownRowDto() With {.PaymentMethod = PaymentMethod.Credit, .PaymentMethodName = "Credit", .TransactionCount = 3, .TotalAmount = 4000D, .PercentageShare = 14.63D},
                    New PaymentBreakdownRowDto() With {.PaymentMethod = PaymentMethod.BankTransfer, .PaymentMethodName = "BankTransfer", .TransactionCount = 0, .TotalAmount = 0D, .PercentageShare = 0D}
                }
                Dim top As IReadOnlyList(Of TopProductSalesRowDto) = New TopProductSalesRowDto() {
                    New TopProductSalesRowDto() With {.ProductId = 1, .ProductName = "Complete Fertilizer 14-14-14", .QuantitySold = 12, .TotalRevenue = 16128D},
                    New TopProductSalesRowDto() With {.ProductId = 11, .ProductName = "Hybrid Rice RC222", .QuantitySold = 5, .TotalRevenue = 9750D}
                }
                Return Task.FromResult((rev, 22, buckets, top))
            End Function

            Public Function GetExpenseRecordsAsync(startUtc As DateTime, endUtcExclusive As DateTime, categoryFilter As ExpenseCategoryFilter, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpenseRecord)) Implements ILedgerAndPeriodStore.GetExpenseRecordsAsync
                Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
                Dim list As IReadOnlyList(Of ExpenseRecord) = New ExpenseRecord() {
                    New ExpenseRecord() With {.Id = 1, .RecordDate = nowUtc.AddDays(-2), .Category = "Operating", .Description = "Store electricity utility bill", .Amount = 4200D, .SourceApp = "VISTA.Accounting", .CreatedBy = "accountant", .CreatedAt = nowUtc},
                    New ExpenseRecord() With {.Id = 2, .RecordDate = nowUtc.AddDays(-1), .Category = "Shrinkage", .Description = "Expired seed batch write-off", .Amount = 1200D, .SourceApp = "VISTA.Inventory", .CreatedBy = "inv_clerk", .CreatedAt = nowUtc}
                }
                Return Task.FromResult(list)
            End Function

            Public Function IsManilaPeriodOpenAsync(tx As IAccountingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements ILedgerAndPeriodStore.IsManilaPeriodOpenAsync
                Return Task.FromResult(True)
            End Function

            Public Function InsertOperatingExpenseAsync(tx As IAccountingTransaction, expense As ExpenseRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.InsertOperatingExpenseAsync
                Return Task.FromResult(1)
            End Function

            Public Function GetFinancialPeriodsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod)) Implements ILedgerAndPeriodStore.GetFinancialPeriodsAsync
                Dim list As IReadOnlyList(Of FinancialPeriod) = New FinancialPeriod() {
                    New FinancialPeriod() With {.Id = 1, .PeriodType = "Monthly", .StartDate = New DateTime(2026, 9, 30, 16, 0, 0, DateTimeKind.Utc), .EndDate = New DateTime(2026, 10, 31, 16, 0, 0, DateTimeKind.Utc), .IsClosed = True, .ModifiedBy = "accountant", .RowVersion = 2UL},
                    New FinancialPeriod() With {.Id = 2, .PeriodType = "Monthly", .StartDate = New DateTime(2026, 10, 31, 16, 0, 0, DateTimeKind.Utc), .EndDate = New DateTime(2026, 11, 30, 16, 0, 0, DateTimeKind.Utc), .IsClosed = False, .ModifiedBy = "accountant", .RowVersion = 1UL},
                    New FinancialPeriod() With {.Id = 3, .PeriodType = "Monthly", .StartDate = New DateTime(2026, 11, 30, 16, 0, 0, DateTimeKind.Utc), .EndDate = New DateTime(2026, 12, 31, 16, 0, 0, DateTimeKind.Utc), .IsClosed = False, .ModifiedBy = "system", .RowVersion = 1UL}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetFinancialPeriodByIdAsync(id As Integer, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of FinancialPeriod) Implements ILedgerAndPeriodStore.GetFinancialPeriodByIdAsync
                Return Task.FromResult(CType(Nothing, FinancialPeriod))
            End Function

            Public Function InsertFinancialPeriodAsync(tx As IAccountingTransaction, period As FinancialPeriod, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.InsertFinancialPeriodAsync
                Return Task.FromResult(1)
            End Function

            Public Function CloseFinancialPeriodAsync(tx As IAccountingTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.CloseFinancialPeriodAsync
                Return Task.FromResult(1)
            End Function

            Public Function GetTamperIncidentCountAsync(Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.GetTamperIncidentCountAsync
                Return Task.FromResult(0)
            End Function

            Public Function GetUnclosedPriorMonthlyPeriodCountAsync(manilaTodayStartUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.GetUnclosedPriorMonthlyPeriodCountAsync
                Return Task.FromResult(0)
            End Function
        End Class

        Private NotInheritable Class PreviewVatReportingStore
            Implements IVatReportingStore

            Public Function GetVatConfigurationAsync(Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigurationSnapshot) Implements IVatReportingStore.GetVatConfigurationAsync
                Return Task.FromResult(New VatConfigurationSnapshot() With {.Id = 1, .IsVatRegistered = True, .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D, .EffectiveFrom = ManilaBusinessClock.UtcNow().AddDays(-30), .BusinessTIN = "123-456-789-000", .BusinessName = "Villon Farm Supply", .BusinessAddress = "National Highway, Bukidnon", .RowVersion = 1UL})
            End Function

            Public Function GetLiveTaxPreviewScalarAsync(monthStartUtc As DateTime, monthEndUtcExclusive As DateTime, quarterStartUtc As DateTime, quarterEndUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of TaxPreviewScalarResult) Implements IVatReportingStore.GetLiveTaxPreviewScalarAsync
                Return Task.FromResult(New TaxPreviewScalarResult() With {.IsVatRegistered = True, .ActiveTaxRate = 0.12D, .FormLabel = "2550M", .TaxPayable = 4210D})
            End Function

            Public Function GetHistoricalVatRegistrationSnapshotAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Boolean?) Implements IVatReportingStore.GetHistoricalVatRegistrationSnapshotAsync
                Return Task.FromResult(CType(Nothing, Boolean?))
            End Function

            Public Function LockCoveringMonthlyPeriodsAsync(tx As IAccountingTransaction, startUtc As DateTime, endUtcExclusive As DateTime, Optional lockMode As RowLockMode = RowLockMode.ForUpdate, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod)) Implements IVatReportingStore.LockCoveringMonthlyPeriodsAsync
                Dim list As IReadOnlyList(Of FinancialPeriod) = Array.Empty(Of FinancialPeriod)()
                Return Task.FromResult(list)
            End Function

            Public Function GetSourceSalesForVatPeriodAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatSourceSaleLine)) Implements IVatReportingStore.GetSourceSalesForVatPeriodAsync
                Dim list As IReadOnlyList(Of VatSourceSaleLine) = Array.Empty(Of VatSourceSaleLine)()
                Return Task.FromResult(list)
            End Function

            Public Function GetSourcePurchasesForVatPeriodAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatSourcePurchaseLine)) Implements IVatReportingStore.GetSourcePurchasesForVatPeriodAsync
                Dim list As IReadOnlyList(Of VatSourcePurchaseLine) = Array.Empty(Of VatSourcePurchaseLine)()
                Return Task.FromResult(list)
            End Function

            Public Function GetLatestVatReturnAsync(year As Integer, period As Integer, periodType As VatReturnPeriodType, formType As BirFormType, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatReturn) Implements IVatReportingStore.GetLatestVatReturnAsync
                Return Task.FromResult(CType(Nothing, VatReturn))
            End Function

            Public Function GetVatReturnByIdAsync(id As Integer, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatReturn) Implements IVatReportingStore.GetVatReturnByIdAsync
                Return Task.FromResult(New VatReturn() With {
                    .Id = 1, .Year = 2026, .Period = 12, .PeriodType = VatReturnPeriodType.Monthly, .FormType = BirFormType.Form2550M,
                    .AmendmentNumber = 0, .TotalVatableSales = 85000D, .TotalVatExemptSales = 24000D, .TotalOutputVat = 10200D,
                    .TotalVatablePurchases = 50000D, .TotalInputVat = 6000D, .VatPayable = 4200D, .FilingStatus = VatFilingStatus.Filed,
                    .ExternalFilingReference = "EBIR-2026-12-004819",
                    .GeneratedAt = ManilaBusinessClock.UtcNow(), .IsVatRegisteredSnapshot = True, .RowVersion = 1UL
                })
            End Function

            Public Function GetVatReturnHistoryAsync(year As Integer, period As Integer, periodType As VatReturnPeriodType, formType As BirFormType, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReturnVersionOption)) Implements IVatReportingStore.GetVatReturnHistoryAsync
                Dim list As IReadOnlyList(Of VatReturnVersionOption) = New VatReturnVersionOption() {
                    New VatReturnVersionOption() With {.VatReturnId = 1, .AmendmentNumber = 0, .FilingStatus = VatFilingStatus.Generated, .GeneratedAt = ManilaBusinessClock.UtcNow(), .RowVersion = 1UL}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetVatReturnLinesAsync(vatReturnId As Integer, Optional limit As Integer? = 500, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReturnLine)) Implements IVatReportingStore.GetVatReturnLinesAsync
                Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
                Dim list As IReadOnlyList(Of VatReturnLine) = New VatReturnLine() {
                    New VatReturnLine() With {.Id = 1, .VatReturnId = 1, .SourceModule = "POS", .SourceTable = "Acc_RevenueRecords", .SourceRowId = 101, .TransactionDate = nowUtc.AddDays(-1), .VatableAmount = 85000D, .OutputVat = 10200D, .Treatment = VatTreatment.Vatable},
                    New VatReturnLine() With {.Id = 2, .VatReturnId = 1, .SourceModule = "Procurement", .SourceTable = "Pur_GoodsReceiptLines", .SourceRowId = 55, .TransactionDate = nowUtc.AddDays(-2), .VatableAmount = 50000D, .InputVat = 6000D, .Treatment = VatTreatment.Vatable}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetVatReturnMonthlySubtotalsAsync(vatReturnId As Integer, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of (MonthlySubtotals As IReadOnlyList(Of VatReturnMonthSubtotal), TotalLineCount As Integer)) Implements IVatReportingStore.GetVatReturnMonthlySubtotalsAsync
                Dim subs As IReadOnlyList(Of VatReturnMonthSubtotal) = Array.Empty(Of VatReturnMonthSubtotal)()
                Return Task.FromResult((subs, 2))
            End Function

            Public Function DeleteVatReturnLinesAsync(tx As IAccountingTransaction, vatReturnId As Integer, Optional ct As CancellationToken = Nothing) As Task Implements IVatReportingStore.DeleteVatReturnLinesAsync
                Return Task.CompletedTask
            End Function

            Public Function UpdateVatReturnAsync(tx As IAccountingTransaction, record As VatReturn, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVatReportingStore.UpdateVatReturnAsync
                Return Task.FromResult(1)
            End Function

            Public Function InsertVatReturnAsync(tx As IAccountingTransaction, record As VatReturn, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVatReportingStore.InsertVatReturnAsync
                Return Task.FromResult(1)
            End Function

            Public Function InsertVatReturnLinesAsync(tx As IAccountingTransaction, lines As IReadOnlyList(Of VatReturnLine), Optional ct As CancellationToken = Nothing) As Task Implements IVatReportingStore.InsertVatReturnLinesAsync
                Return Task.CompletedTask
            End Function

            Public Function GetVatReliefSalesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReliefRowDto)) Implements IVatReportingStore.GetVatReliefSalesAsync
                Dim todayManila As Date = ManilaBusinessClock.TodayManila()
                Dim list As IReadOnlyList(Of VatReliefRowDto) = New VatReliefRowDto() {
                    New VatReliefRowDto() With {.TransactionDateManila = todayManila, .ReferenceNumber = "OR-2026-0001", .PartyName = "Walk-in", .VatableAmount = 1140D, .VatAmount = 136.8D, .Treatment = VatTreatment.Vatable},
                    New VatReliefRowDto() With {.TransactionDateManila = todayManila, .ReferenceNumber = "OR-2026-0002", .PartyName = "Juan Dela Cruz", .VatExemptAmount = 623.2D, .Treatment = VatTreatment.Exempt}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetVatReliefPurchasesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReliefRowDto)) Implements IVatReportingStore.GetVatReliefPurchasesAsync
                Dim list As IReadOnlyList(Of VatReliefRowDto) = Array.Empty(Of VatReliefRowDto)()
                Return Task.FromResult(list)
            End Function

            Public Function GetVatReliefPeriodTotalsAsync(startUtc As DateTime, endUtcExclusive As DateTime, reliefType As VatReliefType, Optional ct As CancellationToken = Nothing) As Task(Of VatReliefPeriodTotals) Implements IVatReportingStore.GetVatReliefPeriodTotalsAsync
                Return Task.FromResult(New VatReliefPeriodTotals() With {.TotalRecordCount = 2, .TotalVatableAmount = 1140D, .TotalVatExemptAmount = 623.2D, .TotalVatAmount = 136.8D})
            End Function

            Public Function GetVatReliefMonthlyTrendAsync(trailing12StartUtc As DateTime, endUtcExclusive As DateTime, reliefType As VatReliefType, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReliefTrendRowDto)) Implements IVatReportingStore.GetVatReliefMonthlyTrendAsync
                Dim list As IReadOnlyList(Of VatReliefTrendRowDto) = New VatReliefTrendRowDto() {
                    New VatReliefTrendRowDto() With {.Year = 2026, .Month = 12, .PeriodLabel = "2026-12", .TotalVatableAmount = 1140D, .TotalVatAmount = 136.8D, .RecordCount = 2}
                }
                Return Task.FromResult(list)
            End Function

            Public Function UpdateVatConfigurationAsync(tx As IAccountingTransaction, isVatRegistered As Boolean, vatRate As Decimal, nonVatPercentageTaxRate As Decimal, effectiveFromUtc As DateTime, businessTin As String, businessName As String, businessAddress As String, modifiedBy As String, modifiedAtUtc As DateTime, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVatReportingStore.UpdateVatConfigurationAsync
                Return Task.FromResult(1)
            End Function

            Public Function InsertActivityLogAsync(tx As IAccountingTransaction, entry As ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IVatReportingStore.InsertActivityLogAsync
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class PreviewTamperAuditStore
            Implements ITamperAuditStore

            Public Function GetReceiptSpanAsync(Optional startUtc As DateTime? = Nothing, Optional endUtcExclusive As DateTime? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of (MinId As Long, MaxId As Long)?) Implements ITamperAuditStore.GetReceiptSpanAsync
                Return Task.FromResult(CType(Nothing, (MinId As Long, MaxId As Long)?))
            End Function

            Public Function GetPredecessorIntegrityHashAsync(firstReceiptId As Long, Optional ct As CancellationToken = Nothing) As Task(Of String) Implements ITamperAuditStore.GetPredecessorIntegrityHashAsync
                Return Task.FromResult(New String("0"c, 64))
            End Function

            Public Function GetReceiptChainChunkAsync(afterReceiptId As Long, maxReceiptId As Long, pageSize As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReceiptChainRow)) Implements ITamperAuditStore.GetReceiptChainChunkAsync
                Dim list As IReadOnlyList(Of ReceiptChainRow) = Array.Empty(Of ReceiptChainRow)()
                Return Task.FromResult(list)
            End Function

            Public Function GetExistingTamperKeysForSpanAsync(minReceiptId As Long, maxReceiptId As Long, Optional ct As CancellationToken = Nothing) As Task(Of HashSet(Of (ReceiptId As Long, TamperKind As String, ExpectedValue As String, ActualValue As String))) Implements ITamperAuditStore.GetExistingTamperKeysForSpanAsync
                Return Task.FromResult(New HashSet(Of (ReceiptId As Long, TamperKind As String, ExpectedValue As String, ActualValue As String))())
            End Function

            Public Function GetTamperAuditLogsAsync(Optional fromUtc As DateTime? = Nothing, Optional toUtcExclusive As DateTime? = Nothing, Optional tamperKind As String = Nothing, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of TamperAuditLogEntry)) Implements ITamperAuditStore.GetTamperAuditLogsAsync
                Dim list As IReadOnlyList(Of TamperAuditLogEntry) = New TamperAuditLogEntry() {
                    New TamperAuditLogEntry() With {.Id = 1, .DetectedAt = ManilaBusinessClock.UtcNow().AddHours(-1), .ReceiptId = 10, .ReceiptNumber = "OR-2026-0010", .TamperKind = "HashMismatch", .DetectedByService = "ReceiptChainAuditService", .SourceApp = "VISTA.Accounting", .OperatingUser = "accountant", .MachineName = "ACC-PC01"}
                }
                Return Task.FromResult(list)
            End Function

            Public Function InsertTamperAuditLogAutocommitAsync(entry As TamperAuditLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements ITamperAuditStore.InsertTamperAuditLogAutocommitAsync
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class PreviewUserAdministrationStore
            Implements IUserAdministrationStore

            Public Function GetAllUsersAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of UserAccountSummaryDto)) Implements IUserAdministrationStore.GetAllUsersAsync
                Dim list As IReadOnlyList(Of UserAccountSummaryDto) = New UserAccountSummaryDto() {
                    New UserAccountSummaryDto() With {.Id = 3, .Username = "superadmin", .Role = UserRole.SuperAdmin, .IsActive = True, .RowVersion = 1UL},
                    New UserAccountSummaryDto() With {.Id = 7, .Username = "accountant", .Role = UserRole.Accountant, .IsActive = True, .RowVersion = 1UL},
                    New UserAccountSummaryDto() With {.Id = 2, .Username = "owner", .Role = UserRole.Owner, .IsActive = True, .RowVersion = 1UL}
                }
                Return Task.FromResult(list)
            End Function

            Public Function CreateUserAsync(request As SaveUserAccountRequest, passwordHash As String, Optional activityEntry As ActivityLogEntry = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IUserAdministrationStore.CreateUserAsync
                Return Task.FromResult(8)
            End Function

            Public Function UpdateUserAsync(request As SaveUserAccountRequest, Optional activityEntry As ActivityLogEntry = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IUserAdministrationStore.UpdateUserAsync
                Return Task.FromResult(1)
            End Function

            Public Function ResetUserPasswordAsync(userId As Integer, expectedRowVersion As ULong, newPasswordHash As String, forcePasswordChange As Boolean, Optional activityEntry As ActivityLogEntry = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IUserAdministrationStore.ResetUserPasswordAsync
                Return Task.FromResult(1)
            End Function

            Public Function UnlockUserAsync(userId As Integer, expectedRowVersion As ULong, Optional activityEntry As ActivityLogEntry = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IUserAdministrationStore.UnlockUserAsync
                Return Task.FromResult(1)
            End Function

            Public Function GetRolePermissionsMatrixAsync(role As UserRole, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RolePermissionMatrixRowDto)) Implements IUserAdministrationStore.GetRolePermissionsMatrixAsync
                Dim list As IReadOnlyList(Of RolePermissionMatrixRowDto) = New RolePermissionMatrixRowDto() {
                    New RolePermissionMatrixRowDto() With {.Role = role, .PermissionId = 21, .PermissionCode = PermissionCodes.ACC_VIEW, .ModuleName = "Accounting", .DisplayName = "View Accounting", .Description = "Read-only access to accounting views.", .IsAllowed = True},
                    New RolePermissionMatrixRowDto() With {.Role = role, .PermissionId = 23, .PermissionCode = PermissionCodes.ACC_EXPENSE_POST, .ModuleName = "Accounting", .DisplayName = "Post Operating Expenses", .Description = "Record operating expenses.", .IsAllowed = True}
                }
                Return Task.FromResult(list)
            End Function

            Public Function UpsertRolePermissionsAsync(role As UserRole, grants As IReadOnlyDictionary(Of Integer, Boolean), modifiedBy As String, Optional activityEntry As ActivityLogEntry = Nothing, Optional ct As CancellationToken = Nothing) As Task Implements IUserAdministrationStore.UpsertRolePermissionsAsync
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class PreviewGeneralLedgerStore
            Implements IGeneralLedgerStore

            Public Function GetChartOfAccountsAsync(Optional activeOnly As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ChartOfAccount)) Implements IGeneralLedgerStore.GetChartOfAccountsAsync
                Dim list As IReadOnlyList(Of ChartOfAccount) = New ChartOfAccount() {
                    New ChartOfAccount() With {.Id = 1, .AccountCode = GlAccountCodes.CashOnHand, .AccountName = "Cash on Hand", .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Cash, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 2, .AccountCode = GlAccountCodes.SalesRevenue, .AccountName = "Sales Revenue", .AccountType = GlAccountType.Revenue, .NormalBalance = GlNormalBalance.Credit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 3, .AccountCode = GlAccountCodes.SalesReturns, .AccountName = "Sales Returns & Allowances", .AccountType = GlAccountType.Revenue, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 4, .AccountCode = GlAccountCodes.CostOfGoodsSold, .AccountName = "Cost of Goods Sold", .AccountType = GlAccountType.Expense, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 5, .AccountCode = GlAccountCodes.ShrinkageExpense, .AccountName = "Inventory Shrinkage Expense", .AccountType = GlAccountType.Expense, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
                    New ChartOfAccount() With {.Id = 6, .AccountCode = GlAccountCodes.OperatingExpenses, .AccountName = "Operating Expenses", .AccountType = GlAccountType.Expense, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True, .AllowManualEntry = True, .IsActive = True}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetAccountByCodeAsync(accountCode As String, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of ChartOfAccount) Implements IGeneralLedgerStore.GetAccountByCodeAsync
                Return Task.FromResult(CType(Nothing, ChartOfAccount))
            End Function

            Public Function HasPostedLinesForAccountAsync(accountCode As String, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IGeneralLedgerStore.HasPostedLinesForAccountAsync
                Return Task.FromResult(False)
            End Function

            Public Function InsertChartOfAccountAsync(tx As IAccountingTransaction, account As ChartOfAccount, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IGeneralLedgerStore.InsertChartOfAccountAsync
                Return Task.FromResult(1)
            End Function

            Public Function UpdateChartOfAccountAsync(tx As IAccountingTransaction, account As ChartOfAccount, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IGeneralLedgerStore.UpdateChartOfAccountAsync
                Return Task.FromResult(1)
            End Function

            Public Function GetOpenManilaPeriodIdAsync(tx As IAccountingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IGeneralLedgerStore.GetOpenManilaPeriodIdAsync
                Return Task.FromResult(CType(1, Integer?))
            End Function

            Public Function LockCoveringMonthlyPeriodsAsync(tx As IAccountingTransaction, startUtc As DateTime, endUtcExclusive As DateTime, Optional lockMode As RowLockMode = RowLockMode.ForUpdate, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod)) Implements IGeneralLedgerStore.LockCoveringMonthlyPeriodsAsync
                Dim list As IReadOnlyList(Of FinancialPeriod) = Array.Empty(Of FinancialPeriod)()
                Return Task.FromResult(list)
            End Function

            Public Function CloseOpenPeriodsInYearAsync(tx As IAccountingTransaction, fyStartUtc As DateTime, fyEndUtcExclusive As DateTime, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IGeneralLedgerStore.CloseOpenPeriodsInYearAsync
                Return Task.FromResult(0)
            End Function

            Public Function HasOpeningBalanceEntryAsync(tx As IAccountingTransaction, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IGeneralLedgerStore.HasOpeningBalanceEntryAsync
                Return Task.FromResult(False)
            End Function

            Public Function HasJournalEntriesWithSourcePrefixAsync(tx As IAccountingTransaction, sourceRefPrefix As String, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IGeneralLedgerStore.HasJournalEntriesWithSourcePrefixAsync
                Return Task.FromResult(False)
            End Function

            Public Function GetLatestJournalEntryBySourcePrefixAsync(tx As IAccountingTransaction, baseSourceRef As String, Optional ct As CancellationToken = Nothing) As Task(Of JournalEntry) Implements IGeneralLedgerStore.GetLatestJournalEntryBySourcePrefixAsync
                Return Task.FromResult(CType(Nothing, JournalEntry))
            End Function

            Public Function InsertJournalEntryAsync(tx As IAccountingTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of (EntryId As Integer, JournalNumber As String)) Implements IGeneralLedgerStore.InsertJournalEntryAsync
                Return Task.FromResult((1, "JE-ACC-2026-0001"))
            End Function

            Public Function HasReversalEntryAsync(tx As IAccountingTransaction, journalEntryId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IGeneralLedgerStore.HasReversalEntryAsync
                Return Task.FromResult(False)
            End Function

            Public Function InsertActivityLogAsync(tx As IAccountingTransaction, entry As ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IGeneralLedgerStore.InsertActivityLogAsync
                Return Task.CompletedTask
            End Function

            Public Function GetJournalEntriesAsync(filter As JournalEntryFilter, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of JournalEntry)) Implements IGeneralLedgerStore.GetJournalEntriesAsync
                Dim list As IReadOnlyList(Of JournalEntry) = Array.Empty(Of JournalEntry)()
                Return Task.FromResult(list)
            End Function

            Public Function GetJournalEntryByIdAsync(entryId As Integer, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of JournalEntry) Implements IGeneralLedgerStore.GetJournalEntryByIdAsync
                Return Task.FromResult(CType(Nothing, JournalEntry))
            End Function

            Public Function GetAccountOpeningBalanceAsync(accountCode As String, normalBalance As GlNormalBalance, startUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IGeneralLedgerStore.GetAccountOpeningBalanceAsync
                Return Task.FromResult(0D)
            End Function

            Public Function GetAccountLedgerRawRowsAsync(accountCode As String, startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of GlAccountLedgerRawRow)) Implements IGeneralLedgerStore.GetAccountLedgerRawRowsAsync
                Dim list As IReadOnlyList(Of GlAccountLedgerRawRow) = Array.Empty(Of GlAccountLedgerRawRow)()
                Return Task.FromResult(list)
            End Function

            Public Function GetGlActivityByAccountAndTypeAsync(startUtc As DateTime?, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of GlAccountActivityRow)) Implements IGeneralLedgerStore.GetGlActivityByAccountAndTypeAsync
                Dim list As IReadOnlyList(Of GlAccountActivityRow) = New GlAccountActivityRow() {
                    New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.SalesRevenue, .EntryType = JournalEntryType.Operational, .TotalCredit = 137600D},
                    New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.SalesReturns, .EntryType = JournalEntryType.Operational, .TotalDebit = 1800D},
                    New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.CostOfGoodsSold, .EntryType = JournalEntryType.Operational, .TotalDebit = 98500D},
                    New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.ShrinkageExpense, .EntryType = JournalEntryType.Operational, .TotalDebit = 1200D},
                    New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.OperatingExpenses, .EntryType = JournalEntryType.Operational, .TotalDebit = 6400D}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetBeginningCashBalanceAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IGeneralLedgerStore.GetBeginningCashBalanceAsync
                Return Task.FromResult(0D)
            End Function

            Public Function GetEndingCashBalanceAsync(endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IGeneralLedgerStore.GetEndingCashBalanceAsync
                Return Task.FromResult(0D)
            End Function

            Public Function GetSubLedgerReconciliationRawAsync(startUtc As DateTime, endUtcExclusive As DateTime, asOfUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of SubLedgerReconciliationRawData) Implements IGeneralLedgerStore.GetSubLedgerReconciliationRawAsync
                Return Task.FromResult(New SubLedgerReconciliationRawData())
            End Function

            Public Function GetPeriodCloseReadinessRawAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of PeriodCloseReadinessRawData) Implements IGeneralLedgerStore.GetPeriodCloseReadinessRawAsync
                Return Task.FromResult(New PeriodCloseReadinessRawData())
            End Function

            Public Function GetArAgingRawAsync(asOfUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RawArAgingCandidate)) Implements IGeneralLedgerStore.GetArAgingRawAsync
                Dim list As IReadOnlyList(Of RawArAgingCandidate) = Array.Empty(Of RawArAgingCandidate)()
                Return Task.FromResult(list)
            End Function

            Public Function GetApAgingRawAsync(asOfUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RawApAgingCandidate)) Implements IGeneralLedgerStore.GetApAgingRawAsync
                Dim list As IReadOnlyList(Of RawApAgingCandidate) = Array.Empty(Of RawApAgingCandidate)()
                Return Task.FromResult(list)
            End Function

            Public Function GetAvailableFiscalYearsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Integer)) Implements IGeneralLedgerStore.GetAvailableFiscalYearsAsync
                Dim years As IReadOnlyList(Of Integer) = New Integer() {2026, 2025}
                Return Task.FromResult(years)
            End Function
        End Class

        Private NotInheritable Class PreviewActivityLogStore
            Implements IActivityLogStore

            Public Function GetLogsAsync(filter As ActivityLogFilter, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ActivityLogRecord)) Implements IActivityLogStore.GetLogsAsync
                Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
                Dim list As IReadOnlyList(Of ActivityLogRecord) = New ActivityLogRecord() {
                    New ActivityLogRecord() With {.Id = 1, .OccurredAtUtc = nowUtc.AddMinutes(-2), .SourceApp = "VISTA.Accounting", .Username = "accountant", .ActionType = ActivityActionTypes.VAT_CONFIG_UPDATED, .EntityType = "Pos_VatConfiguration", .EntityId = "1", .Summary = "Updated store tax settings: Mode=VAT, VatRate=0.12.", .IsSuccess = True},
                    New ActivityLogRecord() With {.Id = 2, .OccurredAtUtc = nowUtc.AddMinutes(-15), .SourceApp = "VISTA.PointOfSale", .Username = "cashier", .ActionType = ActivityActionTypes.POS_CHECKOUT, .EntityType = "Pos_SalesTransactions", .EntityId = "412", .Summary = "POS checkout OR-2026-00412 (Bulk / Wholesale).", .IsSuccess = True},
                    New ActivityLogRecord() With {.Id = 3, .OccurredAtUtc = nowUtc.AddMinutes(-30), .SourceApp = "VISTA.Procurement", .Username = "p_clerk", .ActionType = ActivityActionTypes.PO_SUBMITTED, .EntityType = "Pur_PurchaseOrders", .EntityId = "88", .Summary = "Submitted PO-2026-0088.", .IsSuccess = True}
                }
                Return Task.FromResult(list)
            End Function

            Public Function InsertActivityLogAutocommitAsync(entry As ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IActivityLogStore.InsertActivityLogAutocommitAsync
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class PreviewDatabaseBackupExecutor
            Implements IDatabaseBackupExecutor

            Public Function ExecuteBackupAsync(outputPath As String, Optional allowExternalDumpTool As Boolean = True, Optional ct As CancellationToken = Nothing) As Task(Of DatabaseBackupResult) Implements IDatabaseBackupExecutor.ExecuteBackupAsync
                Return Task.FromResult(New DatabaseBackupResult() With {
                    .OutputPath = outputPath,
                    .FileSizeBytes = 146227L,
                    .EngineUsed = "MySqlConnector",
                    .TableCount = 48,
                    .CompletedAtUtc = ManilaBusinessClock.UtcNow()
                })
            End Function
        End Class

        Private Function CreatePreviewServices() As AccountingServices
            Dim txRunner As New PreviewAccountingTransactionRunner()
            Dim ledgerStore As New PreviewLedgerAndPeriodStore()
            Dim vatStore As New PreviewVatReportingStore()
            Dim auditStore As New PreviewTamperAuditStore()
            Dim userStore As New PreviewUserAdministrationStore()
            Dim glStore As New PreviewGeneralLedgerStore()
            Dim activityStore As New PreviewActivityLogStore()
            Dim backupExecutor As New PreviewDatabaseBackupExecutor()

            Return New AccountingServices(
                New FinancialDashboardService(ledgerStore, vatStore, glStore),
                New IncomeStatementService(txRunner, ledgerStore, glStore),
                New VatReportingService(txRunner, vatStore, glStore),
                New ReceiptChainAuditService(auditStore),
                New UserAdministrationService(userStore),
                New GeneralLedgerService(txRunner, glStore),
                New FinancialStatementsService(glStore),
                Nothing,
                New AccountingVatSettingsService(txRunner, ledgerStore, vatStore),
                New ActivityLogQueryService(activityStore),
                New DatabaseBackupService(backupExecutor, activityStore))
        End Function

        Private Sub AwaitPreviewInitialLoad(form As Form)
            Dim loadTask As Task = Nothing
            Dim mainShell As AccountingMainForm = TryCast(form, AccountingMainForm)
            If mainShell IsNot Nothing Then loadTask = mainShell.InitialLoadTask
            Dim mgrShell As AccountingManagerShellForm = TryCast(form, AccountingManagerShellForm)
            If mgrShell IsNot Nothing Then loadTask = mgrShell.InitialLoadTask
            Dim ownerShell As AccountingOwnerShellForm = TryCast(form, AccountingOwnerShellForm)
            If ownerShell IsNot Nothing Then loadTask = ownerShell.InitialLoadTask
            Dim adminShell As AccountingSuperAdminShellForm = TryCast(form, AccountingSuperAdminShellForm)
            If adminShell IsNot Nothing Then loadTask = adminShell.InitialLoadTask
            Dim periodsDlg As FinancialPeriodsDialog = TryCast(form, FinancialPeriodsDialog)
            If periodsDlg IsNot Nothing Then loadTask = periodsDlg.InitialLoadTask

            If loadTask Is Nothing Then Return
            Dim sw As System.Diagnostics.Stopwatch = System.Diagnostics.Stopwatch.StartNew()
            While Not loadTask.IsCompleted AndAlso sw.ElapsedMilliseconds < 5000
                Application.DoEvents()
                Thread.Sleep(15)
            End While
        End Sub

        Private Function CreatePreviewForm(entry As PreviewBatchEntry) As Form
            Dim previewServices As AccountingServices = CreatePreviewServices()
            Select Case entry.Key
                Case "LoginForm"
                    SessionContext.ClearSession()
                    Dim frm As New LoginForm("VISTA.Accounting")
                    frm.ApplyPreviewState(entry.State)
                    Return frm
                Case "AccountingMainForm"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Return New AccountingMainForm("accountant (Preview)", UserRole.Accountant, Nothing, Nothing, Nothing, previewServices, "Overview")
                Case "AccountingManagerShellForm"
                    SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
                    Return New AccountingManagerShellForm("manager (Preview)", UserRole.Manager, Nothing, Nothing, Nothing, previewServices, "Overview")
                Case "AccountingOwnerShellForm"
                    SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.ACC_VIEW, PermissionCodes.ACC_OWNER_DASHBOARD})
                    Return New AccountingOwnerShellForm("owner (Preview)", UserRole.Owner, Nothing, Nothing, Nothing, previewServices, "Overview")
                Case "AccountingSuperAdminShellForm"
                    SessionContext.InitializeSession(3, "superadmin", UserRole.SuperAdmin, PermissionCodes.AllCodes)
                    Return New AccountingSuperAdminShellForm("superadmin (Preview)", UserRole.SuperAdmin, Nothing, Nothing, Nothing, previewServices, "Audit & Admin")
                Case "OwnerDashboardControl", "OwnerOverviewCompositeControl"
                    SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.ACC_VIEW, PermissionCodes.ACC_OWNER_DASHBOARD})
                    Return New AccountingOwnerShellForm("owner (Preview)", UserRole.Owner, Nothing, Nothing, Nothing, previewServices, "Overview")
                Case "FinancialOverviewControl"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Return New AccountingMainForm("accountant (Preview)", UserRole.Accountant, Nothing, Nothing, Nothing, previewServices, "Overview")
                Case "GeneralLedgerControl"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Return New AccountingMainForm("accountant (Preview)", UserRole.Accountant, Nothing, Nothing, Nothing, previewServices, "General Ledger")
                Case "FinancialStatementsControl", "IncomeStatementControl"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Return New AccountingMainForm("accountant (Preview)", UserRole.Accountant, Nothing, Nothing, Nothing, previewServices, "Financial Statements")
                Case "SalesSummaryControl"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Dim stateArg As String = If(entry.Kind = PreviewKind.State, entry.State, Nothing)
                    Return New AccountingMainForm("accountant (Preview)", UserRole.Accountant, Nothing, Nothing, Nothing, previewServices, "Sales Summary", Nothing, stateArg)
                Case "BirTaxAndReliefCompositeControl", "VatReturnControl"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Dim stateArg As String = If(entry.Kind = PreviewKind.State, entry.State, Nothing)
                    Return New AccountingMainForm("accountant (Preview)", UserRole.Accountant, Nothing, Nothing, Nothing, previewServices, "BIR Tax & RELIEF", Nothing, stateArg)
                Case "VatReliefControl"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Return New AccountingMainForm("accountant (Preview)", UserRole.Accountant, Nothing, Nothing, Nothing, previewServices, "BIR Tax & RELIEF")
                Case "TaxSettingsControl"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Return New AccountingMainForm("accountant (Preview)", UserRole.Accountant, Nothing, Nothing, Nothing, previewServices, "Tax Settings")
                Case "AuditAndAdminCompositeControl", "TamperAuditControl"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Return New AccountingMainForm("accountant (Preview)", UserRole.Accountant, Nothing, Nothing, Nothing, previewServices, "Audit & Admin")
                Case "ActivityLogsControl"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Return New AccountingMainForm("accountant (Preview)", UserRole.Accountant, Nothing, Nothing, Nothing, previewServices, "Activity Logs")
                Case "UserPermissionManagementControl"
                    SessionContext.InitializeSession(3, "superadmin", UserRole.SuperAdmin, PermissionCodes.AllCodes)
                    Return New AccountingSuperAdminShellForm("superadmin (Preview)", UserRole.SuperAdmin, Nothing, Nothing, Nothing, previewServices, "Audit & Admin")
                Case "DatabaseBackupControl"
                    SessionContext.InitializeSession(3, "superadmin", UserRole.SuperAdmin, PermissionCodes.AllCodes)
                    Return New AccountingSuperAdminShellForm("superadmin (Preview)", UserRole.SuperAdmin, Nothing, Nothing, Nothing, previewServices, "Database Backup")
                Case "AdjustingEntryDialog"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Dim accts = previewServices.GeneralLedger.GetChartOfAccountsAsync(True).GetAwaiter().GetResult()
                    Return New AdjustingEntryDialog(previewServices.GeneralLedger, accts)
                Case "ChartOfAccountsDialog"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Dim accts = previewServices.GeneralLedger.GetChartOfAccountsAsync(False).GetAwaiter().GetResult()
                    Return New ChartOfAccountsDialog(previewServices.GeneralLedger, accts)
                Case "OpeningBalancesDialog"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Dim accts = previewServices.GeneralLedger.GetChartOfAccountsAsync(True).GetAwaiter().GetResult()
                    Return New OpeningBalancesDialog(previewServices.GeneralLedger, accts)
                Case "SubLedgerReconciliationDialog"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Dim recon = previewServices.FinancialStatements.GetSubLedgerReconciliationAsync(ReportPeriodScope.Monthly, 2026, 12).GetAwaiter().GetResult()
                    Return New SubLedgerReconciliationDialog(recon)
                Case "FinancialPeriodsDialog"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Return New FinancialPeriodsDialog(previewServices.IncomeStatement)
                Case "OperatingExpenseDialog"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Dim expAccts = previewServices.IncomeStatement.GetPostableOperatingExpenseAccountsAsync().GetAwaiter().GetResult()
                    Return New OperatingExpenseDialog(previewServices.IncomeStatement, expAccts)
                Case "TaxRemittanceDialog"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Return New TaxRemittanceDialog(previewServices.GeneralLedger)
                Case "ReportPreviewDialog"
                    SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
                    Dim stmt As IncomeStatementDto = previewServices.IncomeStatement.GetIncomeStatementAsync(ReportPeriodScope.Monthly, 2026, 12).GetAwaiter().GetResult()
                    Dim exps As IReadOnlyList(Of ExpenseRecord) = previewServices.IncomeStatement.GetExpenseRecordsAsync(ReportPeriodScope.Monthly, 2026, 12, ExpenseCategoryFilter.All, 50).GetAwaiter().GetResult()
                    Dim seller As VatConfigurationSnapshot = previewServices.VatReporting.GetVatConfigurationAsync().GetAwaiter().GetResult()
                    Dim pdfRes As ReportPdfResult = QuestPdfReportExporter.GenerateIncomeStatementPdf(stmt, exps, seller)
                    Return New ReportPreviewDialog(pdfRes)
                Case "TamperDetailDialog"
                    Dim sampleLog As New TamperAuditLogEntry() With {
                        .Id = 1,
                        .DetectedAt = ManilaBusinessClock.UtcNow().AddHours(-1),
                        .ReceiptId = 10,
                        .ReceiptNumber = "OR-2026-0010",
                        .TamperKind = "HashMismatch",
                        .DetectedByService = "ReceiptChainAuditService",
                        .ExpectedValue = "a3f1c8e2b904d761e2058a4f9c3b1d70e82a5f6c4d9b1e30a7f2c8d4e6b09123",
                        .ActualValue = "99e4b1a0c7d2f8315b40e6a9c1d3f7b208e4a6c5d9f1b302e7a8c4d6f0b91234",
                        .AdditionalContextJson = "{""transactionId"":10,""expectedPreviousHash"":""0000000000000000"",""liveTotalAmount"":1900.00}",
                        .SourceApp = "VISTA.Accounting",
                        .OperatingUser = "accountant",
                        .MachineName = "ACC-PC01"
                    }
                    Return New TamperDetailDialog(sampleLog)
                Case "UserAccountEditorDialog"
                    SessionContext.InitializeSession(3, "superadmin", UserRole.SuperAdmin, PermissionCodes.AllCodes)
                    Dim sampleUser As New UserAccountSummaryDto() With {.Id = 7, .Username = "accountant", .Role = UserRole.Accountant, .IsActive = True, .RowVersion = 1UL}
                    Return New UserAccountEditorDialog(previewServices.UserAdmin, sampleUser)
                Case "ConcurrencyConflictForm"
                    Return New ConcurrencyConflictForm()
                Case "SessionTimeoutWarningForm"
                    Return New SessionTimeoutWarningForm()
                Case Else
                    Throw New ArgumentException($"Unknown preview screen '{entry.Key}'.")
            End Select
        End Function
    End Module
End Namespace
#End If
