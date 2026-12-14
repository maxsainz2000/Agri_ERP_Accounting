Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Domain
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
        Public Sub CartQuantityPromptDialog_HandlesZeroAvailableStockDefensively()
            Using dlg As New CartQuantityPromptDialog("Test Item", 1, 0)
                Dim nud As NumericUpDown = DirectCast(dlg.Controls.Find("nudQuantity", True)(0), NumericUpDown)
                Assert.Equal(1D, nud.Maximum)
                Assert.Equal(1, dlg.SelectedQuantity)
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
