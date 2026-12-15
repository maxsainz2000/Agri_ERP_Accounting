Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class PosManagerShellForm
    Private Shared ReadOnly NavItems As (Key As String, ButtonName As String)() = {
        ("Counter Checkout", "btnNavCounterCheckout"),
        ("Shifts (X/Z)", "btnNavShifts"),
        ("Transactions", "btnNavTransactions"),
        ("Utang (Credit)", "btnNavUtang")
    }

    Private ReadOnly _username As String
    Private ReadOnly _role As UserRole
    Private ReadOnly _services As PosServices
    Private ReadOnly _healthMonitor As ConnectionHealthMonitor
    Private ReadOnly _idleMonitor As WinFormsIdleMonitor
    Private ReadOnly _onExitReason As Action(Of PosShellExitReason)
    Private ReadOnly _unlockPrompt As Func(Of Form, Boolean)
    Private ReadOnly _initialPreviewScreen As String
    Private ReadOnly _previewState As String
    Private _navButtons As IReadOnlyDictionary(Of String, Button) = New Dictionary(Of String, Button)(StringComparer.Ordinal)

    Private _cachedSalesCart As SalesCartControl
    Private _bell As NotificationBellControl
    Private _btnVatSettings As Button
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
        Optional onExitReason As Action(Of PosShellExitReason) = Nothing,
        Optional services As PosServices = Nothing,
        Optional initialPreviewScreen As String = Nothing,
        Optional unlockPrompt As Func(Of Form, Boolean) = Nothing,
        Optional previewState As String = Nothing)

        InitializeComponent()
        _username = username
        _role = role
        _services = services
        _healthMonitor = healthMonitor
        _idleMonitor = idleMonitor
        _onExitReason = onExitReason
        _initialPreviewScreen = initialPreviewScreen
        _unlockPrompt = unlockPrompt
        _previewState = previewState

        Dim termId As String = If(services IsNot Nothing, services.TerminalId, "POS-01")
        lblShellTitle.Text = $"VISTA POS ({termId})"
        lblHeaderTitle.Text = "POS Manager"
        lblUserBadge.Text = $"{username} ({role})"
        stsTerminal.Text = $"Terminal: {termId}"
        pnlOwnerBanner.Visible = False

        ApplyTheme()
        BuildNavigation()
        _btnVatSettings = New Button() With {
            .Name = "btnTopVatSettings",
            .Text = "VAT Settings",
            .Size = New Size(VistaDpiHelper.ScalePx(116, Me), VistaDpiHelper.ScalePx(30, Me))
        }
        VistaControlStyling.StyleSecondaryButton(_btnVatSettings, UiDensityProfile.ErpOperational)
        AddHandler _btnVatSettings.Click, AddressOf OnOpenVatSettingsClick
        _bell = PosShellHelper.AttachNotificationBell(
            tlpHeader,
            lblUserBadge,
            Async Function()
                If _services?.Notifications Is Nothing Then Return Array.Empty(Of NotificationItemDto)()
                Return Await _services.Notifications.GetNotificationsAsync()
            End Function,
            AddressOf OnNotificationNavigate,
            _btnVatSettings)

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
        If Not String.IsNullOrWhiteSpace(_initialPreviewScreen) AndAlso _services IsNot Nothing Then
            Await ShowPreviewScreenAsync(_initialPreviewScreen)
        ElseIf _services IsNot Nothing Then
            Try
                Await _services.PaymentIntent.ReconcileTerminalIntentsAsync(_services.TerminalId)
            Catch
            End Try
            Await NavigateToAsync("Counter Checkout")
            If _bell IsNot Nothing Then
                Await _bell.RefreshAsync()
                _bell.StartAutoRefresh(60000, Function() Not IsDisposed AndAlso Visible AndAlso SessionContext.IsAuthenticated AndAlso Form.ActiveForm IsNot Nothing AndAlso Not PosShellHelper.HasOpenModalDialog(Me))
            End If
        Else
            ShowPreviewScreen(If(String.IsNullOrWhiteSpace(_initialPreviewScreen), "Counter Checkout", _initialPreviewScreen))
        End If
    End Function

    Friend Async Function ShowPreviewScreenAsync(screenKey As String) As Task
        Await NavigateToAsync(screenKey)
        If (String.Equals(screenKey, "Counter Checkout", StringComparison.Ordinal) OrElse String.Equals(screenKey, "Sales Cart", StringComparison.Ordinal)) AndAlso _cachedSalesCart IsNot Nothing Then
            _cachedSalesCart.SeedPreviewCart()
        End If
