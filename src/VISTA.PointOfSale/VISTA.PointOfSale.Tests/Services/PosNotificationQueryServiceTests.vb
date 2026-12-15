Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Repositories
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI
Imports Xunit

Namespace Services
    <Collection("SessionContext")>
    Public Class PosNotificationQueryServiceTests
        Implements IDisposable

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
        End Sub

        <Fact>
        Public Async Function GetNotificationsAsync_SurfacesUnreconciledIntentsNoShiftAndOverdueUtang() As Task
            SessionContext.InitializeSession(6, "cashier", UserRole.Cashier, PermissionCodes.AllCodes)

            Dim intentStore As New FakePaymentIntentStore()
            Dim shiftStore As New StubShiftStore()
            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
            intentStore.Intents(1) = New PaymentIntent() With {.Id = 1, .TerminalId = "POS-01", .ShiftId = 1, .Status = PaymentIntentStatus.PaidUnreconciled, .ExpiresAt = nowUtc.AddMinutes(5)}
            intentStore.Intents(2) = New PaymentIntent() With {.Id = 2, .TerminalId = "POS-01", .ShiftId = 1, .Status = PaymentIntentStatus.Pending, .ExpiresAt = nowUtc.AddMinutes(-10)}

            Dim catStore As New StubCatalogStore()
            Dim credStore As New StubCreditStore() With {
                .AgingCandidates = New ArAgingRowDto() {
                    New ArAgingRowDto() With {.CreditAccountId = 1, .CustomerName = "Juan", .CurrentBalance = 1200D, .AnchorTransactionDateUtc = nowUtc.AddDays(-45)}
                }
            }
            Dim recStore As New StubReceiptStore()
            Dim txRunner As New StubTxRunner()
            Dim gw As New FakeGatewayClient()

            Dim checkoutSvc As New CheckoutService(txRunner, catStore, credStore, recStore, shiftStore, intentStore)
            Dim voidSvc As New VoidTransactionService(txRunner, catStore, credStore, shiftStore, intentStore, gw)
            Dim intentSvc As New PaymentIntentService(txRunner, intentStore, shiftStore, catStore, recStore, checkoutSvc, voidSvc, gw)
            Dim shiftSvc As New CashierShiftService(txRunner, shiftStore, catStore, intentStore)
            Dim creditSvc As New CreditManagementService(txRunner, credStore, catStore, shiftStore)

            Dim svc As New PosNotificationQueryService("POS-01", shiftSvc, intentSvc, creditSvc)
            Dim items = Await svc.GetNotificationsAsync()

            Assert.Equal(4, items.Count)
            Assert.Equal(NotificationSeverity.Critical, items(0).Severity)
            Assert.Equal("Transactions", items(0).TargetTabKey)
            Assert.Equal("Intents", items(0).TargetSubTabKey)
            Assert.Contains(items, Function(i) i.Title = "Expired Pending E-Wallet Intents" AndAlso i.TargetSubTabKey = "Intents")
            Assert.Contains(items, Function(i) i.Title = "No Open Cashier Shift" AndAlso i.TargetTabKey = "Shifts (X/Z)")
            Assert.Contains(items, Function(i) i.Title = "Overdue Customer Utang (>= 30d)" AndAlso i.TargetTabKey = "Utang (Credit)")
        End Function

        <Fact>
        Public Async Function GetNotificationsAsync_FlagsLongOpenShiftAndReturnsEmptyWhenHealthy() As Task
            SessionContext.InitializeSession(6, "cashier", UserRole.Cashier, PermissionCodes.AllCodes)
            Dim intentStore As New FakePaymentIntentStore()
            Dim shiftStore As New StubShiftStore()
            Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
            shiftStore.OpenShift = New CashierShift() With {
                .Id = 1,
                .TerminalId = "POS-01",
                .Status = CashierShiftStatus.Open,
                .OpenedAtUtc = nowUtc.AddHours(-14)
            }

            Dim catStore As New StubCatalogStore()
            Dim credStore As New StubCreditStore()
            Dim recStore As New StubReceiptStore()
            Dim txRunner As New StubTxRunner()
            Dim gw As New FakeGatewayClient()
            Dim checkoutSvc As New CheckoutService(txRunner, catStore, credStore, recStore, shiftStore, intentStore)
            Dim voidSvc As New VoidTransactionService(txRunner, catStore, credStore, shiftStore, intentStore, gw)
            Dim intentSvc As New PaymentIntentService(txRunner, intentStore, shiftStore, catStore, recStore, checkoutSvc, voidSvc, gw)
            Dim shiftSvc As New CashierShiftService(txRunner, shiftStore, catStore, intentStore)
            Dim creditSvc As New CreditManagementService(txRunner, credStore, catStore, shiftStore)

            Dim svc As New PosNotificationQueryService("POS-01", shiftSvc, intentSvc, creditSvc)
            Dim longShiftItems = Await svc.GetNotificationsAsync()
            Assert.Single(longShiftItems)
            Assert.Contains("Open > 12 Hours", longShiftItems(0).Title)

            shiftStore.OpenShift.OpenedAtUtc = nowUtc.AddHours(-2)
            Dim healthyItems = Await svc.GetNotificationsAsync()
            Assert.Empty(healthyItems)
        End Function

        <Fact>
        Public Sub Constructor_ValidatesArguments()
            Dim intentStore As New FakePaymentIntentStore()
            Dim shiftStore As New StubShiftStore()
            Dim catStore As New StubCatalogStore()
            Dim credStore As New StubCreditStore()
            Dim recStore As New StubReceiptStore()
            Dim txRunner As New StubTxRunner()
            Dim gw As New FakeGatewayClient()
            Dim checkoutSvc As New CheckoutService(txRunner, catStore, credStore, recStore, shiftStore, intentStore)
            Dim voidSvc As New VoidTransactionService(txRunner, catStore, credStore, shiftStore, intentStore, gw)
            Dim intentSvc As New PaymentIntentService(txRunner, intentStore, shiftStore, catStore, recStore, checkoutSvc, voidSvc, gw)
            Dim shiftSvc As New CashierShiftService(txRunner, shiftStore, catStore, intentStore)
            Dim creditSvc As New CreditManagementService(txRunner, credStore, catStore, shiftStore)

            Assert.Throws(Of ArgumentException)(Function() New PosNotificationQueryService(" ", shiftSvc, intentSvc, creditSvc))
            Assert.Throws(Of ArgumentNullException)(Function() New PosNotificationQueryService("POS-01", Nothing, intentSvc, creditSvc))
            Assert.Throws(Of ArgumentNullException)(Function() New PosNotificationQueryService("POS-01", shiftSvc, Nothing, creditSvc))
            Assert.Throws(Of ArgumentNullException)(Function() New PosNotificationQueryService("POS-01", shiftSvc, intentSvc, Nothing))
        End Sub

        Private NotInheritable Class StubShiftStore
            Implements IPosShiftStore
            Public Property OpenShift As CashierShift
            Public Function GetOpenShiftForTerminalAsync(terminalId As String, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of CashierShift) Implements IPosShiftStore.GetOpenShiftForTerminalAsync
                Return Task.FromResult(OpenShift)
            End Function
            Public Function GetShiftByIdAsync(shiftId As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of CashierShift) Implements IPosShiftStore.GetShiftByIdAsync
                Return Task.FromResult(OpenShift)
            End Function
            Public Function GetShiftHistoryAsync(Optional terminalId As String = Nothing, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CashierShift)) Implements IPosShiftStore.GetShiftHistoryAsync
                Return Task.FromResult(Of IReadOnlyList(Of CashierShift))(Array.Empty(Of CashierShift)())
            End Function
            Public Function InsertShiftAsync(tx As IPosTransaction, shift As CashierShift, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosShiftStore.InsertShiftAsync
                Return Task.FromResult(1)
            End Function
            Public Function CloseShiftAsync(tx As IPosTransaction, shiftId As Integer, expectedRowVersion As ULong, expectedCash As Decimal, closingFloat As Decimal, cashVariance As Decimal, closedByUserId As Integer, closedAtUtc As DateTime, notes As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosShiftStore.CloseShiftAsync
                Return Task.FromResult(1)
            End Function
            Public Function GetShiftCashActivityTotalsAsync(shiftId As Integer, Optional tx As IPosTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of ShiftCashActivityTotals) Implements IPosShiftStore.GetShiftCashActivityTotalsAsync
                Return Task.FromResult(New ShiftCashActivityTotals())
            End Function
            Public Function HasBlockingPaymentIntentsForShiftAsync(tx As IPosTransaction, shiftId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosShiftStore.HasBlockingPaymentIntentsForShiftAsync
                Return Task.FromResult(False)
            End Function
        End Class

        Private NotInheritable Class StubTx
            Implements IPosTransaction
            Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
                Return ValueTask.CompletedTask
            End Function
        End Class

        Private NotInheritable Class StubTxRunner
            Implements IPosTransactionRunner
            Public Async Function RunInTransactionAsync(Of T)(work As Func(Of IPosTransaction, CancellationToken, Task(Of T)), Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IPosTransactionRunner.RunInTransactionAsync
                Return Await work(New StubTx(), ct)
            End Function
            Public Function RunInTransactionAsync(work As Func(Of IPosTransaction, CancellationToken, Task), Optional ct As CancellationToken = Nothing) As Task Implements IPosTransactionRunner.RunInTransactionAsync
                Return work(New StubTx(), ct)
            End Function
        End Class

        Private NotInheritable Class StubCatalogStore
            Implements IPosCatalogAndSalesStore
            Public Function SearchCatalogAsync(searchTerm As String, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PosProductCatalogItem)) Implements IPosCatalogAndSalesStore.SearchCatalogAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetCatalogItemsByIdsAsync(productIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem)) Implements IPosCatalogAndSalesStore.GetCatalogItemsByIdsAsync
                Throw New NotImplementedException()
            End Function
            Public Function IsManilaPeriodOpenAsync(tx As IPosTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosCatalogAndSalesStore.IsManilaPeriodOpenAsync
                Return Task.FromResult(True)
            End Function
            Public Function GetOpenManilaPeriodIdAsync(tx As IPosTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IPosCatalogAndSalesStore.GetOpenManilaPeriodIdAsync
                Return Task.FromResult(Of Integer?)(1)
            End Function
            Public Function HasFiledVatReturnCoveringAsync(tx As IPosTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosCatalogAndSalesStore.HasFiledVatReturnCoveringAsync
                Return Task.FromResult(False)
            End Function
            Public Function GetProductsLockedForCheckoutAsync(tx As IPosTransaction, orderedProductIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem)) Implements IPosCatalogAndSalesStore.GetProductsLockedForCheckoutAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetAvailableBatchesLockedAsync(tx As IPosTransaction, productId As Integer, manilaTodayStartUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockBatchSnapshot)) Implements IPosCatalogAndSalesStore.GetAvailableBatchesLockedAsync
                Throw New NotImplementedException()
            End Function
            Public Function DeductStockBatchAsync(tx As IPosTransaction, batchId As Integer, quantityToDeduct As Integer, glCostToDeduct As Decimal, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.DeductStockBatchAsync
                Throw New NotImplementedException()
            End Function
            Public Function RestoreStockBatchAsync(tx As IPosTransaction, batchId As Integer, quantityToRestore As Integer, glCostToRestore As Decimal, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.RestoreStockBatchAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetBatchesByIdsLockedAsync(tx As IPosTransaction, orderedBatchIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, StockBatchSnapshot)) Implements IPosCatalogAndSalesStore.GetBatchesByIdsLockedAsync
                Throw New NotImplementedException()
            End Function
            Public Function AllocateTransactionNumberAsync(tx As IPosTransaction, terminalId As String, fiscalYear As Integer, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of String) Implements IPosCatalogAndSalesStore.AllocateTransactionNumberAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertSalesTransactionAsync(tx As IPosTransaction, record As SalesTransaction, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.InsertSalesTransactionAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertSalesTransactionLinesAsync(tx As IPosTransaction, lines As IReadOnlyList(Of SalesTransactionLine), Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertSalesTransactionLinesAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertStockMovementsAsync(tx As IPosTransaction, movements As IReadOnlyList(Of PosStockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertStockMovementsAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertSaleCogsAsync(tx As IPosTransaction, allocations As IReadOnlyList(Of SaleCogsRecord), Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertSaleCogsAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertRevenueRecordsAsync(tx As IPosTransaction, rows As IReadOnlyList(Of RevenueRecordInsertDto), Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertRevenueRecordsAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetTransactionsPageAsync(request As TransactionPageRequest, Optional ct As CancellationToken = Nothing) As Task(Of TransactionPageResult) Implements IPosCatalogAndSalesStore.GetTransactionsPageAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetTransactionDetailAsync(transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of (Transaction As SalesTransaction, Receipt As OfficialReceipt, Returns As IReadOnlyList(Of SalesReturn))) Implements IPosCatalogAndSalesStore.GetTransactionDetailAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetTransactionByIdAsync(id As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of SalesTransaction) Implements IPosCatalogAndSalesStore.GetTransactionByIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetTransactionLinesLockedAsync(tx As IPosTransaction, transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SalesTransactionLine)) Implements IPosCatalogAndSalesStore.GetTransactionLinesLockedAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetPriorReturnAndReversalTotalsAsync(tx As IPosTransaction, transactionId As Integer, productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of PriorReturnAndReversalTotals) Implements IPosCatalogAndSalesStore.GetPriorReturnAndReversalTotalsAsync
                Throw New NotImplementedException()
            End Function
            Public Function HasAnyReturnsForTransactionAsync(tx As IPosTransaction, transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosCatalogAndSalesStore.HasAnyReturnsForTransactionAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetSaleCogsForTransactionAsync(tx As IPosTransaction, transactionId As Integer, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SaleCogsRecord)) Implements IPosCatalogAndSalesStore.GetSaleCogsForTransactionAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertSalesReturnAsync(tx As IPosTransaction, record As SalesReturn, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.InsertSalesReturnAsync
                Throw New NotImplementedException()
            End Function
            Public Function MarkTransactionVoidedAsync(tx As IPosTransaction, transactionId As Integer, expectedRowVersion As ULong, voidReason As String, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.MarkTransactionVoidedAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertJournalEntryAsync(tx As IPosTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.InsertJournalEntryAsync
                Throw New NotImplementedException()
            End Function
            Public Function IsActiveAuthorizerAsync(tx As IPosTransaction, username As String, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosCatalogAndSalesStore.IsActiveAuthorizerAsync
                Return Task.FromResult(True)
            End Function
            Public Function GetPeriodSalesAndReturnsAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (PaymentBuckets As IReadOnlyList(Of PaymentBreakdownDto), ReturnCount As Integer, ReturnValue As Decimal, TopProducts As IReadOnlyList(Of TopProductSalesDto))) Implements IPosCatalogAndSalesStore.GetPeriodSalesAndReturnsAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetPeriodReferencesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of DailySummaryReferenceRowDto)) Implements IPosCatalogAndSalesStore.GetPeriodReferencesAsync
                Dim list As IReadOnlyList(Of DailySummaryReferenceRowDto) = Array.Empty(Of DailySummaryReferenceRowDto)()
                Return Task.FromResult(list)
            End Function
            Public Function InsertActivityLogAsync(tx As IPosTransaction, entry As VISTA.Shared.Security.ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertActivityLogAsync
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class StubCreditStore
            Implements IPosCreditStore
            Public Property AgingCandidates As IReadOnlyList(Of ArAgingRowDto) = Array.Empty(Of ArAgingRowDto)()
            Public Function GetAccountsAsync(Optional searchTerm As String = Nothing, Optional includeDeleted As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditAccount)) Implements IPosCreditStore.GetAccountsAsync
                Return Task.FromResult(Of IReadOnlyList(Of CreditAccount))(Array.Empty(Of CreditAccount)())
            End Function
            Public Function GetAccountByIdAsync(id As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of CreditAccount) Implements IPosCreditStore.GetAccountByIdAsync
                Return Task.FromResult(CType(Nothing, CreditAccount))
            End Function
            Public Function InsertAccountAsync(tx As IPosTransaction, account As CreditAccount, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.InsertAccountAsync
                Return Task.FromResult(1)
            End Function
            Public Function UpdateAccountDetailsAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, name As String, phone As String, address As String, notes As String, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.UpdateAccountDetailsAsync
                Return Task.FromResult(1)
            End Function
            Public Function SoftDeleteAccountAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.SoftDeleteAccountAsync
                Return Task.FromResult(1)
            End Function
            Public Function ChargeCreditBalanceAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, chargeAmount As Decimal, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.ChargeCreditBalanceAsync
                Return Task.FromResult(1)
            End Function
            Public Function ApplyCreditReductionAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, reductionAmount As Decimal, countAsPayment As Boolean, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.ApplyCreditReductionAsync
                Return Task.FromResult(1)
            End Function
            Public Function InsertCreditPaymentAsync(tx As IPosTransaction, payment As CreditPayment, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.InsertCreditPaymentAsync
                Return Task.FromResult(1)
            End Function
            Public Function GetPaymentHistoryAsync(creditAccountId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditPayment)) Implements IPosCreditStore.GetPaymentHistoryAsync
                Return Task.FromResult(Of IReadOnlyList(Of CreditPayment))(Array.Empty(Of CreditPayment)())
            End Function
            Public Function GetCreditTransactionsAsync(creditAccountId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditTransactionHistoryItem)) Implements IPosCreditStore.GetCreditTransactionsAsync
                Return Task.FromResult(Of IReadOnlyList(Of CreditTransactionHistoryItem))(Array.Empty(Of CreditTransactionHistoryItem)())
            End Function
            Public Function GetCreditReturnsByAccountAsync(creditAccountId As Integer, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditReturnHistoryItem)) Implements IPosCreditStore.GetCreditReturnsByAccountAsync
                Return Task.FromResult(Of IReadOnlyList(Of CreditReturnHistoryItem))(Array.Empty(Of CreditReturnHistoryItem)())
            End Function
            Public Function GetArAgingCandidatesAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ArAgingRowDto)) Implements IPosCreditStore.GetArAgingCandidatesAsync
                Return Task.FromResult(AgingCandidates)
            End Function
        End Class

        Private NotInheritable Class StubReceiptStore
            Implements IPosReceiptAndVatStore
            Public Function GetVatConfigurationAsync(Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatConfiguration) Implements IPosReceiptAndVatStore.GetVatConfigurationAsync
                Return Task.FromResult(New VatConfiguration() With {.IsVatRegistered = True, .VatRate = 0.12D})
            End Function
            Public Function UpdateVatConfigurationAsync(tx As IPosTransaction, expectedRowVersion As ULong, request As UpdateVatSettingsRequest, effectiveFromUtc As DateTime, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.UpdateVatConfigurationAsync
                Return Task.FromResult(1)
            End Function
            Public Function LockReceiptSequenceHeadAsync(tx As IPosTransaction, Optional ct As CancellationToken = Nothing) As Task(Of ReceiptSequenceHead) Implements IPosReceiptAndVatStore.LockReceiptSequenceHeadAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateReceiptSequenceHeadAsync(tx As IPosTransaction, newFiscalYear As Integer, nextValueAfterIssue As Integer, newHash As String, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.UpdateReceiptSequenceHeadAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertOfficialReceiptAsync(tx As IPosTransaction, receipt As OfficialReceipt, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.InsertOfficialReceiptAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertReceiptIntegrityAsync(tx As IPosTransaction, integrity As ReceiptIntegrity, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.InsertReceiptIntegrityAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetReceiptIntegrityBundleAsync(receiptId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of (Receipt As OfficialReceipt, Transaction As SalesTransaction, Integrity As ReceiptIntegrity)) Implements IPosReceiptAndVatStore.GetReceiptIntegrityBundleAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertTamperAuditLogAutocommitAsync(entry As TamperAuditInsertDto, Optional ct As CancellationToken = Nothing) As Task Implements IPosReceiptAndVatStore.InsertTamperAuditLogAutocommitAsync
                Return Task.CompletedTask
            End Function
        End Class
    End Class
End Namespace
