Option Strict On
Option Explicit On
Option Compare Binary

Imports MySqlConnector
Imports VISTA.PointOfSale.Calculators
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Repositories
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports Xunit

Namespace Database
    <Trait("Category", "CUJ")>
    <Collection("SessionContext")>
    Public Class PosCujTests
        Implements IDisposable

        Public Sub New()
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Private Shared Function RequireConn(envName As String) As String
            Dim value As String = Environment.GetEnvironmentVariable(envName)
            Assert.False(String.IsNullOrWhiteSpace(value), $"Environment variable '{envName}' must be set for CUJ tests.")
            Return value
        End Function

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

        Private Shared Sub RestoreBaseline(adminConnStr As String)
            Using conn As New MySqlConnection(adminConnStr)
                conn.Open()
                Dim stmts As String() = {
                    "UPDATE Inv_StockBatches SET QuantityRemaining = 0, RemainingGlCost = 0.00 WHERE Id > 0;",
                    "UPDATE Inv_Products SET RetailPrice = 1250.0000, DefaultVatTreatment = 0, IsActive = 1, IsDeleted = 0, RowVersion = 1 WHERE Id = 1;",
                    "UPDATE Inv_Products SET RetailPrice = 1950.0000, DefaultVatTreatment = 1, IsActive = 1, IsDeleted = 0, RowVersion = 1 WHERE Id = 11;",
                    "UPDATE Inv_Products SET RetailPrice = 1200.0000, DefaultVatTreatment = 1, IsActive = 1, IsDeleted = 0, RowVersion = 1 WHERE Id = 12;",
                    "DELETE FROM Pos_CreditPayments WHERE CreditAccountId BETWEEN 1 AND 3;",
                    "UPDATE Pos_CreditAccounts SET CurrentBalance = 0.0000, TotalCreditExtended = 0.0000, TotalPaymentsReceived = 0.0000, IsBlocked = 0, LastTransactionDate = NULL, IsDeleted = 0, RowVersion = 1 WHERE Id BETWEEN 1 AND 3;",
                    "UPDATE Pos_PaymentIntents SET Status = 'Cancelled', CancelledAt = COALESCE(CancelledAt, UTC_TIMESTAMP(6)), RowVersion = RowVersion + 1 WHERE Status IN ('Pending','Paid','PaidUnreconciled','RefundingUnreconciled','RefundingVoid');",
                    "UPDATE Pos_CashierShifts SET Status = 2, ClosedAtUtc = COALESCE(ClosedAtUtc, UTC_TIMESTAMP(6)), RowVersion = RowVersion + 1 WHERE Status = 1;",
                    "UPDATE Pos_VatConfiguration SET IsVatRegistered = 0, VatRate = 0.1200, NonVatPercentageTaxRate = 0.0300, BusinessTIN = NULL, BusinessName = 'Villon Farm Supply', BusinessAddress = NULL, RowVersion = 1 WHERE Id = 1;",
                    "UPDATE Acc_FinancialPeriods SET IsClosed = 0 WHERE PeriodType = 'Monthly';",
                    "UPDATE Sys_UserAccounts SET FailedLoginAttempts = 0, LockedUntil = NULL, IsActive = 1, LastPasswordChangeAt = NULL, RowVersion = 1 WHERE Id BETWEEN 1 AND 7;"
                }
                For Each sql As String In stmts
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = sql
                        cmd.ExecuteNonQuery()
                    End Using
                Next
            End Using
        End Sub

        Private Shared Sub SeedFreshStockBatches(adminConnStr As String)
            Using conn As New MySqlConnection(adminConnStr)
                conn.Open()
                Dim stmts As String() = {
                    "UPDATE Inv_Products SET RetailPrice = 1344.0000, DefaultVatTreatment = 0 WHERE Id = 1;",
                    "UPDATE Inv_Products SET RetailPrice = 656.0000, DefaultVatTreatment = 1 WHERE Id = 11;",
                    "UPDATE Inv_Products SET RetailPrice = 500.0000, DefaultVatTreatment = 1 WHERE Id = 12;",
                    "INSERT INTO Inv_StockBatches (ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, SourceApp, CreatedBy, CreatedAt, RowVersion) VALUES " &
                    "(1, 20, 20, 1000.0000, 20000.00, 20000.00, DATE_SUB(UTC_TIMESTAMP(6), INTERVAL 5 DAY), 'VISTA.Procurement', 'p_clerk', UTC_TIMESTAMP(6), 1), " &
                    "(11, 20, 20, 500.0000, 10000.00, 10000.00, DATE_SUB(UTC_TIMESTAMP(6), INTERVAL 5 DAY), 'VISTA.Procurement', 'p_clerk', UTC_TIMESTAMP(6), 1), " &
                    "(12, 10, 10, 400.0000, 4000.00, 4000.00, DATE_SUB(UTC_TIMESTAMP(6), INTERVAL 5 DAY), 'VISTA.Procurement', 'p_clerk', UTC_TIMESTAMP(6), 1);"
                }
                For Each sql As String In stmts
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = sql
                        cmd.ExecuteNonQuery()
                    End Using
                Next
            End Using
        End Sub

        <Fact>
        Public Async Function Cuj1To4_LiveVistaTestFlows_PassEndToEnd() As Task
            Dim posConn As String = RequireConn("VISTA_TEST_CONN_POS")
            Dim adminConn As String = RequireConn("VISTA_TEST_CONN_ADMIN")

            RestoreBaseline(adminConn)
            SeedFreshStockBatches(adminConn)

            Dim posFactory As New DbConnectionFactory(posConn)
            Dim txRunner As New MySqlPosTransactionRunner(posFactory)
            Dim catStore As New PosCatalogAndSalesStore(posFactory)
            Dim credStore As New PosCreditStore(posFactory)
            Dim recStore As New PosReceiptAndVatStore(posFactory)
            Dim shiftStore As New PosShiftAndPaymentIntentStore(posFactory)

            Dim authSvc As New AuthenticationService(posFactory)
            Dim chkSvc As New CheckoutService(txRunner, catStore, credStore, recStore, shiftStore)
            Dim credSvc As New CreditManagementService(txRunner, credStore, catStore, shiftStore)
            Dim retSvc As New SalesReturnService(txRunner, catStore, credStore, shiftStore)
            Dim voidSvc As New VoidTransactionService(txRunner, catStore, credStore, shiftStore)
            Dim shiftSvc As New CashierShiftService(txRunner, shiftStore, catStore)
            Dim intSvc As New ReceiptIntegrityService(recStore)
            Dim sumSvc As New DailySummaryService(catStore)
            Dim vatSvc As New VatSettingsService(txRunner, catStore, recStore)

            Try
                ' 1. Role Gate & Manager Override DB Checks
                For Each nonPosUser As String In {"p_clerk", "inv_clerk", "accountant"}
                    Dim authRes = Await authSvc.AuthenticateAsync(nonPosUser, "Vista2026!")
                    Assert.True(authRes.Succeeded)
                    Assert.False(LoginForm.EnforcePosRoleGate())
                    Assert.False(SessionContext.IsAuthenticated)
                Next

                ' Owner read-only check
                Dim ownerAuth = Await authSvc.AuthenticateAsync("owner", "Vista2026!")
                Assert.True(ownerAuth.Succeeded)
                Assert.True(LoginForm.EnforcePosRoleGate())
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() chkSvc.CompleteCheckoutAsync(New CheckoutRequest()))

                ' Rotate manager password in vista_test so VerifyManagerOverrideAsync passes
                Using conn As New MySqlConnection(adminConn)
                    conn.Open()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "UPDATE Sys_UserAccounts SET LastPasswordChangeAt = UTC_TIMESTAMP(6) WHERE Username = 'manager';"
                        cmd.ExecuteNonQuery()
                    End Using
                End Using
                Dim overrideRes = Await authSvc.VerifyManagerOverrideAsync("manager", "Vista2026!")
                Assert.True(overrideRes.Authorized)
                Assert.Equal("manager", overrideRes.ManagerUsername)

                ' 2. VAT Governance (Manager updates singleton Pos_VatConfiguration)
                SignInManager()
                Dim currentVat = Await vatSvc.GetCurrentAsync()
                Dim updatedVat = Await vatSvc.UpdateAsync(New UpdateVatSettingsRequest() With {
                    .ExpectedRowVersion = currentVat.RowVersion,
                    .IsVatRegistered = True,
                    .BusinessTIN = "123-456-789-00000",
                    .VatRate = 0.1200D,
                    .NonVatPercentageTaxRate = 0.0300D,
                    .BusinessName = "Villon Farm Supply",
                    .BusinessAddress = "Bukidnon"
                })
                Assert.True(updatedVat.IsVatRegistered)
                Assert.Equal("123-456-789-00000", updatedVat.BusinessTIN)

                ' 3. CUJ 1: Mixed-VAT Checkout & Multi-Terminal Concurrent Checkout
                SignInCashier()
                Dim expectedCalc = PosVatAndDiscountCalculator.ComputeCheckoutLines(
                    {
                        New CheckoutCalculationInput() With {.ProductId = 1, .Quantity = 2, .UnitPrice = 1344.00D, .Treatment = VatTreatment.Vatable},
                        New CheckoutCalculationInput() With {.ProductId = 11, .Quantity = 1, .UnitPrice = 656.00D, .Treatment = VatTreatment.Exempt}
                    },
                    100.00D,
                    updatedVat)
                Dim req1 As New CheckoutRequest() With {
                    .TerminalId = "POS-01",
                    .PaymentMethod = PaymentMethod.Cash,
                    .AmountTendered = 3500.00D,
                    .CartDiscountAmount = 100.00D,
                    .DiscountCategory = "Bulk / Wholesale",
                    .ExpectedIsVatRegistered = True,
                    .ExpectedVatAmount = expectedCalc.VatAmount,
                    .ExpectedGrandTotal = expectedCalc.GrandTotal,
                    .Items = {
                        New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 2, .ExpectedUnitPrice = 1344.00D},
                        New CheckoutItemRequest() With {.ProductId = 11, .Quantity = 1, .ExpectedUnitPrice = 656.00D}
                    }
                }
                Dim req2 As New CheckoutRequest() With {
                    .TerminalId = "POS-02",
                    .PaymentMethod = PaymentMethod.GCash,
                    .AmountTendered = 1344.00D,
                    .CartDiscountAmount = 0D,
                    .ExpectedIsVatRegistered = True,
                    .ExpectedVatAmount = 144.00D,
                    .ExpectedGrandTotal = 1344.00D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344.00D}}
                }
                Dim concurrentResults = Await Task.WhenAll(chkSvc.CompleteCheckoutAsync(req1), chkSvc.CompleteCheckoutAsync(req2))
                Dim tx1 = concurrentResults(0).Transaction
                Dim rec1 = concurrentResults(0).Receipt
                Dim rec2 = concurrentResults(1).Receipt
                Assert.NotEqual(rec1.ReceiptNumber, rec2.ReceiptNumber)
                Dim seq1 As Integer = Integer.Parse(rec1.ReceiptNumber.Split("-"c).Last())
                Dim seq2 As Integer = Integer.Parse(rec2.ReceiptNumber.Split("-"c).Last())
                Assert.Equal(1, Math.Abs(seq2 - seq1))

                Dim verify1 = Await intSvc.VerifyReceiptForInspectionOrReprintAsync(rec1.Id)
                Dim verify2 = Await intSvc.VerifyReceiptForInspectionOrReprintAsync(rec2.Id)
                Assert.True(verify1.IsValid)
                Assert.True(verify2.IsValid)

                ' 4. CUJ 2: Utang Credit Gate & Settlement
                Dim creditSale = Await chkSvc.CompleteCheckoutAsync(New CheckoutRequest() With {
                    .TerminalId = "POS-01",
                    .PaymentMethod = PaymentMethod.Credit,
                    .CreditAccountId = 2,
                    .ExpectedIsVatRegistered = True,
                    .ExpectedVatAmount = 144.00D,
                    .ExpectedGrandTotal = 1344.00D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344.00D}}
                })
                Await Assert.ThrowsAsync(Of CreditBlockedException)(Function() chkSvc.CompleteCheckoutAsync(New CheckoutRequest() With {
                    .TerminalId = "POS-01",
                    .PaymentMethod = PaymentMethod.Credit,
                    .CreditAccountId = 2,
                    .ExpectedIsVatRegistered = True,
                    .ExpectedVatAmount = 144.00D,
                    .ExpectedGrandTotal = 1344.00D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344.00D}}
                }))

                Dim acc2 = Await credSvc.GetAccountByIdAsync(2)
                Assert.True(acc2.IsBlocked)
                Await credSvc.RecordPaymentAsync(New RecordCreditPaymentRequest() With {.CreditAccountId = 2, .ExpectedRowVersion = acc2.RowVersion, .Amount = 1000.00D, .PaymentMethod = PaymentMethod.GCash})
                acc2 = Await credSvc.GetAccountByIdAsync(2)
                Assert.True(acc2.IsBlocked)
                Assert.Equal(344.0000D, acc2.CurrentBalance)
                Await credSvc.RecordPaymentAsync(New RecordCreditPaymentRequest() With {.CreditAccountId = 2, .ExpectedRowVersion = acc2.RowVersion, .Amount = 344.00D, .PaymentMethod = PaymentMethod.BankTransfer})
                acc2 = Await credSvc.GetAccountByIdAsync(2)
                Assert.False(acc2.IsBlocked)
                Assert.Equal(0.0000D, acc2.CurrentBalance)

                ' Backdate Account 3 (>= 30d overdue) and assert GetCreditSummaryStats
                Using conn As New MySqlConnection(adminConn)
                    conn.Open()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "UPDATE Pos_CreditAccounts SET CurrentBalance = 250.0000, TotalCreditExtended = 250.0000, IsBlocked = 1, LastTransactionDate = DATE_SUB(UTC_TIMESTAMP(6), INTERVAL 35 DAY) WHERE Id = 3;"
                        cmd.ExecuteNonQuery()
                    End Using
                End Using
                Dim credStats = credSvc.GetCreditSummaryStats(Await credSvc.GetAccountsAsync())
                Assert.True(credStats.OverdueCount >= 1)
                Assert.True(credStats.TotalOutstanding >= 250.0000D)

                ' 5. CUJ 3: Tamper Detection, Cashier Return (with Manager Override) & Manager Void
                Dim tamperSale = Await chkSvc.CompleteCheckoutAsync(New CheckoutRequest() With {
                    .TerminalId = "POS-01",
                    .PaymentMethod = PaymentMethod.Cash,
                    .AmountTendered = 500.00D,
                    .ExpectedIsVatRegistered = True,
                    .ExpectedVatAmount = 0D,
                    .ExpectedGrandTotal = 500.00D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 12, .Quantity = 1, .ExpectedUnitPrice = 500.00D}}
                })
                Using conn As New MySqlConnection(adminConn)
                    conn.Open()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "UPDATE Pos_SalesTransactionLines SET UnitPrice = 999.0000 WHERE TransactionId = @txId;"
                        cmd.Parameters.AddWithValue("@txId", tamperSale.Transaction.Id)
                        cmd.ExecuteNonQuery()
                    End Using
                End Using
                Dim tamperCheck = Await intSvc.VerifyReceiptForInspectionOrReprintAsync(tamperSale.Receipt.Id)
                Assert.False(tamperCheck.IsValid)
                Assert.Equal("PayloadMismatch", tamperCheck.FailureKind)
                Assert.True(tamperCheck.TamperLogged)

                ' Multi-step partial return (1 + 1) on tx1 Product 1 as Cashier with Manager override
                Dim retId1 = Await retSvc.ProcessReturnAsync(New ReturnRequest() With {
                    .OriginalTransactionId = tx1.Id,
                    .ProductId = 1,
                    .QuantityReturned = 1,
                    .Reason = "Damaged sack 1",
                    .IsRestocked = True,
                    .AuthorizedBy = "manager"
                })
                Dim retId2 = Await retSvc.ProcessReturnAsync(New ReturnRequest() With {
                    .OriginalTransactionId = tx1.Id,
                    .ProductId = 1,
                    .QuantityReturned = 1,
                    .Reason = "Damaged sack 2",
                    .IsRestocked = True,
                    .AuthorizedBy = "manager"
                })
                Assert.True(retId1 > 0 AndAlso retId2 > retId1)

                ' Reconcile Acc_RevenueRecords, Inv_StockBatches, and Acc_TamperAuditLog in MariaDB
                Using conn As New MySqlConnection(adminConn)
                    conn.Open()
                    Using cmdRev As MySqlCommand = conn.CreateCommand()
                        cmdRev.CommandText = "SELECT COALESCE(SUM(QuantitySold), 0), COALESCE(SUM(NetAmount), 0) FROM Acc_RevenueRecords WHERE SourceTransactionId = @txId AND ProductId = 1;"
                        cmdRev.Parameters.AddWithValue("@txId", tx1.Id)
                        Using rdr = cmdRev.ExecuteReader()
                            Assert.True(rdr.Read())
                            Assert.Equal(0, rdr.GetInt32(0))
                            Assert.Equal(0.0000D, rdr.GetDecimal(1))
                        End Using
                    End Using
                    Using cmdStock As MySqlCommand = conn.CreateCommand()
                        cmdStock.CommandText = "SELECT COALESCE(SUM(QuantityRemaining), 0) FROM Inv_StockBatches WHERE ProductId = 1 AND QuantityRemaining > 0;"
                        Assert.Equal(18, Convert.ToInt32(cmdStock.ExecuteScalar()))
                    End Using
                    Using cmdTamper As MySqlCommand = conn.CreateCommand()
                        cmdTamper.CommandText = "SELECT COUNT(*) FROM Acc_TamperAuditLog WHERE ReceiptId = @rid;"
                        cmdTamper.Parameters.AddWithValue("@rid", tamperSale.Receipt.Id)
                        Assert.True(Convert.ToInt32(cmdTamper.ExecuteScalar()) >= 1)
                    End Using
                End Using

                ' Void target as Manager + verify MySqlPosTransactionRunner translates 1062 duplicate key
                SignInManager()
                Await Assert.ThrowsAsync(Of InvalidOperationException)(
                    Function() txRunner.RunInTransactionAsync(
                        Async Function(posTx As IPosTransaction, ct As Threading.CancellationToken) As Task
                            Dim mTx = DirectCast(posTx, MySqlPosTransaction)
                            Using cmd As MySqlCommand = mTx.Connection.CreateCommand()
                                cmd.Transaction = mTx.Transaction
                                cmd.CommandText =
                                    "INSERT INTO Pos_SalesTransactions " &
                                    "(TransactionNumber, TerminalId, TransactionDate, PaymentMethod, SubTotal, DiscountAmount, VatAmount, TotalAmount, AmountTendered, ChangeAmount, " &
                                    "VatableSales, VatExemptSales, ZeroRatedSales, VatRateSnapshot, IsVatRegisteredSnapshot, IsVoided, CreatedBy, CreatedAt, RowVersion) " &
                                    "VALUES (@txNum, 'POS-01', UTC_TIMESTAMP(6), 1, 100.0000, 0.0000, 0.0000, 100.0000, 100.0000, 0.0000, 0.0000, 100.0000, 0.0000, 0.1200, 1, 0, 'manager', UTC_TIMESTAMP(6), 1);"
                                cmd.Parameters.AddWithValue("@txNum", tx1.TransactionNumber)
                                Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                            End Using
                        End Function))

                Dim preVoidSummary = Await sumSvc.GetDailySummaryAsync(ManilaBusinessClock.TodayManila())
                Dim voidTarget = Await chkSvc.CompleteCheckoutAsync(New CheckoutRequest() With {
                    .TerminalId = "POS-01",
                    .PaymentMethod = PaymentMethod.Cash,
                    .AmountTendered = 500.00D,
                    .ExpectedIsVatRegistered = True,
                    .ExpectedVatAmount = 0D,
                    .ExpectedGrandTotal = 500.00D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 12, .Quantity = 1, .ExpectedUnitPrice = 500.00D}}
                })
                Await voidSvc.VoidTransactionAsync(voidTarget.Transaction.Id, voidTarget.Transaction.RowVersion, "Cashier key entry error")
                Dim voidedRead = (Await chkSvc.GetTransactionDetailAsync(voidTarget.Transaction.Id)).Transaction
                Assert.True(voidedRead.IsVoided)

                ' 6. CUJ 4: SQL Manila Summary (PaymentBreakdown, TopProducts, voidTarget exclusion)
                Dim todaySummary = Await sumSvc.GetDailySummaryAsync(ManilaBusinessClock.TodayManila())
                Assert.Equal(preVoidSummary.TransactionCount, todaySummary.TransactionCount)
                Assert.Equal(preVoidSummary.TotalSales, todaySummary.TotalSales)
                Assert.True(todaySummary.ReturnCount >= 2)
                Assert.Equal(todaySummary.TotalSales - todaySummary.ReturnValue, todaySummary.NetSales)
                Assert.Equal(4, todaySummary.PaymentBreakdown.Count)
                Dim cashBefore = preVoidSummary.PaymentBreakdown.First(Function(b) b.PaymentMethod = PaymentMethod.Cash)
                Dim cashAfter = todaySummary.PaymentBreakdown.First(Function(b) b.PaymentMethod = PaymentMethod.Cash)
                Assert.Equal(cashBefore.TransactionCount, cashAfter.TransactionCount)
                Assert.InRange(todaySummary.TopProducts.Count, 1, 5)
                Assert.NotEmpty(todaySummary.RecentReferences)
                Assert.Contains(todaySummary.RecentReferences, Function(r) r.TransactionNumber = tx1.TransactionNumber)

                ' 7. Live 2027 Sequence Rollover via UpdateReceiptSequenceHeadAsync inside explicit RollbackAsync
                Dim rolloverVerified As Boolean = False
                Using conn As New MySqlConnection(posConn)
                    Await conn.OpenAsync()
                    Using mysqlTx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                        Dim runSuffix As String = Guid.NewGuid().ToString("N").Substring(0, 8)
            Try
                            Dim posTx As New MySqlPosTransaction(conn, mysqlTx)
                            Dim txNum2027 = Await catStore.AllocateTransactionNumberAsync(posTx, "POS-01", 2027, "manager", DateTime.UtcNow)
                            Assert.StartsWith("TX-POS-01-2027-", txNum2027, StringComparison.Ordinal)
                            Dim head = Await recStore.LockReceiptSequenceHeadAsync(posTx)
                            Dim next2027 = If(head.FiscalYear < 2027, 1, head.NextValue)
                            Assert.Equal(1, next2027)
                            Dim seqUpdated = Await recStore.UpdateReceiptSequenceHeadAsync(posTx, 2027, next2027 + 1, head.LastIntegrityHash, head.RowVersion, "manager", DateTime.UtcNow)
                            Assert.Equal(1, seqUpdated)
                            rolloverVerified = True
                        Finally
                            mysqlTx.Rollback()
                        End Try
                    End Using
                End Using
                Assert.True(rolloverVerified)
                Using verifySeqConn As New MySqlConnection(adminConn)
                    verifySeqConn.Open()
                    Using cmd As MySqlCommand = verifySeqConn.CreateCommand()
                        cmd.CommandText = "SELECT FiscalYear FROM Pos_ReceiptSequence WHERE Id = 1;"
                        Assert.Equal(2026, Convert.ToInt32(cmd.ExecuteScalar()))
                    End Using
                End Using
                ' 8. Live Cashier Shift Open -> Sale -> Utang Collection -> X-Reading -> CloseShift (6080 Cash Short/Over) -> AR Aging
                SignInManager()
                Dim liveShift = Await shiftSvc.OpenShiftAsync(New OpenShiftRequest() With {.TerminalId = "POS-01", .OpeningFloat = 1000.00D, .Notes = "CUJ shift"})
                Dim shiftSale = Await chkSvc.CompleteCheckoutAsync(New CheckoutRequest() With {
                    .TerminalId = "POS-01",
                    .ShiftId = liveShift.Id,
                    .PaymentMethod = PaymentMethod.Cash,
                    .AmountTendered = 500.00D,
                    .ExpectedIsVatRegistered = True,
                    .ExpectedVatAmount = 0D,
                    .ExpectedGrandTotal = 500.00D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 12, .Quantity = 1, .ExpectedUnitPrice = 500.00D}}
                })
                Dim xRead = Await shiftSvc.GetXReadingAsync(liveShift.Id)
                Assert.Equal(1500.00D, xRead.ExpectedCash)

                Dim shiftClose = Await shiftSvc.CloseShiftAsync(New CloseShiftRequest() With {
                    .ShiftId = liveShift.Id,
                    .ExpectedRowVersion = liveShift.RowVersion,
                    .ClosingFloat = 1480.00D,
                    .Notes = "Short 20 CUJ"
                })
                Assert.Equal(-20.00D, shiftClose.Shift.CashVariance)
                Assert.True(shiftClose.VarianceJournalEntryId.HasValue)

                ' Closed-shift void is blocked while AR aging works
                Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() voidSvc.VoidTransactionAsync(shiftSale.Transaction.Id, shiftSale.Transaction.RowVersion, "Closed shift block"))
                Dim arAging = Await credSvc.GetArAgingSummaryAsync()
                Assert.True(arAging.TotalOutstanding >= 0D)

                Using verifyGlConn As New MySqlConnection(adminConn)
                    verifyGlConn.Open()
                    Using glCmd As MySqlCommand = verifyGlConn.CreateCommand()
                        glCmd.CommandText =
                            "SELECT e.SourceReference, COALESCE(SUM(l.Debit), 0) AS TotalDr, COALESCE(SUM(l.Credit), 0) AS TotalCr " &
                            "FROM Acc_JournalEntries e " &
                            "INNER JOIN Acc_JournalEntryLines l ON l.JournalEntryId = e.Id " &
                            "WHERE e.SourceApp = 'VISTA.PointOfSale' AND e.SourceReference IN (@saleRef, @shiftRef) " &
                            "GROUP BY e.Id, e.SourceReference;"
                        glCmd.Parameters.AddWithValue("@saleRef", shiftSale.Transaction.TransactionNumber)
                        glCmd.Parameters.AddWithValue("@shiftRef", $"SHIFT-{liveShift.Id}")
                        Dim verifiedCount As Integer = 0
                        Using r = glCmd.ExecuteReader()
                            While r.Read()
                                Assert.Equal(r.GetDecimalSafe("TotalDr"), r.GetDecimalSafe("TotalCr"))
                                Assert.True(r.GetDecimalSafe("TotalDr") > 0D)
                                verifiedCount += 1
                            End While
                        End Using
                        Assert.Equal(2, verifiedCount)
                    End Using
                    Using lineCmd As MySqlCommand = verifyGlConn.CreateCommand()
                        lineCmd.CommandText =
                            "SELECT e.SourceReference, l.AccountCode, l.Debit, l.Credit " &
                            "FROM Acc_JournalEntries e " &
                            "INNER JOIN Acc_JournalEntryLines l ON l.JournalEntryId = e.Id " &
                            "WHERE e.SourceApp = 'VISTA.PointOfSale' AND e.SourceReference IN (@saleRef, @shiftRef);"
                        lineCmd.Parameters.AddWithValue("@saleRef", shiftSale.Transaction.TransactionNumber)
                        lineCmd.Parameters.AddWithValue("@shiftRef", $"SHIFT-{liveShift.Id}")
                        Dim glLines As New List(Of (Ref As String, Code As String, Dr As Decimal, Cr As Decimal))()
                        Using r = lineCmd.ExecuteReader()
                            While r.Read()
                                glLines.Add((r.GetString("SourceReference"), r.GetString("AccountCode"), r.GetDecimalSafe("Debit"), r.GetDecimalSafe("Credit")))
                            End While
                        End Using
                        Dim saleRef As String = shiftSale.Transaction.TransactionNumber
                        Dim shiftRef As String = $"SHIFT-{liveShift.Id}"
                        Assert.Contains(glLines, Function(x) x.Ref = saleRef AndAlso x.Code = "1010" AndAlso x.Dr = 500.00D)
                        Assert.Contains(glLines, Function(x) x.Ref = saleRef AndAlso x.Code = "4010" AndAlso x.Cr > 0D)
                        Assert.Contains(glLines, Function(x) x.Ref = saleRef AndAlso x.Code = "5010" AndAlso x.Dr > 0D)
                        Assert.Contains(glLines, Function(x) x.Ref = saleRef AndAlso x.Code = "1200" AndAlso x.Cr > 0D)
                        Assert.Contains(glLines, Function(x) x.Ref = shiftRef AndAlso x.Code = "6080" AndAlso x.Dr = 20.00D)
                        Assert.Contains(glLines, Function(x) x.Ref = shiftRef AndAlso x.Code = "1010" AndAlso x.Cr = 20.00D)
                    End Using
                    Using actCmd As MySqlCommand = verifyGlConn.CreateCommand()
                        actCmd.CommandText = "SELECT COUNT(*) FROM Sys_ActivityLogs WHERE SourceApp = 'VISTA.PointOfSale' AND ActionType = 'POS_CHECKOUT' AND Summary LIKE '%Bulk / Wholesale%';"
                        Assert.True(Convert.ToInt64(actCmd.ExecuteScalar()) >= 1L)
                    End Using
                    Using retActCmd As MySqlCommand = verifyGlConn.CreateCommand()
                        retActCmd.CommandText = "SELECT COUNT(*) FROM Sys_ActivityLogs WHERE SourceApp = 'VISTA.PointOfSale' AND ActionType = 'POS_RETURN';"
                        Assert.True(Convert.ToInt64(retActCmd.ExecuteScalar()) >= 1L)
                    End Using
                    Using voidActCmd As MySqlCommand = verifyGlConn.CreateCommand()
                        voidActCmd.CommandText = "SELECT COUNT(*) FROM Sys_ActivityLogs WHERE SourceApp = 'VISTA.PointOfSale' AND ActionType = 'POS_VOID';"
                        Assert.True(Convert.ToInt64(voidActCmd.ExecuteScalar()) >= 1L)
                    End Using
                    Using vatActCmd As MySqlCommand = verifyGlConn.CreateCommand()
                        vatActCmd.CommandText = "SELECT COUNT(*) FROM Sys_ActivityLogs WHERE SourceApp = 'VISTA.PointOfSale' AND ActionType = 'VAT_CONFIG_UPDATED';"
                        Assert.True(Convert.ToInt64(vatActCmd.ExecuteScalar()) >= 1L)
                    End Using
                End Using
            Finally
                RestoreBaseline(adminConn)
            End Try
        End Function

        <Fact>
        Public Async Function Cuj3_EWalletGatewayIntentLifecycleRecoveryAndTwoPhaseVoid_PassAgainstVistaTest() As Task
            Dim posConn As String = RequireConn("VISTA_TEST_CONN_POS")
            Dim adminConn As String = RequireConn("VISTA_TEST_CONN_ADMIN")

            RestoreBaseline(adminConn)
            SeedFreshStockBatches(adminConn)

            Dim posFactory As New DbConnectionFactory(posConn)
            Dim txRunner As New MySqlPosTransactionRunner(posFactory)
            Dim catStore As New PosCatalogAndSalesStore(posFactory)
            Dim credStore As New PosCreditStore(posFactory)
            Dim recStore As New PosReceiptAndVatStore(posFactory)
            Dim shiftAndIntentStore As New PosShiftAndPaymentIntentStore(posFactory)

            Dim cujGw As New CujFakeGatewayClient()
            Dim chkSvc As New CheckoutService(txRunner, catStore, credStore, recStore, shiftAndIntentStore, shiftAndIntentStore)
            Dim voidSvc As New VoidTransactionService(txRunner, catStore, credStore, shiftAndIntentStore, shiftAndIntentStore, cujGw)
            Dim retSvc As New SalesReturnService(txRunner, catStore, credStore, shiftAndIntentStore, shiftAndIntentStore)
            Dim shiftSvc As New CashierShiftService(txRunner, shiftAndIntentStore, catStore, shiftAndIntentStore)
            Dim intentSvc As New PaymentIntentService(txRunner, shiftAndIntentStore, shiftAndIntentStore, catStore, recStore, chkSvc, voidSvc, cujGw)
            Dim vatSvc As New VatSettingsService(txRunner, catStore, recStore)

            Dim runSuffix As String = Guid.NewGuid().ToString("N").Substring(0, 8)
            Try
                SignInManager()
                Dim curVat = Await vatSvc.GetCurrentAsync()
                Await vatSvc.UpdateAsync(New UpdateVatSettingsRequest() With {
                    .ExpectedRowVersion = curVat.RowVersion,
                    .IsVatRegistered = True,
                    .BusinessTIN = "123-456-789-00000",
                    .VatRate = 0.1200D,
                    .NonVatPercentageTaxRate = 0.0300D,
                    .BusinessName = "Villon Farm Supply",
                    .BusinessAddress = "Bukidnon"
                })

                SignInCashier()
                Dim shift = Await shiftSvc.OpenShiftAsync(New OpenShiftRequest() With {.TerminalId = "POS-01", .OpeningFloat = 1000.00D, .Notes = "CUJ3 shift"})

                ' 1. Snapshot isolation under concurrent Inv_Products.RetailPrice markup
                cujGw.NextSession = New GatewaySessionResult() With {
                    .SessionId = $"inv_cuj3_1_{runSuffix}", .CheckoutUrl = $"https://checkout.xendit.co/web/inv_cuj3_1_{runSuffix}",
                    .ReferenceNumber = $"VISTA-CUJ3-1-{runSuffix}", .Status = PaymentIntentStatus.Pending, .ExpiresAtUtc = DateTime.UtcNow.AddMinutes(3)
                }
                cujGw.NextStatus = New GatewaySessionStatusResult() With {
                    .SessionId = $"inv_cuj3_1_{runSuffix}", .Status = PaymentIntentStatus.Paid, .PaymentId = $"pr-cuj3-1-{runSuffix}", .RawStatus = "PAID"
                }
                Dim intent1 = Await intentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                    .CheckoutRequest = New CheckoutRequest() With {
                        .TerminalId = "POS-01", .ShiftId = shift.Id, .PaymentMethod = PaymentMethod.GCash,
                        .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144.00D, .ExpectedGrandTotal = 1344.00D,
                        .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344.00D}}
                    }
                })
                Using conn As New MySqlConnection(adminConn)
                    conn.Open()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "UPDATE Inv_Products SET RetailPrice = 1600.0000 WHERE Id = 1;"
                        cmd.ExecuteNonQuery()
                    End Using
                End Using

                Dim poll1 = Await intentSvc.PollAndCompleteAsync(intent1.Id)
                Assert.Equal(PaymentIntentStatus.Completed, poll1.Intent.Status)
                Assert.Equal(1344.00D, poll1.CheckoutResult.Transaction.TotalAmount)

                ' 2. Two-phase void crash -> RefundingVoid blocks return & shift close -> Reconcile completes Phase 2
                SignInManager()
                cujGw.ThrowOnRefund = New Net.Http.HttpRequestException("Simulated timeout")
                Await Assert.ThrowsAsync(Of Net.Http.HttpRequestException)(
                    Function() voidSvc.VoidTransactionAsync(poll1.CheckoutResult.Transaction.Id, poll1.CheckoutResult.Transaction.RowVersion, "CUJ3 void", shift.Id))

                Await Assert.ThrowsAsync(Of InvalidOperationException)(
                    Function() retSvc.ProcessReturnAsync(New ReturnRequest() With {
                        .OriginalTransactionId = poll1.CheckoutResult.Transaction.Id, .ShiftId = shift.Id, .ProductId = 1,
                        .QuantityReturned = 1, .Reason = "Blocked double refund", .IsRestocked = True
                    }))
                Await Assert.ThrowsAsync(Of InvalidOperationException)(
                    Function() shiftSvc.CloseShiftAsync(New CloseShiftRequest() With {
                        .ShiftId = shift.Id, .ExpectedRowVersion = shift.RowVersion, .ClosingFloat = 1000.00D,
                        .OverrideExpiredPendingIntents = True, .OverrideReason = "Blocked non-pending"
                    }))

                cujGw.ThrowOnRefund = Nothing
                Dim recVoid = Await intentSvc.ReconcileTerminalIntentsAsync("POS-01", shift.Id)
                Assert.Equal(1, recVoid.RefundedCount)
                Assert.Equal(PaymentIntentStatus.Refunded, (Await intentSvc.GetPaymentIntentByIdAsync(intent1.Id)).Status)

                ' 3. PaidUnreconciled (Dr 1030 / Cr 2190) -> Cash Payout (Dr 2190 / Cr 1010) reduces ExpectedCash
                SignInCashier()
                cujGw.NextSession = New GatewaySessionResult() With {
                    .SessionId = $"inv_cuj3_2_{runSuffix}", .CheckoutUrl = $"https://checkout.xendit.co/web/inv_cuj3_2_{runSuffix}",
                    .ReferenceNumber = $"VISTA-CUJ3-2-{runSuffix}", .Status = PaymentIntentStatus.Pending, .ExpiresAtUtc = DateTime.UtcNow.AddMinutes(3)
                }
                cujGw.NextStatus = New GatewaySessionStatusResult() With {
                    .SessionId = $"inv_cuj3_2_{runSuffix}", .Status = PaymentIntentStatus.Paid, .PaymentId = $"pr-cuj3-2-{runSuffix}", .RawStatus = "PAID"
                }
                Dim intent2 = Await intentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                    .CheckoutRequest = New CheckoutRequest() With {
                        .TerminalId = "POS-01", .ShiftId = shift.Id, .PaymentMethod = PaymentMethod.GCash,
                        .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 0D, .ExpectedGrandTotal = 500.00D,
                        .Items = {New CheckoutItemRequest() With {.ProductId = 12, .Quantity = 1, .ExpectedUnitPrice = 500.00D}}
                    }
                })
                Using conn As New MySqlConnection(adminConn)
                    conn.Open()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "UPDATE Inv_StockBatches SET QuantityRemaining = 0, RemainingGlCost = 0.00 WHERE ProductId = 12;"
                        cmd.ExecuteNonQuery()
                    End Using
                End Using

                Dim poll2 = Await intentSvc.PollAndCompleteAsync(intent2.Id)
                Assert.Equal(PaymentIntentStatus.PaidUnreconciled, poll2.Intent.Status)

                SignInManager()
                Dim cashRef = Await intentSvc.RefundUnreconciledAsCashAsync(intent2.Id, shift.Id, "CUJ3 cash payout")
                Assert.Equal(PaymentIntentStatus.Refunded, cashRef.Status)
                Assert.Equal(500.00D, (Await shiftSvc.GetXReadingAsync(shift.Id)).ExpectedCash)

                ' 4. Expired Pending intent + Manager Shift-Close Override
                SignInCashier()
                cujGw.NextSession = New GatewaySessionResult() With {
                    .SessionId = $"inv_cuj3_3_{runSuffix}", .CheckoutUrl = $"https://checkout.xendit.co/web/inv_cuj3_3_{runSuffix}",
                    .ReferenceNumber = $"VISTA-CUJ3-3-{runSuffix}", .Status = PaymentIntentStatus.Pending, .ExpiresAtUtc = DateTime.UtcNow.AddMinutes(3)
                }
                Dim intent3 = Await intentSvc.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {
                    .CheckoutRequest = New CheckoutRequest() With {
                        .TerminalId = "POS-01", .ShiftId = shift.Id, .PaymentMethod = PaymentMethod.GCash,
                        .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 0D, .ExpectedGrandTotal = 656.00D,
                        .Items = {New CheckoutItemRequest() With {.ProductId = 11, .Quantity = 1, .ExpectedUnitPrice = 656.00D}}
                    },
                    .ExpirySeconds = 30
                })
                Using conn As New MySqlConnection(adminConn)
                    conn.Open()
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = "UPDATE Pos_PaymentIntents SET ExpiresAt = DATE_SUB(UTC_TIMESTAMP(6), INTERVAL 5 MINUTE) WHERE Id = @id;"
                        cmd.Parameters.AddWithValue("@id", intent3.Id)
                        cmd.ExecuteNonQuery()
                    End Using
                End Using

                SignInManager()
                Dim closeRes = Await shiftSvc.CloseShiftAsync(New CloseShiftRequest() With {
                    .ShiftId = shift.Id,
                    .ExpectedRowVersion = shift.RowVersion,
                    .ClosingFloat = 500.00D,
                    .OverrideExpiredPendingIntents = True,
                    .OverrideReason = "Xendit unreachable at close"
                })
                Assert.Equal(CashierShiftStatus.Closed, closeRes.Shift.Status)
                Dim ovrIntent = Await intentSvc.GetPaymentIntentByIdAsync(intent3.Id)
                Assert.Equal(PaymentIntentStatus.Cancelled, ovrIntent.Status)
                Assert.Equal("manager", ovrIntent.AuthorizedBy)
                Assert.Equal("Xendit unreachable at close", ovrIntent.OverrideReason)
                Assert.True(ovrIntent.CancelledAt.HasValue)
            Finally
                RestoreBaseline(adminConn)
            End Try
        End Function

        Private NotInheritable Class CujFakeGatewayClient
            Implements IPaymentGatewayClient

            Public ReadOnly Property ProviderName As String Implements IPaymentGatewayClient.ProviderName
                Get
                    Return "Xendit"
                End Get
            End Property

            Public ReadOnly Property IsConfigured As Boolean Implements IPaymentGatewayClient.IsConfigured
                Get
                    Return True
                End Get
            End Property

            Public Property NextSession As GatewaySessionResult = New GatewaySessionResult()
            Public Property NextStatus As GatewaySessionStatusResult = New GatewaySessionStatusResult()
            Public Property NextRefund As GatewayRefundResult = New GatewayRefundResult() With {.RefundId = "rfd_cuj", .Status = GatewayRefundStatus.Succeeded, .RawStatus = "SUCCEEDED"}
            Public Property ThrowOnRefund As Exception

            Public Function CreateCheckoutSessionAsync(amount As Decimal, description As String, paymentMethodTypes As IReadOnlyList(Of String), referenceNumber As String, Optional ct As Threading.CancellationToken = Nothing) As Task(Of GatewaySessionResult) Implements IPaymentGatewayClient.CreateCheckoutSessionAsync
                Return Task.FromResult(NextSession)
            End Function

            Public Function GetSessionStatusAsync(sessionId As String, Optional ct As Threading.CancellationToken = Nothing) As Task(Of GatewaySessionStatusResult) Implements IPaymentGatewayClient.GetSessionStatusAsync
                Return Task.FromResult(NextStatus)
            End Function

            Public Function ExpireSessionAsync(sessionId As String, Optional ct As Threading.CancellationToken = Nothing) As Task(Of Boolean) Implements IPaymentGatewayClient.ExpireSessionAsync
                Return Task.FromResult(True)
            End Function

            Public Function CreateRefundAsync(paymentId As String, amount As Decimal, reason As String, idempotencyKey As String, Optional ct As Threading.CancellationToken = Nothing) As Task(Of GatewayRefundResult) Implements IPaymentGatewayClient.CreateRefundAsync
                If ThrowOnRefund IsNot Nothing Then Return Task.FromException(Of GatewayRefundResult)(ThrowOnRefund)
                Return Task.FromResult(NextRefund)
            End Function

            Public Function GetRefundStatusAsync(refundId As String, Optional ct As Threading.CancellationToken = Nothing) As Task(Of GatewayRefundResult) Implements IPaymentGatewayClient.GetRefundStatusAsync
                Return Task.FromResult(NextRefund)
            End Function
        End Class
    End Class
End Namespace
