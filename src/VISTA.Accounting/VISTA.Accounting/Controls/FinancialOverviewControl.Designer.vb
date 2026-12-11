<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class FinancialOverviewControl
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
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents lblPeriodBanner As System.Windows.Forms.Label
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents insightBanner As VISTA.Accounting.InsightBannerControl
    Friend WithEvents tlpKpis As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlCard1 As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpCard1 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpi1Title As System.Windows.Forms.Label
    Friend WithEvents lblKpi1Val As System.Windows.Forms.Label
    Friend WithEvents lblKpi1Sub As System.Windows.Forms.Label
    Friend WithEvents pnlCard2 As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpCard2 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpi2Title As System.Windows.Forms.Label
    Friend WithEvents lblKpi2Val As System.Windows.Forms.Label
    Friend WithEvents lblKpi2Sub As System.Windows.Forms.Label
    Friend WithEvents pnlCard3 As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpCard3 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpi3Title As System.Windows.Forms.Label
    Friend WithEvents lblKpi3Val As System.Windows.Forms.Label
    Friend WithEvents lblKpi3Sub As System.Windows.Forms.Label
    Friend WithEvents pnlCard4 As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpCard4 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpi4Title As System.Windows.Forms.Label
    Friend WithEvents lblKpi4Val As System.Windows.Forms.Label
    Friend WithEvents lblKpi4Sub As System.Windows.Forms.Label
    Friend WithEvents pnlCard5 As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpCard5 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpi5Title As System.Windows.Forms.Label
    Friend WithEvents lblKpi5Val As System.Windows.Forms.Label
    Friend WithEvents lblKpi5Sub As System.Windows.Forms.Label
    Friend WithEvents pnlCard6 As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpCard6 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpi6Title As System.Windows.Forms.Label
    Friend WithEvents lblKpi6Val As System.Windows.Forms.Label
    Friend WithEvents lblKpi6Sub As System.Windows.Forms.Label
    Friend WithEvents tlpMiddle As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents trendChart As VISTA.Accounting.AccountingTrendBarChartControl
    Friend WithEvents pnlTopProducts As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpTopProducts As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTopTitle As System.Windows.Forms.Label
    Friend WithEvents dgvTopProducts As System.Windows.Forms.DataGridView
    Friend WithEvents pnlAlerts As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpAlerts As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblAlertsTitle As System.Windows.Forms.Label
    Friend WithEvents lstAlerts As System.Windows.Forms.ListBox

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.lblPeriodBanner = New System.Windows.Forms.Label()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.insightBanner = New VISTA.Accounting.InsightBannerControl()
        Me.tlpKpis = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlCard1 = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpCard1 = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpi1Title = New System.Windows.Forms.Label()
        Me.lblKpi1Val = New System.Windows.Forms.Label()
        Me.lblKpi1Sub = New System.Windows.Forms.Label()
        Me.pnlCard2 = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpCard2 = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpi2Title = New System.Windows.Forms.Label()
        Me.lblKpi2Val = New System.Windows.Forms.Label()
        Me.lblKpi2Sub = New System.Windows.Forms.Label()
        Me.pnlCard3 = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpCard3 = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpi3Title = New System.Windows.Forms.Label()
        Me.lblKpi3Val = New System.Windows.Forms.Label()
        Me.lblKpi3Sub = New System.Windows.Forms.Label()
        Me.pnlCard4 = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpCard4 = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpi4Title = New System.Windows.Forms.Label()
        Me.lblKpi4Val = New System.Windows.Forms.Label()
        Me.lblKpi4Sub = New System.Windows.Forms.Label()
        Me.pnlCard5 = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpCard5 = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpi5Title = New System.Windows.Forms.Label()
        Me.lblKpi5Val = New System.Windows.Forms.Label()
        Me.lblKpi5Sub = New System.Windows.Forms.Label()
        Me.pnlCard6 = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpCard6 = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpi6Title = New System.Windows.Forms.Label()
        Me.lblKpi6Val = New System.Windows.Forms.Label()
        Me.lblKpi6Sub = New System.Windows.Forms.Label()
        Me.tlpMiddle = New System.Windows.Forms.TableLayoutPanel()
        Me.trendChart = New VISTA.Accounting.AccountingTrendBarChartControl()
        Me.pnlTopProducts = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpTopProducts = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTopTitle = New System.Windows.Forms.Label()
        Me.dgvTopProducts = New System.Windows.Forms.DataGridView()
        Me.pnlAlerts = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpAlerts = New System.Windows.Forms.TableLayoutPanel()
        Me.lblAlertsTitle = New System.Windows.Forms.Label()
        Me.lstAlerts = New System.Windows.Forms.ListBox()
        Me.tlpRoot.SuspendLayout()
        Me.tlpHeader.SuspendLayout()
        Me.tlpKpis.SuspendLayout()
        Me.pnlCard1.SuspendLayout()
        Me.tlpCard1.SuspendLayout()
        Me.pnlCard2.SuspendLayout()
        Me.tlpCard2.SuspendLayout()
        Me.pnlCard3.SuspendLayout()
        Me.tlpCard3.SuspendLayout()
        Me.pnlCard4.SuspendLayout()
        Me.tlpCard4.SuspendLayout()
        Me.pnlCard5.SuspendLayout()
        Me.tlpCard5.SuspendLayout()
        Me.pnlCard6.SuspendLayout()
        Me.tlpCard6.SuspendLayout()
        Me.tlpMiddle.SuspendLayout()
        Me.pnlTopProducts.SuspendLayout()
        Me.tlpTopProducts.SuspendLayout()
        CType(Me.dgvTopProducts, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pnlAlerts.SuspendLayout()
        Me.tlpAlerts.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 5
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 64.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 36.0!))
        Me.tlpRoot.Controls.Add(Me.tlpHeader, 0, 0)
        Me.tlpRoot.Controls.Add(Me.insightBanner, 0, 1)
        Me.tlpRoot.Controls.Add(Me.tlpKpis, 0, 2)
        Me.tlpRoot.Controls.Add(Me.tlpMiddle, 0, 3)
        Me.tlpRoot.Controls.Add(Me.pnlAlerts, 0, 4)

        Me.tlpHeader.AutoSize = True
        Me.tlpHeader.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpHeader.ColumnCount = 3
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpHeader.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.tlpHeader.Name = "tlpHeader"
        Me.tlpHeader.RowCount = 1
        Me.tlpHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpHeader.Controls.Add(Me.lblPeriodBanner, 1, 0)
        Me.tlpHeader.Controls.Add(Me.btnRefresh, 2, 0)

        Me.lblTitle.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblTitle.AutoSize = True
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.UseMnemonic = False
        Me.lblTitle.Text = "Financial Overview"

        Me.lblPeriodBanner.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.lblPeriodBanner.AutoSize = True
        Me.lblPeriodBanner.Margin = New System.Windows.Forms.Padding(8, 0, 12, 0)
        Me.lblPeriodBanner.Padding = New System.Windows.Forms.Padding(8, 4, 8, 4)
        Me.lblPeriodBanner.Name = "lblPeriodBanner"
        Me.lblPeriodBanner.UseMnemonic = False
        Me.lblPeriodBanner.Text = "Period Status"

        Me.btnRefresh.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.btnRefresh.AutoSize = True
        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.Text = "Refresh"

        Me.insightBanner.Dock = System.Windows.Forms.DockStyle.Top
        Me.insightBanner.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.insightBanner.Name = "insightBanner"

        Me.tlpKpis.AutoSize = True
        Me.tlpKpis.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpKpis.ColumnCount = 3
        Me.tlpKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33!))
        Me.tlpKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33!))
        Me.tlpKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.34!))
        Me.tlpKpis.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpKpis.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.tlpKpis.Name = "tlpKpis"
        Me.tlpKpis.RowCount = 2
        Me.tlpKpis.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpKpis.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpKpis.Controls.Add(Me.pnlCard1, 0, 0)
        Me.tlpKpis.Controls.Add(Me.pnlCard2, 1, 0)
        Me.tlpKpis.Controls.Add(Me.pnlCard3, 2, 0)
        Me.tlpKpis.Controls.Add(Me.pnlCard4, 0, 1)
        Me.tlpKpis.Controls.Add(Me.pnlCard5, 1, 1)
        Me.tlpKpis.Controls.Add(Me.pnlCard6, 2, 1)

        ConfigureKpiCard(Me.pnlCard1, "pnlCard1", New System.Windows.Forms.Padding(0, 0, 6, 6), Me.tlpCard1, "tlpCard1", Me.lblKpi1Title, "lblKpi1Title", "Net Sales (Ex-VAT)", Me.lblKpi1Val, "lblKpi1Val", Me.lblKpi1Sub, "lblKpi1Sub")
        ConfigureKpiCard(Me.pnlCard2, "pnlCard2", New System.Windows.Forms.Padding(3, 0, 3, 6), Me.tlpCard2, "tlpCard2", Me.lblKpi2Title, "lblKpi2Title", "Gross Margin", Me.lblKpi2Val, "lblKpi2Val", Me.lblKpi2Sub, "lblKpi2Sub")
        ConfigureKpiCard(Me.pnlCard3, "pnlCard3", New System.Windows.Forms.Padding(6, 0, 0, 6), Me.tlpCard3, "tlpCard3", Me.lblKpi3Title, "lblKpi3Title", "Net Income", Me.lblKpi3Val, "lblKpi3Val", Me.lblKpi3Sub, "lblKpi3Sub")
        ConfigureKpiCard(Me.pnlCard4, "pnlCard4", New System.Windows.Forms.Padding(0, 0, 6, 0), Me.tlpCard4, "tlpCard4", Me.lblKpi4Title, "lblKpi4Title", "Customer Utang AR", Me.lblKpi4Val, "lblKpi4Val", Me.lblKpi4Sub, "lblKpi4Sub")
        ConfigureKpiCard(Me.pnlCard5, "pnlCard5", New System.Windows.Forms.Padding(3, 0, 3, 0), Me.tlpCard5, "tlpCard5", Me.lblKpi5Title, "lblKpi5Title", "Supplier Accounts Payable", Me.lblKpi5Val, "lblKpi5Val", Me.lblKpi5Sub, "lblKpi5Sub")
        ConfigureKpiCard(Me.pnlCard6, "pnlCard6", New System.Windows.Forms.Padding(6, 0, 0, 0), Me.tlpCard6, "tlpCard6", Me.lblKpi6Title, "lblKpi6Title", "Live BIR Tax Estimate", Me.lblKpi6Val, "lblKpi6Val", Me.lblKpi6Sub, "lblKpi6Sub")

        Me.tlpMiddle.ColumnCount = 2
        Me.tlpMiddle.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 60.0!))
        Me.tlpMiddle.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 40.0!))
        Me.tlpMiddle.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpMiddle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.tlpMiddle.Name = "tlpMiddle"
        Me.tlpMiddle.RowCount = 1
        Me.tlpMiddle.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpMiddle.Controls.Add(Me.trendChart, 0, 0)
        Me.tlpMiddle.Controls.Add(Me.pnlTopProducts, 1, 0)

        Me.trendChart.Dock = System.Windows.Forms.DockStyle.Fill
        Me.trendChart.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.trendChart.Name = "trendChart"

        Me.pnlTopProducts.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlTopProducts.Margin = New System.Windows.Forms.Padding(6, 0, 0, 0)
        Me.pnlTopProducts.Name = "pnlTopProducts"
        Me.pnlTopProducts.Controls.Add(Me.tlpTopProducts)

        Me.tlpTopProducts.ColumnCount = 1
        Me.tlpTopProducts.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTopProducts.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpTopProducts.Name = "tlpTopProducts"
        Me.tlpTopProducts.RowCount = 2
        Me.tlpTopProducts.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTopProducts.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTopProducts.Controls.Add(Me.lblTopTitle, 0, 0)
        Me.tlpTopProducts.Controls.Add(Me.dgvTopProducts, 0, 1)

        Me.lblTopTitle.AutoSize = True
        Me.lblTopTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblTopTitle.Name = "lblTopTitle"
        Me.lblTopTitle.UseMnemonic = False
        Me.lblTopTitle.Text = "Top-5 Products (Current Month)"

        Me.dgvTopProducts.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvTopProducts.Margin = New System.Windows.Forms.Padding(0)
        Me.dgvTopProducts.Name = "dgvTopProducts"

        Me.pnlAlerts.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlAlerts.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlAlerts.Name = "pnlAlerts"
        Me.pnlAlerts.Controls.Add(Me.tlpAlerts)

        Me.tlpAlerts.ColumnCount = 1
        Me.tlpAlerts.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpAlerts.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpAlerts.Name = "tlpAlerts"
        Me.tlpAlerts.RowCount = 2
        Me.tlpAlerts.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpAlerts.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpAlerts.Controls.Add(Me.lblAlertsTitle, 0, 0)
        Me.tlpAlerts.Controls.Add(Me.lstAlerts, 0, 1)

        Me.lblAlertsTitle.AutoSize = True
        Me.lblAlertsTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblAlertsTitle.Name = "lblAlertsTitle"
        Me.lblAlertsTitle.UseMnemonic = False
        Me.lblAlertsTitle.Text = "Automated Early-Warning Alerts"

        Me.lstAlerts.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.lstAlerts.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lstAlerts.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed
        Me.lstAlerts.ItemHeight = 22
        Me.lstAlerts.Margin = New System.Windows.Forms.Padding(0)
        Me.lstAlerts.Name = "lstAlerts"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "FinancialOverviewControl"
        Me.Size = New System.Drawing.Size(1015, 574)
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpHeader.ResumeLayout(False)
        Me.tlpHeader.PerformLayout()
        Me.tlpKpis.ResumeLayout(False)
        Me.tlpKpis.PerformLayout()
        Me.pnlCard1.ResumeLayout(False)
        Me.tlpCard1.ResumeLayout(False)
        Me.tlpCard1.PerformLayout()
        Me.pnlCard2.ResumeLayout(False)
        Me.tlpCard2.ResumeLayout(False)
        Me.tlpCard2.PerformLayout()
        Me.pnlCard3.ResumeLayout(False)
        Me.tlpCard3.ResumeLayout(False)
        Me.tlpCard3.PerformLayout()
        Me.pnlCard4.ResumeLayout(False)
        Me.tlpCard4.ResumeLayout(False)
        Me.tlpCard4.PerformLayout()
        Me.pnlCard5.ResumeLayout(False)
        Me.tlpCard5.ResumeLayout(False)
        Me.tlpCard5.PerformLayout()
        Me.pnlCard6.ResumeLayout(False)
        Me.tlpCard6.ResumeLayout(False)
        Me.tlpCard6.PerformLayout()
        Me.tlpMiddle.ResumeLayout(False)
        Me.pnlTopProducts.ResumeLayout(False)
        Me.tlpTopProducts.ResumeLayout(False)
        Me.tlpTopProducts.PerformLayout()
        CType(Me.dgvTopProducts, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pnlAlerts.ResumeLayout(False)
        Me.tlpAlerts.ResumeLayout(False)
        Me.tlpAlerts.PerformLayout()
        Me.ResumeLayout(False)
    End Sub

    Private Shared Sub ConfigureKpiCard(
        card As Global.VISTA.Shared.UI.VistaCardPanel,
        cardName As String,
        cardMargin As System.Windows.Forms.Padding,
        tlp As System.Windows.Forms.TableLayoutPanel,
        tlpName As String,
        lblTitle As System.Windows.Forms.Label,
        titleName As String,
        titleText As String,
        lblVal As System.Windows.Forms.Label,
        valName As String,
        lblSub As System.Windows.Forms.Label,
        subName As String)

        card.AutoSize = True
        card.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        card.Dock = System.Windows.Forms.DockStyle.Fill
        card.Margin = cardMargin
        card.Name = cardName
        card.Controls.Add(tlp)

        tlp.AutoSize = True
        tlp.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        tlp.ColumnCount = 1
        tlp.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        tlp.Dock = System.Windows.Forms.DockStyle.Fill
        tlp.Name = tlpName
        tlp.RowCount = 3
        tlp.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        tlp.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        tlp.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        tlp.Controls.Add(lblTitle, 0, 0)
        tlp.Controls.Add(lblVal, 0, 1)
        tlp.Controls.Add(lblSub, 0, 2)

        lblTitle.AutoSize = True
        lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 1)
        lblTitle.Name = titleName
        lblTitle.UseMnemonic = False
        lblTitle.Text = titleText

        lblVal.AutoSize = True
        lblVal.Margin = New System.Windows.Forms.Padding(0, 0, 0, 1)
        lblVal.Name = valName
        lblVal.UseMnemonic = False
        lblVal.Text = "₱0.00"

        lblSub.AutoSize = True
        lblSub.Margin = New System.Windows.Forms.Padding(0)
        lblSub.Name = subName
        lblSub.UseMnemonic = False
        lblSub.Text = "--"
    End Sub
End Class
