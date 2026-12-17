Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Friend Enum IdleLockOutcome
    ResumeSameUser = 0
    SwitchUser = 1
    CancelExit = 2
End Enum

Friend Enum ShellExitReason
    ExitApp = 0
    SignOut = 1
    SwitchUser = 2
End Enum

Friend Module ProcurementShellHelper
    Public ReadOnly CompositeNavItems As (Key As String, ButtonName As String)() = {
        ("Dashboard", "btnNavDashboard"),
        ("Purchase Orders", "btnNavPurchaseOrders"),
        ("Receiving", "btnNavGoodsReceiving"),
        ("Accounts Payable", "btnNavAccountsPayable"),
        ("Suppliers & Reorder", "btnNavSuppliersReorder")
    }

    Public ReadOnly OwnerCompositeNavItems As (Key As String, ButtonName As String)() = {
        ("Dashboard", "btnNavDashboard"),
        ("Purchase Orders", "btnNavPurchaseOrders"),
        ("Accounts Payable", "btnNavAccountsPayable"),
        ("Suppliers & Reorder", "btnNavSuppliersReorder")
    }

    Public Function NormalizeScreenKey(screenKey As String) As String
        If String.IsNullOrWhiteSpace(screenKey) Then Return "Dashboard"
        Dim trimmed As String = screenKey.Trim()
        If String.Equals(trimmed, "Goods Receiving", StringComparison.OrdinalIgnoreCase) Then Return "Receiving"
        If String.Equals(trimmed, "Vendors", StringComparison.OrdinalIgnoreCase) Then Return "Supplier Directory"
        If String.Equals(trimmed, "Vendor Catalog", StringComparison.OrdinalIgnoreCase) Then Return "Supplier Catalog"
        Return trimmed
    End Function

    Public Sub ConfigureContentHost(pnlContentHost As Panel)
        pnlContentHost.BackColor = UiThemePalette.Bg
        pnlContentHost.Padding = New Padding(VistaDpiHelper.ScalePx(16, pnlContentHost))
        pnlContentHost.AutoScroll = True
        pnlContentHost.Controls.Clear()
    End Sub

    Public Function FormatFreshnessStatus() As String
        Return $"Updated: {ManilaBusinessClock.ToManila(ManilaBusinessClock.UtcNow()):HH:mm:ss} PHT"
    End Function

    Public Sub ShowWarning(owner As IWin32Window, message As String, Optional title As String = "VISTA.Procurement")
        UiPreviewContext.ShowWarning(owner, message, title)
    End Sub

    Public Function HandleIdleLock(
        ownerShell As Form,
        activeUsername As String,
        activeRole As UserRole,
        idleMonitor As WinFormsIdleMonitor,
        unlockPrompt As Func(Of Form, Boolean)) As IdleLockOutcome

        If idleMonitor IsNot Nothing Then
            idleMonitor.StopMonitoring()
        End If

        SessionContext.ClearSession()

        If unlockPrompt Is Nothing Then
            CloseOwnedModalDialogs(ownerShell)
            Return IdleLockOutcome.CancelExit
        End If

        Dim unlocked As Boolean = unlockPrompt.Invoke(ownerShell)
        If Not unlocked OrElse Not SessionContext.IsAuthenticated Then
            CloseOwnedModalDialogs(ownerShell)
            Return IdleLockOutcome.CancelExit
        End If

        If String.Equals(SessionContext.CurrentUsername, activeUsername, StringComparison.OrdinalIgnoreCase) AndAlso
           SessionContext.CurrentRole = activeRole Then
            If idleMonitor IsNot Nothing Then
                idleMonitor.Start()
            End If
            Return IdleLockOutcome.ResumeSameUser
        End If

        CloseOwnedModalDialogs(ownerShell)
        Return IdleLockOutcome.SwitchUser
    End Function

    Public Function BuildSidebarNavigation(
        pnlNavHost As Panel,
        items As IEnumerable(Of (Key As String, ButtonName As String)),
        onSelect As Func(Of String, Task)) As (Flow As FlowLayoutPanel, Buttons As Dictionary(Of String, Button))

        If pnlNavHost Is Nothing Then Throw New ArgumentNullException(NameOf(pnlNavHost))
        If items Is Nothing Then Throw New ArgumentNullException(NameOf(items))
        If onSelect Is Nothing Then Throw New ArgumentNullException(NameOf(onSelect))

        pnlNavHost.Controls.Clear()
        Dim flow As FlowLayoutPanel = VistaControlStyling.CreateSidebarNavFlow(pnlNavHost)
        Dim buttons As New Dictionary(Of String, Button)(StringComparer.Ordinal)

        Dim btnHeight As Integer = VistaDpiHelper.ScalePx(38, flow)
        Dim btnWidth As Integer = Math.Max(120, flow.ClientSize.Width - flow.Padding.Horizontal - 4)
        Dim padLeft As Integer = VistaDpiHelper.ScalePx(10, flow)

        For Each item In items
            Dim key As String = item.Key
            Dim btn As New Button() With {
                .Name = item.ButtonName,
                .Text = key,
                .Margin = New Padding(0, 2, 0, 2),
                .Padding = New Padding(padLeft, 0, 4, 0),
                .Height = btnHeight,
                .Width = btnWidth
            }
            VistaControlStyling.StyleNavButton(btn, False)
            AddHandler btn.Click, Async Sub() Await onSelect(key)
            buttons(key) = btn
            flow.Controls.Add(btn)
        Next

        AddHandler flow.Resize, Sub()
                                    If flow.IsDisposed Then Return
                                    Dim targetW As Integer = Math.Max(120, flow.ClientSize.Width - flow.Padding.Horizontal - 4)
                                    For Each ctrl As Control In flow.Controls
                                        If ctrl.Width <> targetW Then
                                            ctrl.Width = targetW
                                        End If
                                    Next
                                End Sub

        Return (flow, buttons)
    End Function

    Public Sub HighlightActiveNavButton(navButtons As IReadOnlyDictionary(Of String, Button), activeKey As String)
        If navButtons Is Nothing Then Return
        For Each kvp In navButtons
            VistaControlStyling.StyleNavButton(kvp.Value, String.Equals(kvp.Key, activeKey, StringComparison.Ordinal))
        Next
    End Sub

    Public Sub HostUserControl(pnlContentHost As Panel, ctrl As UserControl)
        pnlContentHost.SuspendLayout()
        Try
            For Each existing As Control In pnlContentHost.Controls.OfType(Of Control)().ToArray()
                pnlContentHost.Controls.Remove(existing)
                existing.Dispose()
            Next
            ctrl.Dock = DockStyle.Fill
            pnlContentHost.Controls.Add(ctrl)
        Finally
            pnlContentHost.ResumeLayout(True)
        End Try
    End Sub

    Public Function CreateScreenControl(
        screenKey As String,
        role As UserRole,
        services As ProcurementServices,
        isPreview As Boolean,
        Optional previewState As String = Nothing,
        Optional onDataMutated As Func(Of Task) = Nothing) As (Control As UserControl, RefreshAction As Func(Of Task))

        Select Case screenKey
            Case "Dashboard"
                Dim ctrl As New PurchasingDashboardControl(services?.PurchaseOrders, services?.GoodsReceiving)
                If isPreview Then ctrl.LoadPreviewSampleData(role)
                Return (ctrl, Function() ctrl.RefreshDataAsync())
            Case "Purchase Orders"
                Dim ctrl As New PurchaseOrderListControl(services?.PurchaseOrders, services?.Vendors, services?.VendorProducts, services?.VendorReturns, services?.GoodsReceiving)
                If onDataMutated IsNot Nothing Then AddHandler ctrl.DataMutated, Async Sub(s, e) Await onDataMutated.Invoke()
                ctrl.ApplyRolePermissions(role)
                If isPreview Then
                    ctrl.LoadPreviewSampleData(role)
