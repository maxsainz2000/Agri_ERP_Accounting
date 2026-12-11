Option Strict On
Option Explicit On
Option Compare Binary

Imports System.ComponentModel
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class ShiftCloseDialog
    Private ReadOnly _shiftService As CashierShiftService
    Private ReadOnly _authService As AuthenticationService
    Private ReadOnly _paymentIntentService As PaymentIntentService
    Private ReadOnly _shift As CashierShift

    Private _xReading As XReadingReport
    Private _blockingIntents As IReadOnlyList(Of PaymentIntent) = Array.Empty(Of PaymentIntent)()
    Private _overrideAuthorizedBy As String
    Private _overrideReason As String
    Private _initialLoadTask As Task = Task.CompletedTask

    Friend ReadOnly Property InitialLoadTask As Task
        Get
            Return _initialLoadTask
        End Get
    End Property

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property CloseSummary As ShiftCloseSummary

    Public Sub New(
        shiftService As CashierShiftService,
        authService As AuthenticationService,
        shift As CashierShift,
        Optional previewXReading As XReadingReport = Nothing,
        Optional paymentIntentService As PaymentIntentService = Nothing)

        InitializeComponent()
        _shiftService = shiftService
        _authService = authService
        _paymentIntentService = paymentIntentService
        _shift = If(shift, New CashierShift())
        _xReading = previewXReading

        ApplyTheme()
        ConfigureBlockingGrid()

        If _xReading IsNot Nothing Then
            BindXReading()
        End If

        AddHandler Shown, Async Sub(s, e)
                                If _shiftService IsNot Nothing AndAlso _shift.Id > 0 AndAlso Not UiPreviewContext.IsPreviewMode Then
                                    _initialLoadTask = LoadShiftStateAsync()
                                    Await _initialLoadTask
                                End If
                            End Sub
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlSummaryCard.AccentColor = UiThemePalette.Primary
        pnlSummaryCard.CardPaddingLogical = 12
        pnlBlockingCard.AccentColor = UiThemePalette.Danger
        pnlBlockingCard.CardPaddingLogical = 10
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblExpectedVal.Font = UiThemePalette.HeaderFont
        lblVarianceVal.Font = UiThemePalette.HeaderFont
        lblBlockingWarning.Font = UiThemePalette.HeaderFont
        lblBlockingWarning.ForeColor = UiThemePalette.DangerText
        lblError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StylePrimaryButton(btnCloseShift, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleDangerButton(btnOverridePending, UiDensityProfile.ErpOperational)
        dgvBlocking.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvBlocking.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    End Sub

    Private Sub ConfigureBlockingGrid()
        dgvBlocking.Columns.Clear()
        Dim cId = dgvBlocking.AddNotSortableColumn("colId", "Intent #", 76, VistaColumnKind.CriticalData)
        cId.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cId.Width = VistaDpiHelper.ScalePx(76, Me)

        Dim cRef = dgvBlocking.AddNotSortableColumn("colRef", "Gateway Ref", 170, VistaColumnKind.EllipsizableText)
        cRef.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        cRef.MinimumWidth = VistaDpiHelper.ScalePx(150, Me)

        Dim cAmt = dgvBlocking.AddNotSortableColumn("colAmt", "Amount", 110, VistaColumnKind.CriticalData)
        cAmt.ApplyCurrencyColumn()
        cAmt.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cAmt.Width = VistaDpiHelper.ScalePx(110, Me)

        Dim cStatus = dgvBlocking.AddNotSortableColumn("colStatus", "Status", 145, VistaColumnKind.CriticalData)
        cStatus.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        cStatus.Width = VistaDpiHelper.ScalePx(145, Me)
    End Sub

    Private Async Function LoadShiftStateAsync() As Task
        Try
            If _paymentIntentService IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_shift.TerminalId) Then
                Try
                    Await _paymentIntentService.ReconcileTerminalIntentsAsync(_shift.TerminalId)
                Catch
                End Try
            End If
            _xReading = Await _shiftService.GetXReadingAsync(_shift.Id)
            _blockingIntents = Await _shiftService.GetBlockingPaymentIntentsForShiftAsync(_shift.Id)
            BindXReading()
            BindBlockingIntents()
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Shift Close")
        End Try
    End Function

    Private Sub BindXReading()
        If _xReading Is Nothing Then Return
        Dim act = _xReading.Activity
        lblXSummary.Text = $"Shift #{_xReading.Shift.Id} ({_xReading.Shift.TerminalId}) — Opening Float: ₱{_xReading.Shift.OpeningFloat:N2} | Cash Sales: ₱{act.CashSalesTotal:N2} | Cash Utang: ₱{act.CashCreditPaymentsTotal:N2} | Cash Returns/Refunds: ₱{(act.CashSalesReturnsTotal + act.CashIntentRefundsTotal):N2}"
        lblExpectedVal.Text = $"₱{_xReading.ExpectedCash:N2}"
        nudClosingFloat.Value = Math.Max(0D, Math.Min(nudClosingFloat.Maximum, _xReading.ExpectedCash))
        UpdateVariance()
    End Sub

    Private Sub BindBlockingIntents()
        dgvBlocking.Rows.Clear()
        If _blockingIntents Is Nothing OrElse _blockingIntents.Count = 0 Then
            pnlBlockingCard.Visible = False
            btnCloseShift.Enabled = True
            Return
        End If

        pnlBlockingCard.Visible = True
        Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
        Dim allExpiredPending As Boolean = True
        For Each intent As PaymentIntent In _blockingIntents
            dgvBlocking.Rows.Add(intent.Id, If(intent.GatewayReferenceNumber, intent.GatewaySessionId), intent.Amount, intent.Status.ToString())
            If intent.Status <> PaymentIntentStatus.Pending OrElse intent.ExpiresAt > nowUtc Then
                allExpiredPending = False
            End If
        Next

        If allExpiredPending AndAlso Not String.IsNullOrWhiteSpace(_overrideAuthorizedBy) Then
            lblBlockingWarning.Text = $"Manager override authorized by {_overrideAuthorizedBy}. Ready to close."
            lblBlockingWarning.ForeColor = UiThemePalette.Primary
            btnOverridePending.Visible = False
            btnCloseShift.Enabled = True
        ElseIf allExpiredPending Then
            lblBlockingWarning.Text = "Expired Pending e-wallet intent(s) block shift close. Manager override required."
            btnOverridePending.Visible = True
            btnCloseShift.Enabled = False
        Else
            lblBlockingWarning.Text = "Unreconciled or active e-wallet intent(s) must be resolved in Transactions before closing."
            btnOverridePending.Visible = False
            btnCloseShift.Enabled = False
        End If
    End Sub

    Private Sub nudClosingFloat_ValueChanged(sender As Object, e As EventArgs) Handles nudClosingFloat.ValueChanged
        UpdateVariance()
    End Sub

    Private Sub UpdateVariance()
        Dim expected As Decimal = If(_xReading IsNot Nothing, _xReading.ExpectedCash, 0D)
        Dim variance As Decimal = Math.Round(nudClosingFloat.Value - expected, 2, MidpointRounding.ToEven)
        Dim label As String = If(variance = 0D, "Exact", If(variance > 0D, "Over", "Short"))
        lblVarianceVal.Text = $"₱{variance:N2} ({label})"
        lblVarianceVal.ForeColor = If(variance = 0D, UiThemePalette.Primary, UiThemePalette.DangerText)
    End Sub

    Private Sub btnOverridePending_Click(sender As Object, e As EventArgs) Handles btnOverridePending.Click
        Using dlg As New ManagerOverrideDialog("Authorize cancelling expired Pending e-wallet intents at shift close", _authService)
            If dlg.ShowDialog(Me) = DialogResult.OK AndAlso dlg.OverrideResult IsNot Nothing AndAlso dlg.OverrideResult.Authorized Then
                _overrideAuthorizedBy = dlg.OverrideResult.ManagerUsername
                _overrideReason = "Manager override at shift close"
                BindBlockingIntents()
            End If
        End Using
    End Sub

    Private Async Sub btnCloseShift_Click(sender As Object, e As EventArgs) Handles btnCloseShift.Click
        lblError.Visible = False
        If _shiftService Is Nothing Then
            DialogResult = DialogResult.Cancel
            Close()
            Return
        End If

        btnCloseShift.Enabled = False
        Try
            CloseSummary = Await _shiftService.CloseShiftAsync(New CloseShiftRequest() With {
                .ShiftId = _shift.Id,
                .ExpectedRowVersion = _shift.RowVersion,
                .ClosingFloat = Math.Round(nudClosingFloat.Value, 2, MidpointRounding.ToEven),
                .Notes = txtNotes.Text.Trim(),
                .OverrideExpiredPendingIntents = Not String.IsNullOrWhiteSpace(_overrideAuthorizedBy),
                .OverrideAuthorizedBy = _overrideAuthorizedBy,
                .OverrideReason = _overrideReason
            })
            DialogResult = DialogResult.OK
            Close()
        Catch ex As Exception
            lblError.Text = ex.Message
            lblError.Visible = True
            btnCloseShift.Enabled = True
        End Try
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub
End Class
