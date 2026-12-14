Option Strict On
Option Explicit On
Option Compare Binary

Imports System.IO
Imports System.Text.Json
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Repositories
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Module Program
    Private ReadOnly AllowedRoles As UserRole() = {
        UserRole.Manager,
        UserRole.Owner,
        UserRole.SuperAdmin,
        UserRole.Accountant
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
        Dim txRunner As New MySqlAccountingTransactionRunner(factory)
        Dim ledgerStore As New LedgerAndPeriodStore(factory)
        Dim vatStore As New VatReportingStore(factory)
        Dim auditStore As New TamperAuditStore(factory)
        Dim userStore As New UserAdministrationStore(factory)
        Dim glStore As New GeneralLedgerStore(factory)
        Dim activityLogStore As New ActivityLogStore(factory)
        Dim backupExecutor As New DatabaseBackupExecutor(factory)

        Dim dashboardSvc As New FinancialDashboardService(ledgerStore, vatStore, glStore)
        Dim statementsSvc As New FinancialStatementsService(glStore)
        Dim services As New AccountingServices(
            dashboardSvc,
            New IncomeStatementService(txRunner, ledgerStore, glStore),
            New VatReportingService(txRunner, vatStore, glStore),
            New ReceiptChainAuditService(auditStore),
            New UserAdministrationService(userStore),
            New GeneralLedgerService(txRunner, glStore),
            statementsSvc,
            New AccountingNotificationQueryService(dashboardSvc, statementsSvc),
            New AccountingVatSettingsService(txRunner, ledgerStore, vatStore),
            New ActivityLogQueryService(activityLogStore),
            New DatabaseBackupService(backupExecutor, activityLogStore))

        RunSessionLoop(factory, authService, services, config.AppName)
    End Sub

    Private Sub RunSessionLoop(factory As DbConnectionFactory, authService As AuthenticationService, services As AccountingServices, appName As String)
        Dim pendingSwitch As Boolean = False

        While True
            If Not pendingSwitch Then
                SessionContext.ClearSession()
                Using login As New LoginForm(appName, authService, AllowedRoles)
                    If login.ShowDialog() <> DialogResult.OK OrElse Not AccountingRoleGuard.IsPermittedAccountingSession() Then
                        Exit While
                    End If
                End Using
            End If

            pendingSwitch = False
            Dim exitReason As AccountingShellExitReason = AccountingShellExitReason.ExitApp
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
                    Sub(reason As AccountingShellExitReason) exitReason = reason,
                    services,
                    unlockPrompt)

                    healthMonitor.AttachSyncControl(shell)
                    healthMonitor.Start()
                    idleMonitor.Start()
                    Application.Run(shell)
                End Using
            End Using

            Using logoutCts As New CancellationTokenSource(TimeSpan.FromSeconds(2))
                ActivityLogWriter.WriteAutocommitAsync(
                    factory,
                    New ActivityLogEntry() With {
                        .SourceApp = "VISTA.Accounting",
                        .UserId = activeUserId,
                        .Username = activeUsername,
                        .UserRole = CInt(activeRole),
                        .ActionType = ActivityActionTypes.LOGOUT,
                        .Summary = $"Session ended ({exitReason}).",
                        .OccurredAtUtc = ManilaBusinessClock.UtcNow(),
                        .IsSuccess = True
                    },
                    logoutCts.Token).GetAwaiter().GetResult()
            End Using

            Select Case exitReason
                Case AccountingShellExitReason.SwitchUser
                    pendingSwitch = True
                Case AccountingShellExitReason.SignOut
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
        onExitReason As Action(Of AccountingShellExitReason),
        services As AccountingServices,
        unlockPrompt As Func(Of Form, Boolean)) As Form

        Select Case role
            Case UserRole.Owner
                Return New AccountingOwnerShellForm(username, role, healthMonitor, idleMonitor, onExitReason, services, Nothing, unlockPrompt)
            Case UserRole.SuperAdmin
                Return New AccountingSuperAdminShellForm(username, role, healthMonitor, idleMonitor, onExitReason, services, Nothing, unlockPrompt)
            Case UserRole.Manager
                Return New AccountingManagerShellForm(username, role, healthMonitor, idleMonitor, onExitReason, services, Nothing, unlockPrompt)
            Case Else
                Return New AccountingMainForm(username, role, healthMonitor, idleMonitor, onExitReason, services, Nothing, unlockPrompt)
        End Select
    End Function

    Private Function LoadConfiguration() As (ConnectionString As String, AppName As String)
        Dim configPath As String = Path.Combine(AppContext.BaseDirectory, "appsettings.json")
        If Not File.Exists(configPath) Then
            MessageBox.Show(
                $"Missing configuration file: {configPath}{Environment.NewLine}Copy appsettings.Example.json to appsettings.json and configure ConnectionStrings:VistaCentral and VistaApp:AppName.",
                "VISTA.Accounting — Configuration Error",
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
                        "VISTA.Accounting — Configuration Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error)
                    Return (String.Empty, String.Empty)
                End If

                Return (connStr, appName)
            End Using
        Catch ex As Exception
            MessageBox.Show(
                $"Invalid appsettings.json: {ex.Message}",
                "VISTA.Accounting — Configuration Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)
            Return (String.Empty, String.Empty)
        End Try
    End Function
End Module
