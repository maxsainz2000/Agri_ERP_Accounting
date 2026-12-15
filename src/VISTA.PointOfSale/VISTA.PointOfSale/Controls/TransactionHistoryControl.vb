Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Globalization
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Exporting
Imports VISTA.PointOfSale.Printing
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class TransactionHistoryControl
    Public Event DataMutated As EventHandler

    Private ReadOnly _checkoutService As CheckoutService
    Private ReadOnly _integrityService As ReceiptIntegrityService
    Private ReadOnly _returnService As SalesReturnService
    Private ReadOnly _voidService As VoidTransactionService
    Private ReadOnly _authService As AuthenticationService
    Private ReadOnly _printer As WinFormsReceiptPrinter
    Private ReadOnly _role As UserRole
    Private ReadOnly _isReadOnly As Boolean
    Private ReadOnly _paymentIntentService As PaymentIntentService
    Private ReadOnly _shiftService As CashierShiftService
    Private ReadOnly _terminalId As String
    Private ReadOnly _vatService As VatSettingsService

    Private _refreshCts As CancellationTokenSource
    Private _nextCursorDateUtc As DateTime?
    Private _nextCursorId As Integer?
    Private _hasMore As Boolean
    Private _showingIntents As Boolean
    Private ReadOnly _segButtons As New Dictionary(Of String, Button)(StringComparer.Ordinal)

    Public Sub New(
        checkoutService As CheckoutService,
        integrityService As ReceiptIntegrityService,
        returnService As SalesReturnService,
        voidService As VoidTransactionService,
        authService As AuthenticationService,
        printer As WinFormsReceiptPrinter,
        role As UserRole,
        isReadOnly As Boolean,
        Optional paymentIntentService As PaymentIntentService = Nothing,
        Optional shiftService As CashierShiftService = Nothing,
        Optional terminalId As String = "POS-01",
        Optional vatService As VatSettingsService = Nothing)

        InitializeComponent()
        _checkoutService = checkoutService
        _integrityService = integrityService
        _returnService = returnService
        _voidService = voidService
        _authService = authService
        _printer = printer
        _role = role
        _isReadOnly = isReadOnly
        _paymentIntentService = paymentIntentService
        _shiftService = shiftService
        _terminalId = terminalId
        _vatService = vatService
        _paymentIntentService = paymentIntentService
        _shiftService = shiftService
        _terminalId = If(String.IsNullOrWhiteSpace(terminalId), "POS-01", terminalId.Trim())

        cboMethod.Items.AddRange(New Object() {"All Methods", "Cash", "GCash", "Bank Transfer", "Credit (Utang)"})
        cboMethod.SelectedIndex = 0
        Dim todayManila As Date = ManilaBusinessClock.TodayManila()
        dtpTo.Value = todayManila.AddDays(1)
        dtpFrom.Value = todayManila.AddDays(-30)

        If _isReadOnly Then
            btnReturn.Visible = False
            btnVoid.Visible = False
        ElseIf _role = UserRole.Cashier Then
            btnVoid.Visible = False
        End If

        ApplyTheme()
        ConfigureGrid()
        ConfigureIntentsGrid()
        _segButtons("Sales") = btnTabSales
        _segButtons("Intents") = btnTabIntents
        SelectSubTab("Sales")
    End Sub

    Public Sub SelectSubTab(subTabKey As String)
        Dim trimmed As String = If(subTabKey, String.Empty).Trim()
        _showingIntents = String.Equals(trimmed, "Intents", StringComparison.OrdinalIgnoreCase) OrElse
                          String.Equals(trimmed, "Unreconciled", StringComparison.OrdinalIgnoreCase)
        PosShellHelper.HighlightSegmentedButtons(_segButtons, If(_showingIntents, "Intents", "Sales"))
        pnlFilters.Visible = Not _showingIntents
        dgvTransactions.Visible = Not _showingIntents
        dgvIntents.Visible = _showingIntents
        stateOverlay.HideOverlay()
        UpdateActionButtons()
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
        If _showingIntents Then
            Await RefreshIntentsAsync()
            Return
        End If
        If _checkoutService Is Nothing Then Return
        _nextCursorDateUtc = Nothing
        _nextCursorId = Nothing
        dgvTransactions.Rows.Clear()
        dgvTransactions.Visible = True
        stateOverlay.HideOverlay()
        Await LoadNextPageAsync()
    End Function

    Private Async Function RefreshIntentsAsync() As Task
        If _paymentIntentService Is Nothing Then
            dgvIntents.Rows.Clear()
            UpdateActionButtons()
            Return
        End If
        CancelPendingRefresh()
        _refreshCts = New CancellationTokenSource()
        Dim ct As CancellationToken = _refreshCts.Token
        Try
            Dim intents As IReadOnlyList(Of PaymentIntent) = Await _paymentIntentService.GetActiveOrUnresolvedIntentsAsync(_terminalId, Nothing, ct)
            AppendIntentRows(intents)
            UpdateActionButtons()
            If dgvIntents.Rows.Count = 0 Then
                dgvIntents.Visible = False
                stateOverlay.ShowEmpty(
                    "No unreconciled e-wallet intents",
                    "All pending or paid e-wallet intents for this terminal are currently settled.",
                    "Refresh",
                    Sub()
                        Dim t = RefreshDataAsync()
                    End Sub)
            Else
                dgvIntents.Visible = True
                stateOverlay.HideOverlay()
            End If
        Catch ex As OperationCanceledException
        Catch ex As Exception
            dgvIntents.Visible = False
            stateOverlay.ShowError(
                "Unable to load e-wallet intents",
                ex.Message,
                "Retry",
                Sub()
                    Dim t = RefreshDataAsync()
                End Sub)
        End Try
    End Function

    Public Sub LoadPreviewSampleData()
        dgvTransactions.Rows.Clear()
        stateOverlay.HideOverlay()
        Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
        Dim rows As TransactionSummaryRow() = {
            New TransactionSummaryRow() With {.Id = 1, .TransactionNumber = "TX-POS-01-2026-0001", .ReceiptId = 1, .ReceiptNumber = "OR-2026-0001", .TransactionDate = nowUtc.AddHours(-2), .CustomerName = "Walk-in", .PaymentMethod = PaymentMethod.Cash, .TotalAmount = 1900D, .IsVoided = False, .HasReturns = False},
            New TransactionSummaryRow() With {.Id = 2, .TransactionNumber = "TX-POS-01-2026-0002", .ReceiptId = 2, .ReceiptNumber = "OR-2026-0002", .TransactionDate = nowUtc.AddHours(-1), .CustomerName = "Maria Santos", .PaymentMethod = PaymentMethod.Credit, .TotalAmount = 1500D, .IsVoided = False, .HasReturns = True}
        }
        AppendRows(rows)
        AppendIntentRows({
            New PaymentIntent() With {
                .Id = 9001,
                .TerminalId = _terminalId,
                .ShiftId = 1,
                .PaymentMethod = PaymentMethod.GCash,
                .Amount = 1450D,
                .GatewayReferenceNumber = "XND-GCASH-8812",
                .Status = PaymentIntentStatus.PaidUnreconciled,
                .CreatedBy = "cashier1",
                .CreatedAtUtc = nowUtc.AddMinutes(-18),
                .ExpiresAt = nowUtc.AddMinutes(-3)
            }
        })
        btnLoadMore.Enabled = False
        UpdateActionButtons()
    End Sub

