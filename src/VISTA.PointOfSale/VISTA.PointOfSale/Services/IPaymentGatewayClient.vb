Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.PointOfSale.Domain

Namespace Services
    ''' <summary>
    ''' Abstraction over external e-wallet / QRPh payment gateway REST operations.
    ''' </summary>
    Public Interface IPaymentGatewayClient
        ReadOnly Property ProviderName As String
        ReadOnly Property IsConfigured As Boolean

        Function CreateCheckoutSessionAsync(
            amount As Decimal,
            description As String,
            paymentMethodTypes As IReadOnlyList(Of String),
            referenceNumber As String,
            Optional ct As CancellationToken = Nothing) As Task(Of GatewaySessionResult)

        Function GetSessionStatusAsync(
            sessionId As String,
            Optional ct As CancellationToken = Nothing) As Task(Of GatewaySessionStatusResult)

        Function ExpireSessionAsync(
            sessionId As String,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean)

        Function CreateRefundAsync(
            paymentId As String,
            amount As Decimal,
            reason As String,
            idempotencyKey As String,
            Optional ct As CancellationToken = Nothing) As Task(Of GatewayRefundResult)

        Function GetRefundStatusAsync(
            refundId As String,
            Optional ct As CancellationToken = Nothing) As Task(Of GatewayRefundResult)
    End Interface
End Namespace
