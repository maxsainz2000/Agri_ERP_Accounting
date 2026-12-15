Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Text
Imports System.Text.Json
Imports MySqlConnector
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Exporting
Imports VISTA.PointOfSale.Repositories
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports Xunit

Namespace Wave2
    <Collection("SessionContext")>
    Public Class Wave2PosHardeningTests
        Implements IDisposable

        Public Sub New()
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        <Fact>
        Public Sub PosPdfReportExporter_RendersSoaWithReturns_ReturnSlip_And_PaymentReceipt()
            Dim acc As New CreditAccount() With {
                .Id = 1,
                .CustomerName = "Juan Dela Cruz",
                .TotalCreditExtended = 1000D,
                .TotalPaymentsReceived = 300D,
                .CurrentBalance = 500D
            }
            Dim returns As CreditReturnHistoryItem() = {
                New CreditReturnHistoryItem() With {
                    .ReturnDate = DateTime.UtcNow,
                    .TransactionNumber = "TX-001",
                    .ProductName = "Urea 46-0-0",
                    .QuantityReturned = 1,
                    .RefundAmount = 200D,
                    .AuthorizedBy = "manager"
                }
            }
            Dim soa = PosPdfReportExporter.GenerateCustomerSoaPdf(acc, Array.Empty(Of CreditTransactionHistoryItem)(), Array.Empty(Of CreditPayment)(), Nothing, returns)
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(soa.PdfBytes, 0, 5))

            Dim slip = PosPdfReportExporter.GenerateSalesReturnSlipPdf(New SalesReturnSlipDto() With {
                .TransactionNumber = "TX-001",
                .ReceiptNumber = "OR-2026-0001",
                .ReturnDate = DateTime.UtcNow,
                .CustomerName = "Juan Dela Cruz",
                .RefundMethod = "Credit",
                .ProcessedBy = "cashier",
                .Lines = {New SalesReturnSlipLineDto() With {.ProductName = "Urea", .QuantityReturned = 1, .UnitPrice = 200D, .RefundAmount = 200D, .IsRestocked = True, .Reason = "Damaged", .AuthorizedBy = "manager"}}
            })
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(slip.PdfBytes, 0, 5))

            Dim pmt = PosPdfReportExporter.GenerateCreditPaymentReceiptPdf(New CreditPaymentReceiptDto() With {
                .PaymentId = 15,
                .CustomerName = "Juan Dela Cruz",
                .PaymentDate = DateTime.UtcNow,
                .PaymentMethod = PaymentMethod.Cash,
                .PaymentAmount = 300D,
                .PreviousBalance = 800D,
                .NewBalance = 500D,
                .ReceivedBy = "cashier"
            })
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pmt.PdfBytes, 0, 5))
        End Sub

        <Fact>
        Public Sub CreditManagementService_And_Control_UseFifoOverdueIdsAndPreset()
            Dim creditStore As New Services.FakeCreditStore()
            Dim svc As New CreditManagementService(New Services.FakePosTxRunner(), creditStore, New Services.FakeCatalogAndSalesStore())
            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()

            Dim accounts As CreditAccount() = {
                New CreditAccount() With {.Id = 1, .CurrentBalance = 500D, .LastTransactionDate = nowUtc.AddDays(-2)},
                New CreditAccount() With {.Id = 2, .CurrentBalance = 300D, .LastTransactionDate = nowUtc.AddDays(-2)}
            }
            Dim fifoOverdue As New HashSet(Of Integer) From {1}
            Dim stats = svc.GetCreditSummaryStats(accounts, fifoOverdue)
            Assert.Equal(800D, stats.TotalOutstanding)
            Assert.Equal(1, stats.OverdueCount)

            Using ctrl As New CreditManagementControl(svc, isReadOnly:=False)
                ctrl.ApplyFilterPreset("Overdue")
            End Using
        End Sub

        <Fact>
        Public Sub CheckoutRequest_SerializesDiscountAuthorizedBy()
            Dim req As New CheckoutRequest() With {
                .TerminalId = "POS-01",
                .CartDiscountAmount = 500D,
                .DiscountCategory = "Bulk / Wholesale",
                .DiscountAuthorizedBy = "manager"
            }
            Dim json As String = JsonSerializer.Serialize(req)
            Dim roundTrip = JsonSerializer.Deserialize(Of CheckoutRequest)(json)
            Assert.Equal("manager", roundTrip.DiscountAuthorizedBy)
        End Sub

        <Trait("Category", "CUJ")>
        <Fact>
        Public Async Function Wave2Cuj_SoaReturnMath_FifoOverdue_And_HighDiscountOverride() As Task
            Dim posConn As String = Environment.GetEnvironmentVariable("VISTA_TEST_CONN_POS")
            Dim adminConn As String = Environment.GetEnvironmentVariable("VISTA_TEST_CONN_ADMIN")
            Assert.False(String.IsNullOrWhiteSpace(posConn))
            Assert.False(String.IsNullOrWhiteSpace(adminConn))

            Dim factory As New DbConnectionFactory(posConn)
            Dim txRunner As New MySqlPosTransactionRunner(factory)
            Dim catStore As New PosCatalogAndSalesStore(factory)
            Dim creditStore As New PosCreditStore(factory)
            Dim recStore As New PosReceiptAndVatStore(factory)
            Dim shiftStore As New PosShiftAndPaymentIntentStore(factory)
            Dim chkSvc As New CheckoutService(txRunner, catStore, creditStore, recStore, shiftStore)
            Dim credSvc As New CreditManagementService(txRunner, creditStore, catStore, shiftStore)

            Using admin As New MySqlConnection(adminConn)
                admin.Open()
                Try
                    Using prep As MySqlCommand = admin.CreateCommand()
                        prep.CommandText =
                            "UPDATE Inv_StockBatches SET QuantityRemaining = 0, RemainingGlCost = 0 WHERE Id > 0; " &
                            "INSERT INTO Inv_StockBatches (ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, SourceApp, CreatedBy, CreatedAt, RowVersion) " &
                            "VALUES (11, 10, 10, 500.0000, 5000.00, 5000.00, DATE_SUB(UTC_TIMESTAMP(6), INTERVAL 45 DAY), 'VISTA.Procurement', 'p_clerk', UTC_TIMESTAMP(6), 1); " &
                            "UPDATE Pos_CreditAccounts SET CurrentBalance = 0, TotalCreditExtended = 0, TotalPaymentsReceived = 0, IsBlocked = 0, LastTransactionDate = NULL, RowVersion = 1 WHERE Id = 1; " &
                            "UPDATE Pos_CashierShifts SET Status = 2, ClosedAtUtc = COALESCE(ClosedAtUtc, UTC_TIMESTAMP(6)) WHERE Status = 1; " &
                            "UPDATE Sys_UserAccounts SET LastPasswordChangeAt = UTC_TIMESTAMP(6) WHERE Username = 'manager'; " &
                            "INSERT INTO Pos_CashierShifts (TerminalId, CashierUserId, Status, OpeningFloat, OpenedAtUtc, RowVersion) VALUES ('POS-W2', 6, 1, 500.00, UTC_TIMESTAMP(6), 1);"
                        prep.ExecuteNonQuery()
                    End Using

                    Dim shift = Await shiftStore.GetOpenShiftForTerminalAsync("POS-W2")
                    Assert.NotNull(shift)

                    SessionContext.InitializeSession(6, "cashier", UserRole.Cashier, {
                        PermissionCodes.POS_VIEW,
                        PermissionCodes.POS_CHECKOUT,
                        PermissionCodes.POS_CREDIT_MANAGE,
                        PermissionCodes.POS_SHIFT_OPERATE
                    })

                    ' 1. >20% cashier discount blocked without DiscountAuthorizedBy
                    Dim blockedReq As New CheckoutRequest() With {
                        .TerminalId = "POS-W2",
                        .ShiftId = shift.Id,
                        .Items = {New CheckoutItemRequest() With {.ProductId = 11, .Quantity = 1, .ExpectedUnitPrice = 1950D}},
                        .CartDiscountAmount = 500D,
                        .DiscountCategory = "Manual",
                        .ExpectedIsVatRegistered = False,
                        .ExpectedVatAmount = 0D,
                        .ExpectedGrandTotal = 1450D,
                        .PaymentMethod = PaymentMethod.Cash,
                        .AmountTendered = 1500D
                    }
                    Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() chkSvc.CompleteCheckoutAsync(blockedReq))

                    ' 2. With DiscountAuthorizedBy = "manager" -> succeeds and logs to Sys_ActivityLogs
                    blockedReq.DiscountAuthorizedBy = "manager"
                    Dim res = Await chkSvc.CompleteCheckoutAsync(blockedReq)
                    Assert.True(res.Transaction.Id > 0)

                    Using logCmd As MySqlCommand = admin.CreateCommand()
                        logCmd.CommandText = "SELECT Summary FROM Sys_ActivityLogs WHERE ActionType = 'POS_CHECKOUT' AND EntityId = @eid ORDER BY Id DESC LIMIT 1;"
                        logCmd.Parameters.AddWithValue("@eid", res.Transaction.Id.ToString())
                        Dim summary = Convert.ToString(logCmd.ExecuteScalar())
                        Assert.Contains("Auth: manager", summary)
                    End Using

                    ' 3. Backdated credit sale + partial payment preserves FIFO >= 30d overdue + credit return ties SOA
                    Dim backdatedReq As New CheckoutRequest() With {
                        .TerminalId = "POS-W2",
                        .ShiftId = shift.Id,
                        .CustomerName = "Juan Dela Cruz",
                        .CreditAccountId = 1,
                        .Items = {New CheckoutItemRequest() With {.ProductId = 11, .Quantity = 2, .ExpectedUnitPrice = 1950D}},
                        .ExpectedIsVatRegistered = False,
                        .ExpectedVatAmount = 0D,
                        .ExpectedGrandTotal = 3900D,
                        .PaymentMethod = PaymentMethod.Credit,
                        .AmountTendered = 0D
                    }
                    Dim creditSale = Await chkSvc.CompleteCheckoutAsync(backdatedReq)

                    Using backdateCmd As MySqlCommand = admin.CreateCommand()
                        backdateCmd.CommandText = "UPDATE Pos_SalesTransactions SET TransactionDate = DATE_SUB(UTC_TIMESTAMP(6), INTERVAL 40 DAY) WHERE Id = @txId;"
                        backdateCmd.Parameters.AddWithValue("@txId", creditSale.Transaction.Id)
                        backdateCmd.ExecuteNonQuery()
                    End Using

                    Dim acc = Await credSvc.GetAccountByIdAsync(1)
                    Dim pmtId As Integer = Await credSvc.RecordPaymentAsync(New RecordCreditPaymentRequest() With {
                        .CreditAccountId = 1,
                        .ExpectedRowVersion = acc.RowVersion,
                        .ShiftId = shift.Id,
                        .Amount = 400D,
                        .PaymentMethod = PaymentMethod.Cash,
                        .Notes = "Partial payment"
                    })
                    Assert.True(pmtId > 0)

                    Dim aging = Await credSvc.GetArAgingSummaryAsync()
                    Dim juanAging = aging.Rows.First(Function(r) r.CreditAccountId = 1)
                    Assert.True(juanAging.AgeDays >= 30, $"Expected FIFO AgeDays >= 30 after partial payment, got {juanAging.AgeDays}.")

                    Dim retSvc As New SalesReturnService(txRunner, catStore, creditStore, shiftStore)
                    Await retSvc.ProcessReturnAsync(New ReturnRequest() With {
                        .OriginalTransactionId = creditSale.Transaction.Id,
                        .ShiftId = shift.Id,
                        .ProductId = 11,
                        .QuantityReturned = 1,
                        .Reason = "Damaged bag",
                        .IsRestocked = True,
                        .AuthorizedBy = "manager"
                    })

                    Dim accAfter = Await credSvc.GetAccountByIdAsync(1)
                    Dim creditReturns = Await credSvc.GetCreditReturnsByAccountAsync(1)
                    Assert.Single(creditReturns)
                    Assert.Equal(accAfter.TotalCreditExtended - creditReturns.Sum(Function(r) r.RefundAmount) - accAfter.TotalPaymentsReceived, accAfter.CurrentBalance)
                Finally
                    Using restoreCmd As MySqlCommand = admin.CreateCommand()
                        restoreCmd.CommandText =
                            "UPDATE Pos_CashierShifts SET Status = 2, ClosedAtUtc = COALESCE(ClosedAtUtc, UTC_TIMESTAMP(6)) WHERE Status = 1; " &
                            "UPDATE Sys_UserAccounts SET LastPasswordChangeAt = NULL WHERE Username = 'manager'; " &
                            "DELETE FROM Pos_CreditPayments WHERE CreditAccountId = 1; " &
                            "UPDATE Pos_CreditAccounts SET CurrentBalance = 0, TotalCreditExtended = 0, TotalPaymentsReceived = 0, IsBlocked = 0, LastTransactionDate = NULL, RowVersion = 1 WHERE Id = 1;"
                        restoreCmd.ExecuteNonQuery()
                    End Using
                End Try
            End Using
        End Function
    End Class
End Namespace
