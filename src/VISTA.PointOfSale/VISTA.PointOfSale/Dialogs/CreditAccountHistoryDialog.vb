Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.UI

Public Class CreditAccountHistoryDialog
    Private ReadOnly _creditService As CreditManagementService
    Private ReadOnly _account As CreditAccount
    Private _loadCts As CancellationTokenSource
    Private _initialLoadTask As Task = Task.CompletedTask

    Friend ReadOnly Property InitialLoadTask As Task
        Get
            Return _initialLoadTask
        End Get
    End Property

    Public Sub New(creditService As CreditManagementService, account As CreditAccount)
        InitializeComponent()
        _creditService = creditService
        _account = account

        If account IsNot Nothing Then
            lblTitle.Text = $"Credit Account History — {account.CustomerName}"
            lblSummary.Text = $"Balance: ₱{account.CurrentBalance:N2}   |   Extended: ₱{account.TotalCreditExtended:N2}   |   Paid: ₱{account.TotalPaymentsReceived:N2}"
        End If
        ApplyTheme()
        ConfigureGrids()
        AddHandler Shown, Async Sub(s, e)
                                _initialLoadTask = LoadHistoryAsync()
                                Await _initialLoadTask
                            End Sub
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblSummary.Font = UiThemePalette.BodyFont
        lblSummary.ForeColor = UiThemePalette.Muted
        dgvPayments.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvPayments.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvTransactions.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvTransactions.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        VistaControlStyling.StyleSecondaryButton(btnClose, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrids()
        dgvPayments.Columns.Clear()
        Dim colPayDate = dgvPayments.AddNotSortableColumn("colPayDate", "Date (PHT)", 140, VistaColumnKind.CriticalData)
        colPayDate.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colPayDate.Width = VistaDpiHelper.ScalePx(140, Me)

        Dim colPayMethod = dgvPayments.AddNotSortableColumn("colPayMethod", "Method", 110, VistaColumnKind.CriticalData)
        colPayMethod.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colPayMethod.Width = VistaDpiHelper.ScalePx(110, Me)

        Dim colPayAmt = dgvPayments.AddNotSortableColumn("colPayAmt", "Amount", 115, VistaColumnKind.CriticalData)
        colPayAmt.ApplyCurrencyColumn()
        colPayAmt.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colPayAmt.Width = VistaDpiHelper.ScalePx(115, Me)

        Dim colRecBy = dgvPayments.AddNotSortableColumn("colRecBy", "Received By", 120, VistaColumnKind.CriticalData)
        colRecBy.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colRecBy.Width = VistaDpiHelper.ScalePx(120, Me)

        Dim colNotes = dgvPayments.AddNotSortableColumn("colNotes", "Notes", 180, VistaColumnKind.EllipsizableText)
        colNotes.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colNotes.MinimumWidth = VistaDpiHelper.ScalePx(180, Me)

        dgvTransactions.Columns.Clear()
        Dim colTxDate = dgvTransactions.AddNotSortableColumn("colTxDate", "Date (PHT)", 140, VistaColumnKind.CriticalData)
        colTxDate.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colTxDate.Width = VistaDpiHelper.ScalePx(140, Me)

        Dim colTxNum = dgvTransactions.AddNotSortableColumn("colTxNum", "TX #", 170, VistaColumnKind.CriticalData)
        colTxNum.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colTxNum.MinimumWidth = VistaDpiHelper.ScalePx(170, Me)

        Dim colOrNum = dgvTransactions.AddNotSortableColumn("colOrNum", "OR #", 140, VistaColumnKind.CriticalData)
        colOrNum.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colOrNum.Width = VistaDpiHelper.ScalePx(140, Me)

        Dim colTxTotal = dgvTransactions.AddNotSortableColumn("colTxTotal", "Total", 120, VistaColumnKind.CriticalData)
        colTxTotal.ApplyCurrencyColumn()
        colTxTotal.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colTxTotal.Width = VistaDpiHelper.ScalePx(120, Me)

        Dim colVoid = dgvTransactions.AddNotSortableColumn("colVoid", "Status", 120, VistaColumnKind.CriticalData)
        colVoid.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colVoid.Width = VistaDpiHelper.ScalePx(120, Me)
    End Sub

    Private Sub CancelPendingLoad()
        If _loadCts IsNot Nothing Then
            Try
                _loadCts.Cancel()
            Catch
            End Try
            _loadCts.Dispose()
            _loadCts = Nothing
        End If
    End Sub

    Private Async Function LoadHistoryAsync() As Task
        If _creditService Is Nothing OrElse _account Is Nothing Then Return
        CancelPendingLoad()
        _loadCts = New CancellationTokenSource()
        Dim ct As CancellationToken = _loadCts.Token
        Try
            Dim payments = Await _creditService.GetPaymentHistoryAsync(_account.Id, ct)
            dgvPayments.Rows.Clear()
            For Each p As CreditPayment In payments
                Dim dtStr As String = PosDateNormalization.ToManilaDateTime(p.PaymentDate).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                dgvPayments.Rows.Add(dtStr, p.PaymentMethod.ToString(), p.PaymentAmount, p.ReceivedBy, If(String.IsNullOrWhiteSpace(p.Notes), "-", p.Notes))
            Next

            Dim txs = Await _creditService.GetCreditTransactionsAsync(_account.Id, ct)
            dgvTransactions.Rows.Clear()
            For Each t As CreditTransactionHistoryItem In txs
                Dim dtStr As String = PosDateNormalization.ToManilaDateTime(t.TransactionDate).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                Dim rowIdx As Integer = dgvTransactions.Rows.Add(dtStr, t.TransactionNumber, If(String.IsNullOrWhiteSpace(t.ReceiptNumber), "-", t.ReceiptNumber), t.TotalAmount, If(t.IsVoided, "Voided", "Completed"))
                dgvTransactions.Rows(rowIdx).Cells("colVoid").ApplyStatusCellStyle(If(t.IsVoided, VistaStatusTone.Danger, VistaStatusTone.Success))
            Next
        Catch ex As OperationCanceledException
        Catch ex As Exception
            If Not IsDisposed Then
                UiPreviewContext.ShowWarning(Me, ex.Message, "Credit Account History")
            End If
        End Try
    End Function

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        Close()
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        CancelPendingLoad()
        MyBase.OnFormClosed(e)
    End Sub
End Class
