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
        Public Sub ProcurementShellHelper_ShowToolsMenu_SurvivesKeyboardCloseAndDisposesWithAnchor()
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

                ProcurementShellHelper.ShowToolsMenu(btn, {("Export CSV", True, Sub()
                                                                                End Sub)})
                Application.DoEvents()

                cms = ProcurementShellHelper.TryGetToolsMenu(btn)
                Assert.NotNull(cms)
                Assert.False(cms.IsDisposed)

                cms.Close(ToolStripDropDownCloseReason.Keyboard)
                Application.DoEvents()
                Assert.False(cms.IsDisposed)

                ProcurementShellHelper.ShowToolsMenu(btn, {("Export PDF", True, Sub()
                                                                                End Sub)})
                Application.DoEvents()

                Assert.Same(cms, ProcurementShellHelper.TryGetToolsMenu(btn))
                Assert.Equal(1, cms.Items.Count)
                Assert.Equal("Export PDF", cms.Items(0).Text)
            End Using

            Assert.True(cms.IsDisposed)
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
                Assert.Equal(3, dgv.Rows.Count)

                Dim clickSort = GetType(PurchaseOrderListControl).GetMethod("dgvOrders_ColumnHeaderMouseClick", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                Dim getSelected = GetType(PurchaseOrderListControl).GetMethod("GetSelectedOrder", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                Assert.NotNull(clickSort)
                Assert.NotNull(getSelected)

                ' Ascending: PO-2026-0003 (-2d), PO-2026-0002 (+3d), PO-2026-0001 (Nothing last)
                clickSort.Invoke(ctrl, New Object() {dgv, New DataGridViewCellMouseEventArgs(colExpected.Index, -1, 0, 0, New MouseEventArgs(MouseButtons.Left, 1, 0, 0, 0))})
                Assert.Equal(SortOrder.Ascending, colExpected.HeaderCell.SortGlyphDirection)
                Assert.Equal("PO-2026-0003", Convert.ToString(dgv.Rows(0).Cells("colOrderNum").Value))
                Assert.Equal("PO-2026-0002", Convert.ToString(dgv.Rows(1).Cells("colOrderNum").Value))
                Assert.Equal("PO-2026-0001", Convert.ToString(dgv.Rows(2).Cells("colOrderNum").Value))

                ' Descending: PO-2026-0002 (+3d), PO-2026-0003 (-2d), PO-2026-0001 (Nothing still last)
                clickSort.Invoke(ctrl, New Object() {dgv, New DataGridViewCellMouseEventArgs(colExpected.Index, -1, 0, 0, New MouseEventArgs(MouseButtons.Left, 1, 0, 0, 0))})
                Assert.Equal(SortOrder.Descending, colExpected.HeaderCell.SortGlyphDirection)
                Assert.Equal("PO-2026-0002", Convert.ToString(dgv.Rows(0).Cells("colOrderNum").Value))
                Assert.Equal("PO-2026-0003", Convert.ToString(dgv.Rows(1).Cells("colOrderNum").Value))
                Assert.Equal("PO-2026-0001", Convert.ToString(dgv.Rows(2).Cells("colOrderNum").Value))

                ' Supplier filter + GetSelectedOrder() alignment
                Dim cboSup As ComboBox = DirectCast(ctrl.Controls.Find("cboSupplier", True)(0), ComboBox)
                Dim farmFreshIdx As Integer = -1
                For idx As Integer = 0 To cboSup.Items.Count - 1
                    If String.Equals(cboSup.Items(idx).ToString(), "FarmFresh Seeds Corp.", StringComparison.Ordinal) Then
                        farmFreshIdx = idx
                        Exit For
                    End If
                Next
                Assert.True(farmFreshIdx > 0)
                cboSup.SelectedIndex = farmFreshIdx
                Assert.Equal(1, dgv.Rows.Count)
                dgv.CurrentCell = dgv.Rows(0).Cells(0)
                Dim selectedPo = DirectCast(getSelected.Invoke(ctrl, Nothing), Domain.PurchaseOrder)
                Assert.NotNull(selectedPo)
                Assert.Equal("PO-2026-0002", selectedPo.OrderNumber)
            End Using

            ' Owner shell redirects "Receiving" and "Goods Receiving" notifications to "Purchase Orders"
            SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.PUR_VIEW})
            Using ownerFrm As New ProcurementOwnerShellForm("owner", UserRole.Owner)
                Dim bell = ownerFrm.Controls.Find("NotificationBellControl", True).OfType(Of NotificationBellControl)().FirstOrDefault()
                If bell IsNot Nothing Then
                    Dim onClickField = GetType(NotificationBellControl).GetField("_onItemClicked", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    Dim handler = TryCast(onClickField?.GetValue(bell), Action(Of NotificationItemDto))
                    If handler IsNot Nothing Then
                        handler.Invoke(New NotificationItemDto() With {.Title = "Pending", .TargetTabKey = "Goods Receiving"})
                        Dim lblTitle = DirectCast(ownerFrm.Controls.Find("lblHeaderTitle", True)(0), Label)
                        Assert.Contains("Purchase Orders", lblTitle.Text, StringComparison.Ordinal)
                    End If
                End If
            End Using
        End Sub

        <Fact>
        Public Sub Wave1Dialogs_UseDpiAutoScaleWithinBudgetAndHaveNoVendorLabels()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim poSvc As New PurchaseOrderService(New StubTxRunner(), New StubIntakeStore(), New StubCatalogStore())
            Dim vendorSvc As New VendorService(New StubTxRunner(), New StubCatalogStore())
            Dim vpSvc As New VendorProductService(New StubTxRunner(), New StubCatalogStore())
            Dim recSvc As New GoodsReceivingService(New StubTxRunner(), New StubIntakeStore(), New StubCatalogStore())
            Dim reorderSvc As New ReorderService(New StubTxRunner(), New StubReorderStore(), New StubCatalogStore(), New StubIntakeStore())
            Dim rtvSvc As New VendorReturnService(New StubTxRunner(), New StubIntakeStore(), New StubVendorReturnStore())

            Dim samplePo As New PurchaseOrder() With {
                .Id = 1,
                .OrderNumber = "PO-2026-0001",
                .VendorId = 1,
                .VendorName = "AgriVet Supply",
                .Status = PurchaseOrderStatus.Submitted,
                .TotalAmount = 1000D,
                .RowVersion = 1UL
            }
            Dim sampleVendors As IReadOnlyList(Of Vendor) = New List(Of Vendor) From {
                New Vendor() With {.Id = 1, .Name = "AgriVet Supply", .IsDeleted = False}
            }

            Dim dialogs As Form() = {
                New CancelPurchaseOrderDialog(poSvc, samplePo),
                New ReorderToPoDialog(reorderSvc, vpSvc, sampleVendors, Array.Empty(Of ReorderSuggestion)(), Array.Empty(Of RestockRequest)()),
                New VendorReturnDialog(rtvSvc, samplePo),
                New VendorReturnHistoryDialog(rtvSvc, vendorSvc, recSvc, UserRole.Manager)
            }

            For Each dlg As Form In dialogs
                Using dlg
                    Assert.Equal(AutoScaleMode.Dpi, dlg.AutoScaleMode)
                    Assert.Equal(New SizeF(96.0F, 96.0F), dlg.AutoScaleDimensions)
                    Assert.True(dlg.ClientSize.Width <= 960, $"{dlg.Name} width {dlg.ClientSize.Width} > 960")
                    Assert.True(dlg.ClientSize.Height <= 640, $"{dlg.Name} height {dlg.ClientSize.Height} > 640")

                    Dim stack As New Stack(Of Control)()
                    stack.Push(dlg)
                    While stack.Count > 0
                        Dim c As Control = stack.Pop()
                        If TypeOf c Is Label OrElse TypeOf c Is Button OrElse TypeOf c Is CheckBox OrElse TypeOf c Is GroupBox Then
                            Assert.DoesNotContain("Vendor", c.Text, StringComparison.Ordinal)
                        End If
                        Dim dgv As DataGridView = TryCast(c, DataGridView)
                        If dgv IsNot Nothing Then
                            For Each col As DataGridViewColumn In dgv.Columns
                                Assert.DoesNotContain("Vendor", col.HeaderText, StringComparison.Ordinal)
                            Next
                        End If
                        For Each child As Control In c.Controls
                            stack.Push(child)
                        Next
                    End While
                End Using
            Next
        End Sub

        <Fact>
        Public Sub AllSevenProcurementControls_HaveNoRefreshButtonAndNoVisibleVendorLabels()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Dim controls As New List(Of UserControl) From {
                New PurchasingDashboardControl(),
                New PurchaseOrderListControl(),
                New GoodsReceivingControl(),
                New AccountsPayableControl(),
                New VendorDirectoryControl(),
                New VendorCatalogControl(),
                New ReorderSuggestionsControl()
            }
            Try
                For Each ctrl As UserControl In controls
                    ctrl.CreateControl()
                    ctrl.PerformLayout()
                    Assert.Empty(ctrl.Controls.Find("btnRefresh", True))
                    Dim stack As New Stack(Of Control)()
                    stack.Push(ctrl)
                    While stack.Count > 0
                        Dim c As Control = stack.Pop()
                        If TypeOf c Is Label OrElse TypeOf c Is Button OrElse TypeOf c Is CheckBox OrElse TypeOf c Is GroupBox Then
                            Assert.DoesNotContain("Vendor", c.Text, StringComparison.Ordinal)
                        End If
                        Dim dgv As DataGridView = TryCast(c, DataGridView)
                        If dgv IsNot Nothing Then
                            For Each col As DataGridViewColumn In dgv.Columns
                                Assert.DoesNotContain("Vendor", col.HeaderText, StringComparison.Ordinal)
                            Next
                        End If
                        For Each child As Control In c.Controls
                            stack.Push(child)
                        Next
                    End While
                Next
            Finally
                For Each ctrl As UserControl In controls
                    ctrl.Dispose()
                Next
            End Try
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

        <Fact>
        Public Sub GoodsReceivingControl_ComputesTotalsMatchingVatCalculatorAndRebalancesFillWeights()
            Dim vatCfg As New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = 0.1200D}
            Dim vatable = GoodsReceivingControl.ComputeLineAmounts(10, 1050D, VatTreatment.Vatable, vatCfg)
            Assert.Equal(9375.00D, vatable.ExVat)
            Assert.Equal(1125.00D, vatable.Vat)
            Assert.Equal(10500.00D, vatable.Gross)

            Dim rounded = GoodsReceivingControl.ComputeLineAmounts(1, 100.00025D, VatTreatment.Exempt, vatCfg)
            Assert.Equal(100.00D, rounded.ExVat)
            Assert.Equal(0.00D, rounded.Vat)
            Assert.Equal(100.00D, rounded.Gross)

            Dim nonVat = GoodsReceivingControl.ComputeLineAmounts(2, 500D, VatTreatment.Vatable, New VatConfigSnapshot() With {.IsVatRegistered = False, .VatRate = 0.1200D})
            Assert.Equal(1000.00D, nonVat.ExVat)
            Assert.Equal(0.00D, nonVat.Vat)
            Assert.Equal(1000.00D, nonVat.Gross)

            Dim zeroQty = GoodsReceivingControl.ComputeLineAmounts(0, 500D, VatTreatment.Vatable, vatCfg)
            Assert.Equal((0D, 0D, 0D), zeroQty)

            SessionContext.InitializeSession(1, "p_clerk", UserRole.ProcurementClerk, PermissionCodes.AllCodes)
            Using ctrl As New GoodsReceivingControl()
                ctrl.LoadPreviewSampleData(UserRole.ProcurementClerk)
                Dim lblExVat As Label = DirectCast(ctrl.Controls.Find("lblExVatValue", True)(0), Label)
                Dim lblVat As Label = DirectCast(ctrl.Controls.Find("lblVatValue", True)(0), Label)
                Dim lblGross As Label = DirectCast(ctrl.Controls.Find("lblGrossValue", True)(0), Label)
                Dim grid As DataGridView = DirectCast(ctrl.Controls.Find("dgvIntake", True)(0), DataGridView)

                Assert.Equal("₱17,375.00", lblExVat.Text)
                Assert.Equal("₱1,125.00", lblVat.Text)
                Assert.Equal("₱18,500.00", lblGross.Text)
                Assert.Equal(53.0F, grid.Columns("colProduct").FillWeight)
                Assert.Equal(47.0F, grid.Columns("colDiscrepancy").FillWeight)
            End Using
        End Sub

        <Fact>
        Public Sub ReorderSuggestionsControl_NonPendingRows_UseMutedReadOnlyActionCells()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Using ctrl As New ReorderSuggestionsControl()
                ctrl.LoadPreviewSampleData(UserRole.Manager)
                Dim grid As DataGridView = DirectCast(ctrl.Controls.Find("dgvSuggestions", True)(0), DataGridView)

                Assert.IsType(Of DataGridViewButtonCell)(grid.Rows(0).Cells("colAccept"))
                Assert.IsType(Of DataGridViewButtonCell)(grid.Rows(0).Cells("colDismiss"))

                For Each colName As String In {"colAccept", "colDismiss"}
                    Dim cell = Assert.IsType(Of DataGridViewTextBoxCell)(grid.Rows(1).Cells(colName))
                    Assert.True(cell.ReadOnly)
                    Assert.Equal("—", Convert.ToString(cell.Value))
                Next
            End Using
        End Sub

        <Fact>
        Public Sub ProcurementShellHelper_HighlightSegmentedButtons_UpdatesHoverAndDownColors()
            Using host As New FlowLayoutPanel()
                Dim buttons = ProcurementShellHelper.BuildSegmentedBar(
                    host,
                    {("TabA", "btnSegA"), ("TabB", "btnSegB")},
                    Function(k) Task.CompletedTask)

                ProcurementShellHelper.HighlightSegmentedButtons(buttons, "TabA")
                Assert.Equal(UiThemePalette.Primary, buttons("TabA").BackColor)
                Assert.Equal(Color.White, buttons("TabA").ForeColor)
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabA").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabA").FlatAppearance.MouseDownBackColor)
                Assert.Equal(UiThemePalette.Surface, buttons("TabB").BackColor)
                Assert.Equal(UiThemePalette.Text, buttons("TabB").ForeColor)
                Assert.Equal(UiThemePalette.SurfaceMuted, buttons("TabB").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.SelectionTint, buttons("TabB").FlatAppearance.MouseDownBackColor)

                ProcurementShellHelper.HighlightSegmentedButtons(buttons, "TabB")
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabB").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabB").FlatAppearance.MouseDownBackColor)
                Assert.Equal(UiThemePalette.SurfaceMuted, buttons("TabA").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.SelectionTint, buttons("TabA").FlatAppearance.MouseDownBackColor)
            End Using
        End Sub

        <Fact>
        Public Sub VendorCatalogControl_ArchiveButtonMatchesColumnHeader()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Using ctrl As New VendorCatalogControl()
                ctrl.LoadPreviewSampleData(UserRole.Manager)
                Dim dgv As DataGridView = Assert.Single(ctrl.Controls.Find("dgvCatalog", True).OfType(Of DataGridView)())
                Assert.Equal("Archive", dgv.Columns("colRemove").HeaderText)
                Assert.True(dgv.Rows.Count >= 1)
                Assert.Equal("Archive", Convert.ToString(dgv.Rows(0).Cells("colRemove").Value))
            End Using
        End Sub

        <Fact>
        Public Sub VendorEditorDialog_StacksTaxIdAboveSeparateLeadAndTermsRows()
            Dim vendorSvc As New VendorService(New StubTxRunner(), New StubCatalogStore())
            Using dlg As New VendorEditorDialog(vendorSvc)
                Dim tlp As TableLayoutPanel = Assert.Single(dlg.Controls.Find("tlpFields", True).OfType(Of TableLayoutPanel)())
                Dim lblTaxId As Control = Assert.Single(dlg.Controls.Find("lblTaxId", True))
                Dim lblLead As Control = Assert.Single(dlg.Controls.Find("lblLeadTime", True))
                Dim lblTerms As Control = Assert.Single(dlg.Controls.Find("lblPaymentTerms", True))

                Dim taxRow As Integer = tlp.GetRow(lblTaxId)
                Dim leadRow As Integer = tlp.GetRow(lblLead)
                Dim termsRow As Integer = tlp.GetRow(lblTerms)

                Assert.True(taxRow < leadRow, $"Expected TIN row ({taxRow}) before Lead Time row ({leadRow}).")
                Assert.True(leadRow < termsRow, $"Expected Lead Time row ({leadRow}) before Payment Terms row ({termsRow}).")
                Assert.NotEqual(leadRow, termsRow)
            End Using
        End Sub

        <Fact>
        Public Sub VendorDirectoryControl_ShowsTermsColumnWithin940PxWidthBudget()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Using ctrl As New VendorDirectoryControl()
                ctrl.LoadPreviewSampleData(UserRole.Manager)
                Dim dgv As DataGridView = Assert.Single(ctrl.Controls.Find("dgvVendors", True).OfType(Of DataGridView)())

                Dim leadCol As DataGridViewColumn = dgv.Columns("colLead")
                Dim termsCol As DataGridViewColumn = dgv.Columns("colTerms")
                Assert.NotNull(termsCol)
                Assert.Equal("Terms (d)", termsCol.HeaderText)
                Assert.Equal(leadCol.Index + 1, termsCol.Index)
                Assert.Equal(DataGridViewContentAlignment.MiddleRight, termsCol.DefaultCellStyle.Alignment)
                Assert.Equal(DataGridViewContentAlignment.MiddleRight, termsCol.HeaderCell.Style.Alignment)

                Assert.Equal(3, dgv.Rows.Count)
                Assert.Equal(30, Convert.ToInt32(dgv.Rows(0).Cells("colTerms").Value))
                Assert.Equal(15, Convert.ToInt32(dgv.Rows(1).Cells("colTerms").Value))
                Assert.Equal(45, Convert.ToInt32(dgv.Rows(2).Cells("colTerms").Value))

                Dim totalMinWidth As Integer = 0
                For Each col As DataGridViewColumn In dgv.Columns
                    totalMinWidth += If(col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, col.MinimumWidth, col.Width)
                Next
                Assert.True(totalMinWidth <= 940, $"Total min-width {totalMinWidth}px exceeds 940px budget.")
            End Using
        End Sub

        <Fact>
        Public Sub AddCatalogProductDialog_ShowsCurrencyLabelAndSkuDisplayLabel()
            Dim dtoNormal As New ProductLookupDto() With {.Id = 1, .Sku = "  FERT-001 ", .Name = " Complete Fertilizer 14-14-14 "}
            Assert.Equal("FERT-001 — Complete Fertilizer 14-14-14", dtoNormal.DisplayLabel)

            Dim dtoBlankSku As New ProductLookupDto() With {.Id = 2, .Sku = "   ", .Name = "Urea 46-0-0"}
            Assert.Equal("Urea 46-0-0", dtoBlankSku.DisplayLabel)

            Dim products As IReadOnlyList(Of ProductLookupDto) = New ProductLookupDto() {
                New ProductLookupDto() With {.Id = 1, .Sku = "FERT-001", .Name = "Complete Fertilizer 14-14-14"},
                New ProductLookupDto() With {.Id = 2, .Sku = "SEED-001", .Name = "Hybrid Rice RC222"}
            }
            Dim vpSvc As New VendorProductService(New StubTxRunner(), New StubCatalogStore())

            Using dlg As New AddCatalogProductDialog(vpSvc, 1, "AgriChem Supplies", products)
                Dim lblCost As Control = Assert.Single(dlg.Controls.Find("lblUnitCost", True))
                Assert.Equal("Last Unit Cost (₱) *", lblCost.Text)

                Dim lst As ListBox = Assert.Single(dlg.Controls.Find("lstProducts", True).OfType(Of ListBox)())
                Dim txtSearch As TextBox = Assert.Single(dlg.Controls.Find("txtSearch", True).OfType(Of TextBox)())

                Assert.Equal(2, lst.Items.Count)
                Assert.Equal("FERT-001 — Complete Fertilizer 14-14-14", lst.GetItemText(lst.Items(0)))

                txtSearch.Text = "SEED-001"
                Assert.Single(lst.Items)
                Dim bySku As ProductLookupDto = Assert.IsType(Of ProductLookupDto)(lst.SelectedItem)
                Assert.Equal(2, bySku.Id)

                txtSearch.Text = "Fertilizer"
                Assert.Single(lst.Items)
                Dim byName As ProductLookupDto = Assert.IsType(Of ProductLookupDto)(lst.SelectedItem)
                Assert.Equal(1, byName.Id)
            End Using
        End Sub

        <Fact>
        Public Sub RecordPaymentDialog_PaymentAmountUsesThousandsSeparator()
            Dim apSvc As New AccountsPayableService(New StubTxRunner(), New StubIntakeStore())
            Dim entry As New AccountsPayableEntry() With {
                .Id = 1,
                .VendorId = 1,
                .VendorName = "AgriChem Supplies",
                .InvoiceNumber = "GR-2026-0001",
                .OrderNumber = "PO-2026-0001",
                .TotalAmount = 19200D,
                .Balance = 19200D,
                .RowVersion = 1UL
            }
            Using dlg As New RecordPaymentDialog(apSvc, entry)
                Dim nud As NumericUpDown = Assert.Single(dlg.Controls.Find("nudAmount", True).OfType(Of NumericUpDown)())
                Assert.True(nud.ThousandsSeparator)
                Assert.Equal(19200D, nud.Value)
            End Using
        End Sub

        <Fact>
        Public Sub ReorderToPoDialog_DistinguishesEditableAndReadOnlyColumnsWithoutChangingHeaders()
            Dim reorderSvc As New ReorderService(New StubTxRunner(), New StubReorderStore(), New StubCatalogStore(), New StubIntakeStore())
            Dim vpSvc As New VendorProductService(New StubTxRunner(), New StubCatalogStore())
            Dim vendors As IReadOnlyList(Of Vendor) = New Vendor() {New Vendor() With {.Id = 1, .Name = "AgriChem Supplies"}}

            Using dlg As New ReorderToPoDialog(reorderSvc, vpSvc, vendors)
                Dim dgv As DataGridView = Assert.Single(dlg.Controls.Find("dgvLines", True).OfType(Of DataGridView)())
                Assert.True(dgv.AlternatingRowsDefaultCellStyle.BackColor.IsEmpty)
                Assert.Equal("Order Qty", dgv.Columns("colQty").HeaderText)
                Assert.Equal("Unit Cost", dgv.Columns("colCost").HeaderText)

                For Each colName As String In {"colQty", "colCost"}
                    Dim col As DataGridViewColumn = dgv.Columns(colName)
                    Assert.False(col.ReadOnly)
                    Assert.Equal(UiThemePalette.Surface, col.DefaultCellStyle.BackColor)
                    Assert.Equal(UiThemePalette.Text, col.DefaultCellStyle.ForeColor)
                    Assert.Equal(UiThemePalette.HeaderFont, col.DefaultCellStyle.Font)
                Next

                For Each colName As String In {"colProduct", "colSource", "colStock", "colOnOrder", "colVelocity", "colRop", "colLineTotal"}
                    Dim col As DataGridViewColumn = dgv.Columns(colName)
                    Assert.True(col.ReadOnly)
                    Assert.Equal(UiThemePalette.SurfaceMuted, col.DefaultCellStyle.BackColor)
                    Assert.Equal(UiThemePalette.Muted, col.DefaultCellStyle.ForeColor)
                Next
            End Using
        End Sub

        <Fact>
        Public Sub VendorReturnDialog_DistinguishesEditableReturnQtyWithoutChangingHeaders()
            Dim rtvSvc As New VendorReturnService(New StubTxRunner(), New StubIntakeStore(), New StubVendorReturnStore())
            Dim po As New PurchaseOrder() With {.Id = 1, .OrderNumber = "PO-2026-0001", .VendorId = 1, .VendorName = "AgriChem Supplies"}

            Using dlg As New VendorReturnDialog(rtvSvc, po)
                Dim dgv As DataGridView = Assert.Single(dlg.Controls.Find("dgvLines", True).OfType(Of DataGridView)())
                Assert.True(dgv.AlternatingRowsDefaultCellStyle.BackColor.IsEmpty)
                Assert.Equal("Return Qty", dgv.Columns("colReturnQty").HeaderText)

                Dim retCol As DataGridViewColumn = dgv.Columns("colReturnQty")
                Assert.False(retCol.ReadOnly)
                Assert.Equal(UiThemePalette.Surface, retCol.DefaultCellStyle.BackColor)
                Assert.Equal(UiThemePalette.Text, retCol.DefaultCellStyle.ForeColor)
                Assert.Equal(UiThemePalette.HeaderFont, retCol.DefaultCellStyle.Font)

                For Each colName As String In {"colProduct", "colReceived", "colPrior", "colAvail", "colUnitCost", "colReturnTotal"}
                    Dim col As DataGridViewColumn = dgv.Columns(colName)
                    Assert.True(col.ReadOnly)
                    Assert.Equal(UiThemePalette.SurfaceMuted, col.DefaultCellStyle.BackColor)
                    Assert.Equal(UiThemePalette.Muted, col.DefaultCellStyle.ForeColor)
                Next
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
            Public Function CancelSubmittedPurchaseOrderAsync(tx As IPurchasingTransaction, poId As Integer, expectedRowVersion As ULong, cancelledBy As String, cancelledAtUtc As DateTime, reason As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.CancelSubmittedPurchaseOrderAsync
                Throw New NotImplementedException()
            End Function
            Public Function HasGoodsReceiptsForPoAsync(tx As IPurchasingTransaction, poId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.HasGoodsReceiptsForPoAsync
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

        Private NotInheritable Class StubReorderStore
            Implements IReorderStore

            Public Function ExecuteUnderReorderLockAsync(Of T)(lockName As String, timeoutSeconds As Integer, work As Func(Of CancellationToken, Task(Of T)), Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IReorderStore.ExecuteUnderReorderLockAsync
                Throw New NotImplementedException()
            End Function
            Public Function GetCurrentStockLevelsAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CurrentStockDto)) Implements IReorderStore.GetCurrentStockLevelsAsync
                Return Task.FromResult(Of IReadOnlyList(Of CurrentStockDto))(Array.Empty(Of CurrentStockDto)())
            End Function
            Public Function GetAllReorderConfigsByProductAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ReorderConfig)) Implements IReorderStore.GetAllReorderConfigsByProductAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, ReorderConfig))(New Dictionary(Of Integer, ReorderConfig)())
            End Function
            Public Function GetConfigurationGridRowsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderConfig)) Implements IReorderStore.GetConfigurationGridRowsAsync
                Return Task.FromResult(Of IReadOnlyList(Of ReorderConfig))(Array.Empty(Of ReorderConfig)())
            End Function
            Public Function GetActiveCatalogVendorOptionsAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, IReadOnlyList(Of CatalogVendorOptionDto))) Implements IReorderStore.GetActiveCatalogVendorOptionsAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, IReadOnlyList(Of CatalogVendorOptionDto)))(New Dictionary(Of Integer, IReadOnlyList(Of CatalogVendorOptionDto))())
            End Function
            Public Function GetLatestSuggestionsByProductAsync(tx As IPurchasingTransaction, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ReorderSuggestion)) Implements IReorderStore.GetLatestSuggestionsByProductAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, ReorderSuggestion))(New Dictionary(Of Integer, ReorderSuggestion)())
            End Function
            Public Function GetOpenConvertedPoIdsAsync(tx As IPurchasingTransaction, poIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlySet(Of Integer)) Implements IReorderStore.GetOpenConvertedPoIdsAsync
                Return Task.FromResult(Of IReadOnlySet(Of Integer))(New HashSet(Of Integer)())
            End Function
            Public Function GetSuggestionsAsync(Optional statusFilter As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderSuggestion)) Implements IReorderStore.GetSuggestionsAsync
                Return Task.FromResult(Of IReadOnlyList(Of ReorderSuggestion))(Array.Empty(Of ReorderSuggestion)())
            End Function
            Public Function GetSuggestionByIdForUpdateAsync(tx As IPurchasingTransaction, suggestionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of ReorderSuggestion) Implements IReorderStore.GetSuggestionByIdForUpdateAsync
                Return Task.FromResult(Of ReorderSuggestion)(Nothing)
            End Function
            Public Function InsertSuggestionsAsync(tx As IPurchasingTransaction, suggestions As IReadOnlyList(Of ReorderSuggestion), Optional ct As CancellationToken = Nothing) As Task Implements IReorderStore.InsertSuggestionsAsync
                Return Task.CompletedTask
            End Function
            Public Function MarkSuggestionAcceptedAsync(tx As IPurchasingTransaction, suggestionId As Integer, convertedPoId As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkSuggestionAcceptedAsync
                Return Task.FromResult(1)
            End Function
            Public Function MarkSuggestionDismissedAsync(tx As IPurchasingTransaction, suggestionId As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkSuggestionDismissedAsync
                Return Task.FromResult(1)
            End Function
            Public Function UpsertReorderConfigAsync(tx As IPurchasingTransaction, config As ReorderConfig, expectedRowVersion As ULong?, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.UpsertReorderConfigAsync
                Return Task.FromResult(1)
            End Function
            Public Function SyncProductMinimumThresholdAsync(tx As IPurchasingTransaction, productId As Integer, minimumThreshold As Integer, modifiedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IReorderStore.SyncProductMinimumThresholdAsync
                Return Task.CompletedTask
            End Function
            Public Function GetNetPosSales30DaysAsync(windowStartUtc As DateTime, windowEndUtcExclusive As DateTime, Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IReorderStore.GetNetPosSales30DaysAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, Integer))(New Dictionary(Of Integer, Integer)())
            End Function
            Public Function GetOnOrderQuantitiesByProductAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IReorderStore.GetOnOrderQuantitiesByProductAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, Integer))(New Dictionary(Of Integer, Integer)())
            End Function
            Public Function GetExpiringStockByProductAsync(manilaTodayStartUtc As DateTime, Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of (ProductId As Integer, QuantityRemaining As Integer, ExpiryDate As DateTime))) Implements IReorderStore.GetExpiringStockByProductAsync
                Return Task.FromResult(Of IReadOnlyList(Of (ProductId As Integer, QuantityRemaining As Integer, ExpiryDate As DateTime)))(Array.Empty(Of (ProductId As Integer, QuantityRemaining As Integer, ExpiryDate As DateTime))())
            End Function
            Public Function GetRestockRequestsAsync(Optional statusFilter As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest)) Implements IReorderStore.GetRestockRequestsAsync
                Return Task.FromResult(Of IReadOnlyList(Of RestockRequest))(Array.Empty(Of RestockRequest)())
            End Function
            Public Function GetRestockRequestsByIdsForUpdateAsync(tx As IPurchasingTransaction, requestIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest)) Implements IReorderStore.GetRestockRequestsByIdsForUpdateAsync
                Return Task.FromResult(Of IReadOnlyList(Of RestockRequest))(Array.Empty(Of RestockRequest)())
            End Function
            Public Function MarkRestockRequestsConvertedAsync(tx As IPurchasingTransaction, requestIds As IReadOnlyList(Of Integer), convertedPoId As Integer, reviewedBy As String, utcNow As DateTime, reviewNotes As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkRestockRequestsConvertedAsync
                Return Task.FromResult(0)
            End Function
            Public Function DismissRestockRequestAsync(tx As IPurchasingTransaction, requestId As Integer, expectedRowVersion As ULong, reviewedBy As String, utcNow As DateTime, reviewNotes As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.DismissRestockRequestAsync
                Return Task.FromResult(1)
            End Function
            Public Function GetSuggestionsByIdsForUpdateAsync(tx As IPurchasingTransaction, suggestionIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderSuggestion)) Implements IReorderStore.GetSuggestionsByIdsForUpdateAsync
                Return Task.FromResult(Of IReadOnlyList(Of ReorderSuggestion))(Array.Empty(Of ReorderSuggestion)())
            End Function
            Public Function MarkSuggestionsAcceptedAsync(tx As IPurchasingTransaction, suggestionIds As IReadOnlyList(Of Integer), convertedPoId As Integer, modifiedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkSuggestionsAcceptedAsync
                Return Task.FromResult(0)
            End Function
        End Class

        Private NotInheritable Class StubVendorReturnStore
            Implements IVendorReturnStore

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
                Return Task.FromResult(Of GoodsReceipt)(Nothing)
            End Function
            Public Function GetAccountsPayableForUpdateByPoAsync(tx As IPurchasingTransaction, poId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of AccountsPayableEntry) Implements IVendorReturnStore.GetAccountsPayableForUpdateByPoAsync
                Return Task.FromResult(Of AccountsPayableEntry)(Nothing)
            End Function
            Public Function GetStockBatchesForUpdateAsync(tx As IPurchasingTransaction, sortedBatchIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, (Id As Integer, ProductId As Integer, QuantityRemaining As Integer, RemainingGlCost As Decimal, RowVersion As ULong))) Implements IVendorReturnStore.GetStockBatchesForUpdateAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, (Id As Integer, ProductId As Integer, QuantityRemaining As Integer, RemainingGlCost As Decimal, RowVersion As ULong)))(New Dictionary(Of Integer, (Id As Integer, ProductId As Integer, QuantityRemaining As Integer, RemainingGlCost As Decimal, RowVersion As ULong))())
            End Function
            Public Function GetPriorReturnedByReceiptLineIdsAsync(tx As IPurchasingTransaction, sortedReceiptLineIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IVendorReturnStore.GetPriorReturnedByReceiptLineIdsAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, Integer))(New Dictionary(Of Integer, Integer)())
            End Function
            Public Function DeductStockBatchAsync(tx As IPurchasingTransaction, batchId As Integer, newQuantityRemaining As Integer, newRemainingGlCost As Decimal, expectedRowVersion As ULong, modifiedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorReturnStore.DeductStockBatchAsync
                Return Task.FromResult(1)
            End Function
            Public Function InsertVendorReturnWithLinesAsync(tx As IPurchasingTransaction, header As VendorReturn, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorReturnStore.InsertVendorReturnWithLinesAsync
                Return Task.FromResult(1)
            End Function
            Public Function ApplyApCreditAsync(tx As IPurchasingTransaction, apId As Integer, creditAmount As Decimal, expectedRowVersion As ULong, modifiedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorReturnStore.ApplyApCreditAsync
                Return Task.FromResult(1)
            End Function
            Public Function UpdateSupplierCreditMemoRefAsync(tx As IPurchasingTransaction, returnId As Integer, expectedRowVersion As ULong, creditMemoRef As String, notes As String, modifiedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorReturnStore.UpdateSupplierCreditMemoRefAsync
                Return Task.FromResult(1)
            End Function
        End Class
    End Class
End Namespace
