Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Exporting
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.UI

Public Class FinancialStatementsControl
    Implements IAccountingModuleControl

    Public Event DataMutated As EventHandler

    Private ReadOnly _incomeService As IncomeStatementService
    Private ReadOnly _vatService As VatReportingService
    Private ReadOnly _statementsService As FinancialStatementsService

    Private _segButtons As Dictionary(Of String, Button)
    Private _activeSubTab As String = "Income Statement"
    Private _embeddedIncomeCtrl As IncomeStatementControl
    Private _lastRecon As SubLedgerReconciliationSummary
    Private _lastBalanceSheet As BalanceSheetReport
    Private _lastCashFlow As CashFlowReport
    Private _lastAging As CombinedAgingReport
    Private _loadCts As CancellationTokenSource

    Public Sub New(
        incomeService As IncomeStatementService,
        vatService As VatReportingService,
        statementsService As FinancialStatementsService)

        InitializeComponent()
        _incomeService = incomeService
        _vatService = vatService
        _statementsService = statementsService

        Dim todayManila As Date = ManilaBusinessClock.TodayManila()
        dtpFrom.Value = New Date(todayManila.Year, todayManila.Month, 1)
        dtpTo.Value = todayManila

        _segButtons = AccountingShellHelper.BuildSegmentedBar(
            flpSegmented,
            {
                ("Income Statement", "btnSegIncomeStatement"),
                ("Balance Sheet", "btnSegBalanceSheet"),
                ("Cash Flow", "btnSegCashFlow"),
                ("AR & AP Aging", "btnSegArApAging")
            },
            AddressOf SelectSubTabAsync)

        ApplyTheme()
        EnsureIncomeControl()
        ApplySubTabChrome("Income Statement")
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlStatementFilters.CardPaddingLogical = 6
        pnlGridCard.CardPaddingLogical = 1
        lblFrom.Font = UiThemePalette.BodyFont
        lblFrom.ForeColor = UiThemePalette.Muted
        lblTo.Font = UiThemePalette.BodyFont
        lblTo.ForeColor = UiThemePalette.Muted
        lblStatementSummary.Font = UiThemePalette.HeaderFont
        lblStatementSummary.ForeColor = UiThemePalette.Primary

        VistaControlStyling.StyleSecondaryButton(btnReconBadge, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnExportTools, UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnLoadStatement, UiDensityProfile.ErpOperational)
        dgvStatements.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvStatements.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    End Sub

    Private Sub EnsureIncomeControl()
        If _embeddedIncomeCtrl Is Nothing Then
            _embeddedIncomeCtrl = New IncomeStatementControl(_incomeService, _vatService) With {
                .IsEmbeddedInComposite = True,
                .Dock = DockStyle.Fill
            }
            AddHandler _embeddedIncomeCtrl.DataMutated, Sub(s, e) RaiseEvent DataMutated(Me, EventArgs.Empty)
            pnlBodyHost.Controls.Add(_embeddedIncomeCtrl)
        End If
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
        _embeddedIncomeCtrl?.ApplyRoleAccess()
    End Sub

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
        _embeddedIncomeCtrl?.CancelPendingRefresh()
        If _loadCts IsNot Nothing Then
            Try
                _loadCts.Cancel()
            Catch
            End Try
            _loadCts.Dispose()
            _loadCts = Nothing
        End If
    End Sub

    Public Async Function SelectSubTabAsync(subTabKey As String) As Task
        Dim normalized As String = "Income Statement"
        If String.Equals(subTabKey, "Balance Sheet", StringComparison.OrdinalIgnoreCase) Then
            normalized = "Balance Sheet"
        ElseIf String.Equals(subTabKey, "Cash Flow", StringComparison.OrdinalIgnoreCase) Then
            normalized = "Cash Flow"
        ElseIf String.Equals(subTabKey, "AR & AP Aging", StringComparison.OrdinalIgnoreCase) Then
            normalized = "AR & AP Aging"
        End If
        ApplySubTabChrome(normalized)
        Await ReloadAsync(CancellationToken.None)
    End Function

    Private Sub ApplySubTabChrome(subTabKey As String)
        _activeSubTab = subTabKey
        AccountingShellHelper.HighlightSegmentedButtons(_segButtons, subTabKey)

        Dim isIncome As Boolean = String.Equals(subTabKey, "Income Statement", StringComparison.Ordinal)
        Dim isCashFlow As Boolean = String.Equals(subTabKey, "Cash Flow", StringComparison.Ordinal)

        If _embeddedIncomeCtrl IsNot Nothing Then
            _embeddedIncomeCtrl.Visible = isIncome
        End If
        tlpStatementView.Visible = Not isIncome
        lblFrom.Visible = isCashFlow
        dtpFrom.Visible = isCashFlow
        lblTo.Text = If(isCashFlow, "To:", "As Of:")
    End Sub

    Public Async Function ReloadAsync(ct As CancellationToken) As Task Implements IAccountingModuleControl.ReloadAsync
        CancelPendingRefresh()
        _loadCts = CancellationTokenSource.CreateLinkedTokenSource(ct)
        Dim token As CancellationToken = _loadCts.Token

        Try
            If _statementsService IsNot Nothing Then
                Dim asOf As Date = dtpTo.Value.Date
                _lastRecon = Await _statementsService.GetSubLedgerReconciliationAsync(ReportPeriodScope.Monthly, asOf.Year, asOf.Month, token)
                UpdateReconBadge()
            End If

            Select Case _activeSubTab
                Case "Income Statement"
                    If _embeddedIncomeCtrl IsNot Nothing AndAlso _incomeService IsNot Nothing Then
                        Await _embeddedIncomeCtrl.ReloadAsync(token)
                    End If
                Case "Balance Sheet"
                    If _statementsService Is Nothing Then Return
                    _lastBalanceSheet = Await _statementsService.GetBalanceSheetAsync(dtpTo.Value.Date, token)
                    BindBalanceSheet()
                Case "Cash Flow"
                    If _statementsService Is Nothing Then Return
                    If dtpFrom.Value.Date > dtpTo.Value.Date Then
                        UiPreviewContext.ShowWarning(FindForm(), "Start date ('From:') must not be after end date ('To:').", "Financial Statements")
                        Return
                    End If
                    _lastCashFlow = Await _statementsService.GetCashFlowStatementByRangeAsync(dtpFrom.Value.Date, dtpTo.Value.Date, token)
                    BindCashFlow()
                Case "AR & AP Aging"
                    If _statementsService Is Nothing Then Return
                    _lastAging = Await _statementsService.GetCombinedAgingAsync(dtpTo.Value.Date, token)
                    BindAging()
            End Select
        Catch ex As OperationCanceledException
        Catch ex As Exception
            UiPreviewContext.ShowWarning(FindForm(), ex.Message, "Financial Statements")
        End Try
    End Function

    Private Sub UpdateReconBadge()
        If _lastRecon Is Nothing Then Return
        If _lastRecon.IsReconciled Then
            btnReconBadge.Text = "Reconciled ✓"
            btnReconBadge.BackColor = UiThemePalette.SuccessBg
            btnReconBadge.ForeColor = UiThemePalette.Primary
            btnReconBadge.FlatAppearance.BorderColor = UiThemePalette.Primary
        Else
            Dim badCount As Integer = _lastRecon.Items.Where(Function(i) Not i.IsReconciled).Count()
            btnReconBadge.Text = $"Variance ({badCount})"
            btnReconBadge.BackColor = UiThemePalette.DangerBg
            btnReconBadge.ForeColor = UiThemePalette.DangerText
            btnReconBadge.FlatAppearance.BorderColor = UiThemePalette.Danger
        End If
    End Sub

    Private Sub BindBalanceSheet()
        dgvStatements.Columns.Clear()
        Dim cSec = dgvStatements.AddNotSortableColumn("colSec", "Section", 110, VistaColumnKind.CriticalData)
        cSec.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cSec.Width = VistaDpiHelper.ScalePx(110, Me)

        Dim cCode = dgvStatements.AddNotSortableColumn("colCode", "Code", 78, VistaColumnKind.CriticalData)
        cCode.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cCode.Width = VistaDpiHelper.ScalePx(78, Me)

        Dim cName = dgvStatements.AddNotSortableColumn("colName", "Account", 260, VistaColumnKind.EllipsizableText)
        cName.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        cName.MinimumWidth = VistaDpiHelper.ScalePx(200, Me)

        Dim cAmt = dgvStatements.AddNotSortableColumn("colAmt", "Amount (₱)", 140, VistaColumnKind.CriticalData)
        cAmt.ApplyCurrencyColumn()
        cAmt.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cAmt.Width = VistaDpiHelper.ScalePx(140, Me)

        dgvStatements.Rows.Clear()
        If _lastBalanceSheet Is Nothing Then Return
        For Each item In _lastBalanceSheet.Assets
            dgvStatements.Rows.Add("Asset", item.AccountCode, item.AccountName, item.Amount)
        Next
        dgvStatements.Rows.Add("Asset", String.Empty, "Total Assets", _lastBalanceSheet.TotalAssets)
        For Each item In _lastBalanceSheet.Liabilities
            dgvStatements.Rows.Add("Liability", item.AccountCode, item.AccountName, item.Amount)
        Next
        dgvStatements.Rows.Add("Liability", String.Empty, "Total Liabilities", _lastBalanceSheet.TotalLiabilities)
        For Each item In _lastBalanceSheet.Equity
            dgvStatements.Rows.Add("Equity", item.AccountCode, item.AccountName, item.Amount)
        Next
        dgvStatements.Rows.Add("Equity", String.Empty, "Total Equity", _lastBalanceSheet.TotalEquity)

        lblStatementSummary.Text = $"Assets: ₱{_lastBalanceSheet.TotalAssets:N2} | Liabilities: ₱{_lastBalanceSheet.TotalLiabilities:N2} | Equity: ₱{_lastBalanceSheet.TotalEquity:N2} ({If(_lastBalanceSheet.IsBalanced, "Balanced", "Out of Balance")})"
        lblStatementSummary.ForeColor = If(_lastBalanceSheet.IsBalanced, UiThemePalette.Primary, UiThemePalette.DangerText)
    End Sub

    Private Sub BindCashFlow()
        dgvStatements.Columns.Clear()
        Dim cSec = dgvStatements.AddNotSortableColumn("colSec", "Activity", 160, VistaColumnKind.CriticalData)
        cSec.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cSec.Width = VistaDpiHelper.ScalePx(160, Me)

        Dim cDesc = dgvStatements.AddNotSortableColumn("colDesc", "Line Item", 280, VistaColumnKind.EllipsizableText)
        cDesc.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        cDesc.MinimumWidth = VistaDpiHelper.ScalePx(220, Me)

        Dim cAmt = dgvStatements.AddNotSortableColumn("colAmt", "Amount (₱)", 140, VistaColumnKind.CriticalData)
        cAmt.ApplyCurrencyColumn()
        cAmt.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cAmt.Width = VistaDpiHelper.ScalePx(140, Me)

        dgvStatements.Rows.Clear()
        If _lastCashFlow Is Nothing Then Return
        dgvStatements.Rows.Add("Operating", "Net Income", _lastCashFlow.NetIncome)
        For Each item In _lastCashFlow.NonCashAdjustments
            dgvStatements.Rows.Add("Non-Cash Adj.", item.Label, item.Amount)
        Next
        For Each item In _lastCashFlow.WorkingCapitalChanges
            dgvStatements.Rows.Add("Working Capital", item.Label, item.Amount)
        Next
        dgvStatements.Rows.Add("Operating", "Net Cash Provided by Operating Activities", _lastCashFlow.NetOperatingCashFlow)
        For Each item In _lastCashFlow.InvestingActivities
            dgvStatements.Rows.Add("Investing", item.Label, item.Amount)
        Next
        dgvStatements.Rows.Add("Investing", "Net Cash Used in Investing Activities", _lastCashFlow.NetInvestingCashFlow)
        For Each item In _lastCashFlow.FinancingActivities
            dgvStatements.Rows.Add("Financing", item.Label, item.Amount)
        Next
        dgvStatements.Rows.Add("Financing", "Net Cash Provided by Financing Activities", _lastCashFlow.NetFinancingCashFlow)
        dgvStatements.Rows.Add("Summary", "Beginning Cash (1010 + 1020 + 1030)", _lastCashFlow.BeginningCash)
        dgvStatements.Rows.Add("Summary", "Ending Cash", _lastCashFlow.EndingCash)

        lblStatementSummary.Text = $"Ending Cash: ₱{_lastCashFlow.EndingCash:N2} | GL Cash: ₱{_lastCashFlow.ExpectedEndingCash:N2} ({If(_lastCashFlow.IsReconciled, "Reconciled", "Variance")})"
        lblStatementSummary.ForeColor = If(_lastCashFlow.IsReconciled, UiThemePalette.Primary, UiThemePalette.DangerText)
    End Sub

    Private Sub BindAging()
        dgvStatements.Columns.Clear()
        Dim colType = dgvStatements.AddNotSortableColumn("colType", "Ledger", 72, VistaColumnKind.CriticalData)
        colType.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colType.Width = VistaDpiHelper.ScalePx(72, Me)

        Dim cParty = dgvStatements.AddNotSortableColumn("colParty", "Customer / Supplier", 210, VistaColumnKind.EllipsizableText)
        cParty.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        cParty.MinimumWidth = VistaDpiHelper.ScalePx(180, Me)

        Dim cAge = dgvStatements.AddNotSortableColumn("colAge", "Age (d)", 70, VistaColumnKind.CriticalData)
        cAge.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cAge.Width = VistaDpiHelper.ScalePx(70, Me)

        For Each b In {("col0", "0–30"), ("col31", "31–60"), ("col61", "61–90"), ("col90", "90+"), ("colBal", "Balance")}
            Dim col = dgvStatements.AddNotSortableColumn(b.Item1, b.Item2, 100, VistaColumnKind.CriticalData)
            col.ApplyCurrencyColumn()
            col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
            col.Width = VistaDpiHelper.ScalePx(100, Me)
        Next

        dgvStatements.Rows.Clear()
        If _lastAging Is Nothing Then Return
        For Each r In _lastAging.ArRows
            dgvStatements.Rows.Add("AR", r.PartyName, r.AgeDays, r.Bucket0To30, r.Bucket31To60, r.Bucket61To90, r.Bucket90Plus, r.Balance)
        Next
        For Each r In _lastAging.ApRows
            dgvStatements.Rows.Add("AP", r.PartyName, r.AgeDays, r.Bucket0To30, r.Bucket31To60, r.Bucket61To90, r.Bucket90Plus, r.Balance)
        Next
        lblStatementSummary.Text = $"Total AR (Utang): ₱{_lastAging.ArTotal:N2} | Total AP (Payables): ₱{_lastAging.ApTotal:N2}"
        lblStatementSummary.ForeColor = UiThemePalette.Primary
    End Sub

    Private Async Sub btnLoadStatement_Click(sender As Object, e As EventArgs) Handles btnLoadStatement.Click
        Await ReloadAsync(CancellationToken.None)
    End Sub

    Private Sub btnReconBadge_Click(sender As Object, e As EventArgs) Handles btnReconBadge.Click
        ShowReconciliationDetails()
    End Sub

    Private Sub ShowReconciliationDetails()
        If _lastRecon Is Nothing Then Return
        Using dlg As New SubLedgerReconciliationDialog(_lastRecon)
            dlg.ShowDialog(FindForm())
        End Using
    End Sub

    Private Sub btnExportTools_Click(sender As Object, e As EventArgs) Handles btnExportTools.Click
        Dim canPdf As Boolean = (_activeSubTab = "Balance Sheet" AndAlso _lastBalanceSheet IsNot Nothing) OrElse
                                (_activeSubTab = "Cash Flow" AndAlso _lastCashFlow IsNot Nothing) OrElse
                                (_activeSubTab = "AR & AP Aging" AndAlso _lastAging IsNot Nothing)
        AccountingShellHelper.ShowToolsMenu(btnExportTools, {
            ("Sub-Ledger Reconciliation Details...", _lastRecon IsNot Nothing, Sub() ShowReconciliationDetails()),
            ("Export Current Statement PDF...", canPdf, Sub() ExportCurrentPdfAsync())
        })
    End Sub

    Private Async Sub ExportCurrentPdfAsync()
        Try
            Dim seller As VatConfigurationSnapshot = If(_vatService IsNot Nothing, Await _vatService.GetVatConfigurationAsync(), New VatConfigurationSnapshot() With {.BusinessName = "VISTA Agricultural Retail"})
            Dim res = If(_activeSubTab = "Balance Sheet" AndAlso _lastBalanceSheet IsNot Nothing, QuestPdfReportExporter.GenerateBalanceSheetPdf(_lastBalanceSheet, seller),
                      If(_activeSubTab = "Cash Flow" AndAlso _lastCashFlow IsNot Nothing, QuestPdfReportExporter.GenerateCashFlowPdf(_lastCashFlow, seller),
                      If(_activeSubTab = "AR & AP Aging" AndAlso _lastAging IsNot Nothing, QuestPdfReportExporter.GenerateCombinedAgingPdf(_lastAging, seller), Nothing)))
            If res IsNot Nothing Then
                Using dlg As New ReportPreviewDialog(res)
                    dlg.ShowDialog(FindForm())
                End Using
            End If
        Catch ex As Exception
            UiPreviewContext.ShowWarning(FindForm(), ex.Message, "Export PDF")
        End Try
    End Sub
End Class
