#If DEBUG Then
Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Calculators
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Printing
Imports VISTA.PointOfSale.Repositories
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Namespace Preview
    Friend Module PreviewHarness
        Public Function TryGetBatchManifestPath(args As String()) As String
            If args Is Nothing OrElse args.Length = 0 Then Return String.Empty
            For Each arg As String In args
                If arg.StartsWith("--preview-batch=", StringComparison.OrdinalIgnoreCase) Then
                    Return arg.Substring("--preview-batch=".Length).Trim(""""c)
                End If
            Next
            Return String.Empty
        End Function

        Public Function RunBatch(manifestPath As String) As Integer
            Return VistaLayoutAuditor.RunBatch(manifestPath, AddressOf CreatePreviewForm, AddressOf AwaitPreviewInitialLoad)
        End Function

        Private Function CreateSampleTransactionAndReceipt() As (Transaction As SalesTransaction, Receipt As OfficialReceipt, Returns As IReadOnlyList(Of SalesReturn))
            Dim nowUtc As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow().AddHours(-2))
            Dim lines As IReadOnlyList(Of SalesTransactionLine) = New SalesTransactionLine() {
                New SalesTransactionLine() With {
                    .Id = 1,
                    .TransactionId = 1,
                    .ProductId = 1,
                    .ProductName = "Complete Fertilizer 14-14-14",
                    .Quantity = 1,
                    .UnitPrice = 1344D,
                    .DiscountAmount = 67.2D,
                    .LineTotal = 1276.8D,
                    .Treatment = VatTreatment.Vatable,
                    .VatableAmount = 1140D,
                    .OutputVat = 136.8D
                },
                New SalesTransactionLine() With {
                    .Id = 2,
                    .TransactionId = 1,
                    .ProductId = 11,
                    .ProductName = "Hybrid Rice RC222",
                    .Quantity = 1,
                    .UnitPrice = 656D,
                    .DiscountAmount = 32.8D,
                    .LineTotal = 623.2D,
                    .Treatment = VatTreatment.Exempt,
                    .VatExemptAmount = 623.2D
                }
            }
            Dim tx As New SalesTransaction() With {
                .Id = 1,
                .TransactionNumber = "TX-POS-01-2026-0001",
                .TerminalId = "POS-01",
                .TransactionDate = nowUtc,
                .CustomerName = "Walk-in",
                .PaymentMethod = PaymentMethod.Cash,
                .SubTotal = 2000D,
                .DiscountAmount = 100D,
                .VatAmount = 136.8D,
                .TotalAmount = 1900D,
                .AmountTendered = 2000D,
                .ChangeAmount = 100D,
                .VatableSales = 1140D,
                .VatExemptSales = 623.2D,
                .VatRateSnapshot = 0.12D,
                .IsVatRegisteredSnapshot = True,
                .IsVoided = False,
                .RowVersion = 1UL,
                .CreatedBy = "cashier",
                .Lines = lines
            }
            Dim receipt As New OfficialReceipt() With {
                .Id = 1,
                .TransactionId = 1,
                .ReceiptNumber = "OR-2026-0001",
                .BusinessName = "Villon Farm Supply",
                .BusinessAddress = "National Highway, Bukidnon",
                .BusinessTIN = "123-456-789-000",
                .IssueDate = nowUtc,
                .TotalAmount = 1900D,
                .VatAmount = 136.8D,
                .IsVatRegistered = True,
                .CreatedBy = "cashier"
            }
            Dim returns As IReadOnlyList(Of SalesReturn) = Array.Empty(Of SalesReturn)()
            Return (tx, receipt, returns)
        End Function

        Private Function CreateSampleCreditAccount() As CreditAccount
            Return New CreditAccount() With {
                .Id = 2,
                .CustomerName = "Maria Santos",
                .Phone = "09189876543",
                .Address = "Brgy. San Jose, Bukidnon",
                .CurrentBalance = 850D,
                .TotalCreditExtended = 2000D,
                .TotalPaymentsReceived = 1150D,
                .IsBlocked = True,
                .LastTransactionDate = ManilaBusinessClock.UtcNow().AddDays(-5),
                .Notes = "Regular palay farmer account",
                .RowVersion = 1UL
            }
        End Function

        Private NotInheritable Class PreviewPosTx
            Implements IPosTransaction, IDisposable

            Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
                Return ValueTask.CompletedTask
            End Function

            Public Sub Dispose() Implements IDisposable.Dispose
            End Sub
        End Class

        Private NotInheritable Class PreviewPosTransactionRunner
            Implements IPosTransactionRunner

            Public Async Function RunInTransactionAsync(Of T)(
                work As Func(Of IPosTransaction, CancellationToken, Task(Of T)),
                Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IPosTransactionRunner.RunInTransactionAsync

                Using tx As New PreviewPosTx()
                    Return Await work(tx, ct).ConfigureAwait(False)
                End Using
            End Function

            Public Async Function RunInTransactionAsync(
                work As Func(Of IPosTransaction, CancellationToken, Task),
                Optional ct As CancellationToken = Nothing) As Task Implements IPosTransactionRunner.RunInTransactionAsync

                Using tx As New PreviewPosTx()
                    Await work(tx, ct).ConfigureAwait(False)
                End Using
            End Function
        End Class

        Private NotInheritable Class PreviewCatalogAndSalesStore
            Implements IPosCatalogAndSalesStore

            Public Function SearchCatalogAsync(searchTerm As String, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PosProductCatalogItem)) Implements IPosCatalogAndSalesStore.SearchCatalogAsync
                Dim list As IReadOnlyList(Of PosProductCatalogItem) = New PosProductCatalogItem() {
                    New PosProductCatalogItem() With {.ProductId = 1, .Sku = "FERT-001", .ProductName = "Complete Fertilizer 14-14-14", .DefaultVatTreatment = VatTreatment.Vatable, .RetailPrice = 1344D, .AvailableStock = 40, .IsActive = True},
                    New PosProductCatalogItem() With {.ProductId = 11, .Sku = "SEED-001", .ProductName = "Hybrid Rice RC222", .DefaultVatTreatment = VatTreatment.Exempt, .RetailPrice = 656D, .AvailableStock = 25, .IsActive = True},
                    New PosProductCatalogItem() With {.ProductId = 6, .Sku = "PEST-001", .ProductName = "Malathion 57 EC", .DefaultVatTreatment = VatTreatment.Vatable, .RetailPrice = 480D, .AvailableStock = 5, .IsLowStock = True, .IsActive = True}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetCatalogItemsByIdsAsync(productIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem)) Implements IPosCatalogAndSalesStore.GetCatalogItemsByIdsAsync
                Dim dict As New Dictionary(Of Integer, PosProductCatalogItem)() From {
                    {1, New PosProductCatalogItem() With {.ProductId = 1, .Sku = "FERT-001", .ProductName = "Complete Fertilizer 14-14-14", .DefaultVatTreatment = VatTreatment.Vatable, .RetailPrice = 1344D, .AvailableStock = 40, .IsActive = True}},
                    {11, New PosProductCatalogItem() With {.ProductId = 11, .Sku = "SEED-001", .ProductName = "Hybrid Rice RC222", .DefaultVatTreatment = VatTreatment.Exempt, .RetailPrice = 656D, .AvailableStock = 25, .IsActive = True}},
                    {6, New PosProductCatalogItem() With {.ProductId = 6, .Sku = "PEST-001", .ProductName = "Malathion 57 EC", .DefaultVatTreatment = VatTreatment.Vatable, .RetailPrice = 480D, .AvailableStock = 18, .IsActive = True}}
                }
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem))(dict)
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
                Dim dict As IReadOnlyDictionary(Of Integer, PosProductCatalogItem) = New Dictionary(Of Integer, PosProductCatalogItem)()
                Return Task.FromResult(dict)
            End Function

            Public Function GetAvailableBatchesLockedAsync(tx As IPosTransaction, productId As Integer, manilaTodayStartUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockBatchSnapshot)) Implements IPosCatalogAndSalesStore.GetAvailableBatchesLockedAsync
                Dim list As IReadOnlyList(Of StockBatchSnapshot) = Array.Empty(Of StockBatchSnapshot)()
                Return Task.FromResult(list)
            End Function

            Public Function DeductStockBatchAsync(tx As IPosTransaction, batchId As Integer, quantityToDeduct As Integer, glCostToDeduct As Decimal, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.DeductStockBatchAsync
                Return Task.FromResult(1)
            End Function

            Public Function RestoreStockBatchAsync(tx As IPosTransaction, batchId As Integer, quantityToRestore As Integer, glCostToRestore As Decimal, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.RestoreStockBatchAsync
                Return Task.FromResult(1)
            End Function

            Public Function GetBatchesByIdsLockedAsync(tx As IPosTransaction, orderedBatchIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, StockBatchSnapshot)) Implements IPosCatalogAndSalesStore.GetBatchesByIdsLockedAsync
                Dim dict As IReadOnlyDictionary(Of Integer, StockBatchSnapshot) = New Dictionary(Of Integer, StockBatchSnapshot)()
                Return Task.FromResult(dict)
            End Function

            Public Function AllocateTransactionNumberAsync(tx As IPosTransaction, terminalId As String, fiscalYear As Integer, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of String) Implements IPosCatalogAndSalesStore.AllocateTransactionNumberAsync
                Return Task.FromResult($"TX-{terminalId}-{fiscalYear}-0001")
            End Function

            Public Function InsertSalesTransactionAsync(tx As IPosTransaction, record As SalesTransaction, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.InsertSalesTransactionAsync
                Return Task.FromResult(1)
            End Function

            Public Function InsertSalesTransactionLinesAsync(tx As IPosTransaction, lines As IReadOnlyList(Of SalesTransactionLine), Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertSalesTransactionLinesAsync
                Return Task.CompletedTask
            End Function

            Public Function InsertStockMovementsAsync(tx As IPosTransaction, movements As IReadOnlyList(Of PosStockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertStockMovementsAsync
                Return Task.CompletedTask
            End Function

            Public Function InsertSaleCogsAsync(tx As IPosTransaction, allocations As IReadOnlyList(Of SaleCogsRecord), Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertSaleCogsAsync
                Return Task.CompletedTask
            End Function

            Public Function InsertRevenueRecordsAsync(tx As IPosTransaction, rows As IReadOnlyList(Of RevenueRecordInsertDto), Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertRevenueRecordsAsync
                Return Task.CompletedTask
            End Function

            Public Function GetTransactionsPageAsync(request As TransactionPageRequest, Optional ct As CancellationToken = Nothing) As Task(Of TransactionPageResult) Implements IPosCatalogAndSalesStore.GetTransactionsPageAsync
                Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
                Dim items As IReadOnlyList(Of TransactionSummaryRow) = New TransactionSummaryRow() {
                    New TransactionSummaryRow() With {.Id = 1, .TransactionNumber = "TX-POS-01-2026-0001", .ReceiptId = 1, .ReceiptNumber = "OR-2026-0001", .TransactionDate = nowUtc.AddHours(-2), .CustomerName = "Walk-in", .PaymentMethod = PaymentMethod.Cash, .TotalAmount = 1900D, .IsVoided = False, .HasReturns = False},
                    New TransactionSummaryRow() With {.Id = 2, .TransactionNumber = "TX-POS-01-2026-0002", .ReceiptId = 2, .ReceiptNumber = "OR-2026-0002", .TransactionDate = nowUtc.AddHours(-1), .CustomerName = "Maria Santos", .PaymentMethod = PaymentMethod.Credit, .TotalAmount = 1500D, .IsVoided = False, .HasReturns = True}
                }
                Return Task.FromResult(New TransactionPageResult() With {.Items = items, .HasMore = False})
            End Function

            Public Function GetTransactionDetailAsync(transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of (Transaction As SalesTransaction, Receipt As OfficialReceipt, Returns As IReadOnlyList(Of SalesReturn))) Implements IPosCatalogAndSalesStore.GetTransactionDetailAsync
                Return Task.FromResult(CreateSampleTransactionAndReceipt())
            End Function

            Public Function GetTransactionByIdAsync(id As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of SalesTransaction) Implements IPosCatalogAndSalesStore.GetTransactionByIdAsync
                Return Task.FromResult(CreateSampleTransactionAndReceipt().Transaction)
            End Function

            Public Function GetTransactionLinesLockedAsync(tx As IPosTransaction, transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SalesTransactionLine)) Implements IPosCatalogAndSalesStore.GetTransactionLinesLockedAsync
                Return Task.FromResult(CreateSampleTransactionAndReceipt().Transaction.Lines)
            End Function

            Public Function GetPriorReturnAndReversalTotalsAsync(tx As IPosTransaction, transactionId As Integer, productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of PriorReturnAndReversalTotals) Implements IPosCatalogAndSalesStore.GetPriorReturnAndReversalTotalsAsync
                Return Task.FromResult(New PriorReturnAndReversalTotals())
            End Function

            Public Function HasAnyReturnsForTransactionAsync(tx As IPosTransaction, transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosCatalogAndSalesStore.HasAnyReturnsForTransactionAsync
                Return Task.FromResult(False)
            End Function

            Public Function GetSaleCogsForTransactionAsync(tx As IPosTransaction, transactionId As Integer, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SaleCogsRecord)) Implements IPosCatalogAndSalesStore.GetSaleCogsForTransactionAsync
                Dim list As IReadOnlyList(Of SaleCogsRecord) = Array.Empty(Of SaleCogsRecord)()
                Return Task.FromResult(list)
            End Function

            Public Function InsertSalesReturnAsync(tx As IPosTransaction, record As SalesReturn, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.InsertSalesReturnAsync
                Return Task.FromResult(1)
            End Function

            Public Function MarkTransactionVoidedAsync(tx As IPosTransaction, transactionId As Integer, expectedRowVersion As ULong, voidReason As String, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.MarkTransactionVoidedAsync
                Return Task.FromResult(1)
            End Function

            Public Function InsertJournalEntryAsync(tx As IPosTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.InsertJournalEntryAsync
                Return Task.FromResult(1)
            End Function

            Public Function IsActiveAuthorizerAsync(tx As IPosTransaction, username As String, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosCatalogAndSalesStore.IsActiveAuthorizerAsync
                Return Task.FromResult(True)
            End Function

            Public Function GetPeriodSalesAndReturnsAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (PaymentBuckets As IReadOnlyList(Of PaymentBreakdownDto), ReturnCount As Integer, ReturnValue As Decimal, TopProducts As IReadOnlyList(Of TopProductSalesDto))) Implements IPosCatalogAndSalesStore.GetPeriodSalesAndReturnsAsync
                Dim buckets As IReadOnlyList(Of PaymentBreakdownDto) = New PaymentBreakdownDto() {
                    New PaymentBreakdownDto() With {.PaymentMethod = PaymentMethod.Cash, .TransactionCount = 8, .TotalAmount = 14200D},
                    New PaymentBreakdownDto() With {.PaymentMethod = PaymentMethod.GCash, .TransactionCount = 3, .TotalAmount = 4800D},
                    New PaymentBreakdownDto() With {.PaymentMethod = PaymentMethod.Credit, .TransactionCount = 2, .TotalAmount = 3200D}
                }
                Dim topProds As IReadOnlyList(Of TopProductSalesDto) = New TopProductSalesDto() {
                    New TopProductSalesDto() With {.ProductId = 1, .ProductName = "Complete Fertilizer 14-14-14", .QuantitySold = 10, .TotalRevenue = 13440D},
                    New TopProductSalesDto() With {.ProductId = 11, .ProductName = "Hybrid Rice RC222", .QuantitySold = 6, .TotalRevenue = 3936D},
                    New TopProductSalesDto() With {.ProductId = 6, .ProductName = "Malathion 57 EC", .QuantitySold = 5, .TotalRevenue = 2400D}
                }
                Return Task.FromResult((buckets, 1, 656D, topProds))
            End Function

            Public Function GetPeriodReferencesAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of DailySummaryReferenceRowDto)) Implements IPosCatalogAndSalesStore.GetPeriodReferencesAsync
                Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
                Dim list As IReadOnlyList(Of DailySummaryReferenceRowDto) = New DailySummaryReferenceRowDto() {
                    New DailySummaryReferenceRowDto() With {.TransactionNumber = "TX-POS-01-2026-0012", .ReceiptNumber = "OR-2026-0012", .PaymentMethod = PaymentMethod.GCash, .GatewayReferenceNumber = "xnd_ref_2026_0012", .TotalAmount = 2500D, .OccurredAtUtc = nowUtc.AddMinutes(-15)},
                    New DailySummaryReferenceRowDto() With {.TransactionNumber = "TX-POS-01-2026-0011", .ReceiptNumber = "OR-2026-0011", .PaymentMethod = PaymentMethod.Cash, .GatewayReferenceNumber = String.Empty, .TotalAmount = 1344D, .OccurredAtUtc = nowUtc.AddMinutes(-40)}
                }
                Return Task.FromResult(list)
            End Function

            Public Function InsertActivityLogAsync(tx As IPosTransaction, entry As VISTA.Shared.Security.ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertActivityLogAsync
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class PreviewCreditStore
            Implements IPosCreditStore

            Public Function GetAccountsAsync(Optional searchTerm As String = Nothing, Optional includeDeleted As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditAccount)) Implements IPosCreditStore.GetAccountsAsync
                Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
                Dim list As IReadOnlyList(Of CreditAccount) = New CreditAccount() {
                    New CreditAccount() With {.Id = 1, .CustomerName = "Juan Dela Cruz", .Phone = "09171234567", .CurrentBalance = 1500D, .TotalCreditExtended = 4500D, .TotalPaymentsReceived = 3000D, .IsBlocked = True, .LastTransactionDate = nowUtc.AddDays(-40), .RowVersion = 1UL},
                    New CreditAccount() With {.Id = 2, .CustomerName = "Maria Santos", .Phone = "09182345678", .CurrentBalance = 850D, .TotalCreditExtended = 2000D, .TotalPaymentsReceived = 1150D, .IsBlocked = True, .LastTransactionDate = nowUtc.AddDays(-5), .RowVersion = 1UL},
                    New CreditAccount() With {.Id = 3, .CustomerName = "Pedro Reyes", .Phone = "09193456789", .CurrentBalance = 0D, .TotalCreditExtended = 1200D, .TotalPaymentsReceived = 1200D, .IsBlocked = False, .LastTransactionDate = nowUtc.AddDays(-2), .RowVersion = 1UL}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetAccountByIdAsync(id As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of CreditAccount) Implements IPosCreditStore.GetAccountByIdAsync
                Return Task.FromResult(CreateSampleCreditAccount())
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
                Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
                Dim list As IReadOnlyList(Of CreditPayment) = New CreditPayment() {
                    New CreditPayment() With {.Id = 1, .CreditAccountId = creditAccountId, .PaymentAmount = 650D, .PaymentDate = nowUtc.AddDays(-12), .PaymentMethod = PaymentMethod.Cash, .ReceivedBy = "cashier", .Notes = "Partial harvest settlement"},
                    New CreditPayment() With {.Id = 2, .CreditAccountId = creditAccountId, .PaymentAmount = 500D, .PaymentDate = nowUtc.AddDays(-5), .PaymentMethod = PaymentMethod.GCash, .ReceivedBy = "cashier", .Notes = "GCash Ref 9021"}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetCreditTransactionsAsync(creditAccountId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditTransactionHistoryItem)) Implements IPosCreditStore.GetCreditTransactionsAsync
                Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
                Dim list As IReadOnlyList(Of CreditTransactionHistoryItem) = New CreditTransactionHistoryItem() {
                    New CreditTransactionHistoryItem() With {.TransactionId = 2, .TransactionNumber = "TX-POS-01-2026-0002", .TransactionDate = nowUtc.AddDays(-18), .TotalAmount = 2000D, .IsVoided = False, .ReceiptNumber = "OR-2026-0002"}
                }
                Return Task.FromResult(list)
            End Function

            Public Function GetCreditReturnsByAccountAsync(creditAccountId As Integer, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditReturnHistoryItem)) Implements IPosCreditStore.GetCreditReturnsByAccountAsync
                Dim list As IReadOnlyList(Of CreditReturnHistoryItem) = Array.Empty(Of CreditReturnHistoryItem)()
                Return Task.FromResult(list)
            End Function

            Public Function GetArAgingCandidatesAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ArAgingRowDto)) Implements IPosCreditStore.GetArAgingCandidatesAsync
                Dim nowUtc As DateTime = ManilaBusinessClock.UtcNow()
                Dim list As IReadOnlyList(Of ArAgingRowDto) = New ArAgingRowDto() {
                    New ArAgingRowDto() With {.CreditAccountId = 2, .CustomerName = "Maria Santos", .Phone = "09189876543", .IsBlocked = True, .CurrentBalance = 1500D, .AnchorTransactionDateUtc = nowUtc.AddDays(-35)}
                }
                Return Task.FromResult(list)
            End Function
        End Class

        Private NotInheritable Class PreviewShiftStore
            Implements IPosShiftStore, IPosPaymentIntentStore

            Public Function GetOpenShiftForTerminalAsync(terminalId As String, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of CashierShift) Implements IPosShiftStore.GetOpenShiftForTerminalAsync
                Return Task.FromResult(CType(Nothing, CashierShift))
            End Function
            Public Function GetShiftByIdAsync(shiftId As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of CashierShift) Implements IPosShiftStore.GetShiftByIdAsync
                Return Task.FromResult(CType(Nothing, CashierShift))
            End Function
            Public Function GetShiftHistoryAsync(Optional terminalId As String = Nothing, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CashierShift)) Implements IPosShiftStore.GetShiftHistoryAsync
                Dim list As IReadOnlyList(Of CashierShift) = Array.Empty(Of CashierShift)()
                Return Task.FromResult(list)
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
            Public Function InsertPaymentIntentAsync(tx As IPosTransaction, intent As PaymentIntent, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosPaymentIntentStore.InsertPaymentIntentAsync
                Return Task.FromResult(1)
            End Function
            Public Function GetPaymentIntentByIdAsync(id As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of PaymentIntent) Implements IPosPaymentIntentStore.GetPaymentIntentByIdAsync
                Return Task.FromResult(CType(Nothing, PaymentIntent))
            End Function
            Public Function GetActiveOrUnresolvedIntentsAsync(terminalId As String, Optional shiftId As Integer? = Nothing, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PaymentIntent)) Implements IPosPaymentIntentStore.GetActiveOrUnresolvedIntentsAsync
                Dim list As IReadOnlyList(Of PaymentIntent) = Array.Empty(Of PaymentIntent)()
                Return Task.FromResult(list)
            End Function
            Public Function GetBlockingIntentsForShiftLockedAsync(tx As IPosTransaction, shiftId As Integer, Optional lockMode As RowLockMode = RowLockMode.ForUpdate, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PaymentIntent)) Implements IPosPaymentIntentStore.GetBlockingIntentsForShiftLockedAsync
                Dim list As IReadOnlyList(Of PaymentIntent) = Array.Empty(Of PaymentIntent)()
                Return Task.FromResult(list)
            End Function
            Public Function UpdateGatewaySessionAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, sessionId As String, checkoutUrl As String, referenceNumber As String, expiresAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosPaymentIntentStore.UpdateGatewaySessionAsync
                Return Task.FromResult(1)
            End Function
            Public Function TransitionStatusAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, expectedStatus As PaymentIntentStatus, newStatus As PaymentIntentStatus, Optional gatewayReferenceNumber As String = Nothing, Optional refundPaymentMethod As PaymentMethod? = Nothing, Optional refundShiftId As Integer? = Nothing, Optional voidSalesTransactionId As Integer? = Nothing, Optional voidReason As String = Nothing, Optional authorizedBy As String = Nothing, Optional overrideReason As String = Nothing, Optional cancelledAtUtc As DateTime? = Nothing, Optional clearVoidMetadata As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosPaymentIntentStore.TransitionStatusAsync
                Return Task.FromResult(1)
            End Function
            Public Function GetTransactionByPaymentIntentIdAsync(tx As IPosTransaction, paymentIntentId As Integer, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of SalesTransaction) Implements IPosPaymentIntentStore.GetTransactionByPaymentIntentIdAsync
                Return Task.FromResult(CType(Nothing, SalesTransaction))
            End Function
        End Class

        Private NotInheritable Class PreviewReceiptAndVatStore
            Implements IPosReceiptAndVatStore

            Public Function GetVatConfigurationAsync(Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatConfiguration) Implements IPosReceiptAndVatStore.GetVatConfigurationAsync
                Return Task.FromResult(New VatConfiguration() With {.Id = 1, .IsVatRegistered = True, .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D, .EffectiveFrom = ManilaBusinessClock.UtcNow().AddDays(-10), .BusinessTIN = "123-456-789-000", .BusinessName = "Villon Farm Supply", .BusinessAddress = "National Highway, Bukidnon", .RowVersion = 1UL})
            End Function

            Public Function UpdateVatConfigurationAsync(tx As IPosTransaction, expectedRowVersion As ULong, request As UpdateVatSettingsRequest, effectiveFromUtc As DateTime, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.UpdateVatConfigurationAsync
                Return Task.FromResult(1)
            End Function

            Public Function LockReceiptSequenceHeadAsync(tx As IPosTransaction, Optional ct As CancellationToken = Nothing) As Task(Of ReceiptSequenceHead) Implements IPosReceiptAndVatStore.LockReceiptSequenceHeadAsync
                Return Task.FromResult(New ReceiptSequenceHead() With {.FiscalYear = 2026, .NextValue = 1, .LastIntegrityHash = New String("0"c, 64), .RowVersion = 1UL})
            End Function

            Public Function UpdateReceiptSequenceHeadAsync(tx As IPosTransaction, newFiscalYear As Integer, nextValueAfterIssue As Integer, newHash As String, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.UpdateReceiptSequenceHeadAsync
                Return Task.FromResult(1)
            End Function

            Public Function InsertOfficialReceiptAsync(tx As IPosTransaction, receipt As OfficialReceipt, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.InsertOfficialReceiptAsync
                Return Task.FromResult(1)
            End Function

            Public Function InsertReceiptIntegrityAsync(tx As IPosTransaction, integrity As ReceiptIntegrity, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosReceiptAndVatStore.InsertReceiptIntegrityAsync
                Return Task.FromResult(1)
            End Function

            Public Function GetReceiptIntegrityBundleAsync(receiptId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of (Receipt As OfficialReceipt, Transaction As SalesTransaction, Integrity As ReceiptIntegrity)) Implements IPosReceiptAndVatStore.GetReceiptIntegrityBundleAsync
                Dim sample = CreateSampleTransactionAndReceipt()
                Dim prevHash As String = New String("0"c, 64)
                Dim payload As String = CanonicalReceiptPayloadBuilder.BuildCanonicalPayload(sample.Receipt, sample.Transaction.Lines)
                Dim hash As String = CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(payload, prevHash)
                sample.Receipt.IntegrityHash = hash
                Dim integrity As New ReceiptIntegrity() With {
                    .Id = 1,
                    .ReceiptId = sample.Receipt.Id,
                    .PreviousHash = prevHash,
                    .IntegrityHash = hash,
                    .CanonicalPayload = payload,
                    .RetentionExpiresAt = sample.Receipt.IssueDate.AddYears(10)
                }
                Return Task.FromResult((sample.Receipt, sample.Transaction, integrity))
            End Function

            Public Function InsertTamperAuditLogAutocommitAsync(entry As TamperAuditInsertDto, Optional ct As CancellationToken = Nothing) As Task Implements IPosReceiptAndVatStore.InsertTamperAuditLogAutocommitAsync
                Return Task.CompletedTask
            End Function
        End Class

        Private Function CreatePreviewServices() As PosServices
            Dim txRunner As New PreviewPosTransactionRunner()
            Dim catStore As New PreviewCatalogAndSalesStore()
            Dim credStore As New PreviewCreditStore()
            Dim recStore As New PreviewReceiptAndVatStore()
            Dim shiftStore As New PreviewShiftStore()
            Dim previewAuth As New AuthenticationService(New DbConnectionFactory("Server=localhost;Database=vista_central;Uid=vista_pos;"))
            Dim gwClient As New XenditGatewayClient(New PaymentGatewayOptions())
            Dim checkoutSvc As New CheckoutService(txRunner, catStore, credStore, recStore, shiftStore, shiftStore)
            Dim voidSvc As New VoidTransactionService(txRunner, catStore, credStore, shiftStore, shiftStore, gwClient)
            Dim intentSvc As New PaymentIntentService(txRunner, shiftStore, shiftStore, catStore, recStore, checkoutSvc, voidSvc, gwClient)

            Return New PosServices(
                "POS-01",
                checkoutSvc,
                New CreditManagementService(txRunner, credStore, catStore, shiftStore),
                New SalesReturnService(txRunner, catStore, credStore, shiftStore, shiftStore),
                voidSvc,
                New ReceiptIntegrityService(recStore),
                New DailySummaryService(catStore),
                New VatSettingsService(txRunner, catStore, recStore),
                New CashierShiftService(txRunner, shiftStore, catStore, shiftStore),
                previewAuth,
                New WinFormsReceiptPrinter(),
                intentSvc)
        End Function

        Private Sub AwaitPreviewInitialLoad(form As Form)
            Dim loadTask As Task = Nothing
            Dim mainShell As PosMainForm = TryCast(form, PosMainForm)
            If mainShell IsNot Nothing Then loadTask = mainShell.InitialLoadTask
            Dim mgrShell As PosManagerShellForm = TryCast(form, PosManagerShellForm)
            If mgrShell IsNot Nothing Then loadTask = mgrShell.InitialLoadTask
            Dim ownerShell As PosOwnerShellForm = TryCast(form, PosOwnerShellForm)
            If ownerShell IsNot Nothing Then loadTask = ownerShell.InitialLoadTask
            Dim receiptDlg As ReceiptPreviewDialog = TryCast(form, ReceiptPreviewDialog)
            If receiptDlg IsNot Nothing Then loadTask = receiptDlg.InitialLoadTask
            Dim historyDlg As CreditAccountHistoryDialog = TryCast(form, CreditAccountHistoryDialog)
            If historyDlg IsNot Nothing Then loadTask = historyDlg.InitialLoadTask
            Dim pickerDlg As CreditCustomerPickerDialog = TryCast(form, CreditCustomerPickerDialog)
            If pickerDlg IsNot Nothing Then loadTask = pickerDlg.InitialLoadTask
            Dim returnDlg As SalesReturnDialog = TryCast(form, SalesReturnDialog)
            If returnDlg IsNot Nothing Then loadTask = returnDlg.InitialLoadTask

            If loadTask Is Nothing Then Return
            Dim sw As System.Diagnostics.Stopwatch = System.Diagnostics.Stopwatch.StartNew()
            While Not loadTask.IsCompleted AndAlso sw.ElapsedMilliseconds < 5000
                Application.DoEvents()
                Thread.Sleep(15)
            End While
        End Sub

        Private Function CreatePreviewForm(entry As PreviewBatchEntry) As Form
            Dim previewServices As PosServices = CreatePreviewServices()
            Select Case entry.Key
                Case "LoginForm"
                    Dim frm As New LoginForm("VISTA Point of Sale (POS-01)")
                    frm.ApplyPreviewState(entry.State)
                    Return frm
                Case "PosMainForm"
                    Return New PosMainForm("cashier (Preview)", UserRole.Cashier, Nothing, Nothing, Nothing, previewServices, "Counter Checkout")
                Case "PosManagerShellForm"
                    Return New PosManagerShellForm("manager (Preview)", UserRole.Manager, Nothing, Nothing, Nothing, previewServices, "Counter Checkout")
                Case "PosOwnerShellForm"
                    Return New PosOwnerShellForm("owner (Preview)", UserRole.Owner, Nothing, Nothing, Nothing, previewServices, "Transactions")
                Case "SalesCartControl"
                    Return New PosMainForm("cashier (Preview)", UserRole.Cashier, Nothing, Nothing, Nothing, previewServices, "Counter Checkout")
                Case "TransactionHistoryControl"
                    Dim stateArg As String = If(entry.Kind = PreviewKind.State, entry.State, Nothing)
                    Return New PosManagerShellForm("manager (Preview)", UserRole.Manager, Nothing, Nothing, Nothing, previewServices, "Transactions", Nothing, stateArg)
                Case "CreditManagementControl"
                    Dim stateArg As String = If(entry.Kind = PreviewKind.State, entry.State, Nothing)
                    Return New PosManagerShellForm("manager (Preview)", UserRole.Manager, Nothing, Nothing, Nothing, previewServices, "Utang (Credit)", Nothing, stateArg)
                Case "ShiftManagementControl"
                    Return New PosManagerShellForm("manager (Preview)", UserRole.Manager, Nothing, Nothing, Nothing, previewServices, "Shifts (X/Z)")
                Case "DailySummaryControl"
                    Dim stateArg As String = If(entry.Kind = PreviewKind.State, entry.State, "summary")
                    Return New PosManagerShellForm("manager (Preview)", UserRole.Manager, Nothing, Nothing, Nothing, previewServices, "Shifts (X/Z)", Nothing, stateArg)
                Case "VatSettingsControl"
                    Return New PosManagerShellForm("manager (Preview)", UserRole.Manager, Nothing, Nothing, Nothing, previewServices, "VAT Settings")
                Case "ShiftCloseDialog"
                    Dim openShift As New CashierShift() With {.Id = 1, .TerminalId = "POS-01", .CashierUsername = "cashier", .OpenedAtUtc = ManilaBusinessClock.UtcNow().AddHours(-4), .OpeningFloat = 2000D, .Status = CashierShiftStatus.Open}
                    Dim xRead As New XReadingReport() With {
                        .Shift = openShift,
                        .GeneratedAtUtc = ManilaBusinessClock.UtcNow(),
                        .Activity = New ShiftCashActivityTotals() With {.CashSalesCount = 9, .CashSalesTotal = 5400D, .GCashSalesCount = 2, .GCashSalesTotal = 950D, .CreditSalesCount = 1, .CreditSalesTotal = 500D},
                        .ExpectedCash = 7900D,
                        .GrossSalesTotal = 6850D
                    }
                    Return New ShiftCloseDialog(Nothing, previewServices.Auth, openShift, xRead)
                Case "EWalletPaymentDialog"
                    Dim sampleIntent As New PaymentIntent() With {.Id = 1, .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.GCash, .Amount = 1450D, .CheckoutUrl = "https://checkout.xendit.co/web/preview-session", .Status = PaymentIntentStatus.Pending, .ExpiresAt = ManilaBusinessClock.UtcNow().AddMinutes(15)}
                    Return New EWalletPaymentDialog(Nothing, sampleIntent)
                Case "CartDiscountDialog"
                    Return New CartDiscountDialog(2000D, 100D)
                Case "CartQuantityPromptDialog"
                    Return New CartQuantityPromptDialog("Complete Fertilizer 14-14-14", 2, 42)
                Case "CreditCustomerPickerDialog"
                    Return New CreditCustomerPickerDialog(previewServices.Credit)
                Case "ReceiptPreviewDialog"
                    Return New ReceiptPreviewDialog(previewServices.ReceiptIntegrity, previewServices.Printer, 1)
                Case "SalesReturnDialog"
                    Return New SalesReturnDialog(previewServices.Checkout, previewServices.SalesReturn, previewServices.Auth, 1, UserRole.Cashier)
                Case "VoidTransactionDialog"
                    Dim txSummary As New TransactionSummaryRow() With {.Id = 1, .TransactionNumber = "TX-POS-01-2026-0001", .ReceiptId = 1, .ReceiptNumber = "OR-2026-0001", .CustomerName = "Maria Santos", .PaymentMethod = PaymentMethod.Credit, .TotalAmount = 1900D, .RowVersion = 1UL}
                    Return New VoidTransactionDialog(previewServices.VoidTransaction, txSummary)
                Case "CreditAccountEditorDialog"
                    Return New CreditAccountEditorDialog(previewServices.Credit, CreateSampleCreditAccount())
                Case "RecordCreditPaymentDialog"
                    Return New RecordCreditPaymentDialog(previewServices.Credit, CreateSampleCreditAccount())
                Case "CreditAccountHistoryDialog"
                    Return New CreditAccountHistoryDialog(previewServices.Credit, CreateSampleCreditAccount())
                Case "ManagerOverrideDialog"
                    Return New ManagerOverrideDialog("Authorize return of 1 x Complete Fertilizer 14-14-14", previewServices.Auth)
                Case "ConcurrencyConflictForm"
                    Return New ConcurrencyConflictForm()
                Case "SessionTimeoutWarningForm"
                    Return New SessionTimeoutWarningForm()
                Case Else
                    Throw New ArgumentException($"Unknown preview screen '{entry.Key}'.")
            End Select
        End Function
    End Module
End Namespace
#End If