#If DEBUG Then
        If Not String.IsNullOrWhiteSpace(_previewState) Then
            For Each ctrl As Control In pnlContentHost.Controls
                Dim hist As TransactionHistoryControl = TryCast(ctrl, TransactionHistoryControl)
                If hist IsNot Nothing Then hist.ApplyPreviewState(_previewState)
                Dim cred As CreditManagementControl = TryCast(ctrl, CreditManagementControl)
                If cred IsNot Nothing Then cred.ApplyPreviewState(_previewState)
                Dim shiftCtrl As ShiftManagementControl = TryCast(ctrl, ShiftManagementControl)
                If shiftCtrl IsNot Nothing Then
                    Await shiftCtrl.SelectSubTabAsync("Daily Sales Summary")
                    If String.Equals(_previewState, "references", StringComparison.OrdinalIgnoreCase) Then
                        shiftCtrl.SelectDailySummaryReferencesTab()
                    End If
                End If
            Next
        End If
#End If
    End Function

    Friend Sub ShowPreviewScreen(screenKey As String)
        Dim created = CreateScreenControl(screenKey, True)
        PosShellHelper.HostUserControl(pnlContentHost, created.Control, _cachedSalesCart)
        lblHeaderTitle.Text = $"POS Manager — {screenKey}"
        PosShellHelper.HighlightActiveNavButton(_navButtons, screenKey)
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
        PosShellHelper.ConfigureContentHost(pnlContentHost)
        VistaControlStyling.StyleSecondaryButton(btnSignOut, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub BuildNavigation()
        Dim nav = PosShellHelper.BuildSidebarNavigation(pnlNavHost, NavItems, AddressOf NavigateToAsync)
        _navButtons = nav.Buttons
    End Sub

    Private Function CreateScreenControl(screenKey As String, isPreview As Boolean) As (Control As UserControl, RefreshAction As Func(Of Task))
        Dim termId As String = If(_services IsNot Nothing, _services.TerminalId, "POS-01")
        Select Case screenKey
            Case "Counter Checkout", "Sales Cart"
                If _cachedSalesCart Is Nothing Then
                    _cachedSalesCart = New SalesCartControl(
                        _services?.Checkout,
                        _services?.Credit,
                        _services?.VatSettings,
                        _services?.ReceiptIntegrity,
                        _services?.Printer,
                        termId,
                        _services?.CashierShift,
                        _services?.PaymentIntent,
                        _services?.Auth)
                    AddHandler _cachedSalesCart.DataMutated, Async Sub(s, ev) If _bell IsNot Nothing Then Await _bell.RefreshAsync()
                End If
                If isPreview Then _cachedSalesCart.SeedPreviewCart()
                Return (_cachedSalesCart, Function() _cachedSalesCart.RefreshDataAsync())
            Case "Shifts (X/Z)", "Daily Summary"
                Dim ctrl As New ShiftManagementControl(
                    _services?.CashierShift,
                    _services?.DailySummary,
                    _services?.VatSettings,
                    _services?.Auth,
                    termId,
                    False,
                    _services?.PaymentIntent)
                AddHandler ctrl.ShiftStateChanged, Async Sub(s, ev) If _bell IsNot Nothing Then Await _bell.RefreshAsync()
                If isPreview Then ctrl.LoadPreviewSampleData()
                Return (ctrl, Function() ctrl.RefreshDataAsync())
            Case "Transactions", "Transaction History"
                Dim ctrl As New TransactionHistoryControl(
                    _services?.Checkout,
                    _services?.ReceiptIntegrity,
                    _services?.SalesReturn,
                    _services?.VoidTransaction,
                    _services?.Auth,
                    _services?.Printer,
                    _role,
                    False,
                    _services?.PaymentIntent,
                    _services?.CashierShift,
                    termId,
                    _services?.VatSettings)
                AddHandler ctrl.DataMutated, Async Sub(s, ev) If _bell IsNot Nothing Then Await _bell.RefreshAsync()
                If isPreview Then ctrl.LoadPreviewSampleData()
                Return (ctrl, Function() ctrl.RefreshDataAsync())
            Case "Utang (Credit)", "Customer Utang"
                Dim ctrl As New CreditManagementControl(_services?.Credit, False, _services?.CashierShift, _services?.VatSettings, termId)
                AddHandler ctrl.DataMutated, Async Sub(s, ev) If _bell IsNot Nothing Then Await _bell.RefreshAsync()
                If isPreview Then ctrl.LoadPreviewSampleData()
                Return (ctrl, Function() ctrl.RefreshDataAsync())
            Case "VAT Settings"
                Dim ctrl As New VatSettingsControl(_services?.VatSettings)
                If isPreview Then ctrl.LoadPreviewSampleData()
                Return (ctrl, Function() ctrl.RefreshDataAsync())
            Case Else
                Throw New ArgumentException($"Unknown POS Manager screen '{screenKey}'.", NameOf(screenKey))
        End Select
    End Function

    Private Async Sub OnOpenVatSettingsClick(sender As Object, e As EventArgs)
        Using dlg As New Form()
            dlg.Text = "VAT & Official Receipt Settings"
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog
            dlg.MaximizeBox = False
            dlg.MinimizeBox = False
            dlg.StartPosition = FormStartPosition.CenterParent
            dlg.AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            dlg.AutoScaleMode = AutoScaleMode.Dpi
            dlg.ClientSize = New Size(780, 520)
            dlg.BackColor = UiThemePalette.Bg
            dlg.Padding = New Padding(12)
            Dim ctrl As New VatSettingsControl(_services?.VatSettings)
            ctrl.Dock = DockStyle.Fill
            dlg.Controls.Add(ctrl)
            If _services IsNot Nothing Then
                Await ctrl.RefreshDataAsync()
            Else
                ctrl.LoadPreviewSampleData()
            End If
            dlg.ShowDialog(Me)
        End Using
    End Sub

    Private Sub OnNotificationNavigate(item As NotificationItemDto)
        If item Is Nothing OrElse String.IsNullOrWhiteSpace(item.TargetTabKey) Then Return
        Dim t = NavigateToAsync(item.TargetTabKey, item.TargetSubTabKey)
    End Sub

    Private Async Function NavigateToAsync(screenKey As String, Optional subTabKey As String = Nothing) As Task
        lblHeaderTitle.Text = $"POS Manager — {screenKey}"
        PosShellHelper.HighlightActiveNavButton(_navButtons, screenKey)

        Dim isPreview As Boolean = (_services Is Nothing)
        Dim created = CreateScreenControl(screenKey, isPreview)
        Dim histCtrl As TransactionHistoryControl = TryCast(created.Control, TransactionHistoryControl)
        If histCtrl IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(subTabKey) Then
            histCtrl.SelectSubTab(subTabKey)
        End If
        Dim shiftCtrl As ShiftManagementControl = TryCast(created.Control, ShiftManagementControl)
        If shiftCtrl IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(subTabKey) Then
            Await shiftCtrl.SelectSubTabAsync(subTabKey)
        End If
        Dim credCtrl As CreditManagementControl = TryCast(created.Control, CreditManagementControl)
        If credCtrl IsNot Nothing AndAlso String.Equals(subTabKey, "Aging", StringComparison.OrdinalIgnoreCase) Then
            credCtrl.ApplyFilterPreset("Overdue")
        End If
        PosShellHelper.HostUserControl(pnlContentHost, created.Control, _cachedSalesCart)
        If Not isPreview Then
            Try
                Await created.RefreshAction()
            Catch ex As Exception
                UiPreviewContext.ShowWarning(Me, ex.Message, "VISTA Point of Sale")
            End Try
        End If
    End Function

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = Keys.F5 AndAlso _services IsNot Nothing AndAlso Not PosShellHelper.HasOpenModalDialog(Me) Then
            RunF5RefreshAsync()
            Return True
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Private Async Sub RunF5RefreshAsync()
        Try
            If _bell IsNot Nothing Then Await _bell.RefreshAsync()
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "VISTA Point of Sale")
        End Try
    End Sub

    Private Sub btnSignOut_Click(sender As Object, e As EventArgs) Handles btnSignOut.Click
        PosShellHelper.CancelActiveControlRefresh(pnlContentHost)
        PosShellHelper.CloseOwnedModalDialogs(Me)
        If _onExitReason IsNot Nothing Then _onExitReason.Invoke(PosShellExitReason.SignOut)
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
            PosShellHelper.CancelActiveControlRefresh(pnlContentHost)
            Dim outcome As PosIdleLockOutcome = PosShellHelper.HandleIdleLock(Me, _username, _role, _idleMonitor, _unlockPrompt)
            Select Case outcome
                Case PosIdleLockOutcome.ResumeSameUser
                    lblUserBadge.Text = $"{_username} ({_role})"
                    stsConnection.Text = If(_isOnline, "Database: Online", "Database: Reconnecting...")
                Case PosIdleLockOutcome.SwitchUser
                    If _onExitReason IsNot Nothing Then _onExitReason.Invoke(PosShellExitReason.SwitchUser)
                    Close()
                Case PosIdleLockOutcome.SignOut
                    If _onExitReason IsNot Nothing Then _onExitReason.Invoke(PosShellExitReason.SignOut)
                    Close()
                Case Else
                    If _onExitReason IsNot Nothing Then _onExitReason.Invoke(PosShellExitReason.ExitApp)
                    Close()
            End Select
        Finally
            _idleLockActive = False
        End Try
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        PosShellHelper.HostUserControl(pnlContentHost, New UserControl(), Nothing)
        If _cachedSalesCart IsNot Nothing AndAlso Not _cachedSalesCart.IsDisposed Then
            _cachedSalesCart.Dispose()
            _cachedSalesCart = Nothing
        End If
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
