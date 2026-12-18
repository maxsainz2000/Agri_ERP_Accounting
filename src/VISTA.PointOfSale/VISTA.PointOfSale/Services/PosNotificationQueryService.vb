Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.PointOfSale.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.UI

Namespace Services
    Public NotInheritable Class PosNotificationQueryService
        Private ReadOnly _terminalId As String
        Private ReadOnly _shiftService As CashierShiftService
        Private ReadOnly _paymentIntentService As PaymentIntentService
        Private ReadOnly _creditService As CreditManagementService

        Public Sub New(
            terminalId As String,
            shiftService As CashierShiftService,
            paymentIntentService As PaymentIntentService,
            creditService As CreditManagementService)

            If String.IsNullOrWhiteSpace(terminalId) Then Throw New ArgumentException("TerminalId is required.", NameOf(terminalId))
            If shiftService Is Nothing Then Throw New ArgumentNullException(NameOf(shiftService))
            If paymentIntentService Is Nothing Then Throw New ArgumentNullException(NameOf(paymentIntentService))
            If creditService Is Nothing Then Throw New ArgumentNullException(NameOf(creditService))

            _terminalId = terminalId.Trim()
            _shiftService = shiftService
            _paymentIntentService = paymentIntentService
            _creditService = creditService
        End Sub

        Public Async Function GetNotificationsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of NotificationItemDto))
            Dim items As New List(Of NotificationItemDto)()
            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()

            Dim unresolved As IReadOnlyList(Of PaymentIntent) = Await _paymentIntentService.GetActiveOrUnresolvedIntentsAsync(
                _terminalId,
                Nothing,
                ct).ConfigureAwait(False)

            Dim unreconciledCount As Integer = unresolved.Where(
                Function(i) i.Status = PaymentIntentStatus.PaidUnreconciled OrElse
                            i.Status = PaymentIntentStatus.RefundingUnreconciled OrElse
                            i.Status = PaymentIntentStatus.RefundingVoid OrElse
                            i.Status = PaymentIntentStatus.Paid).Count()
            If unreconciledCount > 0 Then
                items.Add(New NotificationItemDto() With {
                    .Severity = NotificationSeverity.Critical,
                    .Title = "Unreconciled E-Wallet Intents",
                    .Detail = $"{unreconciledCount} e-wallet payment(s) require retry or refund reconciliation.",
                    .TargetTabKey = "Transactions",
                    .TargetSubTabKey = "Intents"
                })
            End If

            Dim stalePendingCount As Integer = unresolved.Where(Function(i) i.Status = PaymentIntentStatus.Pending AndAlso i.ExpiresAt <= nowUtc).Count()
            If stalePendingCount > 0 Then
                items.Add(New NotificationItemDto() With {
                    .Severity = NotificationSeverity.Warning,
                    .Title = "Expired Pending E-Wallet Intents",
                    .Detail = $"{stalePendingCount} expired pending intent(s) on {_terminalId} await expiry/override.",
                    .TargetTabKey = "Transactions",
                    .TargetSubTabKey = "Intents"
                })
            End If

            Dim openShift As CashierShift = Await _shiftService.GetOpenShiftAsync(_terminalId, ct).ConfigureAwait(False)
            If openShift Is Nothing Then
                items.Add(New NotificationItemDto() With {
                    .Severity = NotificationSeverity.Warning,
                    .Title = "No Open Cashier Shift",
                    .Detail = $"Open a shift on {_terminalId} before processing counter checkouts.",
                    .TargetTabKey = "Shifts (X/Z)",
                    .TargetSubTabKey = "Shifts"
                })
            ElseIf (nowUtc - openShift.OpenedAtUtc) > TimeSpan.FromHours(12) Then
                items.Add(New NotificationItemDto() With {
                    .Severity = NotificationSeverity.Warning,
                    .Title = $"Shift #{openShift.Id} Open > 12 Hours",
                    .Detail = "Run Z-Reading to close the active shift and reconcile drawer cash.",
                    .TargetTabKey = "Shifts (X/Z)",
                    .TargetSubTabKey = "Shifts"
                })
            End If

            Dim aging As ArAgingSummaryDto = Await _creditService.GetArAgingSummaryAsync(Nothing, ct).ConfigureAwait(False)
            If aging IsNot Nothing AndAlso aging.Rows IsNot Nothing Then
                Dim overdueAccounts As Integer = aging.Rows.Where(Function(r) r.AgeDays >= 30 AndAlso r.CurrentBalance > 0D).Count()
                If overdueAccounts > 0 Then
                    items.Add(New NotificationItemDto() With {
                        .Severity = NotificationSeverity.Warning,
                        .Title = "Overdue Customer Utang (>= 30d)",
                        .Detail = $"{overdueAccounts} credit account(s) have balances 30+ days past due.",
                        .TargetTabKey = "Utang (Credit)",
                        .TargetSubTabKey = "Aging"
                    })
                End If
            End If

            Return items.OrderByDescending(Function(i) CInt(i.Severity)).ToArray()
        End Function
    End Class
End Namespace