#If DEBUG Then
    Friend Sub ApplyPreviewState(state As String)
        Select Case If(state, String.Empty).Trim().ToLowerInvariant()
            Case "empty"
                dgvTransactions.Rows.Clear()
                dgvTransactions.Visible = False
                btnLoadMore.Enabled = False
                UpdateActionButtons()
                stateOverlay.ShowEmpty(
                    "No transactions match the active filters",
                    "Adjust the date range, payment method, or receipt search text to view sales history.",
                    "Reset Filters",
                    AddressOf ResetFiltersAndRefresh)
            Case "error"
                dgvTransactions.Rows.Clear()
                dgvTransactions.Visible = False
                btnLoadMore.Enabled = False
                UpdateActionButtons()
                stateOverlay.ShowError(
                    "Unable to load transaction history",
                    "The terminal could not reach the central database. Check your LAN connection and try again.",
                    "Retry",
                    Sub()
                        Dim t = RefreshDataAsync()
                    End Sub)
            Case Else
                dgvTransactions.Visible = True
                stateOverlay.HideOverlay()
        End Select
    End Sub
#End If

    Private Sub ResetFiltersAndRefresh()
        Dim todayManila As Date = ManilaBusinessClock.TodayManila()
        dtpTo.Value = todayManila.AddDays(1)
        dtpFrom.Value = todayManila.AddDays(-30)
        txtQuery.Clear()
        cboMethod.SelectedIndex = 0
        Dim t = RefreshDataAsync()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlFilters.CardPaddingLogical = 10
        pnlFilters.Height = VistaDpiHelper.ScalePx(54, Me)
        pnlGridCard.CardPaddingLogical = 1
        pnlActions.CardPaddingLogical = 10
        pnlActions.Height = VistaDpiHelper.ScalePx(54, Me)

        lblFrom.Font = UiThemePalette.BodyFont
        lblFrom.ForeColor = UiThemePalette.Muted
        lblTo.Font = UiThemePalette.BodyFont
        lblTo.ForeColor = UiThemePalette.Muted

        dgvTransactions.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvTransactions.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvIntents.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvIntents.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

        VistaControlStyling.StylePrimaryButton(btnSearch, UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnRetryIntent, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleDangerButton(btnVoid, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleDangerButton(btnOverrideCancel, UiDensityProfile.ErpOperational)

        For Each b As Button In {btnLoadMore, btnPreview, btnVerifyHash, btnReturn, btnPrintReturnSlip, btnGatewayRefund, btnCashRefund}
            VistaControlStyling.StyleSecondaryButton(b, UiDensityProfile.ErpOperational)
        Next
        PosShellHelper.HighlightSegmentedButtons(_segButtons, "Sales")
    End Sub

    Private Sub ConfigureGrid()
        dgvTransactions.Columns.Clear()
        Dim colTx = dgvTransactions.AddNotSortableColumn("colTx", "TX #", 152, VistaColumnKind.CriticalData)
        colTx.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colTx.Width = VistaDpiHelper.ScalePx(152, Me)

        Dim colOr = dgvTransactions.AddNotSortableColumn("colOr", "OR #", 118, VistaColumnKind.CriticalData)
        colOr.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colOr.Width = VistaDpiHelper.ScalePx(118, Me)

        Dim colDate = dgvTransactions.AddNotSortableColumn("colDate", "Date (PHT)", 132, VistaColumnKind.CriticalData)
        colDate.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colDate.Width = VistaDpiHelper.ScalePx(132, Me)

        Dim colCust = dgvTransactions.AddNotSortableColumn("colCust", "Customer", 120, VistaColumnKind.EllipsizableText)
        colCust.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colCust.MinimumWidth = VistaDpiHelper.ScalePx(120, Me)

        Dim colMethod = dgvTransactions.AddNotSortableColumn("colMethod", "Method", 104, VistaColumnKind.CriticalData)
        colMethod.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colMethod.Width = VistaDpiHelper.ScalePx(104, Me)

        Dim colTotal = dgvTransactions.AddNotSortableColumn("colTotal", "Total", 105, VistaColumnKind.CriticalData)
        colTotal.ApplyCurrencyColumn()
        colTotal.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colTotal.Width = VistaDpiHelper.ScalePx(105, Me)

        Dim colStatus = dgvTransactions.AddNotSortableColumn("colStatus", "Status", 98, VistaColumnKind.CriticalData)
        colStatus.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colStatus.Width = VistaDpiHelper.ScalePx(98, Me)

        Dim colReturns = dgvTransactions.AddNotSortableColumn("colReturns", "Returns", 78, VistaColumnKind.CriticalData)
        colReturns.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colReturns.Width = VistaDpiHelper.ScalePx(78, Me)
    End Sub

    Private Sub ConfigureIntentsGrid()
        dgvIntents.Columns.Clear()
        Dim colId = dgvIntents.AddNotSortableColumn("colIntentId", "Intent #", 82, VistaColumnKind.CriticalData)
        colId.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colId.Width = VistaDpiHelper.ScalePx(82, Me)

        Dim colCreated = dgvIntents.AddNotSortableColumn("colIntentDate", "Created (PHT)", 136, VistaColumnKind.CriticalData)
        colCreated.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCreated.Width = VistaDpiHelper.ScalePx(136, Me)

        Dim colMethod = dgvIntents.AddNotSortableColumn("colIntentMethod", "Method", 104, VistaColumnKind.CriticalData)
        colMethod.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colMethod.Width = VistaDpiHelper.ScalePx(104, Me)

        Dim colRef = dgvIntents.AddNotSortableColumn("colIntentRef", "Gateway Ref", 150, VistaColumnKind.EllipsizableText)
        colRef.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colRef.MinimumWidth = VistaDpiHelper.ScalePx(150, Me)

        Dim colAmt = dgvIntents.AddNotSortableColumn("colIntentAmount", "Amount", 110, VistaColumnKind.CriticalData)
        colAmt.ApplyCurrencyColumn()
        colAmt.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colAmt.Width = VistaDpiHelper.ScalePx(110, Me)

        Dim colStatus = dgvIntents.AddNotSortableColumn("colIntentStatus", "Status", 148, VistaColumnKind.CriticalData)
        colStatus.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colStatus.Width = VistaDpiHelper.ScalePx(148, Me)

        Dim colCashier = dgvIntents.AddNotSortableColumn("colIntentCashier", "Cashier", 110, VistaColumnKind.CriticalData)
        colCashier.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCashier.Width = VistaDpiHelper.ScalePx(110, Me)
    End Sub

    Private Sub AppendIntentRows(items As IReadOnlyList(Of PaymentIntent))
        dgvIntents.Rows.Clear()
        For Each item As PaymentIntent In items
            Dim phtText As String = PosDateNormalization.ToManilaDateTime(item.CreatedAtUtc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            Dim refText As String = If(String.IsNullOrWhiteSpace(item.GatewayReferenceNumber), If(item.GatewaySessionId, "-"), item.GatewayReferenceNumber)
            Dim idx As Integer = dgvIntents.Rows.Add(
                $"PI-{item.Id}",
                phtText,
                item.PaymentMethod.ToString(),
                refText,
                item.Amount,
                item.Status.ToString(),
                item.CreatedBy)
            dgvIntents.Rows(idx).Tag = item
            Dim tone As VistaStatusTone = If(item.Status = PaymentIntentStatus.PaidUnreconciled, VistaStatusTone.Danger,
                If(item.Status = PaymentIntentStatus.Expired OrElse item.Status = PaymentIntentStatus.RefundingUnreconciled, VistaStatusTone.Warning, VistaStatusTone.Info))
            dgvIntents.Rows(idx).Cells("colIntentStatus").ApplyStatusCellStyle(tone)
        Next
    End Sub

    Private Async Function LoadNextPageAsync() As Task
        If _checkoutService Is Nothing Then Return
        CancelPendingRefresh()
        _refreshCts = New CancellationTokenSource()
        Dim ct As CancellationToken = _refreshCts.Token

        Try
            Dim methodFilter As PaymentMethod? = Nothing
            If cboMethod.SelectedIndex > 0 Then
                methodFilter = CType(cboMethod.SelectedIndex, PaymentMethod)
            End If

            Dim fromUtc As DateTime = PosDateNormalization.GetManilaDayRangeUtc(dtpFrom.Value.Date).StartUtc
            Dim toUtcExclusive As DateTime = PosDateNormalization.GetManilaDayRangeUtc(dtpTo.Value.Date).EndUtcExclusive

            Dim req As New TransactionPageRequest() With {
                .CursorDateUtc = _nextCursorDateUtc,
                .CursorId = _nextCursorId,
                .PageSize = 100,
                .FromUtc = fromUtc,
                .ToUtcExclusive = toUtcExclusive,
                .QueryText = txtQuery.Text,
                .PaymentMethodFilter = methodFilter
            }

            Dim page As TransactionPageResult = Await _checkoutService.GetTransactionsPageAsync(req, ct)
            AppendRows(page.Items)
            _hasMore = page.HasMore
            _nextCursorDateUtc = page.NextCursorDateUtc
            _nextCursorId = page.NextCursorId
            btnLoadMore.Enabled = _hasMore
            UpdateActionButtons()

            If dgvTransactions.Rows.Count = 0 Then
                dgvTransactions.Visible = False
                stateOverlay.ShowEmpty(
                    "No transactions match the active filters",
                    "Adjust the date range, payment method, or receipt search text to view sales history.",
                    "Reset Filters",
                    AddressOf ResetFiltersAndRefresh)
            Else
                dgvTransactions.Visible = True
                stateOverlay.HideOverlay()
            End If
        Catch ex As OperationCanceledException
        Catch ex As Exception
            dgvTransactions.Visible = False
            stateOverlay.ShowError(
                "Unable to load transaction history",
                ex.Message,
                "Retry",
                Sub()
                    Dim t = RefreshDataAsync()
                End Sub)
        End Try
    End Function

    Private Sub AppendRows(items As IReadOnlyList(Of TransactionSummaryRow))
        For Each row As TransactionSummaryRow In items
            Dim phtText As String = PosDateNormalization.ToManilaDateTime(row.TransactionDate).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            Dim statusText As String = If(row.IsVoided, "Voided", "Completed")
            Dim retText As String = If(row.HasReturns, "Yes", "None")
            Dim idx As Integer = dgvTransactions.Rows.Add(
                row.TransactionNumber,
                row.ReceiptNumber,
                phtText,
                If(String.IsNullOrWhiteSpace(row.CustomerName), "Walk-in", row.CustomerName),
                row.PaymentMethod.ToString(),
                row.TotalAmount,
                statusText,
                retText)
            dgvTransactions.Rows(idx).Tag = row
            dgvTransactions.Rows(idx).Cells("colStatus").ApplyStatusCellStyle(If(row.IsVoided, VistaStatusTone.Danger, VistaStatusTone.Success))
            dgvTransactions.Rows(idx).Cells("colReturns").ApplyStatusCellStyle(If(row.HasReturns, VistaStatusTone.Warning, VistaStatusTone.Info))
        Next
    End Sub

    Private Function SelectedRow() As TransactionSummaryRow
        If dgvTransactions.SelectedRows.Count = 0 Then Return Nothing
        Return TryCast(dgvTransactions.SelectedRows(0).Tag, TransactionSummaryRow)
    End Function

    Private Function SelectedIntent() As PaymentIntent
        If dgvIntents.SelectedRows.Count = 0 Then Return Nothing
        Return TryCast(dgvIntents.SelectedRows(0).Tag, PaymentIntent)
    End Function

    Private Sub UpdateActionButtons()
        btnPreview.Visible = Not _showingIntents
        btnVerifyHash.Visible = Not _showingIntents
        btnReturn.Visible = (Not _showingIntents) AndAlso (Not _isReadOnly)
        btnPrintReturnSlip.Visible = Not _showingIntents
        btnVoid.Visible = (Not _showingIntents) AndAlso (Not _isReadOnly) AndAlso (_role <> UserRole.Cashier)

        btnRetryIntent.Visible = _showingIntents AndAlso (Not _isReadOnly)
        btnGatewayRefund.Visible = _showingIntents AndAlso (Not _isReadOnly) AndAlso (_role <> UserRole.Cashier)
        btnCashRefund.Visible = _showingIntents AndAlso (Not _isReadOnly)
        btnOverrideCancel.Visible = _showingIntents AndAlso (Not _isReadOnly)

        If _showingIntents Then
            Dim selIntent As PaymentIntent = SelectedIntent()
            Dim hasIntent As Boolean = selIntent IsNot Nothing
            Dim isPaidUnrec As Boolean = hasIntent AndAlso selIntent.Status = PaymentIntentStatus.PaidUnreconciled
            Dim isPendingOrExpired As Boolean = hasIntent AndAlso (selIntent.Status = PaymentIntentStatus.Pending OrElse selIntent.Status = PaymentIntentStatus.Expired)
            btnRetryIntent.Enabled = isPaidUnrec
            btnGatewayRefund.Enabled = isPaidUnrec
            btnCashRefund.Enabled = isPaidUnrec
            btnOverrideCancel.Enabled = isPendingOrExpired
            Return
        End If

        Dim sel As TransactionSummaryRow = SelectedRow()
        Dim hasSel As Boolean = sel IsNot Nothing
        btnPreview.Enabled = hasSel AndAlso sel.ReceiptId > 0
        btnVerifyHash.Enabled = hasSel AndAlso sel.ReceiptId > 0
        btnReturn.Enabled = (Not _isReadOnly) AndAlso hasSel AndAlso Not sel.IsVoided
        btnPrintReturnSlip.Enabled = hasSel AndAlso sel.HasReturns
        btnVoid.Enabled = (Not _isReadOnly) AndAlso (_role = UserRole.Manager OrElse _role = UserRole.SuperAdmin) AndAlso hasSel AndAlso Not sel.IsVoided AndAlso Not sel.HasReturns
    End Sub

    Private Sub dgvTransactions_SelectionChanged(sender As Object, e As EventArgs) Handles dgvTransactions.SelectionChanged
        UpdateActionButtons()
    End Sub

    Private Sub dgvIntents_SelectionChanged(sender As Object, e As EventArgs) Handles dgvIntents.SelectionChanged
        UpdateActionButtons()
    End Sub

    Private Async Sub btnTabSales_Click(sender As Object, e As EventArgs) Handles btnTabSales.Click
        SelectSubTab("Sales")
        Await RefreshDataAsync()
    End Sub

    Private Async Sub btnTabIntents_Click(sender As Object, e As EventArgs) Handles btnTabIntents.Click
        SelectSubTab("Intents")
        Await RefreshDataAsync()
    End Sub

    Private Async Sub btnSearch_Click(sender As Object, e As EventArgs) Handles btnSearch.Click
        Await RefreshDataAsync()
    End Sub

    Private Async Sub btnLoadMore_Click(sender As Object, e As EventArgs) Handles btnLoadMore.Click
        Await LoadNextPageAsync()
    End Sub

    Private Sub btnPreview_Click(sender As Object, e As EventArgs) Handles btnPreview.Click
        Dim sel As TransactionSummaryRow = SelectedRow()
        If sel Is Nothing OrElse sel.ReceiptId <= 0 OrElse _integrityService Is Nothing Then Return
        Using dlg As New ReceiptPreviewDialog(_integrityService, _printer, sel.ReceiptId)
            dlg.ShowDialog(Me)
        End Using
    End Sub

    Private Async Sub btnVerifyHash_Click(sender As Object, e As EventArgs) Handles btnVerifyHash.Click
        Dim sel As TransactionSummaryRow = SelectedRow()
        If sel Is Nothing OrElse sel.ReceiptId <= 0 OrElse _integrityService Is Nothing Then Return
        Try
            Dim res = Await _integrityService.VerifyReceiptForInspectionOrReprintAsync(sel.ReceiptId)
            If res.IsValid Then
                MessageBox.Show($"Receipt {res.ReceiptNumber} SHA-256 hash verified cleanly.", "Integrity Check Passed", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Else
                MessageBox.Show($"TAMPER DETECTED ({res.FailureKind}) on {res.ReceiptNumber}. Incident logged to the Tamper Audit Log.", "Integrity Alert", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End If
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Verify Hash Error")
        End Try
    End Sub

    Private Async Function ResolveActiveShiftIdAsync() As Task(Of Integer?)
        If _shiftService Is Nothing Then Return Nothing
        Try
            Dim openShift As CashierShift = Await _shiftService.GetOpenShiftAsync(_terminalId)
            If openShift IsNot Nothing Then Return openShift.Id
        Catch
        End Try
        Return Nothing
    End Function

    Private Async Sub btnReturn_Click(sender As Object, e As EventArgs) Handles btnReturn.Click
        Dim sel As TransactionSummaryRow = SelectedRow()
        If sel Is Nothing OrElse _isReadOnly OrElse _checkoutService Is Nothing OrElse _returnService Is Nothing Then Return
        Dim shiftId As Integer? = Await ResolveActiveShiftIdAsync()
        If _shiftService IsNot Nothing AndAlso Not shiftId.HasValue Then
            UiPreviewContext.ShowWarning(Me, "Open a cashier shift on this terminal before processing a sales return.", "Shift Required")
            Return
        End If
        Using dlg As New SalesReturnDialog(_checkoutService, _returnService, _authService, sel.Id, _role, shiftId, _vatService)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Await RefreshDataAsync()
                RaiseEvent DataMutated(Me, EventArgs.Empty)
            End If
        End Using
    End Sub

    Private Async Sub btnPrintReturnSlip_Click(sender As Object, e As EventArgs) Handles btnPrintReturnSlip.Click
        Dim sel As TransactionSummaryRow = SelectedRow()
        If sel Is Nothing OrElse Not sel.HasReturns OrElse _checkoutService Is Nothing Then Return
        Try
            Dim detail = Await _checkoutService.GetTransactionDetailAsync(sel.Id)
            If detail.Transaction Is Nothing OrElse detail.Returns Is Nothing OrElse detail.Returns.Count = 0 Then
                UiPreviewContext.ShowWarning(Me, "No sales return records found for this transaction.", "Print Return Slip")
                Return
            End If
            Dim vatCfg As VatConfiguration = If(_vatService IsNot Nothing, Await _vatService.GetCurrentAsync(), Nothing)
            Dim latestRet = detail.Returns.OrderByDescending(Function(r) r.Id).First()
            Dim slip As New SalesReturnSlipDto() With {
                .TransactionNumber = detail.Transaction.TransactionNumber,
                .ReceiptNumber = If(detail.Receipt IsNot Nothing, detail.Receipt.ReceiptNumber, String.Empty),
                .ReturnDate = latestRet.ReturnDate,
                .CustomerName = detail.Transaction.CustomerName,
                .RefundMethod = If(latestRet.RefundPaymentMethod.HasValue, latestRet.RefundPaymentMethod.Value.ToString(), detail.Transaction.PaymentMethod.ToString()),
                .ProcessedBy = latestRet.CreatedBy,
                .Lines = detail.Returns.Select(Function(r) New SalesReturnSlipLineDto() With {
                    .ProductName = r.ProductName,
                    .QuantityReturned = r.QuantityReturned,
                    .UnitPrice = r.UnitPrice,
                    .RefundAmount = r.RefundAmount,
                    .IsRestocked = r.IsRestocked,
                    .Reason = r.Reason,
                    .AuthorizedBy = r.AuthorizedBy
                }).ToArray()
            }
            Dim pdf = PosPdfReportExporter.GenerateSalesReturnSlipPdf(slip, vatCfg)
            Using dlg As New ReportPreviewDialog(pdf)
                dlg.ShowDialog(Me)
            End Using
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Print Return Slip")
        End Try
    End Sub

    Private Async Sub btnVoid_Click(sender As Object, e As EventArgs) Handles btnVoid.Click
        Dim sel As TransactionSummaryRow = SelectedRow()
        If sel Is Nothing OrElse _isReadOnly OrElse _voidService Is Nothing Then Return
        Dim shiftId As Integer? = Await ResolveActiveShiftIdAsync()
        If _shiftService IsNot Nothing AndAlso Not shiftId.HasValue Then
            UiPreviewContext.ShowWarning(Me, "Open a cashier shift on this terminal before voiding a transaction.", "Shift Required")
            Return
        End If
        Using dlg As New VoidTransactionDialog(_voidService, sel, shiftId)
            Dim dr As DialogResult = dlg.ShowDialog(Me)
            If dr = DialogResult.OK OrElse dr = DialogResult.Retry Then
                Await RefreshDataAsync()
                RaiseEvent DataMutated(Me, EventArgs.Empty)
            End If
        End Using
    End Sub

    Private Async Sub btnRetryIntent_Click(sender As Object, e As EventArgs) Handles btnRetryIntent.Click
        Dim intent As PaymentIntent = SelectedIntent()
        If intent Is Nothing OrElse _isReadOnly OrElse _paymentIntentService Is Nothing Then Return
        Try
            Await _paymentIntentService.RetryUnreconciledCheckoutAsync(intent.Id)
            Await RefreshIntentsAsync()
            RaiseEvent DataMutated(Me, EventArgs.Empty)
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Retry Checkout Error")
        End Try
    End Sub

    Private Async Sub btnGatewayRefund_Click(sender As Object, e As EventArgs) Handles btnGatewayRefund.Click
        Dim intent As PaymentIntent = SelectedIntent()
        If intent Is Nothing OrElse _isReadOnly OrElse _paymentIntentService Is Nothing Then Return
        Try
            Await _paymentIntentService.RefundUnreconciledViaGatewayAsync(intent.Id, "POS Manager E-Wallet Gateway Refund")
            Await RefreshIntentsAsync()
            RaiseEvent DataMutated(Me, EventArgs.Empty)
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Gateway Refund Error")
        End Try
    End Sub

    Private Async Sub btnCashRefund_Click(sender As Object, e As EventArgs) Handles btnCashRefund.Click
        Dim intent As PaymentIntent = SelectedIntent()
        If intent Is Nothing OrElse _isReadOnly OrElse _paymentIntentService Is Nothing Then Return
        Dim shiftId As Integer? = Await ResolveActiveShiftIdAsync()
        If Not shiftId.HasValue Then
            UiPreviewContext.ShowWarning(Me, "An open shift is required on this terminal to disburse a cash refund.", "Open Shift Required")
            Return
        End If
        Dim authorizedBy As String = Nothing
        If _role = UserRole.Cashier Then
            Using mgrDlg As New ManagerOverrideDialog($"Authorize cash refund of ₱{intent.Amount:N2} for Intent #{intent.Id}", _authService)
                If mgrDlg.ShowDialog(Me) <> DialogResult.OK OrElse mgrDlg.OverrideResult Is Nothing OrElse Not mgrDlg.OverrideResult.Authorized Then
                    Return
                End If
                authorizedBy = mgrDlg.OverrideResult.ManagerUsername
            End Using
        End If
        Try
            Await _paymentIntentService.RefundUnreconciledAsCashAsync(intent.Id, shiftId.Value, "POS Manager Approved Cash Refund", authorizedBy)
            Await RefreshIntentsAsync()
            RaiseEvent DataMutated(Me, EventArgs.Empty)
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Cash Refund Error")
        End Try
    End Sub

    Private Async Sub btnOverrideCancel_Click(sender As Object, e As EventArgs) Handles btnOverrideCancel.Click
        Dim intent As PaymentIntent = SelectedIntent()
        If intent Is Nothing OrElse _isReadOnly OrElse _paymentIntentService Is Nothing Then Return
        Dim authorizedBy As String = Nothing
        If _role = UserRole.Cashier Then
            Using mgrDlg As New ManagerOverrideDialog($"Authorize override cancel of Intent #{intent.Id}", _authService)
                If mgrDlg.ShowDialog(Me) <> DialogResult.OK OrElse mgrDlg.OverrideResult Is Nothing OrElse Not mgrDlg.OverrideResult.Authorized Then
                    Return
                End If
                authorizedBy = mgrDlg.OverrideResult.ManagerUsername
            End Using
        End If
        Try
            Await _paymentIntentService.OverrideCancelExpiredPendingIntentAsync(intent.Id, "POS Manager Override Cancel", authorizedBy)
            Await RefreshIntentsAsync()
            RaiseEvent DataMutated(Me, EventArgs.Empty)
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Override Cancel Error")
        End Try
    End Sub
End Class
