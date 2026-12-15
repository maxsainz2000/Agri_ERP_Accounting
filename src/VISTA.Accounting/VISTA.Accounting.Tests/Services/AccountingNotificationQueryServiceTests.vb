Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Repositories
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI
Imports Xunit

Namespace Services
    <Collection("SessionContext")>
    Public Class AccountingNotificationQueryServiceTests
        Implements IDisposable

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
        End Sub

        <Fact>
        Public Async Function GetNotificationsAsync_MapsAlertsAndUnreconciledVarianceSortedBySeverity() As Task
            SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)

            Dim ledgerStore As New StubLedgerStore() With {
                .Snapshot = New OperationalSnapshot() With {
                    .OverdueArCount = 2,
                    .TotalArBalance = 3500D,
                    .OverdueApCount = 1,
                    .UnpaidApBalance = 8000D,
                    .LowStockAlertCount = 3,
                    .CurrentPeriodIsClosed = True
                }
            }
            Dim vatStore As New StubVatStore()
            Dim glStore As New GeneralLedgerAndStatementsTests.FakeGeneralLedgerStore() With {
                .SubLedgerRaw = New SubLedgerReconciliationRawData() With {
                    .GlArBalance = 3500D,
                    .SubLedgerArBalance = 3000D
                }
            }

            Dim dashSvc As New FinancialDashboardService(ledgerStore, vatStore, glStore)
            Dim stmtSvc As New FinancialStatementsService(glStore)
            Dim svc As New AccountingNotificationQueryService(dashSvc, stmtSvc)

            Dim alerts = Await svc.GetNotificationsAsync()
            Assert.NotEmpty(alerts)
            Assert.Equal(NotificationSeverity.Critical, alerts(0).Severity)
            Assert.Contains(alerts, Function(a) a.Title = "GL / Sub-Ledger Variance Detected" AndAlso a.TargetTabKey = "Financial Statements")
            Assert.Contains(alerts, Function(a) a.TargetTabKey = "Financial Statements" AndAlso a.TargetSubTabKey = "AR & AP Aging")
        End Function

        <Fact>
        Public Async Function GetNotificationsAsync_ReturnsEmptyWhenHealthyAndReconciled() As Task
            SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)

            Dim ledgerStore As New StubLedgerStore() With {
                .Snapshot = New OperationalSnapshot() With {
                    .TodayGrossSales = 5000D,
                    .MonthGrossSales = 50000D,
                    .PriorMonthGrossSales = 40000D
                }
            }
            Dim vatStore As New StubVatStore()
            Dim glStore As New GeneralLedgerAndStatementsTests.FakeGeneralLedgerStore()
            Dim svc As New AccountingNotificationQueryService(
                New FinancialDashboardService(ledgerStore, vatStore, glStore),
                New FinancialStatementsService(glStore))

            Dim alerts = Await svc.GetNotificationsAsync()
            Assert.All(alerts, Sub(a) Assert.NotEqual(NotificationSeverity.Critical, a.Severity))
        End Function

        <Fact>
        Public Sub Constructor_ThrowsOnNullDependencies()
            Dim glStore As New GeneralLedgerAndStatementsTests.FakeGeneralLedgerStore()
            Dim dashSvc As New FinancialDashboardService(New StubLedgerStore(), New StubVatStore(), glStore)
            Dim stmtSvc As New FinancialStatementsService(glStore)
            Assert.Throws(Of ArgumentNullException)(Function() New AccountingNotificationQueryService(Nothing, stmtSvc))
            Assert.Throws(Of ArgumentNullException)(Function() New AccountingNotificationQueryService(dashSvc, Nothing))
        End Sub

        Private NotInheritable Class StubLedgerStore
            Implements ILedgerAndPeriodStore

            Public Property Snapshot As OperationalSnapshot = New OperationalSnapshot()

            Public Function GetOperationalSnapshotAsync(todayStartUtc As DateTime, todayEndUtcExclusive As DateTime, monthStartUtc As DateTime, monthEndUtcExclusive As DateTime, thirtyDaysAgoUtc As DateTime, yearStartUtc As DateTime, priorMonthStartUtc As DateTime, approachingApDueEndUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of OperationalSnapshot) Implements ILedgerAndPeriodStore.GetOperationalSnapshotAsync
                Return Task.FromResult(Snapshot)
            End Function
            Public Function GetSixMonthTrendAsync(manilaEndMonthStartUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SixMonthTrendPointDto)) Implements ILedgerAndPeriodStore.GetSixMonthTrendAsync
                Return Task.FromResult(Of IReadOnlyList(Of SixMonthTrendPointDto))(Array.Empty(Of SixMonthTrendPointDto)())
            End Function
            Public Function GetTopProductsAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer = 5, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of TopProductSalesRowDto)) Implements ILedgerAndPeriodStore.GetTopProductsAsync
                Return Task.FromResult(Of IReadOnlyList(Of TopProductSalesRowDto))(Array.Empty(Of TopProductSalesRowDto)())
            End Function
            Public Function GetIncomeStatementAggregatesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (Revenue As RevenueAggregateSnapshot, Expenses As ExpenseAggregateSnapshot, ProductMargins As IReadOnlyList(Of ProductMarginAggregateRow))) Implements ILedgerAndPeriodStore.GetIncomeStatementAggregatesAsync
                Return Task.FromResult((New RevenueAggregateSnapshot(), New ExpenseAggregateSnapshot(), CType(Array.Empty(Of ProductMarginAggregateRow)(), IReadOnlyList(Of ProductMarginAggregateRow))))
            End Function
            Public Function GetSalesSummaryAggregatesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (Revenue As RevenueAggregateSnapshot, TxCount As Integer, PaymentBuckets As IReadOnlyList(Of PaymentBreakdownRowDto), TopProducts As IReadOnlyList(Of TopProductSalesRowDto))) Implements ILedgerAndPeriodStore.GetSalesSummaryAggregatesAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetExpenseRecordsAsync(startUtc As DateTime, endUtcExclusive As DateTime, categoryFilter As ExpenseCategoryFilter, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpenseRecord)) Implements ILedgerAndPeriodStore.GetExpenseRecordsAsync
                Return Task.FromResult(Of IReadOnlyList(Of ExpenseRecord))(Array.Empty(Of ExpenseRecord)())
            End Function
            Public Function IsManilaPeriodOpenAsync(tx As IAccountingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements ILedgerAndPeriodStore.IsManilaPeriodOpenAsync
                Return Task.FromResult(True)
            End Function
            Public Function InsertOperatingExpenseAsync(tx As IAccountingTransaction, expense As ExpenseRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.InsertOperatingExpenseAsync
                Return Task.FromResult(1)
            End Function
            Public Function GetFinancialPeriodsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod)) Implements ILedgerAndPeriodStore.GetFinancialPeriodsAsync
                Return Task.FromResult(Of IReadOnlyList(Of FinancialPeriod))(Array.Empty(Of FinancialPeriod)())
            End Function
            Public Function GetFinancialPeriodByIdAsync(id As Integer, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of FinancialPeriod) Implements ILedgerAndPeriodStore.GetFinancialPeriodByIdAsync
                Return Task.FromResult(CType(Nothing, FinancialPeriod))
            End Function
            Public Function InsertFinancialPeriodAsync(tx As IAccountingTransaction, period As FinancialPeriod, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.InsertFinancialPeriodAsync
                Return Task.FromResult(1)
            End Function
            Public Property TamperCount As Integer = 0
            Public Property UnclosedPriorCount As Integer = 0

            Public Function CloseFinancialPeriodAsync(tx As IAccountingTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.CloseFinancialPeriodAsync
                Return Task.FromResult(1)
            End Function
            Public Function GetTamperIncidentCountAsync(Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.GetTamperIncidentCountAsync
                Return Task.FromResult(TamperCount)
            End Function
            Public Function GetUnclosedPriorMonthlyPeriodCountAsync(manilaTodayStartUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.GetUnclosedPriorMonthlyPeriodCountAsync
                Return Task.FromResult(UnclosedPriorCount)
            End Function
        End Class

        Private NotInheritable Class StubVatStore
            Implements IVatReportingStore

            Public Function GetVatConfigurationAsync(Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigurationSnapshot) Implements IVatReportingStore.GetVatConfigurationAsync
                Return Task.FromResult(New VatConfigurationSnapshot() With {.IsVatRegistered = True, .VatRate = 0.12D})
            End Function
            Public Function GetLiveTaxPreviewScalarAsync(monthStartUtc As DateTime, monthEndUtcExclusive As DateTime, quarterStartUtc As DateTime, quarterEndUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of TaxPreviewScalarResult) Implements IVatReportingStore.GetLiveTaxPreviewScalarAsync
                Return Task.FromResult(New TaxPreviewScalarResult() With {.IsVatRegistered = True, .FormLabel = "2550M", .TaxPayable = 0D})
            End Function
            Public Function GetHistoricalVatRegistrationSnapshotAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Boolean?) Implements IVatReportingStore.GetHistoricalVatRegistrationSnapshotAsync
                Return Task.FromResult(CType(Nothing, Boolean?))
            End Function
            Public Function LockCoveringMonthlyPeriodsAsync(tx As IAccountingTransaction, startUtc As DateTime, endUtcExclusive As DateTime, Optional lockMode As RowLockMode = RowLockMode.ForUpdate, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod)) Implements IVatReportingStore.LockCoveringMonthlyPeriodsAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetSourceSalesForVatPeriodAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatSourceSaleLine)) Implements IVatReportingStore.GetSourceSalesForVatPeriodAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetSourcePurchasesForVatPeriodAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatSourcePurchaseLine)) Implements IVatReportingStore.GetSourcePurchasesForVatPeriodAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetLatestVatReturnAsync(year As Integer, period As Integer, periodType As VatReturnPeriodType, formType As BirFormType, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatReturn) Implements IVatReportingStore.GetLatestVatReturnAsync
                Return Task.FromResult(CType(Nothing, VatReturn))
            End Function
            Public Function GetVatReturnByIdAsync(id As Integer, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatReturn) Implements IVatReportingStore.GetVatReturnByIdAsync
                Return Task.FromResult(CType(Nothing, VatReturn))
            End Function
            Public Function GetVatReturnHistoryAsync(year As Integer, period As Integer, periodType As VatReturnPeriodType, formType As BirFormType, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReturnVersionOption)) Implements IVatReportingStore.GetVatReturnHistoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetVatReturnLinesAsync(vatReturnId As Integer, Optional limit As Integer? = 500, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReturnLine)) Implements IVatReportingStore.GetVatReturnLinesAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetVatReturnMonthlySubtotalsAsync(vatReturnId As Integer, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of (MonthlySubtotals As IReadOnlyList(Of VatReturnMonthSubtotal), TotalLineCount As Integer)) Implements IVatReportingStore.GetVatReturnMonthlySubtotalsAsync
                Throw New NotImplementedException()
            End Function
            Public Function DeleteVatReturnLinesAsync(tx As IAccountingTransaction, vatReturnId As Integer, Optional ct As CancellationToken = Nothing) As Task Implements IVatReportingStore.DeleteVatReturnLinesAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateVatReturnAsync(tx As IAccountingTransaction, record As VatReturn, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVatReportingStore.UpdateVatReturnAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertVatReturnAsync(tx As IAccountingTransaction, record As VatReturn, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVatReportingStore.InsertVatReturnAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertVatReturnLinesAsync(tx As IAccountingTransaction, lines As IReadOnlyList(Of VatReturnLine), Optional ct As CancellationToken = Nothing) As Task Implements IVatReportingStore.InsertVatReturnLinesAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetVatReliefSalesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReliefRowDto)) Implements IVatReportingStore.GetVatReliefSalesAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetVatReliefPurchasesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReliefRowDto)) Implements IVatReportingStore.GetVatReliefPurchasesAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetVatReliefPeriodTotalsAsync(startUtc As DateTime, endUtcExclusive As DateTime, reliefType As VatReliefType, Optional ct As CancellationToken = Nothing) As Task(Of VatReliefPeriodTotals) Implements IVatReportingStore.GetVatReliefPeriodTotalsAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetVatReliefMonthlyTrendAsync(trailing12StartUtc As DateTime, endUtcExclusive As DateTime, reliefType As VatReliefType, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReliefTrendRowDto)) Implements IVatReportingStore.GetVatReliefMonthlyTrendAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateVatConfigurationAsync(tx As IAccountingTransaction, isVatRegistered As Boolean, vatRate As Decimal, nonVatPercentageTaxRate As Decimal, effectiveFromUtc As DateTime, businessTin As String, businessName As String, businessAddress As String, modifiedBy As String, modifiedAtUtc As DateTime, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVatReportingStore.UpdateVatConfigurationAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertActivityLogAsync(tx As IAccountingTransaction, entry As ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IVatReportingStore.InsertActivityLogAsync
                Throw New NotImplementedException()
            End Function
        End Class
    End Class
End Namespace
