Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.PointOfSale.Domain
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance

Namespace Repositories
    Public Interface IPosTransaction
        Inherits IAsyncDisposable
    End Interface

    Public Interface IPosTransactionRunner
        Function RunInTransactionAsync(Of T)(
            work As Func(Of IPosTransaction, CancellationToken, Task(Of T)),
            Optional ct As CancellationToken = Nothing) As Task(Of T)
        Function RunInTransactionAsync(
            work As Func(Of IPosTransaction, CancellationToken, Task),
            Optional ct As CancellationToken = Nothing) As Task
    End Interface

    Public Interface IPosCatalogAndSalesStore
        Function SearchCatalogAsync(searchTerm As String, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PosProductCatalogItem))
        Function GetCatalogItemsByIdsAsync(productIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem))
        Function IsManilaPeriodOpenAsync(tx As IPosTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
        Function GetOpenManilaPeriodIdAsync(tx As IPosTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?)
        Function HasFiledVatReturnCoveringAsync(tx As IPosTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
        Function GetProductsLockedForCheckoutAsync(tx As IPosTransaction, orderedProductIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem))
        Function GetAvailableBatchesLockedAsync(tx As IPosTransaction, productId As Integer, manilaTodayStartUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockBatchSnapshot))
        Function DeductStockBatchAsync(tx As IPosTransaction, batchId As Integer, quantityToDeduct As Integer, glCostToDeduct As Decimal, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function RestoreStockBatchAsync(tx As IPosTransaction, batchId As Integer, quantityToRestore As Integer, glCostToRestore As Decimal, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function GetBatchesByIdsLockedAsync(tx As IPosTransaction, orderedBatchIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, StockBatchSnapshot))
        Function AllocateTransactionNumberAsync(tx As IPosTransaction, terminalId As String, fiscalYear As Integer, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of String)
        Function InsertSalesTransactionAsync(tx As IPosTransaction, record As SalesTransaction, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function InsertSalesTransactionLinesAsync(tx As IPosTransaction, lines As IReadOnlyList(Of SalesTransactionLine), Optional ct As CancellationToken = Nothing) As Task
        Function InsertStockMovementsAsync(tx As IPosTransaction, movements As IReadOnlyList(Of PosStockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task
        Function InsertSaleCogsAsync(tx As IPosTransaction, allocations As IReadOnlyList(Of SaleCogsRecord), Optional ct As CancellationToken = Nothing) As Task
        Function InsertRevenueRecordsAsync(tx As IPosTransaction, rows As IReadOnlyList(Of RevenueRecordInsertDto), Optional ct As CancellationToken = Nothing) As Task
        Function GetTransactionsPageAsync(request As TransactionPageRequest, Optional ct As CancellationToken = Nothing) As Task(Of TransactionPageResult)
        Function GetTransactionDetailAsync(transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of (Transaction As SalesTransaction, Receipt As OfficialReceipt, Returns As IReadOnlyList(Of SalesReturn)))
        Function GetTransactionByIdAsync(id As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of SalesTransaction)
        Function GetTransactionLinesLockedAsync(tx As IPosTransaction, transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SalesTransactionLine))
        Function GetPriorReturnAndReversalTotalsAsync(tx As IPosTransaction, transactionId As Integer, productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of PriorReturnAndReversalTotals)
        Function HasAnyReturnsForTransactionAsync(tx As IPosTransaction, transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
        Function GetSaleCogsForTransactionAsync(tx As IPosTransaction, transactionId As Integer, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SaleCogsRecord))
        Function InsertSalesReturnAsync(tx As IPosTransaction, record As SalesReturn, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function MarkTransactionVoidedAsync(tx As IPosTransaction, transactionId As Integer, expectedRowVersion As ULong, voidReason As String, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function InsertJournalEntryAsync(tx As IPosTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function IsActiveAuthorizerAsync(tx As IPosTransaction, username As String, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
        Function GetPeriodSalesAndReturnsAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (PaymentBuckets As IReadOnlyList(Of PaymentBreakdownDto), ReturnCount As Integer, ReturnValue As Decimal, TopProducts As IReadOnlyList(Of TopProductSalesDto)))
        Function GetPeriodReferencesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of DailySummaryReferenceRowDto))
        Function InsertActivityLogAsync(tx As IPosTransaction, entry As VISTA.Shared.Security.ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task
    End Interface

    Public Interface IPosCreditStore
        Function GetAccountsAsync(Optional searchTerm As String = Nothing, Optional includeDeleted As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditAccount))
        Function GetAccountByIdAsync(id As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of CreditAccount)
        Function InsertAccountAsync(tx As IPosTransaction, account As CreditAccount, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function UpdateAccountDetailsAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, name As String, phone As String, address As String, notes As String, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function SoftDeleteAccountAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function ChargeCreditBalanceAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, chargeAmount As Decimal, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function ApplyCreditReductionAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, reductionAmount As Decimal, countAsPayment As Boolean, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function InsertCreditPaymentAsync(tx As IPosTransaction, payment As CreditPayment, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function GetPaymentHistoryAsync(creditAccountId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditPayment))
        Function GetCreditTransactionsAsync(creditAccountId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditTransactionHistoryItem))
        Function GetCreditReturnsByAccountAsync(creditAccountId As Integer, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditReturnHistoryItem))
        Function GetArAgingCandidatesAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ArAgingRowDto))
    End Interface

    Public Interface IPosShiftStore
        Function GetOpenShiftForTerminalAsync(terminalId As String, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of CashierShift)
        Function GetShiftByIdAsync(shiftId As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of CashierShift)
        Function GetShiftHistoryAsync(Optional terminalId As String = Nothing, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CashierShift))
        Function InsertShiftAsync(tx As IPosTransaction, shift As CashierShift, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function CloseShiftAsync(tx As IPosTransaction, shiftId As Integer, expectedRowVersion As ULong, expectedCash As Decimal, closingFloat As Decimal, cashVariance As Decimal, closedByUserId As Integer, closedAtUtc As DateTime, notes As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function GetShiftCashActivityTotalsAsync(shiftId As Integer, Optional tx As IPosTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of ShiftCashActivityTotals)
        Function HasBlockingPaymentIntentsForShiftAsync(tx As IPosTransaction, shiftId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
    End Interface

    Public Interface IPosPaymentIntentStore
        Function InsertPaymentIntentAsync(tx As IPosTransaction, intent As PaymentIntent, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function GetPaymentIntentByIdAsync(id As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of PaymentIntent)
        Function GetActiveOrUnresolvedIntentsAsync(terminalId As String, Optional shiftId As Integer? = Nothing, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PaymentIntent))
        Function GetBlockingIntentsForShiftLockedAsync(tx As IPosTransaction, shiftId As Integer, Optional lockMode As RowLockMode = RowLockMode.ForUpdate, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PaymentIntent))
        Function UpdateGatewaySessionAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, sessionId As String, checkoutUrl As String, referenceNumber As String, expiresAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function TransitionStatusAsync(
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
            Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function GetTransactionByPaymentIntentIdAsync(tx As IPosTransaction, paymentIntentId As Integer, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of SalesTransaction)
    End Interface

    Public Interface IPosReceiptAndVatStore
        Function GetVatConfigurationAsync(Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatConfiguration)
        Function UpdateVatConfigurationAsync(tx As IPosTransaction, expectedRowVersion As ULong, request As UpdateVatSettingsRequest, effectiveFromUtc As DateTime, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function LockReceiptSequenceHeadAsync(tx As IPosTransaction, Optional ct As CancellationToken = Nothing) As Task(Of ReceiptSequenceHead)
        Function UpdateReceiptSequenceHeadAsync(tx As IPosTransaction, newFiscalYear As Integer, nextValueAfterIssue As Integer, newHash As String, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function InsertOfficialReceiptAsync(tx As IPosTransaction, receipt As OfficialReceipt, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function InsertReceiptIntegrityAsync(tx As IPosTransaction, integrity As ReceiptIntegrity, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
        Function GetReceiptIntegrityBundleAsync(receiptId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of (Receipt As OfficialReceipt, Transaction As SalesTransaction, Integrity As ReceiptIntegrity))
        Function InsertTamperAuditLogAutocommitAsync(entry As TamperAuditInsertDto, Optional ct As CancellationToken = Nothing) As Task
    End Interface
End Namespace
