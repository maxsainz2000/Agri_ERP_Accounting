Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Globalization
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Exporting
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Exporting
Imports VISTA.Shared.UI

Public Class CreditManagementControl
    Public Event DataMutated As EventHandler

    Private ReadOnly _creditService As CreditManagementService
    Private ReadOnly _isReadOnly As Boolean
    Private ReadOnly _shiftService As CashierShiftService
    Private ReadOnly _vatService As VatSettingsService
    Private ReadOnly _terminalId As String

    Private _refreshCts As CancellationTokenSource
    Private _accounts As IReadOnlyList(Of CreditAccount) = Array.Empty(Of CreditAccount)()
    Private _lblKpiOutstandingVal As Label
    Private _lblKpiBlockedVal As Label
    Private _lblKpiOverdueVal As Label

    Public Sub New(
        creditService As CreditManagementService,
        isReadOnly As Boolean,
        Optional shiftService As CashierShiftService = Nothing,
        Optional vatService As VatSettingsService = Nothing,
        Optional terminalId As String = "POS-01")

        InitializeComponent()
        _creditService = creditService
        _isReadOnly = isReadOnly
        _shiftService = shiftService
        _vatService = vatService
        _terminalId = If(String.IsNullOrWhiteSpace(terminalId), "POS-01", terminalId.Trim())

        BuildKpiCards()

        cboFilter.Items.AddRange(New Object() {"All", "Blocked", "With Balance", "Overdue (>= 30d)", "Cleared"})
        cboFilter.SelectedIndex = 0

        If _isReadOnly Then
            btnNewAccount.Visible = False
            btnRecordPayment.Visible = False
            btnEdit.Visible = False
            btnArchive.Visible = False
        End If

        ApplyTheme()
        ConfigureGrid()
    End Sub

    Private Sub BuildKpiCards()
        tblKpis.Controls.Clear()

        Dim cardOut = VistaControlStyling.CreateMetricCard("kpiOutstanding", "Total Outstanding Utang", "₱0.00", "Active customer receivables", UiThemePalette.Primary)
        cardOut.Margin = New Padding(0, 0, 6, 0)
        cardOut.CardPaddingLogical = 12
        _lblKpiOutstandingVal = TryCast(cardOut.Controls.Find("kpiOutstandingValue", True).FirstOrDefault(), Label)

        Dim cardBlocked = VistaControlStyling.CreateMetricCard("kpiBlocked", "Blocked Accounts", "0", "Credit gated until cleared", UiThemePalette.Warning)
        cardBlocked.Margin = New Padding(3, 0, 3, 0)
        cardBlocked.CardPaddingLogical = 12
        _lblKpiBlockedVal = TryCast(cardBlocked.Controls.Find("kpiBlockedValue", True).FirstOrDefault(), Label)

        Dim cardOverdue = VistaControlStyling.CreateMetricCard("kpiOverdue", "Overdue (>= 30 Manila Days)", "0", "Unpaid charge 30+ days old", UiThemePalette.Danger)
        cardOverdue.Margin = New Padding(6, 0, 0, 0)
        cardOverdue.CardPaddingLogical = 12
        _lblKpiOverdueVal = TryCast(cardOverdue.Controls.Find("kpiOverdueValue", True).FirstOrDefault(), Label)
        If _lblKpiOverdueVal IsNot Nothing Then
            _lblKpiOverdueVal.ForeColor = UiThemePalette.DangerText
        End If

        tblKpis.Controls.Add(cardOut, 0, 0)
        tblKpis.Controls.Add(cardBlocked, 1, 0)
        tblKpis.Controls.Add(cardOverdue, 2, 0)
    End Sub

    Public Sub CancelPendingRefresh()
        If _refreshCts IsNot Nothing Then
            Try
                _refreshCts.Cancel()
            Catch
            End Try
            _refreshCts.Dispose()
            _refreshCts = Nothing
        End If
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _creditService Is Nothing Then Return
        CancelPendingRefresh()
        _refreshCts = New CancellationTokenSource()
        Dim ct As CancellationToken = _refreshCts.Token

        Try
            dgvAccounts.Visible = True
            stateOverlay.HideOverlay()
            _accounts = Await _creditService.GetAccountsAsync(txtSearch.Text, False, ct)
            Dim overdueIds As New HashSet(Of Integer)()
            Try
                Dim aging As ArAgingSummaryDto = Await _creditService.GetArAgingSummaryAsync(Nothing, ct)
                If aging IsNot Nothing Then
                    If aging.Rows IsNot Nothing Then
                        For Each row As ArAgingRowDto In aging.Rows
                            If row.AgeDays >= 30 AndAlso row.CurrentBalance > 0D Then
                                overdueIds.Add(row.CreditAccountId)
                            End If
                        Next
                    End If
                    lblAgingSummary.Text = $"AR Aging (PHT): 0-30d: ₱{aging.Bucket0To30:N2}  |  31-60d: ₱{aging.Bucket31To60:N2}  |  61-90d: ₱{aging.Bucket61To90:N2}  |  90+d: ₱{aging.Bucket90Plus:N2}"
                End If
            Catch
            End Try
            _overdueAccountIds = overdueIds
            BindKpisAndGrid()
        Catch ex As OperationCanceledException
        Catch ex As Exception
            dgvAccounts.Visible = False
            stateOverlay.ShowError(
                "Unable to load customer utang accounts",
                ex.Message,
                "Retry",
                Sub()
                    Dim t = RefreshDataAsync()
                End Sub)
        End Try
    End Function

    Public Sub LoadPreviewSampleData()
        Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
        _accounts = New CreditAccount() {
            New CreditAccount() With {.Id = 1, .CustomerName = "Juan Dela Cruz", .Phone = "09171234567", .CurrentBalance = 0D, .TotalCreditExtended = 2500D, .TotalPaymentsReceived = 2500D, .IsBlocked = False, .LastTransactionDate = nowUtc.AddDays(-5)},
            New CreditAccount() With {.Id = 2, .CustomerName = "Maria Santos", .Phone = "09189876543", .CurrentBalance = 1500D, .TotalCreditExtended = 1500D, .TotalPaymentsReceived = 0D, .IsBlocked = True, .LastTransactionDate = nowUtc.AddDays(-35)}
        }
        _overdueAccountIds = New HashSet(Of Integer) From {2}
        BindKpisAndGrid()
        lblAgingSummary.Text = "AR Aging (PHT): 0-30d: ₱0.00  |  31-60d: ₱1,500.00  |  61-90d: ₱0.00  |  90+d: ₱0.00"
    End Sub

