Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Friend Enum AccountingIdleLockOutcome
    ResumeSameUser = 0
    SwitchUser = 1
    SignOut = 2
    CancelExit = 3
End Enum

Friend Enum AccountingShellExitReason
    ExitApp = 0
    SignOut = 1
    SwitchUser = 2
End Enum

Friend Module AccountingShellHelper
    Public Function CountCriticalAlerts(alerts As IEnumerable(Of FinancialAlertDto)) As Integer
        If alerts Is Nothing Then Return 0
        Return Enumerable.Count(alerts, Function(a) String.Equals(a.Severity, "Critical", StringComparison.OrdinalIgnoreCase))
    End Function

    Public Function ResolveSeverityAccent(severity As String) As Color
        If String.Equals(severity, "Critical", StringComparison.OrdinalIgnoreCase) Then Return UiThemePalette.Danger
        If String.Equals(severity, "Warning", StringComparison.OrdinalIgnoreCase) Then Return UiThemePalette.Warning
        If String.Equals(severity, "OK", StringComparison.OrdinalIgnoreCase) Then Return UiThemePalette.Success
        Return UiThemePalette.Primary
    End Function

    Public Function ResolveCategorySeverityAccent(alerts As IEnumerable(Of FinancialAlertDto), fallback As Color, ParamArray categories As String()) As Color
        If alerts Is Nothing OrElse categories Is Nothing OrElse categories.Length = 0 Then Return fallback
        Dim hasWarning As Boolean = False
        For Each al As FinancialAlertDto In alerts
            If al Is Nothing OrElse String.IsNullOrWhiteSpace(al.Category) Then Continue For
            Dim matches As Boolean = False
            For Each cat As String In categories
                If String.Equals(al.Category, cat, StringComparison.OrdinalIgnoreCase) Then
                    matches = True
                    Exit For
                End If
            Next
            If Not matches Then Continue For
            If String.Equals(al.Severity, "Critical", StringComparison.OrdinalIgnoreCase) Then
                Return UiThemePalette.Danger
            End If
            If String.Equals(al.Severity, "Warning", StringComparison.OrdinalIgnoreCase) Then
                hasWarning = True
            End If
        Next
        Return If(hasWarning, UiThemePalette.Warning, fallback)
    End Function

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
            Dim modCtrl As IAccountingModuleControl = TryCast(existing, IAccountingModuleControl)
            If modCtrl IsNot Nothing Then
                modCtrl.CancelPendingRefresh()
            End If
        Next
    End Sub

    Public Async Function ReloadActiveControlAsync(pnlContentHost As Panel, ownerShell As Form) As Task
        If pnlContentHost Is Nothing OrElse pnlContentHost.IsDisposed Then Return
        For Each existing As Control In pnlContentHost.Controls
            Dim modCtrl As IAccountingModuleControl = TryCast(existing, IAccountingModuleControl)
            If modCtrl IsNot Nothing Then
                Try
                    modCtrl.ApplyRoleAccess()
                    Await modCtrl.ReloadAsync(CancellationToken.None)
                Catch ex As OperationCanceledException
                Catch ex As Exception
                    If ownerShell IsNot Nothing AndAlso Not ownerShell.IsDisposed Then
                        ShowWarning(ownerShell, ex.Message, "VISTA.Accounting")
                    End If
                End Try
            End If
        Next
    End Function

    Public Sub ClearContentHost(pnlContentHost As Panel)
        If pnlContentHost Is Nothing OrElse pnlContentHost.IsDisposed Then Return
        pnlContentHost.SuspendLayout()
        Try
            CancelActiveControlRefresh(pnlContentHost)
            For Each existing As Control In pnlContentHost.Controls.OfType(Of Control)().ToArray()
                pnlContentHost.Controls.Remove(existing)
                existing.Dispose()
            Next
        Finally
            pnlContentHost.ResumeLayout(True)
        End Try
    End Sub

    Public Sub HostUserControl(pnlContentHost As Panel, ctrl As UserControl)
        pnlContentHost.SuspendLayout()
        Try
            CancelActiveControlRefresh(pnlContentHost)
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

    Public Function HandleIdleLock(
        ownerShell As Form,
        activeUsername As String,
        activeRole As UserRole,
        idleMonitor As WinFormsIdleMonitor,
        unlockPrompt As Func(Of Form, Boolean)) As AccountingIdleLockOutcome

        If idleMonitor IsNot Nothing Then
            idleMonitor.StopMonitoring()
        End If

        SessionContext.ClearSession()

        If unlockPrompt Is Nothing Then
            CloseOwnedModalDialogs(ownerShell)
            Return AccountingIdleLockOutcome.CancelExit
        End If

        While True
            Dim unlocked As Boolean = unlockPrompt.Invoke(ownerShell)
            If Not unlocked Then
                Dim signOutChoice As DialogResult = MessageBox.Show(
                    ownerShell,
                    "Sign out and return to the sign-in screen?",
                    "Workstation Locked",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question)
                If signOutChoice = DialogResult.Yes Then
                    CloseOwnedModalDialogs(ownerShell)
                    Return AccountingIdleLockOutcome.SignOut
                End If
                Continue While
            End If

            If Not AccountingRoleGuard.IsPermittedAccountingSession() Then
                Continue While
            End If

            If String.Equals(SessionContext.CurrentUsername, activeUsername, StringComparison.OrdinalIgnoreCase) AndAlso
               SessionContext.CurrentRole = activeRole Then
                If idleMonitor IsNot Nothing Then
                    idleMonitor.Start()
                End If
                Return AccountingIdleLockOutcome.ResumeSameUser
            End If

            CloseOwnedModalDialogs(ownerShell)
            Return AccountingIdleLockOutcome.SwitchUser
        End While

        Return AccountingIdleLockOutcome.CancelExit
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

    Public Sub ShowWarning(owner As IWin32Window, message As String, title As String)
        UiPreviewContext.ShowWarning(owner, message, title)
    End Sub

    Public Function FormatSignedPeso(amount As Decimal) As String
        Return If(amount < 0D, $"-₱{Math.Abs(amount):N2}", $"₱{amount:N2}")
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

    Public Function HasOpenModalDialog(owner As Form) As Boolean
        If owner Is Nothing OrElse owner.IsDisposed Then Return False
        For Each f As Form In Application.OpenForms
            If f IsNot Nothing AndAlso Not f.IsDisposed AndAlso f IsNot owner AndAlso f.Visible AndAlso f.Modal Then
                Return True
            End If
        Next
        Return False
    End Function

    Public ReadOnly CompositeNavItems As (Key As String, ButtonName As String)() = {
        ("Overview", "btnNavOverview"),
        ("General Ledger", "btnNavGeneralLedger"),
        ("Financial Statements", "btnNavFinancialStatements"),
        ("Sales Summary", "btnNavSalesSummary"),
        ("BIR Tax & RELIEF", "btnNavBirTaxRelief"),
        ("Audit & Admin", "btnNavAuditAdmin")
    }

    Public Function CreateCompositeScreenControl(
        screenKey As String,
        isOwner As Boolean,
        services As AccountingServices,
        Optional isOnlineProvider As Func(Of Boolean) = Nothing,
        Optional onDataMutated As Func(Of Task) = Nothing) As UserControl

        Select Case screenKey
            Case "Overview"
                If isOwner Then
                    Return New OwnerOverviewCompositeControl(services?.Dashboard, isOnlineProvider)
                End If
                Return New FinancialOverviewControl(services?.Dashboard, isOnlineProvider)
            Case "Owner Dashboard"
                Return New OwnerDashboardControl(services?.Dashboard)
            Case "Financial Overview"
                Return New FinancialOverviewControl(services?.Dashboard, isOnlineProvider)
            Case "General Ledger"
                Dim ctrl As New GeneralLedgerControl(services?.GeneralLedger, services?.FinancialStatements, services?.VatReporting)
                If onDataMutated IsNot Nothing Then AddHandler ctrl.DataMutated, Async Sub(s, e) Await onDataMutated.Invoke()
                Return ctrl
            Case "Financial Statements"
                Dim ctrl As New FinancialStatementsControl(services?.IncomeStatement, services?.VatReporting, services?.FinancialStatements)
                If onDataMutated IsNot Nothing Then AddHandler ctrl.DataMutated, Async Sub(s, e) Await onDataMutated.Invoke()
                Return ctrl
            Case "Income Statement"
                Dim ctrl As New IncomeStatementControl(services?.IncomeStatement, services?.VatReporting)
                If onDataMutated IsNot Nothing Then AddHandler ctrl.DataMutated, Async Sub(s, e) Await onDataMutated.Invoke()
                Return ctrl
            Case "Sales Summary"
                Return New SalesSummaryControl(services?.IncomeStatement)
            Case "BIR Tax & RELIEF"
                Dim ctrl As New BirTaxAndReliefCompositeControl(services?.VatReporting, services?.VatSettings)
                If onDataMutated IsNot Nothing Then AddHandler ctrl.DataMutated, Async Sub(s, e) Await onDataMutated.Invoke()
                Return ctrl
            Case "BIR VAT Returns"
                Dim ctrl As New VatReturnControl(services?.VatReporting)
                If onDataMutated IsNot Nothing Then AddHandler ctrl.DataMutated, Async Sub(s, e) Await onDataMutated.Invoke()
                Return ctrl
            Case "VAT RELIEF"
                Return New VatReliefControl(services?.VatReporting)
            Case "Tax Settings"
                Return New TaxSettingsControl(services?.VatSettings)
            Case "Audit & Admin"
                Return New AuditAndAdminCompositeControl(services?.TamperAudit, services?.VatReporting, services?.UserAdmin, services?.ActivityLogQuery, services?.DatabaseBackup)
            Case "Tamper Audit"
                Return New TamperAuditControl(services?.TamperAudit, services?.VatReporting)
            Case "Activity Logs"
                Return New ActivityLogsControl(services?.ActivityLogQuery)
            Case "Users & Permissions"
                Return New UserPermissionManagementControl(services?.UserAdmin)
            Case "Database Backup"
                Return New DatabaseBackupControl(services?.DatabaseBackup)
            Case Else
                Throw New ArgumentException($"Unknown Accounting screen '{screenKey}'.", NameOf(screenKey))
        End Select
    End Function

    Public Async Function ApplySubTabNavigationAsync(ctrl As UserControl, subTabKey As String) As Task
        If ctrl Is Nothing OrElse String.IsNullOrWhiteSpace(subTabKey) Then Return
        Dim gl = TryCast(ctrl, GeneralLedgerControl)
        If gl IsNot Nothing Then
            Await gl.SelectSubTabAsync(subTabKey)
            Return
        End If
        Dim fs = TryCast(ctrl, FinancialStatementsControl)
        If fs IsNot Nothing Then
            Await fs.SelectSubTabAsync(subTabKey)
            Return
        End If
        Dim bir = TryCast(ctrl, BirTaxAndReliefCompositeControl)
        If bir IsNot Nothing Then
            Await bir.SelectSubTabAsync(subTabKey)
            Return
        End If
        Dim aud = TryCast(ctrl, AuditAndAdminCompositeControl)
        If aud IsNot Nothing Then
            Await aud.SelectSubTabAsync(subTabKey)
            Return
        End If
        Dim own = TryCast(ctrl, OwnerOverviewCompositeControl)
        If own IsNot Nothing Then
            Await own.SelectSubTabAsync(subTabKey)
        End If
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

    Public Function PromptForText(
        owner As IWin32Window,
        title As String,
        promptText As String,
        maxLength As Integer,
        required As Boolean,
        Optional initialValue As String = "") As (Confirmed As Boolean, Value As String)

        Using dlg As New Form()
            dlg.Text = title
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog
            dlg.MaximizeBox = False
            dlg.MinimizeBox = False
            dlg.StartPosition = FormStartPosition.CenterParent
            dlg.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            dlg.AutoScaleMode = AutoScaleMode.Dpi
            dlg.ClientSize = New Size(460, 175)
            dlg.Padding = New Padding(16)
            dlg.BackColor = UiThemePalette.Bg

            Dim tlp As New TableLayoutPanel() With {
                .Dock = DockStyle.Fill,
                .ColumnCount = 1,
                .RowCount = 3,
                .Name = "tlpPromptRoot"
            }
            tlp.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            tlp.RowStyles.Add(New RowStyle(SizeType.AutoSize))
            tlp.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
            tlp.RowStyles.Add(New RowStyle(SizeType.AutoSize))

            Dim lbl As New Label() With {
                .Name = "lblPrompt",
                .Text = promptText,
                .AutoSize = True,
                .Font = UiThemePalette.BodyFont,
                .ForeColor = UiThemePalette.Text,
                .Margin = New Padding(0, 0, 0, 8)
            }

            Dim txt As New TextBox() With {
                .Name = "txtPromptInput",
                .Dock = DockStyle.Top,
                .MaxLength = Math.Max(1, maxLength),
                .Text = If(initialValue, String.Empty),
                .Font = UiThemePalette.BodyFont
            }

            Dim flpBtns As New FlowLayoutPanel() With {
                .Name = "flpPromptButtons",
                .Dock = DockStyle.Right,
                .AutoSize = True,
                .WrapContents = False,
                .FlowDirection = FlowDirection.LeftToRight,
                .Margin = New Padding(0, 10, 0, 0)
            }

            Dim btnCancel As New Button() With {
                .Name = "btnPromptCancel",
                .Text = "Cancel",
                .AutoSize = True,
                .DialogResult = DialogResult.Cancel,
                .Margin = New Padding(0, 0, 8, 0)
            }
            Dim btnOk As New Button() With {
                .Name = "btnPromptOk",
                .Text = "Confirm",
                .AutoSize = True
            }
            VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
            VistaControlStyling.StylePrimaryButton(btnOk, UiDensityProfile.ErpOperational)

            AddHandler btnOk.Click,
                Sub(s, e)
                    Dim val As String = txt.Text.Trim()
                    If required AndAlso String.IsNullOrWhiteSpace(val) Then
                        UiPreviewContext.ShowWarning(dlg, "A value is required to continue.", title)
                        txt.Focus()
                        Return
                    End If
                    dlg.DialogResult = DialogResult.OK
                    dlg.Close()
                End Sub

            flpBtns.Controls.Add(btnCancel)
            flpBtns.Controls.Add(btnOk)
            tlp.Controls.Add(lbl, 0, 0)
            tlp.Controls.Add(txt, 0, 1)
            tlp.Controls.Add(flpBtns, 0, 2)
            dlg.Controls.Add(tlp)
            dlg.AcceptButton = btnOk
            dlg.CancelButton = btnCancel

            If dlg.ShowDialog(owner) = DialogResult.OK Then
                Return (True, txt.Text.Trim())
            End If
            Return (False, String.Empty)
        End Using
    End Function
End Module
