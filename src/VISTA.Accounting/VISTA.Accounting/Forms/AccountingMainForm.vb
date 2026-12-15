Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Interface IAccountingModuleControl
    Sub ApplyRoleAccess()
    Function ReloadAsync(ct As CancellationToken) As Task
    Sub CancelPendingRefresh()
End Interface

Public Class AccountingMainForm
    Private ReadOnly _username As String
    Private ReadOnly _role As UserRole
    Private ReadOnly _services As AccountingServices
    Private ReadOnly _healthMonitor As ConnectionHealthMonitor
    Private ReadOnly _idleMonitor As WinFormsIdleMonitor
    Private ReadOnly _onExitReason As Action(Of AccountingShellExitReason)
    Private ReadOnly _unlockPrompt As Func(Of Form, Boolean)
    Private ReadOnly _initialPreviewScreen As String
    Private ReadOnly _initialPreviewState As String
    Private _navButtons As New Dictionary(Of String, Button)(StringComparer.Ordinal)
    Private _notificationBell As NotificationBellControl

    Private _isOnline As Boolean = True
    Private _timeoutWarningOpen As Boolean
    Private _idleLockActive As Boolean
    Private _initialLoadTask As Task = Task.CompletedTask

    Friend ReadOnly Property InitialLoadTask As Task
        Get
            Return _initialLoadTask
        End Get
    End Property

    Friend Sub New(
        username As String,
        role As UserRole,
        Optional healthMonitor As ConnectionHealthMonitor = Nothing,
        Optional idleMonitor As WinFormsIdleMonitor = Nothing,
        Optional onExitReason As Action(Of AccountingShellExitReason) = Nothing,
        Optional services As AccountingServices = Nothing,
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
        _unlockPrompt = unlockPrompt
        _initialPreviewState = initialPreviewState

        lblShellTitle.Text = "VISTA Accounting"
        lblHeaderTitle.Text = "Accounting Workspace"
        lblUserBadge.Text = $"{username} ({role})"
        pnlOwnerBanner.Visible = False

        ApplyTheme()
        BuildNavigation()
        _notificationBell = AccountingShellHelper.AttachNotificationBell(
            tlpHeader,
            lblUserBadge,
            Async Function()
                If _services?.Notifications Is Nothing Then Return Array.Empty(Of NotificationItemDto)()
                Return Await _services.Notifications.GetNotificationsAsync()
            End Function,
            Async Sub(item)
                Await NavigateToAsync(item.TargetTabKey, item.TargetSubTabKey)
            End Sub)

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

        AddHandler Shown, Async Sub(s, e)
                                _initialLoadTask = HandleShownAsync()
                                Await _initialLoadTask
                            End Sub
    End Sub

    Private Async Function HandleShownAsync() As Task
        Dim startTab As String = If(String.IsNullOrWhiteSpace(_initialPreviewScreen), "Overview", _initialPreviewScreen)
        Await NavigateToAsync(startTab)
        If _services?.Notifications IsNot Nothing AndAlso _notificationBell IsNot Nothing Then
            Await _notificationBell.RefreshAsync()
            _notificationBell.StartAutoRefresh(60000, Function() Not IsDisposed AndAlso Visible AndAlso SessionContext.IsAuthenticated AndAlso Form.ActiveForm IsNot Nothing AndAlso Not AccountingShellHelper.HasOpenModalDialog(Me))
        End If
    End Function

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlSidebar.BackColor = UiThemePalette.Surface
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
        AccountingShellHelper.ConfigureContentHost(pnlContentHost)
        pnlSidebarFooter.BackColor = UiThemePalette.Surface
        VistaControlStyling.StyleSecondaryButton(btnSignOut, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub BuildNavigation()
        Dim built = AccountingShellHelper.BuildSidebarNavigation(pnlNavHost, AccountingShellHelper.CompositeNavItems, Function(key) NavigateToAsync(key))
        _navButtons = built.Buttons
    End Sub

    Private Async Function NavigateToAsync(screenKey As String, Optional subTabKey As String = Nothing) As Task
        lblHeaderTitle.Text = $"Accounting Workspace — {screenKey}"
        AccountingShellHelper.HighlightActiveNavButton(_navButtons, screenKey)

        Dim ctrl As UserControl = AccountingShellHelper.CreateCompositeScreenControl(
            screenKey,
            False,
            _services,
            Function() _isOnline,
            Async Function()
                If _notificationBell IsNot Nothing Then Await _notificationBell.RefreshAsync()
            End Function)
        AccountingShellHelper.HostUserControl(pnlContentHost, ctrl)

        Dim modCtrl As IAccountingModuleControl = TryCast(ctrl, IAccountingModuleControl)
        If modCtrl IsNot Nothing Then
            modCtrl.ApplyRoleAccess()
            If _services IsNot Nothing Then
                If Not String.IsNullOrWhiteSpace(subTabKey) Then
                    Await AccountingShellHelper.ApplySubTabNavigationAsync(ctrl, subTabKey)
                Else
                    Await modCtrl.ReloadAsync(CancellationToken.None)
                End If
            End If
        End If

#If DEBUG Then
        If Not String.IsNullOrWhiteSpace(_initialPreviewState) Then
            Dim salesCtrl As SalesSummaryControl = TryCast(ctrl, SalesSummaryControl)
            If salesCtrl IsNot Nothing Then salesCtrl.ApplyPreviewState(_initialPreviewState)
            Dim vatCtrl As VatReturnControl = TryCast(ctrl, VatReturnControl)
            If vatCtrl IsNot Nothing Then vatCtrl.ApplyPreviewState(_initialPreviewState)
        End If
#End If
    End Function

    Private Sub btnSignOut_Click(sender As Object, e As EventArgs) Handles btnSignOut.Click
        AccountingShellHelper.CancelActiveControlRefresh(pnlContentHost)
        AccountingShellHelper.CloseOwnedModalDialogs(Me)
        If _onExitReason IsNot Nothing Then _onExitReason.Invoke(AccountingShellExitReason.SignOut)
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
        If IsDisposed OrElse _timeoutWarningOpen OrElse _idleLockActive Then Return
        TriggerIdleLock()
    End Sub

    Private Sub TriggerIdleLock()
        If _idleLockActive OrElse IsDisposed Then Return
        _idleLockActive = True
        Try
            AccountingShellHelper.CancelActiveControlRefresh(pnlContentHost)
            Dim outcome = AccountingShellHelper.HandleIdleLock(Me, _username, _role, _idleMonitor, _unlockPrompt)
            Select Case outcome
                Case AccountingIdleLockOutcome.ResumeSameUser
                    lblUserBadge.Text = $"{_username} ({_role})"
                    stsConnection.Text = If(_isOnline, "Database: Online", "Database: Reconnecting...")
                    If _services IsNot Nothing Then
                        Dim reloadTask As Task = AccountingShellHelper.ReloadActiveControlAsync(pnlContentHost, Me)
                    End If
                Case AccountingIdleLockOutcome.SwitchUser
                    If _onExitReason IsNot Nothing Then _onExitReason.Invoke(AccountingShellExitReason.SwitchUser)
                    Close()
                Case AccountingIdleLockOutcome.SignOut
                    If _onExitReason IsNot Nothing Then _onExitReason.Invoke(AccountingShellExitReason.SignOut)
                    Close()
                Case Else
                    If _onExitReason IsNot Nothing Then _onExitReason.Invoke(AccountingShellExitReason.ExitApp)
                    Close()
            End Select
        Finally
            _idleLockActive = False
        End Try
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = Keys.F5 AndAlso _services IsNot Nothing Then
            RunF5RefreshAsync()
            Return True
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Private Async Sub RunF5RefreshAsync()
        Await AccountingShellHelper.ReloadActiveControlAsync(pnlContentHost, Me)
        If _notificationBell IsNot Nothing Then Await _notificationBell.RefreshAsync()
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        AccountingShellHelper.ClearContentHost(pnlContentHost)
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
