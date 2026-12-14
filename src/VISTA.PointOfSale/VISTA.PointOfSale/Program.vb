Option Strict On
Option Explicit On
Option Compare Binary

Imports System.IO
Imports System.Text.Json
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Printing
Imports VISTA.PointOfSale.Repositories
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Module Program
    Private ReadOnly AllowedRoles As UserRole() = {
        UserRole.Manager,
        UserRole.Owner,
        UserRole.SuperAdmin,
        UserRole.Cashier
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
        If String.IsNullOrWhiteSpace(config.ConnectionString) OrElse
           String.IsNullOrWhiteSpace(config.AppName) OrElse
           String.IsNullOrWhiteSpace(config.TerminalId) Then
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
        Dim txRunner As New MySqlPosTransactionRunner(factory)
        Dim catalogStore As New PosCatalogAndSalesStore(factory)
        Dim creditStore As New PosCreditStore(factory)
        Dim receiptStore As New PosReceiptAndVatStore(factory)
        Dim shiftAndIntentStore As New PosShiftAndPaymentIntentStore(factory)

        Using gatewayClient As New XenditGatewayClient(config.GatewayOptions)
            Dim checkoutService As New CheckoutService(txRunner, catalogStore, creditStore, receiptStore, shiftAndIntentStore, shiftAndIntentStore)
            Dim voidService As New VoidTransactionService(txRunner, catalogStore, creditStore, shiftAndIntentStore, shiftAndIntentStore, gatewayClient)
            Dim paymentIntentService As New PaymentIntentService(
                txRunner,
                shiftAndIntentStore,
                shiftAndIntentStore,
                catalogStore,
                receiptStore,
                checkoutService,
                voidService,
                gatewayClient)

            Dim creditService As New CreditManagementService(txRunner, creditStore, catalogStore, shiftAndIntentStore)
            Dim shiftService As New CashierShiftService(txRunner, shiftAndIntentStore, catalogStore, shiftAndIntentStore)
            Dim services As New PosServices(
                config.TerminalId,
                checkoutService,
                creditService,
                New SalesReturnService(txRunner, catalogStore, creditStore, shiftAndIntentStore, shiftAndIntentStore),
                voidService,
                New ReceiptIntegrityService(receiptStore),
                New DailySummaryService(catalogStore),
                New VatSettingsService(txRunner, catalogStore, receiptStore),
                shiftService,
                authService,
                New WinFormsReceiptPrinter(),
                paymentIntentService,
                New PosNotificationQueryService(config.TerminalId, shiftService, paymentIntentService, creditService))

            RunSessionLoop(factory, authService, services, config.AppName)
        End Using
    End Sub

    Private Sub RunSessionLoop(factory As DbConnectionFactory, authService As AuthenticationService, services As PosServices, appName As String)
        Dim pendingSwitch As Boolean = False

        While True
            If Not pendingSwitch Then
                SessionContext.ClearSession()
                Using login As New LoginForm($"{appName} ({services.TerminalId})", authService, AllowedRoles)
                    If login.ShowDialog() <> DialogResult.OK OrElse Not LoginForm.EnforcePosRoleGate() Then
                        Exit While
                    End If
                End Using
            End If

            pendingSwitch = False
            Dim exitReason As PosShellExitReason = PosShellExitReason.ExitApp
            Dim unlockPrompt As Func(Of Form, Boolean) =
                Function(ownerForm As Form) As Boolean
                    Using unlockLogin As New LoginForm($"{appName} ({services.TerminalId})", authService, AllowedRoles)
                        Return unlockLogin.ShowDialog(ownerForm) = DialogResult.OK AndAlso SessionContext.IsAuthenticated
                    End Using
                End Function

            Using healthMonitor As New ConnectionHealthMonitor(factory),
                  idleMonitor As New WinFormsIdleMonitor()

                Dim activeUsername As String = SessionContext.CurrentUsername
                Dim activeRole As UserRole = SessionContext.CurrentRole

                Using shell As Form = CreateRoleShell(
                    activeUsername,
                    activeRole,
                    healthMonitor,
                    idleMonitor,
                    Sub(reason As PosShellExitReason) exitReason = reason,
                    services,
                    unlockPrompt)

                    healthMonitor.AttachSyncControl(shell)
                    healthMonitor.Start()
                    idleMonitor.Start()
                    Application.Run(shell)
                End Using
            End Using

            If exitReason <> PosShellExitReason.SwitchUser AndAlso SessionContext.IsAuthenticated Then
                Try
                    Using cts As New System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(2))
                        ActivityLogWriter.WriteAutocommitAsync(
                            factory,
                            New ActivityLogEntry() With {
                                .SourceApp = "VISTA.PointOfSale",
                                .UserId = SessionContext.CurrentUserId,
                                .Username = SessionContext.CurrentUsername,
                                .UserRole = CInt(SessionContext.CurrentRole),
                                .ActionType = ActivityActionTypes.LOGOUT,
                                .EntityType = "Sys_UserAccounts",
                                .EntityId = SessionContext.CurrentUserId.ToString(),
                                .Summary = $"User '{SessionContext.CurrentUsername}' signed out ({exitReason}).",
                                .IsSuccess = True
                            },
                            cts.Token).GetAwaiter().GetResult()
                    End Using
                Catch
                    ' Best-effort logout audit; never block app exit or sign-out
                End Try
            End If

            Select Case exitReason
                Case PosShellExitReason.SwitchUser
                    pendingSwitch = True
                Case PosShellExitReason.SignOut
                    pendingSwitch = False
                Case Else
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
        onExitReason As Action(Of PosShellExitReason),
        services As PosServices,
        unlockPrompt As Func(Of Form, Boolean)) As Form

        Select Case role
            Case UserRole.Owner
                Return New PosOwnerShellForm(username, role, healthMonitor, idleMonitor, onExitReason, services, Nothing, unlockPrompt)
            Case UserRole.Manager, UserRole.SuperAdmin
                Return New PosManagerShellForm(username, role, healthMonitor, idleMonitor, onExitReason, services, Nothing, unlockPrompt)
            Case Else
                Return New PosMainForm(username, role, healthMonitor, idleMonitor, onExitReason, services, Nothing, unlockPrompt)
        End Select
    End Function

    Private Function LoadConfiguration() As (ConnectionString As String, AppName As String, TerminalId As String, GatewayOptions As PaymentGatewayOptions)
        Dim configPath As String = Path.Combine(AppContext.BaseDirectory, "appsettings.json")
        If Not File.Exists(configPath) Then
            MessageBox.Show(
                $"Missing configuration file: {configPath}{Environment.NewLine}Copy appsettings.Example.json to appsettings.json and configure ConnectionStrings:VistaCentral, VistaApp:AppName, and VistaApp:TerminalId.",
                "VISTA.PointOfSale — Configuration Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)
            Return (String.Empty, String.Empty, String.Empty, New PaymentGatewayOptions())
        End If

        Try
            Using doc As JsonDocument = JsonDocument.Parse(File.ReadAllText(configPath))
                Dim connSection As JsonElement
                Dim connProp As JsonElement
                Dim appSection As JsonElement
                Dim appNameProp As JsonElement
                Dim terminalProp As JsonElement
                Dim gwSection As JsonElement

                Dim connStr As String = String.Empty
                Dim appName As String = String.Empty
                Dim termId As String = String.Empty
                Dim gwOptions As New PaymentGatewayOptions()

                If doc.RootElement.TryGetProperty("ConnectionStrings", connSection) AndAlso
                   connSection.TryGetProperty("VistaCentral", connProp) Then
                    connStr = If(connProp.GetString(), String.Empty).Trim()
                End If
                If doc.RootElement.TryGetProperty("VistaApp", appSection) Then
                    If appSection.TryGetProperty("AppName", appNameProp) Then
                        appName = If(appNameProp.GetString(), String.Empty).Trim()
                    End If
                    If appSection.TryGetProperty("TerminalId", terminalProp) Then
                        termId = If(terminalProp.GetString(), String.Empty).Trim()
                    End If
                End If
                If doc.RootElement.TryGetProperty("PaymentGateway", gwSection) AndAlso gwSection.ValueKind = JsonValueKind.Object Then
                    Dim prop As JsonElement
                    If gwSection.TryGetProperty("Provider", prop) AndAlso prop.ValueKind = JsonValueKind.String Then
                        Dim prov As String = If(prop.GetString(), String.Empty).Trim()
                        If Not String.IsNullOrEmpty(prov) Then gwOptions.Provider = prov
                    End If
                    If gwSection.TryGetProperty("SecretKey", prop) AndAlso prop.ValueKind = JsonValueKind.String Then
                        gwOptions.SecretKey = If(prop.GetString(), String.Empty).Trim()
                    End If
                    If gwSection.TryGetProperty("BaseUrl", prop) AndAlso prop.ValueKind = JsonValueKind.String Then
                        Dim url As String = If(prop.GetString(), String.Empty).Trim()
                        If Not String.IsNullOrEmpty(url) Then gwOptions.BaseUrl = url
                    End If
                End If

                If String.IsNullOrWhiteSpace(connStr) OrElse String.IsNullOrWhiteSpace(appName) OrElse String.IsNullOrWhiteSpace(termId) OrElse termId.Length > 32 Then
                    MessageBox.Show(
                        "ConnectionStrings:VistaCentral, VistaApp:AppName, and VistaApp:TerminalId (1..32 chars) are required in appsettings.json.",
                        "VISTA.PointOfSale — Configuration Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error)
                    Return (String.Empty, String.Empty, String.Empty, New PaymentGatewayOptions())
                End If

                Return (connStr, appName, termId, gwOptions)
            End Using
        Catch ex As Exception
            MessageBox.Show(
                $"Invalid appsettings.json: {ex.Message}",
                "VISTA.PointOfSale — Configuration Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error)
            Return (String.Empty, String.Empty, String.Empty, New PaymentGatewayOptions())
        End Try
    End Function
End Module
