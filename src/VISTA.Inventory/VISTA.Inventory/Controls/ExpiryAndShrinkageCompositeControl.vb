Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Windows.Forms
Imports VISTA.Shared.Enums
Imports VISTA.Shared.UI

Public Class ExpiryAndShrinkageCompositeControl
    Public Event DataMutated As EventHandler

    Private ReadOnly _services As InventoryServices
    Private ReadOnly _role As UserRole
    Private ReadOnly _isPreview As Boolean

    Private _segButtons As Dictionary(Of String, Button)
    Private _activeSubTab As String = "Expiry Monitor"
    Private _activeControl As UserControl

    Public Sub New(services As InventoryServices, role As UserRole, Optional isPreview As Boolean = False)
        InitializeComponent()
        _services = services
        _role = role
        _isPreview = isPreview

        BackColor = UiThemePalette.Bg
        pnlBodyHost.BackColor = UiThemePalette.Bg

        _segButtons = InventoryShellHelper.BuildSegmentedBar(
            flpSegmented,
            {
                ("Expiry Monitor", "btnSegExpiry"),
                ("Stock Out / Shrinkage", "btnSegShrinkage")
            },
            AddressOf SelectSubTabAsync)

        BuildSubTabControl("Expiry Monitor")
    End Sub

    Public ReadOnly Property IsExpiryMonitorActive As Boolean
        Get
            Return TypeOf _activeControl Is ExpiryMonitorControl
        End Get
    End Property

    Public Sub CancelPendingRefresh()
        Dim exp As ExpiryMonitorControl = TryCast(_activeControl, ExpiryMonitorControl)
        If exp IsNot Nothing Then exp.CancelPendingRefresh()
    End Sub

    Public Async Function SelectSubTabAsync(subTabKey As String) As Task
        Dim resolved As String = ResolveSubTabKey(subTabKey)
        If Not String.Equals(_activeSubTab, resolved, StringComparison.Ordinal) OrElse _activeControl Is Nothing Then
            BuildSubTabControl(resolved)
        End If
        If Not _isPreview AndAlso _services IsNot Nothing Then
            Await RefreshActiveSubTabAsync()
        End If
    End Function

    Public Async Function RefreshDataAsync() As Task
        If _isPreview OrElse _services Is Nothing Then Return
        Await RefreshActiveSubTabAsync()
    End Function

    Public Sub LoadPreviewSampleData(role As UserRole)
        Dim exp As ExpiryMonitorControl = TryCast(_activeControl, ExpiryMonitorControl)
        If exp IsNot Nothing Then exp.LoadPreviewSampleData(role)
        Dim shr As ShrinkageControl = TryCast(_activeControl, ShrinkageControl)
        If shr IsNot Nothing Then shr.LoadPreviewSampleData(role)
    End Sub

    Private Shared Function ResolveSubTabKey(subTabKey As String) As String
        Dim normalized As String = If(subTabKey, String.Empty).Trim()
        If String.Equals(normalized, "Stock Out / Shrinkage", StringComparison.OrdinalIgnoreCase) OrElse
           String.Equals(normalized, "Shrinkage Log", StringComparison.OrdinalIgnoreCase) OrElse
           String.Equals(normalized, "Shrinkage", StringComparison.OrdinalIgnoreCase) Then
            Return "Stock Out / Shrinkage"
        End If
        Return "Expiry Monitor"
    End Function

    Private Sub BuildSubTabControl(subTabKey As String)
        _activeSubTab = subTabKey
        InventoryShellHelper.HighlightSegmentedButtons(_segButtons, subTabKey)

        Dim ctrl As UserControl
        If String.Equals(subTabKey, "Stock Out / Shrinkage", StringComparison.Ordinal) Then
            Dim shr As New ShrinkageControl(_services?.Shrinkage, _services?.Catalog, _services?.Auth, _role)
            AddHandler shr.DataMutated, Sub(s, e) RaiseEvent DataMutated(Me, EventArgs.Empty)
            If _isPreview Then shr.LoadPreviewSampleData(_role)
            ctrl = shr
        Else
            Dim exp As New ExpiryMonitorControl(_services?.Expiry, _services?.Auth, _role, _services?.Shrinkage)
            AddHandler exp.DataMutated, Sub(s, e) RaiseEvent DataMutated(Me, EventArgs.Empty)
            If _isPreview Then exp.LoadPreviewSampleData(_role)
            ctrl = exp
        End If

        _activeControl = ctrl
        InventoryShellHelper.HostUserControl(pnlBodyHost, ctrl)
    End Sub

    Private Async Function RefreshActiveSubTabAsync() As Task
        Dim exp As ExpiryMonitorControl = TryCast(_activeControl, ExpiryMonitorControl)
        If exp IsNot Nothing Then
            Await exp.RefreshDataAsync()
            Return
        End If
        Dim shr As ShrinkageControl = TryCast(_activeControl, ShrinkageControl)
        If shr IsNot Nothing Then
            Await shr.RefreshDataAsync()
        End If
    End Function
End Class
