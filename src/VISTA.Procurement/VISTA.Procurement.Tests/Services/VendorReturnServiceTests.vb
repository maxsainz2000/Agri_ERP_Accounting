Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Text
Imports System.Threading
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Exporting
Imports VISTA.Procurement.Repositories
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports Xunit

Namespace Services
    <Collection("SessionContext")>
    Public Class VendorReturnServiceTests
        Implements IDisposable

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
        End Sub

        <Fact>
        Public Async Function PostVendorReturnAsync_ApCredit_PostsBalancedGlAndReducesApAndBatch() As Task
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim harness As New RtvHarness()
            Dim svc As New VendorReturnService(harness.TxRunner, harness.IntakeStore, harness.ReturnStore)

            Dim result = Await svc.PostVendorReturnAsync(New PostVendorReturnRequest() With {
                .PurchaseOrderId = 10,
                .GoodsReceiptId = 20,
                .Reason = "Damaged packaging",
                .SettlementMode = VendorReturnSettlementModes.ApCredit,
                .SupplierCreditMemoRef = "CM-2026-01",
                .Lines = New List(Of PostVendorReturnLineDto) From {
                    New PostVendorReturnLineDto() With {.GoodsReceiptLineId = 30, .StockBatchId = 40, .QuantityReturned = 2}
                }
            })

            Assert.Equal("RTV-2026-0001", result.ReturnNumber)
            Assert.Equal(224.00D, result.TotalGrossAmount)
            Assert.Equal(200.00D, result.TotalExVatAmount)
            Assert.Equal(24.00D, result.TotalVatAmount)
            Assert.Equal(224.00D, harness.ReturnStore.LastApCreditApplied)
            Assert.Equal(3, harness.ReturnStore.LastDeductedBatchNewQty)
            Assert.Equal(300.00D, harness.ReturnStore.LastDeductedBatchNewGl)
            Assert.Single(harness.IntakeStore.StockMovements)
            Assert.Equal(-2, harness.IntakeStore.StockMovements(0).Quantity)
            Assert.Equal(MovementType.VendorReturn, harness.IntakeStore.StockMovements(0).MovementType)
            Assert.Single(harness.IntakeStore.JournalEntries)
            Dim je = harness.IntakeStore.JournalEntries(0)
            Assert.Equal(je.Lines.Sum(Function(l) l.Debit), je.Lines.Sum(Function(l) l.Credit))
            Assert.Contains(je.Lines, Function(l) l.AccountCode = GlAccountCodes.AccountsPayable AndAlso l.Debit = 224.00D)
            Assert.Contains(je.Lines, Function(l) l.AccountCode = GlAccountCodes.Inventory AndAlso l.Credit = 200.00D)
            Assert.Contains(je.Lines, Function(l) l.AccountCode = GlAccountCodes.InputVat AndAlso l.Credit = 24.00D)
            Assert.Contains(harness.IntakeStore.ActivityLogs, Function(l) l.ActionType = "VENDOR_RETURN_POSTED")
        End Function

        <Theory>
        <InlineData(VendorReturnSettlementModes.CashRefund, GlAccountCodes.CashOnHand)>
        <InlineData(VendorReturnSettlementModes.BankRefund, GlAccountCodes.CashInBank)>
        Public Async Function PostVendorReturnAsync_CashAndBankRefund_DebitExpectedCashAccount(mode As String, expectedDebitAcct As String) As Task
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim harness As New RtvHarness()
            Dim svc As New VendorReturnService(harness.TxRunner, harness.IntakeStore, harness.ReturnStore)

            Dim result = Await svc.PostVendorReturnAsync(New PostVendorReturnRequest() With {
                .PurchaseOrderId = 10,
                .GoodsReceiptId = 20,
                .Reason = "Wrong item",
                .SettlementMode = mode,
                .Lines = New List(Of PostVendorReturnLineDto) From {
                    New PostVendorReturnLineDto() With {.GoodsReceiptLineId = 30, .StockBatchId = 40, .QuantityReturned = 1}
                }
            })

            Assert.Equal(0D, harness.ReturnStore.LastApCreditApplied)
            Dim je = Assert.Single(harness.IntakeStore.JournalEntries)
            Assert.Contains(je.Lines, Function(l) l.AccountCode = expectedDebitAcct AndAlso l.Debit = 112.00D)
        End Function

        <Fact>
        Public Async Function PostVendorReturnAsync_GuardsClosedPeriodFiledVatInsufficientApOverReturnAndOwner() As Task
            Dim harness As New RtvHarness()
            Dim svc As New VendorReturnService(harness.TxRunner, harness.IntakeStore, harness.ReturnStore)
            Dim validReq As New PostVendorReturnRequest() With {
                .PurchaseOrderId = 10,
                .GoodsReceiptId = 20,
                .Reason = "Expired stock",
                .SettlementMode = VendorReturnSettlementModes.ApCredit,
                .Lines = New List(Of PostVendorReturnLineDto) From {
                    New PostVendorReturnLineDto() With {.GoodsReceiptLineId = 30, .StockBatchId = 40, .QuantityReturned = 2}
                }
            }

            ' Owner read-only block
            SessionContext.InitializeSession(1, "owner", UserRole.Owner, PermissionCodes.AllCodes)
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.PostVendorReturnAsync(validReq))

            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)

            ' Closed period
            harness.IntakeStore.OpenPeriodId = Nothing
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.PostVendorReturnAsync(validReq))
            harness.IntakeStore.OpenPeriodId = 1

            ' Filed VAT return
            harness.IntakeStore.HasFiledVat = True
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.PostVendorReturnAsync(validReq))
            harness.IntakeStore.HasFiledVat = False

            ' Insufficient AP balance for ApCredit
            harness.ReturnStore.ApEntry.Balance = 50.00D
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.PostVendorReturnAsync(validReq))
            harness.ReturnStore.ApEntry.Balance = 560.00D

            ' Over-return exceeds batch remaining
            validReq.Lines(0).QuantityReturned = 10
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.PostVendorReturnAsync(validReq))
        End Function

        <Fact>
        Public Async Function UpdateSupplierCreditMemoRefAsync_UpdatesOrThrowsConcurrencyConflict() As Task
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim harness As New RtvHarness()
            Dim svc As New VendorReturnService(harness.TxRunner, harness.IntakeStore, harness.ReturnStore)

            Await svc.UpdateSupplierCreditMemoRefAsync(1, 1UL, "CM-NEW-88", "Confirmed by supplier")
            Assert.Equal("CM-NEW-88", harness.ReturnStore.LastUpdatedCreditMemoRef)

            harness.ReturnStore.UpdateMemoAffected = 0
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(
                Function() svc.UpdateSupplierCreditMemoRefAsync(1, 1UL, "CM-NEW-89", Nothing))
        End Function

        <Fact>
        Public Async Function VendorReturnService_CoversReadMethodsValidationGuardsAndRoundingVarianceGl() As Task
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim harness As New RtvHarness()
            Dim svc As New VendorReturnService(harness.TxRunner, harness.IntakeStore, harness.ReturnStore)

            Assert.Throws(Of ArgumentNullException)(Function() New VendorReturnService(Nothing, harness.IntakeStore, harness.ReturnStore))
            Assert.Throws(Of ArgumentNullException)(Function() New VendorReturnService(harness.TxRunner, Nothing, harness.ReturnStore))
            Assert.Throws(Of ArgumentNullException)(Function() New VendorReturnService(harness.TxRunner, harness.IntakeStore, Nothing))

            Assert.Empty(Await svc.GetReturnableLinesAsync(10))
            Assert.Empty(Await svc.GetVendorReturnsAsync())
            Assert.Null(Await svc.GetVendorReturnByIdAsync(1))

            Await Assert.ThrowsAsync(Of ArgumentNullException)(Function() svc.PostVendorReturnAsync(Nothing))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.PostVendorReturnAsync(New PostVendorReturnRequest() With {.PurchaseOrderId = 0, .GoodsReceiptId = 1}))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.PostVendorReturnAsync(New PostVendorReturnRequest() With {.PurchaseOrderId = 1, .GoodsReceiptId = 0}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.PostVendorReturnAsync(New PostVendorReturnRequest() With {.PurchaseOrderId = 1, .GoodsReceiptId = 1}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.PostVendorReturnAsync(New PostVendorReturnRequest() With {
                .PurchaseOrderId = 1, .GoodsReceiptId = 1, .Reason = "", .SettlementMode = VendorReturnSettlementModes.ApCredit,
                .Lines = New List(Of PostVendorReturnLineDto) From {New PostVendorReturnLineDto() With {.GoodsReceiptLineId = 30, .StockBatchId = 40, .QuantityReturned = 1}}
            }))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.PostVendorReturnAsync(New PostVendorReturnRequest() With {
                .PurchaseOrderId = 1, .GoodsReceiptId = 1, .Reason = "Damaged", .SettlementMode = "InvalidMode",
                .Lines = New List(Of PostVendorReturnLineDto) From {New PostVendorReturnLineDto() With {.GoodsReceiptLineId = 30, .StockBatchId = 40, .QuantityReturned = 1}}
            }))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.PostVendorReturnAsync(New PostVendorReturnRequest() With {
                .PurchaseOrderId = 1, .GoodsReceiptId = 1, .Reason = "Damaged", .SettlementMode = VendorReturnSettlementModes.ApCredit,
                .Lines = New List(Of PostVendorReturnLineDto) From {
                    New PostVendorReturnLineDto() With {.GoodsReceiptLineId = 30, .StockBatchId = 40, .QuantityReturned = 1},
                    New PostVendorReturnLineDto() With {.GoodsReceiptLineId = 30, .StockBatchId = 40, .QuantityReturned = 1}
                }
            }))

            ' Full batch exhaustion with remaining GL variance (+0.02 -> CR 5030)
            harness.ReturnStore.BatchRemainingGlOverride = 499.98D
            Dim posVar = Await svc.PostVendorReturnAsync(New PostVendorReturnRequest() With {
                .PurchaseOrderId = 10, .GoodsReceiptId = 20, .Reason = "Variance+", .SettlementMode = VendorReturnSettlementModes.CashRefund,
                .Lines = New List(Of PostVendorReturnLineDto) From {New PostVendorReturnLineDto() With {.GoodsReceiptLineId = 30, .StockBatchId = 40, .QuantityReturned = 5}}
            })
            Assert.Equal(560.00D, posVar.TotalGrossAmount)
            Assert.Contains(harness.IntakeStore.JournalEntries.Last().Lines, Function(l) l.AccountCode = GlAccountCodes.AuditVariance AndAlso l.Credit = 0.02D)

            ' Full batch exhaustion with remaining GL variance (-0.03 -> DR 5030)
            harness.ReturnStore.BatchRemainingGlOverride = 500.03D
            Dim negVar = Await svc.PostVendorReturnAsync(New PostVendorReturnRequest() With {
                .PurchaseOrderId = 10, .GoodsReceiptId = 20, .Reason = "Variance-", .SettlementMode = VendorReturnSettlementModes.CashRefund,
                .Lines = New List(Of PostVendorReturnLineDto) From {New PostVendorReturnLineDto() With {.GoodsReceiptLineId = 30, .StockBatchId = 40, .QuantityReturned = 5}}
            })
            Assert.Contains(harness.IntakeStore.JournalEntries.Last().Lines, Function(l) l.AccountCode = GlAccountCodes.AuditVariance AndAlso l.Debit = 0.03D)
        End Function

        <Fact>
        Public Sub ProcurementPdfReportExporter_GeneratesPurchaseOrderAndVendorReturnDebitMemoPdfs()
            Dim po As New PurchaseOrder() With {
                .Id = 10,
                .OrderNumber = "PO-2026-0001",
                .VendorName = "AgriVet Supply",
                .Status = PurchaseOrderStatus.Submitted,
                .OrderDate = DateTime.UtcNow,
                .TotalAmount = 1120D,
                .Notes = "Deliver to main warehouse",
                .Lines = New List(Of PurchaseOrderLine) From {
                    New PurchaseOrderLine() With {.ProductName = "Urea 46-0-0", .QuantityOrdered = 10, .UnitCost = 112D, .LineTotal = 1120D}
                }
            }
            Dim vendor As New Vendor() With {.Id = 1, .Name = "AgriVet Supply", .TaxIdNumber = "123-456-789-000", .PaymentTermsDays = 30}
            Dim poPdfResult = ProcurementPdfReportExporter.GeneratePurchaseOrderPdf(po, vendor, Nothing)
            Assert.True(poPdfResult.PdfBytes.Length > 500)
            Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(poPdfResult.PdfBytes, 0, 8), StringComparison.Ordinal)

            Dim rtv As New VendorReturn() With {
                .Id = 1,
                .ReturnNumber = "RTV-2026-0001",
                .OrderNumber = "PO-2026-0001",
                .ReceiptNumber = "GR-2026-0001",
                .VendorName = "AgriVet Supply",
                .ReturnDate = DateTime.UtcNow,
                .Reason = "Damaged bags",
                .SettlementMode = VendorReturnSettlementModes.ApCredit,
                .SupplierCreditMemoRef = "CM-2026-01",
                .TotalGrossAmount = 224D,
                .TotalExVatAmount = 200D,
                .TotalVatAmount = 24D,
                .Lines = New List(Of VendorReturnLine) From {
                    New VendorReturnLine() With {.ProductName = "Urea 46-0-0", .QuantityReturned = 2, .GrossUnitCost = 112D, .GrossLineTotal = 224D, .VatAmountReversal = 24D}
                }
            }
            Dim rtvPdfResult = ProcurementPdfReportExporter.GenerateVendorReturnDebitMemoPdf(rtv, vendor, Nothing)
            Assert.True(rtvPdfResult.PdfBytes.Length > 500)
            Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(rtvPdfResult.PdfBytes, 0, 8), StringComparison.Ordinal)
        End Sub

        Private NotInheritable Class RtvHarness
            Public ReadOnly TxRunner As New FakeTxRunner()
            Public ReadOnly IntakeStore As New FakeIntakeStore()
            Public ReadOnly ReturnStore As New FakeReturnStore()
        End Class

        Private NotInheritable Class FakeTx
            Implements IPurchasingTransaction
            Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
                Return ValueTask.CompletedTask
            End Function
        End Class

        Private NotInheritable Class FakeTxRunner
            Implements IPurchasingTransactionRunner
            Public Async Function RunInTransactionAsync(Of T)(work As Func(Of IPurchasingTransaction, CancellationToken, Task(Of T)), Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IPurchasingTransactionRunner.RunInTransactionAsync
                Return Await work(New FakeTx(), ct).ConfigureAwait(False)
            End Function
            Public Async Function RunInTransactionAsync(work As Func(Of IPurchasingTransaction, CancellationToken, Task), Optional ct As CancellationToken = Nothing) As Task Implements IPurchasingTransactionRunner.RunInTransactionAsync
                Await work(New FakeTx(), ct).ConfigureAwait(False)
            End Function
        End Class

        Private NotInheritable Class FakeIntakeStore
            Implements IPurchaseOrderIntakeStore
            Public Property OpenPeriodId As Integer? = 1
            Public Property HasFiledVat As Boolean
            Public ReadOnly Property StockMovements As New List(Of StockMovementInsertDto)()
            Public ReadOnly Property JournalEntries As New List(Of JournalPostingDraft)()
            Public ReadOnly Property ActivityLogs As New List(Of ActivityLogEntry)()

            Public Function AllocateNextSequenceAsync(tx As IPurchasingTransaction, prefix As String, manilaYear As Integer, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of String) Implements IPurchaseOrderIntakeStore.AllocateNextSequenceAsync
                Return Task.FromResult($"{prefix}-{manilaYear}-0001")
            End Function
            Public Function GetPurchaseOrdersAsync(Optional status As PurchaseOrderStatus? = Nothing, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PurchaseOrder)) Implements IPurchaseOrderIntakeStore.GetPurchaseOrdersAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetPurchaseOrderByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockForUpdate As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder) Implements IPurchaseOrderIntakeStore.GetPurchaseOrderByIdAsync
                Return Task.FromResult(New PurchaseOrder() With {.Id = id, .OrderNumber = "PO-2026-0010", .VendorId = 1, .VendorName = "AgriVet Supply", .Status = PurchaseOrderStatus.Received})
            End Function
            Public Function InsertPurchaseOrderWithLinesAsync(tx As IPurchasingTransaction, po As PurchaseOrder, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertPurchaseOrderWithLinesAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateDraftPurchaseOrderWithLinesAsync(tx As IPurchasingTransaction, po As PurchaseOrder, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.UpdateDraftPurchaseOrderWithLinesAsync
                Throw New NotImplementedException()
            End Function
            Public Function TransitionPurchaseOrderStatusAsync(tx As IPurchasingTransaction, poId As Integer, expectedStatus As PurchaseOrderStatus, newStatus As PurchaseOrderStatus, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.TransitionPurchaseOrderStatusAsync
                Throw New NotImplementedException()
            End Function
            Public Function SoftDeleteDraftPurchaseOrderAsync(tx As IPurchasingTransaction, poId As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.SoftDeleteDraftPurchaseOrderAsync
                Throw New NotImplementedException()
            End Function
            Public Function CancelSubmittedPurchaseOrderAsync(tx As IPurchasingTransaction, poId As Integer, expectedRowVersion As ULong, cancelledBy As String, cancelledAtUtc As DateTime, reason As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.CancelSubmittedPurchaseOrderAsync
                Throw New NotImplementedException()
            End Function
            Public Function HasGoodsReceiptsForPoAsync(tx As IPurchasingTransaction, poId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.HasGoodsReceiptsForPoAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetVatConfigurationAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot) Implements IPurchaseOrderIntakeStore.GetVatConfigurationAsync
                Return Task.FromResult(New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = 0.12D})
            End Function
            Public Function IsManilaPeriodOpenAsync(tx As IPurchasingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.IsManilaPeriodOpenAsync
                Return Task.FromResult(OpenPeriodId.HasValue)
            End Function
            Public Function GetOpenManilaPeriodIdAsync(tx As IPurchasingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IPurchaseOrderIntakeStore.GetOpenManilaPeriodIdAsync
                Return Task.FromResult(OpenPeriodId)
            End Function
            Public Function HasFiledVatReturnAsync(tx As IPurchasingTransaction, manilaYear As Integer, manilaMonth As Integer, manilaQuarter As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.HasFiledVatReturnAsync
                Return Task.FromResult(HasFiledVat)
            End Function
            Public Function InsertGoodsReceiptWithLinesAsync(tx As IPurchasingTransaction, receipt As GoodsReceipt, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertGoodsReceiptWithLinesAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertStockBatchesAndMovementsAsync(tx As IPurchasingTransaction, batches As IReadOnlyList(Of StockBatchInsertDto), movements As IReadOnlyList(Of StockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertStockBatchesAndMovementsAsync
                StockMovements.AddRange(movements)
                Return Task.CompletedTask
            End Function
            Public Function UpdateProductRetailPriceAsync(tx As IPurchasingTransaction, productId As Integer, newRetailPrice As Decimal, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.UpdateProductRetailPriceAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertProductPriceHistoryAsync(tx As IPurchasingTransaction, entry As ProductPriceHistoryInsertDto, Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertProductPriceHistoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertPriceChangeAlertsAsync(tx As IPurchasingTransaction, alerts As IReadOnlyList(Of PriceChangeAlert), Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertPriceChangeAlertsAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetPriceChangeAlertsAsync(Optional unacknowledgedOnly As Boolean = True, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PriceChangeAlert)) Implements IPurchaseOrderIntakeStore.GetPriceChangeAlertsAsync
                Throw New NotImplementedException()
            End Function
            Public Function AcknowledgePriceAlertAsync(tx As IPurchasingTransaction, alertId As Integer, acknowledgedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.AcknowledgePriceAlertAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertAccountsPayableAsync(tx As IPurchasingTransaction, entry As AccountsPayableEntry, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertAccountsPayableAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetAccountsPayableAsync(filterMode As AccountsPayableFilter, manilaTodayStartUtc As DateTime, Optional vendorId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayableEntry)) Implements IPurchaseOrderIntakeStore.GetAccountsPayableAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetAccountsPayableByIdForUpdateAsync(tx As IPurchasingTransaction, apId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of AccountsPayableEntry) Implements IPurchaseOrderIntakeStore.GetAccountsPayableByIdForUpdateAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateAccountsPayableSettlementAsync(tx As IPurchasingTransaction, apId As Integer, newAmountPaid As Decimal, newBalance As Decimal, isPaid As Boolean, notes As String, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.UpdateAccountsPayableSettlementAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertAccountsPayablePaymentAsync(tx As IPurchasingTransaction, payment As AccountsPayablePayment, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertAccountsPayablePaymentAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetAccountsPayablePaymentsAsync(apId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayablePayment)) Implements IPurchaseOrderIntakeStore.GetAccountsPayablePaymentsAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetApAgingSnapshotAsync(asOfUtcExclusive As DateTime, Optional vendorId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ApAgingRowDto)) Implements IPurchaseOrderIntakeStore.GetApAgingSnapshotAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertJournalEntryAsync(tx As IPurchasingTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertJournalEntryAsync
                JournalEntries.Add(draft)
                Return Task.FromResult(JournalEntries.Count)
            End Function
            Public Function GetDashboardSummaryAsync(manilaTodayStartUtc As DateTime, sixMonthWindowStartUtc As DateTime, topVendorsLimit As Integer, Optional ct As CancellationToken = Nothing) As Task(Of PurchasingDashboardSummaryDto) Implements IPurchaseOrderIntakeStore.GetDashboardSummaryAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertActivityLogAsync(tx As IPurchasingTransaction, entry As ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertActivityLogAsync
                ActivityLogs.Add(entry)
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class FakeReturnStore
            Implements IVendorReturnStore
            Public Property ApEntry As AccountsPayableEntry = New AccountsPayableEntry() With {.Id = 5, .PurchaseOrderId = 10, .Balance = 560.00D, .RowVersion = 1UL}
            Public Property LastApCreditApplied As Decimal
            Public Property LastDeductedBatchNewQty As Integer
            Public Property LastDeductedBatchNewGl As Decimal
            Public Property LastUpdatedCreditMemoRef As String
            Public Property UpdateMemoAffected As Integer = 1
            Public Property BatchRemainingGlOverride As Decimal = 500.00D

            Public Function GetReturnableReceiptLinesAsync(poId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReturnableReceiptLineDto)) Implements IVendorReturnStore.GetReturnableReceiptLinesAsync
                Return Task.FromResult(Of IReadOnlyList(Of ReturnableReceiptLineDto))(Array.Empty(Of ReturnableReceiptLineDto)())
            End Function
            Public Function GetVendorReturnsAsync(Optional vendorId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VendorReturn)) Implements IVendorReturnStore.GetVendorReturnsAsync
                Return Task.FromResult(Of IReadOnlyList(Of VendorReturn))(Array.Empty(Of VendorReturn)())
            End Function
            Public Function GetVendorReturnByIdAsync(returnId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of VendorReturn) Implements IVendorReturnStore.GetVendorReturnByIdAsync
                Return Task.FromResult(Of VendorReturn)(Nothing)
            End Function
            Public Function GetGoodsReceiptHeaderShareAsync(tx As IPurchasingTransaction, goodsReceiptId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of GoodsReceipt) Implements IVendorReturnStore.GetGoodsReceiptHeaderShareAsync
                Dim gr As New GoodsReceipt() With {
                    .Id = goodsReceiptId,
                    .PurchaseOrderId = 10,
                    .ReceiptNumber = "GR-2026-0020",
                    .ReceivedDate = DateTime.UtcNow.AddDays(-1),
                    .Lines = New List(Of GoodsReceiptLine) From {
                        New GoodsReceiptLine() With {
                            .Id = 30,
                            .ProductId = 1,
                            .ProductName = "Urea 46-0-0",
                            .QuantityReceived = 5,
                            .UnitCost = 112.00D,
                            .VatClassification = VatTreatment.Vatable
                        }
                    }
                }
                Return Task.FromResult(gr)
            End Function
            Public Function GetAccountsPayableForUpdateByPoAsync(tx As IPurchasingTransaction, poId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of AccountsPayableEntry) Implements IVendorReturnStore.GetAccountsPayableForUpdateByPoAsync
                Return Task.FromResult(ApEntry)
            End Function
            Public Function GetStockBatchesForUpdateAsync(tx As IPurchasingTransaction, sortedBatchIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, (Id As Integer, ProductId As Integer, QuantityRemaining As Integer, RemainingGlCost As Decimal, RowVersion As ULong))) Implements IVendorReturnStore.GetStockBatchesForUpdateAsync
                Dim dict As IReadOnlyDictionary(Of Integer, (Id As Integer, ProductId As Integer, QuantityRemaining As Integer, RemainingGlCost As Decimal, RowVersion As ULong)) =
                    New Dictionary(Of Integer, (Id As Integer, ProductId As Integer, QuantityRemaining As Integer, RemainingGlCost As Decimal, RowVersion As ULong)) From {
                        {40, (40, 1, 5, BatchRemainingGlOverride, 1UL)}
                    }
                Return Task.FromResult(dict)
            End Function
            Public Function GetPriorReturnedByReceiptLineIdsAsync(tx As IPurchasingTransaction, sortedReceiptLineIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IVendorReturnStore.GetPriorReturnedByReceiptLineIdsAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, Integer))(New Dictionary(Of Integer, Integer)())
            End Function
            Public Function DeductStockBatchAsync(tx As IPurchasingTransaction, batchId As Integer, newQuantityRemaining As Integer, newRemainingGlCost As Decimal, expectedRowVersion As ULong, modifiedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorReturnStore.DeductStockBatchAsync
                LastDeductedBatchNewQty = newQuantityRemaining
                LastDeductedBatchNewGl = newRemainingGlCost
                Return Task.FromResult(1)
            End Function
            Public Function InsertVendorReturnWithLinesAsync(tx As IPurchasingTransaction, header As VendorReturn, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorReturnStore.InsertVendorReturnWithLinesAsync
                Return Task.FromResult(99)
            End Function
            Public Function ApplyApCreditAsync(tx As IPurchasingTransaction, apId As Integer, creditAmount As Decimal, expectedRowVersion As ULong, modifiedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorReturnStore.ApplyApCreditAsync
                LastApCreditApplied = creditAmount
                Return Task.FromResult(1)
            End Function
            Public Function UpdateSupplierCreditMemoRefAsync(tx As IPurchasingTransaction, returnId As Integer, expectedRowVersion As ULong, creditMemoRef As String, notes As String, modifiedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorReturnStore.UpdateSupplierCreditMemoRefAsync
                LastUpdatedCreditMemoRef = creditMemoRef
                Return Task.FromResult(UpdateMemoAffected)
            End Function
        End Class
    End Class
End Namespace
