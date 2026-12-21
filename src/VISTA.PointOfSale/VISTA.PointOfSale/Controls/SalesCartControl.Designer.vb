<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class SalesCartControl
    Inherits System.Windows.Forms.UserControl

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing Then
                CancelPendingRefresh()
                If components IsNot Nothing Then
                    components.Dispose()
                End If
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    Private components As System.ComponentModel.IContainer
    Friend WithEvents tblRoot As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlCatalogPane As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpCatalog As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblCatalogTitle As System.Windows.Forms.Label
    Friend WithEvents tlpSearch As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents txtSearch As System.Windows.Forms.TextBox
    Friend WithEvents btnSearch As System.Windows.Forms.Button
    Friend WithEvents dgvCatalog As System.Windows.Forms.DataGridView

    Friend WithEvents pnlCartPane As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpCart As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblCartTitle As System.Windows.Forms.Label
    Friend WithEvents lblNoticeBanner As System.Windows.Forms.Label
    Friend WithEvents dgvCart As System.Windows.Forms.DataGridView
    Friend WithEvents tlpCartActions As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents tlpCartActionsRow1 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents btnPlusQty As System.Windows.Forms.Button
    Friend WithEvents btnMinusQty As System.Windows.Forms.Button
    Friend WithEvents btnRemove As System.Windows.Forms.Button
    Friend WithEvents btnCartTools As System.Windows.Forms.Button

    Friend WithEvents pnlTenderPane As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpTender As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTenderTitle As System.Windows.Forms.Label
    Friend WithEvents tlpCustomer As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents tlpCustomerInfo As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblCustomerCap As System.Windows.Forms.Label
    Friend WithEvents lblCustomerName As System.Windows.Forms.Label
    Friend WithEvents btnPickCustomer As System.Windows.Forms.Button
    Friend WithEvents lblBlockedAlert As System.Windows.Forms.Label
    Friend WithEvents tlpTotals As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblSubtotalCap As System.Windows.Forms.Label
    Friend WithEvents lblSubtotalVal As System.Windows.Forms.Label
    Friend WithEvents lblDiscountCap As System.Windows.Forms.Label
    Friend WithEvents lblDiscountVal As System.Windows.Forms.Label
    Friend WithEvents lblVatCap As System.Windows.Forms.Label
    Friend WithEvents lblVatVal As System.Windows.Forms.Label
    Friend WithEvents pnlGrandTotalCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpGrandTotal As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblGrandTotalCap As System.Windows.Forms.Label
    Friend WithEvents lblGrandTotalVal As System.Windows.Forms.Label
    Friend WithEvents tlpMethod As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblMethodCap As System.Windows.Forms.Label
    Friend WithEvents cboPaymentMethod As System.Windows.Forms.ComboBox
    Friend WithEvents tlpTendered As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTenderedCap As System.Windows.Forms.Label
    Friend WithEvents nudTendered As System.Windows.Forms.NumericUpDown
    Friend WithEvents tlpChange As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblChangeCap As System.Windows.Forms.Label
    Friend WithEvents lblChangeVal As System.Windows.Forms.Label
    Friend WithEvents pnlTenderSpacer As System.Windows.Forms.Panel
    Friend WithEvents lblShortcutHints As System.Windows.Forms.Label
    Friend WithEvents btnPay As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tblRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlCatalogPane = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpCatalog = New System.Windows.Forms.TableLayoutPanel()
        Me.lblCatalogTitle = New System.Windows.Forms.Label()
        Me.tlpSearch = New System.Windows.Forms.TableLayoutPanel()
        Me.txtSearch = New System.Windows.Forms.TextBox()
        Me.btnSearch = New System.Windows.Forms.Button()
        Me.dgvCatalog = New System.Windows.Forms.DataGridView()

        Me.pnlCartPane = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpCart = New System.Windows.Forms.TableLayoutPanel()
        Me.lblCartTitle = New System.Windows.Forms.Label()
        Me.lblNoticeBanner = New System.Windows.Forms.Label()
        Me.dgvCart = New System.Windows.Forms.DataGridView()
        Me.tlpCartActions = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpCartActionsRow1 = New System.Windows.Forms.TableLayoutPanel()
        Me.btnPlusQty = New System.Windows.Forms.Button()
        Me.btnMinusQty = New System.Windows.Forms.Button()
        Me.btnRemove = New System.Windows.Forms.Button()
        Me.btnCartTools = New System.Windows.Forms.Button()

        Me.pnlTenderPane = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpTender = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTenderTitle = New System.Windows.Forms.Label()
        Me.tlpCustomer = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpCustomerInfo = New System.Windows.Forms.TableLayoutPanel()
        Me.lblCustomerCap = New System.Windows.Forms.Label()
        Me.lblCustomerName = New System.Windows.Forms.Label()
        Me.btnPickCustomer = New System.Windows.Forms.Button()
        Me.lblBlockedAlert = New System.Windows.Forms.Label()
        Me.tlpTotals = New System.Windows.Forms.TableLayoutPanel()
        Me.lblSubtotalCap = New System.Windows.Forms.Label()
        Me.lblSubtotalVal = New System.Windows.Forms.Label()
        Me.lblDiscountCap = New System.Windows.Forms.Label()
        Me.lblDiscountVal = New System.Windows.Forms.Label()
        Me.lblVatCap = New System.Windows.Forms.Label()
        Me.lblVatVal = New System.Windows.Forms.Label()
        Me.pnlGrandTotalCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpGrandTotal = New System.Windows.Forms.TableLayoutPanel()
        Me.lblGrandTotalCap = New System.Windows.Forms.Label()
        Me.lblGrandTotalVal = New System.Windows.Forms.Label()
        Me.tlpMethod = New System.Windows.Forms.TableLayoutPanel()
        Me.lblMethodCap = New System.Windows.Forms.Label()
        Me.cboPaymentMethod = New System.Windows.Forms.ComboBox()
        Me.tlpTendered = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTenderedCap = New System.Windows.Forms.Label()
        Me.nudTendered = New System.Windows.Forms.NumericUpDown()
        Me.tlpChange = New System.Windows.Forms.TableLayoutPanel()
        Me.lblChangeCap = New System.Windows.Forms.Label()
        Me.lblChangeVal = New System.Windows.Forms.Label()
        Me.pnlTenderSpacer = New System.Windows.Forms.Panel()
        Me.lblShortcutHints = New System.Windows.Forms.Label()
        Me.btnPay = New System.Windows.Forms.Button()

        Me.tblRoot.SuspendLayout()
        Me.pnlCatalogPane.SuspendLayout()
        Me.tlpCatalog.SuspendLayout()
        Me.tlpSearch.SuspendLayout()
        CType(Me.dgvCatalog, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pnlCartPane.SuspendLayout()
        Me.tlpCart.SuspendLayout()
        CType(Me.dgvCart, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpCartActions.SuspendLayout()
        Me.tlpCartActionsRow1.SuspendLayout()
        Me.pnlTenderPane.SuspendLayout()
        Me.tlpTender.SuspendLayout()
        Me.tlpCustomer.SuspendLayout()
        Me.tlpCustomerInfo.SuspendLayout()
        Me.tlpTotals.SuspendLayout()
        Me.pnlGrandTotalCard.SuspendLayout()
        Me.tlpGrandTotal.SuspendLayout()
        Me.tlpMethod.SuspendLayout()
        Me.tlpTendered.SuspendLayout()
        CType(Me.nudTendered, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpChange.SuspendLayout()
        Me.SuspendLayout()

        ' tblRoot: 376 | 10 | 100% | 10 | 252
        Me.tblRoot.ColumnCount = 5
        Me.tblRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 376.0!))
        Me.tblRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 10.0!))
        Me.tblRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tblRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 10.0!))
        Me.tblRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 252.0!))
        Me.tblRoot.Controls.Add(Me.pnlCatalogPane, 0, 0)
        Me.tblRoot.Controls.Add(Me.pnlCartPane, 2, 0)
        Me.tblRoot.Controls.Add(Me.pnlTenderPane, 4, 0)
        Me.tblRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tblRoot.Name = "tblRoot"
        Me.tblRoot.RowCount = 1
        Me.tblRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))

        ' Left Pane: Catalog
        Me.pnlCatalogPane.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlCatalogPane.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlCatalogPane.Name = "pnlCatalogPane"
        Me.pnlCatalogPane.Controls.Add(Me.tlpCatalog)

        Me.tlpCatalog.ColumnCount = 1
        Me.tlpCatalog.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpCatalog.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpCatalog.Name = "tlpCatalog"
        Me.tlpCatalog.RowCount = 3
        Me.tlpCatalog.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCatalog.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCatalog.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpCatalog.Controls.Add(Me.lblCatalogTitle, 0, 0)
        Me.tlpCatalog.Controls.Add(Me.tlpSearch, 0, 1)
        Me.tlpCatalog.Controls.Add(Me.dgvCatalog, 0, 2)

        Me.lblCatalogTitle.AutoSize = True
        Me.lblCatalogTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblCatalogTitle.Name = "lblCatalogTitle"
        Me.lblCatalogTitle.Text = "Catalog Search (F2)"

        Me.tlpSearch.AutoSize = True
        Me.tlpSearch.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpSearch.ColumnCount = 2
        Me.tlpSearch.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpSearch.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpSearch.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpSearch.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpSearch.Name = "tlpSearch"
        Me.tlpSearch.RowCount = 1
        Me.tlpSearch.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpSearch.Controls.Add(Me.txtSearch, 0, 0)
        Me.tlpSearch.Controls.Add(Me.btnSearch, 1, 0)

        Me.txtSearch.Anchor = CType((System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.txtSearch.Margin = New System.Windows.Forms.Padding(0, 3, 6, 3)
        Me.txtSearch.Name = "txtSearch"
        Me.txtSearch.PlaceholderText = "Scan SKU or search..."

        Me.btnSearch.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.btnSearch.Margin = New System.Windows.Forms.Padding(0)
        Me.btnSearch.Name = "btnSearch"
        Me.btnSearch.Size = New System.Drawing.Size(74, 34)
        Me.btnSearch.Text = "Find"

        Me.dgvCatalog.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvCatalog.Margin = New System.Windows.Forms.Padding(0)
        Me.dgvCatalog.Name = "dgvCatalog"

        ' Middle Pane: Cart
        Me.pnlCartPane.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlCartPane.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlCartPane.Name = "pnlCartPane"
        Me.pnlCartPane.Controls.Add(Me.tlpCart)

        Me.tlpCart.ColumnCount = 1
        Me.tlpCart.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpCart.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpCart.Name = "tlpCart"
        Me.tlpCart.RowCount = 4
        Me.tlpCart.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCart.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCart.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpCart.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCart.Controls.Add(Me.lblCartTitle, 0, 0)
        Me.tlpCart.Controls.Add(Me.lblNoticeBanner, 0, 1)
        Me.tlpCart.Controls.Add(Me.dgvCart, 0, 2)
        Me.tlpCart.Controls.Add(Me.tlpCartActions, 0, 3)

        Me.lblCartTitle.AutoSize = True
        Me.lblCartTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblCartTitle.Name = "lblCartTitle"
        Me.lblCartTitle.Text = "Active Sales Cart"

        Me.lblNoticeBanner.AutoSize = True
        Me.lblNoticeBanner.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblNoticeBanner.MaximumSize = New System.Drawing.Size(348, 0)
        Me.lblNoticeBanner.Name = "lblNoticeBanner"
        Me.lblNoticeBanner.Visible = False

        Me.dgvCart.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvCart.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.dgvCart.Name = "dgvCart"

        Me.tlpCartActions.AutoSize = True
        Me.tlpCartActions.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpCartActions.ColumnCount = 1
        Me.tlpCartActions.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpCartActions.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpCartActions.Margin = New System.Windows.Forms.Padding(0)
        Me.tlpCartActions.Name = "tlpCartActions"
        Me.tlpCartActions.RowCount = 1
        Me.tlpCartActions.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCartActions.Controls.Add(Me.tlpCartActionsRow1, 0, 0)

        Me.tlpCartActionsRow1.AutoSize = True
        Me.tlpCartActionsRow1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpCartActionsRow1.ColumnCount = 4
        Me.tlpCartActionsRow1.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20.0!))
        Me.tlpCartActionsRow1.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20.0!))
        Me.tlpCartActionsRow1.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 28.0!))
        Me.tlpCartActionsRow1.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 32.0!))
        Me.tlpCartActionsRow1.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpCartActionsRow1.Margin = New System.Windows.Forms.Padding(0)
        Me.tlpCartActionsRow1.Name = "tlpCartActionsRow1"
        Me.tlpCartActionsRow1.RowCount = 1
        Me.tlpCartActionsRow1.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCartActionsRow1.Controls.Add(Me.btnPlusQty, 0, 0)
        Me.tlpCartActionsRow1.Controls.Add(Me.btnMinusQty, 1, 0)
        Me.tlpCartActionsRow1.Controls.Add(Me.btnRemove, 2, 0)
        Me.tlpCartActionsRow1.Controls.Add(Me.btnCartTools, 3, 0)

        Me.btnPlusQty.Dock = System.Windows.Forms.DockStyle.Fill
        Me.btnPlusQty.Margin = New System.Windows.Forms.Padding(0, 0, 4, 0)
        Me.btnPlusQty.Name = "btnPlusQty"
        Me.btnPlusQty.Size = New System.Drawing.Size(80, 34)
        Me.btnPlusQty.Text = "+ Qty"

        Me.btnMinusQty.Dock = System.Windows.Forms.DockStyle.Fill
        Me.btnMinusQty.Margin = New System.Windows.Forms.Padding(2, 0, 4, 0)
        Me.btnMinusQty.Name = "btnMinusQty"
        Me.btnMinusQty.Size = New System.Drawing.Size(80, 34)
        Me.btnMinusQty.Text = "- Qty"

        Me.btnRemove.Dock = System.Windows.Forms.DockStyle.Fill
        Me.btnRemove.Margin = New System.Windows.Forms.Padding(2, 0, 4, 0)
        Me.btnRemove.Name = "btnRemove"
        Me.btnRemove.Size = New System.Drawing.Size(92, 34)
        Me.btnRemove.Text = "Remove"

        Me.btnCartTools.Dock = System.Windows.Forms.DockStyle.Fill
        Me.btnCartTools.Margin = New System.Windows.Forms.Padding(2, 0, 0, 0)
        Me.btnCartTools.Name = "btnCartTools"
        Me.btnCartTools.Size = New System.Drawing.Size(120, 34)
        Me.btnCartTools.Text = "Cart Tools ▾"

        ' Right Pane: Totals & Tender
        Me.pnlTenderPane.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlTenderPane.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlTenderPane.Name = "pnlTenderPane"
        Me.pnlTenderPane.Controls.Add(Me.tlpTender)

        Me.tlpTender.ColumnCount = 1
        Me.tlpTender.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTender.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpTender.Name = "tlpTender"
        Me.tlpTender.RowCount = 11
        Me.tlpTender.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTender.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTender.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTender.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTender.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTender.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTender.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTender.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTender.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTender.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTender.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTender.Controls.Add(Me.lblTenderTitle, 0, 0)
        Me.tlpTender.Controls.Add(Me.tlpCustomer, 0, 1)
        Me.tlpTender.Controls.Add(Me.lblBlockedAlert, 0, 2)
        Me.tlpTender.Controls.Add(Me.tlpTotals, 0, 3)
        Me.tlpTender.Controls.Add(Me.pnlGrandTotalCard, 0, 4)
        Me.tlpTender.Controls.Add(Me.tlpMethod, 0, 5)
        Me.tlpTender.Controls.Add(Me.tlpTendered, 0, 6)
        Me.tlpTender.Controls.Add(Me.tlpChange, 0, 7)
        Me.tlpTender.Controls.Add(Me.pnlTenderSpacer, 0, 8)
        Me.tlpTender.Controls.Add(Me.lblShortcutHints, 0, 9)
        Me.tlpTender.Controls.Add(Me.btnPay, 0, 10)

        Me.lblTenderTitle.AutoSize = True
        Me.lblTenderTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblTenderTitle.Name = "lblTenderTitle"
        Me.lblTenderTitle.Text = "Totals & Tender"
        Me.lblTenderTitle.UseMnemonic = False

        Me.tlpCustomer.AutoSize = True
        Me.tlpCustomer.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpCustomer.ColumnCount = 2
        Me.tlpCustomer.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpCustomer.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCustomer.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpCustomer.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.tlpCustomer.Name = "tlpCustomer"
        Me.tlpCustomer.RowCount = 1
        Me.tlpCustomer.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCustomer.Controls.Add(Me.tlpCustomerInfo, 0, 0)
        Me.tlpCustomer.Controls.Add(Me.btnPickCustomer, 1, 0)

        Me.tlpCustomerInfo.AutoSize = True
        Me.tlpCustomerInfo.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpCustomerInfo.ColumnCount = 1
        Me.tlpCustomerInfo.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpCustomerInfo.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpCustomerInfo.Margin = New System.Windows.Forms.Padding(0, 0, 4, 0)
        Me.tlpCustomerInfo.Name = "tlpCustomerInfo"
        Me.tlpCustomerInfo.RowCount = 2
        Me.tlpCustomerInfo.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCustomerInfo.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCustomerInfo.Controls.Add(Me.lblCustomerCap, 0, 0)
        Me.tlpCustomerInfo.Controls.Add(Me.lblCustomerName, 0, 1)

        Me.lblCustomerCap.AutoSize = True
        Me.lblCustomerCap.Margin = New System.Windows.Forms.Padding(0)
        Me.lblCustomerCap.Name = "lblCustomerCap"
        Me.lblCustomerCap.Text = "Customer"

        Me.lblCustomerName.AutoSize = True
        Me.lblCustomerName.Margin = New System.Windows.Forms.Padding(0, 2, 0, 0)
        Me.lblCustomerName.Name = "lblCustomerName"
        Me.lblCustomerName.Text = "Walk-in Customer"

        Me.btnPickCustomer.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.btnPickCustomer.Margin = New System.Windows.Forms.Padding(0)
        Me.btnPickCustomer.Name = "btnPickCustomer"
        Me.btnPickCustomer.Size = New System.Drawing.Size(104, 34)
        Me.btnPickCustomer.Text = "Customer..."

        Me.lblBlockedAlert.AutoSize = True
        Me.lblBlockedAlert.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblBlockedAlert.MaximumSize = New System.Drawing.Size(228, 0)
        Me.lblBlockedAlert.Name = "lblBlockedAlert"
        Me.lblBlockedAlert.Visible = False

        Me.tlpTotals.AutoSize = True
        Me.tlpTotals.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpTotals.ColumnCount = 2
        Me.tlpTotals.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 58.0!))
        Me.tlpTotals.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 42.0!))
        Me.tlpTotals.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpTotals.Margin = New System.Windows.Forms.Padding(0, 4, 0, 6)
        Me.tlpTotals.Name = "tlpTotals"
        Me.tlpTotals.RowCount = 3
        Me.tlpTotals.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTotals.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTotals.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTotals.Controls.Add(Me.lblSubtotalCap, 0, 0)
        Me.tlpTotals.Controls.Add(Me.lblSubtotalVal, 1, 0)
        Me.tlpTotals.Controls.Add(Me.lblDiscountCap, 0, 1)
        Me.tlpTotals.Controls.Add(Me.lblDiscountVal, 1, 1)
        Me.tlpTotals.Controls.Add(Me.lblVatCap, 0, 2)
        Me.tlpTotals.Controls.Add(Me.lblVatVal, 1, 2)

        Me.lblSubtotalCap.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblSubtotalCap.AutoSize = True
        Me.lblSubtotalCap.Margin = New System.Windows.Forms.Padding(0, 2, 0, 2)
        Me.lblSubtotalCap.Name = "lblSubtotalCap"
        Me.lblSubtotalCap.Text = "Subtotal:"

        Me.lblSubtotalVal.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.lblSubtotalVal.AutoSize = True
        Me.lblSubtotalVal.Margin = New System.Windows.Forms.Padding(0, 2, 0, 2)
        Me.lblSubtotalVal.Name = "lblSubtotalVal"
        Me.lblSubtotalVal.Text = "₱0.00"
        Me.lblSubtotalVal.TextAlign = System.Drawing.ContentAlignment.MiddleRight

        Me.lblDiscountCap.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblDiscountCap.AutoSize = True
        Me.lblDiscountCap.Margin = New System.Windows.Forms.Padding(0, 2, 0, 2)
        Me.lblDiscountCap.Name = "lblDiscountCap"
        Me.lblDiscountCap.Text = "Discount:"

        Me.lblDiscountVal.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.lblDiscountVal.AutoSize = True
        Me.lblDiscountVal.Margin = New System.Windows.Forms.Padding(0, 2, 0, 2)
        Me.lblDiscountVal.Name = "lblDiscountVal"
        Me.lblDiscountVal.Text = "₱0.00"
        Me.lblDiscountVal.TextAlign = System.Drawing.ContentAlignment.MiddleRight

        Me.lblVatCap.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblVatCap.AutoSize = True
        Me.lblVatCap.Margin = New System.Windows.Forms.Padding(0, 2, 0, 2)
        Me.lblVatCap.Name = "lblVatCap"
        Me.lblVatCap.Text = "Non-VAT:"

        Me.lblVatVal.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.lblVatVal.AutoSize = True
        Me.lblVatVal.Margin = New System.Windows.Forms.Padding(0, 2, 0, 2)
        Me.lblVatVal.Name = "lblVatVal"
        Me.lblVatVal.Text = "₱0.00"
        Me.lblVatVal.TextAlign = System.Drawing.ContentAlignment.MiddleRight

        Me.pnlGrandTotalCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlGrandTotalCard.Margin = New System.Windows.Forms.Padding(0, 2, 0, 10)
        Me.pnlGrandTotalCard.Name = "pnlGrandTotalCard"
        Me.pnlGrandTotalCard.Size = New System.Drawing.Size(232, 74)
        Me.pnlGrandTotalCard.Controls.Add(Me.tlpGrandTotal)

        Me.tlpGrandTotal.ColumnCount = 1
        Me.tlpGrandTotal.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpGrandTotal.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpGrandTotal.Name = "tlpGrandTotal"
        Me.tlpGrandTotal.RowCount = 2
        Me.tlpGrandTotal.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpGrandTotal.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpGrandTotal.Controls.Add(Me.lblGrandTotalCap, 0, 0)
        Me.tlpGrandTotal.Controls.Add(Me.lblGrandTotalVal, 0, 1)

        Me.lblGrandTotalCap.AutoSize = True
        Me.lblGrandTotalCap.Margin = New System.Windows.Forms.Padding(0)
        Me.lblGrandTotalCap.Name = "lblGrandTotalCap"
        Me.lblGrandTotalCap.Text = "Grand Total"

        Me.lblGrandTotalVal.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lblGrandTotalVal.Margin = New System.Windows.Forms.Padding(0)
        Me.lblGrandTotalVal.Name = "lblGrandTotalVal"
        Me.lblGrandTotalVal.Text = "₱0.00"
        Me.lblGrandTotalVal.TextAlign = System.Drawing.ContentAlignment.MiddleRight

        Me.tlpMethod.AutoSize = True
        Me.tlpMethod.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpMethod.ColumnCount = 1
        Me.tlpMethod.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpMethod.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpMethod.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpMethod.Name = "tlpMethod"
        Me.tlpMethod.RowCount = 2
        Me.tlpMethod.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpMethod.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpMethod.Controls.Add(Me.lblMethodCap, 0, 0)
        Me.tlpMethod.Controls.Add(Me.cboPaymentMethod, 0, 1)

        Me.lblMethodCap.AutoSize = True
        Me.lblMethodCap.Margin = New System.Windows.Forms.Padding(0, 0, 0, 3)
        Me.lblMethodCap.Name = "lblMethodCap"
        Me.lblMethodCap.Text = "Payment Method"

        Me.cboPaymentMethod.Dock = System.Windows.Forms.DockStyle.Top
        Me.cboPaymentMethod.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboPaymentMethod.Margin = New System.Windows.Forms.Padding(0)
        Me.cboPaymentMethod.Name = "cboPaymentMethod"

        Me.tlpTendered.AutoSize = True
        Me.tlpTendered.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpTendered.ColumnCount = 1
        Me.tlpTendered.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTendered.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpTendered.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpTendered.Name = "tlpTendered"
        Me.tlpTendered.RowCount = 2
        Me.tlpTendered.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTendered.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTendered.Controls.Add(Me.lblTenderedCap, 0, 0)
        Me.tlpTendered.Controls.Add(Me.nudTendered, 0, 1)

        Me.lblTenderedCap.AutoSize = True
        Me.lblTenderedCap.Margin = New System.Windows.Forms.Padding(0, 0, 0, 3)
        Me.lblTenderedCap.Name = "lblTenderedCap"
        Me.lblTenderedCap.Text = "Amount Tendered (₱)"

        Me.nudTendered.DecimalPlaces = 2
        Me.nudTendered.Dock = System.Windows.Forms.DockStyle.Top
        Me.nudTendered.Margin = New System.Windows.Forms.Padding(0)
        Me.nudTendered.Maximum = New Decimal(New Integer() {9999999, 0, 0, 0})
        Me.nudTendered.Name = "nudTendered"
        Me.nudTendered.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        Me.nudTendered.ThousandsSeparator = True

        Me.tlpChange.AutoSize = True
        Me.tlpChange.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpChange.ColumnCount = 2
        Me.tlpChange.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 40.0!))
        Me.tlpChange.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 60.0!))
        Me.tlpChange.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpChange.Margin = New System.Windows.Forms.Padding(0, 2, 0, 4)
        Me.tlpChange.Padding = New System.Windows.Forms.Padding(4)
        Me.tlpChange.Name = "tlpChange"
        Me.tlpChange.RowCount = 1
        Me.tlpChange.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpChange.Controls.Add(Me.lblChangeCap, 0, 0)
        Me.tlpChange.Controls.Add(Me.lblChangeVal, 1, 0)

        Me.lblChangeCap.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblChangeCap.AutoSize = True
        Me.lblChangeCap.Margin = New System.Windows.Forms.Padding(0)
        Me.lblChangeCap.Name = "lblChangeCap"
        Me.lblChangeCap.Text = "Change:"

        Me.lblChangeVal.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.lblChangeVal.AutoSize = True
        Me.lblChangeVal.Margin = New System.Windows.Forms.Padding(0)
        Me.lblChangeVal.Name = "lblChangeVal"
        Me.lblChangeVal.Text = "₱0.00"
        Me.lblChangeVal.TextAlign = System.Drawing.ContentAlignment.MiddleRight

        Me.pnlTenderSpacer.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlTenderSpacer.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlTenderSpacer.Name = "pnlTenderSpacer"

        Me.lblShortcutHints.AutoSize = True
        Me.lblShortcutHints.Dock = System.Windows.Forms.DockStyle.Top
        Me.lblShortcutHints.Margin = New System.Windows.Forms.Padding(0, 4, 0, 6)
        Me.lblShortcutHints.Name = "lblShortcutHints"
        Me.lblShortcutHints.Text = "F2 Find · F4 Disc · F8 Hold · F12 Pay"
        Me.lblShortcutHints.TextAlign = System.Drawing.ContentAlignment.MiddleCenter

        Me.btnPay.Dock = System.Windows.Forms.DockStyle.Top
        Me.btnPay.Margin = New System.Windows.Forms.Padding(0)
        Me.btnPay.Name = "btnPay"
        Me.btnPay.Size = New System.Drawing.Size(232, 44)
        Me.btnPay.Text = "Pay & Issue OR (F12)"
        Me.btnPay.UseMnemonic = False

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.AutoScroll = True
        Me.Controls.Add(Me.tblRoot)
        Me.Name = "SalesCartControl"
        Me.Size = New System.Drawing.Size(1016, 560)
        Me.tblRoot.ResumeLayout(False)
        Me.pnlCatalogPane.ResumeLayout(False)
        Me.tlpCatalog.ResumeLayout(False)
        Me.tlpCatalog.PerformLayout()
        Me.tlpSearch.ResumeLayout(False)
        Me.tlpSearch.PerformLayout()
        CType(Me.dgvCatalog, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pnlCartPane.ResumeLayout(False)
        Me.tlpCart.ResumeLayout(False)
        Me.tlpCart.PerformLayout()
        CType(Me.dgvCart, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpCartActions.ResumeLayout(False)
        Me.tlpCartActions.PerformLayout()
        Me.tlpCartActionsRow1.ResumeLayout(False)
        Me.pnlTenderPane.ResumeLayout(False)
        Me.tlpTender.ResumeLayout(False)
        Me.tlpTender.PerformLayout()
        Me.tlpCustomer.ResumeLayout(False)
        Me.tlpCustomer.PerformLayout()
        Me.tlpCustomerInfo.ResumeLayout(False)
        Me.tlpCustomerInfo.PerformLayout()
        Me.tlpTotals.ResumeLayout(False)
        Me.tlpTotals.PerformLayout()
        Me.pnlGrandTotalCard.ResumeLayout(False)
        Me.tlpGrandTotal.ResumeLayout(False)
        Me.tlpGrandTotal.PerformLayout()
        Me.tlpMethod.ResumeLayout(False)
        Me.tlpMethod.PerformLayout()
        Me.tlpTendered.ResumeLayout(False)
        Me.tlpTendered.PerformLayout()
        CType(Me.nudTendered, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpChange.ResumeLayout(False)
        Me.tlpChange.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
