<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class StockDashboardControl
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
    Friend WithEvents tblKpis As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents tblKpiRow1 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents tblKpiRow2 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlKpiSkus As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpiSkus As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpiSkusCap As System.Windows.Forms.Label
    Friend WithEvents lblKpiSkusVal As System.Windows.Forms.Label
    Friend WithEvents pnlKpiValue As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpiValue As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpiValueCap As System.Windows.Forms.Label
    Friend WithEvents lblKpiValueVal As System.Windows.Forms.Label
    Friend WithEvents pnlKpiCritical As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpiCritical As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpiCriticalCap As System.Windows.Forms.Label
    Friend WithEvents lblKpiCriticalVal As System.Windows.Forms.Label
    Friend WithEvents pnlKpiLow As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpiLow As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpiLowCap As System.Windows.Forms.Label
    Friend WithEvents lblKpiLowVal As System.Windows.Forms.Label
    Friend WithEvents pnlKpiNearExp As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpiNearExp As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpiNearExpCap As System.Windows.Forms.Label
    Friend WithEvents lblKpiNearExpVal As System.Windows.Forms.Label
    Friend WithEvents pnlKpiExpired As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpiExpired As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpiExpiredCap As System.Windows.Forms.Label
    Friend WithEvents lblKpiExpiredVal As System.Windows.Forms.Label
    Friend WithEvents pnlKpiShrinkage As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpiShrinkage As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpiShrinkageCap As System.Windows.Forms.Label
    Friend WithEvents lblKpiShrinkageVal As System.Windows.Forms.Label
    Friend WithEvents pnlToolbarCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpToolbar As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlToolbarLeft As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents pnlToolbarRight As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblCategoryFilter As System.Windows.Forms.Label
    Friend WithEvents cboCategory As System.Windows.Forms.ComboBox
    Friend WithEvents lblModeFilter As System.Windows.Forms.Label
    Friend WithEvents cboFilterMode As System.Windows.Forms.ComboBox
    Friend WithEvents btnViewDetail As System.Windows.Forms.Button
    Friend WithEvents btnAlertSettings As System.Windows.Forms.Button
    Friend WithEvents btnRequestRestock As System.Windows.Forms.Button
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents btnExportTools As System.Windows.Forms.Button
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvStock As System.Windows.Forms.DataGridView
    Friend WithEvents stateOverlay As Global.VISTA.Shared.UI.VistaStateOverlay

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tblRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.tblKpis = New System.Windows.Forms.TableLayoutPanel()
        Me.tblKpiRow1 = New System.Windows.Forms.TableLayoutPanel()
        Me.tblKpiRow2 = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlKpiSkus = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpiSkus = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpiSkusCap = New System.Windows.Forms.Label()
        Me.lblKpiSkusVal = New System.Windows.Forms.Label()
        Me.pnlKpiValue = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpiValue = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpiValueCap = New System.Windows.Forms.Label()
        Me.lblKpiValueVal = New System.Windows.Forms.Label()
        Me.pnlKpiCritical = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpiCritical = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpiCriticalCap = New System.Windows.Forms.Label()
        Me.lblKpiCriticalVal = New System.Windows.Forms.Label()
        Me.pnlKpiLow = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpiLow = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpiLowCap = New System.Windows.Forms.Label()
        Me.lblKpiLowVal = New System.Windows.Forms.Label()
        Me.pnlKpiNearExp = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpiNearExp = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpiNearExpCap = New System.Windows.Forms.Label()
        Me.lblKpiNearExpVal = New System.Windows.Forms.Label()
        Me.pnlKpiExpired = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpiExpired = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpiExpiredCap = New System.Windows.Forms.Label()
        Me.lblKpiExpiredVal = New System.Windows.Forms.Label()
        Me.pnlKpiShrinkage = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpiShrinkage = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpiShrinkageCap = New System.Windows.Forms.Label()
        Me.lblKpiShrinkageVal = New System.Windows.Forms.Label()
        Me.pnlToolbarCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpToolbar = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlToolbarLeft = New System.Windows.Forms.FlowLayoutPanel()
        Me.pnlToolbarRight = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblCategoryFilter = New System.Windows.Forms.Label()
        Me.cboCategory = New System.Windows.Forms.ComboBox()
        Me.lblModeFilter = New System.Windows.Forms.Label()
        Me.cboFilterMode = New System.Windows.Forms.ComboBox()
        Me.btnViewDetail = New System.Windows.Forms.Button()
        Me.btnAlertSettings = New System.Windows.Forms.Button()
        Me.btnRequestRestock = New System.Windows.Forms.Button()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.btnExportTools = New System.Windows.Forms.Button()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvStock = New System.Windows.Forms.DataGridView()
        Me.stateOverlay = New Global.VISTA.Shared.UI.VistaStateOverlay()
        CType(Me.dgvStock, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tblRoot.SuspendLayout()
        Me.tblKpis.SuspendLayout()
        Me.tblKpiRow1.SuspendLayout()
        Me.tblKpiRow2.SuspendLayout()
        Me.pnlToolbarCard.SuspendLayout()
        Me.tlpToolbar.SuspendLayout()
        Me.pnlToolbarLeft.SuspendLayout()
        Me.pnlToolbarRight.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        Me.SuspendLayout()

        Me.tblRoot.Name = "tblRoot"
        Me.tblRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tblRoot.ColumnCount = 1
        Me.tblRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tblRoot.RowCount = 3
        Me.tblRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tblRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tblRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tblRoot.Controls.Add(Me.tblKpis, 0, 0)
        Me.tblRoot.Controls.Add(Me.pnlToolbarCard, 0, 1)
        Me.tblRoot.Controls.Add(Me.pnlGridCard, 0, 2)

        Me.tblKpis.AutoSize = True
        Me.tblKpis.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tblKpis.Name = "tblKpis"
        Me.tblKpis.Dock = System.Windows.Forms.DockStyle.Top
        Me.tblKpis.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.tblKpis.ColumnCount = 1
        Me.tblKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tblKpis.RowCount = 2
        Me.tblKpis.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tblKpis.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tblKpis.Controls.Add(Me.tblKpiRow1, 0, 0)
        Me.tblKpis.Controls.Add(Me.tblKpiRow2, 0, 1)

        Me.tblKpiRow1.AutoSize = True
        Me.tblKpiRow1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tblKpiRow1.Name = "tblKpiRow1"
        Me.tblKpiRow1.Dock = System.Windows.Forms.DockStyle.Top
        Me.tblKpiRow1.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.tblKpiRow1.ColumnCount = 4
        Me.tblKpiRow1.RowCount = 1
        Me.tblKpiRow1.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        For i As Integer = 0 To 3
            Me.tblKpiRow1.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25.0!))
        Next
        Me.tblKpiRow1.Controls.Add(Me.pnlKpiSkus, 0, 0)
        Me.tblKpiRow1.Controls.Add(Me.pnlKpiValue, 1, 0)
        Me.tblKpiRow1.Controls.Add(Me.pnlKpiCritical, 2, 0)
        Me.tblKpiRow1.Controls.Add(Me.pnlKpiLow, 3, 0)

        Me.tblKpiRow2.AutoSize = True
        Me.tblKpiRow2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tblKpiRow2.Name = "tblKpiRow2"
        Me.tblKpiRow2.Dock = System.Windows.Forms.DockStyle.Top
        Me.tblKpiRow2.Margin = New System.Windows.Forms.Padding(0)
        Me.tblKpiRow2.ColumnCount = 3
        Me.tblKpiRow2.RowCount = 1
        Me.tblKpiRow2.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        For i As Integer = 0 To 2
            Me.tblKpiRow2.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333!))
        Next
        Me.tblKpiRow2.Controls.Add(Me.pnlKpiNearExp, 0, 0)
        Me.tblKpiRow2.Controls.Add(Me.pnlKpiExpired, 1, 0)
        Me.tblKpiRow2.Controls.Add(Me.pnlKpiShrinkage, 2, 0)

        SetupKpiCard(Me.pnlKpiSkus, Me.tlpKpiSkus, Me.lblKpiSkusCap, Me.lblKpiSkusVal, "pnlKpiSkus", "tlpKpiSkus", "lblKpiSkusCap", "lblKpiSkusVal", "Total Active SKUs", "0", New System.Windows.Forms.Padding(0, 0, 6, 0))
        SetupKpiCard(Me.pnlKpiValue, Me.tlpKpiValue, Me.lblKpiValueCap, Me.lblKpiValueVal, "pnlKpiValue", "tlpKpiValue", "lblKpiValueCap", "lblKpiValueVal", "Total Stock Value", "₱0.00", New System.Windows.Forms.Padding(0, 0, 6, 0))
        SetupKpiCard(Me.pnlKpiCritical, Me.tlpKpiCritical, Me.lblKpiCriticalCap, Me.lblKpiCriticalVal, "pnlKpiCritical", "tlpKpiCritical", "lblKpiCriticalCap", "lblKpiCriticalVal", "Critical Stockout", "0", New System.Windows.Forms.Padding(0, 0, 6, 0))
        SetupKpiCard(Me.pnlKpiLow, Me.tlpKpiLow, Me.lblKpiLowCap, Me.lblKpiLowVal, "pnlKpiLow", "tlpKpiLow", "lblKpiLowCap", "lblKpiLowVal", "Low-Stock Items", "0", New System.Windows.Forms.Padding(0))
        SetupKpiCard(Me.pnlKpiNearExp, Me.tlpKpiNearExp, Me.lblKpiNearExpCap, Me.lblKpiNearExpVal, "pnlKpiNearExp", "tlpKpiNearExp", "lblKpiNearExpCap", "lblKpiNearExpVal", "Near-Expiry Batches", "0", New System.Windows.Forms.Padding(0, 0, 6, 0))
        SetupKpiCard(Me.pnlKpiExpired, Me.tlpKpiExpired, Me.lblKpiExpiredCap, Me.lblKpiExpiredVal, "pnlKpiExpired", "tlpKpiExpired", "lblKpiExpiredCap", "lblKpiExpiredVal", "Expired Batches", "0", New System.Windows.Forms.Padding(0, 0, 6, 0))
        SetupKpiCard(Me.pnlKpiShrinkage, Me.tlpKpiShrinkage, Me.lblKpiShrinkageCap, Me.lblKpiShrinkageVal, "pnlKpiShrinkage", "tlpKpiShrinkage", "lblKpiShrinkageCap", "lblKpiShrinkageVal", "Monthly Shrinkage (PHT)", "₱0.00", New System.Windows.Forms.Padding(0))

        Me.pnlToolbarCard.AutoSize = True
        Me.pnlToolbarCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlToolbarCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlToolbarCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlToolbarCard.Name = "pnlToolbarCard"
        Me.pnlToolbarCard.Controls.Add(Me.tlpToolbar)

        Me.tlpToolbar.AutoSize = True
        Me.tlpToolbar.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpToolbar.ColumnCount = 2
        Me.tlpToolbar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpToolbar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpToolbar.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpToolbar.Margin = New System.Windows.Forms.Padding(0)
        Me.tlpToolbar.Name = "tlpToolbar"
        Me.tlpToolbar.RowCount = 1
        Me.tlpToolbar.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpToolbar.Controls.Add(Me.pnlToolbarLeft, 0, 0)
        Me.tlpToolbar.Controls.Add(Me.pnlToolbarRight, 1, 0)

        Me.pnlToolbarLeft.AutoSize = True
        Me.pnlToolbarLeft.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlToolbarLeft.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlToolbarLeft.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.pnlToolbarLeft.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlToolbarLeft.Name = "pnlToolbarLeft"
        Me.pnlToolbarLeft.WrapContents = False
        Me.pnlToolbarLeft.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.lblCategoryFilter, Me.cboCategory, Me.lblModeFilter, Me.cboFilterMode,
            Me.btnViewDetail, Me.btnAlertSettings, Me.btnRequestRestock
        })

        Me.pnlToolbarRight.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.pnlToolbarRight.AutoSize = True
        Me.pnlToolbarRight.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlToolbarRight.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.pnlToolbarRight.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlToolbarRight.Name = "pnlToolbarRight"
        Me.pnlToolbarRight.WrapContents = False
        Me.pnlToolbarRight.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.btnRefresh, Me.btnExportTools
        })

        Me.lblCategoryFilter.Name = "lblCategoryFilter"
        Me.lblCategoryFilter.AutoSize = True
        Me.lblCategoryFilter.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblCategoryFilter.Text = "Category:"

        Me.cboCategory.Name = "cboCategory"
        Me.cboCategory.Margin = New System.Windows.Forms.Padding(0, 3, 6, 3)
        Me.cboCategory.Size = New System.Drawing.Size(124, 24)
        Me.cboCategory.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList

        Me.lblModeFilter.Name = "lblModeFilter"
        Me.lblModeFilter.AutoSize = True
        Me.lblModeFilter.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblModeFilter.Text = "View:"

        Me.cboFilterMode.Name = "cboFilterMode"
        Me.cboFilterMode.FormattingEnabled = True
        Me.cboFilterMode.Margin = New System.Windows.Forms.Padding(0, 3, 8, 3)
        Me.cboFilterMode.Size = New System.Drawing.Size(124, 24)
        Me.cboFilterMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList

        Me.btnViewDetail.Name = "btnViewDetail"
        Me.btnViewDetail.AutoSize = True
        Me.btnViewDetail.Margin = New System.Windows.Forms.Padding(0, 0, 4, 0)
        Me.btnViewDetail.Text = "View Detail"

        Me.btnAlertSettings.Name = "btnAlertSettings"
        Me.btnAlertSettings.AutoSize = True
        Me.btnAlertSettings.Margin = New System.Windows.Forms.Padding(0, 0, 4, 0)
        Me.btnAlertSettings.Text = "Alert Settings"

        Me.btnRequestRestock.Name = "btnRequestRestock"
        Me.btnRequestRestock.AutoSize = True
        Me.btnRequestRestock.Margin = New System.Windows.Forms.Padding(0, 0, 4, 0)
        Me.btnRequestRestock.Text = "Request Restock"

        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.AutoSize = True
        Me.btnRefresh.Margin = New System.Windows.Forms.Padding(0, 0, 4, 0)
        Me.btnRefresh.Text = "Refresh"

        Me.btnExportTools.Name = "btnExportTools"
        Me.btnExportTools.AutoSize = True
        Me.btnExportTools.Margin = New System.Windows.Forms.Padding(0)
        Me.btnExportTools.Text = "Tools ▾"

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvStock)
        Me.pnlGridCard.Controls.Add(Me.stateOverlay)

        Me.dgvStock.Name = "dgvStock"
        Me.dgvStock.Dock = System.Windows.Forms.DockStyle.Fill

        Me.stateOverlay.Name = "stateOverlay"
        Me.stateOverlay.Dock = System.Windows.Forms.DockStyle.Fill
        Me.stateOverlay.Visible = False

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Name = "StockDashboardControl"
        Me.Size = New System.Drawing.Size(990, 560)
        Me.Controls.Add(Me.tblRoot)
        CType(Me.dgvStock, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tblRoot.ResumeLayout(False)
        Me.tblRoot.PerformLayout()
        Me.tblKpis.ResumeLayout(False)
        Me.tblKpis.PerformLayout()
        Me.tblKpiRow1.ResumeLayout(False)
        Me.tblKpiRow1.PerformLayout()
        Me.tblKpiRow2.ResumeLayout(False)
        Me.tblKpiRow2.PerformLayout()
        Me.pnlToolbarCard.ResumeLayout(False)
        Me.pnlToolbarCard.PerformLayout()
        Me.tlpToolbar.ResumeLayout(False)
        Me.tlpToolbar.PerformLayout()
        Me.pnlToolbarLeft.ResumeLayout(False)
        Me.pnlToolbarLeft.PerformLayout()
        Me.pnlToolbarRight.ResumeLayout(False)
        Me.pnlToolbarRight.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub

    Private Sub SetupKpiCard(
        card As Global.VISTA.Shared.UI.VistaCardPanel,
        tlp As System.Windows.Forms.TableLayoutPanel,
        cap As System.Windows.Forms.Label,
        val As System.Windows.Forms.Label,
        cardName As String,
        tlpName As String,
        capName As String,
        valName As String,
        capText As String,
        valText As String,
        cardMargin As System.Windows.Forms.Padding)

        card.Name = cardName
        card.AutoSize = True
        card.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        card.Dock = System.Windows.Forms.DockStyle.Fill
        card.Margin = cardMargin

        tlp.AutoSize = True
        tlp.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        tlp.ColumnCount = 1
        tlp.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        tlp.Dock = System.Windows.Forms.DockStyle.Fill
        tlp.Name = tlpName
        tlp.RowCount = 2
        tlp.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        tlp.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        tlp.Controls.Add(cap, 0, 0)
        tlp.Controls.Add(val, 0, 1)

        cap.AutoSize = True
        cap.Margin = New System.Windows.Forms.Padding(0, 0, 0, 2)
        cap.Name = capName
        cap.Text = capText

        val.AutoSize = True
        val.Margin = New System.Windows.Forms.Padding(0)
        val.Name = valName
        val.Text = valText

        card.Controls.Add(tlp)
    End Sub
End Class
