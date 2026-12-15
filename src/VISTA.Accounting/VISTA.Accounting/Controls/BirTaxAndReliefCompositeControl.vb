Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Services
Imports VISTA.Shared.UI

Public Class BirTaxAndReliefCompositeControl
    Implements IAccountingModuleControl

    Public Event DataMutated As EventHandler

    Private ReadOnly _vatService As VatReportingService
    Private ReadOnly _vatSettingsService As AccountingVatSettingsService
    Private _segButtons As Dictionary(Of String, Button)
    Private _activeSubTab As String = "BIR VAT Returns"
    Private _activeControl As UserControl

    Public Sub New(
        vatService As VatReportingService,
        Optional vatSettingsService As AccountingVatSettingsService = Nothing)

        InitializeComponent()
        _vatService = vatService
        _vatSettingsService = vatSettingsService
        BackColor = UiThemePalette.Bg

        _segButtons = AccountingShellHelper.BuildSegmentedBar(
            flpSegmented,
            {
                ("BIR VAT Returns", "btnSegVatReturns"),
                ("VAT RELIEF", "btnSegVatRelief"),
                ("Tax Settings", "btnSegTaxSettings")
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
        If modCtrl IsNot Nothing Then
            Await modCtrl.ReloadAsync(ct)
        End If
    End Function

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
        Dim modCtrl = TryCast(_activeControl, IAccountingModuleControl)
        modCtrl?.CancelPendingRefresh()
    End Sub

    Public Async Function SelectSubTabAsync(subTabKey As String) As Task
        Dim normalized As String = "BIR VAT Returns"
        If String.Equals(subTabKey, "VAT RELIEF", StringComparison.OrdinalIgnoreCase) Then
            normalized = "VAT RELIEF"
        ElseIf String.Equals(subTabKey, "Tax Settings", StringComparison.OrdinalIgnoreCase) Then
            normalized = "Tax Settings"
        End If
        SwitchSubControl(normalized)
        ApplyRoleAccess()
        Await ReloadAsync(CancellationToken.None)
    End Function

    Private Sub SwitchSubControl(subTabKey As String)
        _activeSubTab = subTabKey
        AccountingShellHelper.HighlightSegmentedButtons(_segButtons, subTabKey)

        Dim nextCtrl As UserControl
        If String.Equals(subTabKey, "VAT RELIEF", StringComparison.Ordinal) Then
            nextCtrl = New VatReliefControl(_vatService)
        ElseIf String.Equals(subTabKey, "Tax Settings", StringComparison.Ordinal) Then
            Dim settingsCtrl As New TaxSettingsControl(_vatSettingsService)
            AddHandler settingsCtrl.DataMutated, Sub(s, e) RaiseEvent DataMutated(Me, EventArgs.Empty)
            nextCtrl = settingsCtrl
        Else
            Dim vatCtrl As New VatReturnControl(_vatService)
            AddHandler vatCtrl.DataMutated, Sub(s, e) RaiseEvent DataMutated(Me, EventArgs.Empty)
            nextCtrl = vatCtrl
        End If
        _activeControl = nextCtrl
        AccountingShellHelper.HostUserControl(pnlHost, nextCtrl)
    End Sub
End Class
