Option Strict On
Option Explicit On
Option Compare Binary

Imports System.IO
Imports System.Text.Json
Imports System.Windows.Forms
Imports VISTA.Inventory.Repositories
Imports VISTA.Inventory.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Module Program
    Private ReadOnly AllowedRoles As UserRole() = {
        UserRole.Manager,
        UserRole.Owner,
        UserRole.SuperAdmin,
        UserRole.InventoryClerk
    }

    <STAThread>
    Public Sub Main(args As String())
#If DEBUG Then
        Dim batchManifestPath As String = Preview.PreviewHarness.TryGetBatchManifestPath(args)
        If Not String.IsNullOrWhiteSpace(batchManifestPath) Then
            Application.SetHighDpiMode(HighDpiMode.DpiUnaware)
            Application.EnableVisualStyles()
            Application.SetCompatibleTextRenderingDefault(False)
            Application.SetDefaultFont(UiThemePalette.BodyFont)
            Environment.Exit(Preview.PreviewHarness.RunBatch(batchManifestPath))
            Return
        End If
#End If

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2)
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        Application.SetDefaultFont(UiThemePalette.BodyFont)

        Dim config = LoadConfiguration()
        If String.IsNullOrWhiteSpace(config.ConnectionString) OrElse String.IsNullOrWhiteSpace(config.AppName) Then
            Return
        End If

        Dim factory As New DbConnectionFactory(config.ConnectionString)
        Dim schemaResult As SchemaVerificationResult = SchemaVersionVerifier.VerifyAsync(factory).GetAwaiter().GetResult()
        If Not schemaResult.IsValid Then
            MessageBox.Show(
                schemaResult.Message,
                $"{config.AppName} — Schema Verification Failed",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)
            Environment.Exit(2)
            Return
        End If

        Dim authService As New AuthenticationService(factory)
        Dim txRunner As New MySqlInventoryTransactionRunner(factory)
        Dim catalogStore As New InventoryCatalogStore(factory)
        Dim operationsStore As New StockOperationsStore(factory)
        Dim analyticsStore As New InventoryAnalyticsStore(factory)
        Dim restockStore As New RestockRequestStore(factory)

        Dim expirySvc As New ExpiryTrackingService(txRunner, catalogStore, operationsStore)
        Dim dashSvc As New StockDashboardService(analyticsStore)
        Dim restockSvc As New RestockRequestService(txRunner, catalogStore, operationsStore, analyticsStore, restockStore)
        Dim services As New InventoryServices(
            New ProductCatalogService(txRunner, catalogStore, operationsStore),
            expirySvc,
            New ShrinkageService(txRunner, catalogStore, operationsStore),
            New InventoryAuditService(txRunner, catalogStore, operationsStore, analyticsStore),
            dashSvc,
            authService,
            New InventoryNotificationQueryService(dashSvc, expirySvc),
            restockSvc)

        RunSessionLoop(factory, authService, services, config.AppName)
    End Sub

    Private Sub RunSessionLoop(factory As DbConnectionFactory, authService As AuthenticationService, services As InventoryServices, appName As String)
        Dim pendingSwitch As Boolean = False

        While True
            If Not pendingSwitch Then
                SessionContext.ClearSession()
                Using login As New LoginForm(appName, authService, AllowedRoles)
                    If login.ShowDialog() <> DialogResult.OK OrElse Not SessionContext.IsAuthenticated Then
                        Exit While
                    End If
                End Using
            End If

            pendingSwitch = False
            Dim exitReason As ShellExitReason = ShellExitReason.ExitApp
            Dim unlockPrompt As Func(Of Form, Boolean) =
                Function(ownerForm As Form) As Boolean
                    Using unlockLogin As New LoginForm(appName, authService, AllowedRoles)
                        Return unlockLogin.ShowDialog(ownerForm) = DialogResult.OK AndAlso SessionContext.IsAuthenticated
                    End Using
                End Function

            Dim activeUserId As Integer? = SessionContext.CurrentUserId
            Dim activeUsername As String = SessionContext.CurrentUsername
            Dim activeRole As UserRole = SessionContext.CurrentRole

            Using healthMonitor As New ConnectionHealthMonitor(factory),
                  idleMonitor As New WinFormsIdleMonitor()

                Using shell As Form = CreateRoleShell(
                    activeUsername,
                    activeRole,
                    healthMonitor,
                    idleMonitor,
                    Sub(reason As ShellExitReason) exitReason = reason,
                    services,
                    unlockPrompt)

                    healthMonitor.AttachSyncControl(shell)
                    healthMonitor.Start()
                    idleMonitor.Start()
                    Application.Run(shell)
                End Using
            End Using

            Try
                Using cts As New System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(2))
                    ActivityLogWriter.WriteAutocommitAsync(
                        factory,
                        New ActivityLogEntry() With {
                            .SourceApp = "VISTA.Inventory",
                            .UserId = activeUserId,
                            .Username = activeUsername,
                            .UserRole = CInt(activeRole),
                            .ActionType = ActivityActionTypes.LOGOUT,
                            .EntityType = "Sys_UserAccounts",
                            .EntityId = If(activeUserId.HasValue, activeUserId.Value.ToString(), Nothing),
                            .Summary = $"Session ended ({exitReason}).",
                            .OccurredAtUtc = ManilaBusinessClock.UtcNow(),
                            .IsSuccess = True
                        },
                        cts.Token).GetAwaiter().GetResult()
                End Using
            Catch
                ' Best-effort logout audit; never block app exit or sign-out
            End Try

            Select Case exitReason
                Case ShellExitReason.SwitchUser
                    pendingSwitch = True
                Case ShellExitReason.SignOut
                    SessionContext.ClearSession()
                    pendingSwitch = False
                Case Else
                    SessionContext.ClearSession()
                    Exit While
            End Select
        End While

        SessionContext.ClearSession()
    End Sub

    Private Function CreateRoleShell(
        username As String,
        role As UserRole,
        healthMonitor As ConnectionHealthMonitor,
        idleMonitor As WinFormsIdleMonitor,
        onExitReason As Action(Of ShellExitReason),
        services As InventoryServices,
        unlockPrompt As Func(Of Form, Boolean)) As Form

        Select Case role
            Case UserRole.Owner
                Return New InventoryOwnerShellForm(username, role, healthMonitor, idleMonitor, onExitReason, services, unlockPrompt)
            Case UserRole.Manager, UserRole.SuperAdmin
                Return New InventoryManagerShellForm(username, role, healthMonitor, idleMonitor, onExitReason, services, unlockPrompt)
            Case Else
                Return New InventoryMainForm(username, role, healthMonitor, idleMonitor, onExitReason, services, Nothing, unlockPrompt)
        End Select
    End Function

    Private Function LoadConfiguration() As (ConnectionString As String, AppName As String)
        Dim configPath As String = Path.Combine(AppContext.BaseDirectory, "appsettings.json")
        If Not File.Exists(configPath) Then
            MessageBox.Show(
                $"Missing configuration file: {configPath}{Environment.NewLine}Copy appsettings.Example.json to appsettings.json and configure ConnectionStrings:VistaCentral and VistaApp:AppName.",
                "VISTA.Inventory — Configuration Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)
            Return (String.Empty, String.Empty)
        End If

        Try
            Using doc As JsonDocument = JsonDocument.Parse(File.ReadAllText(configPath))
                Dim connSection As JsonElement
                Dim connProp As JsonElement
                Dim appSection As JsonElement
                Dim appNameProp As JsonElement

                Dim connStr As String = String.Empty
                Dim appName As String = String.Empty

                If doc.RootElement.TryGetProperty("ConnectionStrings", connSection) AndAlso
                   connSection.TryGetProperty("VistaCentral", connProp) Then
                    connStr = If(connProp.GetString(), String.Empty)
                End If
                If doc.RootElement.TryGetProperty("VistaApp", appSection) AndAlso
                   appSection.TryGetProperty("AppName", appNameProp) Then
                    appName = If(appNameProp.GetString(), String.Empty)
                End If

                If String.IsNullOrWhiteSpace(connStr) OrElse String.IsNullOrWhiteSpace(appName) Then
                    MessageBox.Show(
                        "ConnectionStrings:VistaCentral and VistaApp:AppName are required in appsettings.json.",
                        "VISTA.Inventory — Configuration Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error)
                    Return (String.Empty, String.Empty)
                End If

                Return (connStr, appName)
            End Using
        Catch ex As Exception
            MessageBox.Show(
                $"Invalid appsettings.json: {ex.Message}",
                "VISTA.Inventory — Configuration Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)
            Return (String.Empty, String.Empty)
        End Try
    End Function
End Module
