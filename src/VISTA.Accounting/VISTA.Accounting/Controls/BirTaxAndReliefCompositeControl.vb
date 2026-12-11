Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Services
Imports VISTA.Shared.UI

Public Class BirTaxAndReliefCompositeControl
    Implements IAccountingModuleControl

    Private ReadOnly _vatService As VatReportingService
    Private _segButtons As Dictionary(Of String, Button)
    Private _activeSubTab As String = "BIR VAT Returns"
    Private _activeControl As UserControl

    Public Sub New(vatService As VatReportingService)
        InitializeComponent()
        _vatService = vatService
        BackColor = UiThemePalette.Bg

        _segButtons = AccountingShellHelper.BuildSegmentedBar(
            flpSegmented,
            {
                ("BIR VAT Returns", "btnSegVatReturns"),
                ("VAT RELIEF", "btnSegVatRelief")
            },
            AddressOf SelectSubTabAsync)

        SwitchSubControl("BIR VAT Returns")
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
        Dim modCtrl = TryCast(_activeControl, IAccountingModuleControl)
        modCtrl?.ApplyRoleAccess()
    End Sub

    Public Async Function ReloadAsync(ct As CancellationToken) As Task Implements IAccountingModuleControl.ReloadAsync
        Dim modCtrl = TryCast(_activeControl, IAccountingModuleControl)
        If modCtrl IsNot Nothing AndAlso _vatService IsNot Nothing Then
            Await modCtrl.ReloadAsync(ct)
        End If
    End Function

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
        Dim modCtrl = TryCast(_activeControl, IAccountingModuleControl)
        modCtrl?.CancelPendingRefresh()
    End Sub

    Public Async Function SelectSubTabAsync(subTabKey As String) As Task
        Dim normalized As String = If(String.Equals(subTabKey, "VAT RELIEF", StringComparison.OrdinalIgnoreCase), "VAT RELIEF", "BIR VAT Returns")
        SwitchSubControl(normalized)
        ApplyRoleAccess()
        Await ReloadAsync(CancellationToken.None)
    End Function

    Private Sub SwitchSubControl(subTabKey As String)
        _activeSubTab = subTabKey
        AccountingShellHelper.HighlightSegmentedButtons(_segButtons, subTabKey)

        Dim nextCtrl As UserControl = If(
            String.Equals(subTabKey, "VAT RELIEF", StringComparison.Ordinal),
            CType(New VatReliefControl(_vatService), UserControl),
            New VatReturnControl(_vatService))
        _activeControl = nextCtrl
        AccountingShellHelper.HostUserControl(pnlHost, nextCtrl)
    End Sub
End Class
