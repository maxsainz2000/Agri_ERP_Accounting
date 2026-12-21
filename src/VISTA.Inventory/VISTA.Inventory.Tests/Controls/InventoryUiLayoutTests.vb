Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Repositories
Imports VISTA.Inventory.Services
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI
Imports Xunit

Namespace Controls
    <Collection("SessionContext")>
    Public Class InventoryUiLayoutTests
        Implements IDisposable

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
        End Sub

        <Fact>
        Public Async Function StockDashboardControl_ShowsEmptyAndErrorOverlaysFromRefresh() As Task
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim analyticsStore As New StubAnalyticsStore()
            Dim dashSvc As New StockDashboardService(analyticsStore)
            Dim catSvc As New ProductCatalogService(New StubTxRunner(), New StubCatalogStore(), New StubOpsStore())

            Using ctrl As New StockDashboardControl(dashSvc, catSvc, UserRole.Manager)
                Dim overlay As VistaStateOverlay = DirectCast(ctrl.Controls.Find("stateOverlay", True)(0), VistaStateOverlay)
                Dim grid As DataGridView = DirectCast(ctrl.Controls.Find("dgvStock", True)(0), DataGridView)

                analyticsStore.ThrowOnRead = False
                Await ctrl.RefreshDataAsync()
                Assert.Equal(VistaOverlayKind.Empty, overlay.CurrentKind)
                Assert.False(grid.Visible)

                analyticsStore.ThrowOnRead = True
                Await ctrl.RefreshDataAsync()
                Assert.Equal(VistaOverlayKind.Error, overlay.CurrentKind)
                Assert.False(grid.Visible)

                ctrl.LoadPreviewSampleData(UserRole.Manager)
                Assert.Equal(VistaOverlayKind.Hidden, overlay.CurrentKind)
                Assert.True(grid.Visible)
                Assert.NotEmpty(ctrl.Controls.Find("pnlKpiCritical", True))
                Assert.NotEmpty(ctrl.Controls.Find("pnlKpiShrinkage", True))
                Dim row1 = DirectCast(ctrl.Controls.Find("tblKpiRow1", True)(0), TableLayoutPanel)
                Dim row2 = DirectCast(ctrl.Controls.Find("tblKpiRow2", True)(0), TableLayoutPanel)
                Assert.Equal(4, row1.ColumnStyles.Count)
                Assert.All(row1.ColumnStyles.Cast(Of ColumnStyle)(), Sub(cs)
                                                                         Assert.Equal(SizeType.Percent, cs.SizeType)
                                                                         Assert.Equal(25.0!, cs.Width)
                                                                     End Sub)
                Assert.Equal(3, row2.ColumnStyles.Count)
                Assert.All(row2.ColumnStyles.Cast(Of ColumnStyle)(), Sub(cs)
                                                                         Assert.Equal(SizeType.Percent, cs.SizeType)
                                                                         Assert.InRange(cs.Width, 33.3!, 33.4!)
                                                                     End Sub)
                Assert.Equal("Critical Stockout", DirectCast(ctrl.Controls.Find("lblKpiCriticalCap", True)(0), Label).Text)
                Assert.Equal("Low-Stock Items", DirectCast(ctrl.Controls.Find("lblKpiLowCap", True)(0), Label).Text)
                Assert.Equal("Monthly Shrinkage (PHT)", DirectCast(ctrl.Controls.Find("lblKpiShrinkageCap", True)(0), Label).Text)
                Dim cboFilter As ComboBox = DirectCast(ctrl.Controls.Find("cboFilterMode", True)(0), ComboBox)
                Assert.True(cboFilter.FormattingEnabled)
                Assert.Contains(DashboardFilterMode.Critical, cboFilter.Items.Cast(Of DashboardFilterMode)())
                Assert.Equal("Low Stock", cboFilter.GetItemText(DashboardFilterMode.LowOrOut))
                Assert.Equal("Critical", cboFilter.GetItemText(DashboardFilterMode.Critical))
            End Using
        End Function

        <Fact>
        Public Sub ShrinkageControl_LabelsReasonAsStockOutShrinkage()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Using ctrl As New ShrinkageControl(Nothing, Nothing, Nothing, UserRole.Manager)
                Dim lbl As Label = DirectCast(ctrl.Controls.Find("lblReason", True)(0), Label)
                Assert.Equal("Stock Out / Shrinkage (Reason):", lbl.Text)
            End Using
        End Sub

        <Fact>
        Public Async Function ExpiryAndShrinkageCompositeControl_SupportsStockOutShrinkageAndLegacyAlias() As Task
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Using ctrl As New ExpiryAndShrinkageCompositeControl(Nothing, UserRole.Manager, True)
                Assert.True(ctrl.IsExpiryMonitorActive)
                Await ctrl.SelectSubTabAsync("Stock Out / Shrinkage")
                Assert.False(ctrl.IsExpiryMonitorActive)
                Await ctrl.SelectSubTabAsync("Expiry Monitor")
                Assert.True(ctrl.IsExpiryMonitorActive)
                Await ctrl.SelectSubTabAsync("Shrinkage Log")
                Assert.False(ctrl.IsExpiryMonitorActive)
            End Using
        End Function

        <Fact>
        Public Async Function ExpiryMonitorControl_ShowsEmptyAndErrorOverlaysFromRefresh() As Task
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim opsStore As New StubOpsStore()
            Dim expSvc As New ExpiryTrackingService(New StubTxRunner(), New StubCatalogStore(), opsStore)

            Using ctrl As New ExpiryMonitorControl(expSvc, Nothing, UserRole.Manager)
                Dim overlay As VistaStateOverlay = DirectCast(ctrl.Controls.Find("stateOverlay", True)(0), VistaStateOverlay)
                Dim grid As DataGridView = DirectCast(ctrl.Controls.Find("dgvExpiry", True)(0), DataGridView)

                opsStore.ThrowOnRead = False
                Await ctrl.RefreshDataAsync()
                Assert.Equal(VistaOverlayKind.Empty, overlay.CurrentKind)
                Assert.False(grid.Visible)

                opsStore.ThrowOnRead = True
                Await ctrl.RefreshDataAsync()
                Assert.Equal(VistaOverlayKind.Error, overlay.CurrentKind)
                Assert.False(grid.Visible)

                ctrl.LoadPreviewSampleData(UserRole.Manager)
                Assert.Equal(VistaOverlayKind.Hidden, overlay.CurrentKind)
                Assert.True(grid.Visible)
            End Using
        End Function

        <Fact>
        Public Sub InventoryDialogs_UseDpiAutoScaleWithinDialogBudget()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim catSvc As New ProductCatalogService(New StubTxRunner(), New StubCatalogStore(), New StubOpsStore())
            Dim restockSvc As New RestockRequestService(New StubTxRunner(), New StubCatalogStore(), New StubOpsStore(), New StubAnalyticsStore(), New StubRestockStore())
            Dim detail As New ProductDetailDto() With {
                .Product = New Product() With {.Id = 1, .Sku = "FERT-001", .Name = "Complete Fertilizer", .CategoryName = "Fertilizers", .Unit = "bag", .RetailPrice = 1250D, .MinimumThreshold = 10},
                .StockBatches = Array.Empty(Of StockBatch)(),
                .ShrinkageHistory = Array.Empty(Of ShrinkageRecord)(),
                .RecentMovements = Array.Empty(Of StockMovementRowDto)()
            }
            Dim cfg As New StockAlertConfig() With {.Id = 1, .ProductId = 1, .ProductName = "Complete Fertilizer", .ProductMinimumThreshold = 10, .ExpiryAlertDays = 30, .IsAlertEnabled = True, .RowVersion = 1UL}

            Dim dialogs As Form() = {
                New ProductDetailDialog(detail),
                New PriceHistoryDialog(catSvc, 1, "Complete Fertilizer"),
                New ProductEditorDialog(catSvc, Nothing, Array.Empty(Of ProductCategory)(), Nothing),
                New CategoryEditorDialog(catSvc, UserRole.Manager),
                New AlertConfigDialog(catSvc, cfg),
                New AuditPriorityDialog(Array.Empty(Of AuditPriorityItemDto)()),
                New RequestRestockDialog(restockSvc, Nothing, UserRole.InventoryClerk, False),
                New ManagerOverrideDialog("Authorize write-off"),
                New ConcurrencyConflictForm(),
                New SessionTimeoutWarningForm()
            }

            For Each dlg As Form In dialogs
                Using dlg
                    Assert.Equal(AutoScaleMode.Dpi, dlg.AutoScaleMode)
                    Assert.Equal(New SizeF(96.0F, 96.0F), dlg.AutoScaleDimensions)
                    Assert.True(dlg.ClientSize.Width <= 960, $"{dlg.Name} width {dlg.ClientSize.Width} > 960")
                    Assert.True(dlg.ClientSize.Height <= 640, $"{dlg.Name} height {dlg.ClientSize.Height} > 640")
                End Using
            Next
        End Sub

        <Fact>
        Public Sub ProductDetailDialog_BatchesGrid_LotColumnFitsStandardLotCodesWithoutOverflow()
            Dim detail As New ProductDetailDto() With {
                .Product = New Product() With {.Id = 11, .Sku = "SEED-001", .Name = "Hybrid Rice RC222", .CategoryName = "Seeds", .Unit = "kg", .RetailPrice = 1950D, .MinimumThreshold = 5},
                .CurrentStock = 12,
                .StockValue = 18000D,
                .StockBatches = New StockBatch() {
                    New StockBatch() With {
                        .Id = 4,
                        .QuantityReceived = 15,
                        .QuantityRemaining = 12,
                        .UnitCost = 1500D,
                        .ReceiptDate = New DateTime(2026, 12, 4, 2, 0, 0, DateTimeKind.Utc),
                        .ExpiryDate = New DateTime(2027, 2, 5, 0, 0, 0, DateTimeKind.Utc),
                        .SupplierLotNumber = "LOT-FF-2026-RC22",
                        .SourcePurchaseOrderId = 2,
                        .SourceApp = "VISTA.Procurement"
                    }
                },
                .ShrinkageHistory = Array.Empty(Of ShrinkageRecord)(),
                .RecentMovements = Array.Empty(Of StockMovementRowDto)()
            }

            Using dlg As New ProductDetailDialog(detail)
                Dim dgv As DataGridView = CType(dlg.Controls.Find("dgvBatches", True).First(), DataGridView)
                Dim colLot As DataGridViewColumn = dgv.Columns("colLotNumber")
                Assert.NotNull(colLot)
                Assert.True(colLot.Width >= 150, $"colLotNumber width {colLot.Width} < 150")

                Dim totalMinWidth As Integer = 0
                For Each col As DataGridViewColumn In dgv.Columns
                    totalMinWidth += If(col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, col.MinimumWidth, col.Width)
                Next
                Assert.True(totalMinWidth <= 860, $"dgvBatches total minimum width {totalMinWidth} > 860")
            End Using
        End Sub

        <Fact>
        Public Sub InventoryShellHelper_ShowToolsMenu_SurvivesKeyboardCloseAndDisposesWithAnchor()
            Dim cms As ContextMenuStrip = Nothing
            Using host As New Form()
                host.FormBorderStyle = FormBorderStyle.None
                host.ShowInTaskbar = False
                host.StartPosition = FormStartPosition.Manual
                host.Location = New Point(-10000, -10000)
                host.ClientSize = New Size(240, 120)

                Dim btn As New Button() With {.Name = "btnExportTools", .Text = "Tools"}
                host.Controls.Add(btn)
                host.Show()
                Application.DoEvents()

                InventoryShellHelper.ShowToolsMenu(btn, {("Export CSV", True, Sub()
                                                                              End Sub)})
                Application.DoEvents()

                cms = InventoryShellHelper.TryGetToolsMenu(btn)
                Assert.NotNull(cms)
                Assert.False(cms.IsDisposed)

                cms.Close(ToolStripDropDownCloseReason.Keyboard)
                Application.DoEvents()
                Assert.False(cms.IsDisposed)

                InventoryShellHelper.ShowToolsMenu(btn, {("Export PDF", True, Sub()
                                                                              End Sub)})
                Application.DoEvents()

                Assert.Same(cms, InventoryShellHelper.TryGetToolsMenu(btn))
                Assert.Equal(1, cms.Items.Count)
                Assert.Equal("Export PDF", cms.Items(0).Text)
            End Using

            Assert.True(cms.IsDisposed)
        End Sub

        <Fact>
        Public Sub InventoryShells_Use4TabsAndAttachNotificationBell()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            For Each frm As Form In New Form() {
                New InventoryMainForm("clerk", UserRole.InventoryClerk),
                New InventoryManagerShellForm("manager", UserRole.Manager),
                New InventoryOwnerShellForm("owner", UserRole.Owner)
            }
                Using frm
                    Dim pnlNav As Panel = DirectCast(frm.Controls.Find("pnlNavHost", True)(0), Panel)
                    Dim navFlow As FlowLayoutPanel = pnlNav.Controls.OfType(Of FlowLayoutPanel)().First()
                    Assert.Equal(4, navFlow.Controls.OfType(Of Button)().Count())
                    Assert.NotEmpty(GetAllControls(frm).OfType(Of NotificationBellControl)())
                End Using
            Next
        End Sub

        <Fact>
        Public Async Function ExpiryAndShrinkageCompositeControl_SwitchesSubTabs() As Task
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Using ctrl As New ExpiryAndShrinkageCompositeControl(Nothing, UserRole.Manager, True)
                Assert.True(ctrl.IsExpiryMonitorActive)
                Assert.NotEmpty(GetAllControls(ctrl).OfType(Of ExpiryMonitorControl)())
                Await ctrl.SelectSubTabAsync("Shrinkage Log")
                Assert.False(ctrl.IsExpiryMonitorActive)
                Assert.NotEmpty(GetAllControls(ctrl).OfType(Of ShrinkageControl)())
            End Using
        End Function

        Private Shared Iterator Function GetAllControls(root As Control) As IEnumerable(Of Control)
            For Each c As Control In root.Controls
                Yield c
                For Each child As Control In GetAllControls(c)
                    Yield child
                Next
            Next
        End Function

        <Fact>
        Public Async Function ProductManagementControl_RefreshDataAsync_DoesNotRecurseOnCategoryBinding() As Task
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim catStore As New StubCatalogStore() With {.ReturnSampleData = True}
            Dim catSvc As New ProductCatalogService(New StubTxRunner(), catStore, New StubOpsStore())

            Using host As New Form(), ctrl As New ProductManagementControl(catSvc, Nothing, UserRole.Manager)
                host.Controls.Add(ctrl)
                ctrl.CreateControl()
                host.CreateControl()
                ctrl.Visible = True

                Await ctrl.RefreshDataAsync()

                Assert.Equal(1, catStore.GetCategoriesCallCount)
                Assert.Equal(1, catStore.GetProductsCallCount)
            End Using
        End Function

        <Fact>
        Public Sub InventoryShellHelper_HighlightSegmentedButtons_UpdatesHoverAndDownColors()
            Using host As New FlowLayoutPanel()
                Dim buttons = InventoryShellHelper.BuildSegmentedBar(
                    host,
                    {("TabA", "btnSegA"), ("TabB", "btnSegB")},
                    Function(k) Task.CompletedTask)

                InventoryShellHelper.HighlightSegmentedButtons(buttons, "TabA")
                Assert.Equal(UiThemePalette.Primary, buttons("TabA").BackColor)
                Assert.Equal(Color.White, buttons("TabA").ForeColor)
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabA").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabA").FlatAppearance.MouseDownBackColor)
                Assert.Equal(UiThemePalette.Surface, buttons("TabB").BackColor)
                Assert.Equal(UiThemePalette.Text, buttons("TabB").ForeColor)
                Assert.Equal(UiThemePalette.SurfaceMuted, buttons("TabB").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.SelectionTint, buttons("TabB").FlatAppearance.MouseDownBackColor)

                InventoryShellHelper.HighlightSegmentedButtons(buttons, "TabB")
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabB").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabB").FlatAppearance.MouseDownBackColor)
                Assert.Equal(UiThemePalette.SurfaceMuted, buttons("TabA").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.SelectionTint, buttons("TabA").FlatAppearance.MouseDownBackColor)
            End Using
        End Sub

        <Fact>
        Public Sub StockAuditControl_FormatVariancePreview_AndRow1FitsWithin920PxWorstCase()
            Assert.Equal("Var: 0", StockAuditControl.FormatVariancePreview(0))
            Assert.Equal("+3 Surplus", StockAuditControl.FormatVariancePreview(3))
            Assert.Equal("-2 Shortage", StockAuditControl.FormatVariancePreview(-2))

            Using ctrl As New StockAuditControl(Nothing, Nothing, UserRole.InventoryClerk)
                ctrl.LoadPreviewSampleData(UserRole.InventoryClerk)

                Dim row1 As FlowLayoutPanel = Assert.Single(ctrl.Controls.Find("flpEntryRow1", True).OfType(Of FlowLayoutPanel)())
                Dim row2 As FlowLayoutPanel = Assert.Single(ctrl.Controls.Find("flpEntryRow2", True).OfType(Of FlowLayoutPanel)())
                Dim lblVar As Label = Assert.Single(ctrl.Controls.Find("lblVariancePreview", True).OfType(Of Label)())
                Dim lblHist As Label = Assert.Single(ctrl.Controls.Find("lblBatchHistoryStatus", True).OfType(Of Label)())
                Dim lblExp As Label = Assert.Single(ctrl.Controls.Find("lblExpectedVal", True).OfType(Of Label)())
                Dim nudCounted As NumericUpDown = Assert.Single(ctrl.Controls.Find("nudCounted", True).OfType(Of NumericUpDown)())
                Dim btnPost As Button = Assert.Single(ctrl.Controls.Find("btnPostCount", True).OfType(Of Button)())

                Assert.Contains(lblVar, row1.Controls.Cast(Of Control)())
                Assert.Contains(lblHist, row1.Controls.Cast(Of Control)())
                Assert.Same(btnPost, row2.Controls(row2.Controls.Count - 1))

                Assert.Equal("Var: 0", lblVar.Text)
                Assert.Equal(UiThemePalette.SuccessBg, lblVar.BackColor)
                Assert.Equal(UiThemePalette.SuccessText, lblVar.ForeColor)

                nudCounted.Value = 45
                Assert.Equal("+3 Surplus", lblVar.Text)
                Assert.Equal(UiThemePalette.InfoBg, lblVar.BackColor)
                Assert.Equal(UiThemePalette.InfoText, lblVar.ForeColor)

                nudCounted.Value = 40
                Assert.Equal("-2 Shortage", lblVar.Text)
                Assert.Equal(UiThemePalette.DangerBg, lblVar.BackColor)
                Assert.Equal(UiThemePalette.DangerText, lblVar.ForeColor)

                lblExp.Text = "99,999"
                lblVar.Text = "-999 Shortage"
                lblHist.Text = "Prior Cost: ₱99,999.99"
                ctrl.PerformLayout()
                Assert.True(row1.PreferredSize.Width <= 920, $"Worst-case Row 1 width {row1.PreferredSize.Width}px > 920px.")

                lblHist.Text = "No prior cost (enter)"
                ctrl.PerformLayout()
                Assert.True(row1.PreferredSize.Width <= 920, $"Worst-case Row 1 width (no prior) {row1.PreferredSize.Width}px > 920px.")
            End Using
        End Sub

        <Fact>
        Public Sub ProductEditorDialog_PlacesMarginInfoDirectlyBelowRetailPriceAndPreservesErrorHeadroom()
            Dim catSvc As New ProductCatalogService(New StubTxRunner(), New StubCatalogStore(), New StubOpsStore())
            Dim existing As New Product() With {
                .Id = 1,
                .Sku = "FERT-001",
                .Name = "Complete Fertilizer 14-14-14",
                .CategoryId = 1,
                .Unit = "bag",
                .DefaultVatTreatment = VatTreatment.Vatable,
                .RetailPrice = 1250D,
                .MinimumThreshold = 10,
                .IsActive = True
            }
            Using dlg As New ProductEditorDialog(catSvc, Nothing, {New ProductCategory() With {.Id = 1, .Name = "Fertilizers"}}, existing)
                Dim tlp As TableLayoutPanel = Assert.Single(dlg.Controls.Find("tlpRoot", True).OfType(Of TableLayoutPanel)())
                Dim nudPrice As Control = Assert.Single(dlg.Controls.Find("nudRetailPrice", True))
                Dim lblMargin As Label = Assert.Single(dlg.Controls.Find("lblMarginInfo", True).OfType(Of Label)())
                Dim lblErr As Label = Assert.Single(dlg.Controls.Find("lblError", True).OfType(Of Label)())

                Assert.Equal(tlp.GetRow(nudPrice) + 1, tlp.GetRow(lblMargin))
                Assert.Equal(tlp.GetColumn(nudPrice), tlp.GetColumn(lblMargin))
                Assert.Equal(1, tlp.GetColumnSpan(lblMargin))
                Assert.Equal(535, dlg.ClientSize.Height)

                Dim flpButtons As Control = Assert.Single(dlg.Controls.Find("flpButtons", True))

                lblMargin.Text = "Ex-VAT ₱1,116.07 | FIFO Cost ₱1,000.00 | Margin: ₱116.07"
                lblErr.Text = "A Price Change Reason is required when changing Retail Price."
                lblErr.Visible = True
                dlg.CreateControl()
                dlg.PerformLayout()

                Assert.True(lblErr.Bottom <= flpButtons.Top, $"Error label bottom ({lblErr.Bottom}px) overlaps buttons top ({flpButtons.Top}px).")
                Assert.True(flpButtons.Bottom + dlg.Padding.Bottom <= dlg.ClientSize.Height, $"Dialog buttons bottom ({flpButtons.Bottom + dlg.Padding.Bottom}px) exceeds ClientSize.Height {dlg.ClientSize.Height}px.")
            End Using
        End Sub

        Private NotInheritable Class StubTx
            Implements IInventoryTransaction

            Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
                Return ValueTask.CompletedTask
            End Function
        End Class

        Private NotInheritable Class StubTxRunner
            Implements IInventoryTransactionRunner

            Public Async Function RunInTransactionAsync(Of T)(work As Func(Of IInventoryTransaction, CancellationToken, Task(Of T)), Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IInventoryTransactionRunner.RunInTransactionAsync
                Return Await work(New StubTx(), ct)
            End Function

            Public Function RunInTransactionAsync(work As Func(Of IInventoryTransaction, CancellationToken, Task), Optional ct As CancellationToken = Nothing) As Task Implements IInventoryTransactionRunner.RunInTransactionAsync
                Return work(New StubTx(), ct)
            End Function
        End Class

        Private NotInheritable Class StubCatalogStore
            Implements IInventoryCatalogStore

            Public Property ReturnSampleData As Boolean
            Public Property GetCategoriesCallCount As Integer
            Public Property GetProductsCallCount As Integer

            Public Function GetCategoriesAsync(includeDeleted As Boolean, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductCategory)) Implements IInventoryCatalogStore.GetCategoriesAsync
                GetCategoriesCallCount += 1
                If ReturnSampleData Then
                    Dim cats As IReadOnlyList(Of ProductCategory) = New ProductCategory() {New ProductCategory() With {.Id = 1, .Name = "Fertilizers"}}
                    Return Task.FromResult(cats)
                End If
                Dim list As IReadOnlyList(Of ProductCategory) = Array.Empty(Of ProductCategory)()
                Return Task.FromResult(list)
            End Function
            Public Function GetCategoryByIdAsync(id As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of ProductCategory) Implements IInventoryCatalogStore.GetCategoryByIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function HasNonDeletedProductsInCategoryAsync(tx As IInventoryTransaction, categoryId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IInventoryCatalogStore.HasNonDeletedProductsInCategoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertCategoryAsync(tx As IInventoryTransaction, category As ProductCategory, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.InsertCategoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateCategoryAsync(tx As IInventoryTransaction, category As ProductCategory, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.UpdateCategoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function SoftDeleteCategoryAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.SoftDeleteCategoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function RestoreCategoryAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.RestoreCategoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetProductsAsync(includeDeleted As Boolean, Optional categoryId As Integer? = Nothing, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Product)) Implements IInventoryCatalogStore.GetProductsAsync
                GetProductsCallCount += 1
                If ReturnSampleData Then
                    Dim prods As IReadOnlyList(Of Product) = Array.Empty(Of Product)()
                    Return Task.FromResult(prods)
                End If
                Throw New NotImplementedException()
            End Function
            Public Function GetProductByIdAsync(id As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Product) Implements IInventoryCatalogStore.GetProductByIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function HasRemainingStockForProductAsync(tx As IInventoryTransaction, productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IInventoryCatalogStore.HasRemainingStockForProductAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertProductAsync(tx As IInventoryTransaction, product As Product, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.InsertProductAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpdateProductAsync(tx As IInventoryTransaction, product As Product, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.UpdateProductAsync
                Throw New NotImplementedException()
            End Function
            Public Function SoftDeleteProductAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.SoftDeleteProductAsync
                Throw New NotImplementedException()
            End Function
            Public Function RestoreProductAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.RestoreProductAsync
                Throw New NotImplementedException()
            End Function
            Public Function SyncExistingAlertConfigMinimumThresholdAsync(tx As IInventoryTransaction, productId As Integer, minimumThreshold As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IInventoryCatalogStore.SyncExistingAlertConfigMinimumThresholdAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertProductPriceHistoryAsync(tx As IInventoryTransaction, productId As Integer, oldPrice As Decimal, newPrice As Decimal, changedBy As String, authorizedBy As String, reason As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IInventoryCatalogStore.InsertProductPriceHistoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetPriceHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductPriceHistoryEntry)) Implements IInventoryCatalogStore.GetPriceHistoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetVatConfigurationAsync(Optional tx As IInventoryTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot) Implements IInventoryCatalogStore.GetVatConfigurationAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetAlertConfigByProductIdAsync(productId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of StockAlertConfig) Implements IInventoryCatalogStore.GetAlertConfigByProductIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function UpsertAlertConfigAsync(tx As IInventoryTransaction, productId As Integer, expiryAlertDays As Integer, isAlertEnabled As Boolean, initialMinimumThreshold As Integer, expectedConfigRowVersion As ULong?, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.UpsertAlertConfigAsync
                Throw New NotImplementedException()
            End Function
            Public Function IsActiveAuthorizerAsync(tx As IInventoryTransaction, username As String, Optional utcNow As DateTime? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IInventoryCatalogStore.IsActiveAuthorizerAsync
                Throw New NotImplementedException()
            End Function
        End Class

        Private NotInheritable Class StubOpsStore
            Implements IStockOperationsStore

            Public Property ThrowOnRead As Boolean

            Public Function IsManilaPeriodOpenAsync(tx As IInventoryTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IStockOperationsStore.IsManilaPeriodOpenAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetOpenManilaPeriodIdAsync(tx As IInventoryTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IStockOperationsStore.GetOpenManilaPeriodIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetExpectedAuditQuantityAsync(productId As Integer, manilaTodayStartUtc As DateTime, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.GetExpectedAuditQuantityAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetBatchesForProductAsync(productId As Integer, Optional includeZeroRemaining As Boolean = False, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional unexpiredCutoffUtc As DateTime? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockBatch)) Implements IStockOperationsStore.GetBatchesForProductAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetBatchByIdAsync(batchId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of StockBatch) Implements IStockOperationsStore.GetBatchByIdAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetLatestRecordedUnitCostAsync(productId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Decimal?) Implements IStockOperationsStore.GetLatestRecordedUnitCostAsync
                Throw New NotImplementedException()
            End Function
            Public Function DeductBatchQuantityAsync(tx As IInventoryTransaction, batchId As Integer, quantityToDeduct As Integer, glCostToDeduct As Decimal, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.DeductBatchQuantityAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertSurplusBatchAsync(tx As IInventoryTransaction, batch As StockBatch, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertSurplusBatchAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertJournalEntryAsync(tx As IInventoryTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertJournalEntryAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertStockMovementsAsync(tx As IInventoryTransaction, movements As IReadOnlyList(Of StockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task Implements IStockOperationsStore.InsertStockMovementsAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertShrinkageRecordAsync(tx As IInventoryTransaction, record As ShrinkageRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertShrinkageRecordAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertExpenseRecordAsync(tx As IInventoryTransaction, expense As ExpenseRecordInsertDto, Optional ct As CancellationToken = Nothing) As Task Implements IStockOperationsStore.InsertExpenseRecordAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetShrinkageHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ShrinkageRecord)) Implements IStockOperationsStore.GetShrinkageHistoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetTotalShrinkageValueAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IStockOperationsStore.GetTotalShrinkageValueAsync
                Throw New NotImplementedException()
            End Function
            Public Function InsertStockAuditRecordAsync(tx As IInventoryTransaction, audit As StockAuditRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertStockAuditRecordAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetAuditHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord)) Implements IStockOperationsStore.GetAuditHistoryAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetLatestAuditPerProductAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord)) Implements IStockOperationsStore.GetLatestAuditPerProductAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetExpiryCandidateBatchesAsync(cutoffEndUtc As DateTime, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpiryCandidateRow)) Implements IStockOperationsStore.GetExpiryCandidateBatchesAsync
                If ThrowOnRead Then Throw New InvalidOperationException("Simulated DB failure")
                Dim list As IReadOnlyList(Of ExpiryCandidateRow) = Array.Empty(Of ExpiryCandidateRow)()
                Return Task.FromResult(list)
            End Function
            Public Function InsertActivityLogAsync(tx As IInventoryTransaction, entry As VISTA.Shared.Security.ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IStockOperationsStore.InsertActivityLogAsync
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class StubAnalyticsStore
            Implements IInventoryAnalyticsStore

            Public Property ThrowOnRead As Boolean

            Public Function GetActiveDashboardSnapshotAsync(Optional ct As CancellationToken = Nothing) As Task(Of (Products As IReadOnlyList(Of Product), NonZeroBatches As IReadOnlyList(Of StockBatch), AlertConfigs As IReadOnlyDictionary(Of Integer, StockAlertConfig))) Implements IInventoryAnalyticsStore.GetActiveDashboardSnapshotAsync
                If ThrowOnRead Then Throw New InvalidOperationException("Simulated DB failure")
                Dim emptyProducts As IReadOnlyList(Of Product) = Array.Empty(Of Product)()
                Dim emptyBatches As IReadOnlyList(Of StockBatch) = Array.Empty(Of StockBatch)()
                Dim emptyConfigs As IReadOnlyDictionary(Of Integer, StockAlertConfig) = New Dictionary(Of Integer, StockAlertConfig)()
                Return Task.FromResult((emptyProducts, emptyBatches, emptyConfigs))
            End Function

            Public Function GetProductDetailDataAsync(productId As Integer, movementCutoffUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (Product As Product, Batches As IReadOnlyList(Of StockBatch), ShrinkageHistory As IReadOnlyList(Of ShrinkageRecord), RecentMovements As IReadOnlyList(Of StockMovementRowDto))) Implements IInventoryAnalyticsStore.GetProductDetailDataAsync
                Throw New NotImplementedException()
            End Function

            Public Function GetNetPosSalesByProductAsync(windowStartUtc As DateTime, windowEndUtcExclusive As DateTime, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IInventoryAnalyticsStore.GetNetPosSalesByProductAsync
                Dim dict As IReadOnlyDictionary(Of Integer, Integer) = New Dictionary(Of Integer, Integer)()
                Return Task.FromResult(dict)
            End Function

            Public Function GetTotalShrinkageValueAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IInventoryAnalyticsStore.GetTotalShrinkageValueAsync
                Return Task.FromResult(0D)
            End Function

            Public Function GetProductIdsWithShrinkageAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlySet(Of Integer)) Implements IInventoryAnalyticsStore.GetProductIdsWithShrinkageAsync
                Return Task.FromResult(Of IReadOnlySet(Of Integer))(New HashSet(Of Integer)())
            End Function
        End Class

        Private NotInheritable Class StubRestockStore
            Implements IRestockRequestStore

            Public Function InsertRestockRequestAsync(tx As IInventoryTransaction, request As RestockRequest, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IRestockRequestStore.InsertRestockRequestAsync
                Return Task.FromResult(1)
            End Function
            Public Function GetRestockRequestsAsync(Optional statusFilter As String = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest)) Implements IRestockRequestStore.GetRestockRequestsAsync
                Dim list As IReadOnlyList(Of RestockRequest) = Array.Empty(Of RestockRequest)()
                Return Task.FromResult(list)
            End Function
            Public Function GetOpenRestockRequestForProductAsync(tx As IInventoryTransaction, productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of RestockRequest) Implements IRestockRequestStore.GetOpenRestockRequestForProductAsync
                Return Task.FromResult(Of RestockRequest)(Nothing)
            End Function
            Public Function CancelRestockRequestAsync(tx As IInventoryTransaction, requestId As Integer, expectedRowVersion As ULong, username As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IRestockRequestStore.CancelRestockRequestAsync
                Return Task.FromResult(1)
            End Function
        End Class
    End Class
End Namespace
