Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Net
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Text
Imports System.Text.Json
Imports System.Threading
Imports VISTA.PointOfSale.Domain

Namespace Services
    ''' <summary>
    ''' Xendit REST API v2 Invoices &amp; Refunds client for GCASH, PAYMAYA, and QRPH.
    ''' Uses lazy SecretKey validation so POS startup succeeds when gateway credentials are absent.
    ''' </summary>
    Public NotInheritable Class XenditGatewayClient
        Implements IPaymentGatewayClient, IDisposable

        Private ReadOnly _options As PaymentGatewayOptions
        Private ReadOnly _httpClient As HttpClient
        Private ReadOnly _baseUrl As String
        Private ReadOnly _refundPollDelayMs As Integer

        Public Sub New(
            options As PaymentGatewayOptions,
            Optional messageHandler As HttpMessageHandler = Nothing,
            Optional refundPollDelayMs As Integer = 1000)

            _options = If(options, New PaymentGatewayOptions())
            Dim rawBase As String = If(String.IsNullOrWhiteSpace(_options.BaseUrl), "https://api.xendit.co", _options.BaseUrl.Trim())
            _baseUrl = rawBase.TrimEnd("/"c)
            _refundPollDelayMs = Math.Max(0, refundPollDelayMs)

            _httpClient = If(
                messageHandler IsNot Nothing,
                New HttpClient(messageHandler, disposeHandler:=False),
                New HttpClient())

            Dim timeoutSec As Integer = If(_options.RequestTimeoutSeconds > 0, _options.RequestTimeoutSeconds, 15)
            _httpClient.Timeout = TimeSpan.FromSeconds(timeoutSec)
        End Sub

        Public ReadOnly Property ProviderName As String Implements IPaymentGatewayClient.ProviderName
            Get
                Return If(String.IsNullOrWhiteSpace(_options.Provider), "Xendit", _options.Provider.Trim())
            End Get
        End Property

        Public ReadOnly Property IsConfigured As Boolean Implements IPaymentGatewayClient.IsConfigured
            Get
                Return _options.IsConfigured
            End Get
        End Property

        Public Async Function CreateCheckoutSessionAsync(
            amount As Decimal,
            description As String,
            paymentMethodTypes As IReadOnlyList(Of String),
            referenceNumber As String,
            Optional ct As CancellationToken = Nothing) As Task(Of GatewaySessionResult) Implements IPaymentGatewayClient.CreateCheckoutSessionAsync

            AssertConfigured()
            If amount <= 0D Then
                Throw New ArgumentOutOfRangeException(NameOf(amount), "Gateway invoice amount must be greater than zero.")
            End If
            If String.IsNullOrWhiteSpace(referenceNumber) Then
                Throw New ArgumentException("Reference number is required.", NameOf(referenceNumber))
            End If

            Dim methods As List(Of String) = NormalizePaymentMethods(paymentMethodTypes)
            Dim roundedAmount As Decimal = Math.Round(amount, 2, MidpointRounding.ToEven)
            Dim payload As New Dictionary(Of String, Object) From {
                {"external_id", referenceNumber.Trim()},
                {"amount", roundedAmount},
                {"currency", "PHP"},
                {"description", If(String.IsNullOrWhiteSpace(description), $"VISTA POS {referenceNumber.Trim()}", description.Trim())},
                {"invoice_duration", 180},
                {"payment_methods", methods}
            }

            Dim bodyJson As String = JsonSerializer.Serialize(payload)
            Using req As HttpRequestMessage = BuildRequest(HttpMethod.Post, "/v2/invoices", bodyJson)
                Using resp As HttpResponseMessage = Await _httpClient.SendAsync(req, ct).ConfigureAwait(False)
                    Dim raw As String = Await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(False)
                    If Not resp.IsSuccessStatusCode Then
                        Throw New InvalidOperationException($"Xendit invoice creation failed ({CInt(resp.StatusCode)}): {ExtractErrorMessage(raw)}")
                    End If

                    Using doc As JsonDocument = JsonDocument.Parse(raw)
                        Dim root As JsonElement = doc.RootElement
                        Dim sessionId As String = GetStringProp(root, "id")
                        Dim invoiceUrl As String = GetStringProp(root, "invoice_url")
                        Dim extId As String = GetStringProp(root, "external_id")
                        Dim statusStr As String = GetStringProp(root, "status")
                        Dim expiryStr As String = GetStringProp(root, "expiry_date")

                        Dim expiresAtUtc As DateTime? = Nothing
                        Dim dto As DateTimeOffset
                        If Not String.IsNullOrWhiteSpace(expiryStr) AndAlso
                           DateTimeOffset.TryParse(expiryStr, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal Or DateTimeStyles.AdjustToUniversal, dto) Then
                            expiresAtUtc = dto.UtcDateTime
                        End If

                        Return New GatewaySessionResult() With {
                            .SessionId = sessionId,
                            .CheckoutUrl = invoiceUrl,
                            .ReferenceNumber = If(String.IsNullOrWhiteSpace(extId), referenceNumber.Trim(), extId),
                            .Status = MapSessionStatus(statusStr),
                            .ExpiresAtUtc = expiresAtUtc
                        }
                    End Using
                End Using
            End Using
        End Function

        Public Async Function GetSessionStatusAsync(
            sessionId As String,
            Optional ct As CancellationToken = Nothing) As Task(Of GatewaySessionStatusResult) Implements IPaymentGatewayClient.GetSessionStatusAsync

            AssertConfigured()
            If String.IsNullOrWhiteSpace(sessionId) Then
                Throw New ArgumentException("SessionId is required.", NameOf(sessionId))
            End If

            Dim trimmedId As String = sessionId.Trim()
            Using req As HttpRequestMessage = BuildRequest(HttpMethod.Get, $"/v2/invoices/{Uri.EscapeDataString(trimmedId)}", Nothing)
                Using resp As HttpResponseMessage = Await _httpClient.SendAsync(req, ct).ConfigureAwait(False)
                    Dim raw As String = Await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(False)
                    If Not resp.IsSuccessStatusCode Then
                        Throw New InvalidOperationException($"Xendit invoice status lookup failed ({CInt(resp.StatusCode)}): {ExtractErrorMessage(raw)}")
                    End If

                    Using doc As JsonDocument = JsonDocument.Parse(raw)
                        Dim root As JsonElement = doc.RootElement
                        Dim rawStatus As String = GetStringProp(root, "status")
                        Dim extId As String = GetStringProp(root, "external_id")
                        Dim prId As String = GetStringProp(root, "payment_request_id")
                        Dim payId As String = GetStringProp(root, "payment_id")
                        Dim invId As String = GetStringProp(root, "id")

                        Dim resolvedPaymentId As String = If(
                            Not String.IsNullOrWhiteSpace(prId),
                            prId,
                            If(Not String.IsNullOrWhiteSpace(payId), payId, If(Not String.IsNullOrWhiteSpace(invId), invId, trimmedId)))

                        Return New GatewaySessionStatusResult() With {
                            .SessionId = If(String.IsNullOrWhiteSpace(invId), trimmedId, invId),
                            .Status = MapSessionStatus(rawStatus),
                            .PaymentId = resolvedPaymentId,
                            .ReferenceNumber = extId,
                            .RawStatus = rawStatus
                        }
                    End Using
                End Using
            End Using
        End Function

        Public Async Function ExpireSessionAsync(
            sessionId As String,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPaymentGatewayClient.ExpireSessionAsync

            AssertConfigured()
            If String.IsNullOrWhiteSpace(sessionId) Then
                Throw New ArgumentException("SessionId is required.", NameOf(sessionId))
            End If

            Dim trimmedId As String = sessionId.Trim()
            Using req As HttpRequestMessage = BuildRequest(HttpMethod.Post, $"/invoices/{Uri.EscapeDataString(trimmedId)}/expire!", "{}")
                Using resp As HttpResponseMessage = Await _httpClient.SendAsync(req, ct).ConfigureAwait(False)
                    Dim raw As String = Await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(False)
                    If resp.IsSuccessStatusCode Then
                        Using doc As JsonDocument = JsonDocument.Parse(raw)
                            Dim mapped As PaymentIntentStatus = MapSessionStatus(GetStringProp(doc.RootElement, "status"))
                            Return mapped = PaymentIntentStatus.Expired OrElse mapped = PaymentIntentStatus.Cancelled
                        End Using
                    End If

                    Dim errMsg As String = ExtractErrorMessage(raw)
                    If resp.StatusCode = HttpStatusCode.BadRequest OrElse resp.StatusCode = HttpStatusCode.Conflict Then
                        If errMsg.IndexOf("EXPIRED", StringComparison.OrdinalIgnoreCase) >= 0 Then
                            Return True
                        End If
                        If errMsg.IndexOf("PAID", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                           errMsg.IndexOf("SETTLED", StringComparison.OrdinalIgnoreCase) >= 0 Then
                            Return False
                        End If
                    End If

                    Throw New InvalidOperationException($"Xendit invoice expire failed ({CInt(resp.StatusCode)}): {errMsg}")
                End Using
            End Using
        End Function

        Public Async Function CreateRefundAsync(
            paymentId As String,
            amount As Decimal,
            reason As String,
            idempotencyKey As String,
            Optional ct As CancellationToken = Nothing) As Task(Of GatewayRefundResult) Implements IPaymentGatewayClient.CreateRefundAsync

            AssertConfigured()
            If String.IsNullOrWhiteSpace(paymentId) Then
                Throw New ArgumentException("Payment or invoice ID is required for refund.", NameOf(paymentId))
            End If
            If amount <= 0D Then
                Throw New ArgumentOutOfRangeException(NameOf(amount), "Refund amount must be greater than zero.")
            End If
            If String.IsNullOrWhiteSpace(idempotencyKey) Then
                Throw New ArgumentException("IdempotencyKey is required.", NameOf(idempotencyKey))
            End If

            Dim trimmedPaymentId As String = paymentId.Trim()
            Dim trimmedKey As String = idempotencyKey.Trim()
            Dim roundedAmount As Decimal = Math.Round(amount, 2, MidpointRounding.ToEven)
            Dim payload As New Dictionary(Of String, Object) From {
                {"reference_id", trimmedKey},
                {"currency", "PHP"},
                {"amount", roundedAmount},
                {"reason", MapRefundReason(reason)},
                {"metadata", New Dictionary(Of String, Object) From {{"notes", If(reason, String.Empty).Trim()}}}
            }
            If trimmedPaymentId.StartsWith("pr-", StringComparison.OrdinalIgnoreCase) Then
                payload("payment_request_id") = trimmedPaymentId
            Else
                payload("invoice_id") = trimmedPaymentId
            End If

            Dim bodyJson As String = JsonSerializer.Serialize(payload)
            Using req As HttpRequestMessage = BuildRequest(HttpMethod.Post, "/refunds", bodyJson, trimmedKey)
                Using resp As HttpResponseMessage = Await _httpClient.SendAsync(req, ct).ConfigureAwait(False)
                    Dim raw As String = Await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(False)
                    If resp.IsSuccessStatusCode Then
                        Dim initial As GatewayRefundResult = ParseRefundResponse(raw)
                        If initial.Status = GatewayRefundStatus.Pending AndAlso Not String.IsNullOrWhiteSpace(initial.RefundId) Then
                            For attempt As Integer = 1 To 3
                                If _refundPollDelayMs > 0 Then
                                    Await Task.Delay(_refundPollDelayMs, ct).ConfigureAwait(False)
                                End If
                                Try
                                    Dim polled As GatewayRefundResult = Await GetRefundStatusAsync(initial.RefundId, ct).ConfigureAwait(False)
                                    If polled.Status <> GatewayRefundStatus.Pending Then
                                        Return polled
                                    End If
                                Catch ex As OperationCanceledException When ct.IsCancellationRequested
                                    Throw
                                Catch
                                    ' Preserve initial Pending refund result if transient status poll fails.
                                End Try
                            Next
                        End If
                        Return initial
                    End If

                    Dim statusCodeInt As Integer = CInt(resp.StatusCode)
                    If statusCodeInt >= 400 AndAlso statusCodeInt < 500 AndAlso
                       resp.StatusCode <> HttpStatusCode.RequestTimeout AndAlso
                       statusCodeInt <> 429 Then
                        Return New GatewayRefundResult() With {
                            .Status = GatewayRefundStatus.Failed,
                            .FailureMessage = $"Xendit refund rejected ({statusCodeInt}): {ExtractErrorMessage(raw)}",
                            .RawStatus = "FAILED"
                        }
                    End If

                    Throw New InvalidOperationException($"Xendit refund request failed ({statusCodeInt}): {ExtractErrorMessage(raw)}")
                End Using
            End Using
        End Function

        Public Async Function GetRefundStatusAsync(
            refundId As String,
            Optional ct As CancellationToken = Nothing) As Task(Of GatewayRefundResult) Implements IPaymentGatewayClient.GetRefundStatusAsync

            AssertConfigured()
            If String.IsNullOrWhiteSpace(refundId) Then
                Throw New ArgumentException("RefundId is required.", NameOf(refundId))
            End If

            Dim trimmedId As String = refundId.Trim()
            Using req As HttpRequestMessage = BuildRequest(HttpMethod.Get, $"/refunds/{Uri.EscapeDataString(trimmedId)}", Nothing)
                Using resp As HttpResponseMessage = Await _httpClient.SendAsync(req, ct).ConfigureAwait(False)
                    Dim raw As String = Await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(False)
                    If Not resp.IsSuccessStatusCode Then
                        Throw New InvalidOperationException($"Xendit refund status lookup failed ({CInt(resp.StatusCode)}): {ExtractErrorMessage(raw)}")
                    End If
                    Return ParseRefundResponse(raw)
                End Using
            End Using
        End Function

        Public Sub Dispose() Implements IDisposable.Dispose
            _httpClient.Dispose()
        End Sub

        Private Sub AssertConfigured()
            If Not IsConfigured Then
                Throw New InvalidOperationException("E-wallet payment gateway is not configured. Set PaymentGateway:SecretKey in appsettings.json.")
            End If
        End Sub

        Private Function BuildRequest(
            method As HttpMethod,
            relativePath As String,
            jsonBody As String,
            Optional idempotencyKey As String = Nothing) As HttpRequestMessage

            Dim req As New HttpRequestMessage(method, _baseUrl & relativePath)
            Dim tokenBytes As Byte() = Encoding.UTF8.GetBytes(_options.SecretKey.Trim() & ":")
            req.Headers.Authorization = New AuthenticationHeaderValue("Basic", Convert.ToBase64String(tokenBytes))
            req.Headers.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            If Not String.IsNullOrWhiteSpace(idempotencyKey) Then
                req.Headers.TryAddWithoutValidation("idempotency-key", idempotencyKey.Trim())
            End If
            If jsonBody IsNot Nothing Then
                req.Content = New StringContent(jsonBody, Encoding.UTF8, "application/json")
            End If
            Return req
        End Function

        Private Shared Function NormalizePaymentMethods(paymentMethodTypes As IReadOnlyList(Of String)) As List(Of String)
            Dim result As New List(Of String)()
            If paymentMethodTypes IsNot Nothing Then
                For Each item As String In paymentMethodTypes
                    If String.IsNullOrWhiteSpace(item) Then Continue For
                    Dim upper As String = item.Trim().ToUpperInvariant()
                    If Not result.Contains(upper) Then
                        result.Add(upper)
                    End If
                Next
            End If
            If result.Count = 0 Then
                result.Add("GCASH")
                result.Add("PAYMAYA")
                result.Add("QRPH")
            End If
            Return result
        End Function

        Private Shared Function MapSessionStatus(rawStatus As String) As PaymentIntentStatus
            Dim normalized As String = If(rawStatus, String.Empty).Trim().ToUpperInvariant()
            Select Case normalized
                Case "PAID", "SETTLED", "SUCCEEDED"
                    Return PaymentIntentStatus.Paid
                Case "EXPIRED"
                    Return PaymentIntentStatus.Expired
                Case "CANCELLED", "CANCELED", "VOIDED"
                    Return PaymentIntentStatus.Cancelled
                Case "FAILED"
                    Return PaymentIntentStatus.Failed
                Case Else
                    Return PaymentIntentStatus.Pending
            End Select
        End Function

        Private Shared Function MapRefundReason(reason As String) As String
            Dim normalized As String = If(reason, String.Empty).Trim().ToUpperInvariant()
            If normalized.Contains("DUPLICATE") Then Return "DUPLICATE"
            If normalized.Contains("FRAUD") Then Return "FRAUDULENT"
            If normalized.Contains("CANCEL") Then Return "CANCELLATION"
            If normalized.Contains("CUSTOMER") OrElse normalized.Contains("VOID") OrElse normalized.Contains("RETURN") Then
                Return "REQUESTED_BY_CUSTOMER"
            End If
            Return "OTHERS"
        End Function

        Private Shared Function ParseRefundResponse(rawJson As String) As GatewayRefundResult
            Using doc As JsonDocument = JsonDocument.Parse(rawJson)
                Dim root As JsonElement = doc.RootElement
                Dim refundId As String = GetStringProp(root, "id")
                Dim rawStatus As String = GetStringProp(root, "status").Trim().ToUpperInvariant()
                Dim failureCode As String = GetStringProp(root, "failure_code")

                Dim mapped As GatewayRefundStatus
                Select Case rawStatus
                    Case "SUCCEEDED"
                        mapped = GatewayRefundStatus.Succeeded
                    Case "FAILED"
                        mapped = GatewayRefundStatus.Failed
                    Case Else
                        mapped = GatewayRefundStatus.Pending
                End Select

                Return New GatewayRefundResult() With {
                    .RefundId = refundId,
                    .Status = mapped,
                    .FailureMessage = If(String.IsNullOrWhiteSpace(failureCode), Nothing, failureCode),
                    .RawStatus = rawStatus
                }
            End Using
        End Function

        Private Shared Function GetStringProp(element As JsonElement, propName As String) As String
            Dim prop As JsonElement
            If element.ValueKind = JsonValueKind.Object AndAlso element.TryGetProperty(propName, prop) Then
                If prop.ValueKind = JsonValueKind.String Then
                    Return If(prop.GetString(), String.Empty)
                End If
                If prop.ValueKind <> JsonValueKind.Null AndAlso prop.ValueKind <> JsonValueKind.Undefined Then
                    Return prop.ToString()
                End If
            End If
            Return String.Empty
        End Function

        Private Shared Function ExtractErrorMessage(raw As String) As String
            If String.IsNullOrWhiteSpace(raw) Then Return "Empty response from gateway."
            Try
                Using doc As JsonDocument = JsonDocument.Parse(raw)
                    Dim msg As String = GetStringProp(doc.RootElement, "message")
                    Dim code As String = GetStringProp(doc.RootElement, "error_code")
                    If Not String.IsNullOrWhiteSpace(code) AndAlso Not String.IsNullOrWhiteSpace(msg) Then
                        Return $"{code}: {msg}"
                    End If
                    If Not String.IsNullOrWhiteSpace(msg) Then Return msg
                End Using
            Catch
            End Try
            Return If(raw.Length > 240, raw.Substring(0, 240), raw)
        End Function
    End Class
End Namespace
