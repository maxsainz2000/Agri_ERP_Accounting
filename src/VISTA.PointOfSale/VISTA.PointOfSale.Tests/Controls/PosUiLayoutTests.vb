Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Drawing.Printing
Imports System.Text.RegularExpressions
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Printing
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI
Imports Xunit

Namespace Controls
    <Collection("SessionContext")>
    Public Class PosUiLayoutTests
        Implements IDisposable

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
        End Sub

        <Fact>
        Public Sub PosShells_UseConsolidatedTabsAndAttachNotificationBell()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Using cashierFrm As New PosMainForm("cashier", UserRole.Cashier)
                Dim pnlNav As Panel = DirectCast(cashierFrm.Controls.Find("pnlNavHost", True)(0), Panel)
                Dim navFlow As FlowLayoutPanel = pnlNav.Controls.OfType(Of FlowLayoutPanel)().First()
                Assert.Equal(4, navFlow.Controls.OfType(Of Button)().Count())
                Assert.NotEmpty(GetAllControls(cashierFrm).OfType(Of NotificationBellControl)())
            End Using

            Using mgrFrm As New PosManagerShellForm("manager", UserRole.Manager)
                Dim pnlNav As Panel = DirectCast(mgrFrm.Controls.Find("pnlNavHost", True)(0), Panel)
                Dim navFlow As FlowLayoutPanel = pnlNav.Controls.OfType(Of FlowLayoutPanel)().First()
                Assert.Equal(4, navFlow.Controls.OfType(Of Button)().Count())
                Assert.NotEmpty(mgrFrm.Controls.Find("btnTopVatSettings", True))
                Assert.NotEmpty(GetAllControls(mgrFrm).OfType(Of NotificationBellControl)())
            End Using

            Using ownerFrm As New PosOwnerShellForm("owner", UserRole.Owner)
                Dim pnlNav As Panel = DirectCast(ownerFrm.Controls.Find("pnlNavHost", True)(0), Panel)
                Dim navFlow As FlowLayoutPanel = pnlNav.Controls.OfType(Of FlowLayoutPanel)().First()
                Assert.Equal(3, navFlow.Controls.OfType(Of Button)().Count())
                Assert.NotEmpty(GetAllControls(ownerFrm).OfType(Of NotificationBellControl)())
            End Using
        End Sub

        <Fact>
        Public Sub TransactionHistoryControl_SwitchesBetweenSalesAndIntents()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Using ctrl As New TransactionHistoryControl(Nothing, Nothing, Nothing, Nothing, Nothing, Nothing, UserRole.Manager, False)
                ctrl.LoadPreviewSampleData()
                Dim dgvTx As DataGridView = DirectCast(ctrl.Controls.Find("dgvTransactions", True)(0), DataGridView)
                Dim dgvIntents As DataGridView = DirectCast(ctrl.Controls.Find("dgvIntents", True)(0), DataGridView)

                Assert.True(dgvTx.Visible)
                Assert.False(dgvIntents.Visible)

                ctrl.SelectSubTab("Intents")
                Assert.False(dgvTx.Visible)
                Assert.True(dgvIntents.Visible)
                Assert.Equal(1, dgvIntents.Rows.Count)
            End Using
        End Sub

        <Fact>
        Public Sub CreditManagementControl_ShowsArAgingStrip()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Using ctrl As New CreditManagementControl(Nothing, False)
                ctrl.LoadPreviewSampleData()
                Dim lblAging As Label = DirectCast(ctrl.Controls.Find("lblAgingSummary", True)(0), Label)
                Assert.Contains("AR Aging (PHT)", lblAging.Text, StringComparison.Ordinal)
            End Using
        End Sub

        <Fact>
        Public Sub SalesCartControl_CartActionButtons_FitTextWithoutClippingAt1280x720()
            SessionContext.InitializeSession(1, "cashier", UserRole.Cashier, PermissionCodes.AllCodes)
            Using frm As New PosMainForm("cashier", UserRole.Cashier)
                frm.ClientSize = New Size(1280, 720)
                Using ctrl As New SalesCartControl(Nothing, Nothing, Nothing, Nothing, Nothing, "POS-01", Nothing, Nothing, Nothing)
                    ctrl.Dock = DockStyle.Fill
                    Dim pnlHost As Panel = DirectCast(frm.Controls.Find("pnlContentHost", True)(0), Panel)
                    pnlHost.Controls.Clear()
                    pnlHost.Controls.Add(ctrl)
                    frm.CreateControl()
                    frm.PerformLayout()
                    ctrl.PerformLayout()

                    Dim tlpRow As TableLayoutPanel = DirectCast(ctrl.Controls.Find("tlpCartActionsRow1", True)(0), TableLayoutPanel)
                    Assert.True(tlpRow.ColumnStyles(2).Width >= 28.0!, $"btnRemove column percent {tlpRow.ColumnStyles(2).Width} < 28%")

                    For Each btnName As String In {"btnPlusQty", "btnMinusQty", "btnRemove", "btnCartTools"}
                        Dim btn As Button = DirectCast(ctrl.Controls.Find(btnName, True)(0), Button)
                        Dim availW As Integer = btn.ClientSize.Width - btn.Padding.Horizontal
                        Dim textW As Integer = TextRenderer.MeasureText(btn.Text, btn.Font, Size.Empty, TextFormatFlags.NoPadding).Width
                        Assert.True(availW >= textW, $"{btnName} ('{btn.Text}') avail={availW}px < text={textW}px")
                    Next
                End Using
            End Using
        End Sub

        <Fact>
        Public Sub NewPosDialogs_UseDpiAutoScaleWithinDialogBudget()
            SessionContext.InitializeSession(1, "cashier", UserRole.Cashier, PermissionCodes.AllCodes)
            Dim shift As New CashierShift() With {.Id = 1, .TerminalId = "POS-01", .CashierUsername = "cashier", .OpenedAtUtc = ManilaBusinessClock.UtcNow(), .OpeningFloat = 2000D, .Status = CashierShiftStatus.Open}
            Dim xRead As New XReadingReport() With {.Shift = shift, .GeneratedAtUtc = ManilaBusinessClock.UtcNow(), .ExpectedCash = 2000D, .GrossSalesTotal = 0D}
            Dim intent As New PaymentIntent() With {.Id = 1, .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.GCash, .Amount = 500D, .CheckoutUrl = "https://checkout.xendit.co/web/test", .ExpiresAt = ManilaBusinessClock.UtcNow().AddMinutes(15)}

            For Each dlg As Form In New Form() {
                New ShiftCloseDialog(Nothing, Nothing, shift, xRead),
                New EWalletPaymentDialog(Nothing, intent),
                New CartQuantityPromptDialog("Complete Fertilizer", 2, 10),
                New CartDiscountDialog(1000D, 50D)
            }
                Using dlg
                    Assert.Equal(AutoScaleMode.Dpi, dlg.AutoScaleMode)
                    Assert.Equal(New SizeF(96.0F, 96.0F), dlg.AutoScaleDimensions)
                    Assert.True(dlg.ClientSize.Width <= 960)
                    Assert.True(dlg.ClientSize.Height <= 640)
                End Using
            Next
        End Sub

        <Fact>
        Public Sub CartDiscountDialog_SupportsCategoryAndPercentCalculator()
            Using dlg As New CartDiscountDialog(1000D, 0D, "Seasonal Promo")
                Assert.Equal("Seasonal Promo", dlg.DiscountCategory)
                Dim rdoPct As RadioButton = DirectCast(dlg.Controls.Find("rdoPercent", True)(0), RadioButton)
                Dim nud As NumericUpDown = DirectCast(dlg.Controls.Find("nudDiscount", True)(0), NumericUpDown)
                rdoPct.Checked = True
                nud.Value = 12.5D
                Assert.Equal(125.00D, dlg.DiscountAmount)
            End Using
            Using dlgBlank As New CartDiscountDialog(500D, 25D, "")
                Assert.Equal("Manual", dlgBlank.DiscountCategory)
                Assert.Equal(25.00D, dlgBlank.DiscountAmount)
            End Using
        End Sub

        <Fact>
        Public Sub CartDiscountDialog_PercentToPesoToggle_ConvertsAndRoundsToEven()
            Using dlg As New CartDiscountDialog(1000D, 0D, "Manual")
                Dim cbo As ComboBox = DirectCast(dlg.Controls.Find("cboCategory", True)(0), ComboBox)
                Assert.Equal(5, cbo.Items.Count)
                Dim rdoPct As RadioButton = DirectCast(dlg.Controls.Find("rdoPercent", True)(0), RadioButton)
                Dim rdoAmt As RadioButton = DirectCast(dlg.Controls.Find("rdoAmount", True)(0), RadioButton)
                Dim nud As NumericUpDown = DirectCast(dlg.Controls.Find("nudDiscount", True)(0), NumericUpDown)

                rdoPct.Checked = True
                nud.Value = 10D
                Assert.Equal(100.00D, dlg.DiscountAmount)
                rdoAmt.Checked = True
                Assert.Equal(100.00D, nud.Value)
                Assert.Equal(100.00D, dlg.DiscountAmount)
                rdoPct.Checked = True
                Assert.Equal(10.00D, nud.Value)
            End Using

            Using dlgEven As New CartDiscountDialog(10.01D, 0D, "Manual")
                DirectCast(dlgEven.Controls.Find("rdoPercent", True)(0), RadioButton).Checked = True
                DirectCast(dlgEven.Controls.Find("nudDiscount", True)(0), NumericUpDown).Value = 50D
                Assert.Equal(5.00D, dlgEven.DiscountAmount)
            End Using
            Using dlgOdd As New CartDiscountDialog(10.03D, 0D, "Manual")
                DirectCast(dlgOdd.Controls.Find("rdoPercent", True)(0), RadioButton).Checked = True
                DirectCast(dlgOdd.Controls.Find("nudDiscount", True)(0), NumericUpDown).Value = 50D
                Assert.Equal(5.02D, dlgOdd.DiscountAmount)
            End Using
        End Sub

        <Fact>
        Public Sub CartQuantityPromptDialog_HandlesZeroAvailableStockDefensively()
            Using dlg As New CartQuantityPromptDialog("Test Item", 1, 0)
                Dim nud As NumericUpDown = DirectCast(dlg.Controls.Find("nudQuantity", True)(0), NumericUpDown)
                Assert.Equal(1D, nud.Maximum)
                Assert.Equal(1, dlg.SelectedQuantity)
            End Using
        End Sub

        <Fact>
        Public Sub SalesCartControl_ZeroStockDoubleClickShowsNotice_AndEmptyCartResetsDiscountCategory()
            Using ctrl As New SalesCartControl(Nothing, Nothing, Nothing, Nothing, Nothing, "POS-01")
                ctrl.LoadPreviewSampleData()
                Dim dgvCart As DataGridView = DirectCast(ctrl.Controls.Find("dgvCart", True)(0), DataGridView)
                Dim lblNotice As Label = DirectCast(ctrl.Controls.Find("lblNoticeBanner", True)(0), Label)
                Dim line0 = DirectCast(dgvCart.Rows(0).Tag, CartLineState)
                line0.AvailableStock = 0

                Dim dblClickMethod = GetType(SalesCartControl).GetMethod("dgvCart_CellDoubleClick", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                Assert.NotNull(dblClickMethod)
                dblClickMethod.Invoke(ctrl, New Object() {dgvCart, New DataGridViewCellEventArgs(0, 0)})
                Assert.True(lblNotice.Visible)
                Assert.Contains("0 available stock", lblNotice.Text, StringComparison.Ordinal)

                Dim linesField = GetType(SalesCartControl).GetField("_cartLines", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                Dim discAmtField = GetType(SalesCartControl).GetField("_cartDiscountAmount", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                Dim discCatField = GetType(SalesCartControl).GetField("_cartDiscountCategory", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                Dim recalcMethod = GetType(SalesCartControl).GetMethod("RecalculateAndBindCart", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)

                discAmtField.SetValue(ctrl, 50D)
                discCatField.SetValue(ctrl, "Seasonal Promo")
                DirectCast(linesField.GetValue(ctrl), List(Of CartLineState)).Clear()
                recalcMethod.Invoke(ctrl, Nothing)

                Assert.Equal(0D, DirectCast(discAmtField.GetValue(ctrl), Decimal))
                Assert.Equal("Manual", DirectCast(discCatField.GetValue(ctrl), String))
            End Using
        End Sub

        <Fact>
        Public Sub DailySummaryControl_ExposesTwoTabsAndFormatsEmptyGatewayRefAsEmDash()
            Using ctrl As New DailySummaryControl(Nothing)
                ctrl.LoadPreviewSampleData()
                Dim tabs As TabControl = DirectCast(ctrl.Controls.Find("tabSummary", True)(0), TabControl)
                Assert.Equal(2, tabs.TabPages.Count)
                ctrl.SelectReferencesTab()
                Assert.Equal("tpReferences", tabs.SelectedTab.Name)
                Dim dgv As DataGridView = DirectCast(ctrl.Controls.Find("dgvReferences", True)(0), DataGridView)
                Assert.True(dgv.Rows.Count >= 2)
                Assert.Contains(dgv.Rows.Cast(Of DataGridViewRow)(), Function(r) Equals(r.Cells("colRefGateway").Value, "—"))
            End Using
        End Sub

        <Fact>
        Public Sub PosShellHelper_CancelActiveControlRefresh_HandlesShiftManagementControl()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
            Using host As New Panel(), shiftCtrl As New ShiftManagementControl(Nothing, Nothing, Nothing, Nothing, "POS-01", False)
                host.Controls.Add(shiftCtrl)
                PosShellHelper.CancelActiveControlRefresh(host)
            End Using
        End Sub

        <Fact>
        Public Sub PosShellHelper_ShowToolsMenu_SurvivesKeyboardCloseAndDisposesWithAnchor()
            Dim cms As ContextMenuStrip = Nothing
            Using host As New Form()
                host.FormBorderStyle = FormBorderStyle.None
                host.ShowInTaskbar = False
                host.StartPosition = FormStartPosition.Manual
                host.Location = New Point(-10000, -10000)
                host.ClientSize = New Size(240, 120)

                Dim btn As New Button() With {.Name = "btnCartTools", .Text = "Cart Tools"}
                host.Controls.Add(btn)
                host.Show()
                Application.DoEvents()

                PosShellHelper.ShowToolsMenu(btn, {
                    ("Discount (F4)...", True, Sub()
                                               End Sub),
                    ("Hold Cart (F8)", True, Sub()
                                             End Sub)
                })
                Application.DoEvents()

                cms = PosShellHelper.TryGetToolsMenu(btn)
                Assert.NotNull(cms)
                Assert.False(cms.IsDisposed)

                cms.Close(ToolStripDropDownCloseReason.Keyboard)
                Application.DoEvents()
                Assert.False(cms.IsDisposed)

                PosShellHelper.ShowToolsMenu(btn, {
                    ("Recall Held Cart (1)", True, Sub()
                                                   End Sub)
                })
                Application.DoEvents()

                Assert.Same(cms, PosShellHelper.TryGetToolsMenu(btn))
                Assert.Equal(1, cms.Items.Count)
                Assert.Equal("Recall Held Cart (1)", cms.Items(0).Text)
            End Using

            Assert.True(cms.IsDisposed)
        End Sub

        <Fact>
        Public Sub WinFormsReceiptPrinter_WhenStartPrintCancels_ThrowsOperationCanceledException()
            Dim printer As New WinFormsReceiptPrinter()
            Dim model As New ReceiptPrintModel() With {
                .ReceiptNumber = "OR-2026-0099",
                .HeaderLines = {"Villon Farm Supply", "OR-2026-0099"},
                .ItemLines = {"1 x FERT-001 1,250.00"},
                .TotalsBlock = {"TOTAL: 1,250.00"},
                .VatDisclosureBlock = {"Non-VAT"},
                .FooterLines = {"Thank you!"}
            }
            Dim controller As New FakeReceiptPrintController(cancelOnStart:=True)

            Dim ex = Assert.Throws(Of OperationCanceledException)(
                Sub() printer.PrintWithController(model, controller))
            Assert.Contains("OR-2026-0099", ex.Message, StringComparison.Ordinal)
        End Sub

        <Fact>
        Public Sub WinFormsReceiptPrinter_WhenAllLinesRender_CompletesWithoutException()
            Dim printer As New WinFormsReceiptPrinter()
            Dim model As New ReceiptPrintModel() With {
                .ReceiptNumber = "OR-2026-0100",
                .HeaderLines = {"Villon Farm Supply", "OR-2026-0100"},
                .ItemLines = {"1 x FERT-001 1,250.00"},
                .TotalsBlock = {"TOTAL: 1,250.00"},
                .VatDisclosureBlock = {"Non-VAT"},
                .FooterLines = {"Thank you!"}
            }
            Using controller As New FakeReceiptPrintController(cancelOnStart:=False)
                printer.PrintWithController(model, controller)
                Assert.True(controller.PagesStarted >= 1)
            End Using
        End Sub

        <Fact>
        Public Sub CartDiscountDialog_RejectsNegativeAndOverSubtotalWithInlineError()
            Using dlg As New CartDiscountDialog(3200D, 0D)
                dlg.ShowInTaskbar = False
                dlg.StartPosition = FormStartPosition.Manual
                dlg.Location = New Point(-10000, -10000)
                Assert.Equal(AutoScaleMode.Dpi, dlg.AutoScaleMode)
                Assert.Equal(New SizeF(96.0F, 96.0F), dlg.AutoScaleDimensions)
                Assert.True(dlg.ClientSize.Width <= 960)
                Assert.True(dlg.ClientSize.Height <= 640)
                dlg.Show()
                Application.DoEvents()

                Dim nud = DirectCast(dlg.Controls.Find("nudDiscount", True)(0), NumericUpDown)
                Dim btnApply = DirectCast(dlg.Controls.Find("btnApply", True)(0), Button)
                Dim lblErr = DirectCast(dlg.Controls.Find("lblValidationError", True)(0), Label)

                nud.Text = "-100"
                btnApply.PerformClick()
                Assert.Equal(DialogResult.None, dlg.DialogResult)
                Assert.True(lblErr.Visible)
                Assert.Contains("negative", lblErr.Text, StringComparison.OrdinalIgnoreCase)

                nud.Text = "5000"
                btnApply.PerformClick()
                Assert.Equal(DialogResult.None, dlg.DialogResult)
                Assert.True(lblErr.Visible)
                Assert.Contains("exceed subtotal", lblErr.Text, StringComparison.OrdinalIgnoreCase)

                nud.Text = "100.50"
                Assert.False(lblErr.Visible)
                btnApply.PerformClick()
                Assert.Equal(DialogResult.OK, dlg.DialogResult)
                Assert.Equal(100.50D, dlg.DiscountAmount)
            End Using
        End Sub

        <Fact>
        Public Sub CartDiscountDialog_PercentModeRejectsNegativeAndOver100WithInlineError()
            Using dlg As New CartDiscountDialog(3200D, 0D, "Bulk / Wholesale")
                dlg.ShowInTaskbar = False
                dlg.StartPosition = FormStartPosition.Manual
                dlg.Location = New Point(-10000, -10000)
                dlg.Show()
                Application.DoEvents()

                Dim rdoPct = DirectCast(dlg.Controls.Find("rdoPercent", True)(0), RadioButton)
                Dim nud = DirectCast(dlg.Controls.Find("nudDiscount", True)(0), NumericUpDown)
                Dim btnApply = DirectCast(dlg.Controls.Find("btnApply", True)(0), Button)
                Dim lblErr = DirectCast(dlg.Controls.Find("lblValidationError", True)(0), Label)

                rdoPct.Checked = True
                nud.Text = "-10"
                btnApply.PerformClick()
                Assert.Equal(DialogResult.None, dlg.DialogResult)
                Assert.True(lblErr.Visible)
                Assert.Contains("negative", lblErr.Text, StringComparison.OrdinalIgnoreCase)

                nud.Text = "150"
                btnApply.PerformClick()
                Assert.Equal(DialogResult.None, dlg.DialogResult)
                Assert.True(lblErr.Visible)
                Assert.Contains("100%", lblErr.Text, StringComparison.OrdinalIgnoreCase)

                nud.Text = "10"
                Assert.False(lblErr.Visible)
                btnApply.PerformClick()
                Assert.Equal(DialogResult.OK, dlg.DialogResult)
                Assert.Equal(320.00D, dlg.DiscountAmount)
                Assert.Equal("Bulk / Wholesale", dlg.DiscountCategory)
            End Using
        End Sub

        Private NotInheritable Class FakeReceiptPrintController
            Inherits PrintController
            Implements IDisposable

            Private ReadOnly _cancelOnStart As Boolean
            Private _bitmap As Bitmap
            Private _graphics As Graphics

            Public Property PagesStarted As Integer

            Public Sub New(cancelOnStart As Boolean)
                _cancelOnStart = cancelOnStart
            End Sub

            Public Overrides Sub OnStartPrint(document As PrintDocument, e As PrintEventArgs)
                If _cancelOnStart Then
                    e.Cancel = True
                End If
            End Sub

            Public Overrides Function OnStartPage(document As PrintDocument, e As PrintPageEventArgs) As Graphics
                PagesStarted += 1
                _bitmap = New Bitmap(400, 1200)
                _graphics = Graphics.FromImage(_bitmap)
                Return _graphics
            End Function

            Public Overrides Sub OnEndPage(document As PrintDocument, e As PrintPageEventArgs)
                DisposeSurface()
            End Sub

            Private Sub DisposeSurface()
                If _graphics IsNot Nothing Then
                    _graphics.Dispose()
                    _graphics = Nothing
                End If
                If _bitmap IsNot Nothing Then
                    _bitmap.Dispose()
                    _bitmap = Nothing
                End If
            End Sub

            Public Sub Dispose() Implements IDisposable.Dispose
                DisposeSurface()
            End Sub
        End Class

        <Fact>
        Public Sub EWalletPaymentDialog_FormatsCountdownAndShowsAutoCheckingStatus()
            Assert.Equal("15:00", EWalletPaymentDialog.FormatCountdown(900))
            Assert.Equal("01:05", EWalletPaymentDialog.FormatCountdown(65))
            Assert.Equal("00:05", EWalletPaymentDialog.FormatCountdown(5))
            Assert.Equal("00:00", EWalletPaymentDialog.FormatCountdown(0))
            Assert.Equal("00:00", EWalletPaymentDialog.FormatCountdown(-12))
            Assert.Equal("61:01", EWalletPaymentDialog.FormatCountdown(3661))

            Dim intent As New PaymentIntent() With {
                .Id = 1,
                .TerminalId = "POS-01",
                .PaymentMethod = PaymentMethod.GCash,
                .Amount = 1450D,
                .Status = PaymentIntentStatus.Pending,
                .CheckoutUrl = "https://checkout.xendit.co/web/test",
                .ExpiresAt = ManilaBusinessClock.UtcNow().AddMinutes(15)
            }
            Using dlg As New EWalletPaymentDialog(Nothing, intent)
                Dim lblStatus As Label = DirectCast(dlg.Controls.Find("lblStatusVal", True)(0), Label)
                Dim lblCountdown As Label = DirectCast(dlg.Controls.Find("lblCountdown", True)(0), Label)
                Assert.Equal("Status: Pending — waiting for customer authorization (auto-checking).", lblStatus.Text)
                Assert.Matches("^Expires in: 1[45]:[0-5]\d$", lblCountdown.Text)
            End Using
        End Sub

        <Fact>
        Public Sub VoidTransactionDialog_DisplaysCustomerAndPaymentMethodWithinWidthBudget()
            Assert.Equal(
                "Customer: Maria Santos   |   Method: Credit (Utang)",
                VoidTransactionDialog.FormatCustomerAndMethod(New TransactionSummaryRow() With {.CustomerName = "Maria Santos", .PaymentMethod = PaymentMethod.Credit}))
            Assert.Equal(
                "Customer: Walk-in   |   Method: Cash",
                VoidTransactionDialog.FormatCustomerAndMethod(New TransactionSummaryRow() With {.CustomerName = "   ", .PaymentMethod = PaymentMethod.Cash}))
            Assert.Equal(
                "Customer: Juan Dela Cruz   |   Method: GCash",
                VoidTransactionDialog.FormatCustomerAndMethod(New TransactionSummaryRow() With {.CustomerName = "Juan Dela Cruz", .PaymentMethod = PaymentMethod.GCash}))
            Assert.Equal(
                "Customer: Walk-in   |   Method: Cash",
                VoidTransactionDialog.FormatCustomerAndMethod(Nothing))

            Dim tx As New TransactionSummaryRow() With {
                .Id = 1,
                .TransactionNumber = "TX-POS-01-2026-0001",
                .ReceiptNumber = "OR-2026-0001",
                .TotalAmount = 1900D,
                .CustomerName = "Maria Santos",
                .PaymentMethod = PaymentMethod.Credit
            }
            Using dlg As New VoidTransactionDialog(Nothing, tx)
                Dim lblCust As Label = DirectCast(dlg.Controls.Find("lblCustomerMethod", True)(0), Label)
                Assert.Equal("Customer: Maria Santos   |   Method: Credit (Utang)", lblCust.Text)
                Assert.Equal(New Size(490, 0), lblCust.MaximumSize)
                Assert.Equal(New Size(540, 340), dlg.ClientSize)
                Assert.Equal(AutoScaleMode.Dpi, dlg.AutoScaleMode)
            End Using
        End Sub

        <Fact>
        Public Sub PosShellHelper_HighlightSegmentedButtons_UpdatesHoverAndDownColors()
            Using host As New FlowLayoutPanel()
                Dim buttons = PosShellHelper.BuildSegmentedBar(
                    host,
                    {("TabA", "btnSegA"), ("TabB", "btnSegB")},
                    Function(k) Task.CompletedTask)

                PosShellHelper.HighlightSegmentedButtons(buttons, "TabA")
                Assert.Equal(UiThemePalette.Primary, buttons("TabA").BackColor)
                Assert.Equal(Color.White, buttons("TabA").ForeColor)
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabA").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabA").FlatAppearance.MouseDownBackColor)
                Assert.Equal(UiThemePalette.Surface, buttons("TabB").BackColor)
                Assert.Equal(UiThemePalette.Text, buttons("TabB").ForeColor)
                Assert.Equal(UiThemePalette.SurfaceMuted, buttons("TabB").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.SelectionTint, buttons("TabB").FlatAppearance.MouseDownBackColor)

                PosShellHelper.HighlightSegmentedButtons(buttons, "TabB")
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabB").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.PrimaryHover, buttons("TabB").FlatAppearance.MouseDownBackColor)
                Assert.Equal(UiThemePalette.SurfaceMuted, buttons("TabA").FlatAppearance.MouseOverBackColor)
                Assert.Equal(UiThemePalette.SelectionTint, buttons("TabA").FlatAppearance.MouseDownBackColor)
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
    End Class
End Namespace
