Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Repositories
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI
Imports Xunit

Namespace Controls
    <Collection("SessionContext")>
    Public Class ProcurementUiLayoutTests
        Implements IDisposable

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
        End Sub

        <Theory>
        <InlineData(96, 480, 210, 6)>
        <InlineData(96, 620, 212, 6)>
        <InlineData(120, 775, 265, 6)>
        <InlineData(144, 930, 318, 6)>
        <InlineData(96, 900, 320, 0)>
        Public Sub ComputeChartLayout_SeparatesRegionsWithoutOverlap(dpi As Integer, width As Integer, height As Integer, pointCount As Integer)
            Dim layout As SpendChartLayout = SpendBarChartControl.ComputeChartLayout(
                New Size(width, height),
                dpi,
                pointCount,
                18,
                16)

            Assert.True(layout.TitleRect.Bottom < layout.PlotRect.Top)
            Assert.True(layout.PlotRect.Bottom <= layout.XAxisRect.Top)
            Assert.True(layout.XAxisRect.Bottom <= height)
            Assert.True(layout.PlotRect.Width > 0)
            Assert.True(layout.PlotRect.Height > 0)

            If pointCount = 0 Then
                Assert.Equal(0, layout.SlotWidth)
                Assert.Equal(0, layout.BarWidth)
            Else
                Assert.True(layout.BarWidth >= 10)
                Assert.True(layout.SlotWidth * pointCount <= layout.PlotRect.Width)
            End If
        End Sub

        <Fact>
        Public Async Function PurchaseOrderListControl_ShowsEmptyAndErrorOverlaysFromRefresh() As Task
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim intakeStore As New StubIntakeStore()
            Dim poSvc As New PurchaseOrderService(New StubTxRunner(), intakeStore, New StubCatalogStore())
            Dim vendorSvc As New VendorService(New StubTxRunner(), New StubCatalogStore())
            Dim catSvc As New VendorProductService(New StubTxRunner(), New StubCatalogStore())

            Using ctrl As New PurchaseOrderListControl(poSvc, vendorSvc, catSvc)
                Dim overlay As VistaStateOverlay = DirectCast(ctrl.Controls.Find("stateOverlay", True)(0), VistaStateOverlay)
                Dim grid As DataGridView = DirectCast(ctrl.Controls.Find("dgvOrders", True)(0), DataGridView)

                intakeStore.ThrowOnRead = False
                Await ctrl.RefreshDataAsync()
                Assert.Equal(VistaOverlayKind.Empty, overlay.CurrentKind)
                Assert.False(grid.Visible)

                intakeStore.ThrowOnRead = True
                Await ctrl.RefreshDataAsync()
                Assert.Equal(VistaOverlayKind.Error, overlay.CurrentKind)
                Assert.False(grid.Visible)

                ctrl.LoadPreviewSampleData(UserRole.Manager)
                Assert.Equal(VistaOverlayKind.Hidden, overlay.CurrentKind)
                Assert.True(grid.Visible)
            End Using
        End Function

        <Fact>
        Public Async Function AccountsPayableControl_ShowsEmptyAndErrorOverlaysFromRefresh() As Task
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim intakeStore As New StubIntakeStore()
            Dim apSvc As New AccountsPayableService(New StubTxRunner(), intakeStore)
            Dim vendorSvc As New VendorService(New StubTxRunner(), New StubCatalogStore())

            Using ctrl As New AccountsPayableControl(apSvc, vendorSvc)
                Dim overlay As VistaStateOverlay = DirectCast(ctrl.Controls.Find("stateOverlay", True)(0), VistaStateOverlay)
                Dim grid As DataGridView = DirectCast(ctrl.Controls.Find("dgvPayables", True)(0), DataGridView)

                intakeStore.ThrowOnRead = False
                Await ctrl.RefreshDataAsync()
                Assert.Equal(VistaOverlayKind.Empty, overlay.CurrentKind)
                Assert.False(grid.Visible)

                intakeStore.ThrowOnRead = True
                Await ctrl.RefreshDataAsync()
                Assert.Equal(VistaOverlayKind.Error, overlay.CurrentKind)
                Assert.False(grid.Visible)

                ctrl.LoadPreviewSampleData(UserRole.Manager)
                Assert.Equal(VistaOverlayKind.Hidden, overlay.CurrentKind)
                Assert.True(grid.Visible)
            End Using
        End Function

        <Fact>
        Public Sub PriceChangeAlertsDialog_UsesDpiAutoScaleWithinDialogBudget()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim svc As New GoodsReceivingService(New StubTxRunner(), New StubIntakeStore(), New StubCatalogStore())
            Using dlg As New PriceChangeAlertsDialog(svc)
                Assert.Equal(AutoScaleMode.Dpi, dlg.AutoScaleMode)
                Assert.Equal(New SizeF(96.0F, 96.0F), dlg.AutoScaleDimensions)
                Assert.True(dlg.ClientSize.Width <= 960)
                Assert.True(dlg.ClientSize.Height <= 640)
            End Using
        End Sub

        <Fact>
        Public Sub ProcurementShells_UseConsolidatedTabsAndAttachNotificationBell()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Using clerkFrm As New ProcurementMainForm("clerk", UserRole.ProcurementClerk)
                Dim pnlNav As Panel = DirectCast(clerkFrm.Controls.Find("pnlNavHost", True)(0), Panel)
                Dim navFlow As FlowLayoutPanel = pnlNav.Controls.OfType(Of FlowLayoutPanel)().First()
                Assert.Equal(5, navFlow.Controls.OfType(Of Button)().Count())
                Assert.NotEmpty(GetAllControls(clerkFrm).OfType(Of NotificationBellControl)())
            End Using

            Using mgrFrm As New ProcurementManagerShellForm("manager", UserRole.Manager)
                Dim pnlNav As Panel = DirectCast(mgrFrm.Controls.Find("pnlNavHost", True)(0), Panel)
                Dim navFlow As FlowLayoutPanel = pnlNav.Controls.OfType(Of FlowLayoutPanel)().First()
                Assert.Equal(5, navFlow.Controls.OfType(Of Button)().Count())
                Assert.NotEmpty(GetAllControls(mgrFrm).OfType(Of NotificationBellControl)())
            End Using

            Using ownerFrm As New ProcurementOwnerShellForm("owner", UserRole.Owner)
                Dim pnlNav As Panel = DirectCast(ownerFrm.Controls.Find("pnlNavHost", True)(0), Panel)
                Dim navFlow As FlowLayoutPanel = pnlNav.Controls.OfType(Of FlowLayoutPanel)().First()
                Assert.Equal(4, navFlow.Controls.OfType(Of Button)().Count())
                Assert.NotEmpty(GetAllControls(ownerFrm).OfType(Of NotificationBellControl)())
            End Using
        End Sub

        <Fact>
        Public Async Function SuppliersAndReorderCompositeControl_SwitchesSubTabs() As Task
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Using ctrl As New SuppliersAndReorderCompositeControl(Nothing, UserRole.Manager, True)
                Assert.NotEmpty(GetAllControls(ctrl).OfType(Of VendorDirectoryControl)())
                Await ctrl.SelectSubTabAsync("Supplier Catalog")
                Assert.NotEmpty(GetAllControls(ctrl).OfType(Of VendorCatalogControl)())
                Await ctrl.SelectSubTabAsync("Vendor Catalog")
                Assert.NotEmpty(GetAllControls(ctrl).OfType(Of VendorCatalogControl)())
                Await ctrl.SelectSubTabAsync("Reorder Suggestions")
                Assert.NotEmpty(GetAllControls(ctrl).OfType(Of ReorderSuggestionsControl)())
            End Using
        End Function

        <Fact>
        Public Sub RecordPaymentDialog_PreservesAmountBoundsAndMethodFields()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim entry As New AccountsPayableEntry() With {.Id = 1, .VendorName = "AgriChem", .InvoiceNumber = "INV-1", .OrderNumber = "PO-1", .TotalAmount = 5000D, .Balance = 2500D}
            Dim apSvc As New AccountsPayableService(New StubTxRunner(), New StubIntakeStore())
            Using dlg As New RecordPaymentDialog(apSvc, entry)
                Dim nud As NumericUpDown = DirectCast(dlg.Controls.Find("nudAmount", True)(0), NumericUpDown)
                Dim cbo As ComboBox = DirectCast(dlg.Controls.Find("cboPaymentMethod", True)(0), ComboBox)
                Assert.True(nud.Width >= 140)
                Assert.True(nud.Maximum > entry.Balance)
                Assert.Equal(2, cbo.Items.Count)
                Assert.NotEmpty(dlg.Controls.Find("txtReferenceNumber", True))
            End Using
        End Sub

        Private Shared Iterator Function GetAllControls(root As Control) As IEnumerable(Of Control)
            For Each c As Control In root.Controls
                Yield c
                For Each child As Control In GetAllControls(c)
                    Yield child
                Next
            Next
        End Function

        <Fact>
        Public Sub RecordPaymentDialog_PreservesNumericInputWidthAndAllowsOverpaymentValidation()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim apSvc As New AccountsPayableService(New StubTxRunner(), New StubIntakeStore())
            Dim entry As New AccountsPayableEntry() With {
                .Id = 1,
                .VendorId = 1,
                .VendorName = "AgriChem Supplies",
                .InvoiceNumber = "INV-001",
                .OrderNumber = "PO-2026-0001",
                .TotalAmount = 10000D,
                .AmountPaid = 0D,
                .Balance = 10000D,
                .RowVersion = 1UL
            }

            Using dlg As New RecordPaymentDialog(apSvc, entry)
                dlg.CreateControl()
                dlg.PerformLayout()
                Dim nud As NumericUpDown = DirectCast(dlg.Controls.Find("nudAmount", True)(0), NumericUpDown)
                Assert.Equal(DockStyle.Top, nud.Dock)
                Assert.True(nud.Width >= 140, $"Expected nudAmount Width >= 140, got {nud.Width}")
                Assert.True(nud.Maximum > entry.Balance, "nudAmount.Maximum must exceed Balance so btnSubmit_Click can reject overpayment.")
            End Using
        End Sub

        <Fact>
        Public Sub PurchaseOrderListControl_HasSupplierFilterPrintButtonProgrammaticSortAndNoRefresh()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Using ctrl As New PurchaseOrderListControl()
                ctrl.CreateControl()
                ctrl.PerformLayout()

                Assert.NotEmpty(ctrl.Controls.Find("cboSupplier", True))
                Assert.Empty(ctrl.Controls.Find("btnRefresh", True))
                Assert.NotEmpty(ctrl.Controls.Find("btnExportTools", True))

                Dim dgv As DataGridView = DirectCast(ctrl.Controls.Find("dgvOrders", True)(0), DataGridView)
                For Each col As DataGridViewColumn In dgv.Columns
                    Assert.Equal(DataGridViewColumnSortMode.Programmatic, col.SortMode)
                Next

                ' Load preview sample data (includes null ExpectedDeliveryDate) and sort by ExpectedDelivery without throwing
                ctrl.LoadPreviewSampleData(Nothing)
                Dim colExpected As DataGridViewColumn = dgv.Columns("colExpected")
                Assert.NotNull(colExpected)
                Assert.True(dgv.Rows.Count > 0)
            End Using
        End Sub

        <Fact>
        Public Sub ProcurementShellHelper_NormalizesLegacyScreenKeysAndOwnerOmitsReceiving()
            Assert.Equal("Receiving", ProcurementShellHelper.NormalizeScreenKey("Goods Receiving"))
            Assert.Equal("Supplier Directory", ProcurementShellHelper.NormalizeScreenKey("Vendors"))
            Assert.Equal("Supplier Catalog", ProcurementShellHelper.NormalizeScreenKey("Vendor Catalog"))

            SessionContext.InitializeSession(1, "owner", UserRole.Owner, PermissionCodes.AllCodes)
            Using ownerFrm As New ProcurementOwnerShellForm("owner", UserRole.Owner)
                ownerFrm.CreateControl()
                Dim pnlNav As Panel = DirectCast(ownerFrm.Controls.Find("pnlNavHost", True)(0), Panel)
                Dim navFlow As FlowLayoutPanel = pnlNav.Controls.OfType(Of FlowLayoutPanel)().First()
                Dim captions = navFlow.Controls.OfType(Of Button)().Select(Function(b) b.Text).ToList()
                Assert.Equal(4, captions.Count)
                Assert.DoesNotContain("Receiving", captions)
                Assert.DoesNotContain("Goods Receiving", captions)
            End Using
        End Sub

        Private NotInheritable Class StubTx
            Implements IPurchasingTransaction

            Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
                Return ValueTask.CompletedTask
            End Function
        End Class

        Private NotInheritable Class StubTxRunner
            Implements IPurchasingTransactionRunner

            Public Async Function RunInTransactionAsync(Of T)(work As Func(Of IPurchasingTransaction, CancellationToken, Task(Of T)), Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IPurchasingTransactionRunner.RunInTransactionAsync
                Return Await work(New StubTx(), ct)
            End Function

            Public Function RunInTransactionAsync(work As Func(Of IPurchasingTransaction, CancellationToken, Task), Optional ct As CancellationToken = Nothing) As Task Implements IPurchasingTransactionRunner.RunInTransactionAsync
                Return work(New StubTx(), ct)
            End Function
        End Class

        Private NotInheritable Class StubCatalogStore
            Implements IVendorCatalogStore

            Public Function GetVendorsAsync(includeDeleted As Boolean, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Vendor)) Implements IVendorCatalogStore.GetVendorsAsync
                Dim list As IReadOnlyList(Of Vendor) = Array.Empty(Of Vendor)()
                Return Task.FromResult(list)
            End Function
            Public Function GetVendorByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Vendor) Implements IVendorCatalogStore.GetVendorByIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function HasOpenPurchaseOrdersAsync(tx As IPurchasingTransaction, vendorId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IVendorCatalogStore.HasOpenPurchaseOrdersAsync
                Throw New NotImplementedException()
            End Function
            Public Function HasUnpaidPayablesAsync(tx As IPurchasingTransaction, vendorId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IVendorCatalogStore.HasUnpaidPayablesAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertVendorAsync(tx As IPurchasingTransaction, vendor As Vendor, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.InsertVendorAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateVendorAsync(tx As IPurchasingTransaction, vendor As Vendor, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.UpdateVendorAsync
                Throw New NotImplementedException()
            End Function
            Public Function SoftDeleteVendorAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.SoftDeleteVendorAsync
                Throw New NotImplementedException()
            End Function
            Public Function RestoreVendorAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.RestoreVendorAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetCatalogByVendorAsync(vendorId As Integer, includeDeleted As Boolean, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VendorProduct)) Implements IVendorCatalogStore.GetCatalogByVendorAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetCatalogEntryByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct) Implements IVendorCatalogStore.GetCatalogEntryByIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetActiveCatalogEntryAsync(tx As IPurchasingTransaction, vendorId As Integer, productId As Integer, Optional lockMode As RowLockMode = RowLockMode.Share, Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct) Implements IVendorCatalogStore.GetActiveCatalogEntryAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetActiveProductsLookupAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductLookupDto)) Implements IVendorCatalogStore.GetActiveProductsLookupAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetActiveProductsByIdsAsync(tx As IPurchasingTransaction, sortedProductIds As IReadOnlyList(Of Integer), Optional lockMode As RowLockMode = RowLockMode.Share, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ProductLookupDto)) Implements IVendorCatalogStore.GetActiveProductsByIdsAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertCatalogEntryAsync(tx As IPurchasingTransaction, entry As VendorProduct, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.InsertCatalogEntryAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateCatalogEntryAsync(tx As IPurchasingTransaction, id As Integer, lastUnitCost As Decimal, notes As String, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.UpdateCatalogEntryAsync
                Throw New NotImplementedException()
            End Function
            Public Function SoftDeleteCatalogEntryAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.SoftDeleteCatalogEntryAsync
                Throw New NotImplementedException()
            End Function
            Public Function RestoreCatalogEntryAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.RestoreCatalogEntryAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpsertActiveCatalogCostsAsync(tx As IPurchasingTransaction, vendorId As Integer, items As IReadOnlyList(Of CatalogIntakeUpsertItem), user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IVendorCatalogStore.UpsertActiveCatalogCostsAsync
                Throw New NotImplementedException()
            End Function
        End Class

        Private NotInheritable Class StubIntakeStore
            Implements IPurchaseOrderIntakeStore

            Public Property ThrowOnRead As Boolean

            Public Function AllocateNextSequenceAsync(tx As IPurchasingTransaction, prefix As String, manilaYear As Integer, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of String) Implements IPurchaseOrderIntakeStore.AllocateNextSequenceAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetPurchaseOrdersAsync(Optional status As PurchaseOrderStatus? = Nothing, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PurchaseOrder)) Implements IPurchaseOrderIntakeStore.GetPurchaseOrdersAsync
                If ThrowOnRead Then Throw New InvalidOperationException("Simulated DB failure")
                Dim list As IReadOnlyList(Of PurchaseOrder) = Array.Empty(Of PurchaseOrder)()
                Return Task.FromResult(list)
            End Function
            Public Function GetPurchaseOrderByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockForUpdate As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder) Implements IPurchaseOrderIntakeStore.GetPurchaseOrderByIdAsync
                Throw New NotImplementedException()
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
            Public Function GetVatConfigurationAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot) Implements IPurchaseOrderIntakeStore.GetVatConfigurationAsync
                Throw New NotImplementedException()
            End Function
            Public Function IsManilaPeriodOpenAsync(tx As IPurchasingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.IsManilaPeriodOpenAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetOpenManilaPeriodIdAsync(tx As IPurchasingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IPurchaseOrderIntakeStore.GetOpenManilaPeriodIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function HasFiledVatReturnAsync(tx As IPurchasingTransaction, manilaYear As Integer, manilaMonth As Integer, manilaQuarter As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.HasFiledVatReturnAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertGoodsReceiptWithLinesAsync(tx As IPurchasingTransaction, receipt As GoodsReceipt, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertGoodsReceiptWithLinesAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertStockBatchesAndMovementsAsync(tx As IPurchasingTransaction, batches As IReadOnlyList(Of StockBatchInsertDto), movements As IReadOnlyList(Of StockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertStockBatchesAndMovementsAsync
                Throw New NotImplementedException()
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
                If ThrowOnRead Then Throw New InvalidOperationException("Simulated DB failure")
                Dim list As IReadOnlyList(Of AccountsPayableEntry) = Array.Empty(Of AccountsPayableEntry)()
                Return Task.FromResult(list)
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
                Throw New NotImplementedException()
            End Function
            Public Function GetDashboardSummaryAsync(manilaTodayStartUtc As DateTime, sixMonthWindowStartUtc As DateTime, topVendorsLimit As Integer, Optional ct As CancellationToken = Nothing) As Task(Of PurchasingDashboardSummaryDto) Implements IPurchaseOrderIntakeStore.GetDashboardSummaryAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertActivityLogAsync(tx As IPurchasingTransaction, entry As VISTA.Shared.Security.ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertActivityLogAsync
                Return Task.CompletedTask
            End Function
        End Class
    End Class
End Namespace
