Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Net
Imports System.Net.Http
Imports System.Text
Imports System.Text.Json
Imports System.Threading
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Repositories
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports Xunit

Namespace Services
    Friend NotInheritable Class FakeHttpMessageHandler
        Inherits HttpMessageHandler

        Public ReadOnly Requests As New List(Of (Method As HttpMethod, Url As String, AuthHeader As String, IdempotencyKey As String, Body As String))()
        Private ReadOnly _responder As Func(Of HttpRequestMessage, String, HttpResponseMessage)

        Public Sub New(responder As Func(Of HttpRequestMessage, String, HttpResponseMessage))
            _responder = responder
        End Sub

        Protected Overrides Async Function SendAsync(request As HttpRequestMessage, cancellationToken As CancellationToken) As Task(Of HttpResponseMessage)
            Dim body As String = If(request.Content IsNot Nothing, Await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(False), String.Empty)
            Dim authHeader As String = If(request.Headers.Authorization IsNot Nothing, $"{request.Headers.Authorization.Scheme} {request.Headers.Authorization.Parameter}", String.Empty)
            Dim idemp As String = String.Empty
            Dim vals As IEnumerable(Of String) = Nothing
            If request.Headers.TryGetValues("idempotency-key", vals) Then
                idemp = String.Join(",", vals)
            End If
            Requests.Add((request.Method, request.RequestUri.ToString(), authHeader, idemp, body))
            Return _responder(request, body)
        End Function
    End Class

    Friend NotInheritable Class FakePaymentIntentStore
        Implements IPosPaymentIntentStore

        Public ReadOnly Intents As New Dictionary(Of Integer, PaymentIntent)()
        Public Property ForceZeroTransition As Boolean = False
        Private _nextId As Integer = 1
        Private ReadOnly _catalogStore As FakeCatalogAndSalesStore

        Public Sub New(Optional catalogStore As FakeCatalogAndSalesStore = Nothing)
            _catalogStore = catalogStore
        End Sub

        Public Function InsertPaymentIntentAsync(tx As IPosTransaction, intent As PaymentIntent, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosPaymentIntentStore.InsertPaymentIntentAsync
            Dim id As Integer = _nextId
            _nextId += 1
            intent.Id = id
            intent.RowVersion = 1UL
            Intents(id) = CloneIntent(intent)
            Return Task.FromResult(id)
        End Function

        Public Function GetPaymentIntentByIdAsync(id As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of PaymentIntent) Implements IPosPaymentIntentStore.GetPaymentIntentByIdAsync
            Dim found As PaymentIntent = Nothing
            If Intents.TryGetValue(id, found) Then
                Return Task.FromResult(CloneIntent(found))
            End If
            Return Task.FromResult(CType(Nothing, PaymentIntent))
        End Function

        Public Function GetActiveOrUnresolvedIntentsAsync(terminalId As String, Optional shiftId As Integer? = Nothing, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PaymentIntent)) Implements IPosPaymentIntentStore.GetActiveOrUnresolvedIntentsAsync
            Dim statuses As PaymentIntentStatus() = {
                PaymentIntentStatus.Pending,
                PaymentIntentStatus.Paid,
                PaymentIntentStatus.PaidUnreconciled,
                PaymentIntentStatus.RefundingUnreconciled,
                PaymentIntentStatus.RefundingVoid
            }
            Dim list As IReadOnlyList(Of PaymentIntent) = Intents.Values.
                Where(Function(i) String.Equals(i.TerminalId, terminalId, StringComparison.OrdinalIgnoreCase) AndAlso
                                  (Not shiftId.HasValue OrElse i.ShiftId = shiftId.Value) AndAlso
                                  statuses.Contains(i.Status)).
                OrderBy(Function(i) i.Id).
                Select(AddressOf CloneIntent).
                ToList()
            Return Task.FromResult(list)
        End Function

        Public Function GetBlockingIntentsForShiftLockedAsync(tx As IPosTransaction, shiftId As Integer, Optional lockMode As RowLockMode = RowLockMode.ForUpdate, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PaymentIntent)) Implements IPosPaymentIntentStore.GetBlockingIntentsForShiftLockedAsync
            Dim statuses As PaymentIntentStatus() = {
                PaymentIntentStatus.Pending,
                PaymentIntentStatus.Paid,
                PaymentIntentStatus.PaidUnreconciled,
                PaymentIntentStatus.RefundingUnreconciled,
                PaymentIntentStatus.RefundingVoid
            }
            Dim list As IReadOnlyList(Of PaymentIntent) = Intents.Values.
                Where(Function(i) i.ShiftId = shiftId AndAlso statuses.Contains(i.Status)).
                OrderBy(Function(i) i.Id).
                Select(AddressOf CloneIntent).
                ToList()
            Return Task.FromResult(list)
        End Function

        Public Function UpdateGatewaySessionAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, sessionId As String, checkoutUrl As String, referenceNumber As String, expiresAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosPaymentIntentStore.UpdateGatewaySessionAsync
            Dim found As PaymentIntent = Nothing
            If Not Intents.TryGetValue(id, found) Then Return Task.FromResult(0)
            If found.RowVersion <> expectedRowVersion OrElse found.Status <> PaymentIntentStatus.Pending Then Return Task.FromResult(0)
            found.GatewaySessionId = sessionId
            found.CheckoutUrl = checkoutUrl
            found.GatewayReferenceNumber = referenceNumber
            found.ExpiresAt = expiresAtUtc
            found.RowVersion += 1UL
            Return Task.FromResult(1)
        End Function

        Public Function TransitionStatusAsync(
            tx As IPosTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            expectedStatus As PaymentIntentStatus,
            newStatus As PaymentIntentStatus,
            Optional gatewayReferenceNumber As String = Nothing,
            Optional refundPaymentMethod As PaymentMethod? = Nothing,
            Optional refundShiftId As Integer? = Nothing,
            Optional voidSalesTransactionId As Integer? = Nothing,
            Optional voidReason As String = Nothing,
            Optional authorizedBy As String = Nothing,
            Optional overrideReason As String = Nothing,
            Optional cancelledAtUtc As DateTime? = Nothing,
            Optional clearVoidMetadata As Boolean = False,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosPaymentIntentStore.TransitionStatusAsync

            If ForceZeroTransition Then Return Task.FromResult(0)
            Dim found As PaymentIntent = Nothing
            If Not Intents.TryGetValue(id, found) Then Return Task.FromResult(0)
            If found.RowVersion <> expectedRowVersion OrElse found.Status <> expectedStatus Then Return Task.FromResult(0)

            found.Status = newStatus
            If gatewayReferenceNumber IsNot Nothing Then found.GatewayReferenceNumber = gatewayReferenceNumber
            If refundPaymentMethod.HasValue Then found.RefundPaymentMethod = refundPaymentMethod
            If refundShiftId.HasValue Then found.RefundShiftId = refundShiftId
            If clearVoidMetadata Then
                found.VoidSalesTransactionId = Nothing
                found.VoidReason = Nothing
            Else
                If voidSalesTransactionId.HasValue Then found.VoidSalesTransactionId = voidSalesTransactionId
                If voidReason IsNot Nothing Then found.VoidReason = voidReason
            End If
            If authorizedBy IsNot Nothing Then found.AuthorizedBy = authorizedBy
            If overrideReason IsNot Nothing Then found.OverrideReason = overrideReason
            If cancelledAtUtc.HasValue Then found.CancelledAt = cancelledAtUtc
            found.RowVersion += 1UL
            Return Task.FromResult(1)
        End Function

        Public Function GetTransactionByPaymentIntentIdAsync(tx As IPosTransaction, paymentIntentId As Integer, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of SalesTransaction) Implements IPosPaymentIntentStore.GetTransactionByPaymentIntentIdAsync
            If _catalogStore Is Nothing Then Return Task.FromResult(CType(Nothing, SalesTransaction))
            Dim match As SalesTransaction = _catalogStore.Transactions.Values.FirstOrDefault(Function(t) t.PaymentIntentId.HasValue AndAlso t.PaymentIntentId.Value = paymentIntentId)
            Return Task.FromResult(match)
        End Function

        Private Shared Function CloneIntent(src As PaymentIntent) As PaymentIntent
            Return New PaymentIntent() With {
                .Id = src.Id,
                .TerminalId = src.TerminalId,
                .ShiftId = src.ShiftId,
                .PaymentMethod = src.PaymentMethod,
                .Amount = src.Amount,
                .CartSnapshotJson = src.CartSnapshotJson,
                .GatewayProvider = src.GatewayProvider,
                .GatewaySessionId = src.GatewaySessionId,
                .CheckoutUrl = src.CheckoutUrl,
                .GatewayReferenceNumber = src.GatewayReferenceNumber,
                .Status = src.Status,
                .ExpiresAt = src.ExpiresAt,
                .CreatedBy = src.CreatedBy,
                .CreatedAtUtc = src.CreatedAtUtc,
                .RefundPaymentMethod = src.RefundPaymentMethod,
                .RefundShiftId = src.RefundShiftId,
                .VoidSalesTransactionId = src.VoidSalesTransactionId,
                .VoidReason = src.VoidReason,
                .AuthorizedBy = src.AuthorizedBy,
                .OverrideReason = src.OverrideReason,
                .CancelledAt = src.CancelledAt,
                .RowVersion = src.RowVersion
            }
        End Function
    End Class

    Friend NotInheritable Class FakeGatewayClient
        Implements IPaymentGatewayClient

        Public Property IsConfigured As Boolean = True Implements IPaymentGatewayClient.IsConfigured
        Public ReadOnly Property ProviderName As String Implements IPaymentGatewayClient.ProviderName
            Get
                Return "Xendit"
            End Get
        End Property

        Public Property NextSessionResult As GatewaySessionResult = New GatewaySessionResult() With {
            .SessionId = "inv_xnd_001",
            .CheckoutUrl = "https://checkout.xendit.co/web/inv_xnd_001",
            .ReferenceNumber = "VISTA-PI-1",
            .Status = PaymentIntentStatus.Pending,
            .ExpiresAtUtc = DateTime.UtcNow.AddMinutes(3)
        }
        Public Property NextStatusResult As GatewaySessionStatusResult = New GatewaySessionStatusResult() With {
            .SessionId = "inv_xnd_001",
            .Status = PaymentIntentStatus.Paid,
            .PaymentId = "pr-xnd-001",
            .ReferenceNumber = "VISTA-PI-1",
            .RawStatus = "PAID"
        }
        Public Property NextExpireResult As Boolean = True
        Public Property NextRefundResult As GatewayRefundResult = New GatewayRefundResult() With {
            .RefundId = "rfd_xnd_001",
            .Status = GatewayRefundStatus.Succeeded,
            .RawStatus = "SUCCEEDED"
        }
        Public Property ThrowOnCreate As Exception
        Public Property ThrowOnStatus As Exception
        Public Property ThrowOnRefund As Exception
        Public ReadOnly RefundCalls As New List(Of (PaymentId As String, Amount As Decimal, Reason As String, IdempotencyKey As String))()

        Public Function CreateCheckoutSessionAsync(amount As Decimal, description As String, paymentMethodTypes As IReadOnlyList(Of String), referenceNumber As String, Optional ct As CancellationToken = Nothing) As Task(Of GatewaySessionResult) Implements IPaymentGatewayClient.CreateCheckoutSessionAsync
            If ThrowOnCreate IsNot Nothing Then Return Task.FromException(Of GatewaySessionResult)(ThrowOnCreate)
            Return Task.FromResult(NextSessionResult)
        End Function

        Public Function GetSessionStatusAsync(sessionId As String, Optional ct As CancellationToken = Nothing) As Task(Of GatewaySessionStatusResult) Implements IPaymentGatewayClient.GetSessionStatusAsync
            If ThrowOnStatus IsNot Nothing Then Return Task.FromException(Of GatewaySessionStatusResult)(ThrowOnStatus)
            Return Task.FromResult(NextStatusResult)
        End Function

        Public Function ExpireSessionAsync(sessionId As String, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPaymentGatewayClient.ExpireSessionAsync
            Return Task.FromResult(NextExpireResult)
        End Function

        Public Function CreateRefundAsync(paymentId As String, amount As Decimal, reason As String, idempotencyKey As String, Optional ct As CancellationToken = Nothing) As Task(Of GatewayRefundResult) Implements IPaymentGatewayClient.CreateRefundAsync
            RefundCalls.Add((paymentId, amount, reason, idempotencyKey))
            If ThrowOnRefund IsNot Nothing Then Return Task.FromException(Of GatewayRefundResult)(ThrowOnRefund)
            Return Task.FromResult(NextRefundResult)
        End Function

        Public Function GetRefundStatusAsync(refundId As String, Optional ct As CancellationToken = Nothing) As Task(Of GatewayRefundResult) Implements IPaymentGatewayClient.GetRefundStatusAsync
            Return Task.FromResult(NextRefundResult)
        End Function
    End Class

    <Collection("SessionContext")>
    Public Class PaymentGatewayAndShiftTests
        Implements IDisposable

        Public Sub New()
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Private Shared Sub SignInCashier()
            SessionContext.InitializeSession(6, "cashier", UserRole.Cashier, {
                PermissionCodes.POS_VIEW,
                PermissionCodes.POS_CHECKOUT,
                PermissionCodes.POS_CREDIT_MANAGE,
                PermissionCodes.POS_SHIFT_OPERATE
            })
        End Sub

        Private Shared Sub SignInManager()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
        End Sub

        Private Shared Function BuildRig(
            Optional gatewayClient As IPaymentGatewayClient = Nothing) As (
            TxRunner As FakePosTxRunner,
            CatStore As FakeCatalogAndSalesStore,
            CredStore As FakeCreditStore,
            RecStore As FakeReceiptAndVatStore,
            ShiftStore As FakeShiftStore,
            IntentStore As FakePaymentIntentStore,
            CheckoutSvc As CheckoutService,
            VoidSvc As VoidTransactionService,
            ReturnSvc As SalesReturnService,
            ShiftSvc As CashierShiftService,
            IntentSvc As PaymentIntentService,
            Gateway As FakeGatewayClient)

            Dim txRunner As New FakePosTxRunner()
            Dim catStore As New FakeCatalogAndSalesStore()
            catStore.Products(1) = New PosProductCatalogItem() With {
                .ProductId = 1, .Sku = "FERT-001", .ProductName = "Urea 46-0-0",
                .DefaultVatTreatment = VatTreatment.Vatable, .RetailPrice = 1120D, .AvailableStock = 10, .IsActive = True
            }
            catStore.Batches(10) = New StockBatchSnapshot() With {
                .BatchId = 10, .ProductId = 1, .QuantityRemaining = 10, .UnitCost = 800D,
                .InitialGlCost = 8000D, .RemainingGlCost = 8000D,
                .ReceiptDate = New DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), .RowVersion = 1UL
            }
            Dim credStore As New FakeCreditStore()
            Dim recStore As New FakeReceiptAndVatStore()
            Dim shiftStore As New FakeShiftStore()
            shiftStore.Shifts(1) = New CashierShift() With {
                .Id = 1, .TerminalId = "POS-01", .CashierUserId = 6, .CashierUsername = "cashier",
                .Status = CashierShiftStatus.Open, .OpeningFloat = 1000D,
                .OpenedAtUtc = New DateTime(2026, 12, 8, 1, 0, 0, DateTimeKind.Utc), .RowVersion = 1UL
            }
            Dim intentStore As New FakePaymentIntentStore(catStore)
            Dim fakeGw As FakeGatewayClient = If(TryCast(gatewayClient, FakeGatewayClient), New FakeGatewayClient())
            Dim effectiveGw As IPaymentGatewayClient = If(gatewayClient, fakeGw)

            Dim checkoutSvc As New CheckoutService(txRunner, catStore, credStore, recStore, shiftStore, intentStore)
            Dim voidSvc As New VoidTransactionService(txRunner, catStore, credStore, shiftStore, intentStore, effectiveGw)
            Dim returnSvc As New SalesReturnService(txRunner, catStore, credStore, shiftStore, intentStore)
            Dim shiftSvc As New CashierShiftService(txRunner, shiftStore, catStore, intentStore)
            Dim intentSvc As New PaymentIntentService(txRunner, intentStore, shiftStore, catStore, recStore, checkoutSvc, voidSvc, effectiveGw)

            Return (txRunner, catStore, credStore, recStore, shiftStore, intentStore, checkoutSvc, voidSvc, returnSvc, shiftSvc, intentSvc, fakeGw)
        End Function

        Private Shared Function JsonResponse(code As HttpStatusCode, obj As Object) As HttpResponseMessage
            Return New HttpResponseMessage(code) With {
                .Content = New StringContent(JsonSerializer.Serialize(obj), Encoding.UTF8, "application/json")
            }
        End Function

        ' =====================================================================
        ' XenditGatewayClient HTTP Contract Tests
        ' =====================================================================

        <Fact>
        Public Async Function XenditGatewayClient_UnconfiguredSecretKey_ThrowsLazilyOnCall() As Task
            Using client As New XenditGatewayClient(New PaymentGatewayOptions() With {.Provider = "Xendit", .SecretKey = ""})
                Assert.False(client.IsConfigured)
                Assert.Equal("Xendit", client.ProviderName)
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() client.CreateCheckoutSessionAsync(100D, "Test", Nothing, "REF-1"))
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() client.GetSessionStatusAsync("inv_1"))
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() client.ExpireSessionAsync("inv_1"))
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() client.CreateRefundAsync("inv_1", 100D, "Void", "k1"))
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() client.GetRefundStatusAsync("rfd_1"))
            End Using
        End Function

        <Fact>
        Public Async Function XenditGatewayClient_CreatePollExpireAndRefund_MatchRestContract() As Task
            Dim handler As New FakeHttpMessageHandler(
                Function(req As HttpRequestMessage, body As String) As HttpResponseMessage
                    Dim path As String = req.RequestUri.AbsolutePath
                    If req.Method = HttpMethod.Post AndAlso path = "/v2/invoices" Then
                        Return JsonResponse(HttpStatusCode.OK, New With {
                            .id = "inv_123",
                            .external_id = "VISTA-PI-1",
                            .invoice_url = "https://checkout.xendit.co/web/inv_123",
                            .status = "PENDING",
                            .expiry_date = "2026-12-08T15:00:00.000Z"
                        })
                    End If
                    If req.Method = HttpMethod.Get AndAlso path = "/v2/invoices/inv_123" Then
                        Return JsonResponse(HttpStatusCode.OK, New With {
                            .id = "inv_123",
                            .external_id = "VISTA-PI-1",
                            .status = "SETTLED",
                            .payment_request_id = "pr-abc-999"
                        })
                    End If
                    If req.Method = HttpMethod.Post AndAlso path = "/invoices/inv_123/expire!" Then
                        Return JsonResponse(HttpStatusCode.OK, New With {.id = "inv_123", .status = "EXPIRED"})
                    End If
                    If req.Method = HttpMethod.Post AndAlso path = "/refunds" Then
                        Return JsonResponse(HttpStatusCode.OK, New With {.id = "rfd_777", .status = "SUCCEEDED"})
                    End If
                    If req.Method = HttpMethod.Get AndAlso path = "/refunds/rfd_777" Then
                        Return JsonResponse(HttpStatusCode.OK, New With {.id = "rfd_777", .status = "PENDING"})
                    End If
                    Return JsonResponse(HttpStatusCode.NotFound, New With {.message = "Not found"})
                End Function)

            Dim opts As New PaymentGatewayOptions() With {.Provider = "Xendit", .SecretKey = "xnd_development_test123", .BaseUrl = "https://api.xendit.co/"}
            Using client As New XenditGatewayClient(opts, handler)
                Assert.True(client.IsConfigured)

                Dim created = Await client.CreateCheckoutSessionAsync(1120.50D, "Fertilizer sale", {"gcash", "paymaya", "qrph"}, "VISTA-PI-1")
                Assert.Equal("inv_123", created.SessionId)
                Assert.Equal("https://checkout.xendit.co/web/inv_123", created.CheckoutUrl)
                Assert.Equal(PaymentIntentStatus.Pending, created.Status)
                Assert.True(created.ExpiresAtUtc.HasValue)

                Dim expectedAuth As String = "Basic " & Convert.ToBase64String(Encoding.UTF8.GetBytes("xnd_development_test123:"))
                Assert.Equal(expectedAuth, handler.Requests(0).AuthHeader)
                Assert.Contains("""currency"":""PHP""", handler.Requests(0).Body)
                Assert.Contains("""amount"":1120.5", handler.Requests(0).Body)
                Assert.Contains("""GCASH""", handler.Requests(0).Body)
                Assert.Contains("""QRPH""", handler.Requests(0).Body)

                Dim status = Await client.GetSessionStatusAsync("inv_123")
                Assert.Equal(PaymentIntentStatus.Paid, status.Status)
                Assert.Equal("pr-abc-999", status.PaymentId)

                Assert.True(Await client.ExpireSessionAsync("inv_123"))

                Dim refund = Await client.CreateRefundAsync("pr-abc-999", 1120.50D, "Void duplicate sale", "vista-refund-1")
                Assert.Equal(GatewayRefundStatus.Succeeded, refund.Status)
                Assert.Equal("rfd_777", refund.RefundId)
                Assert.Equal("vista-refund-1", handler.Requests(3).IdempotencyKey)
                Assert.Contains("""payment_request_id"":""pr-abc-999""", handler.Requests(3).Body)
                Assert.Contains("""reason"":""DUPLICATE""", handler.Requests(3).Body)

                Dim refundPoll = Await client.GetRefundStatusAsync("rfd_777")
                Assert.Equal(GatewayRefundStatus.Pending, refundPoll.Status)
            End Using
        End Function

        <Fact>
        Public Async Function XenditGatewayClient_Refund4xxBusinessRejectionAndInvoiceFallback_HandledCleanly() As Task
            Dim handler As New FakeHttpMessageHandler(
                Function(req As HttpRequestMessage, body As String) As HttpResponseMessage
                    If req.RequestUri.AbsolutePath = "/refunds" Then
                        Return JsonResponse(HttpStatusCode.BadRequest, New With {.error_code = "ALREADY_REFUNDED", .message = "Invoice already refunded"})
                    End If
                    If req.RequestUri.AbsolutePath = "/invoices/inv_paid/expire!" Then
                        Return JsonResponse(HttpStatusCode.BadRequest, New With {.message = "Invoice is already PAID"})
                    End If
                    Return JsonResponse(HttpStatusCode.InternalServerError, New With {.message = "Gateway down"})
                End Function)

            Using client As New XenditGatewayClient(New PaymentGatewayOptions() With {.SecretKey = "xnd_dev_1"}, handler)
                Dim refRes = Await client.CreateRefundAsync("inv_paid", 500D, "Customer return", "vista-refund-9")
                Assert.Equal(GatewayRefundStatus.Failed, refRes.Status)
                Assert.Contains("ALREADY_REFUNDED", refRes.FailureMessage)
                Assert.Contains("""invoice_id"":""inv_paid""", handler.Requests(0).Body)

                Assert.False(Await client.ExpireSessionAsync("inv_paid"))
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() client.GetSessionStatusAsync("inv_err"))
            End Using

            Dim handler2 As New FakeHttpMessageHandler(
                Function(req As HttpRequestMessage, body As String) As HttpResponseMessage
                    If req.RequestUri.AbsolutePath = "/invoices/inv_exp/expire!" Then
                        Return JsonResponse(HttpStatusCode.BadRequest, New With {.message = "Invoice is already EXPIRED"})
                    End If
                    Return JsonResponse(HttpStatusCode.InternalServerError, New With {.message = "Server error"})
                End Function)
            Using client2 As New XenditGatewayClient(New PaymentGatewayOptions() With {.SecretKey = "xnd_dev_2"}, handler2)
                Assert.True(Await client2.ExpireSessionAsync("inv_exp"))
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() client2.ExpireSessionAsync("inv_500"))
            End Using
        End Function

        ' =====================================================================
        ' PaymentIntentService Lifecycle, Snapshot Isolation & 2190 Recovery
        ' =====================================================================

        <Fact>
        Public Async Function CreateAndPoll_SnapshotPricingIsolatedFromConcurrentPriceChange() As Task
            SignInCashier()
            Dim rig = BuildRig()

            Dim intent As PaymentIntent = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01",
                    .ShiftId = 1,
                    .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True,
                    .ExpectedVatAmount = 120D,
                    .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })
            Assert.Equal(PaymentIntentStatus.Pending, intent.Status)
            Assert.Equal("inv_xnd_001", intent.GatewaySessionId)

            ' Simulate concurrent Procurement auto-markup before Poll sees Paid
            rig.CatStore.Products(1).RetailPrice = 1400D

            rig.Gateway.NextStatusResult = New GatewaySessionStatusResult() With {
                .SessionId = "inv_xnd_001",
                .Status = PaymentIntentStatus.Pending,
                .RawStatus = "PENDING"
            }
            Dim pendingPoll = Await rig.IntentSvc.PollAndCompleteAsync(intent.Id)
            Assert.False(pendingPoll.IsTerminal)
            Assert.Equal(PaymentIntentStatus.Pending, pendingPoll.Intent.Status)

            rig.Gateway.NextStatusResult = New GatewaySessionStatusResult() With {
                .SessionId = "inv_xnd_001",
                .Status = PaymentIntentStatus.Paid,
                .PaymentId = "pr-paid-55",
                .RawStatus = "PAID"
            }
            Dim completedPoll = Await rig.IntentSvc.PollAndCompleteAsync(intent.Id)
            Assert.True(completedPoll.IsTerminal)
            Assert.Equal(PaymentIntentStatus.Completed, completedPoll.Intent.Status)
            Assert.NotNull(completedPoll.CheckoutResult)
            Assert.Equal(1120D, completedPoll.CheckoutResult.Transaction.TotalAmount)
            Assert.Equal("pr-paid-55", completedPoll.Intent.GatewayReferenceNumber)

            Dim glEntry = rig.CatStore.JournalEntries.Single()
            Assert.Equal(GlAccountCodes.EWalletClearing, glEntry.Lines.First(Function(l) l.Debit = 1120D).AccountCode)
        End Function

        <Fact>
        Public Async Function PaidUnreconciled_RetryCheckoutDebits2190Once_WhileGatewayAndCashRefundClear2190() As Task
            SignInCashier()
            Dim rig = BuildRig()

            Dim intent As PaymentIntent = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01",
                    .ShiftId = 1,
                    .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True,
                    .ExpectedVatAmount = 120D,
                    .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })

            ' Deplete stock before Poll completes -> triggers PaidUnreconciled (Dr 1030 / Cr 2190)
            rig.CatStore.Batches(10).QuantityRemaining = 0
            Dim unrecPoll = Await rig.IntentSvc.PollAndCompleteAsync(intent.Id)
            Assert.Equal(PaymentIntentStatus.PaidUnreconciled, unrecPoll.Intent.Status)
            Assert.False(unrecPoll.IsTerminal)
            Assert.Single(rig.CatStore.JournalEntries)
            Dim unrecJe = rig.CatStore.JournalEntries(0)
            Assert.Equal(1120D, unrecJe.Lines.Single(Function(l) l.AccountCode = GlAccountCodes.EWalletClearing).Debit)
            Assert.Equal(1120D, unrecJe.Lines.Single(Function(l) l.AccountCode = GlAccountCodes.UnreconciledEWalletLiability).Credit)

            ' Restock & Retry Checkout -> debits 2190 (NOT 1030)
            rig.CatStore.Batches(10).QuantityRemaining = 10
            Dim retryRes = Await rig.IntentSvc.RetryUnreconciledCheckoutAsync(intent.Id)
            Assert.Equal(1120D, retryRes.Transaction.TotalAmount)
            Assert.Equal(PaymentIntentStatus.Completed, (Await rig.IntentSvc.GetPaymentIntentByIdAsync(intent.Id)).Status)
            Dim retryJe = rig.CatStore.JournalEntries(1)
            Assert.Equal(1120D, retryJe.Lines.Single(Function(l) l.AccountCode = GlAccountCodes.UnreconciledEWalletLiability).Debit)
            Assert.DoesNotContain(retryJe.Lines, Function(l) l.AccountCode = GlAccountCodes.EWalletClearing)

            ' Now test PaidUnreconciled -> Gateway Refund (Dr 2190 / Cr 1030) and Cash Payout (Dr 2190 / Cr 1010)
            Dim intent2 = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })
            rig.CatStore.Batches(10).QuantityRemaining = 0
            Await rig.IntentSvc.PollAndCompleteAsync(intent2.Id)

            SignInManager()
            Dim refundedViaGw = Await rig.IntentSvc.RefundUnreconciledViaGatewayAsync(intent2.Id, "Stock out")
            Assert.Equal(PaymentIntentStatus.Refunded, refundedViaGw.Status)
            Assert.Equal(PaymentIntentService.BuildRefundIdempotencyKey(refundedViaGw.Id, PaymentIntentService.ResolveRefundTargetReference(refundedViaGw)), rig.Gateway.RefundCalls.Last().IdempotencyKey)
            Dim gwRefJe = rig.CatStore.JournalEntries.Last()
            Assert.Equal(1120D, gwRefJe.Lines.Single(Function(l) l.AccountCode = GlAccountCodes.UnreconciledEWalletLiability).Debit)
            Assert.Equal(1120D, gwRefJe.Lines.Single(Function(l) l.AccountCode = GlAccountCodes.EWalletClearing).Credit)

            ' Cash payout path with Cashier + Manager authorizer
            SignInCashier()
            rig.CatStore.Batches(10).QuantityRemaining = 10
            Dim intent3 = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.BankTransfer,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })
            rig.CatStore.Batches(10).QuantityRemaining = 0
            Await rig.IntentSvc.PollAndCompleteAsync(intent3.Id)

            Dim cashRefunded = Await rig.IntentSvc.RefundUnreconciledAsCashAsync(intent3.Id, 1, "Customer took cash", "manager")
            Assert.Equal(PaymentIntentStatus.Refunded, cashRefunded.Status)
            Assert.Equal(PaymentMethod.Cash, cashRefunded.RefundPaymentMethod)
            Assert.Equal(1, cashRefunded.RefundShiftId)
            Assert.Equal("manager", cashRefunded.AuthorizedBy)
            Dim cashJe = rig.CatStore.JournalEntries.Last()
            Assert.Equal(1120D, cashJe.Lines.Single(Function(l) l.AccountCode = GlAccountCodes.UnreconciledEWalletLiability).Debit)
            Assert.Equal(1120D, cashJe.Lines.Single(Function(l) l.AccountCode = GlAccountCodes.CashOnHand).Credit)
        End Function

        <Fact>
        Public Async Function ExpireOrCancelIntent_LastMillisecondPaid_CompletesInsteadOfCancelling() As Task
            SignInCashier()
            Dim rig = BuildRig()
            Dim intent = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })

            ' Gateway already Paid when cashier clicks Cancel
            Dim res = Await rig.IntentSvc.ExpireOrCancelIntentAsync(intent.Id)
            Assert.Equal(PaymentIntentStatus.Completed, res.Status)

            ' Normal Pending cancel
            rig.Gateway.NextStatusResult = New GatewaySessionStatusResult() With {.SessionId = "inv_xnd_002", .Status = PaymentIntentStatus.Pending}
            rig.Gateway.NextSessionResult = New GatewaySessionResult() With {.SessionId = "inv_xnd_002", .Status = PaymentIntentStatus.Pending}
            Dim intent2 = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })
            Dim cancelled = Await rig.IntentSvc.ExpireOrCancelIntentAsync(intent2.Id)
            Assert.Equal(PaymentIntentStatus.Cancelled, cancelled.Status)
            Assert.True(cancelled.CancelledAt.HasValue)
        End Function

        ' =====================================================================
        ' Two-Phase E-Wallet Void, Double-Refund Prevention & Stranded Recovery
        ' =====================================================================

        <Fact>
        Public Async Function TwoPhaseVoid_ReconcileStrandedRefundingVoidAndRejectDoubleRefundReturns() As Task
            SignInCashier()
            Dim rig = BuildRig()
            Dim intent = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })
            Dim pollRes = Await rig.IntentSvc.PollAndCompleteAsync(intent.Id)
            Dim tx = pollRes.CheckoutResult.Transaction

            ' Simulate crash/network timeout during gateway refund in VoidTransactionAsync -> leaves RefundingVoid
            SignInManager()
            rig.Gateway.ThrowOnRefund = New HttpRequestException("Gateway timeout")
            Await Assert.ThrowsAsync(Of HttpRequestException)(Function() rig.VoidSvc.VoidTransactionAsync(tx.Id, tx.RowVersion, "Wrong SKU", 1))

            Dim strandedIntent = Await rig.IntentSvc.GetPaymentIntentByIdAsync(intent.Id)
            Assert.Equal(PaymentIntentStatus.RefundingVoid, strandedIntent.Status)
            Assert.False(rig.CatStore.Transactions(tx.Id).IsVoided)

            ' SalesReturnService MUST reject return while RefundingVoid
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() rig.ReturnSvc.ProcessReturnAsync(New ReturnRequest() With {
                .OriginalTransactionId = tx.Id, .ProductId = 1, .QuantityReturned = 1, .Reason = "Double refund probe", .IsRestocked = True
            }))

            ' CashierShiftService MUST block close while RefundingVoid (even with OverrideExpiredPendingIntents = True)
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() rig.ShiftSvc.CloseShiftAsync(New CloseShiftRequest() With {
                .ShiftId = 1, .ExpectedRowVersion = 1UL, .ClosingFloat = 1000D,
                .OverrideExpiredPendingIntents = True, .OverrideReason = "Try override"
            }))

            ' Gateway recovers -> ReconcileTerminalIntentsAsync completes Phase 2 (Void + Restock + GL + Refunded)
            rig.Gateway.ThrowOnRefund = Nothing
            Dim rec = Await rig.IntentSvc.ReconcileTerminalIntentsAsync("POS-01", 1)
            Assert.Equal(1, rec.RefundedCount)
            Assert.True(rig.CatStore.Transactions(tx.Id).IsVoided)
            Assert.Equal(10, rig.CatStore.Batches(10).QuantityRemaining)
            Assert.Equal(PaymentIntentStatus.Refunded, (Await rig.IntentSvc.GetPaymentIntentByIdAsync(intent.Id)).Status)

            ' Subsequent SalesReturnService on Refunded intent is also rejected
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() rig.ReturnSvc.ProcessReturnAsync(New ReturnRequest() With {
                .OriginalTransactionId = tx.Id, .ProductId = 1, .QuantityReturned = 1, .Reason = "Already refunded", .IsRestocked = True
            }))
        End Function

        <Fact>
        Public Async Function TwoPhaseVoid_ExplicitGatewayRejectionRevertsToCompleted_AndPriorShiftReturnMaps1030Vs1010() As Task
            SignInCashier()
            Dim rig = BuildRig()
            Dim intent = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })
            Dim tx = (Await rig.IntentSvc.PollAndCompleteAsync(intent.Id)).CheckoutResult.Transaction

            SignInManager()
            rig.Gateway.NextRefundResult = New GatewayRefundResult() With {.Status = GatewayRefundStatus.Failed, .FailureMessage = "EXPIRED_PERIOD", .RawStatus = "FAILED"}
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() rig.VoidSvc.VoidTransactionAsync(tx.Id, tx.RowVersion, "Void rejected", 1))
            Assert.Equal(PaymentIntentStatus.Completed, (Await rig.IntentSvc.GetPaymentIntentByIdAsync(intent.Id)).Status)

            ' Prior-shift manual BankTransfer return on a gateway sale credits 1030 E-Wallet Clearing (not 1020)
            Dim retId = Await rig.ReturnSvc.ProcessReturnAsync(New ReturnRequest() With {
                .OriginalTransactionId = tx.Id,
                .ShiftId = 1,
                .ProductId = 1,
                .QuantityReturned = 1,
                .RefundPaymentMethod = PaymentMethod.BankTransfer,
                .Reason = "Manual portal refund",
                .IsRestocked = True
            })
            Assert.True(retId > 0)
            Dim retJe = rig.CatStore.JournalEntries.Last()
            Assert.Equal(1120D, retJe.Lines.Single(Function(l) l.AccountCode = GlAccountCodes.EWalletClearing).Credit)
        End Function

        ' =====================================================================
        ' CashierShiftService Manager Pending Override & Reconcile Crashed Intents
        ' =====================================================================

        <Fact>
        Public Async Function ShiftClose_ManagerOverrideAllowsOnlyExpiredPendingIntents() As Task
            SignInCashier()
            Dim rig = BuildRig()
            Dim intent = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                },
                .ExpirySeconds = 60
            })

            ' Non-expired Pending cannot be overridden
            SignInManager()
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() rig.ShiftSvc.CloseShiftAsync(New CloseShiftRequest() With {
                .ShiftId = 1, .ExpectedRowVersion = 1UL, .ClosingFloat = 1000D,
                .OverrideExpiredPendingIntents = True, .OverrideReason = "Too early"
            }))

            ' Advance ManilaBusinessClock past ExpiresAt -> Manager override succeeds & records audit provenance
            Dim futureUtc As DateTime = intent.ExpiresAt.AddMinutes(2)
            ManilaBusinessClock.SetUtcNowProvider(Function() futureUtc)
            Dim closeSummary = Await rig.ShiftSvc.CloseShiftAsync(New CloseShiftRequest() With {
                .ShiftId = 1, .ExpectedRowVersion = 1UL, .ClosingFloat = 1000D,
                .OverrideExpiredPendingIntents = True, .OverrideReason = "Gateway unreachable at close"
            })
            Assert.Equal(CashierShiftStatus.Closed, closeSummary.Shift.Status)
            Dim cancelledIntent = Await rig.IntentSvc.GetPaymentIntentByIdAsync(intent.Id)
            Assert.Equal(PaymentIntentStatus.Cancelled, cancelledIntent.Status)
            Assert.Equal("manager", cancelledIntent.AuthorizedBy)
            Assert.Equal("Gateway unreachable at close", cancelledIntent.OverrideReason)
            Assert.True(cancelledIntent.CancelledAt.HasValue)
        End Function

        <Fact>
        Public Async Function ReconcileTerminalIntents_RecoversCrashedPaidAndStrandedRefundingUnreconciled() As Task
            SignInCashier()
            Dim rig = BuildRig()

            ' 1. Crashed Paid intent
            Dim paidIntent = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })
            rig.IntentStore.Intents(paidIntent.Id).Status = PaymentIntentStatus.Paid
            rig.IntentStore.Intents(paidIntent.Id).GatewayReferenceNumber = "pr-crash-1"

            ' 2. Stranded RefundingUnreconciled intent
            Dim refIntent = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })
            rig.IntentStore.Intents(refIntent.Id).Status = PaymentIntentStatus.RefundingUnreconciled
            rig.IntentStore.Intents(refIntent.Id).GatewayReferenceNumber = "pr-crash-2"
            rig.IntentStore.Intents(refIntent.Id).VoidReason = "Stranded refund"

            Dim rec = Await rig.IntentSvc.ReconcileTerminalIntentsAsync("POS-01", 1)
            Assert.Equal(1, rec.CompletedCount)
            Assert.Equal(1, rec.RefundedCount)
            Assert.Equal(PaymentIntentStatus.Completed, (Await rig.IntentSvc.GetPaymentIntentByIdAsync(paidIntent.Id)).Status)
            Assert.Equal(PaymentIntentStatus.Refunded, (Await rig.IntentSvc.GetPaymentIntentByIdAsync(refIntent.Id)).Status)
        End Function

        <Fact>
        Public Async Function AdditionalCoverage_CreateFailurePollTerminalOverrideReconcilePendingAndFailures() As Task
            SignInCashier()
            Dim rig = BuildRig()

            ' 1. CreatePaymentIntentAsync gateway throw -> TryMarkIntentFailedAsync marks Failed
            rig.Gateway.ThrowOnCreate = New HttpRequestException("Network down")
            Await Assert.ThrowsAsync(Of HttpRequestException)(Function() rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            }))
            Assert.Equal(PaymentIntentStatus.Failed, (Await rig.IntentSvc.GetPaymentIntentByIdAsync(1)).Status)
            rig.Gateway.ThrowOnCreate = Nothing

            ' 2. PollAndCompleteAsync on Expired gateway status & already-terminal / recovery states
            rig.Gateway.NextSessionResult = New GatewaySessionResult() With {.SessionId = "inv_exp_poll", .Status = PaymentIntentStatus.Pending}
            rig.Gateway.NextStatusResult = New GatewaySessionStatusResult() With {.SessionId = "inv_exp_poll", .Status = PaymentIntentStatus.Expired, .RawStatus = "EXPIRED"}
            Dim expIntent = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })
            Dim expPoll = Await rig.IntentSvc.PollAndCompleteAsync(expIntent.Id)
            Assert.True(expPoll.IsTerminal)
            Assert.Equal(PaymentIntentStatus.Expired, expPoll.Intent.Status)
            Assert.True((Await rig.IntentSvc.PollAndCompleteAsync(expIntent.Id)).IsTerminal)

            ' 3. OverrideCancelExpiredPendingIntentAsync (Cashier + Authorizer) + GetBlockingPaymentIntentsForShiftAsync + GetActiveOrUnresolvedIntentsAsync
            rig.Gateway.NextSessionResult = New GatewaySessionResult() With {.SessionId = "inv_ovr_1", .Status = PaymentIntentStatus.Pending}
            Dim ovrIntent = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                },
                .ExpirySeconds = 60
            })
            Assert.Single(Await rig.ShiftSvc.GetBlockingPaymentIntentsForShiftAsync(1))
            Assert.Single(Await rig.IntentSvc.GetActiveOrUnresolvedIntentsAsync("POS-01", 1))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() rig.IntentSvc.OverrideCancelExpiredPendingIntentAsync(ovrIntent.Id, "Too early", "manager"))

            Dim later As DateTime = ovrIntent.ExpiresAt.AddMinutes(1)
            ManilaBusinessClock.SetUtcNowProvider(Function() later)
            Dim ovrCancelled = Await rig.IntentSvc.OverrideCancelExpiredPendingIntentAsync(ovrIntent.Id, "Customer left", "manager")
            Assert.Equal(PaymentIntentStatus.Cancelled, ovrCancelled.Status)
            Assert.Equal("manager", ovrCancelled.AuthorizedBy)
            ManilaBusinessClock.ResetClock()

            ' 4. ReconcilePendingIntentAsync (Paid, Expired-past-ExpiresAt, Unreachable), ReconcilePaidIntentAsync (existing tx),
            '    ReconcileRefundingUnreconciledIntentAsync (Failed -> PaidUnreconciled), and ReconcileRefundingVoidIntentAsync (Failed -> Completed)
            rig.Gateway.NextSessionResult = New GatewaySessionResult() With {.SessionId = "inv_rec_p1", .Status = PaymentIntentStatus.Pending}
            Dim recPendingPaid = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })
            rig.Gateway.NextStatusResult = New GatewaySessionStatusResult() With {.SessionId = "inv_rec_p1", .Status = PaymentIntentStatus.Paid, .PaymentId = "pr-rec-p1"}
            Dim rec1 = Await rig.IntentSvc.ReconcileTerminalIntentsAsync("POS-01", 1)
            Assert.Equal(1, rec1.CompletedCount)

            ' Paid intent that already has a SalesTransaction row -> marks Completed directly
            Dim alreadyTxIntent = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })
            rig.IntentStore.Intents(alreadyTxIntent.Id).Status = PaymentIntentStatus.Paid
            rig.CatStore.Transactions(999) = New SalesTransaction() With {.Id = 999, .PaymentIntentId = alreadyTxIntent.Id, .TransactionNumber = "TX-EXIST"}
            Dim rec2 = Await rig.IntentSvc.ReconcileTerminalIntentsAsync("POS-01", 1)
            Assert.Equal(1, rec2.CompletedCount)

            ' Pending intent past ExpiresAt + gateway still Pending -> ExpireSessionAsync marks Expired
            Dim recPendingExp = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                },
                .ExpirySeconds = 30
            })
            rig.Gateway.NextStatusResult = New GatewaySessionStatusResult() With {.SessionId = "inv_rec_p1", .Status = PaymentIntentStatus.Pending}
            Dim expFuture As DateTime = recPendingExp.ExpiresAt.AddMinutes(2)
            ManilaBusinessClock.SetUtcNowProvider(Function() expFuture)
            Dim rec3 = Await rig.IntentSvc.ReconcileTerminalIntentsAsync("POS-01", 1)
            Assert.Equal(1, rec3.ExpiredOrCancelledCount)
            ManilaBusinessClock.ResetClock()

            ' Stranded RefundingUnreconciled + RefundingVoid with explicit Failed refund -> revert cleanly
            Dim strandedUnrec = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })
            rig.IntentStore.Intents(strandedUnrec.Id).Status = PaymentIntentStatus.RefundingUnreconciled
            rig.IntentStore.Intents(strandedUnrec.Id).GatewayReferenceNumber = "pr-fail-1"

            Dim strandedVoid = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })
            rig.IntentStore.Intents(strandedVoid.Id).Status = PaymentIntentStatus.RefundingVoid
            rig.IntentStore.Intents(strandedVoid.Id).GatewayReferenceNumber = "pr-fail-2"
            rig.IntentStore.Intents(strandedVoid.Id).VoidSalesTransactionId = 999
            rig.IntentStore.Intents(strandedVoid.Id).VoidReason = "Revert test"

            rig.Gateway.NextRefundResult = New GatewayRefundResult() With {.Status = GatewayRefundStatus.Failed, .FailureMessage = "INVALID", .RawStatus = "FAILED"}
            Dim rec4 = Await rig.IntentSvc.ReconcileTerminalIntentsAsync("POS-01", 1)
            Assert.Equal(PaymentIntentStatus.PaidUnreconciled, (Await rig.IntentSvc.GetPaymentIntentByIdAsync(strandedUnrec.Id)).Status)
            Assert.Equal(PaymentIntentStatus.Completed, (Await rig.IntentSvc.GetPaymentIntentByIdAsync(strandedVoid.Id)).Status)
            Assert.Contains(rec4.UnreconciledIntents, Function(i) i.Id = strandedUnrec.Id)

            ' Unreachable Pending intent during reconcile
            Dim unreachPending = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })
            rig.Gateway.ThrowOnStatus = New HttpRequestException("Offline")
            Dim rec5 = Await rig.IntentSvc.ReconcileTerminalIntentsAsync("POS-01", 1)
            Assert.Equal(1, rec5.UnreachablePendingCount)
            Assert.Equal(PaymentIntentStatus.Pending, (Await rig.IntentSvc.GetPaymentIntentByIdAsync(unreachPending.Id)).Status)

            ' ReconcilePendingIntentAsync: gateway reports Expired, and Paid -> PaidUnreconciled; ReconcileRefundingVoidIntentAsync: Pending refund
            rig.Gateway.ThrowOnStatus = Nothing
            rig.Gateway.NextStatusResult = New GatewaySessionStatusResult() With {.SessionId = "inv_rec_p1", .Status = PaymentIntentStatus.Expired}
            Dim rec6 = Await rig.IntentSvc.ReconcileTerminalIntentsAsync("POS-01", 1)
            Assert.Equal(1, rec6.ExpiredOrCancelledCount)

            Dim unrecFromPending = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01", .ShiftId = 1, .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 120D, .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })
            rig.CatStore.Batches(10).QuantityRemaining = 0
            rig.Gateway.NextStatusResult = New GatewaySessionStatusResult() With {.SessionId = "inv_rec_p1", .Status = PaymentIntentStatus.Paid, .PaymentId = "pr-unrec-p"}

            rig.IntentStore.Intents(strandedVoid.Id).Status = PaymentIntentStatus.RefundingVoid
            rig.Gateway.NextRefundResult = New GatewayRefundResult() With {.Status = GatewayRefundStatus.Pending, .RawStatus = "PENDING"}
            Dim rec7 = Await rig.IntentSvc.ReconcileTerminalIntentsAsync("POS-01", 1)
            Assert.Equal(1, rec7.TransitionedToUnreconciledCount)
            Assert.Equal(1, rec7.StillPendingRecoveryCount)

            rig.Gateway.ThrowOnRefund = New HttpRequestException("Refund endpoint unreachable")
            Dim rec8 = Await rig.IntentSvc.ReconcileTerminalIntentsAsync("POS-01", 1)
            Assert.Equal(1, rec8.StillPendingRecoveryCount)
        End Function

        <Fact>
        Public Async Function XenditGatewayClient_MapSessionStatus_HandlesSucceededAndVoided() As Task
            Dim responses As New Queue(Of String)(New String() {
                "{""id"":""inv_1"",""status"":""SUCCEEDED"",""invoice_url"":""https://checkout.xendit.co/1""}",
                "{""id"":""inv_2"",""status"":""VOIDED"",""invoice_url"":""https://checkout.xendit.co/2""}"
            })
            Dim handler As New FakeHttpMessageHandler(
                Function(req, rawBody)
                    Dim body As String = responses.Dequeue()
                    Return New HttpResponseMessage(Net.HttpStatusCode.OK) With {
                        .Content = New StringContent(body, Text.Encoding.UTF8, "application/json")
                    }
                End Function)
            Using client As New XenditGatewayClient(
                New PaymentGatewayOptions() With {.Provider = "Xendit", .SecretKey = "xnd_test_key", .BaseUrl = "https://api.xendit.co"},
                handler)

                Dim s1 = Await client.GetSessionStatusAsync("inv_1")
                Assert.Equal(PaymentIntentStatus.Paid, s1.Status)

                Dim s2 = Await client.GetSessionStatusAsync("inv_2")
                Assert.Equal(PaymentIntentStatus.Cancelled, s2.Status)
            End Using
        End Function

        <Fact>
        Public Async Function TerminalId_Exceeding32Chars_ThrowsArgumentException() As Task
            SignInCashier()
            Dim rig = BuildRig()
            Dim longTerminal As New String("T"c, 33)

            Await Assert.ThrowsAsync(Of ArgumentException)(Function() rig.CheckoutSvc.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = longTerminal,
                .ShiftId = 1,
                .PaymentMethod = PaymentMethod.Cash,
                .AmountTendered = 1120D,
                .ExpectedIsVatRegistered = True,
                .ExpectedVatAmount = 120D,
                .ExpectedGrandTotal = 1120D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
            }))

            Await Assert.ThrowsAsync(Of ArgumentException)(Function() rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = longTerminal,
                    .ShiftId = 1,
                    .PaymentMethod = PaymentMethod.GCash,
                    .ExpectedIsVatRegistered = True,
                    .ExpectedVatAmount = 120D,
                    .ExpectedGrandTotal = 1120D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            }))
        End Function

        <Fact>
        Public Async Function PaymentIntentService_RoundTripsDiscountCategoryThroughCartSnapshotJson() As Task
            SignInCashier()
            Dim rig = BuildRig()
            Dim expectedCalc = VISTA.PointOfSale.Calculators.PosVatAndDiscountCalculator.ComputeCheckoutLines(
                {New CheckoutCalculationInput() With {.ProductId = 1, .Quantity = 1, .UnitPrice = 1120D, .Treatment = VatTreatment.Vatable}},
                120D,
                rig.RecStore.VatConfig)

            Dim intent = Await rig.IntentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                .CheckoutRequest = New CheckoutRequest() With {
                    .TerminalId = "POS-01",
                    .ShiftId = 1,
                    .PaymentMethod = PaymentMethod.GCash,
                    .CartDiscountAmount = 120D,
                    .DiscountCategory = "Loyalty / Suki",
                    .ExpectedIsVatRegistered = True,
                    .ExpectedVatAmount = expectedCalc.VatAmount,
                    .ExpectedGrandTotal = expectedCalc.GrandTotal,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1120D}}
                }
            })

            Assert.Contains("""DiscountCategory"":""Loyalty / Suki""", intent.CartSnapshotJson, StringComparison.Ordinal)
            rig.Gateway.NextStatusResult = New GatewaySessionStatusResult() With {.SessionId = intent.GatewaySessionId, .Status = PaymentIntentStatus.Paid, .PaymentId = "pr-cat-1"}
            Dim rec = Await rig.IntentSvc.ReconcileTerminalIntentsAsync("POS-01", 1)
            Assert.Equal(1, rec.CompletedCount)
            Dim checkoutLog = rig.CatStore.ActivityLogs.Last(Function(l) l.ActionType = ActivityActionTypes.POS_CHECKOUT)
            Assert.Contains("Loyalty / Suki", checkoutLog.Summary, StringComparison.Ordinal)
        End Function

        <Fact>
        Public Sub ResolveRefundTargetReference_PrefersInvoiceSessionIdOverEwcAndPreservesPaymentRequestId()
            Assert.Equal(String.Empty, PaymentIntentService.ResolveRefundTargetReference(Nothing))

            Dim ewcIntent As New PaymentIntent() With {
                .GatewaySessionId = "6b22671771b2f6e2aba8828f",
                .GatewayReferenceNumber = "ewc_25cd909b-1614-4a82-a6c2-389cd1660871"
            }
            Assert.Equal("6b22671771b2f6e2aba8828f", PaymentIntentService.ResolveRefundTargetReference(ewcIntent))

            Dim prIntent As New PaymentIntent() With {
                .GatewaySessionId = "6b22671771b2f6e2aba8828f",
                .GatewayReferenceNumber = "pr-90392f42-d98a-49ef-a7f3-abcezas123"
            }
            Assert.Equal("pr-90392f42-d98a-49ef-a7f3-abcezas123", PaymentIntentService.ResolveRefundTargetReference(prIntent))

            Dim fallbackIntent As New PaymentIntent() With {
                .GatewaySessionId = "",
                .GatewayReferenceNumber = "ewc_only_ref"
            }
            Assert.Equal("ewc_only_ref", PaymentIntentService.ResolveRefundTargetReference(fallbackIntent))
            Assert.Equal("vista-refund-1-6b226bad756d5b74e49dea76", PaymentIntentService.BuildRefundIdempotencyKey(1, "6b226bad756d5b74e49dea76"))
        End Sub

        <Fact>
        Public Async Function XenditGatewayClient_CreateRefundAsync_PollsPendingToSucceeded() As Task
            Dim pollCount As Integer = 0
            Dim handler As New FakeHttpMessageHandler(
                Function(req As HttpRequestMessage, body As String) As HttpResponseMessage
                    If req.Method = HttpMethod.Post AndAlso req.RequestUri.AbsolutePath = "/refunds" Then
                        Return JsonResponse(HttpStatusCode.OK, New With {.id = "rfd_poll_1", .status = "PENDING"})
                    End If
                    If req.Method = HttpMethod.Get AndAlso req.RequestUri.AbsolutePath = "/refunds/rfd_poll_1" Then
                        pollCount += 1
                        Dim st As String = If(pollCount >= 2, "SUCCEEDED", "PENDING")
                        Return JsonResponse(HttpStatusCode.OK, New With {.id = "rfd_poll_1", .status = st})
                    End If
                    Return JsonResponse(HttpStatusCode.NotFound, New With {.message = "Not found"})
                End Function)

            Dim opts As New PaymentGatewayOptions() With {.Provider = "Xendit", .SecretKey = "xnd_dev_poll", .BaseUrl = "https://api.xendit.co"}
            Using client As New XenditGatewayClient(opts, handler, refundPollDelayMs:=10)
                Dim res = Await client.CreateRefundAsync("6b22671771b2f6e2aba8828f", 1187.50D, "Void test", "vista-refund-poll-1")
                Assert.Equal(GatewayRefundStatus.Succeeded, res.Status)
                Assert.Equal("rfd_poll_1", res.RefundId)
                Assert.Equal(2, pollCount)
            End Using
        End Function
    End Class
End Namespace
