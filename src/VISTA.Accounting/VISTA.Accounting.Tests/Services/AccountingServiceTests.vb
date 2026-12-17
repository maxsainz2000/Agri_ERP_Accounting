Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Reflection
Imports System.Threading
Imports MySqlConnector
Imports VISTA.Accounting.Calculators
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Repositories
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports Xunit

Namespace Services
    <CollectionDefinition("SessionContext")>
    Public Class SessionContextCollection
    End Class

    <Collection("SessionContext")>
    Public Class AccountingServiceTests
        Implements IDisposable

        Public Sub New()
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Private Shared Sub SignInAs(role As UserRole, Optional userId As Integer = 7, Optional username As String = "accountant")
            SessionContext.InitializeSession(userId, username, role, PermissionCodes.AllCodes)
        End Sub

        Friend NotInheritable Class FakeTx
            Implements IAccountingTransaction

            Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
                Return ValueTask.CompletedTask
            End Function
        End Class

        Friend NotInheritable Class FakeTxRunner
            Implements IAccountingTransactionRunner

            Public Function RunInTransactionAsync(Of T)(work As Func(Of IAccountingTransaction, CancellationToken, Task(Of T)), Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IAccountingTransactionRunner.RunInTransactionAsync
                Return work(New FakeTx(), ct)
            End Function

            Public Function RunInTransactionAsync(work As Func(Of IAccountingTransaction, CancellationToken, Task), Optional ct As CancellationToken = Nothing) As Task Implements IAccountingTransactionRunner.RunInTransactionAsync
                Return work(New FakeTx(), ct)
            End Function
        End Class

        Friend NotInheritable Class FakeLedgerStore
            Implements ILedgerAndPeriodStore

            Public Property PeriodOpen As Boolean = True
            Public Property PeriodToClose As FinancialPeriod = New FinancialPeriod() With {
                .Id = 1,
                .PeriodType = "Monthly",
                .StartDate = AccountingDateNormalization.GetManilaMonthBoundsUtc(2026, 11).StartUtc,
                .EndDate = AccountingDateNormalization.GetManilaMonthBoundsUtc(2026, 11).EndUtcExclusive,
                .IsClosed = False,
                .RowVersion = 1UL
            }
            Public Property TamperIncidentCount As Integer = 0
            Public Property UnclosedPriorMonthlyCount As Integer = 0
            Public Property ThrowDuplicateOnInsertPeriod As Boolean = False
            Public Property CloseAffectedRows As Integer = 1

            Public Function GetOperationalSnapshotAsync(todayStartUtc As DateTime, todayEndUtcExclusive As DateTime, monthStartUtc As DateTime, monthEndUtcExclusive As DateTime, thirtyDaysAgoUtc As DateTime, yearStartUtc As DateTime, priorMonthStartUtc As DateTime, approachingApDueEndUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of OperationalSnapshot) Implements ILedgerAndPeriodStore.GetOperationalSnapshotAsync
                Return Task.FromResult(New OperationalSnapshot() With {.AsOfUtc = DateTime.UtcNow, .TodayGrossSales = 1500D, .MonthGrossSales = 5000D, .YtdGrossSales = 20000D, .TotalArBalance = 1200D, .UnpaidApBalance = 3000D})
            End Function

            Public Function GetSixMonthTrendAsync(manilaEndMonthStartUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SixMonthTrendPointDto)) Implements ILedgerAndPeriodStore.GetSixMonthTrendAsync
                Dim list As IReadOnlyList(Of SixMonthTrendPointDto) = New SixMonthTrendPointDto() {
                    New SixMonthTrendPointDto() With {.Year = 2026, .Month = 11, .PeriodLabel = "2026-11", .NetSalesExVat = 5000D, .TotalCOGS = 3500D, .GrossProfit = 1500D}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetTopProductsAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer = 5, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of TopProductSalesRowDto)) Implements ILedgerAndPeriodStore.GetTopProductsAsync
                Dim list As IReadOnlyList(Of TopProductSalesRowDto) = New TopProductSalesRowDto() {
                    New TopProductSalesRowDto() With {.ProductId = 1, .ProductName = "FERT-001", .QuantitySold = 2, .TotalRevenue = 2500D}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetIncomeStatementAggregatesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (Revenue As RevenueAggregateSnapshot, Expenses As ExpenseAggregateSnapshot, ProductMargins As IReadOnlyList(Of ProductMarginAggregateRow))) Implements ILedgerAndPeriodStore.GetIncomeStatementAggregatesAsync
                Dim rev As New RevenueAggregateSnapshot() With {.GrossSales = 2500D, .SalesDiscounts = 100D, .ReturnAndVoidReversals = 1776.80D, .TotalCOGS = 500D}
                Dim exp As New ExpenseAggregateSnapshot() With {.ShrinkageExpenses = 600D, .OperatingExpenses = 200D}
                Dim rows As IReadOnlyList(Of ProductMarginAggregateRow) = Array.Empty(Of ProductMarginAggregateRow)()
                Return Task.FromResult((rev, exp, rows))
            End Function

            Public Function GetSalesSummaryAggregatesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (Revenue As RevenueAggregateSnapshot, TxCount As Integer, PaymentBuckets As IReadOnlyList(Of PaymentBreakdownRowDto), TopProducts As IReadOnlyList(Of TopProductSalesRowDto))) Implements ILedgerAndPeriodStore.GetSalesSummaryAggregatesAsync
                Dim rev As New RevenueAggregateSnapshot() With {.GrossSales = 2000D, .TotalOutputVat = 200D}
                Dim buckets As IReadOnlyList(Of PaymentBreakdownRowDto) = New PaymentBreakdownRowDto() {
                    New PaymentBreakdownRowDto() With {.PaymentMethod = PaymentMethod.Cash, .PaymentMethodName = "Cash", .TransactionCount = 2, .TotalAmount = 2000D, .PercentageShare = 100D}
                }
                Dim top As IReadOnlyList(Of TopProductSalesRowDto) = Array.Empty(Of TopProductSalesRowDto)()
                Return Task.FromResult((rev, 2, buckets, top))
            End Function

            Public Function GetExpenseRecordsAsync(startUtc As DateTime, endUtcExclusive As DateTime, categoryFilter As ExpenseCategoryFilter, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpenseRecord)) Implements ILedgerAndPeriodStore.GetExpenseRecordsAsync
                Dim list As IReadOnlyList(Of ExpenseRecord) = New ExpenseRecord() {
                    New ExpenseRecord() With {.Id = 1, .Category = "Operating", .Amount = 200D}
                }
                Return Task.FromResult(list)
            End Function

            Public Function IsManilaPeriodOpenAsync(tx As IAccountingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements ILedgerAndPeriodStore.IsManilaPeriodOpenAsync
                Return Task.FromResult(PeriodOpen)
            End Function

            Public Function InsertOperatingExpenseAsync(tx As IAccountingTransaction, expense As ExpenseRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.InsertOperatingExpenseAsync
                Return Task.FromResult(10)
            End Function

            Public Function GetFinancialPeriodsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod)) Implements ILedgerAndPeriodStore.GetFinancialPeriodsAsync
                Dim list As IReadOnlyList(Of FinancialPeriod) = New FinancialPeriod() {PeriodToClose}
                Return Task.FromResult(list)
            End Function

            Public Function GetFinancialPeriodByIdAsync(id As Integer, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of FinancialPeriod) Implements ILedgerAndPeriodStore.GetFinancialPeriodByIdAsync
                Return Task.FromResult(PeriodToClose)
            End Function

            Public Function InsertFinancialPeriodAsync(tx As IAccountingTransaction, period As FinancialPeriod, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.InsertFinancialPeriodAsync
                If ThrowDuplicateOnInsertPeriod Then Throw New InvalidOperationException("Duplicate period")
                Return Task.FromResult(61)
            End Function

            Public Function CloseFinancialPeriodAsync(tx As IAccountingTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.CloseFinancialPeriodAsync
                If CloseAffectedRows = 0 OrElse PeriodToClose Is Nothing OrElse PeriodToClose.RowVersion <> expectedRowVersion Then
                    Return Task.FromResult(0)
                End If
                PeriodToClose.IsClosed = True
                PeriodToClose.RowVersion += 1UL
                Return Task.FromResult(CloseAffectedRows)
            End Function

            Public Function GetTamperIncidentCountAsync(Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.GetTamperIncidentCountAsync
                Return Task.FromResult(TamperIncidentCount)
            End Function

            Public Function GetUnclosedPriorMonthlyPeriodCountAsync(manilaTodayStartUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.GetUnclosedPriorMonthlyPeriodCountAsync
                Return Task.FromResult(UnclosedPriorMonthlyCount)
            End Function
        End Class

        Friend NotInheritable Class FakeVatStore
            Implements IVatReportingStore

            Public Property Config As VatConfigurationSnapshot = New VatConfigurationSnapshot() With {.Id = 1, .IsVatRegistered = True, .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D, .EffectiveFrom = New DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)}
            Public Property CoveringPeriodCount As Integer = 1
            Public Property CoveringPeriodsClosed As Boolean = False
            Public Property LastPeriodLockMode As RowLockMode
            Public Property ExistingReturn As VatReturn
            Public Property ReturnById As VatReturn
            Public Property HistoricalSnapshot As Boolean?
            Public Property UpdateAffectedRows As Integer = 1
            Public Property ThrowDuplicateOnInsertReturn As Boolean
            Public Property SourceSalesOverride As IReadOnlyList(Of VatSourceSaleLine)
            Public Property SourcePurchasesOverride As IReadOnlyList(Of VatSourcePurchaseLine)
            Public Property InsertedLines As New List(Of VatReturnLine)()

            Public Function GetVatConfigurationAsync(Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigurationSnapshot) Implements IVatReportingStore.GetVatConfigurationAsync
                Return Task.FromResult(Config)
            End Function

            Public Function GetLiveTaxPreviewScalarAsync(monthStartUtc As DateTime, monthEndUtcExclusive As DateTime, quarterStartUtc As DateTime, quarterEndUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of TaxPreviewScalarResult) Implements IVatReportingStore.GetLiveTaxPreviewScalarAsync
                If Config Is Nothing Then Throw New InvalidOperationException("Missing Pos_VatConfiguration")
                Return Task.FromResult(New TaxPreviewScalarResult() With {.IsVatRegistered = Config.IsVatRegistered, .FormLabel = If(Config.IsVatRegistered, "2550M", "2551Q"), .TaxPayable = 120D})
            End Function

            Public Function GetHistoricalVatRegistrationSnapshotAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Boolean?) Implements IVatReportingStore.GetHistoricalVatRegistrationSnapshotAsync
                Return Task.FromResult(HistoricalSnapshot)
            End Function

            Public Function LockCoveringMonthlyPeriodsAsync(tx As IAccountingTransaction, startUtc As DateTime, endUtcExclusive As DateTime, Optional lockMode As RowLockMode = RowLockMode.ForUpdate, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod)) Implements IVatReportingStore.LockCoveringMonthlyPeriodsAsync
                LastPeriodLockMode = lockMode
                Dim list As New List(Of FinancialPeriod)()
                For i As Integer = 1 To CoveringPeriodCount
                    list.Add(New FinancialPeriod() With {
                        .Id = i,
                        .StartDate = startUtc.AddMonths(i - 1),
                        .EndDate = startUtc.AddMonths(i),
                        .IsClosed = CoveringPeriodsClosed
                    })
                Next
                Return Task.FromResult(Of IReadOnlyList(Of FinancialPeriod))(list)
            End Function

            Public Function GetSourceSalesForVatPeriodAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatSourceSaleLine)) Implements IVatReportingStore.GetSourceSalesForVatPeriodAsync
                If SourceSalesOverride IsNot Nothing Then Return Task.FromResult(SourceSalesOverride)
                Dim list As IReadOnlyList(Of VatSourceSaleLine) = New VatSourceSaleLine() {
                    New VatSourceSaleLine() With {.SourceRowId = 1, .TransactionDate = New DateTime(2026, 11, 2, 2, 0, 0, DateTimeKind.Utc), .Treatment = If(Config IsNot Nothing AndAlso Config.IsVatRegistered, VatTreatment.Vatable, VatTreatment.Exempt), .VatableAmount = 1000D, .OutputVat = If(Config IsNot Nothing AndAlso Config.IsVatRegistered, 120D, 0D), .NetAmount = 1120D}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetSourcePurchasesForVatPeriodAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatSourcePurchaseLine)) Implements IVatReportingStore.GetSourcePurchasesForVatPeriodAsync
                If SourcePurchasesOverride IsNot Nothing Then Return Task.FromResult(SourcePurchasesOverride)
                Dim list As IReadOnlyList(Of VatSourcePurchaseLine) = New VatSourcePurchaseLine() {
                    New VatSourcePurchaseLine() With {.SourceRowId = 2, .TransactionDate = New DateTime(2026, 11, 2, 2, 0, 0, DateTimeKind.Utc), .VatClassification = VatTreatment.Vatable, .QuantityReceived = 1, .UnitCost = 500D, .VatableSales = 500D, .VatAmount = 60D}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetLatestVatReturnAsync(year As Integer, period As Integer, periodType As VatReturnPeriodType, formType As BirFormType, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatReturn) Implements IVatReportingStore.GetLatestVatReturnAsync
                Return Task.FromResult(ExistingReturn)
            End Function

            Public Function GetVatReturnByIdAsync(id As Integer, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatReturn) Implements IVatReportingStore.GetVatReturnByIdAsync
                Return Task.FromResult(ReturnById)
            End Function

            Public Function GetVatReturnHistoryAsync(year As Integer, period As Integer, periodType As VatReturnPeriodType, formType As BirFormType, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReturnVersionOption)) Implements IVatReportingStore.GetVatReturnHistoryAsync
                Dim list As IReadOnlyList(Of VatReturnVersionOption) = Array.Empty(Of VatReturnVersionOption)()
                Return Task.FromResult(list)
            End Function

            Public Function GetVatReturnLinesAsync(vatReturnId As Integer, Optional limit As Integer? = 500, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReturnLine)) Implements IVatReportingStore.GetVatReturnLinesAsync
                Dim list As IReadOnlyList(Of VatReturnLine) = InsertedLines
                Return Task.FromResult(list)
            End Function

            Public Function GetVatReturnMonthlySubtotalsAsync(vatReturnId As Integer, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of (MonthlySubtotals As IReadOnlyList(Of VatReturnMonthSubtotal), TotalLineCount As Integer)) Implements IVatReportingStore.GetVatReturnMonthlySubtotalsAsync
                Dim subs As IReadOnlyList(Of VatReturnMonthSubtotal) = New VatReturnMonthSubtotal() {New VatReturnMonthSubtotal() With {.MonthNumber = 1}}
                Return Task.FromResult((subs, InsertedLines.Count))
            End Function

            Public Function DeleteVatReturnLinesAsync(tx As IAccountingTransaction, vatReturnId As Integer, Optional ct As CancellationToken = Nothing) As Task Implements IVatReportingStore.DeleteVatReturnLinesAsync
                InsertedLines.Clear()
                Return Task.CompletedTask
            End Function

            Public Function UpdateVatReturnAsync(tx As IAccountingTransaction, record As VatReturn, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVatReportingStore.UpdateVatReturnAsync
                Return Task.FromResult(UpdateAffectedRows)
            End Function

            Public Function InsertVatReturnAsync(tx As IAccountingTransaction, record As VatReturn, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVatReportingStore.InsertVatReturnAsync
                If ThrowDuplicateOnInsertReturn Then
                    Throw CreateDuplicateKeyMySqlException()
                End If
                Return Task.FromResult(99)
            End Function

            Private Shared Function CreateDuplicateKeyMySqlException() As MySqlException
                For Each ctor As ConstructorInfo In GetType(MySqlException).GetConstructors(BindingFlags.Instance Or BindingFlags.NonPublic Or BindingFlags.Public)
                    Dim ps = ctor.GetParameters()
                    If ps.Length = 3 AndAlso ps(0).ParameterType = GetType(MySqlErrorCode) AndAlso ps(1).ParameterType = GetType(String) AndAlso ps(2).ParameterType = GetType(String) Then
                        Return DirectCast(ctor.Invoke(New Object() {MySqlErrorCode.DuplicateKeyEntry, "23000", "Duplicate entry"}), MySqlException)
                    End If
                    If ps.Length = 2 AndAlso ps(0).ParameterType = GetType(MySqlErrorCode) AndAlso ps(1).ParameterType = GetType(String) Then
                        Return DirectCast(ctor.Invoke(New Object() {MySqlErrorCode.DuplicateKeyEntry, "Duplicate entry"}), MySqlException)
                    End If
                Next
                Throw New InvalidOperationException("No matching MySqlException constructor found.")
            End Function

            Public Function InsertVatReturnLinesAsync(tx As IAccountingTransaction, lines As IReadOnlyList(Of VatReturnLine), Optional ct As CancellationToken = Nothing) As Task Implements IVatReportingStore.InsertVatReturnLinesAsync
                InsertedLines.AddRange(lines)
                Return Task.CompletedTask
            End Function

            Public Function GetVatReliefSalesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReliefRowDto)) Implements IVatReportingStore.GetVatReliefSalesAsync
                Dim list As IReadOnlyList(Of VatReliefRowDto) = New VatReliefRowDto() {New VatReliefRowDto() With {.ReferenceNumber = "OR-1"}}
                Return Task.FromResult(list)
            End Function

            Public Function GetVatReliefPurchasesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReliefRowDto)) Implements IVatReportingStore.GetVatReliefPurchasesAsync
                Dim list As IReadOnlyList(Of VatReliefRowDto) = New VatReliefRowDto() {New VatReliefRowDto() With {.ReferenceNumber = "GR-1"}}
                Return Task.FromResult(list)
            End Function

            Public Function GetVatReliefPeriodTotalsAsync(startUtc As DateTime, endUtcExclusive As DateTime, reliefType As VatReliefType, Optional ct As CancellationToken = Nothing) As Task(Of VatReliefPeriodTotals) Implements IVatReportingStore.GetVatReliefPeriodTotalsAsync
                Return Task.FromResult(New VatReliefPeriodTotals() With {.TotalRecordCount = 1, .TotalVatableAmount = 1000D, .TotalVatAmount = 120D})
            End Function

            Public Function GetVatReliefMonthlyTrendAsync(trailing12StartUtc As DateTime, endUtcExclusive As DateTime, reliefType As VatReliefType, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReliefTrendRowDto)) Implements IVatReportingStore.GetVatReliefMonthlyTrendAsync
                Dim list As IReadOnlyList(Of VatReliefTrendRowDto) = Array.Empty(Of VatReliefTrendRowDto)()
                Return Task.FromResult(list)
            End Function

            Public Property VatUpdateAffectedRows As Integer = 1
            Public ReadOnly Property VatActivityLogs As New List(Of ActivityLogEntry)()

            Public Function UpdateVatConfigurationAsync(tx As IAccountingTransaction, isVatRegistered As Boolean, vatRate As Decimal, nonVatPercentageTaxRate As Decimal, effectiveFromUtc As DateTime, businessTin As String, businessName As String, businessAddress As String, modifiedBy As String, modifiedAtUtc As DateTime, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVatReportingStore.UpdateVatConfigurationAsync
                If VatUpdateAffectedRows = 1 Then
                    Config = New VatConfigurationSnapshot() With {
                        .Id = 1,
                        .IsVatRegistered = isVatRegistered,
                        .VatRate = vatRate,
                        .NonVatPercentageTaxRate = nonVatPercentageTaxRate,
                        .EffectiveFrom = effectiveFromUtc,
                        .BusinessTIN = businessTin,
                        .BusinessName = businessName,
                        .BusinessAddress = businessAddress,
                        .RowVersion = expectedRowVersion + 1UL
                    }
                End If
                Return Task.FromResult(VatUpdateAffectedRows)
            End Function

            Public Function InsertActivityLogAsync(tx As IAccountingTransaction, entry As ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IVatReportingStore.InsertActivityLogAsync
                VatActivityLogs.Add(entry)
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class FakeTamperStore
            Implements ITamperAuditStore

            Public Property Span As (MinId As Long, MaxId As Long)? = (1L, 4L)
            Public Property PredecessorHash As String = New String("0"c, 64)
            Public Property Chunks As New List(Of ReceiptChainRow)()
            Public Property ExistingKeys As New HashSet(Of (ReceiptId As Long, TamperKind As String, ExpectedValue As String, ActualValue As String))()
            Public Property LoggedEntries As New List(Of TamperAuditLogEntry)()

            Public Function GetReceiptSpanAsync(Optional startUtc As DateTime? = Nothing, Optional endUtcExclusive As DateTime? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of (MinId As Long, MaxId As Long)?) Implements ITamperAuditStore.GetReceiptSpanAsync
                Return Task.FromResult(Span)
            End Function

            Public Function GetPredecessorIntegrityHashAsync(firstReceiptId As Long, Optional ct As CancellationToken = Nothing) As Task(Of String) Implements ITamperAuditStore.GetPredecessorIntegrityHashAsync
                Return Task.FromResult(PredecessorHash)
            End Function

            Public Function GetReceiptChainChunkAsync(afterReceiptId As Long, maxReceiptId As Long, pageSize As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReceiptChainRow)) Implements ITamperAuditStore.GetReceiptChainChunkAsync
                Dim slice As IReadOnlyList(Of ReceiptChainRow) = Chunks.Where(Function(r) r.ReceiptId > afterReceiptId AndAlso r.ReceiptId <= maxReceiptId).Take(pageSize).ToArray()
                Return Task.FromResult(slice)
            End Function

            Public Function GetExistingTamperKeysForSpanAsync(minReceiptId As Long, maxReceiptId As Long, Optional ct As CancellationToken = Nothing) As Task(Of HashSet(Of (ReceiptId As Long, TamperKind As String, ExpectedValue As String, ActualValue As String))) Implements ITamperAuditStore.GetExistingTamperKeysForSpanAsync
                Return Task.FromResult(ExistingKeys)
            End Function

            Public Function GetTamperAuditLogsAsync(Optional fromUtc As DateTime? = Nothing, Optional toUtcExclusive As DateTime? = Nothing, Optional tamperKind As String = Nothing, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of TamperAuditLogEntry)) Implements ITamperAuditStore.GetTamperAuditLogsAsync
                Dim list As IReadOnlyList(Of TamperAuditLogEntry) = LoggedEntries
                Return Task.FromResult(list)
            End Function

            Public Function InsertTamperAuditLogAutocommitAsync(entry As TamperAuditLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements ITamperAuditStore.InsertTamperAuditLogAutocommitAsync
                LoggedEntries.Add(entry)
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class FakeUserAdminStore
            Implements IUserAdministrationStore

            Public Property AffectedRows As Integer = 1
            Public ReadOnly ActivityLogs As New List(Of ActivityLogEntry)()
            Public Property Matrix As IReadOnlyList(Of RolePermissionMatrixRowDto) = New RolePermissionMatrixRowDto() {
                New RolePermissionMatrixRowDto() With {.PermissionId = 21, .PermissionCode = PermissionCodes.ACC_VIEW, .IsAllowed = True},
                New RolePermissionMatrixRowDto() With {.PermissionId = 23, .PermissionCode = PermissionCodes.ACC_EXPENSE_POST, .IsAllowed = False},
                New RolePermissionMatrixRowDto() With {.PermissionId = 27, .PermissionCode = PermissionCodes.SYS_USER_MANAGE, .IsAllowed = True},
                New RolePermissionMatrixRowDto() With {.PermissionId = 28, .PermissionCode = PermissionCodes.SYS_PERMISSION_MANAGE, .IsAllowed = True}
            }

            Public Function GetAllUsersAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of UserAccountSummaryDto)) Implements IUserAdministrationStore.GetAllUsersAsync
                Dim list As IReadOnlyList(Of UserAccountSummaryDto) = New UserAccountSummaryDto() {
                    New UserAccountSummaryDto() With {.Id = 3, .Username = "superadmin", .Role = UserRole.SuperAdmin, .IsActive = True, .RowVersion = 1UL}
                }
                Return Task.FromResult(list)
            End Function

            Public Function CreateUserAsync(request As SaveUserAccountRequest, passwordHash As String, Optional activityEntry As ActivityLogEntry = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IUserAdministrationStore.CreateUserAsync
                If activityEntry IsNot Nothing Then ActivityLogs.Add(activityEntry)
                Return Task.FromResult(10)
            End Function

            Public Function UpdateUserAsync(request As SaveUserAccountRequest, Optional activityEntry As ActivityLogEntry = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IUserAdministrationStore.UpdateUserAsync
                If activityEntry IsNot Nothing Then ActivityLogs.Add(activityEntry)
                Return Task.FromResult(AffectedRows)
            End Function

            Public Function ResetUserPasswordAsync(userId As Integer, expectedRowVersion As ULong, newPasswordHash As String, forcePasswordChange As Boolean, Optional activityEntry As ActivityLogEntry = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IUserAdministrationStore.ResetUserPasswordAsync
                If activityEntry IsNot Nothing Then ActivityLogs.Add(activityEntry)
                Return Task.FromResult(AffectedRows)
            End Function

            Public Function UnlockUserAsync(userId As Integer, expectedRowVersion As ULong, Optional activityEntry As ActivityLogEntry = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IUserAdministrationStore.UnlockUserAsync
                If activityEntry IsNot Nothing Then ActivityLogs.Add(activityEntry)
                Return Task.FromResult(AffectedRows)
            End Function

            Public Function GetRolePermissionsMatrixAsync(role As UserRole, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RolePermissionMatrixRowDto)) Implements IUserAdministrationStore.GetRolePermissionsMatrixAsync
                Return Task.FromResult(Matrix)
            End Function

            Public Function UpsertRolePermissionsAsync(role As UserRole, grants As IReadOnlyDictionary(Of Integer, Boolean), modifiedBy As String, Optional activityEntry As ActivityLogEntry = Nothing, Optional ct As CancellationToken = Nothing) As Task Implements IUserAdministrationStore.UpsertRolePermissionsAsync
                If activityEntry IsNot Nothing Then ActivityLogs.Add(activityEntry)
                Return Task.CompletedTask
            End Function
        End Class

        Private Shared Function CreatePopulatedFakeGlStore() As GeneralLedgerAndStatementsTests.FakeGeneralLedgerStore
            Dim glStore As New GeneralLedgerAndStatementsTests.FakeGeneralLedgerStore()
            glStore.ActivityRows.AddRange({
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.SalesRevenue, .EntryType = JournalEntryType.Operational, .TotalCredit = 623.20D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.CostOfGoodsSold, .EntryType = JournalEntryType.Operational, .TotalDebit = 500.00D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.ShrinkageExpense, .EntryType = JournalEntryType.Operational, .TotalDebit = 600.00D},
                New GlAccountActivityRow() With {.AccountCode = GlAccountCodes.OperatingExpenses, .EntryType = JournalEntryType.Operational, .TotalDebit = 200.00D}
            })
            Return glStore
        End Function

        <Fact>
        Public Async Function FinancialDashboardService_EnforcesOwnerAndReadGuards_AndAggregatesKpis() As Task
            Dim ledger As New FakeLedgerStore()
            Dim vat As New FakeVatStore()
            Dim glStore = CreatePopulatedFakeGlStore()
            Dim svc As New FinancialDashboardService(ledger, vat, glStore)

            SignInAs(UserRole.Accountant)
            Await Assert.ThrowsAsync(Of UnauthorizedAccessException)(Function() svc.GetOwnerDashboardAsync())
            Dim overview = Await svc.GetFinancialOverviewAsync()
            Assert.Equal("2550M", overview.PreviewTaxFormLabel)
            Assert.Equal(120D, overview.PreviewTaxPayable)

            SignInAs(UserRole.Owner, 2, "owner")
            Dim ownerDto = Await svc.GetOwnerDashboardAsync()
            Assert.Equal(1500D, ownerDto.TodayGrossSales)
            Assert.Equal(-676.80D, ownerDto.MonthNetIncome)
            Assert.Contains(ownerDto.Alerts, Function(a) a.Category = "UnfiledTaxReturn" AndAlso a.Message.Contains("120.00"))

            ' 2551Q live scalar preview
            vat.Config.IsVatRegistered = False
            Dim nonVatOverview = Await svc.GetFinancialOverviewAsync()
            Assert.Equal("2551Q", nonVatOverview.PreviewTaxFormLabel)
            Assert.False(nonVatOverview.IsVatRegistered)
            vat.Config.IsVatRegistered = True

            ' ACC_VIEW and ACC_OWNER_DASHBOARD permission revocations
            SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, Array.Empty(Of String)())
            Await Assert.ThrowsAsync(Of UnauthorizedAccessException)(Function() svc.GetFinancialOverviewAsync())
            SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.ACC_VIEW})
            Await Assert.ThrowsAsync(Of UnauthorizedAccessException)(Function() svc.GetOwnerDashboardAsync())

            vat.Config = Nothing
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.GetFinancialOverviewAsync())
        End Function

        <Fact>
        Public Async Function IncomeStatementService_HandlesScopesValidationsAndPeriodConcurrency() As Task
            Dim ledger As New FakeLedgerStore()
            Dim glStore = CreatePopulatedFakeGlStore()
            Dim svc As New IncomeStatementService(New FakeTxRunner(), ledger, glStore)

            For Each blockedRole As UserRole In {UserRole.ProcurementClerk, UserRole.InventoryClerk, UserRole.Cashier}
                SignInAs(blockedRole, 99, blockedRole.ToString())
                Await Assert.ThrowsAsync(Of UnauthorizedAccessException)(Function() svc.GetAvailableFiscalYearsAsync())
                Await Assert.ThrowsAsync(Of UnauthorizedAccessException)(Function() svc.GetIncomeStatementAsync(ReportPeriodScope.Monthly, 2026, 11))
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {.RecordDateManila = New Date(2026, 11, 1), .Amount = 10D, .Description = "Test"}))
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.CreateFinancialPeriodAsync(New CreateFinancialPeriodRequest() With {.Year = 2031, .Month = 1}))
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.CloseFinancialPeriodAsync(New CloseFinancialPeriodRequest() With {.PeriodId = 1, .ExpectedRowVersion = 1UL}))
            Next

            SignInAs(UserRole.Owner, 2, "owner")
            Dim fiscalYears = Await svc.GetAvailableFiscalYearsAsync()
            Assert.NotEmpty(fiscalYears)
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {.RecordDateManila = New Date(2026, 11, 1), .Amount = 10D, .Description = "Owner"}))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.CreateFinancialPeriodAsync(New CreateFinancialPeriodRequest() With {.Year = 2031, .Month = 1}))
            Dim annual = Await svc.GetIncomeStatementAsync(ReportPeriodScope.Annual, 2026, 99)
            Assert.Equal("2026 (PHT)", annual.PeriodLabel)
            Dim qtr = Await svc.GetIncomeStatementAsync(ReportPeriodScope.Quarterly, 2026, 4)
            Assert.Equal("2026-Q4 (PHT)", qtr.PeriodLabel)
            Dim dailySales = Await svc.GetSalesSummaryAsync(SalesSummaryRangeMode.Daily, New Date(2026, 11, 2))
            Assert.Equal(1000D, dailySales.AverageTicket)
            Dim weeklySales = Await svc.GetSalesSummaryAsync(SalesSummaryRangeMode.Weekly, New Date(2026, 11, 4))
            Assert.Contains("2026-11-02 to 2026-11-08", weeklySales.PeriodLabel)
            Dim monthlySales = Await svc.GetSalesSummaryAsync(SalesSummaryRangeMode.Monthly, New Date(2026, 11, 4))
            Assert.Equal("2026-11 (PHT)", monthlySales.PeriodLabel)
            Dim customSales = Await svc.GetSalesSummaryAsync(SalesSummaryRangeMode.Custom, Date.Today, New Date(2026, 11, 1), New Date(2026, 11, 5))
            Assert.Equal("2026-11-01 to 2026-11-05 (PHT)", customSales.PeriodLabel)
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.GetSalesSummaryAsync(SalesSummaryRangeMode.Custom, Date.Today, Nothing, Nothing))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.GetSalesSummaryAsync(SalesSummaryRangeMode.Custom, Date.Today, New Date(2026, 11, 10), New Date(2026, 11, 1)))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.GetSalesSummaryAsync(CType(99, SalesSummaryRangeMode), Date.Today))

            Assert.Single(Await svc.GetExpenseRecordsAsync(ReportPeriodScope.Monthly, 2026, 11, ExpenseCategoryFilter.Operating))
            Assert.Single(Await svc.GetFinancialPeriodsAsync())
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.CloseFinancialPeriodAsync(New CloseFinancialPeriodRequest() With {.PeriodId = 1, .ExpectedRowVersion = 1UL}))

            SignInAs(UserRole.Accountant)
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {.RecordDateManila = New Date(2026, 11, 1), .Amount = 0D, .Description = "Zero"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {.RecordDateManila = New Date(2026, 11, 1), .Amount = -5D, .Description = "Negative"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {.RecordDateManila = New Date(2026, 11, 1), .Amount = 10.123D, .Description = "Bad scale"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {.RecordDateManila = New Date(2026, 11, 1), .Amount = 10D, .Description = "   "}))

            glStore.OpenPeriodId = Nothing
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {.RecordDateManila = New Date(2026, 11, 1), .Amount = 10D, .Description = "Closed"}))
            glStore.OpenPeriodId = 11
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {.RecordDateManila = New Date(2026, 11, 1), .Amount = 10D, .Description = "Bad Tender", .PaymentMethod = PaymentMethod.Credit}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {.RecordDateManila = New Date(2026, 11, 1), .Amount = 10D, .Description = "Bad Acct", .ExpenseAccountCode = GlAccountCodes.CostOfGoodsSold}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {.RecordDateManila = New Date(2026, 11, 1), .Amount = 10D, .Description = "Inactive", .ExpenseAccountCode = "6099"}))
            Dim draftsBefore As Integer = glStore.PostedDrafts.Count
            Assert.Equal(10, Await svc.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {.RecordDateManila = New Date(2026, 11, 1), .Amount = 200D, .Description = "Electric"}))
            Assert.Equal(10, Await svc.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {.RecordDateManila = New Date(2026, 11, 1), .Amount = 100D, .Description = "Bank", .PaymentMethod = PaymentMethod.BankTransfer}))
            Assert.Equal(10, Await svc.RecordOperatingExpenseAsync(New RecordOperatingExpenseRequest() With {.RecordDateManila = New Date(2026, 11, 1), .Amount = 50D, .Description = "GCash", .PaymentMethod = PaymentMethod.GCash}))
            Assert.Equal(draftsBefore + 3, glStore.PostedDrafts.Count)
            Assert.Contains(glStore.PostedDrafts(draftsBefore).Lines, Function(l) l.AccountCode = GlAccountCodes.OperatingExpenses AndAlso l.Debit = 200D)
            Assert.Contains(glStore.PostedDrafts(draftsBefore).Lines, Function(l) l.AccountCode = GlAccountCodes.CashOnHand AndAlso l.Credit = 200D)
            Assert.Contains(glStore.PostedDrafts(draftsBefore + 1).Lines, Function(l) l.AccountCode = GlAccountCodes.OperatingExpenses AndAlso l.Debit = 100D)
            Assert.Contains(glStore.PostedDrafts(draftsBefore + 1).Lines, Function(l) l.AccountCode = GlAccountCodes.CashInBank AndAlso l.Credit = 100D)
            Assert.Contains(glStore.PostedDrafts(draftsBefore + 2).Lines, Function(l) l.AccountCode = GlAccountCodes.OperatingExpenses AndAlso l.Debit = 50D)
            Assert.Contains(glStore.PostedDrafts(draftsBefore + 2).Lines, Function(l) l.AccountCode = GlAccountCodes.EWalletClearing AndAlso l.Credit = 50D)

            Dim createdPeriod = Await svc.CreateFinancialPeriodAsync(New CreateFinancialPeriodRequest() With {.Year = 2031, .Month = 1})
            Assert.Equal(61, createdPeriod.Id)
            ledger.ThrowDuplicateOnInsertPeriod = True
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.CreateFinancialPeriodAsync(New CreateFinancialPeriodRequest() With {.Year = 2031, .Month = 1}))
            ledger.ThrowDuplicateOnInsertPeriod = False

            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.CloseFinancialPeriodAsync(New CloseFinancialPeriodRequest() With {.PeriodId = 1, .ExpectedRowVersion = 99UL}))
            ledger.CloseAffectedRows = 0
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.CloseFinancialPeriodAsync(New CloseFinancialPeriodRequest() With {.PeriodId = 1, .ExpectedRowVersion = 1UL}))
            ledger.CloseAffectedRows = 1
            Dim closed = Await svc.CloseFinancialPeriodAsync(New CloseFinancialPeriodRequest() With {.PeriodId = 1, .ExpectedRowVersion = 1UL})
            Assert.True(closed.IsClosed)
            ' Stale RowVersion on already-closed period must still throw ConcurrencyConflictException before InvalidOperationException
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.CloseFinancialPeriodAsync(New CloseFinancialPeriodRequest() With {.PeriodId = 1, .ExpectedRowVersion = 1UL}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.CloseFinancialPeriodAsync(New CloseFinancialPeriodRequest() With {.PeriodId = 1, .ExpectedRowVersion = 2UL}))
            ledger.PeriodToClose = Nothing
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.CloseFinancialPeriodAsync(New CloseFinancialPeriodRequest() With {.PeriodId = 999, .ExpectedRowVersion = 1UL}))
        End Function

        <Fact>
        Public Async Function VatReportingService_EnforcesLockModesHistoricalSnapshotsAndAmendments() As Task
            Dim vatStore As New FakeVatStore()
            Dim glStore As New GeneralLedgerAndStatementsTests.FakeGeneralLedgerStore()
            Dim svc As New VatReportingService(New FakeTxRunner(), vatStore, glStore)

            SignInAs(UserRole.Accountant)
            Dim availableYears = Await svc.GetAvailableFiscalYearsAsync()
            Assert.NotEmpty(availableYears)
            Dim preview = Await svc.PreviewReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 11, .FormType = BirFormType.Form2550M}, includeLines:=False)
            Assert.Empty(preview.Lines)
            Assert.Equal(60D, preview.VatPayable)

            ' ResolveReturnPeriod branches (Nothing, undefined enum, quarterly 2550Q)
            Await Assert.ThrowsAsync(Of ArgumentNullException)(Function() svc.PreviewReturnAsync(Nothing))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.PreviewReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 1, .FormType = CType(99, BirFormType)}))
            Dim qtrPreview = Await svc.PreviewReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 4, .FormType = BirFormType.Form2550Q}, includeLines:=True)
            Assert.Equal(VatReturnPeriodType.Quarterly, qtrPreview.PeriodType)

            vatStore.ReturnById = Nothing
            Assert.Null(Await svc.GetReturnWithLinesAsync(999))
            Assert.Empty(Await svc.GetReturnHistoryAsync(2026, 11, BirFormType.Form2550M))

            ' Historical pre-EffectiveFrom snapshot check
            vatStore.Config.EffectiveFrom = New DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            vatStore.HistoricalSnapshot = True
            Dim histPreview = Await svc.PreviewReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 11, .FormType = BirFormType.Form2550M}, includeLines:=True)
            Assert.NotEmpty(histPreview.Lines)
            vatStore.Config.EffectiveFrom = New DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)

            ' Role/write-guard checks across Roles 4-6 & Owner
            For Each blockedRole As UserRole In {UserRole.ProcurementClerk, UserRole.InventoryClerk, UserRole.Cashier, UserRole.Owner}
                SignInAs(blockedRole, 99, blockedRole.ToString())
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 11, .FormType = BirFormType.Form2550M}))
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.FileReturnAsync(New FileVatReturnRequest() With {.VatReturnId = 5, .ExpectedRowVersion = 1UL}))
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.AmendReturnAsync(New AmendVatReturnRequest() With {.SourceVatReturnId = 5}))
            Next

            SignInAs(UserRole.Accountant)
            ' Missing covering period rejection
            vatStore.CoveringPeriodCount = 0
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 11, .FormType = BirFormType.Form2550M}))
            vatStore.CoveringPeriodCount = 1

            ' Error 1062 -> ConcurrencyConflictException on GenerateReturnAsync
            vatStore.ThrowDuplicateOnInsertReturn = True
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 11, .FormType = BirFormType.Form2550M}))
            vatStore.ThrowDuplicateOnInsertReturn = False

            Dim generated = Await svc.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 11, .FormType = BirFormType.Form2550M})
            Assert.Equal(RowLockMode.Share, vatStore.LastPeriodLockMode)
            Assert.Equal(VatFilingStatus.Generated, generated.FilingStatus)

            vatStore.ReturnById = generated
            Dim withLines = Await svc.GetReturnWithLinesAsync(generated.Id)
            Assert.NotNull(withLines)

            ' In-place regeneration
            vatStore.ExistingReturn = New VatReturn() With {.Id = 5, .Year = 2026, .Period = 11, .FormType = BirFormType.Form2550M, .FilingStatus = VatFilingStatus.Generated, .RowVersion = 1UL, .CreatedBy = "accountant", .CreatedAt = DateTime.UtcNow}
            Dim regen = Await svc.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 11, .FormType = BirFormType.Form2550M})
            Assert.Equal(5, regen.Id)
            Assert.Equal(2UL, regen.RowVersion)

            ' File return + TOCTOU live recomputation + FilingStatus >= 2 rejection
            vatStore.ReturnById = Nothing
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.FileReturnAsync(New FileVatReturnRequest() With {.VatReturnId = 5, .ExpectedRowVersion = 2UL}))
            vatStore.ReturnById = regen
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.FileReturnAsync(New FileVatReturnRequest() With {.VatReturnId = 5, .ExpectedRowVersion = 99UL}))
            regen.TotalOutputVat = 9999D ' Stale snapshot overwritten by live TOCTOU recomputation
            Dim filed = Await svc.FileReturnAsync(New FileVatReturnRequest() With {.VatReturnId = 5, .ExpectedRowVersion = 2UL})
            Assert.Equal(RowLockMode.ForUpdate, vatStore.LastPeriodLockMode)
            Assert.Equal(VatFilingStatus.Filed, filed.FilingStatus)
            Assert.Equal(120D, filed.TotalOutputVat)
            Assert.NotNull(filed.FiledAt)
            Assert.Equal("accountant", filed.FiledBy)

            ' Negative net TotalInputVat (RTV-heavy period) posts balanced clearing entry with DR 1150 InputVat
            vatStore.SourceSalesOverride = New VatSourceSaleLine() {
                New VatSourceSaleLine() With {.SourceRowId = 2, .TransactionDate = New DateTime(2026, 12, 5, 4, 0, 0, DateTimeKind.Utc), .Treatment = VatTreatment.Vatable, .VatableAmount = 500D, .OutputVat = 60D, .NetAmount = 560D}
            }
            vatStore.SourcePurchasesOverride = New VatSourcePurchaseLine() {
                New VatSourcePurchaseLine() With {.SourceTable = "Pur_VendorReturnLines", .SourceRowId = 77, .TransactionDate = New DateTime(2026, 12, 6, 4, 0, 0, DateTimeKind.Utc), .VatClassification = VatTreatment.Vatable, .QuantityReceived = -2, .UnitCost = 112D, .VatableSales = -200D, .VatAmount = -24D}
            }
            vatStore.ExistingReturn = Nothing
            Dim rtvPeriodGen = Await svc.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 12, .FormType = BirFormType.Form2550M})
            vatStore.ReturnById = rtvPeriodGen
            Dim rtvPeriodFiled = Await svc.FileReturnAsync(New FileVatReturnRequest() With {.VatReturnId = rtvPeriodGen.Id, .ExpectedRowVersion = rtvPeriodGen.RowVersion})
            Assert.Equal(-24D, rtvPeriodFiled.TotalInputVat)
            Assert.Equal(84D, rtvPeriodFiled.VatPayable)
            Dim lastJe = glStore.PostedDrafts.Last()
            Assert.Equal(lastJe.Lines.Sum(Function(l) l.Debit), lastJe.Lines.Sum(Function(l) l.Credit))
            Assert.Contains(lastJe.Lines, Function(l) l.AccountCode = GlAccountCodes.InputVat AndAlso l.Debit = 24D)
            vatStore.SourceSalesOverride = Nothing
            vatStore.SourcePurchasesOverride = Nothing

            ' FilingStatus >= 2 rejects GenerateReturnAsync and FileReturnAsync
            vatStore.ExistingReturn = filed
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.GenerateReturnAsync(New GenerateVatReturnRequest() With {.Year = 2026, .Period = 11, .FormType = BirFormType.Form2550M}))
            vatStore.ReturnById = filed
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.FileReturnAsync(New FileVatReturnRequest() With {.VatReturnId = 5, .ExpectedRowVersion = filed.RowVersion}))

            ' Amend return null pre-read, Error 1062 race, and regime-flip preservation
            vatStore.ReturnById = Nothing
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.AmendReturnAsync(New AmendVatReturnRequest() With {.SourceVatReturnId = 999}))
            vatStore.ReturnById = filed
            vatStore.ThrowDuplicateOnInsertReturn = True
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.AmendReturnAsync(New AmendVatReturnRequest() With {.SourceVatReturnId = 5}))
            vatStore.ThrowDuplicateOnInsertReturn = False

            vatStore.Config.IsVatRegistered = False ' Flip live config while source.IsVatRegisteredSnapshot = True
            Dim amended = Await svc.AmendReturnAsync(New AmendVatReturnRequest() With {.SourceVatReturnId = 5})
            Assert.Equal(1, amended.AmendmentNumber)
            Assert.Equal(VatFilingStatus.Amended, amended.FilingStatus)
            Assert.True(amended.IsVatRegisteredSnapshot)
            Assert.NotNull(amended.FiledAt)
            Assert.Equal("accountant", amended.FiledBy)
            vatStore.Config.IsVatRegistered = True

            ' RELIEF
            Dim sls = Await svc.GetVatReliefAsync(VatReliefType.SalesSls, 2026, 11, includeAllLines:=True)
            Assert.Equal("OR-1", sls.Lines(0).ReferenceNumber)
            Dim slp = Await svc.GetVatReliefAsync(VatReliefType.PurchasesSlp, 2026, 11, includeAllLines:=False)
            Assert.Equal("GR-1", slp.Lines(0).ReferenceNumber)

            ' GL Clearing branches: 2550Q month-overlap deduplication, 2551Q accrual, and AmendReturnAsync counter-entry reversal
            glStore.CoveringPeriods.Clear()
            For m As Integer = 10 To 12
                Dim mb = AccountingDateNormalization.GetManilaMonthBoundsUtc(2026, m)
                glStore.CoveringPeriods.Add(New FinancialPeriod() With {.Id = m, .StartDate = mb.StartUtc, .EndDate = mb.EndUtcExclusive, .IsClosed = False})
            Next
            vatStore.CoveringPeriodCount = 3
            glStore.SourcePrefixes.Add("VAT-2550M-2026-11")
            Dim qtrDraft As New VatReturn() With {.Id = 20, .Year = 2026, .Period = 4, .PeriodType = VatReturnPeriodType.Quarterly, .FormType = BirFormType.Form2550Q, .FilingStatus = VatFilingStatus.Generated, .RowVersion = 1UL}
            vatStore.ReturnById = qtrDraft
            Dim qtrFiled = Await svc.FileReturnAsync(New FileVatReturnRequest() With {.VatReturnId = 20, .ExpectedRowVersion = 1UL})
            Assert.Equal(VatFilingStatus.Filed, qtrFiled.FilingStatus)

            ' All 3 months already cleared -> skips GL clearing
            glStore.SourcePrefixes.Add("VAT-2550M-2026-10")
            glStore.SourcePrefixes.Add("VAT-2550M-2026-12")
            Dim draftCountBeforeSkip As Integer = glStore.PostedDrafts.Count
            vatStore.ReturnById = New VatReturn() With {.Id = 21, .Year = 2026, .Period = 4, .PeriodType = VatReturnPeriodType.Quarterly, .FormType = BirFormType.Form2550Q, .FilingStatus = VatFilingStatus.Generated, .RowVersion = 1UL}
            Await svc.FileReturnAsync(New FileVatReturnRequest() With {.VatReturnId = 21, .ExpectedRowVersion = 1UL})
            Assert.Equal(draftCountBeforeSkip, glStore.PostedDrafts.Count)
            glStore.SourcePrefixes.Clear()

            ' 2551Q GL clearing + AmendReturnAsync reversal
            vatStore.Config.IsVatRegistered = False
            vatStore.ReturnById = New VatReturn() With {.Id = 22, .Year = 2026, .Period = 4, .PeriodType = VatReturnPeriodType.Quarterly, .FormType = BirFormType.Form2551Q, .FilingStatus = VatFilingStatus.Generated, .RowVersion = 1UL}
            Dim pctFiled = Await svc.FileReturnAsync(New FileVatReturnRequest() With {.VatReturnId = 22, .ExpectedRowVersion = 1UL})
            Assert.Contains(glStore.PostedDrafts.Last().Lines, Function(l) l.AccountCode = GlAccountCodes.PercentageTaxExpense AndAlso l.Debit > 0D)

            glStore.LatestEntryByPrefix = New JournalEntry() With {
                .Id = 99,
                .JournalNumber = "JE-ACC-2026-0099",
                .Lines = New JournalEntryLine() {
                    New JournalEntryLine() With {.AccountCode = GlAccountCodes.PercentageTaxExpense, .Debit = 33.60D},
                    New JournalEntryLine() With {.AccountCode = GlAccountCodes.PercentageTaxPayable, .Credit = 33.60D}
                }
            }
            vatStore.ReturnById = pctFiled
            Dim pctAmended = Await svc.AmendReturnAsync(New AmendVatReturnRequest() With {.SourceVatReturnId = 22})
            Assert.Equal(1, pctAmended.AmendmentNumber)
            Assert.Contains(glStore.PostedDrafts, Function(d) d.SourceReference = "VAT-2551Q-2026-Q4-REV1")
            Assert.Contains(glStore.PostedDrafts, Function(d) d.SourceReference = "VAT-2551Q-2026-Q4-A1")

            ' Closed period rejects FileReturnAsync & AmendReturnAsync
            vatStore.CoveringPeriodsClosed = True
            vatStore.ReturnById = New VatReturn() With {.Id = 23, .Year = 2026, .Period = 4, .PeriodType = VatReturnPeriodType.Quarterly, .FormType = BirFormType.Form2551Q, .FilingStatus = VatFilingStatus.Generated, .RowVersion = 1UL}
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.FileReturnAsync(New FileVatReturnRequest() With {.VatReturnId = 23, .ExpectedRowVersion = 1UL}))
            vatStore.ReturnById = pctFiled
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.AmendReturnAsync(New AmendVatReturnRequest() With {.SourceVatReturnId = 22}))
            vatStore.CoveringPeriodsClosed = False
            vatStore.Config.IsVatRegistered = True
        End Function

        <Fact>
        Public Async Function ReceiptChainAuditService_DetectsAllFourTamperKindsAndDeduplicates() As Task
            Dim auditStore As New FakeTamperStore()
            Dim svc As New ReceiptChainAuditService(auditStore)

            SignInAs(UserRole.Accountant)
            Dim genesis As String = New String("0"c, 64)
            Dim dt1 As New DateTime(2026, 11, 2, 1, 0, 0, DateTimeKind.Utc)
            Dim lines1 As IReadOnlyList(Of ReceiptChainLineRow) = New ReceiptChainLineRow() {
                New ReceiptChainLineRow() With {.TransactionId = 1, .ProductId = 1, .Quantity = 1, .UnitPrice = 100D, .LineTotal = 100D}
            }
            Dim can1 As String = CanonicalReceiptPayloadBuilder.BuildCanonicalPayload("OR-1", dt1, 1, "123", 100D, 0D, lines1)
            Dim hash1 As String = CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(can1, genesis)

            ' Receipt 1: Valid
            ' Receipt 2: MissingIntegrityRecord
            ' Receipt 3: ChainBreak
            ' Receipt 4: HashMismatch (altered StoredIntegrityHash)
            ' Receipt 5: PayloadMismatch
            auditStore.Span = (1L, 5L)
            auditStore.Chunks.Add(New ReceiptChainRow() With {.ReceiptId = 1, .TransactionId = 1, .ReceiptNumber = "OR-1", .BusinessTIN = "123", .IssueDate = dt1, .TotalAmount = 100D, .ReceiptIntegrityHash = hash1, .HasIntegrityRecord = True, .StoredIntegrityHash = hash1, .PreviousHash = genesis, .StoredCanonicalPayload = can1, .Lines = lines1})
            auditStore.Chunks.Add(New ReceiptChainRow() With {.ReceiptId = 2, .TransactionId = 2, .ReceiptNumber = "OR-2", .IssueDate = dt1, .TotalAmount = 100D, .ReceiptIntegrityHash = "r2hash", .HasIntegrityRecord = False})
            auditStore.Chunks.Add(New ReceiptChainRow() With {.ReceiptId = 3, .TransactionId = 3, .ReceiptNumber = "OR-3", .IssueDate = dt1, .TotalAmount = 100D, .ReceiptIntegrityHash = "r3hash", .HasIntegrityRecord = True, .StoredIntegrityHash = "r3hash", .PreviousHash = "wrong_prev", .StoredCanonicalPayload = "{}"})
            auditStore.Chunks.Add(New ReceiptChainRow() With {.ReceiptId = 4, .TransactionId = 4, .ReceiptNumber = "OR-4", .IssueDate = dt1, .TotalAmount = 100D, .ReceiptIntegrityHash = "r4hash", .HasIntegrityRecord = True, .StoredIntegrityHash = "tampered_stored", .PreviousHash = "r3hash", .StoredCanonicalPayload = can1})

            Dim can5 As String = CanonicalReceiptPayloadBuilder.BuildCanonicalPayload("OR-5", dt1, 5, "123", 100D, 0D, lines1)
            Dim hash5 As String = CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(can5, "tampered_stored")
            auditStore.Chunks.Add(New ReceiptChainRow() With {.ReceiptId = 5, .TransactionId = 5, .ReceiptNumber = "OR-5", .BusinessTIN = "123", .IssueDate = dt1, .TotalAmount = 999D, .ReceiptIntegrityHash = hash5, .HasIntegrityRecord = True, .StoredIntegrityHash = hash5, .PreviousHash = "tampered_stored", .StoredCanonicalPayload = can5, .Lines = lines1})

            Dim res1 = Await svc.VerifyChainAndPersistTamperAsync(2026)
            Assert.Equal(5, res1.TotalReceiptsScanned)
            Assert.Equal(1, res1.ValidCount)
            Assert.Equal(1, res1.MissingIntegrityCount)
            Assert.Equal(1, res1.ChainBreakCount)
            Assert.Equal(1, res1.HashMismatchCount)
            Assert.Equal(1, res1.PayloadMismatchCount)
            Assert.Equal(4, res1.IncidentsLoggedCount)

            ' Re-run deduplicates all 4
            Dim res2 = Await svc.VerifyChainAndPersistTamperAsync(Nothing)
            Assert.Equal(0, res2.IncidentsLoggedCount)
            Assert.Equal(4, (Await svc.GetTamperAuditLogsAsync()).Count)

            ' Role/write-guard check on VerifyChainAndPersistTamperAsync
            SignInAs(UserRole.Owner, 2, "owner")
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.VerifyChainAndPersistTamperAsync(2026))
            SignInAs(UserRole.Accountant)

            ' > 500 receipts (505) multi-chunk cursoring test
            Dim multiStore As New FakeTamperStore()
            Dim multiSvc As New ReceiptChainAuditService(multiStore)
            multiStore.Span = (1L, 505L)
            Dim prevH As String = genesis
            For idx As Long = 1L To 505L
                Dim rNum As String = $"OR-2026-{idx:D4}"
                Dim rLines As IReadOnlyList(Of ReceiptChainLineRow) = New ReceiptChainLineRow() {
                    New ReceiptChainLineRow() With {.TransactionId = CInt(idx), .ProductId = 1, .Quantity = 1, .UnitPrice = 100D, .LineTotal = 100D}
                }
                Dim cPayload As String = CanonicalReceiptPayloadBuilder.BuildCanonicalPayload(rNum, dt1, CInt(idx), "123", 100D, 0D, rLines)
                Dim rHash As String = CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(cPayload, prevH)
                multiStore.Chunks.Add(New ReceiptChainRow() With {
                    .ReceiptId = idx,
                    .TransactionId = CInt(idx),
                    .ReceiptNumber = rNum,
                    .BusinessTIN = "123",
                    .IssueDate = dt1,
                    .TotalAmount = 100D,
                    .ReceiptIntegrityHash = rHash,
                    .HasIntegrityRecord = True,
                    .StoredIntegrityHash = rHash,
                    .PreviousHash = prevH,
                    .StoredCanonicalPayload = cPayload,
                    .Lines = rLines
                })
                prevH = rHash
            Next
            Dim multiRes = Await multiSvc.VerifyChainAndPersistTamperAsync(2026)
            Assert.Equal(505, multiRes.TotalReceiptsScanned)
            Assert.Equal(505, multiRes.ValidCount)
            Assert.Equal(0, multiRes.IncidentsLoggedCount)
        End Function

        <Fact>
        Public Async Function UserAdministrationService_EnforcesSuperAdminAndOwnerHardBlocks() As Task
            Dim userStore As New FakeUserAdminStore()
            Dim svc As New UserAdministrationService(userStore)

            SignInAs(UserRole.Accountant)
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.GetUsersAsync())

            SignInAs(UserRole.SuperAdmin, 3, "superadmin")
            Assert.Single(Await svc.GetUsersAsync())
            Await Assert.ThrowsAsync(Of ArgumentNullException)(Function() svc.CreateUserAsync(Nothing))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateUserAsync(New SaveUserAccountRequest() With {.Username = "   ", .InitialOrResetPassword = "Password123!", .Role = UserRole.Accountant}))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.CreateUserAsync(New SaveUserAccountRequest() With {.Username = "u1", .InitialOrResetPassword = "Password123!", .Role = CType(99, UserRole)}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateUserAsync(New SaveUserAccountRequest() With {.Username = "u1", .InitialOrResetPassword = "short", .Role = UserRole.Accountant}))
            Assert.Equal(10, Await svc.CreateUserAsync(New SaveUserAccountRequest() With {.Username = "new_acc", .InitialOrResetPassword = "Password123!", .Role = UserRole.Accountant, .IsActive = True}))

            ' Self-deactivation / self-demotion guard & UpdateUserAsync branches
            Await Assert.ThrowsAsync(Of ArgumentNullException)(Function() svc.UpdateUserAsync(Nothing))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.UpdateUserAsync(New SaveUserAccountRequest()))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.UpdateUserAsync(New SaveUserAccountRequest() With {.UserId = 7, .Role = CType(99, UserRole), .ExpectedRowVersion = 1UL}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.UpdateUserAsync(New SaveUserAccountRequest() With {.UserId = 3, .Role = UserRole.SuperAdmin, .IsActive = False, .ExpectedRowVersion = 1UL}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.UpdateUserAsync(New SaveUserAccountRequest() With {.UserId = 3, .Role = UserRole.Accountant, .IsActive = True, .ExpectedRowVersion = 1UL}))
            Await svc.UpdateUserAsync(New SaveUserAccountRequest() With {.UserId = 7, .Role = UserRole.Accountant, .IsActive = True, .ExpectedRowVersion = 1UL})

            userStore.AffectedRows = 0
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.UpdateUserAsync(New SaveUserAccountRequest() With {.UserId = 7, .Role = UserRole.Accountant, .IsActive = True, .ExpectedRowVersion = 1UL}))
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.UnlockUserAsync(7, 1UL))
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.ResetPasswordAsync(7, 1UL, "NewPass2026!", True))
            userStore.AffectedRows = 1

            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.ResetPasswordAsync(7, 1UL, "short", True))
            Await svc.UnlockUserAsync(7, 1UL)
            Await svc.ResetPasswordAsync(7, 1UL, "NewPass2026!", True)
            Assert.NotEmpty(Await svc.GetRolePermissionsMatrixAsync(UserRole.Accountant))

            ' Owner write permission hard-block & SuperAdmin lockout prevention
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.SaveRolePermissionsAsync(UserRole.Owner, New Dictionary(Of Integer, Boolean) From {{23, True}}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.SaveRolePermissionsAsync(UserRole.SuperAdmin, New Dictionary(Of Integer, Boolean) From {{27, False}}))
            Await svc.SaveRolePermissionsAsync(UserRole.Owner, New Dictionary(Of Integer, Boolean) From {{21, True}})
            Assert.NotEmpty(userStore.ActivityLogs)
            Assert.All(userStore.ActivityLogs, Sub(a) Assert.Equal("VISTA.Accounting", a.SourceApp))
        End Function

        Private NotInheritable Class FakeActivityLogStore
            Implements IActivityLogStore

            Public ReadOnly Logs As New List(Of ActivityLogRecord)()
            Public ReadOnly WrittenEntries As New List(Of ActivityLogEntry)()

            Public Function GetLogsAsync(filter As ActivityLogFilter, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ActivityLogRecord)) Implements IActivityLogStore.GetLogsAsync
                Dim list As IReadOnlyList(Of ActivityLogRecord) = Logs
                Return Task.FromResult(list)
            End Function

            Public Function InsertActivityLogAutocommitAsync(entry As ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IActivityLogStore.InsertActivityLogAutocommitAsync
                WrittenEntries.Add(entry)
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class FakeBackupExecutor
            Implements IDatabaseBackupExecutor

            Public Property LastAllowExternal As Boolean

            Public Function ExecuteBackupAsync(outputPath As String, Optional allowExternalDumpTool As Boolean = True, Optional ct As CancellationToken = Nothing) As Task(Of DatabaseBackupResult) Implements IDatabaseBackupExecutor.ExecuteBackupAsync
                LastAllowExternal = allowExternalDumpTool
                Return Task.FromResult(New DatabaseBackupResult() With {
                    .OutputPath = outputPath,
                    .FileSizeBytes = 2048L,
                    .EngineUsed = If(allowExternalDumpTool, "mysqldump.exe", "MySqlConnector"),
                    .TableCount = 48,
                    .CompletedAtUtc = ManilaBusinessClock.UtcNow()
                })
            End Function
        End Class

        <Fact>
        Public Async Function AccountingVatSettingsService_ValidatesEnforcesOpenPeriodAndLogsAudit() As Task
            Dim ledgerStore As New FakeLedgerStore()
            Dim vatStore As New FakeVatStore()
            Dim svc As New AccountingVatSettingsService(New FakeTxRunner(), ledgerStore, vatStore)

            SignInAs(UserRole.Owner, 2, "owner")
            Dim current = Await svc.GetCurrentAsync()
            Assert.NotNull(current)
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.UpdateAsync(New UpdateAccountingVatSettingsRequest()))

            SignInAs(UserRole.Accountant, 7, "accountant")
            Assert.True(AccountingVatSettingsService.IsValidBirTinFormat("123-456-789-000"))
            Assert.False(AccountingVatSettingsService.IsValidBirTinFormat("bad-tin"))

            Await Assert.ThrowsAsync(Of ArgumentNullException)(Function() svc.UpdateAsync(Nothing))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.UpdateAsync(New UpdateAccountingVatSettingsRequest() With {.BusinessName = "", .BusinessAddress = "Addr", .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.UpdateAsync(New UpdateAccountingVatSettingsRequest() With {.BusinessName = "Name", .BusinessAddress = "", .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D}))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.UpdateAsync(New UpdateAccountingVatSettingsRequest() With {.BusinessName = "Name", .BusinessAddress = "Addr", .VatRate = 0D, .NonVatPercentageTaxRate = 0.03D}))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.UpdateAsync(New UpdateAccountingVatSettingsRequest() With {.BusinessName = "Name", .BusinessAddress = "Addr", .VatRate = 0.12D, .NonVatPercentageTaxRate = 1D}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.UpdateAsync(New UpdateAccountingVatSettingsRequest() With {.IsVatRegistered = True, .BusinessTIN = "bad", .BusinessName = "Name", .BusinessAddress = "Addr", .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.UpdateAsync(New UpdateAccountingVatSettingsRequest() With {.IsVatRegistered = False, .BusinessTIN = "bad", .BusinessName = "Name", .BusinessAddress = "Addr", .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D}))

            ledgerStore.PeriodOpen = False
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.UpdateAsync(New UpdateAccountingVatSettingsRequest() With {.IsVatRegistered = False, .BusinessTIN = "", .BusinessName = "Villon Farm Supply", .BusinessAddress = "Bukidnon", .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.035D, .ExpectedRowVersion = 1UL}))

            ledgerStore.PeriodOpen = True
            vatStore.VatUpdateAffectedRows = 0
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.UpdateAsync(New UpdateAccountingVatSettingsRequest() With {.IsVatRegistered = True, .BusinessTIN = "123-456-789-000", .BusinessName = "Villon Farm Supply", .BusinessAddress = "Bukidnon", .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D, .ExpectedRowVersion = 1UL}))

            vatStore.VatUpdateAffectedRows = 1
            Dim saved = Await svc.UpdateAsync(New UpdateAccountingVatSettingsRequest() With {
                .IsVatRegistered = False,
                .BusinessTIN = "",
                .BusinessName = "Villon Farm Supply",
                .BusinessAddress = "Bukidnon",
                .VatRate = 0.12D,
                .NonVatPercentageTaxRate = 0.035D,
                .ExpectedRowVersion = 1UL
            })
            Assert.False(saved.IsVatRegistered)
            Assert.Equal(0.035D, saved.NonVatPercentageTaxRate)
            Assert.Single(vatStore.VatActivityLogs)
            Assert.Equal(ActivityActionTypes.VAT_CONFIG_UPDATED, vatStore.VatActivityLogs(0).ActionType)
        End Function

        <Fact>
        Public Async Function ActivityLogQueryAndDatabaseBackupServices_EnforceGuardsAndValidatePaths() As Task
            Dim logStore As New FakeActivityLogStore()
            logStore.Logs.Add(New ActivityLogRecord() With {.Id = 1, .SourceApp = "VISTA.Accounting", .Username = "superadmin", .ActionType = ActivityActionTypes.DB_BACKUP})
            Dim querySvc As New ActivityLogQueryService(logStore)
            Dim backupExec As New FakeBackupExecutor()
            Dim backupSvc As New DatabaseBackupService(backupExec, logStore)

            SignInAs(UserRole.Accountant, 7, "accountant")
            Assert.Single(Await querySvc.GetLogsAsync(New ActivityLogFilter()))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() backupSvc.ExecuteBackupAsync("C:\Temp\vista.sql"))

            SignInAs(UserRole.SuperAdmin, 3, "superadmin")
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() backupSvc.ExecuteBackupAsync(""))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() backupSvc.ExecuteBackupAsync("relative_backup.sql"))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() backupSvc.ExecuteBackupAsync("C:\Temp\backup.txt"))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() backupSvc.ExecuteBackupAsync("C:\Temp\bad*name.sql"))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() backupSvc.ExecuteBackupAsync("C:\Temp\.sql"))

            Dim res = Await backupSvc.ExecuteBackupAsync("C:\Temp\vista_backup.sql", allowExternalDumpTool:=False)
            Assert.False(backupExec.LastAllowExternal)
            Assert.Equal("MySqlConnector", res.EngineUsed)
            Assert.Single(logStore.WrittenEntries)
            Assert.Equal(ActivityActionTypes.DB_BACKUP, logStore.WrittenEntries(0).ActionType)
            Assert.Equal("DatabaseBackup", logStore.WrittenEntries(0).EntityType)
        End Function

        <Fact>
        Public Sub ActivityLogEntry_DefaultsAndClamp_EnforceColumnLimits()
            Dim entry As New ActivityLogEntry()
            Assert.Equal("VISTA", entry.SourceApp)
            Assert.True(entry.IsSuccess)
            Assert.Equal(String.Empty, ActivityLogWriter.Clamp(Nothing, 32))
            Assert.Null(ActivityLogWriter.Clamp("   ", 32, allowNull:=True))
            Assert.Equal("abc", ActivityLogWriter.Clamp("abcdef", 3))
        End Sub
    End Class
End Namespace
