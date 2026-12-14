Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Drawing.Printing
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
        Public Sub NewPosDialogs_UseDpiAutoScaleWithinDialogBudget()
            SessionContext.InitializeSession(1, "cashier", UserRole.Cashier, PermissionCodes.AllCodes)
            Dim shift As New CashierShift() With {.Id = 1, .TerminalId = "POS-01", .CashierUsername = "cashier", .OpenedAtUtc = ManilaBusinessClock.UtcNow(), .OpeningFloat = 2000D, .Status = CashierShiftStatus.Open}
            Dim xRead As New XReadingReport() With {.Shift = shift, .GeneratedAtUtc = ManilaBusinessClock.UtcNow(), .ExpectedCash = 2000D, .GrossSalesTotal = 0D}
            Dim intent As New PaymentIntent() With {.Id = 1, .TerminalId = "POS-01", .PaymentMethod = PaymentMethod.GCash, .Amount = 500D, .CheckoutUrl = "https://checkout.xendit.co/web/test", .ExpiresAt = ManilaBusinessClock.UtcNow().AddMinutes(15)}

            For Each dlg As Form In New Form() {
                New ShiftCloseDialog(Nothing, Nothing, shift, xRead),
                New EWalletPaymentDialog(Nothing, intent)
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
