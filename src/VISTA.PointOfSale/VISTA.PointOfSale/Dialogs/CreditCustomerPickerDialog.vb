Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.UI

Public Class CreditCustomerPickerDialog
    Private ReadOnly _creditService As CreditManagementService
    Private _accounts As IReadOnlyList(Of CreditAccount) = Array.Empty(Of CreditAccount)()
    Private _loadCts As CancellationTokenSource
    Private _initialLoadTask As Task = Task.CompletedTask

    Friend ReadOnly Property InitialLoadTask As Task
        Get
            Return _initialLoadTask
        End Get
    End Property

    Public ReadOnly Property SelectedAccount As CreditAccount

    Public Sub New(creditService As CreditManagementService)
        InitializeComponent()
        _creditService = creditService
        ApplyTheme()
        ConfigureGrid()
        AddHandler Shown, Async Sub(s, e)
                                _initialLoadTask = LoadAccountsAsync()
                                Await _initialLoadTask
                            End Sub
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        pnlGridCard.CardPaddingLogical = 1
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        dgvCustomers.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvCustomers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        VistaControlStyling.StylePrimaryButton(btnSelect, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnSearch, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvCustomers.Columns.Clear()
        Dim colName = dgvCustomers.AddNotSortableColumn("colName", "Customer", 180, VistaColumnKind.EllipsizableText)
        colName.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colName.MinimumWidth = VistaDpiHelper.ScalePx(180, Me)

        Dim colPhone = dgvCustomers.AddNotSortableColumn("colPhone", "Phone", 120, VistaColumnKind.CriticalData)
        colPhone.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colPhone.Width = VistaDpiHelper.ScalePx(120, Me)

        Dim colBalance = dgvCustomers.AddNotSortableColumn("colBalance", "Balance", 115, VistaColumnKind.CriticalData)
        colBalance.ApplyCurrencyColumn()
        colBalance.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colBalance.Width = VistaDpiHelper.ScalePx(115, Me)

        Dim colStatus = dgvCustomers.AddNotSortableColumn("colStatus", "Eligibility", 175, VistaColumnKind.CriticalData)
        colStatus.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colStatus.Width = VistaDpiHelper.ScalePx(175, Me)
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

    Private Async Function LoadAccountsAsync() As Task
        If _creditService Is Nothing Then Return
        CancelPendingLoad()
        _loadCts = New CancellationTokenSource()
        Dim ct As CancellationToken = _loadCts.Token
        Try
            _accounts = Await _creditService.GetAccountsAsync(txtSearch.Text, False, ct)
            dgvCustomers.Rows.Clear()
            For Each acc As CreditAccount In _accounts
                Dim isBlocked As Boolean = acc.IsBlocked OrElse acc.CurrentBalance > 0D
                Dim statusText As String = If(isBlocked, $"Blocked (₱{acc.CurrentBalance:N2})", "Eligible (₱0.00)")
                Dim rowIdx As Integer = dgvCustomers.Rows.Add(acc.CustomerName, If(String.IsNullOrWhiteSpace(acc.Phone), "-", acc.Phone), acc.CurrentBalance, statusText)
                dgvCustomers.Rows(rowIdx).Tag = acc
                dgvCustomers.Rows(rowIdx).Cells("colStatus").ApplyStatusCellStyle(If(isBlocked, VistaStatusTone.Danger, VistaStatusTone.Success))
            Next
        Catch ex As OperationCanceledException
        Catch ex As Exception
            If Not IsDisposed Then
                UiPreviewContext.ShowWarning(Me, ex.Message, "Credit Accounts")
            End If
        End Try
    End Function

    Private Async Sub btnSearch_Click(sender As Object, e As EventArgs) Handles btnSearch.Click
        Await LoadAccountsAsync()
    End Sub

    Private Async Sub txtSearch_KeyDown(sender As Object, e As KeyEventArgs) Handles txtSearch.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            Await LoadAccountsAsync()
        End If
    End Sub

    Private Sub btnSelect_Click(sender As Object, e As EventArgs) Handles btnSelect.Click
        ConfirmSelection()
    End Sub

    Private Sub dgvCustomers_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvCustomers.CellDoubleClick
        If e.RowIndex >= 0 Then
            ConfirmSelection()
        End If
    End Sub

    Private Sub ConfirmSelection()
        If dgvCustomers.SelectedRows.Count = 0 Then Return
        Dim acc As CreditAccount = TryCast(dgvCustomers.SelectedRows(0).Tag, CreditAccount)
        If acc Is Nothing Then Return
        _SelectedAccount = acc
        DialogResult = DialogResult.OK
        Close()
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        CancelPendingLoad()
        MyBase.OnFormClosed(e)
    End Sub
End Class
