Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Services
Imports VISTA.Shared.UI

Public Class OwnerOverviewCompositeControl
    Implements IAccountingModuleControl

    Private ReadOnly _dashboardService As FinancialDashboardService
    Private ReadOnly _isOnlineProvider As Func(Of Boolean)
    Private _segButtons As Dictionary(Of String, Button)
    Private _activeSubTab As String = "Owner Dashboard"
    Private _activeControl As UserControl

    Public Sub New(
        dashboardService As FinancialDashboardService,
        Optional isOnlineProvider As Func(Of Boolean) = Nothing)

        InitializeComponent()
        _dashboardService = dashboardService
        _isOnlineProvider = isOnlineProvider
        BackColor = UiThemePalette.Bg

        _segButtons = AccountingShellHelper.BuildSegmentedBar(
            flpSegmented,
            {
                ("Owner Dashboard", "btnSegOwnerDashboard"),
                ("6-Month Trend", "btnSegFinancialOverview")
            },
            AddressOf SelectSubTabAsync)

        SwitchSubControl("Owner Dashboard")
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
        Dim modCtrl = TryCast(_activeControl, IAccountingModuleControl)
        modCtrl?.ApplyRoleAccess()
    End Sub

    Public Async Function ReloadAsync(ct As CancellationToken) As Task Implements IAccountingModuleControl.ReloadAsync
        Dim modCtrl = TryCast(_activeControl, IAccountingModuleControl)
        If modCtrl IsNot Nothing AndAlso _dashboardService IsNot Nothing Then
            Await modCtrl.ReloadAsync(ct)
        End If
    End Function

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
        Dim modCtrl = TryCast(_activeControl, IAccountingModuleControl)
        modCtrl?.CancelPendingRefresh()
    End Sub

    Public Async Function SelectSubTabAsync(subTabKey As String) As Task
        Dim normalized As String = If(String.Equals(subTabKey, "6-Month Trend", StringComparison.OrdinalIgnoreCase), "6-Month Trend", "Owner Dashboard")
        SwitchSubControl(normalized)
        ApplyRoleAccess()
        Await ReloadAsync(CancellationToken.None)
    End Function

    Private Sub SwitchSubControl(subTabKey As String)
        _activeSubTab = subTabKey
        AccountingShellHelper.HighlightSegmentedButtons(_segButtons, subTabKey)

        Dim nextCtrl As UserControl = If(
            String.Equals(subTabKey, "6-Month Trend", StringComparison.Ordinal),
            CType(New FinancialOverviewControl(_dashboardService, _isOnlineProvider), UserControl),
            New OwnerDashboardControl(_dashboardService))
        _activeControl = nextCtrl
        AccountingShellHelper.HostUserControl(pnlHost, nextCtrl)
    End Sub
End Class
