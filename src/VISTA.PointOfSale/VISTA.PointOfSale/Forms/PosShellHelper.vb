Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Friend Enum PosIdleLockOutcome
    ResumeSameUser = 0
    SwitchUser = 1
    SignOut = 2
    CancelExit = 3
End Enum

Friend Enum PosShellExitReason
    ExitApp = 0
    SignOut = 1
    SwitchUser = 2
End Enum

Friend Module PosShellHelper
    Public Sub ConfigureContentHost(pnlContentHost As Panel)
        pnlContentHost.BackColor = UiThemePalette.Bg
        pnlContentHost.Padding = New Padding(VistaDpiHelper.ScalePx(16, pnlContentHost))
        pnlContentHost.AutoScroll = True
        pnlContentHost.Controls.Clear()
    End Sub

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

    Public Sub CancelActiveControlRefresh(pnlContentHost As Panel)
        If pnlContentHost Is Nothing OrElse pnlContentHost.IsDisposed Then Return
        For Each existing As Control In pnlContentHost.Controls
            Dim cart As SalesCartControl = TryCast(existing, SalesCartControl)
            If cart IsNot Nothing Then cart.CancelPendingRefresh()
            Dim hist As TransactionHistoryControl = TryCast(existing, TransactionHistoryControl)
            If hist IsNot Nothing Then hist.CancelPendingRefresh()
            Dim cred As CreditManagementControl = TryCast(existing, CreditManagementControl)
            If cred IsNot Nothing Then cred.CancelPendingRefresh()
            Dim sum As DailySummaryControl = TryCast(existing, DailySummaryControl)
            If sum IsNot Nothing Then sum.CancelPendingRefresh()
            Dim vat As VatSettingsControl = TryCast(existing, VatSettingsControl)
            If vat IsNot Nothing Then vat.CancelPendingRefresh()
            Dim shiftCtrl As ShiftManagementControl = TryCast(existing, ShiftManagementControl)
            If shiftCtrl IsNot Nothing Then shiftCtrl.CancelPendingRefresh()
        Next
    End Sub

    Public Sub HostUserControl(pnlContentHost As Panel, ctrl As UserControl, cachedCart As SalesCartControl)
        pnlContentHost.SuspendLayout()
        Try
            CancelActiveControlRefresh(pnlContentHost)
            For Each existing As Control In pnlContentHost.Controls.OfType(Of Control)().ToArray()
                pnlContentHost.Controls.Remove(existing)
                If cachedCart Is Nothing OrElse existing IsNot cachedCart Then
                    existing.Dispose()
                End If
            Next
            ctrl.Dock = DockStyle.Fill
            pnlContentHost.Controls.Add(ctrl)
        Finally
            pnlContentHost.ResumeLayout(True)
        End Try
    End Sub

    Public Function HandleIdleLock(
        ownerShell As Form,
        activeUsername As String,
        activeRole As UserRole,
        idleMonitor As WinFormsIdleMonitor,
        unlockPrompt As Func(Of Form, Boolean)) As PosIdleLockOutcome

        If idleMonitor IsNot Nothing Then
            idleMonitor.StopMonitoring()
        End If

        SessionContext.ClearSession()

        If unlockPrompt Is Nothing Then
            CloseOwnedModalDialogs(ownerShell)
            Return PosIdleLockOutcome.CancelExit
        End If

        While True
            Dim unlocked As Boolean = unlockPrompt.Invoke(ownerShell)
            If Not unlocked Then
                Dim signOutChoice As DialogResult = MessageBox.Show(
                    ownerShell,
                    "Sign out and return to the sign-in screen? Any active or held cart will be cleared.",
                    "Workstation Locked",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question)
                If signOutChoice = DialogResult.Yes Then
                    CloseOwnedModalDialogs(ownerShell)
                    Return PosIdleLockOutcome.SignOut
                End If
                Continue While
            End If

            If Not LoginForm.EnforcePosRoleGate() Then
                Continue While
            End If

            If String.Equals(SessionContext.CurrentUsername, activeUsername, StringComparison.OrdinalIgnoreCase) AndAlso
               SessionContext.CurrentRole = activeRole Then
                If idleMonitor IsNot Nothing Then
                    idleMonitor.Start()
                End If
                Return PosIdleLockOutcome.ResumeSameUser
            End If

            CloseOwnedModalDialogs(ownerShell)
            Return PosIdleLockOutcome.SwitchUser
        End While

        Return PosIdleLockOutcome.CancelExit
    End Function

    Public Sub CloseOwnedModalDialogs(ownerForm As Form)
        If ownerForm Is Nothing OrElse ownerForm.IsDisposed Then Return
        For Each owned As Form In ownerForm.OwnedForms.ToArray()
            If owned IsNot Nothing AndAlso Not owned.IsDisposed Then
                owned.Close()
                owned.Dispose()
            End If
        Next
    End Sub

    Public Function ShowConcurrencyConflict(owner As IWin32Window, Optional detailMessage As String = Nothing) As Boolean
        Using dlg As New ConcurrencyConflictForm(detailMessage)
            Return dlg.ShowDialog(owner) = DialogResult.Retry
        End Using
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
        onNavigate As Action(Of NotificationItemDto),
        Optional extraButton As Button = Nothing) As NotificationBellControl

        If tlpHeader Is Nothing Then Throw New ArgumentNullException(NameOf(tlpHeader))
        If lblUserBadge Is Nothing Then Throw New ArgumentNullException(NameOf(lblUserBadge))

        Dim bell As New NotificationBellControl()
        bell.Anchor = AnchorStyles.Right
        bell.BindProvider(provider, onNavigate)

        tlpHeader.SuspendLayout()
        tlpHeader.Controls.Remove(lblUserBadge)
        If extraButton IsNot Nothing Then
            tlpHeader.ColumnCount = 4
            tlpHeader.ColumnStyles.Clear()
            tlpHeader.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            tlpHeader.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
            tlpHeader.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
            tlpHeader.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
            extraButton.Anchor = AnchorStyles.Right
            extraButton.Margin = New Padding(0, 0, 8, 0)
            tlpHeader.Controls.Add(extraButton, 1, 0)
            tlpHeader.Controls.Add(bell, 2, 0)
            tlpHeader.Controls.Add(lblUserBadge, 3, 0)
        Else
            tlpHeader.ColumnCount = 3
            tlpHeader.ColumnStyles.Clear()
            tlpHeader.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            tlpHeader.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
            tlpHeader.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
            tlpHeader.Controls.Add(bell, 1, 0)
            tlpHeader.Controls.Add(lblUserBadge, 2, 0)
        End If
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
End Module
