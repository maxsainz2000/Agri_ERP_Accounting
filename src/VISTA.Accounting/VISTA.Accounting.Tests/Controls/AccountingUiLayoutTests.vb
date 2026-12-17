Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Repositories
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI
Imports Xunit

Namespace Controls
    <Collection("SessionContext")>
    Public Class AccountingUiLayoutTests
        Implements IDisposable

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
        End Sub

        <Theory>
        <InlineData(96, 500, 180, 6)>
        <InlineData(96, 605, 195, 6)>
        <InlineData(120, 756, 244, 6)>
        <InlineData(144, 908, 292, 6)>
        <InlineData(96, 1050, 340, 0)>
        Public Sub ComputeChartLayout_SeparatesRegionsWithoutOverlap(dpi As Integer, width As Integer, height As Integer, pointCount As Integer)
            Dim layout As AccountingTrendChartLayout = AccountingTrendBarChartControl.ComputeChartLayout(
                New Size(width, height),
                dpi,
                pointCount,
                18,
                16,
                16)

            Assert.True(layout.TitleRect.Bottom < layout.LegendRect.Top)
            Assert.True(layout.LegendRect.Bottom < layout.PlotRect.Top)
            Assert.True(layout.PlotRect.Bottom <= layout.XAxisRect.Top)
            Assert.True(layout.XAxisRect.Bottom <= height)
            Assert.True(layout.PlotRect.Width > 0)
            Assert.True(layout.PlotRect.Height > 0)

            If pointCount = 0 Then
                Assert.Equal(0, layout.SlotWidth)
                Assert.Equal(0, layout.BarWidth)
            Else
                Assert.True(layout.BarWidth >= 4)
                Assert.True(layout.SlotWidth * pointCount <= layout.PlotRect.Width)
            End If
        End Sub

        <Fact>
        Public Sub ComputeNiceYAxis_RoundsCeilingAndBuildsEvenTicks()
            Dim zeroScale As NiceYAxisScale = AccountingTrendBarChartControl.ComputeNiceYAxis(0D)
            Assert.Equal(100D, zeroScale.Ceiling)
            Assert.Equal(50D, zeroScale.StepValue)
            Assert.Equal(3, zeroScale.Ticks.Count)

            Dim sampleScale As NiceYAxisScale = AccountingTrendBarChartControl.ComputeNiceYAxis(141000D)
            Assert.Equal(150000D, sampleScale.Ceiling)
            Assert.Equal(50000D, sampleScale.StepValue)
            Assert.Equal(New Decimal() {0D, 50000D, 100000D, 150000D}, sampleScale.Ticks)

            Dim millionScale As NiceYAxisScale = AccountingTrendBarChartControl.ComputeNiceYAxis(1000000D)
            Assert.True(millionScale.Ceiling >= 1000000D)
            Assert.Equal(0D, millionScale.Ticks(0))
            Assert.Equal(millionScale.Ceiling, millionScale.Ticks(millionScale.Ticks.Count - 1))
        End Sub

        <Fact>
        Public Async Function IncomeStatementControl_FitsAll12PnlRowsAboveFoldInOwnerBudget() As Task
            SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.ACC_VIEW})

            Dim txRunner As New StubTxRunner()
            Dim ledgerStore As New StubLedgerStore()
            Dim glStore As New Services.GeneralLedgerAndStatementsTests.FakeGeneralLedgerStore()
            Dim incomeSvc As New IncomeStatementService(txRunner, ledgerStore, glStore)
            Dim vatSvc As New VatReportingService(txRunner, New StubVatStore(), glStore)

            Using host As New Form()
                host.FormBorderStyle = FormBorderStyle.None
                host.ClientSize = New Size(1015, 567)
                host.ShowInTaskbar = False
                host.StartPosition = FormStartPosition.Manual
                host.Location = New Point(-10000, -10000)

                Using ctrl As New IncomeStatementControl(incomeSvc, vatSvc)
                    ctrl.Dock = DockStyle.Fill
                    host.Controls.Add(ctrl)
                    host.Show()
                    host.ClientSize = New Size(1015, 567)
                    ctrl.PerformLayout()
                    Application.DoEvents()

                    Await ctrl.ReloadAsync(CancellationToken.None)
                    ctrl.PerformLayout()
                    Application.DoEvents()

                    Dim insightBanner As InsightBannerControl = DirectCast(ctrl.Controls.Find("insightBanner", True)(0), InsightBannerControl)
                    Dim lblSummary As Label = DirectCast(insightBanner.Controls.Find("lblSummary", True)(0), Label)
                    Dim singleLineH As Integer = TextRenderer.MeasureText("Ag", lblSummary.Font).Height
                    Dim prefSummaryH As Integer = lblSummary.GetPreferredSize(New Size(Math.Max(1, lblSummary.MaximumSize.Width), 0)).Height
                    Assert.True(prefSummaryH <= singleLineH * 2 + 6,
                        $"Expected What This Means summary to fit <= 2 lines ({singleLineH * 2 + 6}px), got {prefSummaryH}px.")

                    Dim dgvStatement As DataGridView = DirectCast(ctrl.Controls.Find("dgvStatement", True)(0), DataGridView)
                    Assert.Equal(12, dgvStatement.Rows.Count)
                    Assert.Equal(12, dgvStatement.DisplayedRowCount(False))
                    Dim netIncomeRect As Rectangle = dgvStatement.GetRowDisplayRectangle(11, False)
                    Assert.True(netIncomeRect.Height > 0)
                    Assert.True(netIncomeRect.Bottom <= dgvStatement.ClientSize.Height,
                        $"Expected Net Income row bottom ({netIncomeRect.Bottom}) <= grid height ({dgvStatement.ClientSize.Height}).")

                    For Each row As DataGridViewRow In dgvStatement.Rows
                        Dim basis As String = Convert.ToString(row.Cells("colBasis").Value)
                        Assert.DoesNotContain("Acc_ExpenseRecords", basis, StringComparison.OrdinalIgnoreCase)
                        Assert.DoesNotContain("Sum(", basis, StringComparison.OrdinalIgnoreCase)
                    Next
                End Using
            End Using
        End Function

        <Fact>
        Public Sub AccountingShells_Use6TabsAndAttachNotificationBell()
            SessionContext.InitializeSession(3, "superadmin", UserRole.SuperAdmin, PermissionCodes.AllCodes)
            For Each frm As Form In New Form() {
                New AccountingMainForm("acc", UserRole.Accountant),
                New AccountingManagerShellForm("mgr", UserRole.Manager),
                New AccountingOwnerShellForm("own", UserRole.Owner),
                New AccountingSuperAdminShellForm("sa", UserRole.SuperAdmin)
            }
                Using frm
                    Dim pnlNav As Panel = DirectCast(frm.Controls.Find("pnlNavHost", True)(0), Panel)
                    Dim navFlow As FlowLayoutPanel = pnlNav.Controls.OfType(Of FlowLayoutPanel)().First()
                    Assert.Equal(6, navFlow.Controls.OfType(Of Button)().Count())
                    Assert.NotEmpty(frm.Controls.Find("NotificationBellControl", True).Concat(
                        GetAllControls(frm).OfType(Of NotificationBellControl)().Cast(Of Control)()))
                End Using
            Next
        End Sub

        <Fact>
        Public Sub AccountingShellHelper_ShowToolsMenu_SurvivesKeyboardCloseAndDisposesWithAnchor()
            Dim cms As ContextMenuStrip = Nothing
            Using host As New Form()
                host.FormBorderStyle = FormBorderStyle.None
                host.ShowInTaskbar = False
                host.StartPosition = FormStartPosition.Manual
                host.Location = New Point(-10000, -10000)
                host.ClientSize = New Size(240, 120)

                Dim btn As New Button() With {.Name = "btnExportTools", .Text = "Tools"}
                host.Controls.Add(btn)
                host.Show()
                Application.DoEvents()

                AccountingShellHelper.ShowToolsMenu(btn, {("Export CSV", True, Sub()
                                                                              End Sub)})
                Application.DoEvents()

                cms = AccountingShellHelper.TryGetToolsMenu(btn)
                Assert.NotNull(cms)
                Assert.False(cms.IsDisposed)

                cms.Close(ToolStripDropDownCloseReason.Keyboard)
                Application.DoEvents()
                Assert.False(cms.IsDisposed)

                AccountingShellHelper.ShowToolsMenu(btn, {("Export PDF", True, Sub()
                                                                              End Sub)})
                Application.DoEvents()

                Assert.Same(cms, AccountingShellHelper.TryGetToolsMenu(btn))
                Assert.Equal(1, cms.Items.Count)
                Assert.Equal("Export PDF", cms.Items(0).Text)
            End Using

            Assert.True(cms.IsDisposed)
        End Sub

        <Fact>
        Public Async Function NotificationBellControl_WarningSeverity_UsesAccessibleWarningText() As Task
            Assert.True(VistaDpiHelper.MeetsTextContrast(UiThemePalette.WarningText, UiThemePalette.Surface))
            Using bell As New NotificationBellControl()
                bell.BindProvider(
                    Function() Task.FromResult(Of IReadOnlyList(Of NotificationItemDto))(New NotificationItemDto() {
                        New NotificationItemDto() With {.Severity = NotificationSeverity.Warning, .Title = "Warn", .Detail = "Detail"}
                    }),
                    Sub(item)
                    End Sub)
                Await bell.RefreshAsync()
                Dim btn As Button = bell.Controls.OfType(Of Button)().Single()
                Assert.Equal(UiThemePalette.WarningText, btn.ForeColor)
            End Using
        End Function

        <Fact>
        Public Async Function FinancialStatementsControl_EmbeddedIncomeStatement_FitsAll12PnlRowsAboveFold() As Task
            SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.ACC_VIEW})
            Dim txRunner As New StubTxRunner()
            Dim ledgerStore As New StubLedgerStore()
            Dim glStore As New Services.GeneralLedgerAndStatementsTests.FakeGeneralLedgerStore()
            Dim incomeSvc As New IncomeStatementService(txRunner, ledgerStore, glStore)
            Dim vatSvc As New VatReportingService(txRunner, New StubVatStore(), glStore)
            Dim stmtSvc As New FinancialStatementsService(glStore)

            Using host As New Form()
                host.FormBorderStyle = FormBorderStyle.None
                host.ClientSize = New Size(1015, 567)
                host.ShowInTaskbar = False
                host.StartPosition = FormStartPosition.Manual
                host.Location = New Point(-10000, -10000)

                Using ctrl As New FinancialStatementsControl(incomeSvc, vatSvc, stmtSvc)
                    ctrl.Dock = DockStyle.Fill
                    host.Controls.Add(ctrl)
                    host.Show()
                    host.ClientSize = New Size(1015, 567)
                    ctrl.PerformLayout()
                    Application.DoEvents()

                    Await ctrl.ReloadAsync(CancellationToken.None)
                    ctrl.PerformLayout()
                    Application.DoEvents()

                    Dim insightBanner As InsightBannerControl = DirectCast(ctrl.Controls.Find("insightBanner", True)(0), InsightBannerControl)
                    Dim lblSummary As Label = DirectCast(insightBanner.Controls.Find("lblSummary", True)(0), Label)
                    Dim singleLineH As Integer = TextRenderer.MeasureText("Ag", lblSummary.Font).Height
                    Dim prefSummaryH As Integer = lblSummary.GetPreferredSize(New Size(Math.Max(1, lblSummary.MaximumSize.Width), 0)).Height
                    Assert.True(prefSummaryH <= singleLineH * 2 + 6,
                        $"Expected What This Means summary to fit <= 2 lines ({singleLineH * 2 + 6}px), got {prefSummaryH}px.")

                    Dim dgvStatement As DataGridView = DirectCast(ctrl.Controls.Find("dgvStatement", True)(0), DataGridView)
                    Assert.Equal(12, dgvStatement.Rows.Count)
                    Assert.Equal(12, dgvStatement.DisplayedRowCount(False))
                    Dim netIncomeRect As Rectangle = dgvStatement.GetRowDisplayRectangle(11, False)
                    Assert.True(netIncomeRect.Height > 0)
                    Assert.True(netIncomeRect.Bottom <= dgvStatement.ClientSize.Height)
                End Using
            End Using
        End Function

        <Fact>
        Public Sub NewAccountingModals_UseDpiAutoScaleWithinDialogBudget()
            SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
            Dim glStore As New Services.GeneralLedgerAndStatementsTests.FakeGeneralLedgerStore()
            Dim glSvc As New GeneralLedgerService(New StubTxRunner(), glStore)
            Dim stmtSvc As New FinancialStatementsService(glStore)
            Dim accts = glSvc.GetChartOfAccountsAsync(False).GetAwaiter().GetResult()
            Dim recon = stmtSvc.GetSubLedgerReconciliationAsync(ReportPeriodScope.Monthly, 2026, 12).GetAwaiter().GetResult()

            Dim incSvc As New IncomeStatementService(New StubTxRunner(), New StubLedgerStore(), glStore)
            Dim expAccts = incSvc.GetPostableOperatingExpenseAccountsAsync().GetAwaiter().GetResult()

            For Each dlg As Form In New Form() {
                New AdjustingEntryDialog(glSvc, accts),
                New ChartOfAccountsDialog(glSvc, accts),
                New OpeningBalancesDialog(glSvc, accts),
                New SubLedgerReconciliationDialog(recon),
                New OperatingExpenseDialog(incSvc, expAccts),
                New TaxRemittanceDialog(glSvc)
            }
                Using dlg
                    Assert.Equal(AutoScaleMode.Dpi, dlg.AutoScaleMode)
                    Assert.Equal(New SizeF(96.0F, 96.0F), dlg.AutoScaleDimensions)
                    Assert.True(dlg.ClientSize.Width <= 960)
                    Assert.True(dlg.ClientSize.Height <= 640)
                End Using
            Next
        End Sub

        Private Shared Iterator Function GetAllControls(root As Control) As IEnumerable(Of Control)
            For Each c As Control In root.Controls
                Yield c
                For Each child As Control In GetAllControls(c)
                    Yield child
                Next
            Next
        End Function

        Private NotInheritable Class StubTx
            Implements IAccountingTransaction

            Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
                Return ValueTask.CompletedTask
            End Function
        End Class

        Private NotInheritable Class StubTxRunner
            Implements IAccountingTransactionRunner

            Public Async Function RunInTransactionAsync(Of T)(work As Func(Of IAccountingTransaction, CancellationToken, Task(Of T)), Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IAccountingTransactionRunner.RunInTransactionAsync
                Return Await work(New StubTx(), ct)
            End Function

            Public Function RunInTransactionAsync(work As Func(Of IAccountingTransaction, CancellationToken, Task), Optional ct As CancellationToken = Nothing) As Task Implements IAccountingTransactionRunner.RunInTransactionAsync
                Return work(New StubTx(), ct)
            End Function
        End Class

        Private NotInheritable Class StubLedgerStore
            Implements ILedgerAndPeriodStore

            Public Function GetIncomeStatementAggregatesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (Revenue As RevenueAggregateSnapshot, Expenses As ExpenseAggregateSnapshot, ProductMargins As IReadOnlyList(Of ProductMarginAggregateRow))) Implements ILedgerAndPeriodStore.GetIncomeStatementAggregatesAsync
                Dim rev As New RevenueAggregateSnapshot() With {.GrossSales = 152000D, .SalesDiscounts = 3200D, .ReturnAndVoidReversals = 1800D, .TotalOutputVat = 11200D, .TotalCOGS = 98500D}
                Dim exp As New ExpenseAggregateSnapshot() With {.ShrinkageExpenses = 1200D, .OperatingExpenses = 6400D}
                Dim pm As IReadOnlyList(Of ProductMarginAggregateRow) = Array.Empty(Of ProductMarginAggregateRow)()
                Return Task.FromResult((rev, exp, pm))
            End Function

            Public Function GetExpenseRecordsAsync(startUtc As DateTime, endUtcExclusive As DateTime, categoryFilter As ExpenseCategoryFilter, Optional limit As Integer? = 500, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpenseRecord)) Implements ILedgerAndPeriodStore.GetExpenseRecordsAsync
                Dim list As IReadOnlyList(Of ExpenseRecord) = Array.Empty(Of ExpenseRecord)()
                Return Task.FromResult(list)
            End Function

            Public Function GetOperationalSnapshotAsync(todayStartUtc As DateTime, todayEndUtcExclusive As DateTime, monthStartUtc As DateTime, monthEndUtcExclusive As DateTime, thirtyDaysAgoUtc As DateTime, yearStartUtc As DateTime, priorMonthStartUtc As DateTime, approachingApDueEndUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of OperationalSnapshot) Implements ILedgerAndPeriodStore.GetOperationalSnapshotAsync
                Throw New NotImplementedException()
            End Function

            Public Function GetSixMonthTrendAsync(manilaEndMonthStartUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SixMonthTrendPointDto)) Implements ILedgerAndPeriodStore.GetSixMonthTrendAsync
                Throw New NotImplementedException()
            End Function

            Public Function GetTopProductsAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer = 5, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of TopProductSalesRowDto)) Implements ILedgerAndPeriodStore.GetTopProductsAsync
                Throw New NotImplementedException()
            End Function

            Public Function GetSalesSummaryAggregatesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (Revenue As RevenueAggregateSnapshot, TxCount As Integer, PaymentBuckets As IReadOnlyList(Of PaymentBreakdownRowDto), TopProducts As IReadOnlyList(Of TopProductSalesRowDto))) Implements ILedgerAndPeriodStore.GetSalesSummaryAggregatesAsync
                Throw New NotImplementedException()
            End Function

            Public Function IsManilaPeriodOpenAsync(tx As IAccountingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements ILedgerAndPeriodStore.IsManilaPeriodOpenAsync
                Throw New NotImplementedException()
            End Function

            Public Function InsertOperatingExpenseAsync(tx As IAccountingTransaction, expense As ExpenseRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.InsertOperatingExpenseAsync
                Throw New NotImplementedException()
            End Function

            Public Function GetFinancialPeriodsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod)) Implements ILedgerAndPeriodStore.GetFinancialPeriodsAsync
                Throw New NotImplementedException()
            End Function

            Public Function GetFinancialPeriodByIdAsync(id As Integer, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of FinancialPeriod) Implements ILedgerAndPeriodStore.GetFinancialPeriodByIdAsync
                Throw New NotImplementedException()
            End Function

            Public Function InsertFinancialPeriodAsync(tx As IAccountingTransaction, period As FinancialPeriod, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.InsertFinancialPeriodAsync
                Throw New NotImplementedException()
            End Function

            Public Function CloseFinancialPeriodAsync(tx As IAccountingTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.CloseFinancialPeriodAsync
                Throw New NotImplementedException()
            End Function

            Public Function GetTamperIncidentCountAsync(Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.GetTamperIncidentCountAsync
                Return Task.FromResult(0)
            End Function

            Public Function GetUnclosedPriorMonthlyPeriodCountAsync(manilaTodayStartUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.GetUnclosedPriorMonthlyPeriodCountAsync
                Return Task.FromResult(0)
            End Function
        End Class

        Private NotInheritable Class StubVatStore
            Implements IVatReportingStore

            Public Function GetVatConfigurationAsync(Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigurationSnapshot) Implements IVatReportingStore.GetVatConfigurationAsync
                Throw New NotImplementedException()
            End Function

            Public Function GetLiveTaxPreviewScalarAsync(monthStartUtc As DateTime, monthEndUtcExclusive As DateTime, quarterStartUtc As DateTime, quarterEndUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of TaxPreviewScalarResult) Implements IVatReportingStore.GetLiveTaxPreviewScalarAsync
                Throw New NotImplementedException()
            End Function

            Public Function GetHistoricalVatRegistrationSnapshotAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional tx As IAccountingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Boolean?) Implements IVatReportingStore.GetHistoricalVatRegistrationSnapshotAsync
                Throw New NotImplementedException()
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
                Throw New NotImplementedException()
            End Function

            Public Function GetVatReturnByIdAsync(id As Integer, Optional tx As IAccountingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatReturn) Implements IVatReportingStore.GetVatReturnByIdAsync
                Throw New NotImplementedException()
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

        <Fact>
        Public Sub ActivityLogsControl_RendersDatabaseBackupTargetAsDbBackup()
            Dim m = GetType(ActivityLogsControl).GetMethod("FormatTargetDisplay", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Static)
            Assert.NotNull(m)
            Assert.Equal("DB Backup #snap.sql", Convert.ToString(m.Invoke(Nothing, New Object() {"DatabaseBackup", "snap.sql"})))
            Assert.Equal("Supplier Return #1", Convert.ToString(m.Invoke(Nothing, New Object() {"Pur_VendorReturns", "1"})))
            Assert.Equal("Restock Request #2", Convert.ToString(m.Invoke(Nothing, New Object() {"Pur_RestockRequests", "2"})))
            Assert.Equal("Journal Entry #3", Convert.ToString(m.Invoke(Nothing, New Object() {"JournalEntry", "3"})))
            Assert.Equal("Expense #4", Convert.ToString(m.Invoke(Nothing, New Object() {"ExpenseRecord", "4"})))
            Assert.Equal("Financial Period #5", Convert.ToString(m.Invoke(Nothing, New Object() {"FinancialPeriod", "5"})))
            Assert.Equal("BIR Tax Return #6", Convert.ToString(m.Invoke(Nothing, New Object() {"VatReturn", "6"})))
        End Sub

        <Fact>
        Public Sub NewReconciliationControls_UseDpiAutoScaleAndEnforceRoleVisibility()
            SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.ACC_VIEW})
            Using taxCtrl As New TaxSettingsControl(Nothing)
                Assert.Equal(AutoScaleMode.Dpi, taxCtrl.AutoScaleMode)
                taxCtrl.ApplyRoleAccess()
                Dim btnSave = DirectCast(taxCtrl.Controls.Find("btnSave", True)(0), Button)
                Assert.False(btnSave.Visible)
            End Using

            Using logsCtrl As New ActivityLogsControl(Nothing)
                Assert.Equal(AutoScaleMode.Dpi, logsCtrl.AutoScaleMode)
                Dim cboActionType = DirectCast(logsCtrl.Controls.Find("cboActionType", True)(0), ComboBox)
                Dim allActionCodes = GetType(ActivityActionTypes).
                    GetFields(Reflection.BindingFlags.Public Or Reflection.BindingFlags.Static).
                    Where(Function(f) f.IsLiteral AndAlso f.FieldType Is GetType(String)).
                    Select(Function(f) Convert.ToString(f.GetRawConstantValue())).
                    ToList()
                Assert.Equal(allActionCodes.Count + 1, cboActionType.Items.Count)
                For Each code As String In allActionCodes
                    Assert.True(cboActionType.Items.Contains(code), $"Expected cboActionType to include {code}.")
                Next
            End Using

            Using backupCtrl As New DatabaseBackupControl(Nothing)
                Assert.Equal(AutoScaleMode.Dpi, backupCtrl.AutoScaleMode)
                backupCtrl.ApplyRoleAccess()
                Dim btnExport = DirectCast(backupCtrl.Controls.Find("btnExportBackup", True)(0), Button)
                Assert.False(btnExport.Visible)
            End Using

            SessionContext.InitializeSession(3, "superadmin", UserRole.SuperAdmin, PermissionCodes.AllCodes)
            Using backupCtrlAdmin As New DatabaseBackupControl(Nothing)
                backupCtrlAdmin.ApplyRoleAccess()
                Dim btnExport = DirectCast(backupCtrlAdmin.Controls.Find("btnExportBackup", True)(0), Button)
                Assert.True(btnExport.Visible)
            End Using
        End Sub

        <Fact>
        Public Sub FinancialOverviewAndVatReturn_EnforceAutoRefreshRemovalDynamicBannerAndYearPreservation()
            SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
            Dim prevPreview As Boolean = UiPreviewContext.IsPreviewMode
            Try
                UiPreviewContext.IsPreviewMode = True
                Using overview As New FinancialOverviewControl(Nothing)
                    Assert.Empty(overview.Controls.Find("btnRefresh", True))
                    Dim timerField = GetType(FinancialOverviewControl).GetField("_autoRefreshTimer", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    Assert.Null(timerField.GetValue(overview))

                    Dim bindMethod = GetType(FinancialOverviewControl).GetMethod("BindDto", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    Dim lblBanner = DirectCast(overview.Controls.Find("lblPeriodBanner", True)(0), Label)

                    bindMethod.Invoke(overview, New Object() {New FinancialOverviewDto() With {
                        .PeriodLabel = "2026-11", .IsVatRegistered = True, .ActiveTaxRate = 0.12D, .CurrentPeriodIsClosed = False,
                        .PlainLanguageSummary = "Ok", .PreviewTaxFormLabel = "2550M", .SixMonthTrend = Array.Empty(Of SixMonthTrendPointDto)(),
                        .TopProducts = Array.Empty(Of TopProductSalesRowDto)(), .Alerts = Array.Empty(Of FinancialAlertDto)()
                    }})
                    Assert.Equal("Period: OPEN | VAT (12%)", lblBanner.Text)

                    bindMethod.Invoke(overview, New Object() {New FinancialOverviewDto() With {
                        .PeriodLabel = "2026-11", .IsVatRegistered = False, .ActiveTaxRate = 0.03D, .CurrentPeriodIsClosed = True,
                        .PlainLanguageSummary = "Ok", .PreviewTaxFormLabel = "2551Q", .SixMonthTrend = Array.Empty(Of SixMonthTrendPointDto)(),
                        .TopProducts = Array.Empty(Of TopProductSalesRowDto)(), .Alerts = Array.Empty(Of FinancialAlertDto)()
                    }})
                    Assert.Equal("Period: CLOSED | Non-VAT (3%)", lblBanner.Text)
                End Using

                Using vatCtrl As New VatReturnControl(Nothing)
                    Dim cboYear = DirectCast(vatCtrl.Controls.Find("cboYear", True)(0), ComboBox)
                    Assert.NotEmpty(cboYear.Items)
                    Dim bindYears = GetType(VatReturnControl).GetMethod("BindYearOptions", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    bindYears.Invoke(vatCtrl, New Object() {New Integer() {2025, 2026, 2027}, 2025})
                    Assert.Equal(2025, Convert.ToInt32(cboYear.SelectedItem))
                    bindYears.Invoke(vatCtrl, New Object() {New Integer() {2024, 2025, 2026}, 2025})
                    Assert.Equal(2025, Convert.ToInt32(cboYear.SelectedItem))
                End Using
            Finally
                UiPreviewContext.IsPreviewMode = prevPreview
            End Try
        End Sub

        <Fact>
        Public Sub FinancialPeriodsDialog_FormatsPhtBoundsAndGatesCloseButtonBySelection()
            Dim octBounds = FinancialPeriodsDialog.FormatPeriodBoundsPht(
                New DateTime(2026, 9, 30, 16, 0, 0, DateTimeKind.Utc),
                New DateTime(2026, 10, 31, 16, 0, 0, DateTimeKind.Utc))
            Assert.Equal("2026-10-01 00:00", octBounds.StartPht)
            Assert.Equal("2026-10-31 23:59", octBounds.EndPht)

            Dim nonMidnight = FinancialPeriodsDialog.FormatPeriodBoundsPht(
                New DateTime(2026, 9, 30, 16, 0, 0, DateTimeKind.Utc),
                New DateTime(2026, 10, 31, 15, 30, 0, DateTimeKind.Utc))
            Assert.Equal("2026-10-31 23:30", nonMidnight.EndPht)

            Dim equalBounds = FinancialPeriodsDialog.FormatPeriodBoundsPht(
                New DateTime(2026, 9, 30, 16, 0, 0, DateTimeKind.Utc),
                New DateTime(2026, 9, 30, 16, 0, 0, DateTimeKind.Utc))
            Assert.Equal(("2026-10-01 00:00", "2026-10-01 00:00"), equalBounds)

            SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
            Using dlg As New FinancialPeriodsDialog(Nothing)
                Dim dgv = DirectCast(dlg.Controls.Find("dgvPeriods", True)(0), DataGridView)
                Dim btnReady = DirectCast(dlg.Controls.Find("btnCheckReadiness", True)(0), Button)
                Dim btnClose = DirectCast(dlg.Controls.Find("btnCloseSelected", True)(0), Button)

                Assert.Equal("Start (PHT)", dgv.Columns("colStart").HeaderText)
                Assert.Equal("End (PHT)", dgv.Columns("colEnd").HeaderText)
                Assert.False(btnReady.Enabled)
                Assert.False(btnClose.Enabled)

                Dim closedRow As Integer = dgv.Rows.Add("2026-10", octBounds.StartPht, octBounds.EndPht, "Closed", "acc")
                dgv.Rows(closedRow).Tag = New FinancialPeriod() With {.Id = 1, .IsClosed = True}
                Dim openRow As Integer = dgv.Rows.Add("2026-11", "2026-11-01 00:00", "2026-11-30 23:59", "Open", "acc")
                dgv.Rows(openRow).Tag = New FinancialPeriod() With {.Id = 2, .IsClosed = False}

                dgv.ClearSelection()
                Assert.False(btnReady.Enabled)
                Assert.False(btnClose.Enabled)

                dgv.Rows(closedRow).Selected = True
                Assert.True(btnReady.Enabled)
                Assert.False(btnClose.Enabled)

                dgv.Rows(openRow).Selected = True
                Assert.True(btnReady.Enabled)
                Assert.True(btnClose.Enabled)
            End Using
        End Sub

        <Fact>
        Public Sub VatReturnControl_HighlightsTaxPayableAndDemotesGenerateWhenFiled()
            SessionContext.InitializeSession(7, "accountant", UserRole.Accountant, PermissionCodes.AllCodes)
            Using vatCtrl As New VatReturnControl(Nothing)
                Dim bindMethod = GetType(VatReturnControl).GetMethod("BindReturn", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                Dim curField = GetType(VatReturnControl).GetField("_currentReturn", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                Dim callout = DirectCast(vatCtrl.Controls.Find("tlpPayableCallout", True)(0), TableLayoutPanel)
                Dim lblVal = DirectCast(vatCtrl.Controls.Find("lblPayableVal", True)(0), Label)
                Dim lblSummary = DirectCast(vatCtrl.Controls.Find("lblSummary", True)(0), Label)
                Dim btnGen = DirectCast(vatCtrl.Controls.Find("btnGenerate", True)(0), Button)
                Dim btnAmend = DirectCast(vatCtrl.Controls.Find("btnAmend", True)(0), Button)

                curField.SetValue(vatCtrl, Nothing)
                bindMethod.Invoke(vatCtrl, New Object() {Nothing})
                Assert.False(callout.Visible)
                Assert.True(btnGen.Enabled)
                Assert.Equal(UiThemePalette.Primary, btnGen.BackColor)

                Dim filedRet As New VatReturn() With {
                    .Id = 1,
                    .Year = 2026,
                    .Period = 12,
                    .FormType = BirFormType.Form2550M,
                    .FilingStatus = VatFilingStatus.Filed,
                    .TotalVatableSales = 85000D,
                    .TotalVatExemptSales = 24000D,
                    .TotalOutputVat = 10200D,
                    .TotalVatablePurchases = 50000D,
                    .TotalInputVat = 6000D,
                    .VatPayable = 4200D,
                    .Lines = Array.Empty(Of VatReturnLine)()
                }
                curField.SetValue(vatCtrl, filedRet)
                bindMethod.Invoke(vatCtrl, New Object() {filedRet})

                Assert.True(callout.Visible)
                Assert.Equal("₱4,200.00", lblVal.Text)
                Assert.DoesNotContain("Tax Payable", lblSummary.Text, StringComparison.Ordinal)
                Assert.False(btnGen.Enabled)
                Assert.Equal(UiThemePalette.Surface, btnGen.BackColor)
                Assert.True(btnAmend.Enabled)
                Assert.Equal(UiThemePalette.Surface, btnAmend.BackColor)
            End Using
        End Sub

        <Fact>
        Public Sub TaxSettingsAndDatabaseBackup_ApplyWidenedWidthsAndSuperAdminCopyGate()
            SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.ACC_VIEW})
            Using taxCtrl As New TaxSettingsControl(Nothing)
                Dim lblPct = DirectCast(taxCtrl.Controls.Find("lblPctRateCap", True)(0), Label)
                Dim tlpForm = DirectCast(taxCtrl.Controls.Find("tlpForm", True)(0), TableLayoutPanel)
                Dim tblCenter = DirectCast(taxCtrl.Controls.Find("tblCenter", True)(0), TableLayoutPanel)
                Assert.Equal("Non-VAT Percentage Rate (decimal)", lblPct.Text)
                Assert.Equal(240.0F, tlpForm.ColumnStyles(0).Width)
                Assert.Equal(700.0F, tblCenter.ColumnStyles(1).Width)
            End Using

            Using backupOwner As New DatabaseBackupControl(Nothing)
                backupOwner.ApplyRoleAccess()
                Dim tblCenter = DirectCast(backupOwner.Controls.Find("tblCenter", True)(0), TableLayoutPanel)
                Dim txtRunbook = DirectCast(backupOwner.Controls.Find("txtRunbook", True)(0), TextBox)
                Dim btnCopy = DirectCast(backupOwner.Controls.Find("btnCopyRunbook", True)(0), Button)
                Assert.Equal(860.0F, tblCenter.ColumnStyles(1).Width)
                Assert.Equal(800, txtRunbook.Width)
                Assert.False(btnCopy.Visible)
                Assert.False(btnCopy.Enabled)
            End Using

            SessionContext.InitializeSession(3, "superadmin", UserRole.SuperAdmin, PermissionCodes.AllCodes)
            Using backupAdmin As New DatabaseBackupControl(Nothing)
                backupAdmin.ApplyRoleAccess()
                Dim btnCopy = DirectCast(backupAdmin.Controls.Find("btnCopyRunbook", True)(0), Button)
                Assert.True(btnCopy.Visible)
                Assert.True(btnCopy.Enabled)
            End Using
        End Sub

        <Fact>
        Public Sub AccountingShellHelper_HighlightSegmentedButtons_UpdatesHoverAndDownColors()
            Using host As New FlowLayoutPanel()
                Dim buttons = AccountingShellHelper.BuildSegmentedBar(
                    host,
                    {("TabA", "btnSegA"), ("TabB", "btnSegB")},
                    Function(k) Task.CompletedTask)

                AccountingShellHelper.HighlightSegmentedButtons(buttons, "TabA")
                Assert.Equal(UiThemePalette.Primary, buttons("TabA").BackColor)
                Assert.Equal(Color.White, buttons("TabA").ForeColor)
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabA").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabA").FlatAppearance.MouseDownBackColor)
                Assert.Equal(UiThemePalette.Surface, buttons("TabB").BackColor)
                Assert.Equal(UiThemePalette.Text, buttons("TabB").ForeColor)
                Assert.Equal(UiThemePalette.SurfaceMuted, buttons("TabB").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.SelectionTint, buttons("TabB").FlatAppearance.MouseDownBackColor)

                AccountingShellHelper.HighlightSegmentedButtons(buttons, "TabB")
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabB").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabB").FlatAppearance.MouseDownBackColor)
                Assert.Equal(UiThemePalette.SurfaceMuted, buttons("TabA").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.SelectionTint, buttons("TabA").FlatAppearance.MouseDownBackColor)
            End Using
        End Sub

        <Fact>
        Public Sub OwnerDashboardControl_RendersDistinctHighContrastMetricCaptions()
            SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.ACC_VIEW})

            Using host As New Form()
                host.FormBorderStyle = FormBorderStyle.None
                host.ClientSize = New Size(1015, 567)
                host.ShowInTaskbar = False
                host.StartPosition = FormStartPosition.Manual
                host.Location = New Point(-10000, -10000)

                Using ctrl As New OwnerDashboardControl(Nothing)
                    ctrl.Dock = DockStyle.Fill
                    host.Controls.Add(ctrl)
                    host.Show()
                    host.ClientSize = New Size(1015, 567)
                    ctrl.PerformLayout()

                    Dim dto As New OwnerDashboardSummaryDto() With {
                        .AsOfUtc = New DateTime(2026, 12, 2, 6, 0, 0, DateTimeKind.Utc),
                        .PlainLanguageSummary = "Net profit is ₱29,700.00 (27.47% gross margin).",
                        .UnpaidApBalance = 24500D,
                        .OverdueApCount = 1,
                        .ApproachingApDueCount = 2,
                        .OpenPoCount = 3,
                        .TotalInventoryValuation = 185400D,
                        .ActiveSkuCount = 20,
                        .LowStockAlertCount = 2,
                        .TodayGrossSales = 6420D,
                        .MonthGrossSales = 148200D,
                        .YtdGrossSales = 982500D,
                        .TotalArBalance = 14200D,
                        .OverdueArCount = 1,
                        .MonthNetIncome = 29700D,
                        .MonthShrinkageExpenses = 1200D,
                        .MonthOperatingExpenses = 6400D,
                        .LatestVatReturnSummary = "Form 2550M (2026-11, Rev #0): Filed — ₱4,210.00",
                        .Alerts = Array.Empty(Of FinancialAlertDto)()
                    }
                    Dim bindMethod = GetType(OwnerDashboardControl).GetMethod("BindDto", System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic)
                    Assert.NotNull(bindMethod)
                    bindMethod.Invoke(ctrl, New Object() {dto})
                    ctrl.PerformLayout()
                    Application.DoEvents()

                    Dim expected = New(CardName As String, CapName As String, CapText As String, BodyName As String)() {
                        ("pnlPur", "lblPurMetricCap", "Unpaid AP Balance", "lblPurBody"),
                        ("pnlInv", "lblInvMetricCap", "Total Inventory Valuation", "lblInvBody"),
                        ("pnlSales", "lblSalesMetricCap", "Today Gross Sales (Manila)", "lblSalesBody"),
                        ("pnlAcc", "lblAccMetricCap", "Month Net Income", "lblAccBody")
                    }

                    For Each item In expected
                        Dim card = DirectCast(ctrl.Controls.Find(item.CardName, True)(0), VistaCardPanel)
                        Dim lblCap = DirectCast(card.Controls.Find(item.CapName, True)(0), Label)
                        Dim lblBody = DirectCast(card.Controls.Find(item.BodyName, True)(0), Label)

                        Assert.Same(UiThemePalette.HeaderFont, lblCap.Font)
                        Assert.Equal(UiThemePalette.Text, lblCap.ForeColor)
                        Assert.Equal(item.CapText, lblCap.Text)
                        Assert.False(lblCap.UseMnemonic)
                        Assert.DoesNotContain(item.CapText, lblBody.Text, StringComparison.Ordinal)

                        For Each childLbl As Label In GetAllControls(card).OfType(Of Label)()
                            Assert.True(childLbl.Right <= card.ClientSize.Width,
                                $"{childLbl.Name} right ({childLbl.Right}) exceeded {card.Name} width ({card.ClientSize.Width}).")
                            Assert.True(childLbl.Bottom <= card.ClientSize.Height,
                                $"{childLbl.Name} bottom ({childLbl.Bottom}) exceeded {card.Name} height ({card.ClientSize.Height}).")
                        Next
                    Next
                End Using
            End Using
        End Sub
    End Class
End Namespace
