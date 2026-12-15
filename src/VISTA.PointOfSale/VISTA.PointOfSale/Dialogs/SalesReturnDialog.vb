Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Exporting
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class SalesReturnDialog
    Private ReadOnly _checkoutService As CheckoutService
    Private ReadOnly _returnService As SalesReturnService
    Private ReadOnly _authService As AuthenticationService
    Private ReadOnly _transactionId As Integer
    Private ReadOnly _role As UserRole
    Private ReadOnly _currentShiftId As Integer?
    Private ReadOnly _vatService As VatSettingsService

    Private _loadCts As CancellationTokenSource
    Private _lines As IReadOnlyList(Of SalesTransactionLine) = Array.Empty(Of SalesTransactionLine)()
    Private _returnedByProduct As New Dictionary(Of Integer, Integer)()
    Private _originalPaymentMethod As PaymentMethod = PaymentMethod.Cash
    Private _initialLoadTask As Task = Task.CompletedTask

    Friend ReadOnly Property InitialLoadTask As Task
        Get
            Return _initialLoadTask
        End Get
    End Property

    Public Sub New(
        checkoutService As CheckoutService,
        returnService As SalesReturnService,
        authService As AuthenticationService,
        transactionId As Integer,
        role As UserRole,
        Optional currentShiftId As Integer? = Nothing,
        Optional vatService As VatSettingsService = Nothing)

        InitializeComponent()
        _checkoutService = checkoutService
        _returnService = returnService
        _authService = authService
        _transactionId = transactionId
        _role = role
        _currentShiftId = currentShiftId
        _vatService = vatService

        ApplyTheme()
        ConfigureGrid()
        AddHandler Shown, Async Sub(s, e)
                                _initialLoadTask = LoadDetailAsync()
                                Await _initialLoadTask
                            End Sub
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        pnlGridCard.CardPaddingLogical = 1
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblTxInfo.Font = UiThemePalette.BodyFont
        lblTxInfo.ForeColor = UiThemePalette.Muted
        lblError.ForeColor = UiThemePalette.DangerText
        dgvLines.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvLines.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        VistaControlStyling.StylePrimaryButton(btnProcess, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvLines.Columns.Clear()
        Dim colProduct = dgvLines.AddNotSortableColumn("colProduct", "Product", 180, VistaColumnKind.EllipsizableText)
        colProduct.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProduct.MinimumWidth = VistaDpiHelper.ScalePx(180, Me)

        Dim colSold = dgvLines.AddNotSortableColumn("colSold", "Sold", 64, VistaColumnKind.CriticalData)
        colSold.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colSold.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
        colSold.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colSold.Width = VistaDpiHelper.ScalePx(64, Me)

        Dim colReturned = dgvLines.AddNotSortableColumn("colReturned", "Prior Ret", 82, VistaColumnKind.CriticalData)
        colReturned.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colReturned.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
        colReturned.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colReturned.Width = VistaDpiHelper.ScalePx(82, Me)

        Dim colRemain = dgvLines.AddNotSortableColumn("colRemain", "Returnable", 92, VistaColumnKind.CriticalData)
        colRemain.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colRemain.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
        colRemain.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colRemain.Width = VistaDpiHelper.ScalePx(92, Me)

        Dim colNet = dgvLines.AddNotSortableColumn("colNet", "Line Total", 105, VistaColumnKind.CriticalData)
        colNet.ApplyCurrencyColumn()
        colNet.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colNet.Width = VistaDpiHelper.ScalePx(105, Me)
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

    Private Async Function LoadDetailAsync() As Task
        If _checkoutService Is Nothing Then Return
        CancelPendingLoad()
        _loadCts = New CancellationTokenSource()
        Dim ct As CancellationToken = _loadCts.Token
        Try
            Dim detail = Await _checkoutService.GetTransactionDetailAsync(_transactionId, ct)
            If detail.Transaction Is Nothing Then
                ShowError("Transaction not found.")
                btnProcess.Enabled = False
                Return
            End If

            lblTxInfo.Text = $"TX #: {detail.Transaction.TransactionNumber}   |   Payment: {detail.Transaction.PaymentMethod}"
            _originalPaymentMethod = detail.Transaction.PaymentMethod
            If _originalPaymentMethod = PaymentMethod.GCash OrElse _originalPaymentMethod = PaymentMethod.BankTransfer Then
                cboRefundMethod.Items.Clear()
                cboRefundMethod.Items.Add("Manual Portal / Bank Refund (E-Wallet Clearing)")
                cboRefundMethod.Items.Add("Cash Payout (Manager Approved)")
                cboRefundMethod.SelectedIndex = 0
                flpRefundMethod.Visible = True
            Else
                flpRefundMethod.Visible = False
            End If
            _lines = detail.Transaction.Lines
            _returnedByProduct = New Dictionary(Of Integer, Integer)()
            For Each r As SalesReturn In detail.Returns
                If _returnedByProduct.ContainsKey(r.ProductId) Then
                    _returnedByProduct(r.ProductId) += r.QuantityReturned
                Else
                    _returnedByProduct(r.ProductId) = r.QuantityReturned
                End If
            Next

            dgvLines.Rows.Clear()
            For Each l As SalesTransactionLine In _lines
                Dim prior As Integer = If(_returnedByProduct.ContainsKey(l.ProductId), _returnedByProduct(l.ProductId), 0)
                Dim remQty As Integer = Math.Max(0, l.Quantity - prior)
                Dim idx As Integer = dgvLines.Rows.Add(l.ProductName, l.Quantity, prior, remQty, l.LineTotal)
                dgvLines.Rows(idx).Tag = l
            Next

            UpdateQtyBounds()
        Catch ex As OperationCanceledException
        Catch ex As Exception
            If Not IsDisposed Then
                ShowError(ex.Message)
                btnProcess.Enabled = False
            End If
        End Try
    End Function

    Private Sub dgvLines_SelectionChanged(sender As Object, e As EventArgs) Handles dgvLines.SelectionChanged
        UpdateQtyBounds()
    End Sub

    Private Sub UpdateQtyBounds()
        If dgvLines.SelectedRows.Count = 0 Then
            nudQty.Maximum = 1
            nudQty.Value = 1
            btnProcess.Enabled = False
            Return
        End If
        Dim line As SalesTransactionLine = TryCast(dgvLines.SelectedRows(0).Tag, SalesTransactionLine)
        If line Is Nothing Then
            btnProcess.Enabled = False
            Return
        End If

        Dim prior As Integer = If(_returnedByProduct.ContainsKey(line.ProductId), _returnedByProduct(line.ProductId), 0)
        Dim remQty As Integer = Math.Max(0, line.Quantity - prior)
        If remQty <= 0 Then
            nudQty.Maximum = 1
            nudQty.Value = 1
            btnProcess.Enabled = False
        Else
            nudQty.Maximum = remQty
            nudQty.Value = 1
            btnProcess.Enabled = True
        End If
    End Sub

    Private Async Sub btnProcess_Click(sender As Object, e As EventArgs) Handles btnProcess.Click
        lblError.Visible = False
        If _returnService Is Nothing OrElse dgvLines.SelectedRows.Count = 0 Then Return
        Dim line As SalesTransactionLine = TryCast(dgvLines.SelectedRows(0).Tag, SalesTransactionLine)
        If line Is Nothing Then Return

        Dim reason As String = txtReason.Text.Trim()
        If String.IsNullOrEmpty(reason) Then
            ShowError("Return reason is required.")
            Return
        End If

        Dim authorizedBy As String = Nothing
        If _role = UserRole.Cashier Then
            Using mgrDlg As New ManagerOverrideDialog($"Authorize return of {CInt(nudQty.Value)} x {line.ProductName}", _authService)
                If mgrDlg.ShowDialog(Me) <> DialogResult.OK OrElse mgrDlg.OverrideResult Is Nothing OrElse Not mgrDlg.OverrideResult.Authorized Then
                    Return
                End If
                authorizedBy = mgrDlg.OverrideResult.ManagerUsername
            End Using
        End If

        btnProcess.Enabled = False
        Try
            Dim refundMethod As PaymentMethod? = Nothing
            If _originalPaymentMethod = PaymentMethod.GCash OrElse _originalPaymentMethod = PaymentMethod.BankTransfer Then
                refundMethod = If(cboRefundMethod.SelectedIndex = 1, PaymentMethod.Cash, _originalPaymentMethod)
            End If
            Dim req As New ReturnRequest() With {
                .OriginalTransactionId = _transactionId,
                .ShiftId = _currentShiftId,
                .ProductId = line.ProductId,
                .QuantityReturned = CInt(nudQty.Value),
                .RefundPaymentMethod = refundMethod,
                .Reason = reason,
                .IsRestocked = chkRestock.Checked,
                .AuthorizedBy = authorizedBy
            }
            Dim returnId As Integer = Await _returnService.ProcessReturnAsync(req)
            If Not UiPreviewContext.IsPreviewMode Then
                Dim printAns = MessageBox.Show(
                    Me,
                    "Sales return processed. Print Sales Return Slip / Credit Memo PDF?",
                    "Sales Return Slip",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question)
                If printAns = DialogResult.Yes Then
                    Dim detail = Await _checkoutService.GetTransactionDetailAsync(_transactionId)
                    Dim retRecord = If(detail.Returns IsNot Nothing, detail.Returns.FirstOrDefault(Function(r) r.Id = returnId), Nothing)
                    If detail.Transaction IsNot Nothing AndAlso retRecord IsNot Nothing Then
                        Dim vatCfg As VatConfiguration = If(_vatService IsNot Nothing, Await _vatService.GetCurrentAsync(), Nothing)
                        Dim slip As New SalesReturnSlipDto() With {
                            .TransactionNumber = detail.Transaction.TransactionNumber,
                            .ReceiptNumber = If(detail.Receipt IsNot Nothing, detail.Receipt.ReceiptNumber, String.Empty),
                            .ReturnDate = retRecord.ReturnDate,
                            .CustomerName = detail.Transaction.CustomerName,
                            .RefundMethod = If(retRecord.RefundPaymentMethod.HasValue, retRecord.RefundPaymentMethod.Value.ToString(), detail.Transaction.PaymentMethod.ToString()),
                            .ProcessedBy = retRecord.CreatedBy,
                            .Lines = New SalesReturnSlipLineDto() {
                                New SalesReturnSlipLineDto() With {
                                    .ProductName = retRecord.ProductName,
                                    .QuantityReturned = retRecord.QuantityReturned,
                                    .UnitPrice = retRecord.UnitPrice,
                                    .RefundAmount = retRecord.RefundAmount,
                                    .IsRestocked = retRecord.IsRestocked,
                                    .Reason = retRecord.Reason,
                                    .AuthorizedBy = retRecord.AuthorizedBy
                                }
                            }
                        }
                        Dim pdf = PosPdfReportExporter.GenerateSalesReturnSlipPdf(slip, vatCfg)
                        Using previewDlg As New ReportPreviewDialog(pdf)
                            previewDlg.ShowDialog(Me)
                        End Using
                    End If
                End If
            End If
            DialogResult = DialogResult.OK
            Close()
        Catch ex As Exception
            ShowError(ex.Message)
            btnProcess.Enabled = True
        End Try
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub

    Private Sub ShowError(msg As String)
        lblError.Text = msg
        lblError.Visible = True
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        CancelPendingLoad()
        MyBase.OnFormClosed(e)
    End Sub
End Class
