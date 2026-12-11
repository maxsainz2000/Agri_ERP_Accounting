Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.UI

Public Class UserPermissionManagementControl
    Implements IAccountingModuleControl

    Private ReadOnly _userAdmin As UserAdministrationService
    Private _loadCts As CancellationTokenSource
    Private _isBindingRole As Boolean

    Public Sub New(userAdmin As UserAdministrationService)
        InitializeComponent()
        _userAdmin = userAdmin
        PopulateRoleSelector()
        ApplyTheme()
        ConfigureGrids()
    End Sub

    Private Sub PopulateRoleSelector()
        _isBindingRole = True
        cmbRole.Items.Clear()
        For Each r As UserRole In {UserRole.ProcurementClerk, UserRole.InventoryClerk, UserRole.Cashier, UserRole.Accountant, UserRole.Manager}
            cmbRole.Items.Add(r)
        Next
        cmbRole.SelectedItem = UserRole.Accountant
        _isBindingRole = False
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        lblTitle.Font = UiThemePalette.TitleFont
        lblTitle.ForeColor = UiThemePalette.Text
        tabUsers.BackColor = UiThemePalette.Surface
        tabPermissions.BackColor = UiThemePalette.Surface
        lblRole.Font = UiThemePalette.BodyFont
        lblRole.ForeColor = UiThemePalette.Muted

        VistaControlStyling.StylePrimaryButton(btnNewUser, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnEditUser, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnUnlock, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnResetPassword, UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnSavePermissions, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrids()
        dgvUsers.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvUsers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvUsers.Columns.Clear()

        Dim colUser = dgvUsers.AddNotSortableColumn("colUsername", "Username", 120, VistaColumnKind.CriticalData)
        colUser.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colUser.MinimumWidth = VistaDpiHelper.ScalePx(110, Me)

        Dim colRole = dgvUsers.AddNotSortableColumn("colRole", "Role", 136, VistaColumnKind.CriticalData)
        colRole.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colRole.Width = VistaDpiHelper.ScalePx(136, Me)

        Dim colActive = dgvUsers.AddNotSortableColumn("colActive", "Active", 82, VistaColumnKind.CriticalData)
        colActive.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colActive.Width = VistaDpiHelper.ScalePx(82, Me)

        Dim colFailed = dgvUsers.AddNotSortableColumn("colFailed", "Failed Logins", 120, VistaColumnKind.CriticalData)
        colFailed.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colFailed.Width = VistaDpiHelper.ScalePx(120, Me)
        colFailed.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colFailed.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colLocked = dgvUsers.AddNotSortableColumn("colLocked", "Locked Until (PHT)", 170, VistaColumnKind.CriticalData)
        colLocked.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colLocked.Width = VistaDpiHelper.ScalePx(170, Me)

        Dim colPwdChanged = dgvUsers.AddNotSortableColumn("colPwdChanged", "Password Changed (PHT)", 200, VistaColumnKind.CriticalData)
        colPwdChanged.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colPwdChanged.Width = VistaDpiHelper.ScalePx(200, Me)

        dgvPermissions.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvPermissions.ReadOnly = False
        dgvPermissions.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvPermissions.Columns.Clear()

        Dim colCode = dgvPermissions.AddNotSortableColumn("colCode", "Permission Code", 220, VistaColumnKind.CriticalData)
        colCode.ReadOnly = True
        colCode.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCode.Width = VistaDpiHelper.ScalePx(220, Me)

        Dim colModule = dgvPermissions.AddNotSortableColumn("colModule", "Module", 132, VistaColumnKind.CriticalData)
        colModule.ReadOnly = True
        colModule.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colModule.Width = VistaDpiHelper.ScalePx(132, Me)

        Dim colDesc = dgvPermissions.AddNotSortableColumn("colDesc", "Description", 100, VistaColumnKind.EllipsizableText)
        colDesc.ReadOnly = True
        colDesc.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colDesc.MinimumWidth = VistaDpiHelper.ScalePx(240, Me)

        Dim colGranted As New DataGridViewCheckBoxColumn() With {
            .Name = "colGranted",
            .HeaderText = "Granted",
            .Width = VistaDpiHelper.ScalePx(96, Me),
            .ReadOnly = False,
            .AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        }
        dgvPermissions.AddNotSortableColumn(colGranted, VistaColumnKind.CriticalData)
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
    End Sub

    Public Async Function ReloadAsync(ct As CancellationToken) As Task Implements IAccountingModuleControl.ReloadAsync
        If _userAdmin Is Nothing Then Return
        CancelPendingRefresh()
        _loadCts = CancellationTokenSource.CreateLinkedTokenSource(ct)
        Dim token As CancellationToken = _loadCts.Token

        Try
            Dim users = Await _userAdmin.GetUsersAsync(token)
            Dim selectedRole As UserRole = If(cmbRole.SelectedItem IsNot Nothing, DirectCast(cmbRole.SelectedItem, UserRole), UserRole.Accountant)
            Dim matrix = Await _userAdmin.GetRolePermissionsMatrixAsync(selectedRole, token)
            If IsDisposed OrElse token.IsCancellationRequested Then Return

            BindUsers(users)
            BindPermissions(matrix)
        Catch ex As OperationCanceledException
        Catch ex As ObjectDisposedException
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(Me, ex.Message, "Users & Permissions")
        End Try
    End Function

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
        If _loadCts IsNot Nothing Then
            _loadCts.Cancel()
            _loadCts.Dispose()
            _loadCts = Nothing
        End If
    End Sub

    Private Sub BindUsers(users As IReadOnlyList(Of UserAccountSummaryDto))
        dgvUsers.Rows.Clear()
        For Each u As UserAccountSummaryDto In users
            Dim lockedText As String = If(
                u.LockedUntil.HasValue,
                AccountingDateNormalization.ToManilaDateTime(u.LockedUntil.Value).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                "-")
            Dim changedText As String = If(
                u.LastPasswordChangeAt.HasValue,
                AccountingDateNormalization.ToManilaDateTime(u.LastPasswordChangeAt.Value).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                "Pending Rotation")
            Dim rowIdx As Integer = dgvUsers.Rows.Add(
                u.Username,
                u.Role.ToString(),
                If(u.IsActive, "Yes", "No"),
                u.FailedLoginAttempts,
                lockedText,
                changedText)
            dgvUsers.Rows(rowIdx).Tag = u
            dgvUsers.Rows(rowIdx).Cells("colActive").ApplyStatusCellStyle(If(u.IsActive, VistaStatusTone.Success, VistaStatusTone.Danger))
        Next
    End Sub

    Private Sub BindPermissions(matrix As IReadOnlyList(Of RolePermissionMatrixRowDto))
        dgvPermissions.Rows.Clear()
        For Each row As RolePermissionMatrixRowDto In matrix
            Dim rowIdx As Integer = dgvPermissions.Rows.Add(
                row.PermissionCode,
                row.ModuleName,
                If(String.IsNullOrWhiteSpace(row.Description), row.DisplayName, row.Description),
                row.IsAllowed)
            dgvPermissions.Rows(rowIdx).Tag = row
        Next
    End Sub

    Private Async Sub btnNewUser_Click(sender As Object, e As EventArgs) Handles btnNewUser.Click
        Using dlg As New UserAccountEditorDialog(_userAdmin)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                Await ReloadAsync(CancellationToken.None)
            End If
        End Using
    End Sub

    Private Async Sub btnEditUser_Click(sender As Object, e As EventArgs) Handles btnEditUser.Click
        If dgvUsers.SelectedRows.Count = 0 Then Return
        Dim selected As UserAccountSummaryDto = TryCast(dgvUsers.SelectedRows(0).Tag, UserAccountSummaryDto)
        If selected Is Nothing Then Return
        Using dlg As New UserAccountEditorDialog(_userAdmin, selected)
            Dim res = dlg.ShowDialog(FindForm())
            If res = DialogResult.OK OrElse res = DialogResult.Retry Then
                Await ReloadAsync(CancellationToken.None)
            End If
        End Using
    End Sub

    Private Async Sub btnUnlock_Click(sender As Object, e As EventArgs) Handles btnUnlock.Click
        If _userAdmin Is Nothing OrElse dgvUsers.SelectedRows.Count = 0 Then Return
        Dim selected As UserAccountSummaryDto = TryCast(dgvUsers.SelectedRows(0).Tag, UserAccountSummaryDto)
        If selected Is Nothing Then Return

        Dim shouldReload As Boolean = False
        Try
            Await _userAdmin.UnlockUserAsync(selected.Id, selected.RowVersion)
            shouldReload = True
        Catch ex As ConcurrencyConflictException
            shouldReload = AccountingShellHelper.ShowConcurrencyConflict(FindForm(), ex.Message)
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "Unlock User")
        End Try
        If shouldReload Then
            Await ReloadAsync(CancellationToken.None)
        End If
    End Sub

    Private Async Sub btnResetPassword_Click(sender As Object, e As EventArgs) Handles btnResetPassword.Click
        If dgvUsers.SelectedRows.Count = 0 Then Return
        Dim selected As UserAccountSummaryDto = TryCast(dgvUsers.SelectedRows(0).Tag, UserAccountSummaryDto)
        If selected Is Nothing Then Return
        Using dlg As New UserAccountEditorDialog(_userAdmin, selected)
            Dim res = dlg.ShowDialog(FindForm())
            If res = DialogResult.OK OrElse res = DialogResult.Retry Then
                Await ReloadAsync(CancellationToken.None)
            End If
        End Using
    End Sub

    Private Async Sub cmbRole_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbRole.SelectedIndexChanged
        If _isBindingRole OrElse Not IsHandleCreated OrElse _userAdmin Is Nothing Then Return
        Await ReloadAsync(CancellationToken.None)
    End Sub

    Private Async Sub btnSavePermissions_Click(sender As Object, e As EventArgs) Handles btnSavePermissions.Click
        If _userAdmin Is Nothing OrElse cmbRole.SelectedItem Is Nothing Then Return
        dgvPermissions.EndEdit()
        Dim selectedRole As UserRole = DirectCast(cmbRole.SelectedItem, UserRole)
        Dim grants As New Dictionary(Of Integer, Boolean)()
        For Each row As DataGridViewRow In dgvPermissions.Rows
            Dim dto As RolePermissionMatrixRowDto = TryCast(row.Tag, RolePermissionMatrixRowDto)
            If dto IsNot Nothing Then
                grants(dto.PermissionId) = Convert.ToBoolean(row.Cells("colGranted").Value)
            End If
        Next

        btnSavePermissions.Enabled = False
        Try
            Await _userAdmin.SaveRolePermissionsAsync(selectedRole, grants)
            MessageBox.Show(FindForm(), $"Saved permissions for {selectedRole}.", "Role Permissions", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Await ReloadAsync(CancellationToken.None)
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "Save Permissions")
        Finally
            btnSavePermissions.Enabled = True
        End Try
    End Sub
End Class
