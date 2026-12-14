Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Exporting
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class ShiftManagementControl
    Private ReadOnly _shiftService As CashierShiftService
    Private ReadOnly _dailySummaryService As DailySummaryService
    Private ReadOnly _vatService As VatSettingsService
    Private ReadOnly _authService As AuthenticationService
    Private ReadOnly _paymentIntentService As PaymentIntentService
    Private ReadOnly _terminalId As String
    Private ReadOnly _isReadOnly As Boolean

    Private _segButtons As Dictionary(Of String, Button)
    Private _activeSubTab As String = "Shifts"
    Private _dailyCtrl As DailySummaryControl
    Private _openShift As CashierShift
    Private _shifts As IReadOnlyList(Of CashierShift) = Array.Empty(Of CashierShift)()
    Private _refreshCts As CancellationTokenSource

    Public Event ShiftStateChanged As EventHandler

    Public Sub New(
        shiftService As CashierShiftService,
        dailySummaryService As DailySummaryService,
        vatService As VatSettingsService,
        authService As AuthenticationService,
        terminalId As String,
        isReadOnly As Boolean,
        Optional paymentIntentService As PaymentIntentService = Nothing)

        InitializeComponent()
        _shiftService = shiftService
        _dailySummaryService = dailySummaryService
        _vatService = vatService
        _authService = authService
        _paymentIntentService = paymentIntentService
        _terminalId = If(String.IsNullOrWhiteSpace(terminalId), "POS-01", terminalId.Trim())
        _isReadOnly = isReadOnly

        _segButtons = PosShellHelper.BuildSegmentedBar(
            flpSegmented,
            {
                ("Shifts", "btnSegShifts"),
                ("Daily Sales Summary", "btnSegDailySummary")
            },
            AddressOf SelectSubTabAsync)

        ApplyTheme()
        ConfigureGrid()
        ApplySubTabChrome("Shifts")
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlActiveShiftCard.AccentColor = UiThemePalette.Primary
        pnlActiveShiftCard.CardPaddingLogical = 10
        pnlGridCard.CardPaddingLogical = 1
        lblShiftStatus.Font = UiThemePalette.HeaderFont
        lblFloatCap.Font = UiThemePalette.BodyFont
        lblFloatCap.ForeColor = UiThemePalette.Muted

        VistaControlStyling.StylePrimaryButton(btnOpenShift, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleDangerButton(btnCloseShift, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnExportTools, UiDensityProfile.ErpOperational)
        dgvShifts.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvShifts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    End Sub

    Private Sub ConfigureGrid()
        dgvShifts.Columns.Clear()
        Dim cId = dgvShifts.AddNotSortableColumn("colId", "Shift #", 70, VistaColumnKind.CriticalData)
        cId.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cId.Width = VistaDpiHelper.ScalePx(70, Me)

        Dim cTerm = dgvShifts.AddNotSortableColumn("colTerm", "Terminal", 82, VistaColumnKind.CriticalData)
        cTerm.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cTerm.Width = VistaDpiHelper.ScalePx(82, Me)

        Dim cUser = dgvShifts.AddNotSortableColumn("colUser", "Cashier", 120, VistaColumnKind.EllipsizableText)
        cUser.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        cUser.MinimumWidth = VistaDpiHelper.ScalePx(100, Me)

        Dim cOpened = dgvShifts.AddNotSortableColumn("colOpened", "Opened (PHT)", 130, VistaColumnKind.CriticalData)
        cOpened.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cOpened.Width = VistaDpiHelper.ScalePx(130, Me)

        Dim cClosed = dgvShifts.AddNotSortableColumn("colClosed", "Closed (PHT)", 130, VistaColumnKind.CriticalData)
        cClosed.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cClosed.Width = VistaDpiHelper.ScalePx(130, Me)

        For Each colDef In {("colOpen", "Opening"), ("colExp", "Expected"), ("colClose", "Closing"), ("colVar", "Variance")}
            Dim c = dgvShifts.AddNotSortableColumn(colDef.Item1, colDef.Item2, 98, VistaColumnKind.CriticalData)
            c.ApplyCurrencyColumn()
            c.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
            c.Width = VistaDpiHelper.ScalePx(98, Me)
        Next

        Dim cStatus = dgvShifts.AddNotSortableColumn("colStatus", "Status", 76, VistaColumnKind.CriticalData)
        cStatus.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cStatus.Width = VistaDpiHelper.ScalePx(76, Me)
    End Sub

    Public Sub CancelPendingRefresh()
        _dailyCtrl?.CancelPendingRefresh()
        If _refreshCts IsNot Nothing Then
            Try
                _refreshCts.Cancel()
            Catch
            End Try
            _refreshCts.Dispose()
            _refreshCts = Nothing
        End If
    End Sub

    Public Sub SelectDailySummaryReferencesTab()
        If _dailyCtrl IsNot Nothing Then
            _dailyCtrl.SelectReferencesTab()
        End If
    End Sub

    Public Async Function SelectSubTabAsync(subTabKey As String) As Task
        Dim normalized As String = If(String.Equals(subTabKey, "Daily Sales Summary", StringComparison.OrdinalIgnoreCase), "Daily Sales Summary", "Shifts")
        ApplySubTabChrome(normalized)
        Await RefreshDataAsync()
    End Function

    Private Sub ApplySubTabChrome(subTabKey As String)
        _activeSubTab = subTabKey
        PosShellHelper.HighlightSegmentedButtons(_segButtons, subTabKey)

        Dim isShifts As Boolean = String.Equals(subTabKey, "Shifts", StringComparison.Ordinal)
        tlpShiftsView.Visible = isShifts
        If Not isShifts Then
            If _dailyCtrl Is Nothing Then
                _dailyCtrl = New DailySummaryControl(_dailySummaryService) With {.Dock = DockStyle.Fill}
                pnlBodyHost.Controls.Add(_dailyCtrl)
            End If
            _dailyCtrl.Visible = True
        ElseIf _dailyCtrl IsNot Nothing Then
            _dailyCtrl.Visible = False
        End If
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If String.Equals(_activeSubTab, "Daily Sales Summary", StringComparison.Ordinal) Then
            If _dailyCtrl IsNot Nothing Then
                If _dailySummaryService IsNot Nothing Then
                    Await _dailyCtrl.RefreshDataAsync()
                Else
                    _dailyCtrl.LoadPreviewSampleData()
                End If
            End If
            Return
        End If

        If _shiftService Is Nothing Then Return
        CancelPendingRefresh()
        _refreshCts = New CancellationTokenSource()
        Dim ct As CancellationToken = _refreshCts.Token

        Try
            _openShift = Await _shiftService.GetOpenShiftAsync(_terminalId, ct)
            _shifts = Await _shiftService.GetShiftHistoryAsync(_terminalId, 100, ct)
            BindShiftState()
        Catch ex As OperationCanceledException
        Catch ex As Exception
            UiPreviewContext.ShowWarning(FindForm(), ex.Message, "Cashier Shifts")
        End Try
    End Function

    Public Sub LoadPreviewSampleData()
        Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
        _openShift = New CashierShift() With {
            .Id = 3,
            .TerminalId = _terminalId,
            .CashierUsername = "cashier",
            .OpeningFloat = 2000D,
            .OpenedAtUtc = nowUtc.AddHours(-3),
            .Status = CashierShiftStatus.Open,
            .RowVersion = 1UL
        }
        _shifts = New CashierShift() {
            _openShift,
            New CashierShift() With {
                .Id = 2,
                .TerminalId = _terminalId,
                .CashierUsername = "cashier",
                .OpeningFloat = 2000D,
                .ExpectedCash = 14850D,
                .ClosingFloat = 14850D,
                .CashVariance = 0D,
                .OpenedAtUtc = nowUtc.AddDays(-1).AddHours(-8),
                .ClosedAtUtc = nowUtc.AddDays(-1),
                .Status = CashierShiftStatus.Closed
            }
        }
        BindShiftState()
    End Sub

    Private Sub BindShiftState()
        If _openShift IsNot Nothing Then
            Dim openedPht As String = ManilaBusinessClock.ToManila(_openShift.OpenedAtUtc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            lblShiftStatus.Text = $"Shift #{_openShift.Id} Open ({_openShift.TerminalId}) — Cashier: {_openShift.CashierUsername} | Opened: {openedPht} PHT | Float: ₱{_openShift.OpeningFloat:N2}"
            lblShiftStatus.ForeColor = UiThemePalette.Primary
            lblFloatCap.Visible = False
            nudOpeningFloat.Visible = False
            btnOpenShift.Visible = False
            btnCloseShift.Visible = Not _isReadOnly
        Else
            lblShiftStatus.Text = $"No active cashier shift open on {_terminalId}."
            lblShiftStatus.ForeColor = UiThemePalette.DangerText
            lblFloatCap.Visible = Not _isReadOnly
            nudOpeningFloat.Visible = Not _isReadOnly
            btnOpenShift.Visible = Not _isReadOnly
            btnCloseShift.Visible = False
        End If

        dgvShifts.Rows.Clear()
        For Each s As CashierShift In _shifts
            Dim openPht As String = ManilaBusinessClock.ToManila(s.OpenedAtUtc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            Dim closePht As String = If(s.ClosedAtUtc.HasValue, ManilaBusinessClock.ToManila(s.ClosedAtUtc.Value).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), "--")
            Dim idx As Integer = dgvShifts.Rows.Add(
                s.Id,
                s.TerminalId,
                s.CashierUsername,
                openPht,
                closePht,
                s.OpeningFloat,
                If(s.ExpectedCash.HasValue, CType(s.ExpectedCash.Value, Object), Nothing),
                If(s.ClosingFloat.HasValue, CType(s.ClosingFloat.Value, Object), Nothing),
                If(s.CashVariance.HasValue, CType(s.CashVariance.Value, Object), Nothing),
                s.Status.ToString())
            dgvShifts.Rows(idx).Tag = s
            dgvShifts.Rows(idx).Cells("colStatus").ApplyStatusCellStyle(If(s.Status = CashierShiftStatus.Open, VistaStatusTone.Success, VistaStatusTone.Info))
        Next
    End Sub

    Private Async Sub btnOpenShift_Click(sender As Object, e As EventArgs) Handles btnOpenShift.Click
        If _shiftService Is Nothing OrElse _isReadOnly Then Return
        btnOpenShift.Enabled = False
        Try
            If _paymentIntentService IsNot Nothing Then
                Try
                    Await _paymentIntentService.ReconcileTerminalIntentsAsync(_terminalId)
                Catch
                End Try
            End If
            Await _shiftService.OpenShiftAsync(New OpenShiftRequest() With {
                .TerminalId = _terminalId,
                .OpeningFloat = Math.Round(nudOpeningFloat.Value, 2, MidpointRounding.ToEven)
            })
            Await RefreshDataAsync()
            RaiseEvent ShiftStateChanged(Me, EventArgs.Empty)
        Catch ex As Exception
            UiPreviewContext.ShowWarning(FindForm(), ex.Message, "Open Shift")
        Finally
            btnOpenShift.Enabled = True
        End Try
    End Sub

    Private Async Sub btnCloseShift_Click(sender As Object, e As EventArgs) Handles btnCloseShift.Click
        If _shiftService Is Nothing OrElse _openShift Is Nothing OrElse _isReadOnly Then Return
        If _paymentIntentService IsNot Nothing Then
            Try
                Await _paymentIntentService.ReconcileTerminalIntentsAsync(_terminalId)
            Catch
            End Try
        End If
        Using dlg As New ShiftCloseDialog(_shiftService, _authService, _openShift, Nothing, _paymentIntentService)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                If dlg.CloseSummary IsNot Nothing AndAlso dlg.CloseSummary.ZReading IsNot Nothing Then
                    Dim vatCfg As VatConfiguration = If(_vatService IsNot Nothing, Await _vatService.GetCurrentAsync(), Nothing)
                    Dim pdfRes = PosPdfReportExporter.GenerateZReadingPdf(dlg.CloseSummary.ZReading, vatCfg)
                    Using prev As New ReportPreviewDialog(pdfRes)
                        prev.ShowDialog(FindForm())
                    End Using
                End If
                Await RefreshDataAsync()
                RaiseEvent ShiftStateChanged(Me, EventArgs.Empty)
            End If
        End Using
    End Sub

    Private Sub btnExportTools_Click(sender As Object, e As EventArgs) Handles btnExportTools.Click
        Dim selShift = If(dgvShifts.SelectedRows.Count > 0, TryCast(dgvShifts.SelectedRows(0).Tag, CashierShift), Nothing)
        PosShellHelper.ShowToolsMenu(btnExportTools, {
            ("Preview X-Reading PDF...", _openShift IsNot Nothing AndAlso _shiftService IsNot Nothing, Sub() PreviewXReadingPdfAsync()),
            ("Reprint Selected Z-Reading PDF...", selShift IsNot Nothing AndAlso selShift.Status = CashierShiftStatus.Closed AndAlso _shiftService IsNot Nothing, Sub() PreviewZReadingPdfAsync(selShift)),
            ("Refresh", True, Sub() RefreshAsyncFireAndForget())
        })
    End Sub

    Private Async Sub RefreshAsyncFireAndForget()
        Await RefreshDataAsync()
    End Sub

    Private Async Sub PreviewXReadingPdfAsync()
        If _openShift Is Nothing OrElse _shiftService Is Nothing Then Return
        Try
            Dim xr = Await _shiftService.GetXReadingAsync(_openShift.Id)
            Dim vatCfg = If(_vatService IsNot Nothing, Await _vatService.GetCurrentAsync(), Nothing)
            Using dlg As New ReportPreviewDialog(PosPdfReportExporter.GenerateXReadingPdf(xr, vatCfg))
                dlg.ShowDialog(FindForm())
            End Using
        Catch ex As Exception
            UiPreviewContext.ShowWarning(FindForm(), ex.Message, "X-Reading PDF")
        End Try
    End Sub

    Private Async Sub PreviewZReadingPdfAsync(shift As CashierShift)
        If shift Is Nothing OrElse _shiftService Is Nothing Then Return
        Try
            Dim xr = Await _shiftService.GetXReadingAsync(shift.Id)
            Dim zr As New ZReadingReport() With {
                .Shift = xr.Shift,
                .Activity = xr.Activity,
                .ExpectedCash = If(shift.ExpectedCash, xr.ExpectedCash),
                .ClosingFloat = If(shift.ClosingFloat, 0D),
                .CashVariance = If(shift.CashVariance, 0D),
                .GrossSalesTotal = xr.GrossSalesTotal,
                .GeneratedAtUtc = ManilaBusinessClock.UtcNow()
            }
            Dim vatCfg = If(_vatService IsNot Nothing, Await _vatService.GetCurrentAsync(), Nothing)
            Using dlg As New ReportPreviewDialog(PosPdfReportExporter.GenerateZReadingPdf(zr, vatCfg))
                dlg.ShowDialog(FindForm())
            End Using
        Catch ex As Exception
            UiPreviewContext.ShowWarning(FindForm(), ex.Message, "Z-Reading PDF")
        End Try
    End Sub
End Class
