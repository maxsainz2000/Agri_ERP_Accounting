Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class ChartOfAccountsDialog
    Private ReadOnly _glService As GeneralLedgerService
    Private _accounts As IReadOnlyList(Of ChartOfAccount) = Array.Empty(Of ChartOfAccount)()
    Private _isEdit As Boolean
    Private _initialLoadTask As Task = Task.CompletedTask

    Friend ReadOnly Property InitialLoadTask As Task
        Get
            Return _initialLoadTask
        End Get
    End Property

    Public Sub New(glService As GeneralLedgerService, Optional initialAccounts As IReadOnlyList(Of ChartOfAccount) = Nothing)
        InitializeComponent()
        _glService = glService
        ApplyTheme()
        ConfigureGrid()
        cboType.DataSource = [Enum].GetValues(GetType(GlAccountType))
        cboNormal.DataSource = [Enum].GetValues(GetType(GlNormalBalance))
        cboCf.DataSource = [Enum].GetValues(GetType(GlCashFlowCategory))

        Dim canManage As Boolean = SessionContext.HasPermission(PermissionCodes.ACC_COA_MANAGE) AndAlso SessionContext.CurrentRole <> UserRole.Owner
        pnlEditorCard.Visible = canManage

        If initialAccounts IsNot Nothing Then
            _accounts = initialAccounts
            BindGrid()
        End If

        AddHandler Shown, Async Sub(s, e)
                                If _glService IsNot Nothing Then
                                    _initialLoadTask = ReloadAsync()
                                    Await _initialLoadTask
                                End If
                            End Sub
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlGridCard.CardPaddingLogical = 1
        pnlEditorCard.CardPaddingLogical = 10
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StyleSecondaryButton(btnNewAccount, UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnSaveAccount, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleDangerButton(btnDeactivate, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnClose, UiDensityProfile.ErpOperational)
        dgvAccounts.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvAccounts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    End Sub

    Private Sub ConfigureGrid()
        dgvAccounts.Columns.Clear()
        Dim colCode = dgvAccounts.AddNotSortableColumn("colCode", "Code", 76, VistaColumnKind.CriticalData)
        colCode.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCode.Width = VistaDpiHelper.ScalePx(76, Me)

        Dim colName = dgvAccounts.AddNotSortableColumn("colName", "Account Name", 220, VistaColumnKind.EllipsizableText)
        colName.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colName.MinimumWidth = VistaDpiHelper.ScalePx(180, Me)

        Dim colType = dgvAccounts.AddNotSortableColumn("colType", "Type", 92, VistaColumnKind.CriticalData)
        colType.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colType.Width = VistaDpiHelper.ScalePx(92, Me)

        Dim colNorm = dgvAccounts.AddNotSortableColumn("colNorm", "Normal", 82, VistaColumnKind.CriticalData)
        colNorm.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colNorm.Width = VistaDpiHelper.ScalePx(82, Me)

        Dim colCf = dgvAccounts.AddNotSortableColumn("colCf", "Cash Flow", 130, VistaColumnKind.CriticalData)
        colCf.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCf.Width = VistaDpiHelper.ScalePx(130, Me)

        Dim colSys = dgvAccounts.AddNotSortableColumn("colSys", "System", 74, VistaColumnKind.CriticalData)
        colSys.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colSys.Width = VistaDpiHelper.ScalePx(74, Me)

        Dim colActive = dgvAccounts.AddNotSortableColumn("colActive", "Status", 82, VistaColumnKind.CriticalData)
        colActive.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colActive.Width = VistaDpiHelper.ScalePx(82, Me)
    End Sub

    Private Async Function ReloadAsync() As Task
        Try
            _accounts = Await _glService.GetChartOfAccountsAsync(False)
            BindGrid()
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Chart of Accounts")
        End Try
    End Function

    Private Sub BindGrid()
        Dim q As String = If(txtSearch.Text, String.Empty).Trim()
        Dim filtered = _accounts.Where(
            Function(a) String.IsNullOrEmpty(q) OrElse
                        a.AccountCode.Contains(q, StringComparison.OrdinalIgnoreCase) OrElse
                        a.AccountName.Contains(q, StringComparison.OrdinalIgnoreCase)).ToArray()

        dgvAccounts.Rows.Clear()
        For Each a As ChartOfAccount In filtered
            Dim idx As Integer = dgvAccounts.Rows.Add(
                a.AccountCode,
                a.AccountName,
                a.AccountType.ToString(),
                a.NormalBalance.ToString(),
                a.CashFlowCategory.ToString(),
                If(a.IsSystem, "System", "Custom"),
                If(a.IsActive, "Active", "Inactive"))
            dgvAccounts.Rows(idx).Tag = a
            dgvAccounts.Rows(idx).Cells("colActive").ApplyStatusCellStyle(If(a.IsActive, VistaStatusTone.Success, VistaStatusTone.Warning))
        Next
    End Sub

    Private Sub txtSearch_TextChanged(sender As Object, e As EventArgs) Handles txtSearch.TextChanged
        BindGrid()
    End Sub

    Private Sub dgvAccounts_SelectionChanged(sender As Object, e As EventArgs) Handles dgvAccounts.SelectionChanged
        If dgvAccounts.SelectedRows.Count = 0 Then Return
        Dim acc = TryCast(dgvAccounts.SelectedRows(0).Tag, ChartOfAccount)
        If acc Is Nothing Then Return
        _isEdit = True
        txtCode.Text = acc.AccountCode
        txtCode.Enabled = False
        txtName.Text = acc.AccountName
        cboType.SelectedItem = acc.AccountType
        cboNormal.SelectedItem = acc.NormalBalance
        cboCf.SelectedItem = acc.CashFlowCategory
        chkManual.Checked = acc.AllowManualEntry
        Dim editableMeta As Boolean = Not acc.IsSystem
        cboType.Enabled = editableMeta
        cboNormal.Enabled = editableMeta
        cboCf.Enabled = editableMeta
        chkManual.Enabled = editableMeta
        btnDeactivate.Enabled = editableMeta AndAlso acc.IsActive
    End Sub

    Private Sub btnNewAccount_Click(sender As Object, e As EventArgs) Handles btnNewAccount.Click
        _isEdit = False
        txtCode.Enabled = True
        txtCode.Clear()
        txtName.Clear()
        cboType.Enabled = True
        cboNormal.Enabled = True
        cboCf.Enabled = True
        chkManual.Enabled = True
        chkManual.Checked = True
        btnDeactivate.Enabled = False
        lblError.Visible = False
    End Sub

    Private Async Sub btnSaveAccount_Click(sender As Object, e As EventArgs) Handles btnSaveAccount.Click
        lblError.Visible = False
        If _glService Is Nothing Then Return
        Try
            Dim req As New SaveChartOfAccountRequest() With {
                .AccountCode = txtCode.Text.Trim(),
                .AccountName = txtName.Text.Trim(),
                .AccountType = DirectCast(cboType.SelectedItem, GlAccountType),
                .NormalBalance = DirectCast(cboNormal.SelectedItem, GlNormalBalance),
                .CashFlowCategory = DirectCast(cboCf.SelectedItem, GlCashFlowCategory),
                .AllowManualEntry = chkManual.Checked,
                .IsActive = True,
                .IsEdit = _isEdit
            }
            Await _glService.SaveChartOfAccountAsync(req)
            Await ReloadAsync()
            btnNewAccount.PerformClick()
        Catch ex As Exception
            lblError.Text = ex.Message
            lblError.Visible = True
        End Try
    End Sub

    Private Async Sub btnDeactivate_Click(sender As Object, e As EventArgs) Handles btnDeactivate.Click
        lblError.Visible = False
        If _glService Is Nothing OrElse String.IsNullOrWhiteSpace(txtCode.Text) Then Return
        Try
            Await _glService.DeactivateChartOfAccountAsync(txtCode.Text.Trim())
            Await ReloadAsync()
        Catch ex As Exception
            lblError.Text = ex.Message
            lblError.Visible = True
        End Try
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        Close()
    End Sub
End Class