#If DEBUG Then
    Friend Sub ApplyPreviewState(state As String)
        Select Case If(state, String.Empty).Trim().ToLowerInvariant()
            Case "empty"
                dgvAccounts.Rows.Clear()
                dgvAccounts.Visible = False
                UpdateButtons()
                stateOverlay.ShowEmpty(
                    "No customer credit accounts match your filter",
                    "Clear the search text or switch the status filter back to All.",
                    "Clear Filters",
                    AddressOf ClearFiltersAndRefresh)
            Case "error"
                dgvAccounts.Rows.Clear()
                dgvAccounts.Visible = False
                UpdateButtons()
                stateOverlay.ShowError(
                    "Unable to load customer utang accounts",
                    "The terminal could not reach the central database. Check your LAN connection and try again.",
                    "Retry",
                    Sub()
                        Dim t = RefreshDataAsync()
                    End Sub)
            Case Else
                dgvAccounts.Visible = True
                stateOverlay.HideOverlay()
        End Select
    End Sub
#End If

    Private Sub ClearFiltersAndRefresh()
        txtSearch.Clear()
        cboFilter.SelectedIndex = 0
        Dim t = RefreshDataAsync()
    End Sub

    Private _overdueAccountIds As New HashSet(Of Integer)()

    Public Sub ApplyFilterPreset(presetKey As String)
        Dim key As String = If(presetKey, String.Empty).Trim().ToLowerInvariant()
        Select Case key
            Case "overdue", "aging"
                cboFilter.SelectedIndex = 3
            Case "blocked"
                cboFilter.SelectedIndex = 1
            Case "with balance", "open"
                cboFilter.SelectedIndex = 2
            Case "cleared"
                cboFilter.SelectedIndex = 4
            Case Else
                cboFilter.SelectedIndex = 0
        End Select
    End Sub

    Private Sub BindKpisAndGrid()
        Dim stats As CreditAccountSummaryStats = If(_creditService IsNot Nothing, _creditService.GetCreditSummaryStats(_accounts, _overdueAccountIds), ComputeFallbackStats(_accounts))
        If _lblKpiOutstandingVal IsNot Nothing Then _lblKpiOutstandingVal.Text = $"₱{stats.TotalOutstanding:N2}"
        If _lblKpiBlockedVal IsNot Nothing Then _lblKpiBlockedVal.Text = stats.BlockedCount.ToString(CultureInfo.InvariantCulture)
        If _lblKpiOverdueVal IsNot Nothing Then _lblKpiOverdueVal.Text = stats.OverdueCount.ToString(CultureInfo.InvariantCulture)

        Dim cutoff As DateTime = PosDateNormalization.GetManila30DaysAgoStartUtc()
        dgvAccounts.Rows.Clear()
        For Each acc As CreditAccount In _accounts
            If acc.IsDeleted Then Continue For
            Dim isOverdue As Boolean = If(
                _overdueAccountIds IsNot Nothing,
                acc.CurrentBalance > 0D AndAlso _overdueAccountIds.Contains(acc.Id),
                acc.CurrentBalance > 0D AndAlso (Not acc.LastTransactionDate.HasValue OrElse acc.LastTransactionDate.Value < cutoff))
            Select Case cboFilter.SelectedIndex
                Case 1
                    If Not acc.IsBlocked Then Continue For
                Case 2
                    If acc.CurrentBalance <= 0D Then Continue For
                Case 3
                    If Not isOverdue Then Continue For
                Case 4
                    If acc.CurrentBalance <> 0D Then Continue For
            End Select

            Dim statusText As String
            Dim tone As VistaStatusTone
            If acc.IsBlocked AndAlso isOverdue Then
                statusText = "Blocked (Overdue)"
                tone = VistaStatusTone.Danger
            ElseIf acc.IsBlocked Then
                statusText = "Blocked"
                tone = VistaStatusTone.Danger
            ElseIf isOverdue Then
                statusText = "Overdue"
                tone = VistaStatusTone.Danger
            ElseIf acc.CurrentBalance > 0D Then
                statusText = "Open"
                tone = VistaStatusTone.Warning
            Else
                statusText = "Cleared"
                tone = VistaStatusTone.Success
            End If

            Dim lastActText As String = If(acc.LastTransactionDate.HasValue, PosDateNormalization.ToManilaDateTime(acc.LastTransactionDate.Value).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), "-")
            Dim idx As Integer = dgvAccounts.Rows.Add(
                acc.CustomerName,
                If(String.IsNullOrWhiteSpace(acc.Phone), "-", acc.Phone),
                acc.CurrentBalance,
                acc.TotalCreditExtended,
                acc.TotalPaymentsReceived,
                lastActText,
                statusText)
            dgvAccounts.Rows(idx).Tag = acc
            dgvAccounts.Rows(idx).Cells("colStatus").ApplyStatusCellStyle(tone)
        Next

        If dgvAccounts.Rows.Count = 0 Then
            dgvAccounts.Visible = False
            stateOverlay.ShowEmpty(
                "No customer credit accounts match your filter",
                "Clear the search text or switch the status filter back to All.",
                "Clear Filters",
                AddressOf ClearFiltersAndRefresh)
        Else
            dgvAccounts.Visible = True
            stateOverlay.HideOverlay()
        End If
        UpdateButtons()
    End Sub

    Private Shared Function ComputeFallbackStats(accounts As IReadOnlyList(Of CreditAccount)) As CreditAccountSummaryStats
        Dim cutoff As DateTime = PosDateNormalization.GetManila30DaysAgoStartUtc()
        Return New CreditAccountSummaryStats() With {
            .TotalOutstanding = accounts.Where(Function(a) Not a.IsDeleted).Sum(Function(a) a.CurrentBalance),
            .BlockedCount = Enumerable.Count(accounts, Function(a) Not a.IsDeleted AndAlso a.IsBlocked),
            .OverdueCount = Enumerable.Count(accounts, Function(a) Not a.IsDeleted AndAlso a.CurrentBalance > 0D AndAlso (Not a.LastTransactionDate.HasValue OrElse a.LastTransactionDate.Value < cutoff))
        }
    End Function

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        tlpRoot.RowStyles(0).Height = VistaDpiHelper.ScalePx(106, Me)
        pnlToolbar.CardPaddingLogical = 10
        pnlToolbar.Height = VistaDpiHelper.ScalePx(58, Me)
        pnlAgingStrip.CardPaddingLogical = 8
        pnlAgingStrip.Height = VistaDpiHelper.ScalePx(36, Me)
        lblAgingSummary.Font = UiThemePalette.CaptionFont
        lblAgingSummary.ForeColor = UiThemePalette.Muted
        pnlGridCard.CardPaddingLogical = 1
        pnlActions.CardPaddingLogical = 10
        pnlActions.Height = VistaDpiHelper.ScalePx(54, Me)

        dgvAccounts.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvAccounts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

        VistaControlStyling.StyleSecondaryButton(btnNewAccount, UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnRecordPayment, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleDangerButton(btnArchive, UiDensityProfile.ErpOperational)

        For Each b As Button In {btnSearch, btnHistory, btnEdit, btnExportTools}
            VistaControlStyling.StyleSecondaryButton(b, UiDensityProfile.ErpOperational)
        Next
    End Sub

    Private Sub ConfigureGrid()
        dgvAccounts.Columns.Clear()
        Dim colCust = dgvAccounts.AddNotSortableColumn("colCust", "Customer", 140, VistaColumnKind.EllipsizableText)
        colCust.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colCust.MinimumWidth = VistaDpiHelper.ScalePx(140, Me)

        Dim colPhone = dgvAccounts.AddNotSortableColumn("colPhone", "Phone", 115, VistaColumnKind.CriticalData)
        colPhone.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colPhone.Width = VistaDpiHelper.ScalePx(115, Me)

        Dim colBal = dgvAccounts.AddNotSortableColumn("colBal", "Balance", 108, VistaColumnKind.CriticalData)
        colBal.ApplyCurrencyColumn()
        colBal.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colBal.Width = VistaDpiHelper.ScalePx(108, Me)

        Dim colExt = dgvAccounts.AddNotSortableColumn("colExt", "Extended", 108, VistaColumnKind.CriticalData)
        colExt.ApplyCurrencyColumn()
        colExt.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colExt.Width = VistaDpiHelper.ScalePx(108, Me)

        Dim colPaid = dgvAccounts.AddNotSortableColumn("colPaid", "Paid", 108, VistaColumnKind.CriticalData)
        colPaid.ApplyCurrencyColumn()
        colPaid.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colPaid.Width = VistaDpiHelper.ScalePx(108, Me)

        Dim colLast = dgvAccounts.AddNotSortableColumn("colLast", "Last Activity", 112, VistaColumnKind.CriticalData)
        colLast.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colLast.Width = VistaDpiHelper.ScalePx(112, Me)

        Dim colStatus = dgvAccounts.AddNotSortableColumn("colStatus", "Status", 148, VistaColumnKind.CriticalData)
        colStatus.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colStatus.Width = VistaDpiHelper.ScalePx(148, Me)
    End Sub

    Private Function SelectedAccount() As CreditAccount
        If dgvAccounts.SelectedRows.Count = 0 Then Return Nothing
        Return TryCast(dgvAccounts.SelectedRows(0).Tag, CreditAccount)
    End Function

    Private Sub UpdateButtons()
        Dim sel As CreditAccount = SelectedAccount()
        Dim hasSel As Boolean = sel IsNot Nothing
        btnHistory.Enabled = hasSel
        btnExportTools.Enabled = hasSel
        btnRecordPayment.Enabled = (Not _isReadOnly) AndAlso hasSel AndAlso sel.CurrentBalance > 0D
        btnEdit.Enabled = (Not _isReadOnly) AndAlso hasSel
        btnArchive.Enabled = (Not _isReadOnly) AndAlso hasSel AndAlso sel.CurrentBalance = 0D
    End Sub

    Private Sub dgvAccounts_SelectionChanged(sender As Object, e As EventArgs) Handles dgvAccounts.SelectionChanged
        UpdateButtons()
    End Sub

    Private Sub cboFilter_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboFilter.SelectedIndexChanged
        BindKpisAndGrid()
    End Sub

    Private Async Sub btnSearch_Click(sender As Object, e As EventArgs) Handles btnSearch.Click
        Await RefreshDataAsync()
    End Sub

    Private Async Sub btnNewAccount_Click(sender As Object, e As EventArgs) Handles btnNewAccount.Click
        If _isReadOnly OrElse _creditService Is Nothing Then Return
        Using dlg As New CreditAccountEditorDialog(_creditService)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Await RefreshDataAsync()
            End If
        End Using
    End Sub

    Private Async Sub btnRecordPayment_Click(sender As Object, e As EventArgs) Handles btnRecordPayment.Click
        Dim sel As CreditAccount = SelectedAccount()
        If sel Is Nothing OrElse _isReadOnly OrElse _creditService Is Nothing Then Return
        Dim shiftId As Integer? = Nothing
        If _shiftService IsNot Nothing Then
            Try
                Dim openShift As CashierShift = Await _shiftService.GetOpenShiftAsync(_terminalId)
                If openShift IsNot Nothing Then shiftId = openShift.Id
            Catch
            End Try
            If Not shiftId.HasValue Then
                UiPreviewContext.ShowWarning(Me, "Open a cashier shift on this terminal before recording an utang payment.", "Shift Required")
                Return
            End If
        End If
        Using dlg As New RecordCreditPaymentDialog(_creditService, sel, shiftId, _vatService)
            Dim dr As DialogResult = dlg.ShowDialog(Me)
            If dr = DialogResult.OK OrElse dr = DialogResult.Retry Then
                Await RefreshDataAsync()
                RaiseEvent DataMutated(Me, EventArgs.Empty)
            End If
        End Using
    End Sub

    Private Sub btnExportTools_Click(sender As Object, e As EventArgs) Handles btnExportTools.Click
        Dim hasSel As Boolean = SelectedAccount() IsNot Nothing
        PosShellHelper.ShowToolsMenu(btnExportTools, {
            ("Customer SOA PDF...", hasSel, Sub()
                                                Dim t = ExportCustomerSoaPdfAsync()
                                            End Sub)
        })
    End Sub

    Private Async Function ExportCustomerSoaPdfAsync() As Task
        Dim sel As CreditAccount = SelectedAccount()
        If sel Is Nothing OrElse _creditService Is Nothing Then Return
        Try
            Dim txList = Await _creditService.GetCreditTransactionsAsync(sel.Id)
            Dim payList = Await _creditService.GetPaymentHistoryAsync(sel.Id)
            Dim retList = Await _creditService.GetCreditReturnsByAccountAsync(sel.Id)
            Dim vatCfg As VatConfiguration = Nothing
            If _vatService IsNot Nothing Then
                vatCfg = Await _vatService.GetCurrentAsync()
            End If
            Dim pdf As ReportPdfResult = PosPdfReportExporter.GenerateCustomerSoaPdf(sel, txList, payList, vatCfg, retList)
            Using dlg As New ReportPreviewDialog(pdf)
                dlg.ShowDialog(Me)
            End Using
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Customer SOA PDF Error")
        End Try
    End Function

    Private Sub btnHistory_Click(sender As Object, e As EventArgs) Handles btnHistory.Click
        Dim sel As CreditAccount = SelectedAccount()
        If sel Is Nothing OrElse _creditService Is Nothing Then Return
        Using dlg As New CreditAccountHistoryDialog(_creditService, sel, _vatService)
            dlg.ShowDialog(Me)
        End Using
    End Sub

    Private Async Sub btnEdit_Click(sender As Object, e As EventArgs) Handles btnEdit.Click
        Dim sel As CreditAccount = SelectedAccount()
        If sel Is Nothing OrElse _isReadOnly OrElse _creditService Is Nothing Then Return
        Using dlg As New CreditAccountEditorDialog(_creditService, sel)
            Dim dr As DialogResult = dlg.ShowDialog(Me)
            If dr = DialogResult.OK OrElse dr = DialogResult.Retry Then
                Await RefreshDataAsync()
                RaiseEvent DataMutated(Me, EventArgs.Empty)
            End If
        End Using
    End Sub

    Private Async Sub btnArchive_Click(sender As Object, e As EventArgs) Handles btnArchive.Click
        Dim sel As CreditAccount = SelectedAccount()
        If sel Is Nothing OrElse _isReadOnly OrElse _creditService Is Nothing Then Return
        If MessageBox.Show($"Archive credit account '{sel.CustomerName}'?", "Archive Account", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return

        Dim shouldRefreshConflict As Boolean = False
        Try
            Await _creditService.SoftDeleteAccountAsync(sel.Id, sel.RowVersion)
            Await RefreshDataAsync()
        Catch ex As ConcurrencyConflictException
            shouldRefreshConflict = PosShellHelper.ShowConcurrencyConflict(Me, ex.Message)
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Archive Error")
        End Try
        If shouldRefreshConflict Then
            Await RefreshDataAsync()
        End If
    End Sub
End Class
