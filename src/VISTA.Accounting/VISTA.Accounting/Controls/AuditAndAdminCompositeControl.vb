Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class AuditAndAdminCompositeControl
    Implements IAccountingModuleControl

    Private ReadOnly _auditService As ReceiptChainAuditService
    Private ReadOnly _vatService As VatReportingService
    Private ReadOnly _userService As UserAdministrationService
    Private ReadOnly _activityLogQueryService As ActivityLogQueryService
    Private ReadOnly _databaseBackupService As DatabaseBackupService
    Private _segButtons As Dictionary(Of String, Button)
    Private _activeSubTab As String = "Tamper Audit"
    Private _activeControl As UserControl

    Public Sub New(
        auditService As ReceiptChainAuditService,
        vatService As VatReportingService,
        userService As UserAdministrationService,
        Optional activityLogQueryService As ActivityLogQueryService = Nothing,
        Optional databaseBackupService As DatabaseBackupService = Nothing)

        InitializeComponent()
        _auditService = auditService
        _vatService = vatService
        _userService = userService
        _activityLogQueryService = activityLogQueryService
        _databaseBackupService = databaseBackupService
        BackColor = UiThemePalette.Bg

        Dim items As New List(Of (Key As String, ButtonName As String))() From {
            ("Tamper Audit", "btnSegTamperAudit"),
            ("Activity Logs", "btnSegActivityLogs")
        }
        If SessionContext.CurrentRole = UserRole.SuperAdmin Then
            items.Add(("Users & Permissions", "btnSegUsersPermissions"))
            items.Add(("Database Backup", "btnSegDatabaseBackup"))
        End If

        _segButtons = AccountingShellHelper.BuildSegmentedBar(flpSegmented, items, AddressOf SelectSubTabAsync)
        SwitchSubControl("Tamper Audit")
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
        Dim modCtrl = TryCast(_activeControl, IAccountingModuleControl)
        modCtrl?.ApplyRoleAccess()
    End Sub

    Public Async Function ReloadAsync(ct As CancellationToken) As Task Implements IAccountingModuleControl.ReloadAsync
        Dim modCtrl = TryCast(_activeControl, IAccountingModuleControl)
        If modCtrl IsNot Nothing Then
            Await modCtrl.ReloadAsync(ct)
        End If
    End Function

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
        Dim modCtrl = TryCast(_activeControl, IAccountingModuleControl)
        modCtrl?.CancelPendingRefresh()
    End Sub

    Public Async Function SelectSubTabAsync(subTabKey As String) As Task
        Dim normalized As String = "Tamper Audit"
        If String.Equals(subTabKey, "Activity Logs", StringComparison.OrdinalIgnoreCase) Then
            normalized = "Activity Logs"
        ElseIf String.Equals(subTabKey, "Users & Permissions", StringComparison.OrdinalIgnoreCase) AndAlso SessionContext.CurrentRole = UserRole.SuperAdmin Then
            normalized = "Users & Permissions"
        ElseIf String.Equals(subTabKey, "Database Backup", StringComparison.OrdinalIgnoreCase) AndAlso SessionContext.CurrentRole = UserRole.SuperAdmin Then
            normalized = "Database Backup"
        End If
        SwitchSubControl(normalized)
        ApplyRoleAccess()
        Await ReloadAsync(CancellationToken.None)
    End Function

    Private Sub SwitchSubControl(subTabKey As String)
        _activeSubTab = subTabKey
        AccountingShellHelper.HighlightSegmentedButtons(_segButtons, subTabKey)

        Dim nextCtrl As UserControl
        If String.Equals(subTabKey, "Activity Logs", StringComparison.Ordinal) Then
            nextCtrl = New ActivityLogsControl(_activityLogQueryService)
        ElseIf String.Equals(subTabKey, "Users & Permissions", StringComparison.Ordinal) Then
            nextCtrl = New UserPermissionManagementControl(_userService)
        ElseIf String.Equals(subTabKey, "Database Backup", StringComparison.Ordinal) Then
            nextCtrl = New DatabaseBackupControl(_databaseBackupService)
        Else
            nextCtrl = New TamperAuditControl(_auditService, _vatService)
        End If
        _activeControl = nextCtrl
        AccountingShellHelper.HostUserControl(pnlHost, nextCtrl)
    End Sub
End Class
