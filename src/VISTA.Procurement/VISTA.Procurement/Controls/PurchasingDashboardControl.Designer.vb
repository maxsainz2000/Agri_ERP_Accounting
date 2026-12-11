<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class PurchasingDashboardControl
    Inherits System.Windows.Forms.UserControl

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    Private components As System.ComponentModel.IContainer
    Friend WithEvents tblRoot As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents tlpHeader As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents flpHeaderActions As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnCostAlerts As System.Windows.Forms.Button
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents tblKpis As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlKpiAp As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpiAp As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpiApCap As System.Windows.Forms.Label
    Friend WithEvents lblKpiApVal As System.Windows.Forms.Label
    Friend WithEvents pnlKpiOverdue As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpiOverdue As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpiOverdueCap As System.Windows.Forms.Label
    Friend WithEvents lblKpiOverdueVal As System.Windows.Forms.Label
    Friend WithEvents pnlKpiPending As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpiPending As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpiPendingCap As System.Windows.Forms.Label
    Friend WithEvents lblKpiPendingVal As System.Windows.Forms.Label
    Friend WithEvents pnlKpiReorders As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpiReorders As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpiReordersCap As System.Windows.Forms.Label
    Friend WithEvents lblKpiReordersVal As System.Windows.Forms.Label
    Friend WithEvents pnlKpiVendors As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpiVendors As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpiVendorsCap As System.Windows.Forms.Label
    Friend WithEvents lblKpiVendorsVal As System.Windows.Forms.Label
    Friend WithEvents tblMiddle As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents spendBarChart As SpendBarChartControl
    Friend WithEvents pnlTopVendorsCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpTopVendors As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTopVendors As System.Windows.Forms.Label
    Friend WithEvents dgvTopVendors As System.Windows.Forms.DataGridView
    Friend WithEvents pnlPendingCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpPending As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblPendingDeliveries As System.Windows.Forms.Label
    Friend WithEvents dgvPendingDeliveries As System.Windows.Forms.DataGridView

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tblRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.flpHeaderActions = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnCostAlerts = New System.Windows.Forms.Button()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.tblKpis = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlKpiAp = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpiAp = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpiApCap = New System.Windows.Forms.Label()
        Me.lblKpiApVal = New System.Windows.Forms.Label()
        Me.pnlKpiOverdue = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpiOverdue = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpiOverdueCap = New System.Windows.Forms.Label()
        Me.lblKpiOverdueVal = New System.Windows.Forms.Label()
        Me.pnlKpiPending = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpiPending = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpiPendingCap = New System.Windows.Forms.Label()
        Me.lblKpiPendingVal = New System.Windows.Forms.Label()
        Me.pnlKpiReorders = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpiReorders = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpiReordersCap = New System.Windows.Forms.Label()
        Me.lblKpiReordersVal = New System.Windows.Forms.Label()
        Me.pnlKpiVendors = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpiVendors = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpiVendorsCap = New System.Windows.Forms.Label()
        Me.lblKpiVendorsVal = New System.Windows.Forms.Label()
        Me.tblMiddle = New System.Windows.Forms.TableLayoutPanel()
        Me.spendBarChart = New SpendBarChartControl()
        Me.pnlTopVendorsCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpTopVendors = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTopVendors = New System.Windows.Forms.Label()
        Me.dgvTopVendors = New System.Windows.Forms.DataGridView()
        Me.pnlPendingCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpPending = New System.Windows.Forms.TableLayoutPanel()
        Me.lblPendingDeliveries = New System.Windows.Forms.Label()
        Me.dgvPendingDeliveries = New System.Windows.Forms.DataGridView()
        CType(Me.dgvTopVendors, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dgvPendingDeliveries, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tblRoot.SuspendLayout()
        Me.tlpHeader.SuspendLayout()
        Me.flpHeaderActions.SuspendLayout()
        Me.tblKpis.SuspendLayout()
        Me.tblMiddle.SuspendLayout()
        Me.pnlTopVendorsCard.SuspendLayout()
        Me.tlpTopVendors.SuspendLayout()
        Me.pnlPendingCard.SuspendLayout()
        Me.tlpPending.SuspendLayout()
        Me.SuspendLayout()

        Me.tblRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tblRoot.Name = "tblRoot"
        Me.tblRoot.ColumnCount = 1
        Me.tblRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tblRoot.RowCount = 4
        Me.tblRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tblRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 88.0!))
        Me.tblRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 212.0!))
        Me.tblRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))

        Me.tlpHeader.AutoSize = True
        Me.tlpHeader.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpHeader.ColumnCount = 2
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpHeader.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.tlpHeader.Name = "tlpHeader"
        Me.tlpHeader.RowCount = 1
        Me.tlpHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpHeader.Controls.Add(Me.flpHeaderActions, 1, 0)

        Me.lblTitle.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblTitle.AutoSize = True
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Procurement Overview"

        Me.flpHeaderActions.AutoSize = True
        Me.flpHeaderActions.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpHeaderActions.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpHeaderActions.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpHeaderActions.Margin = New System.Windows.Forms.Padding(0)
        Me.flpHeaderActions.Name = "flpHeaderActions"
        Me.flpHeaderActions.WrapContents = False
        Me.flpHeaderActions.Controls.Add(Me.btnCostAlerts)
        Me.flpHeaderActions.Controls.Add(Me.btnRefresh)

        Me.btnCostAlerts.AutoSize = True
        Me.btnCostAlerts.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnCostAlerts.Name = "btnCostAlerts"
        Me.btnCostAlerts.Text = "Cost Alerts (0)"

        Me.btnRefresh.AutoSize = True
        Me.btnRefresh.Margin = New System.Windows.Forms.Padding(0)
        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.Text = "Refresh"

        Me.tblKpis.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tblKpis.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.tblKpis.Name = "tblKpis"
        Me.tblKpis.ColumnCount = 5
        Me.tblKpis.RowCount = 1
        Me.tblKpis.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        For i As Integer = 0 To 4
            Me.tblKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 20.0!))
        Next
        ConfigureKpiCard(Me.pnlKpiAp, "pnlKpiAp", New System.Windows.Forms.Padding(0, 0, 4, 0), Me.tlpKpiAp, "tlpKpiAp", Me.lblKpiApCap, "lblKpiApCap", "Outstanding AP", Me.lblKpiApVal, "lblKpiApVal", "₱0.00")
        ConfigureKpiCard(Me.pnlKpiOverdue, "pnlKpiOverdue", New System.Windows.Forms.Padding(4, 0, 4, 0), Me.tlpKpiOverdue, "tlpKpiOverdue", Me.lblKpiOverdueCap, "lblKpiOverdueCap", "Overdue AP", Me.lblKpiOverdueVal, "lblKpiOverdueVal", "₱0.00")
        ConfigureKpiCard(Me.pnlKpiPending, "pnlKpiPending", New System.Windows.Forms.Padding(4, 0, 4, 0), Me.tlpKpiPending, "tlpKpiPending", Me.lblKpiPendingCap, "lblKpiPendingCap", "Pending Deliveries", Me.lblKpiPendingVal, "lblKpiPendingVal", "0")
        ConfigureKpiCard(Me.pnlKpiReorders, "pnlKpiReorders", New System.Windows.Forms.Padding(4, 0, 4, 0), Me.tlpKpiReorders, "tlpKpiReorders", Me.lblKpiReordersCap, "lblKpiReordersCap", "Pending Reorders", Me.lblKpiReordersVal, "lblKpiReordersVal", "0")
        ConfigureKpiCard(Me.pnlKpiVendors, "pnlKpiVendors", New System.Windows.Forms.Padding(4, 0, 0, 0), Me.tlpKpiVendors, "tlpKpiVendors", Me.lblKpiVendorsCap, "lblKpiVendorsCap", "Active Vendors", Me.lblKpiVendorsVal, "lblKpiVendorsVal", "0")
        Me.tblKpis.Controls.Add(Me.pnlKpiAp, 0, 0)
        Me.tblKpis.Controls.Add(Me.pnlKpiOverdue, 1, 0)
        Me.tblKpis.Controls.Add(Me.pnlKpiPending, 2, 0)
        Me.tblKpis.Controls.Add(Me.pnlKpiReorders, 3, 0)
        Me.tblKpis.Controls.Add(Me.pnlKpiVendors, 4, 0)

        Me.tblMiddle.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tblMiddle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.tblMiddle.Name = "tblMiddle"
        Me.tblMiddle.ColumnCount = 2
        Me.tblMiddle.RowCount = 1
        Me.tblMiddle.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tblMiddle.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 46.0!))
        Me.tblMiddle.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 54.0!))

        Me.spendBarChart.Dock = System.Windows.Forms.DockStyle.Fill
        Me.spendBarChart.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.spendBarChart.Name = "spendBarChart"

        Me.pnlTopVendorsCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlTopVendorsCard.Margin = New System.Windows.Forms.Padding(6, 0, 0, 0)
        Me.pnlTopVendorsCard.Name = "pnlTopVendorsCard"
        Me.pnlTopVendorsCard.Controls.Add(Me.tlpTopVendors)

        Me.tlpTopVendors.ColumnCount = 1
        Me.tlpTopVendors.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTopVendors.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpTopVendors.Name = "tlpTopVendors"
        Me.tlpTopVendors.RowCount = 2
        Me.tlpTopVendors.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTopVendors.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTopVendors.Controls.Add(Me.lblTopVendors, 0, 0)
        Me.tlpTopVendors.Controls.Add(Me.dgvTopVendors, 0, 1)

        Me.lblTopVendors.AutoSize = True
        Me.lblTopVendors.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblTopVendors.Name = "lblTopVendors"
        Me.lblTopVendors.Text = "Top 5 Vendors"

        Me.dgvTopVendors.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvTopVendors.Margin = New System.Windows.Forms.Padding(0)
        Me.dgvTopVendors.Name = "dgvTopVendors"

        Me.tblMiddle.Controls.Add(Me.spendBarChart, 0, 0)
        Me.tblMiddle.Controls.Add(Me.pnlTopVendorsCard, 1, 0)

        Me.pnlPendingCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlPendingCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlPendingCard.Name = "pnlPendingCard"
        Me.pnlPendingCard.Controls.Add(Me.tlpPending)

        Me.tlpPending.ColumnCount = 1
        Me.tlpPending.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpPending.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpPending.Name = "tlpPending"
        Me.tlpPending.RowCount = 2
        Me.tlpPending.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpPending.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpPending.Controls.Add(Me.lblPendingDeliveries, 0, 0)
        Me.tlpPending.Controls.Add(Me.dgvPendingDeliveries, 0, 1)

        Me.lblPendingDeliveries.AutoSize = True
        Me.lblPendingDeliveries.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblPendingDeliveries.Name = "lblPendingDeliveries"
        Me.lblPendingDeliveries.Text = "Pending Deliveries"

        Me.dgvPendingDeliveries.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvPendingDeliveries.Margin = New System.Windows.Forms.Padding(0)
        Me.dgvPendingDeliveries.Name = "dgvPendingDeliveries"

        Me.tblRoot.Controls.Add(Me.tlpHeader, 0, 0)
        Me.tblRoot.Controls.Add(Me.tblKpis, 0, 1)
        Me.tblRoot.Controls.Add(Me.tblMiddle, 0, 2)
        Me.tblRoot.Controls.Add(Me.pnlPendingCard, 0, 3)

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tblRoot)
        Me.Name = "PurchasingDashboardControl"
        Me.Size = New System.Drawing.Size(990, 560)
        CType(Me.dgvTopVendors, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dgvPendingDeliveries, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tblRoot.ResumeLayout(False)
        Me.tblRoot.PerformLayout()
        Me.tlpHeader.ResumeLayout(False)
        Me.tlpHeader.PerformLayout()
        Me.flpHeaderActions.ResumeLayout(False)
        Me.flpHeaderActions.PerformLayout()
        Me.tblKpis.ResumeLayout(False)
        Me.tblMiddle.ResumeLayout(False)
        Me.pnlTopVendorsCard.ResumeLayout(False)
        Me.tlpTopVendors.ResumeLayout(False)
        Me.tlpTopVendors.PerformLayout()
        Me.pnlPendingCard.ResumeLayout(False)
        Me.tlpPending.ResumeLayout(False)
        Me.tlpPending.PerformLayout()
        Me.ResumeLayout(False)
    End Sub

    Private Shared Sub ConfigureKpiCard(
        card As Global.VISTA.Shared.UI.VistaCardPanel,
        cardName As String,
        cardMargin As System.Windows.Forms.Padding,
        tlp As System.Windows.Forms.TableLayoutPanel,
        tlpName As String,
        cap As System.Windows.Forms.Label,
        capName As String,
        caption As String,
        val As System.Windows.Forms.Label,
        valName As String,
        initialValue As String)

        card.Dock = DockStyle.Fill
        card.Margin = cardMargin
        card.Name = cardName
        tlp.ColumnCount = 1
        tlp.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        tlp.Dock = DockStyle.Fill
        tlp.Name = tlpName
        tlp.RowCount = 2
        tlp.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        tlp.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))

        cap.AutoSize = True
        cap.Margin = New System.Windows.Forms.Padding(0, 0, 0, 2)
        cap.Name = capName
        cap.Text = caption

        val.Dock = DockStyle.Fill
        val.Margin = New System.Windows.Forms.Padding(0)
        val.Name = valName
        val.Text = initialValue
        val.TextAlign = ContentAlignment.MiddleLeft

        tlp.Controls.Add(cap, 0, 0)
        tlp.Controls.Add(val, 0, 1)
        card.Controls.Add(tlp)
    End Sub
End Class
