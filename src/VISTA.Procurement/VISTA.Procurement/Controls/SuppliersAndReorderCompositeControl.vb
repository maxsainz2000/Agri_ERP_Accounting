Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Windows.Forms
Imports VISTA.Shared.Enums
Imports VISTA.Shared.UI

Public Class SuppliersAndReorderCompositeControl
    Public Event DataMutated As EventHandler

    Private ReadOnly _services As ProcurementServices
    Private ReadOnly _role As UserRole
    Private ReadOnly _isPreview As Boolean

    Private _segButtons As Dictionary(Of String, Button)
    Private _activeSubTab As String = "Supplier Directory"
    Private _activeControl As UserControl

    Public Sub New(services As ProcurementServices, role As UserRole, Optional isPreview As Boolean = False)
        InitializeComponent()
        _services = services
        _role = role
        _isPreview = isPreview

        BackColor = UiThemePalette.Bg
        pnlBodyHost.BackColor = UiThemePalette.Bg

        _segButtons = ProcurementShellHelper.BuildSegmentedBar(
            flpSegmented,
            {
                ("Supplier Directory", "btnSegVendors"),
                ("Supplier Catalog", "btnSegVendorCatalog"),
                ("Reorder Suggestions", "btnSegReorder")
            },
            AddressOf SelectSubTabAsync)

        BuildSubTabControl("Supplier Directory")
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
        Dim vd As VendorDirectoryControl = TryCast(_activeControl, VendorDirectoryControl)
        If vd IsNot Nothing Then vd.LoadPreviewSampleData(role)
        Dim vc As VendorCatalogControl = TryCast(_activeControl, VendorCatalogControl)
        If vc IsNot Nothing Then vc.LoadPreviewSampleData(role)
        Dim rs As ReorderSuggestionsControl = TryCast(_activeControl, ReorderSuggestionsControl)
        If rs IsNot Nothing Then rs.LoadPreviewSampleData(role)
    End Sub

    Private Shared Function ResolveSubTabKey(subTabKey As String) As String
        Dim normalized As String = If(subTabKey, String.Empty).Trim()
        If String.Equals(normalized, "Supplier Catalog", StringComparison.OrdinalIgnoreCase) OrElse
           String.Equals(normalized, "Vendor Catalog", StringComparison.OrdinalIgnoreCase) OrElse
           String.Equals(normalized, "Catalog", StringComparison.OrdinalIgnoreCase) Then
            Return "Supplier Catalog"
        End If
        If String.Equals(normalized, "Reorder Suggestions", StringComparison.OrdinalIgnoreCase) OrElse
           String.Equals(normalized, "Reorder", StringComparison.OrdinalIgnoreCase) Then
            Return "Reorder Suggestions"
        End If
        Return "Supplier Directory"
    End Function

    Private Sub BuildSubTabControl(subTabKey As String)
        _activeSubTab = subTabKey
        ProcurementShellHelper.HighlightSegmentedButtons(_segButtons, subTabKey)

        Dim ctrl As UserControl
        Select Case subTabKey
            Case "Supplier Catalog"
                Dim vc As New VendorCatalogControl(_services?.Vendors, _services?.VendorProducts)
                vc.ApplyRolePermissions(_role)
                If _isPreview Then vc.LoadPreviewSampleData(_role)
                ctrl = vc
            Case "Reorder Suggestions"
                Dim rs As New ReorderSuggestionsControl(_services?.Reorder, _services?.Vendors, _services?.VendorProducts)
                AddHandler rs.DataMutated, Sub(s, e) RaiseEvent DataMutated(Me, EventArgs.Empty)
                rs.ApplyRolePermissions(_role)
                If _isPreview Then rs.LoadPreviewSampleData(_role)
                ctrl = rs
            Case Else
                Dim vd As New VendorDirectoryControl(_services?.Vendors)
                vd.ApplyRolePermissions(_role)
                If _isPreview Then vd.LoadPreviewSampleData(_role)
                ctrl = vd
        End Select

        _activeControl = ctrl
        ProcurementShellHelper.HostUserControl(pnlBodyHost, ctrl)
    End Sub

    Private Async Function RefreshActiveSubTabAsync() As Task
        Dim vd As VendorDirectoryControl = TryCast(_activeControl, VendorDirectoryControl)
        If vd IsNot Nothing Then
            Await vd.RefreshDataAsync()
            Return
        End If
        Dim vc As VendorCatalogControl = TryCast(_activeControl, VendorCatalogControl)
        If vc IsNot Nothing Then
            Await vc.RefreshDataAsync()
            Return
        End If
        Dim rs As ReorderSuggestionsControl = TryCast(_activeControl, ReorderSuggestionsControl)
        If rs IsNot Nothing Then
            Await rs.RefreshDataAsync()
        End If
    End Function
End Class
