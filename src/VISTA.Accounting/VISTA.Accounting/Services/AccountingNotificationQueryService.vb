Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Accounting.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.UI

Namespace Services
    Public NotInheritable Class AccountingNotificationQueryService
        Private ReadOnly _dashboardService As FinancialDashboardService
        Private ReadOnly _statementsService As FinancialStatementsService

        Public Sub New(
            dashboardService As FinancialDashboardService,
            statementsService As FinancialStatementsService)

            If dashboardService Is Nothing Then Throw New ArgumentNullException(NameOf(dashboardService))
            If statementsService Is Nothing Then Throw New ArgumentNullException(NameOf(statementsService))
            _dashboardService = dashboardService
            _statementsService = statementsService
        End Sub

        Public Async Function GetNotificationsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of NotificationItemDto))
            AccountingRoleGuard.AssertCanRead()

            Dim items As New List(Of NotificationItemDto)()
            Dim overview As FinancialOverviewDto = Await _dashboardService.GetFinancialOverviewAsync(ct).ConfigureAwait(False)
            If overview IsNot Nothing AndAlso overview.Alerts IsNot Nothing Then
                For Each alert As FinancialAlertDto In overview.Alerts
                    Dim target = MapTargetTabs(alert.Category)
                    items.Add(New NotificationItemDto() With {
                        .Severity = ParseSeverity(alert.Severity),
                        .Title = alert.Title,
                        .Detail = alert.Message,
                        .TargetTabKey = target.TabKey,
                        .TargetSubTabKey = target.SubTabKey
                    })
                Next
            End If

            Dim todayManila As Date = ManilaBusinessClock.TodayManila()
            Dim recon As SubLedgerReconciliationSummary = Await _statementsService.GetSubLedgerReconciliationAsync(
                ReportPeriodScope.Monthly,
                todayManila.Year,
                todayManila.Month,
                ct).ConfigureAwait(False)

            If recon IsNot Nothing AndAlso Not recon.IsReconciled Then
                Dim varianceCount As Integer = recon.Items.Where(Function(i) Not i.IsReconciled).Count()
                items.Add(New NotificationItemDto() With {
                    .Severity = NotificationSeverity.Critical,
                    .Title = "GL / Sub-Ledger Variance Detected",
                    .Detail = $"{varianceCount} reconciliation check(s) show variance for {recon.PeriodLabel}.",
                    .TargetTabKey = "Financial Statements",
                    .TargetSubTabKey = "Income Statement"
                })
            End If

            Dim tamperCount As Integer = Await _dashboardService.GetTamperIncidentCountAsync(ct).ConfigureAwait(False)
            If tamperCount > 0 Then
                items.Add(New NotificationItemDto() With {
                    .Severity = NotificationSeverity.Critical,
                    .Title = "Receipt Tamper Incident(s) Logged",
                    .Detail = $"{tamperCount} receipt integrity tamper event(s) recorded in audit log.",
                    .TargetTabKey = "Audit & Admin",
                    .TargetSubTabKey = "Tamper Audit"
                })
            End If

            Dim unclosedPriorCount As Integer = Await _dashboardService.GetUnclosedPriorMonthlyPeriodCountAsync(ct).ConfigureAwait(False)
            If unclosedPriorCount > 0 Then
                items.Add(New NotificationItemDto() With {
                    .Severity = NotificationSeverity.Warning,
                    .Title = "Unclosed Prior Financial Month(s)",
                    .Detail = $"{unclosedPriorCount} prior monthly period(s) remain open and should be reviewed for closing.",
                    .TargetTabKey = "Financial Statements",
                    .TargetSubTabKey = "Income Statement"
                })
            End If

            Return items.OrderByDescending(Function(i) CInt(i.Severity)).ToArray()
        End Function

        Private Shared Function ParseSeverity(raw As String) As NotificationSeverity
            Select Case If(raw, String.Empty).Trim().ToLowerInvariant()
                Case "critical", "danger", "high"
                    Return NotificationSeverity.Critical
                Case "warning", "warn", "medium"
                    Return NotificationSeverity.Warning
                Case Else
                    Return NotificationSeverity.Info
            End Select
        End Function

        Private Shared Function MapTargetTabs(category As String) As (TabKey As String, SubTabKey As String)
            Dim c As String = If(category, String.Empty).Trim().ToLowerInvariant()
            If c.Contains("ar") OrElse c.Contains("ap") OrElse c.Contains("receivable") OrElse c.Contains("payable") Then
                Return ("Financial Statements", "AR & AP Aging")
            End If
            If c.Contains("vat") OrElse c.Contains("tax") OrElse c.Contains("period") OrElse c.Contains("bir") Then
                Return ("BIR Tax & RELIEF", "BIR VAT Returns")
            End If
            If c.Contains("margin") OrElse c.Contains("loss") OrElse c.Contains("income") OrElse c.Contains("expense") OrElse c.Contains("shrinkage") Then
                Return ("Financial Statements", "Income Statement")
            End If
            Return ("Overview", String.Empty)
        End Function
    End Class
End Namespace
