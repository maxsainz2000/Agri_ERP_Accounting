Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.PointOfSale.Calculators
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Repositories
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports Xunit

Namespace Services
    <CollectionDefinition("SessionContext")>
    Public Class SessionContextCollection
    End Class

    Friend NotInheritable Class FakePosTx
        Implements IPosTransaction, IDisposable

        Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
            Return ValueTask.CompletedTask
        End Function

        Public Sub Dispose() Implements IDisposable.Dispose
        End Sub
    End Class

    Friend NotInheritable Class FakePosTxRunner
        Implements IPosTransactionRunner

        Public Async Function RunInTransactionAsync(Of T)(
            work As Func(Of IPosTransaction, CancellationToken, Task(Of T)),
            Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IPosTransactionRunner.RunInTransactionAsync

            Using tx As New FakePosTx()
                Return Await work(tx, ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function RunInTransactionAsync(
            work As Func(Of IPosTransaction, CancellationToken, Task),
            Optional ct As CancellationToken = Nothing) As Task Implements IPosTransactionRunner.RunInTransactionAsync

            Using tx As New FakePosTx()
                Await work(tx, ct).ConfigureAwait(False)
            End Using
        End Function
    End Class

    Friend NotInheritable Class FakeCatalogAndSalesStore
        Implements IPosCatalogAndSalesStore

        Public Property PeriodOpen As Boolean = True
        Public Property OpenPeriodId As Integer = 1
        Public Property HasFiledVat As Boolean = False
        Public Property ForceZeroBatchUpdate As Boolean = False
        Public Property ForceZeroVoidUpdate As Boolean = False
        Public Property NextTxSeq As Integer = 1
        Public Property NextTxId As Integer = 100
        Public Property NextReturnId As Integer = 200
        Public Property ActiveAuthorizers As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {"manager"}

        Public ReadOnly Products As New Dictionary(Of Integer, PosProductCatalogItem)()
        Public ReadOnly Batches As New Dictionary(Of Integer, StockBatchSnapshot)()
        Public ReadOnly Transactions As New Dictionary(Of Integer, SalesTransaction)()
        Public ReadOnly TransactionLines As New Dictionary(Of Integer, List(Of SalesTransactionLine))()
        Public ReadOnly SaleCogs As New List(Of SaleCogsRecord)()
        Public ReadOnly StockMovements As New List(Of PosStockMovementInsertDto)()
        Public ReadOnly RevenueRecords As New List(Of RevenueRecordInsertDto)()
        Public ReadOnly SalesReturns As New List(Of SalesReturn)()
        Public ReadOnly JournalEntries As New List(Of JournalPostingDraft)()
        Public ReadOnly PriorTotalsByTxProduct As New Dictionary(Of (Integer, Integer), PriorReturnAndReversalTotals)()
        Public ReadOnly RecordedTransactionLockModes As New List(Of RowLockMode)()
        Public Property PeriodSummaryResult As (PaymentBuckets As IReadOnlyList(Of PaymentBreakdownDto), ReturnCount As Integer, ReturnValue As Decimal, TopProducts As IReadOnlyList(Of TopProductSalesDto)) =
            (Array.Empty(Of PaymentBreakdownDto)(), 0, 0D, Array.Empty(Of TopProductSalesDto)())

        Public Function SearchCatalogAsync(searchTerm As String, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PosProductCatalogItem)) Implements IPosCatalogAndSalesStore.SearchCatalogAsync
            Dim list As IReadOnlyList(Of PosProductCatalogItem) = Products.Values.Where(Function(p) p.IsActive).Take(limit).ToList()
            Return Task.FromResult(list)
        End Function

        Public Function GetCatalogItemsByIdsAsync(productIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem)) Implements IPosCatalogAndSalesStore.GetCatalogItemsByIdsAsync
            Dim dict As New Dictionary(Of Integer, PosProductCatalogItem)()
            For Each id As Integer In productIds
                If Products.ContainsKey(id) Then dict(id) = Products(id)
            Next
            Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem))(dict)
        End Function

        Public Function IsManilaPeriodOpenAsync(tx As IPosTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosCatalogAndSalesStore.IsManilaPeriodOpenAsync
            Return Task.FromResult(PeriodOpen)
        End Function

        Public Function GetOpenManilaPeriodIdAsync(tx As IPosTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IPosCatalogAndSalesStore.GetOpenManilaPeriodIdAsync
            Return Task.FromResult(If(PeriodOpen, CType(OpenPeriodId, Integer?), CType(Nothing, Integer?)))
        End Function

        Public Function HasFiledVatReturnCoveringAsync(tx As IPosTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosCatalogAndSalesStore.HasFiledVatReturnCoveringAsync
            Return Task.FromResult(HasFiledVat)
        End Function

        Public Function GetProductsLockedForCheckoutAsync(tx As IPosTransaction, orderedProductIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem)) Implements IPosCatalogAndSalesStore.GetProductsLockedForCheckoutAsync
            Dim dict As New Dictionary(Of Integer, PosProductCatalogItem)()
            For Each id As Integer In orderedProductIds
                If Products.ContainsKey(id) Then dict(id) = Products(id)
            Next
            Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem))(dict)
        End Function

        Public Function GetAvailableBatchesLockedAsync(tx As IPosTransaction, productId As Integer, manilaTodayStartUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockBatchSnapshot)) Implements IPosCatalogAndSalesStore.GetAvailableBatchesLockedAsync
            Dim list As IReadOnlyList(Of StockBatchSnapshot) = Batches.Values.
                Where(Function(b) b.ProductId = productId AndAlso b.QuantityRemaining > 0 AndAlso (Not b.ExpiryDate.HasValue OrElse b.ExpiryDate.Value >= manilaTodayStartUtc)).
                OrderBy(Function(b) b.ReceiptDate).ThenBy(Function(b) b.BatchId).ToList()
            Return Task.FromResult(list)
        End Function

        Public Function DeductStockBatchAsync(tx As IPosTransaction, batchId As Integer, quantityToDeduct As Integer, glCostToDeduct As Decimal, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.DeductStockBatchAsync
            If ForceZeroBatchUpdate Then Return Task.FromResult(0)
            Dim b = Batches(batchId)
            If b.RowVersion <> expectedRowVersion OrElse b.QuantityRemaining < quantityToDeduct Then Return Task.FromResult(0)
            b.QuantityRemaining -= quantityToDeduct
            If b.QuantityRemaining = 0 Then
                b.RemainingGlCost = 0D
            ElseIf b.RemainingGlCost > 0D Then
                b.RemainingGlCost = Math.Max(0D, b.RemainingGlCost - glCostToDeduct)
            End If
            b.RowVersion += 1UL
            Return Task.FromResult(1)
        End Function

        Public Function RestoreStockBatchAsync(tx As IPosTransaction, batchId As Integer, quantityToRestore As Integer, glCostToRestore As Decimal, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.RestoreStockBatchAsync
            If ForceZeroBatchUpdate Then Return Task.FromResult(0)
            Dim b = Batches(batchId)
            If b.RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
            b.QuantityRemaining += quantityToRestore
            If b.InitialGlCost > 0D Then
                b.RemainingGlCost = Math.Min(b.InitialGlCost, b.RemainingGlCost + glCostToRestore)
            Else
                b.RemainingGlCost += glCostToRestore
            End If
            b.RowVersion += 1UL
            Return Task.FromResult(1)
        End Function

        Public Function GetBatchesByIdsLockedAsync(tx As IPosTransaction, orderedBatchIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, StockBatchSnapshot)) Implements IPosCatalogAndSalesStore.GetBatchesByIdsLockedAsync
            Dim dict As New Dictionary(Of Integer, StockBatchSnapshot)()
            For Each id As Integer In orderedBatchIds
                If Batches.ContainsKey(id) Then dict(id) = Batches(id)
            Next
            Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, StockBatchSnapshot))(dict)
        End Function

        Public Function AllocateTransactionNumberAsync(tx As IPosTransaction, terminalId As String, fiscalYear As Integer, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of String) Implements IPosCatalogAndSalesStore.AllocateTransactionNumberAsync
            Dim n As Integer = NextTxSeq
            NextTxSeq += 1
            Return Task.FromResult($"TX-{terminalId}-{fiscalYear}-{n:D4}")
        End Function

        Public Function InsertSalesTransactionAsync(tx As IPosTransaction, record As SalesTransaction, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.InsertSalesTransactionAsync
            record.Id = NextTxId
            NextTxId += 1
            Transactions(record.Id) = record
            Return Task.FromResult(record.Id)
        End Function

        Public Function InsertSalesTransactionLinesAsync(tx As IPosTransaction, lines As IReadOnlyList(Of SalesTransactionLine), Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertSalesTransactionLinesAsync
            For Each l As SalesTransactionLine In lines
                If Not TransactionLines.ContainsKey(l.TransactionId) Then
                    TransactionLines(l.TransactionId) = New List(Of SalesTransactionLine)()
                End If
                TransactionLines(l.TransactionId).Add(l)
            Next
            Return Task.CompletedTask
        End Function

        Public Function InsertStockMovementsAsync(tx As IPosTransaction, movements As IReadOnlyList(Of PosStockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertStockMovementsAsync
            StockMovements.AddRange(movements)
            Return Task.CompletedTask
        End Function

        Public Function InsertSaleCogsAsync(tx As IPosTransaction, allocations As IReadOnlyList(Of SaleCogsRecord), Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertSaleCogsAsync
            Dim nextCogsId As Integer = SaleCogs.Count + 1
            For Each c As SaleCogsRecord In allocations
                c.Id = nextCogsId
                nextCogsId += 1
                SaleCogs.Add(c)
            Next
            Return Task.CompletedTask
        End Function

        Public Function InsertRevenueRecordsAsync(tx As IPosTransaction, rows As IReadOnlyList(Of RevenueRecordInsertDto), Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertRevenueRecordsAsync
            RevenueRecords.AddRange(rows)
            Return Task.CompletedTask
        End Function

        Public Function GetTransactionsPageAsync(request As TransactionPageRequest, Optional ct As CancellationToken = Nothing) As Task(Of TransactionPageResult) Implements IPosCatalogAndSalesStore.GetTransactionsPageAsync
            Return Task.FromResult(New TransactionPageResult())
        End Function

        Public Function GetTransactionDetailAsync(transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of (Transaction As SalesTransaction, Receipt As OfficialReceipt, Returns As IReadOnlyList(Of SalesReturn))) Implements IPosCatalogAndSalesStore.GetTransactionDetailAsync
            Dim txRec As SalesTransaction = If(Transactions.ContainsKey(transactionId), Transactions(transactionId), Nothing)
            Dim rets As IReadOnlyList(Of SalesReturn) = SalesReturns.Where(Function(r) r.OriginalTransactionId = transactionId).ToList()
            Return Task.FromResult((txRec, CType(Nothing, OfficialReceipt), rets))
        End Function

        Public Function GetTransactionByIdAsync(id As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of SalesTransaction) Implements IPosCatalogAndSalesStore.GetTransactionByIdAsync
            RecordedTransactionLockModes.Add(lockMode)
            Dim res As SalesTransaction = If(Transactions.ContainsKey(id), Transactions(id), Nothing)
            Return Task.FromResult(res)
        End Function

        Public Function GetTransactionLinesLockedAsync(tx As IPosTransaction, transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SalesTransactionLine)) Implements IPosCatalogAndSalesStore.GetTransactionLinesLockedAsync
            Dim list As IReadOnlyList(Of SalesTransactionLine) = If(TransactionLines.ContainsKey(transactionId), TransactionLines(transactionId), New List(Of SalesTransactionLine)())
            Return Task.FromResult(list)
        End Function

        Public Function GetPriorReturnAndReversalTotalsAsync(tx As IPosTransaction, transactionId As Integer, productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of PriorReturnAndReversalTotals) Implements IPosCatalogAndSalesStore.GetPriorReturnAndReversalTotalsAsync
            Dim key = (transactionId, productId)
            If PriorTotalsByTxProduct.ContainsKey(key) Then
                Return Task.FromResult(PriorTotalsByTxProduct(key))
            End If
            Return Task.FromResult(New PriorReturnAndReversalTotals())
        End Function

        Public Function HasAnyReturnsForTransactionAsync(tx As IPosTransaction, transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosCatalogAndSalesStore.HasAnyReturnsForTransactionAsync
            Return Task.FromResult(SalesReturns.Any(Function(r) r.OriginalTransactionId = transactionId))
        End Function

        Public Function GetSaleCogsForTransactionAsync(tx As IPosTransaction, transactionId As Integer, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SaleCogsRecord)) Implements IPosCatalogAndSalesStore.GetSaleCogsForTransactionAsync
            Dim list As IReadOnlyList(Of SaleCogsRecord) = SaleCogs.Where(Function(c) c.TransactionId = transactionId AndAlso (Not productId.HasValue OrElse c.ProductId = productId.Value)).ToList()
            Return Task.FromResult(list)
        End Function

        Public Function InsertSalesReturnAsync(tx As IPosTransaction, record As SalesReturn, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.InsertSalesReturnAsync
            record.Id = NextReturnId
            NextReturnId += 1
            SalesReturns.Add(record)
            Return Task.FromResult(record.Id)
        End Function

        Public Function MarkTransactionVoidedAsync(tx As IPosTransaction, transactionId As Integer, expectedRowVersion As ULong, voidReason As String, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.MarkTransactionVoidedAsync
            If ForceZeroVoidUpdate Then Return Task.FromResult(0)
            Dim t = Transactions(transactionId)
            If t.RowVersion <> expectedRowVersion OrElse t.IsVoided Then Return Task.FromResult(0)
            t.IsVoided = True
            t.VoidReason = voidReason
            t.RowVersion += 1UL
            Return Task.FromResult(1)
        End Function

        Public Function InsertJournalEntryAsync(tx As IPosTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.InsertJournalEntryAsync
            JournalEntries.Add(draft)
            Return Task.FromResult(JournalEntries.Count)
        End Function

        Public Function IsActiveAuthorizerAsync(tx As IPosTransaction, username As String, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosCatalogAndSalesStore.IsActiveAuthorizerAsync
            Return Task.FromResult(ActiveAuthorizers.Contains(username))
        End Function

        Public Function GetPeriodSalesAndReturnsAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (PaymentBuckets As IReadOnlyList(Of PaymentBreakdownDto), ReturnCount As Integer, ReturnValue As Decimal, TopProducts As IReadOnlyList(Of TopProductSalesDto))) Implements IPosCatalogAndSalesStore.GetPeriodSalesAndReturnsAsync
            Return Task.FromResult(PeriodSummaryResult)
        End Function

        Public ReadOnly PeriodReferences As New List(Of DailySummaryReferenceRowDto)()
        Public ReadOnly ActivityLogs As New List(Of VISTA.Shared.Security.ActivityLogEntry)()

        Public Function GetPeriodReferencesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of DailySummaryReferenceRowDto)) Implements IPosCatalogAndSalesStore.GetPeriodReferencesAsync
            Return Task.FromResult(CType(PeriodReferences.Take(limit).ToList(), IReadOnlyList(Of DailySummaryReferenceRowDto)))
        End Function

        Public Function InsertActivityLogAsync(tx As IPosTransaction, entry As VISTA.Shared.Security.ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertActivityLogAsync
            ActivityLogs.Add(entry)
            Return Task.CompletedTask
        End Function
    End Class

    Friend NotInheritable Class FakeCreditStore
        Implements IPosCreditStore

        Public ReadOnly Accounts As New Dictionary(Of Integer, CreditAccount)()
        Public ReadOnly Payments As New List(Of CreditPayment)()
        Public ReadOnly ArAgingCandidates As New List(Of ArAgingRowDto)()
        Public Property ForceZeroUpdate As Boolean = False
        Public Property LastCountAsPayment As Boolean?

        Public Function GetAccountsAsync(Optional searchTerm As String = Nothing, Optional includeDeleted As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditAccount)) Implements IPosCreditStore.GetAccountsAsync
            Dim list As IReadOnlyList(Of CreditAccount) = Accounts.Values.Where(Function(a) includeDeleted OrElse Not a.IsDeleted).ToList()
            Return Task.FromResult(list)
        End Function

        Public Function GetAccountByIdAsync(id As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of CreditAccount) Implements IPosCreditStore.GetAccountByIdAsync
            Dim acc As CreditAccount = If(Accounts.ContainsKey(id), Accounts(id), Nothing)
            Return Task.FromResult(acc)
        End Function

        Public Function InsertAccountAsync(tx As IPosTransaction, account As CreditAccount, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.InsertAccountAsync
            account.Id = Accounts.Count + 1
            Accounts(account.Id) = account
            Return Task.FromResult(account.Id)
        End Function

        Public Function UpdateAccountDetailsAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, name As String, phone As String, address As String, notes As String, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.UpdateAccountDetailsAsync
            If ForceZeroUpdate Then Return Task.FromResult(0)
            Dim acc As CreditAccount = Nothing
            If Not Accounts.TryGetValue(id, acc) OrElse acc.RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
            acc.CustomerName = name
            acc.Phone = phone
            acc.Address = address
            acc.Notes = notes
            acc.RowVersion += 1UL
            Return Task.FromResult(1)
        End Function

        Public Function SoftDeleteAccountAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.SoftDeleteAccountAsync
            If ForceZeroUpdate Then Return Task.FromResult(0)
            Dim acc As CreditAccount = Nothing
            If Not Accounts.TryGetValue(id, acc) OrElse acc.IsDeleted OrElse acc.RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
            acc.IsDeleted = True
            acc.RowVersion += 1UL
            Return Task.FromResult(1)
        End Function

        Public Function ChargeCreditBalanceAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, chargeAmount As Decimal, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.ChargeCreditBalanceAsync
            If ForceZeroUpdate Then Return Task.FromResult(0)
            Dim acc As CreditAccount = Nothing
            If Not Accounts.TryGetValue(id, acc) OrElse acc.RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
            acc.CurrentBalance += chargeAmount
            acc.TotalCreditExtended += chargeAmount
            acc.IsBlocked = acc.CurrentBalance > 0D
            acc.LastTransactionDate = utcNow
            acc.RowVersion += 1UL
            Return Task.FromResult(1)
        End Function

        Public Function ApplyCreditReductionAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, reductionAmount As Decimal, countAsPayment As Boolean, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.ApplyCreditReductionAsync
            LastCountAsPayment = countAsPayment
            If ForceZeroUpdate Then Return Task.FromResult(0)
            Dim acc As CreditAccount = Nothing
            If Not Accounts.TryGetValue(id, acc) OrElse acc.RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
            acc.CurrentBalance -= reductionAmount
            If countAsPayment Then
                acc.TotalPaymentsReceived += reductionAmount
                acc.LastTransactionDate = utcNow
            End If
            acc.IsBlocked = acc.CurrentBalance > 0D
            acc.RowVersion += 1UL
            Return Task.FromResult(1)
        End Function

        Public Function InsertCreditPaymentAsync(tx As IPosTransaction, payment As CreditPayment, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.InsertCreditPaymentAsync
            payment.Id = Payments.Count + 1
            Payments.Add(payment)
            Return Task.FromResult(payment.Id)
        End Function

        Public Function GetPaymentHistoryAsync(creditAccountId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditPayment)) Implements IPosCreditStore.GetPaymentHistoryAsync
            Dim list As IReadOnlyList(Of CreditPayment) = Payments.Where(Function(p) p.CreditAccountId = creditAccountId).ToList()
            Return Task.FromResult(list)
        End Function

        Public Function GetCreditTransactionsAsync(creditAccountId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditTransactionHistoryItem)) Implements IPosCreditStore.GetCreditTransactionsAsync
            Dim list As IReadOnlyList(Of CreditTransactionHistoryItem) = Array.Empty(Of CreditTransactionHistoryItem)()
            Return Task.FromResult(list)
        End Function

        Public Function GetCreditReturnsByAccountAsync(creditAccountId As Integer, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditReturnHistoryItem)) Implements IPosCreditStore.GetCreditReturnsByAccountAsync
            Dim list As IReadOnlyList(Of CreditReturnHistoryItem) = Array.Empty(Of CreditReturnHistoryItem)()
            Return Task.FromResult(list)
        End Function

        Public Function GetArAgingCandidatesAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ArAgingRowDto)) Implements IPosCreditStore.GetArAgingCandidatesAsync
            Return Task.FromResult(Of IReadOnlyList(Of ArAgingRowDto))(ArAgingCandidates.ToList())
        End Function
    End Class

    Friend NotInheritable Class FakeShiftStore
        Implements IPosShiftStore

        Public ReadOnly Shifts As New Dictionary(Of Integer, CashierShift)()
        Public Property TotalsOverride As ShiftCashActivityTotals = New ShiftCashActivityTotals()
        Public Property HasBlockingIntents As Boolean = False
        Public Property ForceZeroClose As Boolean = False
        Private _nextShiftId As Integer = 1

        Public Function GetOpenShiftForTerminalAsync(terminalId As String, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of CashierShift) Implements IPosShiftStore.GetOpenShiftForTerminalAsync
            Dim openShift = Shifts.Values.FirstOrDefault(Function(s) s.Status = CashierShiftStatus.Open AndAlso String.Equals(s.TerminalId, terminalId, StringComparison.OrdinalIgnoreCase))
            Return Task.FromResult(openShift)
        End Function

        Public Function GetShiftByIdAsync(shiftId As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of CashierShift) Implements IPosShiftStore.GetShiftByIdAsync
            Dim s As CashierShift = Nothing
            Shifts.TryGetValue(shiftId, s)
            Return Task.FromResult(s)
        End Function

        Public Function GetShiftHistoryAsync(Optional terminalId As String = Nothing, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CashierShift)) Implements IPosShiftStore.GetShiftHistoryAsync
            Dim list As IReadOnlyList(Of CashierShift) = Shifts.Values.Where(Function(s) String.IsNullOrWhiteSpace(terminalId) OrElse String.Equals(s.TerminalId, terminalId, StringComparison.OrdinalIgnoreCase)).Take(limit).ToList()
            Return Task.FromResult(list)
        End Function

        Public Function InsertShiftAsync(tx As IPosTransaction, shift As CashierShift, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosShiftStore.InsertShiftAsync
            Dim id As Integer = _nextShiftId
            _nextShiftId += 1
            shift.Id = id
            Shifts(id) = shift
            Return Task.FromResult(id)
        End Function

        Public Function CloseShiftAsync(tx As IPosTransaction, shiftId As Integer, expectedRowVersion As ULong, expectedCash As Decimal, closingFloat As Decimal, cashVariance As Decimal, closedByUserId As Integer, closedAtUtc As DateTime, notes As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosShiftStore.CloseShiftAsync
            If ForceZeroClose Then Return Task.FromResult(0)
            Dim s = Shifts(shiftId)
            If s.RowVersion <> expectedRowVersion OrElse s.Status <> CashierShiftStatus.Open Then Return Task.FromResult(0)
            Return Task.FromResult(1)
        End Function

        Public Function GetShiftCashActivityTotalsAsync(shiftId As Integer, Optional tx As IPosTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of ShiftCashActivityTotals) Implements IPosShiftStore.GetShiftCashActivityTotalsAsync
            Return Task.FromResult(TotalsOverride)
        End Function

        Public Function HasBlockingPaymentIntentsForShiftAsync(tx As IPosTransaction, shiftId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosShiftStore.HasBlockingPaymentIntentsForShiftAsync
            Return Task.FromResult(HasBlockingIntents)
        End Function
    End Class

    Friend NotInheritable Class FakeReceiptAndVatStore
        Implements IPosReceiptAndVatStore

        Public Property VatConfig As New VatConfiguration() With {
            .Id = 1, .IsVatRegistered = True, .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D,
            .BusinessTIN = "123-456-789-000", .BusinessName = "Villon Farm Supply", .BusinessAddress = "Bukidnon",
            .EffectiveFrom = New DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), .RowVersion = 1UL
        }
        Public Property SeqHead As New ReceiptSequenceHead() With {
            .FiscalYear = 2026, .NextValue = 1, .LastIntegrityHash = New String("0"c, 64), .RowVersion = 1UL
        }
        Public Property ForceZeroSeqUpdate As Boolean = False
        Public Property ForceZeroVatUpdate As Boolean = False
        Public ReadOnly Receipts As New Dictionary(Of Integer, OfficialReceipt)()
        Public ReadOnly Integrities As New Dictionary(Of Integer, ReceiptIntegrity)()
        Public ReadOnly TransactionsById As New Dictionary(Of Integer, SalesTransaction)()
        Public ReadOnly TamperLogs As New List(Of TamperAuditInsertDto)()

        Public Function GetVatConfigurationAsync(Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatConfiguration) Implements IPosReceiptAndVatStore.GetVatConfigurationAsync
            Return Task.FromResult(VatConfig)
        End Function

        Public Function UpdateVatConfigurationAsync(tx As IPosTransaction, expectedRowVersion As ULong, request As UpdateVatSettingsRequest, effectiveFromUtc As DateTime, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.UpdateVatConfigurationAsync
            If ForceZeroVatUpdate OrElse VatConfig.RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
            VatConfig.IsVatRegistered = request.IsVatRegistered
            VatConfig.BusinessTIN = If(String.IsNullOrWhiteSpace(request.BusinessTIN), Nothing, request.BusinessTIN.Trim())
            VatConfig.VatRate = request.VatRate
            VatConfig.NonVatPercentageTaxRate = request.NonVatPercentageTaxRate
            VatConfig.BusinessName = request.BusinessName
            VatConfig.BusinessAddress = request.BusinessAddress
            VatConfig.EffectiveFrom = effectiveFromUtc
            VatConfig.RowVersion += 1UL
            Return Task.FromResult(1)
        End Function

        Public Function LockReceiptSequenceHeadAsync(tx As IPosTransaction, Optional ct As CancellationToken = Nothing) As Task(Of ReceiptSequenceHead) Implements IPosReceiptAndVatStore.LockReceiptSequenceHeadAsync
            Return Task.FromResult(SeqHead)
        End Function

        Public Function UpdateReceiptSequenceHeadAsync(tx As IPosTransaction, newFiscalYear As Integer, nextValueAfterIssue As Integer, newHash As String, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.UpdateReceiptSequenceHeadAsync
            If ForceZeroSeqUpdate OrElse SeqHead.RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
            SeqHead.FiscalYear = newFiscalYear
            SeqHead.NextValue = nextValueAfterIssue
            SeqHead.LastIntegrityHash = newHash
            SeqHead.RowVersion += 1UL
            Return Task.FromResult(1)
        End Function

        Public Function InsertOfficialReceiptAsync(tx As IPosTransaction, receipt As OfficialReceipt, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.InsertOfficialReceiptAsync
            receipt.Id = Receipts.Count + 1
            Receipts(receipt.Id) = receipt
            Return Task.FromResult(receipt.Id)
        End Function

        Public Function InsertReceiptIntegrityAsync(tx As IPosTransaction, integrity As ReceiptIntegrity, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.InsertReceiptIntegrityAsync
            integrity.Id = Integrities.Count + 1
            Integrities(integrity.ReceiptId) = integrity
            Return Task.FromResult(integrity.Id)
        End Function

        Public Function GetReceiptIntegrityBundleAsync(receiptId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of (Receipt As OfficialReceipt, Transaction As SalesTransaction, Integrity As ReceiptIntegrity)) Implements IPosReceiptAndVatStore.GetReceiptIntegrityBundleAsync
            Dim r As OfficialReceipt = If(Receipts.ContainsKey(receiptId), Receipts(receiptId), Nothing)
            If r Is Nothing Then Return Task.FromResult((CType(Nothing, OfficialReceipt), CType(Nothing, SalesTransaction), CType(Nothing, ReceiptIntegrity)))
            Dim t As SalesTransaction = If(TransactionsById.ContainsKey(r.TransactionId), TransactionsById(r.TransactionId), Nothing)
            Dim i As ReceiptIntegrity = If(Integrities.ContainsKey(receiptId), Integrities(receiptId), Nothing)
            Return Task.FromResult((r, t, i))
        End Function

        Public Function InsertTamperAuditLogAutocommitAsync(entry As TamperAuditInsertDto, Optional ct As CancellationToken = Nothing) As Task Implements IPosReceiptAndVatStore.InsertTamperAuditLogAutocommitAsync
            TamperLogs.Add(entry)
            Return Task.CompletedTask
        End Function
    End Class

    <Collection("SessionContext")>
    Public Class PosServiceTests
        Implements IDisposable

        Public Sub New()
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Private Shared Sub SignInAs(role As UserRole, Optional username As String = "cashier", Optional perms As IEnumerable(Of String) = Nothing)
            Dim granted = If(perms, PermissionCodes.AllCodes)
            SessionContext.InitializeSession(1, username, role, granted)
        End Sub

        Private Shared Function BuildHarness() As (Runner As FakePosTxRunner, Cat As FakeCatalogAndSalesStore, Cred As FakeCreditStore, Rec As FakeReceiptAndVatStore)
            Dim runner As New FakePosTxRunner()
            Dim cat As New FakeCatalogAndSalesStore()
            Dim cred As New FakeCreditStore()
            Dim rec As New FakeReceiptAndVatStore()
            cat.Products(1) = New PosProductCatalogItem() With {.ProductId = 1, .Sku = "FERT-001", .ProductName = "Complete Fertilizer", .DefaultVatTreatment = VatTreatment.Vatable, .RetailPrice = 1344D, .IsActive = True}
            cat.Batches(10) = New StockBatchSnapshot() With {.BatchId = 10, .ProductId = 1, .QuantityRemaining = 10, .UnitCost = 1000D, .ReceiptDate = New DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc), .RowVersion = 1UL}
            cred.Accounts(1) = New CreditAccount() With {.Id = 1, .CustomerName = "Maria Santos", .CurrentBalance = 0D, .IsBlocked = False, .RowVersion = 1UL}
            Return (runner, cat, cred, rec)
        End Function

        <Fact>
        Public Async Function RoleGuards_DenyOwnerAndUnauthorizedCashierActions() As Task
            Dim h = BuildHarness()
            Dim chk As New CheckoutService(h.Runner, h.Cat, h.Cred, h.Rec)
            Dim credSvc As New CreditManagementService(h.Runner, h.Cred, h.Cat)
            Dim retSvc As New SalesReturnService(h.Runner, h.Cat, h.Cred)
            Dim voidSvc As New VoidTransactionService(h.Runner, h.Cat, h.Cred)
            Dim vatSvc As New VatSettingsService(h.Runner, h.Cat, h.Rec)

            For Each blockedRole As UserRole In {UserRole.Owner, UserRole.ProcurementClerk, UserRole.InventoryClerk, UserRole.Accountant}
                SignInAs(blockedRole, blockedRole.ToString().ToLowerInvariant(), PermissionCodes.AllCodes)
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest()))
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() credSvc.CreateAccountAsync(New SaveCreditAccountRequest()))
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() retSvc.ProcessReturnAsync(New ReturnRequest()))
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() voidSvc.VoidTransactionAsync(1, 1UL, "x"))
                Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() vatSvc.UpdateAsync(New UpdateVatSettingsRequest()))
            Next

            SignInAs(UserRole.Cashier, "cashier", {PermissionCodes.POS_VIEW, PermissionCodes.POS_CHECKOUT, PermissionCodes.POS_CREDIT_MANAGE})
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() voidSvc.VoidTransactionAsync(1, 1UL, "x"))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() vatSvc.UpdateAsync(New UpdateVatSettingsRequest()))
        End Function

        <Fact>
        Public Async Function CheckoutService_ValidatesQuotesTenderCreditAndYearRollover() As Task
            Dim h = BuildHarness()
            Dim chk As New CheckoutService(h.Runner, h.Cat, h.Cred, h.Rec)
            SignInAs(UserRole.Cashier)
            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2027, 1, 1, 2, 0, 0, DateTimeKind.Utc))

            ' Invalid inputs
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {.TerminalId = "", .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {.TerminalId = "POS-01", .Items = Array.Empty(Of CheckoutItemRequest)()}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {.TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 1.234D, .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {.TerminalId = "POS-01", .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}, New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}}))

            ' Quote price conflict
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1200D}}
            }))

            ' Insufficient stock
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 20000D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 1440D, .ExpectedGrandTotal = 13440D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 11, .ExpectedUnitPrice = 1344D}}
            }))

            ' Credit checkout with Jan 1 2027 rollover (SeqHead.FiscalYear 2026 -> 2027 resets NextValue to 1, keeps LastIntegrityHash)
            Dim prevHashAnchor As String = h.Rec.SeqHead.LastIntegrityHash
            Dim res = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Credit, .CreditAccountId = 1,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            Assert.Equal("OR-2027-0001", res.Receipt.ReceiptNumber)
            Assert.Equal(prevHashAnchor, res.Integrity.PreviousHash)
            Assert.Equal(res.Transaction.TransactionDate.AddYears(10), res.Integrity.RetentionExpiresAt)
            Assert.Equal(200D, h.Cat.RevenueRecords(0).GrossProfit)
            Assert.True(h.Cred.Accounts(1).IsBlocked)

            ' Second credit attempt must throw CreditBlockedException
            Dim blockedEx As CreditBlockedException = Await Assert.ThrowsAsync(Of CreditBlockedException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Credit, .CreditAccountId = 1,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            }))
            Assert.IsAssignableFrom(Of InvalidOperationException)(blockedEx)

            ' Soft-deleted credit account must throw CreditBlockedException
            h.Cred.Accounts(2) = New CreditAccount() With {.Id = 2, .CustomerName = "Deleted", .IsDeleted = True, .IsBlocked = False, .CurrentBalance = 0D, .RowVersion = 1UL}
            Await Assert.ThrowsAsync(Of CreditBlockedException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Credit, .CreditAccountId = 2,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            }))

            ' Cash under-tender, non-exact GCash/BankTransfer, Credit missing Id, CartDiscount > subtotal, GrandTotal = 0 Credit
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 1000D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            }))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.GCash, .AmountTendered = 1500D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            }))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.BankTransfer, .AmountTendered = 1300D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            }))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Credit, .CreditAccountId = Nothing,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            }))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 0D, .CartDiscountAmount = 2000D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 0D, .ExpectedGrandTotal = 0D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            }))
            h.Cred.Accounts(3) = New CreditAccount() With {.Id = 3, .CustomerName = "Zero Credit", .IsDeleted = False, .IsBlocked = False, .CurrentBalance = 0D, .RowVersion = 1UL}
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Credit, .CreditAccountId = 3, .CartDiscountAmount = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 0D, .ExpectedGrandTotal = 0D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            }))

            ' Quote conflicts on ExpectedIsVatRegistered, ExpectedVatAmount, ExpectedGrandTotal
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = False, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            }))
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 100D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            }))
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1300D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            }))

            ' VAT config rejections
            h.Rec.VatConfig.BusinessName = " "
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            }))
            h.Rec.VatConfig.BusinessName = "Villon Farm Supply"
            h.Rec.VatConfig.BusinessTIN = " "
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            }))
            h.Rec.VatConfig.BusinessTIN = "123-456-789-000"
            h.Rec.VatConfig.VatRate = 0D
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            }))
            h.Rec.VatConfig.VatRate = 0.12D

            ' 0-row batch deduction throws ConcurrencyConflictException
            h.Cat.ForceZeroBatchUpdate = True
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            }))
            h.Cat.ForceZeroBatchUpdate = False
        End Function

        <Fact>
        Public Async Function CheckoutService_DoesNotRegressReceiptFiscalYearWhenSeqHeadIsAheadOfClock() As Task
            Dim h = BuildHarness()
            Dim chk As New CheckoutService(h.Runner, h.Cat, h.Cred, h.Rec)
            SignInAs(UserRole.Cashier)
            Dim prevHashAnchor As String = "abcdef0123456789abcdef0123456789abcdef0123456789abcdef0123456789"
            h.Rec.SeqHead.FiscalYear = 2027
            h.Rec.SeqHead.NextValue = 2
            h.Rec.SeqHead.LastIntegrityHash = prevHashAnchor

            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc))
            Try
                Dim res = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                    .TerminalId = "POS-01",
                    .PaymentMethod = PaymentMethod.Cash,
                    .AmountTendered = 1344D,
                    .ExpectedIsVatRegistered = True,
                    .ExpectedVatAmount = 144D,
                    .ExpectedGrandTotal = 1344D,
                    .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
                })
                Assert.Equal("OR-2027-0002", res.Receipt.ReceiptNumber)
                Assert.Equal(2027, h.Rec.SeqHead.FiscalYear)
                Assert.Equal(3, h.Rec.SeqHead.NextValue)
                Assert.Equal(prevHashAnchor, res.Integrity.PreviousHash)
            Finally
                ManilaBusinessClock.ResetClock()
            End Try
        End Function

        <Fact>
        Public Async Function CreditManagementService_ValidatesCrudPaymentsAndOverdueStats() As Task
            Dim h = BuildHarness()
            Dim svc As New CreditManagementService(h.Runner, h.Cred, h.Cat)
            SignInAs(UserRole.Cashier)

            Dim id = Await svc.CreateAccountAsync(New SaveCreditAccountRequest() With {.CustomerName = "Pedro", .Phone = "0917"})
            Await svc.UpdateAccountAsync(id, 1UL, New SaveCreditAccountRequest() With {.CustomerName = "Pedro Reyes"})

            ' Over-length phone and address rejected
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateAccountAsync(New SaveCreditAccountRequest() With {.CustomerName = "X", .Phone = New String("9"c, 65)}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateAccountAsync(New SaveCreditAccountRequest() With {.CustomerName = "X", .Address = New String("A"c, 513)}))

            ' Payment validations: Credit method, overpayment, stale RowVersion
            h.Cred.Accounts(id).CurrentBalance = 500D
            h.Cred.Accounts(id).IsBlocked = True
            h.Cred.Accounts(id).LastTransactionDate = New DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)

            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.RecordPaymentAsync(New RecordCreditPaymentRequest() With {.CreditAccountId = id, .ExpectedRowVersion = 2UL, .Amount = 100D, .PaymentMethod = PaymentMethod.Credit}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.RecordPaymentAsync(New RecordCreditPaymentRequest() With {.CreditAccountId = id, .ExpectedRowVersion = 2UL, .Amount = 600D, .PaymentMethod = PaymentMethod.Cash}))
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.RecordPaymentAsync(New RecordCreditPaymentRequest() With {.CreditAccountId = id, .ExpectedRowVersion = 99UL, .Amount = 100D, .PaymentMethod = PaymentMethod.Cash}))

            ' Soft delete blocked with balance > 0
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.SoftDeleteAccountAsync(id, 2UL))

            ' Settle full balance via GCash -> unlocks IsBlocked & stamps LastTransactionDate
            Dim prevDate As DateTime? = h.Cred.Accounts(id).LastTransactionDate
            Await svc.RecordPaymentAsync(New RecordCreditPaymentRequest() With {.CreditAccountId = id, .ExpectedRowVersion = 2UL, .Amount = 500D, .PaymentMethod = PaymentMethod.GCash})
            Assert.False(h.Cred.Accounts(id).IsBlocked)
            Assert.True(h.Cred.LastCountAsPayment)
            Assert.NotEqual(prevDate, h.Cred.Accounts(id).LastTransactionDate)

            Await svc.SoftDeleteAccountAsync(id, 3UL)
            Assert.True(h.Cred.Accounts(id).IsDeleted)
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.UpdateAccountAsync(id, 4UL, New SaveCreditAccountRequest() With {.CustomerName = "Z"}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.SoftDeleteAccountAsync(id, 4UL))

            ' Summary stats overdue count
            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 12, 1, 4, 0, 0, DateTimeKind.Utc))
            Dim stats = svc.GetCreditSummaryStats({
                New CreditAccount() With {.CurrentBalance = 100D, .IsBlocked = True, .LastTransactionDate = New DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc)},
                New CreditAccount() With {.CurrentBalance = 50D, .IsBlocked = True, .LastTransactionDate = New DateTime(2026, 11, 25, 0, 0, 0, DateTimeKind.Utc)}
            })
            Assert.Equal(150D, stats.TotalOutstanding)
            Assert.Equal(2, stats.BlockedCount)
            Assert.Equal(1, stats.OverdueCount)
        End Function

        <Fact>
        Public Async Function SalesReturnAndVoidServices_EnforceGuardsAndReversals() As Task
            Dim h = BuildHarness()
            Dim chk As New CheckoutService(h.Runner, h.Cat, h.Cred, h.Rec)
            Dim retSvc As New SalesReturnService(h.Runner, h.Cat, h.Cred)
            Dim voidSvc As New VoidTransactionService(h.Runner, h.Cat, h.Cred)
            SignInAs(UserRole.Cashier, "cashier")

            Dim res = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })

            ' Cashier without AuthorizedBy -> ArgumentException; invalid authorizer -> InvalidOperationException
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() retSvc.ProcessReturnAsync(New ReturnRequest() With {.OriginalTransactionId = res.Transaction.Id, .ProductId = 1, .QuantityReturned = 1, .Reason = "Damaged"}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() retSvc.ProcessReturnAsync(New ReturnRequest() With {.OriginalTransactionId = res.Transaction.Id, .ProductId = 1, .QuantityReturned = 1, .Reason = "Damaged", .AuthorizedBy = "rogue"}))

            ' Valid cashier return with manager override
            Dim retId = Await retSvc.ProcessReturnAsync(New ReturnRequest() With {
                .OriginalTransactionId = res.Transaction.Id, .ProductId = 1, .QuantityReturned = 1,
                .Reason = "Damaged", .IsRestocked = True, .AuthorizedBy = "manager"
            })
            Assert.True(retId > 0)
            Assert.Equal(10, h.Cat.Batches(10).QuantityRemaining)

            ' Voiding a transaction that has returns fails (Manager role)
            SignInAs(UserRole.Manager, "manager")
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() voidSvc.VoidTransactionAsync(res.Transaction.Id, 1UL, "Mistake"))

            ' Second sale voided cleanly checks RowVersion before IsVoided and stamps RecordDate = origTx.TransactionDate
            Dim res2 = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Credit, .CreditAccountId = 1,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            h.Cat.RecordedTransactionLockModes.Clear()
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() voidSvc.VoidTransactionAsync(res2.Transaction.Id, 99UL, "Key error"))
            Assert.Equal(RowLockMode.None, h.Cat.RecordedTransactionLockModes(0))
            Assert.Equal(RowLockMode.ForUpdate, h.Cat.RecordedTransactionLockModes(1))
            Await voidSvc.VoidTransactionAsync(res2.Transaction.Id, 1UL, "Key error")
            Assert.True(h.Cat.Transactions(res2.Transaction.Id).IsVoided)
            Assert.False(h.Cred.Accounts(1).IsBlocked)
            Assert.False(h.Cred.LastCountAsPayment)
            Assert.Equal(res2.Transaction.TransactionDate, h.Cat.RevenueRecords.Last().RecordDate)
            Assert.Contains(h.Cat.ActivityLogs, Function(l) l.ActionType = VISTA.Shared.Security.ActivityActionTypes.POS_RETURN AndAlso l.SourceApp = "VISTA.PointOfSale")
            Assert.Contains(h.Cat.ActivityLogs, Function(l) l.ActionType = VISTA.Shared.Security.ActivityActionTypes.POS_VOID AndAlso l.SourceApp = "VISTA.PointOfSale")

            ' RowVersion-before-IsVoided precedence on already-voided transaction
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() voidSvc.VoidTransactionAsync(res2.Transaction.Id, 1UL, "Stale RV"))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() voidSvc.VoidTransactionAsync(res2.Transaction.Id, 2UL, "Already voided"))

            ' Closed period, filed VAT, partial-credit denials, and missing-batch guard on return & void
            Dim res3 = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Credit, .CreditAccountId = 1,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            h.Cat.PeriodOpen = False
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() retSvc.ProcessReturnAsync(New ReturnRequest() With {.OriginalTransactionId = res3.Transaction.Id, .ProductId = 1, .QuantityReturned = 1, .Reason = "Closed"}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() voidSvc.VoidTransactionAsync(res3.Transaction.Id, 1UL, "Closed"))
            h.Cat.PeriodOpen = True
            h.Cat.HasFiledVat = True
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() retSvc.ProcessReturnAsync(New ReturnRequest() With {.OriginalTransactionId = res3.Transaction.Id, .ProductId = 1, .QuantityReturned = 1, .Reason = "Filed"}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() voidSvc.VoidTransactionAsync(res3.Transaction.Id, 1UL, "Filed"))
            h.Cat.HasFiledVat = False

            ' Partial-credit settlement blocks return and void
            Dim savedBal As Decimal = h.Cred.Accounts(1).CurrentBalance
            h.Cred.Accounts(1).CurrentBalance = 100D
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() retSvc.ProcessReturnAsync(New ReturnRequest() With {.OriginalTransactionId = res3.Transaction.Id, .ProductId = 1, .QuantityReturned = 1, .Reason = "Partial"}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() voidSvc.VoidTransactionAsync(res3.Transaction.Id, 1UL, "Partial"))
            h.Cred.Accounts(1).CurrentBalance = savedBal

            ' Missing batch throws InvalidOperationException (not KeyNotFoundException)
            Dim savedBatch = h.Cat.Batches(10)
            h.Cat.Batches.Remove(10)
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() retSvc.ProcessReturnAsync(New ReturnRequest() With {.OriginalTransactionId = res3.Transaction.Id, .ProductId = 1, .QuantityReturned = 1, .Reason = "MissingBatch", .IsRestocked = True}))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() voidSvc.VoidTransactionAsync(res3.Transaction.Id, 1UL, "MissingBatch"))
            h.Cat.Batches(10) = savedBatch
        End Function

        <Fact>
        Public Async Function CheckoutService_LogsDiscountCategoryOnlyWhenDiscountApplied_AndSummaryExposesRecentReferences() As Task
            Dim h = BuildHarness()
            Dim chk As New CheckoutService(h.Runner, h.Cat, h.Cred, h.Rec)
            SignInAs(UserRole.Cashier)

            Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 5000D,
                .CartDiscountAmount = 100D, .DiscountCategory = "Seasonal Promo",
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 133.29D, .ExpectedGrandTotal = 1244D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            Dim withDiscount = h.Cat.ActivityLogs.Last(Function(l) l.ActionType = VISTA.Shared.Security.ActivityActionTypes.POS_CHECKOUT)
            Assert.Contains("Seasonal Promo", withDiscount.Summary, StringComparison.Ordinal)

            Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 5000D,
                .CartDiscountAmount = 0D, .DiscountCategory = "Seasonal Promo",
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            Dim noDiscount = h.Cat.ActivityLogs.Last(Function(l) l.ActionType = VISTA.Shared.Security.ActivityActionTypes.POS_CHECKOUT)
            Assert.DoesNotContain("Seasonal Promo", noDiscount.Summary, StringComparison.Ordinal)
            Assert.DoesNotContain("Discount:", noDiscount.Summary, StringComparison.Ordinal)

            h.Cat.PeriodReferences.Add(New DailySummaryReferenceRowDto() With {.TransactionNumber = "TX-1", .ReceiptNumber = "OR-1", .PaymentMethod = PaymentMethod.Cash, .TotalAmount = 100D, .OccurredAtUtc = DateTime.UtcNow})
            Dim sumSvc As New DailySummaryService(h.Cat)
            Dim summary = Await sumSvc.GetDailySummaryAsync(New Date(2026, 12, 1))
            Assert.Single(summary.RecentReferences)
            Assert.Equal("TX-1", summary.RecentReferences(0).TransactionNumber)

            Dim held As New HeldCartSnapshot() With {.CartDiscountCategory = "Loyalty / Suki"}
            Assert.Equal("Loyalty / Suki", held.CartDiscountCategory)
        End Function

        <Fact>
        Public Async Function ReceiptIntegrityService_DetectsAllThreeTamperKinds() As Task
            Dim h = BuildHarness()
            Dim chk As New CheckoutService(h.Runner, h.Cat, h.Cred, h.Rec)
            Dim intSvc As New ReceiptIntegrityService(h.Rec)
            SignInAs(UserRole.Cashier)

            Dim res = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            h.Rec.TransactionsById(res.Transaction.Id) = res.Transaction

            Dim validPreview = Await intSvc.PrepareReceiptPreviewAsync(res.Receipt.Id)
            Assert.True(validPreview.Integrity.IsValid)

            ' PayloadMismatch
            res.Transaction.Lines(0).UnitPrice = 999D
            Dim payloadTamper = Await intSvc.VerifyReceiptForInspectionOrReprintAsync(res.Receipt.Id)
            Assert.Equal("PayloadMismatch", payloadTamper.FailureKind)
            Assert.True(payloadTamper.TamperLogged)
            Dim log1 = h.Rec.TamperLogs.Last()
            Assert.Equal(res.Receipt.Id, log1.ReceiptId)
            Assert.Equal(res.Receipt.ReceiptNumber, log1.ReceiptNumber)
            Assert.Equal("PayloadMismatch", log1.TamperKind)
            Assert.Equal("ReceiptIntegrityService", log1.DetectedByService)
            Assert.Equal("VISTA.PointOfSale", log1.SourceApp)
            Assert.Equal("cashier", log1.OperatingUser)
            Assert.False(String.IsNullOrWhiteSpace(log1.ExpectedValue))
            Assert.False(String.IsNullOrWhiteSpace(log1.ActualValue))
            Assert.Contains("liveTotalAmount", log1.AdditionalContextJson, StringComparison.Ordinal)

            ' HashMismatch
            h.Rec.Integrities(res.Receipt.Id).IntegrityHash = New String("f"c, 64)
            Dim hashTamper = Await intSvc.VerifyReceiptForInspectionOrReprintAsync(res.Receipt.Id)
            Assert.Equal("HashMismatch", hashTamper.FailureKind)

            ' MissingIntegrityRecord
            h.Rec.Integrities.Remove(res.Receipt.Id)
            Dim missingTamper = Await intSvc.VerifyReceiptForInspectionOrReprintAsync(res.Receipt.Id)
            Assert.Equal("MissingIntegrityRecord", missingTamper.FailureKind)
        End Function

        <Fact>
        Public Async Function DailySummaryAndVatSettingsServices_VerifyAggregatesAndGovernance() As Task
            Dim h = BuildHarness()
            Dim sumSvc As New DailySummaryService(h.Cat)
            Dim vatSvc As New VatSettingsService(h.Runner, h.Cat, h.Rec)

            ' Zero-count AverageTicket = 0D
            Dim emptyDaily = Await sumSvc.GetDailySummaryAsync(New Date(2026, 12, 1))
            Assert.Equal("2026-12-01 (PHT)", emptyDaily.PeriodLabel)
            Assert.Equal(0D, emptyDaily.AverageTicket)
            Assert.Equal(4, emptyDaily.PaymentBreakdown.Count)

            h.Cat.PeriodSummaryResult = (
                New PaymentBreakdownDto() {
                    New PaymentBreakdownDto() With {.PaymentMethod = PaymentMethod.Cash, .TransactionCount = 2, .TotalAmount = 300D},
                    New PaymentBreakdownDto() With {.PaymentMethod = PaymentMethod.GCash, .TransactionCount = 1, .TotalAmount = 100D}
                },
                1, 50D,
                New TopProductSalesDto() {New TopProductSalesDto() With {.ProductId = 1, .ProductName = "FERT-001", .QuantitySold = 2, .TotalRevenue = 300D}}
            )
            Dim weekly = Await sumSvc.GetWeeklySummaryAsync(New Date(2026, 12, 2))
            Assert.Equal("2026-11-30 to 2026-12-06 (PHT)", weekly.PeriodLabel)
            Assert.Equal(350D, weekly.NetSales)
            Assert.Equal(PaymentMethod.Cash, weekly.PaymentBreakdown(0).PaymentMethod)

            Dim monthly = Await sumSvc.GetMonthlySummaryAsync(2026, 12)
            Assert.Equal("2026-12 (PHT)", monthly.PeriodLabel)

            ' VatSettingsService
            SignInAs(UserRole.Manager, "manager")
            Dim fixedUtc As New DateTime(2026, 12, 1, 5, 0, 0, DateTimeKind.Utc)
            ManilaBusinessClock.SetUtcNowProvider(Function() fixedUtc)
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() vatSvc.UpdateAsync(New UpdateVatSettingsRequest() With {.ExpectedRowVersion = 1UL, .IsVatRegistered = True, .BusinessTIN = "bad", .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D, .BusinessName = "V", .BusinessAddress = "A"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() vatSvc.UpdateAsync(New UpdateVatSettingsRequest() With {.ExpectedRowVersion = 1UL, .IsVatRegistered = True, .BusinessTIN = "123-456-789-000", .VatRate = 0D, .NonVatPercentageTaxRate = 0.03D, .BusinessName = "V", .BusinessAddress = "A"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() vatSvc.UpdateAsync(New UpdateVatSettingsRequest() With {.ExpectedRowVersion = 1UL, .IsVatRegistered = True, .BusinessTIN = "123-456-789-000", .VatRate = 1D, .NonVatPercentageTaxRate = 0.03D, .BusinessName = "V", .BusinessAddress = "A"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() vatSvc.UpdateAsync(New UpdateVatSettingsRequest() With {.ExpectedRowVersion = 1UL, .IsVatRegistered = True, .BusinessTIN = "123-456-789-000", .VatRate = 0.12D, .NonVatPercentageTaxRate = 0D, .BusinessName = "V", .BusinessAddress = "A"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() vatSvc.UpdateAsync(New UpdateVatSettingsRequest() With {.ExpectedRowVersion = 1UL, .IsVatRegistered = True, .BusinessTIN = "123-456-789-000", .VatRate = 0.12D, .NonVatPercentageTaxRate = 1D, .BusinessName = "V", .BusinessAddress = "A"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() vatSvc.UpdateAsync(New UpdateVatSettingsRequest() With {.ExpectedRowVersion = 1UL, .IsVatRegistered = True, .BusinessTIN = "123-456-789-000", .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D, .BusinessName = " ", .BusinessAddress = "A"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() vatSvc.UpdateAsync(New UpdateVatSettingsRequest() With {.ExpectedRowVersion = 1UL, .IsVatRegistered = True, .BusinessTIN = "123-456-789-000", .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D, .BusinessName = "V", .BusinessAddress = New String("A"c, 513)}))

            ' Blank non-VAT TIN stored as Nothing & EffectiveFrom = utcNow
            Dim updated = Await vatSvc.UpdateAsync(New UpdateVatSettingsRequest() With {
                .ExpectedRowVersion = 1UL, .IsVatRegistered = False, .BusinessTIN = "   ",
                .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D, .BusinessName = "Villon Farm", .BusinessAddress = "Bukidnon"
            })
            Assert.Null(updated.BusinessTIN)
            Assert.Equal(fixedUtc, updated.EffectiveFrom)

            ' 14-digit branch TIN valid; closed period denied
            Dim updatedVat = Await vatSvc.UpdateAsync(New UpdateVatSettingsRequest() With {
                .ExpectedRowVersion = 2UL, .IsVatRegistered = True, .BusinessTIN = "123-456-789-00000",
                .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D, .BusinessName = "Villon Farm", .BusinessAddress = "Bukidnon"
            })
            Assert.Equal("123-456-789-00000", updatedVat.BusinessTIN)

            h.Cat.PeriodOpen = False
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() vatSvc.UpdateAsync(New UpdateVatSettingsRequest() With {
                .ExpectedRowVersion = 3UL, .IsVatRegistered = True, .BusinessTIN = "123-456-789-000",
                .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D, .BusinessName = "Villon Farm", .BusinessAddress = "Bukidnon"
            }))
        End Function

        <Fact>
        Public Async Function Services_ReadPassThroughsAndValidationBranches_CoverRemainingPaths() As Task
            Dim h = BuildHarness()
            Dim chk As New CheckoutService(h.Runner, h.Cat, h.Cred, h.Rec)
            Dim credSvc As New CreditManagementService(h.Runner, h.Cred, h.Cat)
            Dim retSvc As New SalesReturnService(h.Runner, h.Cat, h.Cred)
            Dim vatSvc As New VatSettingsService(h.Runner, h.Cat, h.Rec)

            ' CheckoutService read pass-throughs
            Assert.Single(Await chk.SearchCatalogAsync(Nothing, 50))
            Assert.Single(Await chk.GetCatalogItemsByIdsAsync({1}))
            Assert.Empty((Await chk.GetTransactionsPageAsync(New TransactionPageRequest())).Items)
            Dim missingDetail = Await chk.GetTransactionDetailAsync(999)
            Assert.Null(missingDetail.Transaction)

            ' CreditManagementService read pass-throughs
            Assert.Single(Await credSvc.GetAccountsAsync())
            Assert.NotNull(Await credSvc.GetAccountByIdAsync(1))
            Assert.Empty(Await credSvc.GetPaymentHistoryAsync(1))
            Assert.Empty(Await credSvc.GetCreditTransactionsAsync(1))

            ' VatSettingsService read & TIN helper
            Assert.NotNull(Await vatSvc.GetCurrentAsync())
            Assert.False(VatSettingsService.IsValidBirTinFormat(" "))
            Assert.True(VatSettingsService.IsValidBirTinFormat("123-456-789-000"))

            ' SalesReturnService Manager direct return + invalid arg branches
            SignInAs(UserRole.Manager, "manager")
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() retSvc.ProcessReturnAsync(New ReturnRequest() With {.OriginalTransactionId = 0, .ProductId = 1, .QuantityReturned = 1, .Reason = "x"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() retSvc.ProcessReturnAsync(New ReturnRequest() With {.OriginalTransactionId = 1, .ProductId = 1, .QuantityReturned = 0, .Reason = "x"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() retSvc.ProcessReturnAsync(New ReturnRequest() With {.OriginalTransactionId = 1, .ProductId = 1, .QuantityReturned = 1, .Reason = " "}))

            Dim sale = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.GCash, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            Dim mgrRetId = Await retSvc.ProcessReturnAsync(New ReturnRequest() With {
                .OriginalTransactionId = sale.Transaction.Id, .ProductId = 1, .QuantityReturned = 1,
                .Reason = "Manager direct return", .IsRestocked = False
            })
            Assert.True(mgrRetId > 0)
            Assert.False(PosStoreSqlHelper.IsTranslatableConstraintException(Nothing))
        End Function

        <Fact>
        Public Async Function CashierShiftService_OpenXReadingCloseVarianceAndGuards_Work() As Task
            Dim h = BuildHarness()
            Dim shiftStore As New FakeShiftStore()
            Dim shiftSvc As New CashierShiftService(h.Runner, shiftStore, h.Cat)

            SignInAs(UserRole.Owner, "owner", PermissionCodes.AllCodes)
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() shiftSvc.OpenShiftAsync(New OpenShiftRequest() With {.TerminalId = "POS-01", .OpeningFloat = 1000D}))

            SignInAs(UserRole.Cashier, "cashier", {PermissionCodes.POS_VIEW, PermissionCodes.POS_SHIFT_OPERATE})
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() shiftSvc.OpenShiftAsync(New OpenShiftRequest() With {.TerminalId = "", .OpeningFloat = 1000D}))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() shiftSvc.OpenShiftAsync(New OpenShiftRequest() With {.TerminalId = "POS-01", .OpeningFloat = -1D}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() shiftSvc.OpenShiftAsync(New OpenShiftRequest() With {.TerminalId = "POS-01", .OpeningFloat = 100.123D}))

            Dim shift = Await shiftSvc.OpenShiftAsync(New OpenShiftRequest() With {.TerminalId = "POS-01", .OpeningFloat = 1000D, .Notes = "Morning shift"})
            Assert.Equal(CashierShiftStatus.Open, shift.Status)
            Assert.NotNull(Await shiftSvc.GetOpenShiftAsync("POS-01"))
            Assert.Single(Await shiftSvc.GetShiftHistoryAsync("POS-01"))

            ' Duplicate open shift on same terminal rejected
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() shiftSvc.OpenShiftAsync(New OpenShiftRequest() With {.TerminalId = "POS-01", .OpeningFloat = 500D}))

            ' X-Reading ExpectedCash = 1000 + 2500 + 300 - 200 - 50 = 3550
            shiftStore.TotalsOverride = New ShiftCashActivityTotals() With {
                .CashSalesCount = 2, .CashSalesTotal = 2500D,
                .CashCreditPaymentsTotal = 300D,
                .CashSalesReturnsTotal = 200D,
                .CashIntentRefundsTotal = 50D
            }
            Dim xRead = Await shiftSvc.GetXReadingAsync(shift.Id)
            Assert.Equal(3550D, xRead.ExpectedCash)

            ' Blocking payment intents reject close
            shiftStore.HasBlockingIntents = True
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() shiftSvc.CloseShiftAsync(New CloseShiftRequest() With {.ShiftId = shift.Id, .ExpectedRowVersion = shift.RowVersion, .ClosingFloat = 3550D}))
            shiftStore.HasBlockingIntents = False

            ' Closed period rejects close
            h.Cat.PeriodOpen = False
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() shiftSvc.CloseShiftAsync(New CloseShiftRequest() With {.ShiftId = shift.Id, .ExpectedRowVersion = shift.RowVersion, .ClosingFloat = 3550D}))
            h.Cat.PeriodOpen = True

            ' Close with ₱25.00 shortage -> Dr 6080 / Cr 1010 = 25.00
            Dim closeSummary = Await shiftSvc.CloseShiftAsync(New CloseShiftRequest() With {
                .ShiftId = shift.Id, .ExpectedRowVersion = shift.RowVersion, .ClosingFloat = 3525D, .Notes = "Short 25"
            })
            Assert.Equal(CashierShiftStatus.Closed, closeSummary.Shift.Status)
            Assert.Equal(-25.00D, closeSummary.Shift.CashVariance)
            Assert.True(closeSummary.VarianceJournalEntryId.HasValue)
            Dim je = Assert.Single(h.Cat.JournalEntries)
            Assert.Equal($"SHIFT-{shift.Id}", je.SourceReference)
            Assert.Contains(je.Lines, Function(l) l.AccountCode = GlAccountCodes.CashShortOver AndAlso l.Debit = 25.00D)
            Assert.Contains(je.Lines, Function(l) l.AccountCode = GlAccountCodes.CashOnHand AndAlso l.Credit = 25.00D)

            ' Overage on second shift -> Dr 1010 / Cr 6080
            Dim shift2 = Await shiftSvc.OpenShiftAsync(New OpenShiftRequest() With {.TerminalId = "POS-01", .OpeningFloat = 500D})
            shiftStore.TotalsOverride = New ShiftCashActivityTotals()
            Dim overSummary = Await shiftSvc.CloseShiftAsync(New CloseShiftRequest() With {
                .ShiftId = shift2.Id, .ExpectedRowVersion = shift2.RowVersion, .ClosingFloat = 510D
            })
            Assert.Equal(10.00D, overSummary.Shift.CashVariance)
            Assert.Contains(h.Cat.JournalEntries(1).Lines, Function(l) l.AccountCode = GlAccountCodes.CashOnHand AndAlso l.Debit = 10.00D)
            Assert.Contains(h.Cat.JournalEntries(1).Lines, Function(l) l.AccountCode = GlAccountCodes.CashShortOver AndAlso l.Credit = 10.00D)
        End Function

        <Fact>
        Public Async Function PosGlAndShiftGuards_CoverSalesReturnsVoidsUtangAndArAging() As Task
            Dim h = BuildHarness()
            Dim shiftStore As New FakeShiftStore()
            Dim shiftSvc As New CashierShiftService(h.Runner, shiftStore, h.Cat)
            Dim chk As New CheckoutService(h.Runner, h.Cat, h.Cred, h.Rec, shiftStore)
            Dim credSvc As New CreditManagementService(h.Runner, h.Cred, h.Cat, shiftStore)
            Dim retSvc As New SalesReturnService(h.Runner, h.Cat, h.Cred, shiftStore)
            Dim voidSvc As New VoidTransactionService(h.Runner, h.Cat, h.Cred, shiftStore)

            SignInAs(UserRole.Manager, "manager", PermissionCodes.AllCodes)
            Dim shift1 = Await shiftSvc.OpenShiftAsync(New OpenShiftRequest() With {.TerminalId = "POS-01", .OpeningFloat = 1000D})
            Dim shift2 = Await shiftSvc.OpenShiftAsync(New OpenShiftRequest() With {.TerminalId = "POS-02", .OpeningFloat = 1000D})

            ' Sale on shift1 -> balanced GL + ShiftId persisted
            Dim sale1 = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .ShiftId = shift1.Id, .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            Assert.Equal(shift1.Id, sale1.Transaction.ShiftId)
            Assert.Contains(h.Cat.JournalEntries(0).Lines, Function(l) l.AccountCode = GlAccountCodes.CashOnHand AndAlso l.Debit = 1344D)
            Assert.Contains(h.Cat.JournalEntries(0).Lines, Function(l) l.AccountCode = GlAccountCodes.CostOfGoodsSold AndAlso l.Debit = 1000D)

            ' Cross-shift void blocked
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() voidSvc.VoidTransactionAsync(sale1.Transaction.Id, sale1.Transaction.RowVersion, "Wrong shift", shift2.Id))

            ' 100%-discount Cash sale -> GrandTotal = 0 -> only COGS GL posted
            Dim zeroSale = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .ShiftId = shift1.Id, .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 0D,
                .CartDiscountAmount = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 0D, .ExpectedGrandTotal = 0D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            Assert.Equal(2, h.Cat.JournalEntries(1).Lines.Count)

            ' Same-shift void succeeds and posts reversal GL
            Await voidSvc.VoidTransactionAsync(zeroSale.Transaction.Id, zeroSale.Transaction.RowVersion, "Same shift void", shift1.Id)
            Assert.Equal($"VOID-{zeroSale.Transaction.TransactionNumber}", h.Cat.JournalEntries(2).SourceReference)

            ' Closed-shift void blocked, while prior-shift SalesReturn succeeds
            Await shiftSvc.CloseShiftAsync(New CloseShiftRequest() With {.ShiftId = shift1.Id, .ExpectedRowVersion = shift1.RowVersion, .ClosingFloat = 1000D})
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() voidSvc.VoidTransactionAsync(sale1.Transaction.Id, sale1.Transaction.RowVersion, "Closed shift void"))

            Dim retId = Await retSvc.ProcessReturnAsync(New ReturnRequest() With {
                .OriginalTransactionId = sale1.Transaction.Id, .ShiftId = shift2.Id, .ProductId = 1,
                .QuantityReturned = 1, .RefundPaymentMethod = PaymentMethod.Cash, .Reason = "Damaged", .IsRestocked = True
            })
            Assert.True(retId > 0)
            Assert.Contains(h.Cat.JournalEntries, Function(j) j.SourceReference = $"RET-{retId}")

            ' Utang collection closed-period rejection + open-period GL + AR aging buckets
            h.Cred.Accounts(1).CurrentBalance = 500D
            h.Cat.PeriodOpen = False
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() credSvc.RecordPaymentAsync(New RecordCreditPaymentRequest() With {
                .CreditAccountId = 1, .ExpectedRowVersion = h.Cred.Accounts(1).RowVersion, .Amount = 200D, .PaymentMethod = PaymentMethod.BankTransfer
            }))
            h.Cat.PeriodOpen = True
            Await credSvc.RecordPaymentAsync(New RecordCreditPaymentRequest() With {
                .CreditAccountId = 1, .ShiftId = shift2.Id, .ExpectedRowVersion = h.Cred.Accounts(1).RowVersion, .Amount = 200D, .PaymentMethod = PaymentMethod.BankTransfer
            })
            Assert.Contains(h.Cat.JournalEntries.Last().Lines, Function(l) l.AccountCode = GlAccountCodes.CashInBank AndAlso l.Debit = 200D)

            Dim asOf As New Date(2026, 12, 10)
            Dim asOfUtc As DateTime = PosDateNormalization.GetManilaDayRangeUtc(asOf).StartUtc.AddHours(1)
            h.Cred.ArAgingCandidates.AddRange({
                New ArAgingRowDto() With {.CreditAccountId = 1, .CurrentBalance = 100D, .AnchorTransactionDateUtc = asOfUtc.AddDays(-5)},
                New ArAgingRowDto() With {.CreditAccountId = 2, .CurrentBalance = 200D, .AnchorTransactionDateUtc = asOfUtc.AddDays(-40)},
                New ArAgingRowDto() With {.CreditAccountId = 3, .CurrentBalance = 300D, .AnchorTransactionDateUtc = asOfUtc.AddDays(-75)},
                New ArAgingRowDto() With {.CreditAccountId = 4, .CurrentBalance = 400D, .AnchorTransactionDateUtc = asOfUtc.AddDays(-110)}
            })
            Dim aging = Await credSvc.GetArAgingSummaryAsync(asOf)
            Assert.Equal(1000D, aging.TotalOutstanding)
            Assert.Equal(100D, aging.Bucket0To30)
            Assert.Equal(200D, aging.Bucket31To60)
            Assert.Equal(300D, aging.Bucket61To90)
            Assert.Equal(400D, aging.Bucket90Plus)
        End Function

        <Fact>
        Public Async Function SalesReturnService_CoversShiftValidationRefundMethodsAndHeadroomCap() As Task
            Dim h = BuildHarness()
            Dim shiftStore As New FakeShiftStore()
            Dim shiftSvc As New CashierShiftService(h.Runner, shiftStore, h.Cat)
            Dim chk As New CheckoutService(h.Runner, h.Cat, h.Cred, h.Rec, shiftStore)
            Dim retNoShiftStore As New SalesReturnService(h.Runner, h.Cat, h.Cred, Nothing)
            Dim retSvc As New SalesReturnService(h.Runner, h.Cat, h.Cred, shiftStore)

            SignInAs(UserRole.Manager, "manager", PermissionCodes.AllCodes)
            Dim shift1 = Await shiftSvc.OpenShiftAsync(New OpenShiftRequest() With {.TerminalId = "POS-01", .OpeningFloat = 500D})

            ' Credit sale return: rejects non-Credit RefundPaymentMethod, succeeds with Credit
            Dim creditSale = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .ShiftId = shift1.Id, .PaymentMethod = PaymentMethod.Credit,
                .CreditAccountId = 1, .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() retSvc.ProcessReturnAsync(New ReturnRequest() With {
                .OriginalTransactionId = creditSale.Transaction.Id, .ProductId = 1, .QuantityReturned = 1,
                .RefundPaymentMethod = PaymentMethod.Cash, .Reason = "Bad method"
            }))
            Dim credRetId = Await retSvc.ProcessReturnAsync(New ReturnRequest() With {
                .OriginalTransactionId = creditSale.Transaction.Id, .ShiftId = shift1.Id, .ProductId = 1,
                .QuantityReturned = 1, .RefundPaymentMethod = PaymentMethod.Credit, .Reason = "Credit return", .IsRestocked = True
            })
            Assert.True(credRetId > 0)

            ' BankTransfer & Gateway-origin sale returns + ShiftId guard branches
            h.Cat.Batches(10).InitialGlCost = 10000D
            h.Cat.Batches(10).RemainingGlCost = 10000D
            Dim bankSale = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .ShiftId = shift1.Id, .PaymentMethod = PaymentMethod.BankTransfer,
                .AmountTendered = 1344D, .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            bankSale.Transaction.PaymentIntentId = 77

            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() retNoShiftStore.ProcessReturnAsync(New ReturnRequest() With {
                .OriginalTransactionId = bankSale.Transaction.Id, .ShiftId = shift1.Id, .ProductId = 1, .QuantityReturned = 1, .Reason = "No shift store"
            }))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() retSvc.ProcessReturnAsync(New ReturnRequest() With {
                .OriginalTransactionId = bankSale.Transaction.Id, .ShiftId = 999, .ProductId = 1, .QuantityReturned = 1, .Reason = "Missing shift"
            }))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() retSvc.ProcessReturnAsync(New ReturnRequest() With {
                .OriginalTransactionId = bankSale.Transaction.Id, .ProductId = 1, .QuantityReturned = 1,
                .RefundPaymentMethod = PaymentMethod.Credit, .Reason = "Cannot refund cash sale as credit"
            }))

            Dim gwRetId = Await retSvc.ProcessReturnAsync(New ReturnRequest() With {
                .OriginalTransactionId = bankSale.Transaction.Id, .ShiftId = shift1.Id, .ProductId = 1,
                .QuantityReturned = 1, .Reason = "Gateway return", .IsRestocked = True
            })
            Assert.True(gwRetId > 0)
            Assert.Contains(h.Cat.JournalEntries.Last().Lines, Function(l) l.AccountCode = GlAccountCodes.EWalletClearing AndAlso l.Credit = 1344D)

            ' Direct BankTransfer (non-gateway) return -> Cr 1020 CashInBank
            Dim directBankSale = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .ShiftId = shift1.Id, .PaymentMethod = PaymentMethod.BankTransfer,
                .AmountTendered = 1344D, .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            Dim bankRetId = Await retSvc.ProcessReturnAsync(New ReturnRequest() With {
                .OriginalTransactionId = directBankSale.Transaction.Id, .ShiftId = shift1.Id, .ProductId = 1,
                .QuantityReturned = 1, .RefundPaymentMethod = PaymentMethod.BankTransfer, .Reason = "Direct bank return", .IsRestocked = False
            })
            Assert.True(bankRetId > 0)
            Assert.Contains(h.Cat.JournalEntries.Last().Lines, Function(l) l.AccountCode = GlAccountCodes.CashInBank AndAlso l.Credit = 1344D)
        End Function

        <Fact>
        Public Async Function VoidTransactionService_CoversAllTenderGlReversalsAndShiftGuards() As Task
            Dim h = BuildHarness()
            Dim shiftStore As New FakeShiftStore()
            Dim shiftSvc As New CashierShiftService(h.Runner, shiftStore, h.Cat)
            Dim chk As New CheckoutService(h.Runner, h.Cat, h.Cred, h.Rec, shiftStore)
            Dim voidSvc As New VoidTransactionService(h.Runner, h.Cat, h.Cred, shiftStore)

            SignInAs(UserRole.Manager, "manager", PermissionCodes.AllCodes)
            Dim shift1 = Await shiftSvc.OpenShiftAsync(New OpenShiftRequest() With {.TerminalId = "POS-01", .OpeningFloat = 500D})
            Dim shift2 = Await shiftSvc.OpenShiftAsync(New OpenShiftRequest() With {.TerminalId = "POS-02", .OpeningFloat = 500D})

            ' 1. Cash sale void -> Cr 1010 CashOnHand
            Dim cashSale = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .ShiftId = shift1.Id, .PaymentMethod = PaymentMethod.Cash, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            Await voidSvc.VoidTransactionAsync(cashSale.Transaction.Id, cashSale.Transaction.RowVersion, "Cash void", shift1.Id)
            Assert.Contains(h.Cat.JournalEntries.Last().Lines, Function(l) l.AccountCode = GlAccountCodes.CashOnHand AndAlso l.Credit = 1344D)

            ' 2. GCash sale void -> Cr 1030 EWalletClearing
            Dim gcashSale = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .ShiftId = shift1.Id, .PaymentMethod = PaymentMethod.GCash, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            Await voidSvc.VoidTransactionAsync(gcashSale.Transaction.Id, gcashSale.Transaction.RowVersion, "GCash void", shift1.Id)
            Assert.Contains(h.Cat.JournalEntries.Last().Lines, Function(l) l.AccountCode = GlAccountCodes.EWalletClearing AndAlso l.Credit = 1344D)

            ' 3. Direct BankTransfer sale void -> Cr 1020 CashInBank
            Dim bankSale = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .ShiftId = shift1.Id, .PaymentMethod = PaymentMethod.BankTransfer, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            Await voidSvc.VoidTransactionAsync(bankSale.Transaction.Id, bankSale.Transaction.RowVersion, "Bank void", shift1.Id)
            Assert.Contains(h.Cat.JournalEntries.Last().Lines, Function(l) l.AccountCode = GlAccountCodes.CashInBank AndAlso l.Credit = 1344D)

            ' 4. PaymentIntent-backed sale void -> Cr 1030 EWalletClearing + Credit sale void -> Cr 1120 AR
            Dim intentSale = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .ShiftId = shift1.Id, .PaymentMethod = PaymentMethod.BankTransfer, .AmountTendered = 1344D,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            intentSale.Transaction.PaymentIntentId = 88
            Await voidSvc.VoidTransactionAsync(intentSale.Transaction.Id, intentSale.Transaction.RowVersion, "Intent void", shift1.Id)
            Assert.Contains(h.Cat.JournalEntries.Last().Lines, Function(l) l.AccountCode = GlAccountCodes.EWalletClearing AndAlso l.Credit = 1344D)

            Dim creditSale = Await chk.CompleteCheckoutAsync(New CheckoutRequest() With {
                .TerminalId = "POS-01", .ShiftId = shift1.Id, .PaymentMethod = PaymentMethod.Credit, .CreditAccountId = 1,
                .ExpectedIsVatRegistered = True, .ExpectedVatAmount = 144D, .ExpectedGrandTotal = 1344D,
                .Items = {New CheckoutItemRequest() With {.ProductId = 1, .Quantity = 1, .ExpectedUnitPrice = 1344D}}
            })
            Await voidSvc.VoidTransactionAsync(creditSale.Transaction.Id, creditSale.Transaction.RowVersion, "Credit void", shift1.Id)
            Assert.Contains(h.Cat.JournalEntries.Last().Lines, Function(l) l.AccountCode = GlAccountCodes.AccountsReceivable AndAlso l.Credit = 1344D)

            ' 5. Closed currentShiftId rejected
            Await shiftSvc.CloseShiftAsync(New CloseShiftRequest() With {.ShiftId = shift2.Id, .ExpectedRowVersion = shift2.RowVersion, .ClosingFloat = 500D})
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() voidSvc.VoidTransactionAsync(creditSale.Transaction.Id, creditSale.Transaction.RowVersion, "Closed current shift", shift2.Id))
        End Function
    End Class
End Namespace
