Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class ActivityLogsControl
    Implements IAccountingModuleControl

    Private ReadOnly _queryService As ActivityLogQueryService
    Private _loadCts As CancellationTokenSource
    Private _isInitializing As Boolean = True

    Public Sub New(queryService As ActivityLogQueryService)
        InitializeComponent()
        _queryService = queryService
        ApplyTheme()
        ConfigureFilters()
        ConfigureGrid()
        _isInitializing = False

        If UiPreviewContext.IsPreviewMode Then
            LoadPreviewSampleData()
        End If
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlFilterCard.CardPaddingLogical = 10
        pnlGridCard.CardPaddingLogical = 10
        VistaControlStyling.StylePrimaryButton(btnApply, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureFilters()
        cboSourceApp.Items.Clear()
        cboSourceApp.Items.AddRange(New Object() {
            "All Apps",
            "VISTA.Accounting",
            "VISTA.Procurement",
            "VISTA.Inventory",
            "VISTA.PointOfSale"
        })
        cboSourceApp.SelectedIndex = 0

        cboActionType.Items.Clear()
        cboActionType.Items.AddRange(New Object() {
            "All Actions",
            ActivityActionTypes.LOGIN_SUCCESS,
            ActivityActionTypes.LOGIN_FAILED,
            ActivityActionTypes.LOGIN_LOCKED,
            ActivityActionTypes.LOGIN_DENIED_ROLE,
            ActivityActionTypes.LOGOUT,
            ActivityActionTypes.PASSWORD_CHANGED,
            ActivityActionTypes.MANAGER_OVERRIDE_SUCCESS,
            ActivityActionTypes.MANAGER_OVERRIDE_FAILED,
            ActivityActionTypes.USER_CREATED,
            ActivityActionTypes.USER_UPDATED,
            ActivityActionTypes.USER_PASSWORD_RESET,
            ActivityActionTypes.USER_UNLOCKED,
            ActivityActionTypes.ROLE_PERMISSIONS_UPDATED,
            ActivityActionTypes.VAT_CONFIG_UPDATED,
            ActivityActionTypes.DB_BACKUP,
            ActivityActionTypes.PO_SUBMITTED,
            ActivityActionTypes.PO_RECEIVED,
            ActivityActionTypes.PO_CANCELLED,
            ActivityActionTypes.VENDOR_RETURN_POSTED,
            ActivityActionTypes.RESTOCK_REQUESTED,
            ActivityActionTypes.RESTOCK_REQUEST_RESOLVED,
            ActivityActionTypes.SHRINKAGE_RECORDED,
            ActivityActionTypes.INVENTORY_AUDIT_POSTED,
            ActivityActionTypes.POS_CHECKOUT,
            ActivityActionTypes.POS_RETURN,
            ActivityActionTypes.POS_VOID,
            ActivityActionTypes.GL_ADJUSTING_POSTED,
            ActivityActionTypes.GL_REVERSAL_POSTED,
            ActivityActionTypes.GL_OPENING_POSTED,
            ActivityActionTypes.TAX_REMITTANCE_POSTED,
            ActivityActionTypes.EXPENSE_POSTED,
            ActivityActionTypes.PERIOD_CLOSED,
            ActivityActionTypes.FISCAL_YEAR_CLOSED,
            ActivityActionTypes.VAT_RETURN_FILED,
            ActivityActionTypes.VAT_RETURN_AMENDED
        })
        cboActionType.SelectedIndex = 0
        cboActionType.DropDownWidth = VistaDpiHelper.ScalePx(216, Me)

        Dim todayManila As Date = ManilaBusinessClock.TodayManila()
        dtpFrom.Value = todayManila.AddDays(-7)
        dtpTo.Value = todayManila
    End Sub

    Private Sub ConfigureGrid()
        dgvLogs.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvLogs.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvLogs.DefaultCellStyle.WrapMode = DataGridViewTriState.True
        dgvLogs.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells
        dgvLogs.Columns.Clear()

        Dim colTime = dgvLogs.AddNotSortableColumn("colTime", "Time (PHT)", 122, VistaColumnKind.CriticalData)
        colTime.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colTime.Width = VistaDpiHelper.ScalePx(122, Me)

        Dim colApp = dgvLogs.AddNotSortableColumn("colApp", "App", 126, VistaColumnKind.CriticalData)
        colApp.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colApp.Width = VistaDpiHelper.ScalePx(126, Me)

        Dim colUser = dgvLogs.AddNotSortableColumn("colUser", "User", 86, VistaColumnKind.CriticalData)
        colUser.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colUser.Width = VistaDpiHelper.ScalePx(86, Me)

        Dim colAction = dgvLogs.AddNotSortableColumn("colAction", "Action", 152, VistaColumnKind.CriticalData)
        colAction.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colAction.Width = VistaDpiHelper.ScalePx(152, Me)

        Dim colTarget = dgvLogs.AddNotSortableColumn("colTarget", "Target", 128, VistaColumnKind.EllipsizableText)
        colTarget.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colTarget.Width = VistaDpiHelper.ScalePx(128, Me)

        Dim colSummary = dgvLogs.AddNotSortableColumn("colSummary", "Summary", 250, VistaColumnKind.EllipsizableText)
        colSummary.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colSummary.MinimumWidth = VistaDpiHelper.ScalePx(250, Me)

        Dim colStatus = dgvLogs.AddNotSortableColumn("colStatus", "Status", 70, VistaColumnKind.CriticalData)
        colStatus.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colStatus.Width = VistaDpiHelper.ScalePx(70, Me)
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
    End Sub

    Public Async Function ReloadAsync(ct As CancellationToken) As Task Implements IAccountingModuleControl.ReloadAsync
        If _queryService Is Nothing Then Return
        CancelPendingRefresh()
        _loadCts = CancellationTokenSource.CreateLinkedTokenSource(ct)
        Dim token As CancellationToken = _loadCts.Token

        Try
            Dim filter As New ActivityLogFilter() With {
                .SourceApp = If(cboSourceApp.SelectedIndex > 0, Convert.ToString(cboSourceApp.SelectedItem, CultureInfo.InvariantCulture), String.Empty),
                .ActionType = If(cboActionType.SelectedIndex > 0, Convert.ToString(cboActionType.SelectedItem, CultureInfo.InvariantCulture), String.Empty),
                .UsernameSearch = txtUsername.Text.Trim(),
                .FromManilaDate = dtpFrom.Value.Date,
                .ToManilaDate = dtpTo.Value.Date,
                .Limit = 500
            }

            Dim rows As IReadOnlyList(Of ActivityLogRecord) = Await _queryService.GetLogsAsync(filter, token)
            If IsDisposed OrElse token.IsCancellationRequested Then Return
            BindRows(rows)
        Catch ex As OperationCanceledException
        Catch ex As ObjectDisposedException
        Catch ex As Exception
            If Not IsDisposed Then
                UiPreviewContext.ShowWarning(FindForm(), ex.Message, "Activity Logs")
            End If
        End Try
    End Function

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

    Public Sub LoadPreviewSampleData()
        Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
        BindRows(New ActivityLogRecord() {
            New ActivityLogRecord() With {.OccurredAtUtc = nowUtc.AddMinutes(-2), .SourceApp = "VISTA.Accounting", .Username = "accountant", .ActionType = ActivityActionTypes.VAT_CONFIG_UPDATED, .EntityType = "Pos_VatConfiguration", .EntityId = "1", .Summary = "Updated store tax settings: Mode=VAT, VatRate=0.12.", .IsSuccess = True},
            New ActivityLogRecord() With {.OccurredAtUtc = nowUtc.AddMinutes(-15), .SourceApp = "VISTA.PointOfSale", .Username = "cashier", .ActionType = ActivityActionTypes.POS_CHECKOUT, .EntityType = "Pos_SalesTransactions", .EntityId = "412", .Summary = "POS checkout OR-2026-00412 (Bulk / Wholesale).", .IsSuccess = True},
            New ActivityLogRecord() With {.OccurredAtUtc = nowUtc.AddMinutes(-28), .SourceApp = "VISTA.Procurement", .Username = "p_clerk", .ActionType = ActivityActionTypes.PO_SUBMITTED, .EntityType = "Pur_PurchaseOrders", .EntityId = "88", .Summary = "Submitted PO-2026-0088 to AgriChem Supplies.", .IsSuccess = True},
            New ActivityLogRecord() With {.OccurredAtUtc = nowUtc.AddMinutes(-45), .SourceApp = "VISTA.PointOfSale", .Username = "unknown_user", .ActionType = ActivityActionTypes.LOGIN_FAILED, .Summary = "Sign-in failed: unknown username.", .IsSuccess = False}
        })
    End Sub

    Private Sub BindRows(rows As IReadOnlyList(Of ActivityLogRecord))
        dgvLogs.Rows.Clear()
        If rows Is Nothing Then Return

        For Each r As ActivityLogRecord In rows
            Dim timeText As String = ManilaBusinessClock.ToManila(r.OccurredAtUtc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            Dim targetText As String = FormatTargetDisplay(r.EntityType, r.EntityId)
            Dim statusText As String = If(r.IsSuccess, "OK", "Denied")

            Dim idx As Integer = dgvLogs.Rows.Add(timeText, r.SourceApp, r.Username, r.ActionType, targetText, r.Summary, statusText)
            dgvLogs.Rows(idx).Cells("colStatus").ApplyStatusCellStyle(If(r.IsSuccess, VistaStatusTone.Success, VistaStatusTone.Danger))
        Next
    End Sub

    Private Shared Function FormatTargetDisplay(entityType As String, entityId As String) As String
        If String.IsNullOrWhiteSpace(entityType) Then Return "—"
        Dim label As String
        Select Case entityType.Trim()
            Case "Sys_UserAccounts", "UserAccount"
                label = "User Account"
            Case "Sys_RolePermissions"
                label = "Role Permissions"
            Case "Pos_VatConfiguration"
                label = "Tax Config"
            Case "Pos_SalesTransactions", "SalesTransaction"
                label = "POS Sale"
            Case "Pos_SalesReturns"
                label = "POS Return"
            Case "Pur_PurchaseOrders", "PurchaseOrder"
                label = "Purchase Order"
            Case "Pur_GoodsReceipts", "GoodsReceipt"
                label = "Goods Receipt"
            Case "Pur_RestockRequests", "RestockRequest"
                label = "Restock Request"
            Case "Pur_VendorReturns"
                label = "Supplier Return"
            Case "Inv_ShrinkageRecords", "ShrinkageRecord"
                label = "Shrinkage"
            Case "Inv_StockAuditRecords"
                label = "Stock Audit"
            Case "JournalEntry"
                label = "Journal Entry"
            Case "ExpenseRecord"
                label = "Expense"
            Case "FinancialPeriod"
                label = "Financial Period"
            Case "VatReturn"
                label = "BIR Tax Return"
            Case "DatabaseBackup"
                label = "DB Backup"
            Case Else
                label = entityType.Trim()
        End Select
        If String.IsNullOrWhiteSpace(entityId) Then Return label
        Return $"{label} #{entityId.Trim()}"
    End Function

    Private Async Sub btnApply_Click(sender As Object, e As EventArgs) Handles btnApply.Click
        Await ReloadAsync(CancellationToken.None)
    End Sub

    Private Async Sub cboSourceApp_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboSourceApp.SelectedIndexChanged
        If _isInitializing OrElse Not IsHandleCreated Then Return
        Await ReloadAsync(CancellationToken.None)
    End Sub

    Private Async Sub cboActionType_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboActionType.SelectedIndexChanged
        If _isInitializing OrElse Not IsHandleCreated Then Return
        Await ReloadAsync(CancellationToken.None)
    End Sub

    Private Async Sub txtUsername_KeyDown(sender As Object, e As KeyEventArgs) Handles txtUsername.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            Await ReloadAsync(CancellationToken.None)
        End If
    End Sub
End Class