#If DEBUG Then
                    If Not String.IsNullOrWhiteSpace(previewState) Then
                        ctrl.ApplyPreviewState(previewState)
                    End If
#End If
                End If
                Return (ctrl, Function() ctrl.RefreshDataAsync())
            Case "Receiving", "Goods Receiving"
                Dim ctrl As New GoodsReceivingControl(services?.PurchaseOrders, services?.GoodsReceiving)
                If onDataMutated IsNot Nothing Then AddHandler ctrl.DataMutated, Async Sub(s, e) Await onDataMutated.Invoke()
                If isPreview Then ctrl.LoadPreviewSampleData(role)
                Return (ctrl, Function() ctrl.RefreshDataAsync())
            Case "Supplier Directory", "Suppliers", "Vendors"
                Dim ctrl As New VendorDirectoryControl(services?.Vendors)
                ctrl.ApplyRolePermissions(role)
                If isPreview Then ctrl.LoadPreviewSampleData(role)
                Return (ctrl, Function() ctrl.RefreshDataAsync())
            Case "Supplier Catalog", "Vendor Catalog"
                Dim ctrl As New VendorCatalogControl(services?.Vendors, services?.VendorProducts)
                ctrl.ApplyRolePermissions(role)
                If isPreview Then ctrl.LoadPreviewSampleData(role)
                Return (ctrl, Function() ctrl.RefreshDataAsync())
            Case "Accounts Payable"
                Dim ctrl As New AccountsPayableControl(services?.AccountsPayable, services?.Vendors)
                If onDataMutated IsNot Nothing Then AddHandler ctrl.DataMutated, Async Sub(s, e) Await onDataMutated.Invoke()
                ctrl.ApplyRolePermissions(role)
                If isPreview Then
                    ctrl.LoadPreviewSampleData(role)
