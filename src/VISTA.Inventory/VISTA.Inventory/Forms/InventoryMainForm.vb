Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class InventoryMainForm
    Private ReadOnly _username As String
    Private ReadOnly _role As UserRole
    Private ReadOnly _services As InventoryServices
    Private ReadOnly _healthMonitor As ConnectionHealthMonitor
    Private ReadOnly _idleMonitor As WinFormsIdleMonitor
    Private ReadOnly _onExitReason As Action(Of ShellExitReason)
    Private ReadOnly _unlockPrompt As Func(Of Form, Boolean)
    Private ReadOnly _initialPreviewScreen As String
    Private ReadOnly _initialPreviewState As String
    Private _navButtons As New Dictionary(Of String, Button)(StringComparer.Ordinal)
    Private _bell As NotificationBellControl
    Private ReadOnly _refreshTimer As New System.Windows.Forms.Timer() With {.Interval = 60000}
    Private _activeScreenKey As String = "Stock Dashboard"
    Private _activeRefreshAction As Func(Of Task)
    Private _refreshBusy As Boolean
    Private _isOnline As Boolean = True
    Private _timeoutWarningOpen As Boolean

    Friend Sub New(
        username As String,
        role As UserRole,
        Optional healthMonitor As ConnectionHealthMonitor = Nothing,
        Optional idleMonitor As WinFormsIdleMonitor = Nothing,
        Optional onExitReason As Action(Of ShellExitReason) = Nothing,
        Optional services As InventoryServices = Nothing,
        Optional initialPreviewScreen As String = Nothing,
        Optional unlockPrompt As Func(Of Form, Boolean) = Nothing,
        Optional initialPreviewState As String = Nothing)

        InitializeComponent()
        _username = username
        _role = role
        _services = services
        _healthMonitor = healthMonitor
        _idleMonitor = idleMonitor
        _onExitReason = onExitReason
        _initialPreviewScreen = initialPreviewScreen
        _initialPreviewState = initialPreviewState
        _unlockPrompt = unlockPrompt

        lblShellTitle.Text = "VISTA Inventory"
        lblHeaderTitle.Text = "Inventory Operations"
        lblUserBadge.Text = $"{username} ({role})"
        stsUserRole.Text = $"User: {username} ({role})"
        stsFreshness.Text = InventoryShellHelper.FormatFreshnessStatus()
        pnlOwnerBanner.Visible = False
        ApplyTheme()
        BuildNavigation()

        If _healthMonitor IsNot Nothing Then
            _isOnline = _healthMonitor.IsOnline
            stsConnection.Text = If(_isOnline, "Database: Online", "Database: Reconnecting...")
            AddHandler _healthMonitor.ConnectionStateChanged, AddressOf OnConnectionStateChanged
        End If
        If _idleMonitor IsNot Nothing Then
            AddHandler _idleMonitor.WarningTick, AddressOf OnIdleWarningTick
            AddHandler _idleMonitor.WarningCancelled, AddressOf OnIdleWarningCancelled
            AddHandler _idleMonitor.SessionTimedOut, AddressOf OnSessionTimedOut
        End If

        AddHandler _refreshTimer.Tick, AddressOf OnAutoRefreshTick
        AddHandler Shown, Async Sub(s, e)
                                If _services IsNot Nothing Then
                                    Await NavigateToAsync("Stock Dashboard")
                                    If _bell IsNot Nothing Then
                                        Await _bell.RefreshAsync()
                                        _bell.StartAutoRefresh(60000, Function() Not IsDisposed AndAlso Visible AndAlso SessionContext.IsAuthenticated AndAlso Form.ActiveForm IsNot Nothing AndAlso Not InventoryShellHelper.HasOpenModalDialog(Me))
                                    End If
                                    _refreshTimer.Start()
                                Else
                                    ShowPreviewScreen(If(String.IsNullOrWhiteSpace(_initialPreviewScreen), "Stock Dashboard", _initialPreviewScreen), _initialPreviewState)
                                End If
                            End Sub
    End Sub

    Friend Sub ShowPreviewScreen(screenKey As String, Optional previewState As String = Nothing)
        _activeScreenKey = screenKey
        Dim created = InventoryShellHelper.CreateScreenControl(screenKey, _role, _services, True, previewState)
        _activeRefreshAction = created.RefreshAction
        InventoryShellHelper.HostUserControl(pnlContentHost, created.Control)
        lblHeaderTitle.Text = $"Inventory Operations — {screenKey}"
        InventoryShellHelper.HighlightActiveNavButton(_navButtons, screenKey)
        stsFreshness.Text = InventoryShellHelper.FormatFreshnessStatus()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlSidebar.BackColor = UiThemePalette.Surface
        pnlNavHost.BackColor = UiThemePalette.Surface
        pnlSidebarFooter.BackColor = UiThemePalette.Surface
        pnlBrand.BackColor = UiThemePalette.Primary
        lblShellTitle.Font = UiThemePalette.HeaderFont
        lblShellTitle.ForeColor = Color.White
        pnlHeader.BackColor = UiThemePalette.Surface
        tlpHeader.BackColor = UiThemePalette.Surface
        lblHeaderTitle.Font = UiThemePalette.TitleFont
        lblHeaderTitle.ForeColor = UiThemePalette.Text
        lblUserBadge.Font = UiThemePalette.BodyFont
        lblUserBadge.ForeColor = UiThemePalette.Muted
        VistaControlStyling.StyleReadOnlyBanner(pnlOwnerBanner, lblOwnerBanner)
        InventoryShellHelper.ConfigureContentHost(pnlContentHost)
        VistaControlStyling.StyleSecondaryButton(btnSignOut, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub BuildNavigation()
        Dim built = InventoryShellHelper.BuildSidebarNavigation(pnlNavHost, InventoryShellHelper.NavItems, AddressOf NavigateToAsync)
        _navButtons = built.Buttons
        _bell = InventoryShellHelper.AttachNotificationBell(
            tlpHeader,
            lblUserBadge,
            Async Function()
                If _services?.Notifications Is Nothing Then Return Array.Empty(Of NotificationItemDto)()
                Return Await _services.Notifications.GetNotificationsAsync()
            End Function,
            Async Sub(item)
                If item Is Nothing OrElse String.IsNullOrWhiteSpace(item.TargetTabKey) Then Return
                Await NavigateToAsync(item.TargetTabKey, item.TargetSubTabKey)
            End Sub)
    End Sub

    Private Async Function NavigateToAsync(screenKey As String, Optional subTabKey As String = Nothing) As Task
        _activeScreenKey = screenKey
        lblHeaderTitle.Text = $"Inventory Operations — {screenKey}"
        InventoryShellHelper.HighlightActiveNavButton(_navButtons, screenKey)

        Dim isPreview As Boolean = (_services Is Nothing)
        Dim created = InventoryShellHelper.CreateScreenControl(
            screenKey,
            _role,
            _services,
            isPreview,
            Nothing,
            Async Function()
                If _bell IsNot Nothing Then Await _bell.RefreshAsync()
            End Function)
        Dim comp As ExpiryAndShrinkageCompositeControl = TryCast(created.Control, ExpiryAndShrinkageCompositeControl)
        If comp IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(subTabKey) Then
            Await comp.SelectSubTabAsync(subTabKey)
        End If
        _activeRefreshAction = created.RefreshAction
        InventoryShellHelper.HostUserControl(pnlContentHost, created.Control)
        If Not isPreview Then
            Try
                Await created.RefreshAction()
                stsFreshness.Text = InventoryShellHelper.FormatFreshnessStatus()
            Catch ex As Exception
                InventoryShellHelper.ShowWarning(Me, ex.Message)
            End Try
        End If
    End Function

    Private Async Sub OnAutoRefreshTick(sender As Object, e As EventArgs)
        If IsDisposed OrElse _refreshBusy OrElse _services Is Nothing Then Return
        If _timeoutWarningOpen OrElse InventoryShellHelper.HasOpenModalDialog(Me) Then Return
        If _activeScreenKey <> "Stock Dashboard" AndAlso _activeScreenKey <> "Expiry & Shrinkage" Then Return
        If _activeScreenKey = "Expiry & Shrinkage" Then
            Dim composite As ExpiryAndShrinkageCompositeControl = pnlContentHost.Controls.OfType(Of ExpiryAndShrinkageCompositeControl)().FirstOrDefault()
            If composite Is Nothing OrElse Not composite.IsExpiryMonitorActive Then Return
        End If
        If _activeRefreshAction Is Nothing Then Return

        _refreshBusy = True
        Try
            Await _activeRefreshAction()
            If Not IsDisposed Then
                stsFreshness.Text = InventoryShellHelper.FormatFreshnessStatus()
            End If
        Catch
        Finally
            _refreshBusy = False
        End Try
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = Keys.F5 AndAlso _services IsNot Nothing AndAlso Not InventoryShellHelper.HasOpenModalDialog(Me) Then
            RunF5RefreshAsync()
            Return True
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Private Async Sub RunF5RefreshAsync()
        If _refreshBusy Then Return
        _refreshBusy = True
        Try
            If _activeRefreshAction IsNot Nothing Then Await _activeRefreshAction()
            If _bell IsNot Nothing Then Await _bell.RefreshAsync()
            If Not IsDisposed Then stsFreshness.Text = InventoryShellHelper.FormatFreshnessStatus()
        Catch ex As Exception
            InventoryShellHelper.ShowWarning(Me, ex.Message)
        Finally
            _refreshBusy = False
        End Try
    End Sub

    Private Sub btnSignOut_Click(sender As Object, e As EventArgs) Handles btnSignOut.Click
        InventoryShellHelper.CancelActiveControlRefresh(pnlContentHost)
        InventoryShellHelper.CloseOwnedModalDialogs(Me)
        If _onExitReason IsNot Nothing Then _onExitReason.Invoke(ShellExitReason.SignOut)
        Close()
    End Sub

    Private Sub OnConnectionStateChanged(sender As Object, isOnline As Boolean)
        If IsDisposed Then Return
        If InvokeRequired Then
            BeginInvoke(Sub() OnConnectionStateChanged(sender, isOnline))
            Return
        End If

        _isOnline = isOnline
        If Not _timeoutWarningOpen Then
            stsConnection.Text = If(isOnline, "Database: Online", "Database: Reconnecting...")
        End If
    End Sub

    Private Sub OnIdleWarningTick(sender As Object, secondsRemaining As Integer)
        If IsDisposed Then Return
        stsConnection.Text = $"Inactivity lock in {secondsRemaining}s"
        If _timeoutWarningOpen OrElse _idleMonitor Is Nothing Then Return

        _timeoutWarningOpen = True
        Dim lockedOut As Boolean = False
        Try
            Using dlg As New SessionTimeoutWarningForm(_idleMonitor)
                dlg.UpdateCountdown(secondsRemaining)
                lockedOut = (dlg.ShowDialog(Me) = DialogResult.Abort)
            End Using
        Finally
            _timeoutWarningOpen = False
            If Not IsDisposed Then
                stsConnection.Text = If(_isOnline, "Database: Online", "Database: Reconnecting...")
            End If
        End Try

        If lockedOut AndAlso Not IsDisposed Then
            TriggerIdleLock()
        End If
    End Sub

    Private Sub OnIdleWarningCancelled(sender As Object, e As EventArgs)
        If IsDisposed Then Return
        stsConnection.Text = If(_isOnline, "Database: Online", "Database: Reconnecting...")
    End Sub

    Private Sub OnSessionTimedOut(sender As Object, e As EventArgs)
        If IsDisposed Then Return
        TriggerIdleLock()
    End Sub

    Private Sub TriggerIdleLock()
        InventoryShellHelper.CancelActiveControlRefresh(pnlContentHost)
        Dim outcome As IdleLockOutcome = InventoryShellHelper.HandleIdleLock(Me, _username, _role, _idleMonitor, _unlockPrompt)
        Select Case outcome
            Case IdleLockOutcome.ResumeSameUser
                lblUserBadge.Text = $"{_username} ({_role})"
                stsUserRole.Text = $"User: {_username} ({_role})"
                stsConnection.Text = If(_isOnline, "Database: Online", "Database: Reconnecting...")
            Case IdleLockOutcome.SwitchUser
                If _onExitReason IsNot Nothing Then _onExitReason.Invoke(ShellExitReason.SwitchUser)
                Close()
            Case Else
                If _onExitReason IsNot Nothing Then _onExitReason.Invoke(ShellExitReason.ExitApp)
                Close()
        End Select
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        _refreshTimer.Stop()
        _refreshTimer.Dispose()
        InventoryShellHelper.ClearContentHost(pnlContentHost)
        If _healthMonitor IsNot Nothing Then
            RemoveHandler _healthMonitor.ConnectionStateChanged, AddressOf OnConnectionStateChanged
        End If
        If _idleMonitor IsNot Nothing Then
            RemoveHandler _idleMonitor.WarningTick, AddressOf OnIdleWarningTick
            RemoveHandler _idleMonitor.WarningCancelled, AddressOf OnIdleWarningCancelled
            RemoveHandler _idleMonitor.SessionTimedOut, AddressOf OnSessionTimedOut
        End If
        MyBase.OnFormClosed(e)
    End Sub
End Class
