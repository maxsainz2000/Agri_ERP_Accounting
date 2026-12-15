Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Exporting
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class GeneralLedgerControl
    Implements IAccountingModuleControl

    Public Event DataMutated As EventHandler

    Private ReadOnly _glService As GeneralLedgerService
    Private ReadOnly _statementsService As FinancialStatementsService
    Private ReadOnly _vatService As VatReportingService

    Private _segButtons As Dictionary(Of String, Button)
    Private _activeSubTab As String = "Journal Entries"
    Private _accounts As IReadOnlyList(Of ChartOfAccount) = Array.Empty(Of ChartOfAccount)()
    Private _currentEntries As IReadOnlyList(Of JournalEntry) = Array.Empty(Of JournalEntry)()
    Private _currentLedger As AccountLedgerReportDto
    Private _currentTrialBalance As TrialBalanceReport
    Private _loadCts As CancellationTokenSource

    Public Sub New(
        glService As GeneralLedgerService,
        statementsService As FinancialStatementsService,
        vatService As VatReportingService)

        InitializeComponent()
        _glService = glService
        _statementsService = statementsService
        _vatService = vatService

        Dim todayManila As Date = ManilaBusinessClock.TodayManila()
        dtpFrom.Value = New Date(todayManila.Year, todayManila.Month, 1)
        dtpTo.Value = todayManila

        cboEntryType.Items.AddRange(New Object() {"All Types", "Opening", "Operational", "Adjusting", "Closing"})
        cboEntryType.SelectedIndex = 0
        cboTbMode.DataSource = [Enum].GetValues(GetType(TrialBalanceMode))
        cboTbMode.SelectedItem = TrialBalanceMode.Adjusted

        _segButtons = AccountingShellHelper.BuildSegmentedBar(
            flpSegmented,
            {
                ("Journal Entries", "btnSegJournalEntries"),
                ("Account Ledger", "btnSegAccountLedger"),
                ("Trial Balance", "btnSegTrialBalance")
            },
            AddressOf SelectSubTabAsync)

        ApplyTheme()
        ConfigureEntryGrids()
        ApplySubTabChrome("Journal Entries")
        ApplyRoleAccess()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlFilters.CardPaddingLogical = 6
        pnlEntriesCard.CardPaddingLogical = 1
        pnlLinesCard.CardPaddingLogical = 1
        pnlSingleCard.CardPaddingLogical = 1
        lblStatusSummary.Font = UiThemePalette.HeaderFont
        lblStatusSummary.ForeColor = UiThemePalette.Primary

        For Each lbl As Label In {lblAccount, lblTbMode, lblEntryType, lblFrom, lblTo}
            lbl.Font = UiThemePalette.BodyFont
            lbl.ForeColor = UiThemePalette.Muted
        Next

        VistaControlStyling.StylePrimaryButton(btnAdjustingEntry, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnReverseEntry, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnExportTools, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnApplyFilter, UiDensityProfile.ErpOperational)
        dgvEntries.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvEntries.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvLines.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvLines.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvSingle.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvSingle.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
        Dim canPost As Boolean = SessionContext.HasPermission(PermissionCodes.ACC_GL_POST) AndAlso SessionContext.CurrentRole <> UserRole.Owner
        btnAdjustingEntry.Visible = canPost
        UpdateReverseButtonState()
    End Sub

    Private Sub UpdateReverseButtonState()
        Dim canPost As Boolean = SessionContext.HasPermission(PermissionCodes.ACC_GL_POST) AndAlso SessionContext.CurrentRole <> UserRole.Owner
        Dim isJournal As Boolean = String.Equals(_activeSubTab, "Journal Entries", StringComparison.Ordinal)
        btnReverseEntry.Visible = canPost AndAlso isJournal
        If Not btnReverseEntry.Visible OrElse dgvEntries.SelectedRows.Count = 0 Then
            btnReverseEntry.Enabled = False
            Return
        End If
        Dim je = TryCast(dgvEntries.SelectedRows(0).Tag, JournalEntry)
        btnReverseEntry.Enabled = (je IsNot Nothing AndAlso je.EntryType = JournalEntryType.Adjusting AndAlso Not je.IsReversed AndAlso Not je.ReversedJournalEntryId.HasValue)
    End Sub

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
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
        Dim normalized As String = If(
            String.Equals(subTabKey, "Account Ledger", StringComparison.OrdinalIgnoreCase), "Account Ledger",
            If(String.Equals(subTabKey, "Trial Balance", StringComparison.OrdinalIgnoreCase), "Trial Balance", "Journal Entries"))
        ApplySubTabChrome(normalized)
        Await ReloadAsync(CancellationToken.None)
    End Function

    Private Sub ApplySubTabChrome(subTabKey As String)
        _activeSubTab = subTabKey
        AccountingShellHelper.HighlightSegmentedButtons(_segButtons, subTabKey)

        Dim isJournal As Boolean = String.Equals(subTabKey, "Journal Entries", StringComparison.Ordinal)
        Dim isLedger As Boolean = String.Equals(subTabKey, "Account Ledger", StringComparison.Ordinal)
        Dim isTb As Boolean = String.Equals(subTabKey, "Trial Balance", StringComparison.Ordinal)

        lblAccount.Visible = isLedger
        cboAccount.Visible = isLedger
        lblTbMode.Visible = isTb
        cboTbMode.Visible = isTb
        lblEntryType.Visible = isJournal
        cboEntryType.Visible = isJournal
        lblFrom.Visible = Not isTb
        dtpFrom.Visible = Not isTb
        lblTo.Text = If(isTb, "As Of:", "To:")

        tlpJournalSplit.Visible = isJournal
        pnlSingleCard.Visible = Not isJournal
        UpdateReverseButtonState()
    End Sub

    Public Async Function ReloadAsync(ct As CancellationToken) As Task Implements IAccountingModuleControl.ReloadAsync
        If _glService Is Nothing Then Return
        CancelPendingRefresh()
        _loadCts = CancellationTokenSource.CreateLinkedTokenSource(ct)
        Dim token As CancellationToken = _loadCts.Token

        Try
            If _accounts.Count = 0 Then
                _accounts = Await _glService.GetChartOfAccountsAsync(False, token)
                PopulateAccountCombo()
            End If

            Select Case _activeSubTab
                Case "Journal Entries"
                    Dim startUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(dtpFrom.Value.Date).StartUtc
                    Dim endUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(dtpTo.Value.Date).EndUtcExclusive
                    Dim filterType As JournalEntryType? = Nothing
                    If cboEntryType.SelectedIndex > 0 Then
                        filterType = CType(cboEntryType.SelectedIndex, JournalEntryType)
                    End If
                    _currentEntries = Await _glService.GetJournalEntriesAsync(
                        New JournalEntryFilter() With {
                            .StartUtc = startUtc,
                            .EndUtcExclusive = endUtc,
                            .EntryType = filterType,
                            .Limit = 500
                        }, token)
                    BindJournalEntriesGrid()
                Case "Account Ledger"
                    Dim code As String = If(TryCast(cboAccount.SelectedItem, AccountOption)?.Code, GlAccountCodes.CashOnHand)
                    _currentLedger = Await _glService.GetAccountLedgerAsync(code, dtpFrom.Value.Date, dtpTo.Value.Date, token)
                    BindAccountLedgerGrid()
                Case "Trial Balance"
                    If _statementsService Is Nothing Then Return
                    Dim mode As TrialBalanceMode = DirectCast(cboTbMode.SelectedItem, TrialBalanceMode)
                    _currentTrialBalance = Await _statementsService.GetTrialBalanceAsync(mode, dtpTo.Value.Date, token)
                    BindTrialBalanceGrid()
            End Select
        Catch ex As OperationCanceledException
        Catch ex As Exception
            UiPreviewContext.ShowWarning(FindForm(), ex.Message, "General Ledger")
        End Try
    End Function

    Public Sub LoadPreviewSampleData()
        Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
        _accounts = New ChartOfAccount() {
            New ChartOfAccount() With {.Id = 1, .AccountCode = GlAccountCodes.CashOnHand, .AccountName = "Cash on Hand", .AccountType = GlAccountType.Asset, .NormalBalance = GlNormalBalance.Debit, .CashFlowCategory = GlCashFlowCategory.Cash, .IsSystem = True, .AllowManualEntry = True, .IsActive = True},
            New ChartOfAccount() With {.Id = 2, .AccountCode = GlAccountCodes.SalesRevenue, .AccountName = "Sales Revenue", .AccountType = GlAccountType.Revenue, .NormalBalance = GlNormalBalance.Credit, .CashFlowCategory = GlCashFlowCategory.Excluded, .IsSystem = True, .AllowManualEntry = True, .IsActive = True}
        }
        PopulateAccountCombo()
        _currentEntries = New JournalEntry() {
            New JournalEntry() With {
                .Id = 1,
                .JournalNumber = "JE-POS-2026-0001",
                .EntryType = JournalEntryType.Operational,
                .SourceApp = "VISTA.PointOfSale",
                .SourceReference = "OR-2026-0001",
                .EntryDateUtc = nowUtc,
                .Description = "Counter sale OR-2026-0001",
                .TotalDebit = 1900D,
                .TotalCredit = 1900D,
                .Lines = New JournalEntryLine() {
                    New JournalEntryLine() With {.AccountCode = GlAccountCodes.CashOnHand, .AccountName = "Cash on Hand", .Debit = 1900D},
                    New JournalEntryLine() With {.AccountCode = GlAccountCodes.SalesRevenue, .AccountName = "Sales Revenue", .Credit = 1900D}
                }
            }
        }
        BindJournalEntriesGrid()
    End Sub

    Private Sub PopulateAccountCombo()
        cboAccount.Items.Clear()
        For Each acc As ChartOfAccount In _accounts.OrderBy(Function(a) a.AccountCode, StringComparer.Ordinal)
            cboAccount.Items.Add(New AccountOption() With {.Code = acc.AccountCode, .Display = $"{acc.AccountCode} — {acc.AccountName}"})
        Next
        If cboAccount.Items.Count > 0 Then cboAccount.SelectedIndex = 0
    End Sub

    Private Sub ConfigureEntryGrids()
        dgvEntries.Columns.Clear()
        Dim cNum = dgvEntries.AddNotSortableColumn("colNum", "Journal #", 142, VistaColumnKind.CriticalData)
        cNum.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cNum.Width = VistaDpiHelper.ScalePx(142, Me)

        Dim colDate = dgvEntries.AddNotSortableColumn("colDate", "Date (PHT)", 128, VistaColumnKind.CriticalData)
        colDate.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colDate.Width = VistaDpiHelper.ScalePx(128, Me)

        Dim colType = dgvEntries.AddNotSortableColumn("colType", "Type", 96, VistaColumnKind.CriticalData)
        colType.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colType.Width = VistaDpiHelper.ScalePx(96, Me)

        Dim cRef = dgvEntries.AddNotSortableColumn("colRef", "Reference", 130, VistaColumnKind.CriticalData)
        cRef.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cRef.Width = VistaDpiHelper.ScalePx(130, Me)

        Dim cDesc = dgvEntries.AddNotSortableColumn("colDesc", "Description", 200, VistaColumnKind.EllipsizableText)
        cDesc.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        cDesc.MinimumWidth = VistaDpiHelper.ScalePx(160, Me)

        Dim cAmt = dgvEntries.AddNotSortableColumn("colAmt", "Amount", 110, VistaColumnKind.CriticalData)
        cAmt.ApplyCurrencyColumn()
        cAmt.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cAmt.Width = VistaDpiHelper.ScalePx(110, Me)

        dgvLines.Columns.Clear()
        Dim lCode = dgvLines.AddNotSortableColumn("colLCode", "Code", 76, VistaColumnKind.CriticalData)
        lCode.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        lCode.Width = VistaDpiHelper.ScalePx(76, Me)

        Dim lAcc = dgvLines.AddNotSortableColumn("colLAcc", "Account", 210, VistaColumnKind.EllipsizableText)
        lAcc.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        lAcc.MinimumWidth = VistaDpiHelper.ScalePx(180, Me)

        Dim lMemo = dgvLines.AddNotSortableColumn("colLMemo", "Line Memo", 200, VistaColumnKind.EllipsizableText)
        lMemo.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        lMemo.MinimumWidth = VistaDpiHelper.ScalePx(140, Me)

        Dim lDr = dgvLines.AddNotSortableColumn("colLDr", "Debit", 112, VistaColumnKind.CriticalData)
        lDr.ApplyCurrencyColumn()
        lDr.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        lDr.Width = VistaDpiHelper.ScalePx(112, Me)

        Dim lCr = dgvLines.AddNotSortableColumn("colLCr", "Credit", 112, VistaColumnKind.CriticalData)
        lCr.ApplyCurrencyColumn()
        lCr.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        lCr.Width = VistaDpiHelper.ScalePx(112, Me)
    End Sub

    Private Sub BindJournalEntriesGrid()
        dgvEntries.Rows.Clear()
        dgvLines.Rows.Clear()
        For Each je As JournalEntry In _currentEntries
            Dim dtPht As String = AccountingDateNormalization.ToManilaDateTime(je.EntryDateUtc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            Dim idx As Integer = dgvEntries.Rows.Add(je.JournalNumber, dtPht, je.EntryType.ToString(), je.SourceReference, je.Description, je.TotalDebit)
            dgvEntries.Rows(idx).Tag = je
        Next
        If _currentEntries.Count = 0 Then
            lblStatusSummary.Text = $"No journal entries found for {dtpFrom.Value:yyyy-MM-dd} to {dtpTo.Value:yyyy-MM-dd}. Widen the From/To date range or select All Types and click Load."
            lblStatusSummary.ForeColor = UiThemePalette.Muted
        Else
            lblStatusSummary.Text = $"{_currentEntries.Count} journal entry(ies) loaded."
            lblStatusSummary.ForeColor = UiThemePalette.Primary
        End If
        If dgvEntries.Rows.Count > 0 Then
            dgvEntries.Rows(0).Selected = True
            BindSelectedEntryLines()
        End If
        UpdateReverseButtonState()
    End Sub

    Private Async Sub dgvEntries_SelectionChanged(sender As Object, e As EventArgs) Handles dgvEntries.SelectionChanged
        UpdateReverseButtonState()
        If dgvEntries.SelectedRows.Count = 0 Then Return
        Dim je = TryCast(dgvEntries.SelectedRows(0).Tag, JournalEntry)
        If je Is Nothing Then Return
        If (je.Lines Is Nothing OrElse je.Lines.Count = 0) AndAlso _glService IsNot Nothing Then
            Try
                Dim full = Await _glService.GetJournalEntryByIdAsync(je.Id)
                If full IsNot Nothing Then
                    je.Lines = full.Lines
                End If
            Catch
            End Try
        End If
        BindSelectedEntryLines()
    End Sub

    Private Sub BindSelectedEntryLines()
        dgvLines.Rows.Clear()
        If dgvEntries.SelectedRows.Count = 0 Then Return
        Dim je = TryCast(dgvEntries.SelectedRows(0).Tag, JournalEntry)
        If je Is Nothing OrElse je.Lines Is Nothing Then Return
        For Each ln As JournalEntryLine In je.Lines
            dgvLines.Rows.Add(
                ln.AccountCode,
                ln.AccountName,
                If(ln.LineMemo, String.Empty),
                If(ln.Debit = 0D, CType(Nothing, Object), ln.Debit),
                If(ln.Credit = 0D, CType(Nothing, Object), ln.Credit))
        Next
    End Sub

    Private Sub BindAccountLedgerGrid()
        dgvSingle.Columns.Clear()
        Dim colDate = dgvSingle.AddNotSortableColumn("colDate", "Date (PHT)", 128, VistaColumnKind.CriticalData)
        colDate.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colDate.Width = VistaDpiHelper.ScalePx(128, Me)

        Dim cJe = dgvSingle.AddNotSortableColumn("colJe", "Journal #", 136, VistaColumnKind.CriticalData)
        cJe.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cJe.Width = VistaDpiHelper.ScalePx(136, Me)

        Dim cDesc = dgvSingle.AddNotSortableColumn("colDesc", "Description", 200, VistaColumnKind.EllipsizableText)
        cDesc.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        cDesc.MinimumWidth = VistaDpiHelper.ScalePx(160, Me)

        Dim cDr = dgvSingle.AddNotSortableColumn("colDr", "Debit", 104, VistaColumnKind.CriticalData)
        cDr.ApplyCurrencyColumn()
        cDr.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cDr.Width = VistaDpiHelper.ScalePx(104, Me)

        Dim cCr = dgvSingle.AddNotSortableColumn("colCr", "Credit", 104, VistaColumnKind.CriticalData)
        cCr.ApplyCurrencyColumn()
        cCr.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cCr.Width = VistaDpiHelper.ScalePx(104, Me)

        Dim cBal = dgvSingle.AddNotSortableColumn("colBal", "Balance", 112, VistaColumnKind.CriticalData)
        cBal.ApplyCurrencyColumn()
        cBal.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cBal.Width = VistaDpiHelper.ScalePx(112, Me)

        dgvSingle.Rows.Clear()
        If _currentLedger Is Nothing Then Return
        For Each r As AccountLedgerRowDto In _currentLedger.Rows
            Dim dtPht As String = AccountingDateNormalization.ToManilaDateTime(r.EntryDateUtc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            dgvSingle.Rows.Add(
                dtPht,
                r.JournalNumber,
                r.Description,
                If(r.Debit = 0D, CType(Nothing, Object), r.Debit),
                If(r.Credit = 0D, CType(Nothing, Object), r.Credit),
                r.RunningBalance)
        Next
        lblStatusSummary.Text = $"{_currentLedger.AccountCode} {_currentLedger.AccountName} — Opening: ₱{_currentLedger.OpeningBalance:N2} | Closing: ₱{_currentLedger.ClosingBalance:N2}"
        lblStatusSummary.ForeColor = UiThemePalette.Primary
    End Sub

    Private Sub BindTrialBalanceGrid()
        dgvSingle.Columns.Clear()
        Dim cCode = dgvSingle.AddNotSortableColumn("colCode", "Code", 78, VistaColumnKind.CriticalData)
        cCode.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cCode.Width = VistaDpiHelper.ScalePx(78, Me)

        Dim cAcc = dgvSingle.AddNotSortableColumn("colAcc", "Account Name", 240, VistaColumnKind.EllipsizableText)
        cAcc.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        cAcc.MinimumWidth = VistaDpiHelper.ScalePx(200, Me)

        Dim colType = dgvSingle.AddNotSortableColumn("colType", "Type", 96, VistaColumnKind.CriticalData)
        colType.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colType.Width = VistaDpiHelper.ScalePx(96, Me)

        Dim cDr = dgvSingle.AddNotSortableColumn("colDr", "Debit", 125, VistaColumnKind.CriticalData)
        cDr.ApplyCurrencyColumn()
        cDr.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cDr.Width = VistaDpiHelper.ScalePx(125, Me)

        Dim cCr = dgvSingle.AddNotSortableColumn("colCr", "Credit", 125, VistaColumnKind.CriticalData)
        cCr.ApplyCurrencyColumn()
        cCr.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cCr.Width = VistaDpiHelper.ScalePx(125, Me)

        dgvSingle.Rows.Clear()
        If _currentTrialBalance Is Nothing Then Return
        For Each r As TrialBalanceRow In _currentTrialBalance.Rows
            dgvSingle.Rows.Add(
                r.AccountCode,
                r.AccountName,
                r.AccountType.ToString(),
                If(r.DebitBalance = 0D, CType(Nothing, Object), r.DebitBalance),
                If(r.CreditBalance = 0D, CType(Nothing, Object), r.CreditBalance))
        Next
        lblStatusSummary.Text = $"{_currentTrialBalance.Mode} Trial Balance — Debit: ₱{_currentTrialBalance.TotalDebit:N2} | Credit: ₱{_currentTrialBalance.TotalCredit:N2} ({If(_currentTrialBalance.IsBalanced, "Balanced", "OUT OF BALANCE")})"
        lblStatusSummary.ForeColor = If(_currentTrialBalance.IsBalanced, UiThemePalette.Primary, UiThemePalette.DangerText)
    End Sub

    Private Async Sub btnApplyFilter_Click(sender As Object, e As EventArgs) Handles btnApplyFilter.Click
        Await ReloadAsync(CancellationToken.None)
    End Sub

    Private Async Sub btnAdjustingEntry_Click(sender As Object, e As EventArgs) Handles btnAdjustingEntry.Click
        If _glService Is Nothing Then Return
        Using dlg As New AdjustingEntryDialog(_glService, _accounts)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                Await ReloadAsync(CancellationToken.None)
                RaiseEvent DataMutated(Me, EventArgs.Empty)
            End If
        End Using
    End Sub

    Private Sub btnExportTools_Click(sender As Object, e As EventArgs) Handles btnExportTools.Click
        Dim isOwner As Boolean = (SessionContext.CurrentRole = UserRole.Owner)
        Dim canOpening As Boolean = (Not isOwner) AndAlso SessionContext.HasPermission(PermissionCodes.ACC_OPENING_POST)
        Dim canCloseYr As Boolean = (Not isOwner) AndAlso SessionContext.HasPermission(PermissionCodes.ACC_YEAR_CLOSE)

        AccountingShellHelper.ShowToolsMenu(btnExportTools, {
            ("Chart of Accounts...", True, Sub() OpenChartOfAccounts()),
            ("Post Opening Balances...", canOpening, Sub() OpenOpeningBalances()),
            ("Record Tax Remittance...", SessionContext.HasPermission(PermissionCodes.ACC_GL_POST) AndAlso Not isOwner, Sub() OpenTaxRemittance()),
            ("Close Fiscal Year...", canCloseYr, Sub() CloseSelectedFiscalYearAsync()),
            ("Export Current View PDF...", (_activeSubTab = "Trial Balance" AndAlso _currentTrialBalance IsNot Nothing) OrElse (_activeSubTab = "Account Ledger" AndAlso _currentLedger IsNot Nothing), Sub() ExportCurrentPdfAsync())
        })
    End Sub

    Private Async Sub btnReverseEntry_Click(sender As Object, e As EventArgs) Handles btnReverseEntry.Click
        If _glService Is Nothing OrElse dgvEntries.SelectedRows.Count = 0 Then Return
        Dim selected = TryCast(dgvEntries.SelectedRows(0).Tag, JournalEntry)
        If selected Is Nothing Then Return

        Dim prompt = AccountingShellHelper.PromptForText(
            FindForm(),
            "Reverse Adjusting Journal Entry",
            $"Enter mandatory reversal reason for {selected.JournalNumber} (<= 300 chars):",
            300,
            required:=True)
        If Not prompt.Confirmed Then Return

        btnReverseEntry.Enabled = False
        Try
            Dim reversed = Await _glService.ReverseJournalEntryAsync(selected.Id, prompt.Value)
            MessageBox.Show(
                FindForm(),
                $"Posted reversal journal entry {reversed.JournalNumber} for {selected.JournalNumber}.",
                "Journal Entry Reversed",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)
            Await ReloadAsync(CancellationToken.None)
            RaiseEvent DataMutated(Me, EventArgs.Empty)
        Catch ex As Exception
            UiPreviewContext.ShowWarning(FindForm(), ex.Message, "Reverse Journal Entry")
            UpdateReverseButtonState()
        End Try
    End Sub

    Private Async Sub OpenTaxRemittance()
        If _glService Is Nothing Then Return
        Using dlg As New TaxRemittanceDialog(_glService)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                Await ReloadAsync(CancellationToken.None)
                RaiseEvent DataMutated(Me, EventArgs.Empty)
            End If
        End Using
    End Sub

    Private Async Sub OpenChartOfAccounts()
        Using dlg As New ChartOfAccountsDialog(_glService, _accounts)
            dlg.ShowDialog(FindForm())
        End Using
        _accounts = Array.Empty(Of ChartOfAccount)()
        Await ReloadAsync(CancellationToken.None)
    End Sub

    Private Async Sub OpenOpeningBalances()
        Using dlg As New OpeningBalancesDialog(_glService, _accounts)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                Await ReloadAsync(CancellationToken.None)
                RaiseEvent DataMutated(Me, EventArgs.Empty)
            End If
        End Using
    End Sub

    Private Async Sub CloseSelectedFiscalYearAsync()
        If _glService Is Nothing Then Return
        Dim yr As Integer = dtpTo.Value.Year
        If MessageBox.Show(FindForm(), $"Close Fiscal Year {yr} into Retained Earnings? This closes all open monthly periods for {yr}.", "Fiscal Year-End Close", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
            Return
        End If
        Try
            Dim res = Await _glService.CloseFiscalYearAsync(New CloseFiscalYearRequest() With {.FiscalYear = yr})
            MessageBox.Show(FindForm(), $"Fiscal Year {res.FiscalYear} closed ({res.JournalNumber}). Net income closed: ₱{res.NetIncomeClosed:N2}.", "Year-End Close Complete", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Await ReloadAsync(CancellationToken.None)
            RaiseEvent DataMutated(Me, EventArgs.Empty)
        Catch ex As Exception
            UiPreviewContext.ShowWarning(FindForm(), ex.Message, "Year-End Close")
        End Try
    End Sub

    Private Async Sub ExportCurrentPdfAsync()
        Try
            Dim seller As VatConfigurationSnapshot = If(_vatService IsNot Nothing, Await _vatService.GetVatConfigurationAsync(), New VatConfigurationSnapshot() With {.BusinessName = "VISTA Agricultural Retail"})
            Dim res = If(
                _activeSubTab = "Trial Balance" AndAlso _currentTrialBalance IsNot Nothing,
                QuestPdfReportExporter.GenerateTrialBalancePdf(_currentTrialBalance, seller),
                If(_activeSubTab = "Account Ledger" AndAlso _currentLedger IsNot Nothing, QuestPdfReportExporter.GenerateAccountLedgerPdf(_currentLedger, seller), Nothing))
            If res IsNot Nothing Then
                Using dlg As New ReportPreviewDialog(res)
                    dlg.ShowDialog(FindForm())
                End Using
            End If
        Catch ex As Exception
            UiPreviewContext.ShowWarning(FindForm(), ex.Message, "Export PDF")
        End Try
    End Sub

    Private NotInheritable Class AccountOption
        Public Property Code As String = String.Empty
        Public Property Display As String = String.Empty
        Public Overrides Function ToString() As String
            Return Display
        End Function
    End Class
End Class