#If DEBUG Then
                    If Not String.IsNullOrWhiteSpace(previewState) Then
                        ctrl.ApplyPreviewState(previewState)
                    End If
#End If
                End If
                Return (ctrl, Function() ctrl.RefreshDataAsync())
            Case "Reorder Suggestions"
                Dim ctrl As New ReorderSuggestionsControl(services?.Reorder, services?.Vendors, services?.VendorProducts)
                If onDataMutated IsNot Nothing Then AddHandler ctrl.DataMutated, Async Sub(s, e) Await onDataMutated.Invoke()
                ctrl.ApplyRolePermissions(role)
                If isPreview Then ctrl.LoadPreviewSampleData(role)
                Return (ctrl, Function() ctrl.RefreshDataAsync())
            Case "Suppliers & Reorder"
                Dim ctrl As New SuppliersAndReorderCompositeControl(services, role, isPreview)
                If onDataMutated IsNot Nothing Then AddHandler ctrl.DataMutated, Async Sub(s, e) Await onDataMutated.Invoke()
                If isPreview Then ctrl.LoadPreviewSampleData(role)
                Return (ctrl, Function() ctrl.RefreshDataAsync())
            Case Else
                Throw New ArgumentException($"Unknown procurement screen '{screenKey}'.", NameOf(screenKey))
        End Select
    End Function

    Public Function BuildSegmentedBar(
        hostPanel As FlowLayoutPanel,
        items As IEnumerable(Of (Key As String, ButtonName As String)),
        onSelect As Func(Of String, Task)) As Dictionary(Of String, Button)

        If hostPanel Is Nothing Then Throw New ArgumentNullException(NameOf(hostPanel))
        If items Is Nothing Then Throw New ArgumentNullException(NameOf(items))
        If onSelect Is Nothing Then Throw New ArgumentNullException(NameOf(onSelect))

        hostPanel.Controls.Clear()
        hostPanel.FlowDirection = FlowDirection.LeftToRight
        hostPanel.WrapContents = False
        hostPanel.AutoSize = True
        hostPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink
        hostPanel.Margin = New Padding(0)

        Dim buttons As New Dictionary(Of String, Button)(StringComparer.Ordinal)
        Dim h As Integer = VistaDpiHelper.ScalePx(30, hostPanel)
        Dim padX As Integer = VistaDpiHelper.ScalePx(12, hostPanel)

        For Each item In items
            Dim key As String = item.Key
            Dim btn As New Button() With {
                .Name = item.ButtonName,
                .Text = key,
                .AutoSize = True,
                .Height = h,
                .Margin = New Padding(0, 0, VistaDpiHelper.ScalePx(6, hostPanel), 0),
                .Padding = New Padding(padX, 0, padX, 0)
            }
            VistaControlStyling.StyleSecondaryButton(btn, UiDensityProfile.ErpOperational)
            btn.Height = h
            AddHandler btn.Click, Async Sub() Await onSelect(key)
            buttons(key) = btn
            hostPanel.Controls.Add(btn)
        Next

        Return buttons
    End Function

    Public Sub HighlightSegmentedButtons(buttons As IReadOnlyDictionary(Of String, Button), activeKey As String)
        If buttons Is Nothing Then Return
        For Each kvp In buttons
            Dim isActive As Boolean = String.Equals(kvp.Key, activeKey, StringComparison.Ordinal)
            Dim btn As Button = kvp.Value
            If isActive Then
                btn.BackColor = UiThemePalette.Primary
                btn.ForeColor = Color.White
                btn.FlatAppearance.BorderColor = UiThemePalette.Primary
                btn.FlatAppearance.MouseOverBackColor = UiThemePalette.PrimaryHover
                btn.FlatAppearance.MouseDownBackColor = UiThemePalette.PrimaryHover
                btn.Font = UiThemePalette.HeaderFont
            Else
                btn.BackColor = UiThemePalette.Surface
                btn.ForeColor = UiThemePalette.Text
                btn.FlatAppearance.BorderColor = UiThemePalette.Border
                btn.FlatAppearance.MouseOverBackColor = UiThemePalette.SurfaceMuted
                btn.FlatAppearance.MouseDownBackColor = UiThemePalette.SelectionTint
                btn.Font = UiThemePalette.BodyFont
            End If
        Next
    End Sub

    Public Function HasOpenModalDialog(owner As Form) As Boolean
        If owner Is Nothing OrElse owner.IsDisposed Then Return False
        For Each f As Form In Application.OpenForms
            If f IsNot Nothing AndAlso Not f.IsDisposed AndAlso f IsNot owner AndAlso f.Visible AndAlso f.Modal Then
                Return True
            End If
        Next
        Return False
    End Function

    Public Function AttachNotificationBell(
        tlpHeader As TableLayoutPanel,
        lblUserBadge As Label,
        provider As Func(Of Task(Of IReadOnlyList(Of NotificationItemDto))),
        onNavigate As Action(Of NotificationItemDto)) As NotificationBellControl

        If tlpHeader Is Nothing Then Throw New ArgumentNullException(NameOf(tlpHeader))
        If lblUserBadge Is Nothing Then Throw New ArgumentNullException(NameOf(lblUserBadge))

        Dim bell As New NotificationBellControl()
        bell.Anchor = AnchorStyles.Right
        bell.BindProvider(provider, onNavigate)

        tlpHeader.SuspendLayout()
        tlpHeader.Controls.Remove(lblUserBadge)
        tlpHeader.ColumnCount = 3
        tlpHeader.ColumnStyles.Clear()
        tlpHeader.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        tlpHeader.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        tlpHeader.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        tlpHeader.Controls.Add(bell, 1, 0)
        tlpHeader.Controls.Add(lblUserBadge, 2, 0)
        tlpHeader.ResumeLayout(True)

        Return bell
    End Function

    Private ReadOnly ToolsMenus As New System.Runtime.CompilerServices.ConditionalWeakTable(Of Control, ContextMenuStrip)()

    Friend Function TryGetToolsMenu(anchor As Control) As ContextMenuStrip
        If anchor Is Nothing Then Return Nothing
        Dim cms As ContextMenuStrip = Nothing
        If ToolsMenus.TryGetValue(anchor, cms) Then Return cms
        Return Nothing
    End Function

    Public Sub ShowToolsMenu(anchor As Control, items As IEnumerable(Of (Text As String, Enabled As Boolean, OnClick As Action)))
        If anchor Is Nothing OrElse anchor.IsDisposed OrElse anchor.Disposing OrElse items Is Nothing Then Return

        Dim cms As ContextMenuStrip = Nothing
        If ToolsMenus.TryGetValue(anchor, cms) AndAlso (cms Is Nothing OrElse cms.IsDisposed) Then
            ToolsMenus.Remove(anchor)
            cms = Nothing
        End If

        If cms Is Nothing Then
            cms = New ContextMenuStrip()
            cms.Name = "cmsExportTools"
            ToolsMenus.Add(anchor, cms)
            AddHandler anchor.Disposed,
                Sub(s, e)
                    Dim owned As ContextMenuStrip = Nothing
                    If ToolsMenus.TryGetValue(anchor, owned) Then
                        ToolsMenus.Remove(anchor)
                        If owned IsNot Nothing AndAlso Not owned.IsDisposed Then
                            owned.Close()
                            owned.Dispose()
                        End If
                    End If
                End Sub
        End If

        If cms.Visible Then
            cms.Close()
        End If

        For Each oldItem As ToolStripItem In cms.Items.Cast(Of ToolStripItem)().ToArray()
            cms.Items.Remove(oldItem)
            oldItem.Dispose()
        Next

        For Each entry In items
            Dim mi As New ToolStripMenuItem(entry.Text) With {.Enabled = entry.Enabled}
            Dim act As Action = entry.OnClick
            If act IsNot Nothing Then
                AddHandler mi.Click, Sub(s, e) act.Invoke()
            End If
            cms.Items.Add(mi)
        Next
        cms.Show(anchor, New Point(0, anchor.Height))
    End Sub

    Public Sub CloseOwnedModalDialogs(ownerForm As Form)
        If ownerForm Is Nothing OrElse ownerForm.IsDisposed Then Return
        For Each owned As Form In ownerForm.OwnedForms.ToArray()
            If owned IsNot Nothing AndAlso Not owned.IsDisposed Then
                owned.Close()
                owned.Dispose()
            End If
        Next
    End Sub
End Module
