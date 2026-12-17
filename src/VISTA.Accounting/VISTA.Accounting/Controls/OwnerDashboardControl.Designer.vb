<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class OwnerDashboardControl
    Inherits System.Windows.Forms.UserControl

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing Then
                CancelPendingRefresh()
            End If
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    Private components As System.ComponentModel.IContainer
    Friend WithEvents tlpRoot As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents tlpHeader As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblHeader As System.Windows.Forms.Label
    Friend WithEvents lblAsOf As System.Windows.Forms.Label
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents insightBanner As VISTA.Accounting.InsightBannerControl
    Friend WithEvents tlpCards As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlPur As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpPur As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblPurTitle As System.Windows.Forms.Label
    Friend WithEvents lblPurHeadline As System.Windows.Forms.Label
    Friend WithEvents lblPurMetricCap As System.Windows.Forms.Label
    Friend WithEvents lblPurBody As System.Windows.Forms.Label
    Friend WithEvents pnlInv As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpInv As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblInvTitle As System.Windows.Forms.Label
    Friend WithEvents lblInvHeadline As System.Windows.Forms.Label
    Friend WithEvents lblInvMetricCap As System.Windows.Forms.Label
    Friend WithEvents lblInvBody As System.Windows.Forms.Label
    Friend WithEvents pnlSales As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpSales As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblSalesTitle As System.Windows.Forms.Label
    Friend WithEvents lblSalesHeadline As System.Windows.Forms.Label
    Friend WithEvents lblSalesMetricCap As System.Windows.Forms.Label
    Friend WithEvents lblSalesBody As System.Windows.Forms.Label
    Friend WithEvents pnlAcc As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpAcc As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblAccTitle As System.Windows.Forms.Label
    Friend WithEvents lblAccHeadline As System.Windows.Forms.Label
    Friend WithEvents lblAccMetricCap As System.Windows.Forms.Label
    Friend WithEvents lblAccBody As System.Windows.Forms.Label
    Friend WithEvents pnlAlertBar As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents lblAlertsSummary As System.Windows.Forms.Label

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.lblHeader = New System.Windows.Forms.Label()
        Me.lblAsOf = New System.Windows.Forms.Label()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.insightBanner = New VISTA.Accounting.InsightBannerControl()
        Me.tlpCards = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlPur = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpPur = New System.Windows.Forms.TableLayoutPanel()
        Me.lblPurTitle = New System.Windows.Forms.Label()
        Me.lblPurHeadline = New System.Windows.Forms.Label()
        Me.lblPurMetricCap = New System.Windows.Forms.Label()
        Me.lblPurBody = New System.Windows.Forms.Label()
        Me.pnlInv = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpInv = New System.Windows.Forms.TableLayoutPanel()
        Me.lblInvTitle = New System.Windows.Forms.Label()
        Me.lblInvHeadline = New System.Windows.Forms.Label()
        Me.lblInvMetricCap = New System.Windows.Forms.Label()
        Me.lblInvBody = New System.Windows.Forms.Label()
        Me.pnlSales = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpSales = New System.Windows.Forms.TableLayoutPanel()
        Me.lblSalesTitle = New System.Windows.Forms.Label()
        Me.lblSalesHeadline = New System.Windows.Forms.Label()
        Me.lblSalesMetricCap = New System.Windows.Forms.Label()
        Me.lblSalesBody = New System.Windows.Forms.Label()
        Me.pnlAcc = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpAcc = New System.Windows.Forms.TableLayoutPanel()
        Me.lblAccTitle = New System.Windows.Forms.Label()
        Me.lblAccHeadline = New System.Windows.Forms.Label()
        Me.lblAccMetricCap = New System.Windows.Forms.Label()
        Me.lblAccBody = New System.Windows.Forms.Label()
        Me.pnlAlertBar = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.lblAlertsSummary = New System.Windows.Forms.Label()
        Me.tlpRoot.SuspendLayout()
        Me.tlpHeader.SuspendLayout()
        Me.tlpCards.SuspendLayout()
        Me.pnlPur.SuspendLayout()
        Me.tlpPur.SuspendLayout()
        Me.pnlInv.SuspendLayout()
        Me.tlpInv.SuspendLayout()
        Me.pnlSales.SuspendLayout()
        Me.tlpSales.SuspendLayout()
        Me.pnlAcc.SuspendLayout()
        Me.tlpAcc.SuspendLayout()
        Me.pnlAlertBar.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 4
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.tlpHeader, 0, 0)
        Me.tlpRoot.Controls.Add(Me.insightBanner, 0, 1)
        Me.tlpRoot.Controls.Add(Me.tlpCards, 0, 2)
        Me.tlpRoot.Controls.Add(Me.pnlAlertBar, 0, 3)

        Me.tlpHeader.AutoSize = True
        Me.tlpHeader.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpHeader.ColumnCount = 3
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpHeader.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpHeader.Name = "tlpHeader"
        Me.tlpHeader.RowCount = 1
        Me.tlpHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Controls.Add(Me.lblHeader, 0, 0)
        Me.tlpHeader.Controls.Add(Me.lblAsOf, 1, 0)
        Me.tlpHeader.Controls.Add(Me.btnRefresh, 2, 0)

        Me.lblHeader.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblHeader.AutoSize = True
        Me.lblHeader.Name = "lblHeader"
        Me.lblHeader.UseMnemonic = False
        Me.lblHeader.Text = "Owner Executive Dashboard"

        Me.lblAsOf.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.lblAsOf.AutoSize = True
        Me.lblAsOf.Margin = New System.Windows.Forms.Padding(8, 0, 12, 0)
        Me.lblAsOf.Name = "lblAsOf"
        Me.lblAsOf.Text = "As of --"

        Me.btnRefresh.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.btnRefresh.AutoSize = True
        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.Text = "Refresh"

        Me.insightBanner.Dock = System.Windows.Forms.DockStyle.Top
        Me.insightBanner.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.insightBanner.Name = "insightBanner"

        Me.tlpCards.ColumnCount = 2
        Me.tlpCards.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tlpCards.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tlpCards.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpCards.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpCards.Name = "tlpCards"
        Me.tlpCards.RowCount = 2
        Me.tlpCards.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tlpCards.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tlpCards.Controls.Add(Me.pnlPur, 0, 0)
        Me.tlpCards.Controls.Add(Me.pnlInv, 1, 0)
        Me.tlpCards.Controls.Add(Me.pnlSales, 0, 1)
        Me.tlpCards.Controls.Add(Me.pnlAcc, 1, 1)

        Me.pnlPur.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlPur.Margin = New System.Windows.Forms.Padding(0, 0, 6, 6)
        Me.pnlPur.Name = "pnlPur"
        Me.pnlPur.Controls.Add(Me.tlpPur)
        ConfigureCardLayout(Me.tlpPur, "tlpPur", Me.lblPurTitle, "lblPurTitle", "Purchasing & Accounts Payable", Me.lblPurHeadline, "lblPurHeadline", "₱0.00", Me.lblPurMetricCap, "lblPurMetricCap", "Unpaid AP Balance", Me.lblPurBody, "lblPurBody")

        Me.pnlInv.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlInv.Margin = New System.Windows.Forms.Padding(6, 0, 0, 6)
        Me.pnlInv.Name = "pnlInv"
        Me.pnlInv.Controls.Add(Me.tlpInv)
        ConfigureCardLayout(Me.tlpInv, "tlpInv", Me.lblInvTitle, "lblInvTitle", "Inventory Valuation & Stock", Me.lblInvHeadline, "lblInvHeadline", "₱0.00", Me.lblInvMetricCap, "lblInvMetricCap", "Total Inventory Valuation", Me.lblInvBody, "lblInvBody")

        Me.pnlSales.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlSales.Margin = New System.Windows.Forms.Padding(0, 6, 6, 0)
        Me.pnlSales.Name = "pnlSales"
        Me.pnlSales.Controls.Add(Me.tlpSales)
        ConfigureCardLayout(Me.tlpSales, "tlpSales", Me.lblSalesTitle, "lblSalesTitle", "Point of Sale & Customer Utang (AR)", Me.lblSalesHeadline, "lblSalesHeadline", "₱0.00", Me.lblSalesMetricCap, "lblSalesMetricCap", "Today Gross Sales (Manila)", Me.lblSalesBody, "lblSalesBody")

        Me.pnlAcc.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlAcc.Margin = New System.Windows.Forms.Padding(6, 6, 0, 0)
        Me.pnlAcc.Name = "pnlAcc"
        Me.pnlAcc.Controls.Add(Me.tlpAcc)
        ConfigureCardLayout(Me.tlpAcc, "tlpAcc", Me.lblAccTitle, "lblAccTitle", "Accounting P&L & BIR Compliance", Me.lblAccHeadline, "lblAccHeadline", "₱0.00", Me.lblAccMetricCap, "lblAccMetricCap", "Month Net Income", Me.lblAccBody, "lblAccBody")

        Me.pnlAlertBar.AutoSize = True
        Me.pnlAlertBar.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlAlertBar.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlAlertBar.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlAlertBar.Name = "pnlAlertBar"
        Me.pnlAlertBar.Controls.Add(Me.lblAlertsSummary)

        Me.lblAlertsSummary.AutoSize = True
        Me.lblAlertsSummary.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lblAlertsSummary.Name = "lblAlertsSummary"
        Me.lblAlertsSummary.UseMnemonic = False
        Me.lblAlertsSummary.Text = "Alerts: Checking..."

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "OwnerDashboardControl"
        Me.Size = New System.Drawing.Size(1015, 567)
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpHeader.ResumeLayout(False)
        Me.tlpHeader.PerformLayout()
        Me.tlpCards.ResumeLayout(False)
        Me.pnlPur.ResumeLayout(False)
        Me.tlpPur.ResumeLayout(False)
        Me.tlpPur.PerformLayout()
        Me.pnlInv.ResumeLayout(False)
        Me.tlpInv.ResumeLayout(False)
        Me.tlpInv.PerformLayout()
        Me.pnlSales.ResumeLayout(False)
        Me.tlpSales.ResumeLayout(False)
        Me.tlpSales.PerformLayout()
        Me.pnlAcc.ResumeLayout(False)
        Me.tlpAcc.ResumeLayout(False)
        Me.tlpAcc.PerformLayout()
        Me.pnlAlertBar.ResumeLayout(False)
        Me.pnlAlertBar.PerformLayout()
        Me.ResumeLayout(False)
    End Sub

    Private Shared Sub ConfigureCardLayout(
        tlp As System.Windows.Forms.TableLayoutPanel,
        tlpName As String,
        lblTitle As System.Windows.Forms.Label,
        titleName As String,
        titleText As String,
        lblHeadline As System.Windows.Forms.Label,
        headlineName As String,
        headlineText As String,
        lblMetricCap As System.Windows.Forms.Label,
        metricCapName As String,
        metricCapText As String,
        lblBody As System.Windows.Forms.Label,
        bodyName As String)

        tlp.ColumnCount = 1
        tlp.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        tlp.Dock = System.Windows.Forms.DockStyle.Fill
        tlp.Name = tlpName
        tlp.RowCount = 4
        tlp.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        tlp.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        tlp.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        tlp.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        tlp.Controls.Add(lblTitle, 0, 0)
        tlp.Controls.Add(lblHeadline, 0, 1)
        tlp.Controls.Add(lblMetricCap, 0, 2)
        tlp.Controls.Add(lblBody, 0, 3)

        lblTitle.AutoSize = True
        lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 2)
        lblTitle.Name = titleName
        lblTitle.UseMnemonic = False
        lblTitle.Text = titleText

        lblHeadline.AutoSize = True
        lblHeadline.Margin = New System.Windows.Forms.Padding(0, 0, 0, 2)
        lblHeadline.Name = headlineName
        lblHeadline.UseMnemonic = False
        lblHeadline.Text = headlineText

        lblMetricCap.AutoSize = True
        lblMetricCap.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        lblMetricCap.Name = metricCapName
        lblMetricCap.UseMnemonic = False
        lblMetricCap.Text = metricCapText

        lblBody.Dock = System.Windows.Forms.DockStyle.Fill
        lblBody.Margin = New System.Windows.Forms.Padding(0)
        lblBody.Name = bodyName
        lblBody.UseMnemonic = False
        lblBody.Text = "Loading..."
    End Sub
End Class
