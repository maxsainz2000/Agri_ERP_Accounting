<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class VatReliefControl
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
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents pnlFilters As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpFilters As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpFilterLeft As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblType As System.Windows.Forms.Label
    Friend WithEvents cmbType As System.Windows.Forms.ComboBox
    Friend WithEvents lblYear As System.Windows.Forms.Label
    Friend WithEvents numYear As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblMonth As System.Windows.Forms.Label
    Friend WithEvents cmbMonth As System.Windows.Forms.ComboBox
    Friend WithEvents flpFilterRight As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents btnExportCsv As System.Windows.Forms.Button
    Friend WithEvents btnExportPdf As System.Windows.Forms.Button
    Friend WithEvents tlpKpis As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlKpi1 As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpi1 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpi1Title As System.Windows.Forms.Label
    Friend WithEvents lblKpi1Val As System.Windows.Forms.Label
    Friend WithEvents pnlKpi2 As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpi2 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpi2Title As System.Windows.Forms.Label
    Friend WithEvents lblKpi2Val As System.Windows.Forms.Label
    Friend WithEvents pnlKpi3 As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpi3 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpi3Title As System.Windows.Forms.Label
    Friend WithEvents lblKpi3Val As System.Windows.Forms.Label
    Friend WithEvents pnlKpi4 As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpKpi4 As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblKpi4Title As System.Windows.Forms.Label
    Friend WithEvents lblKpi4Val As System.Windows.Forms.Label
    Friend WithEvents tabMain As System.Windows.Forms.TabControl
    Friend WithEvents tabTransactions As System.Windows.Forms.TabPage
    Friend WithEvents dgvRelief As System.Windows.Forms.DataGridView
    Friend WithEvents tabTrend As System.Windows.Forms.TabPage
    Friend WithEvents dgvTrend As System.Windows.Forms.DataGridView

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.pnlFilters = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpFilters = New System.Windows.Forms.TableLayoutPanel()
        Me.flpFilterLeft = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblType = New System.Windows.Forms.Label()
        Me.cmbType = New System.Windows.Forms.ComboBox()
        Me.lblYear = New System.Windows.Forms.Label()
        Me.numYear = New System.Windows.Forms.NumericUpDown()
        Me.lblMonth = New System.Windows.Forms.Label()
        Me.cmbMonth = New System.Windows.Forms.ComboBox()
        Me.flpFilterRight = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.btnExportCsv = New System.Windows.Forms.Button()
        Me.btnExportPdf = New System.Windows.Forms.Button()
        Me.tlpKpis = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlKpi1 = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpi1 = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpi1Title = New System.Windows.Forms.Label()
        Me.lblKpi1Val = New System.Windows.Forms.Label()
        Me.pnlKpi2 = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpi2 = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpi2Title = New System.Windows.Forms.Label()
        Me.lblKpi2Val = New System.Windows.Forms.Label()
        Me.pnlKpi3 = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpi3 = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpi3Title = New System.Windows.Forms.Label()
        Me.lblKpi3Val = New System.Windows.Forms.Label()
        Me.pnlKpi4 = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpKpi4 = New System.Windows.Forms.TableLayoutPanel()
        Me.lblKpi4Title = New System.Windows.Forms.Label()
        Me.lblKpi4Val = New System.Windows.Forms.Label()
        Me.tabMain = New System.Windows.Forms.TabControl()
        Me.tabTransactions = New System.Windows.Forms.TabPage()
        Me.dgvRelief = New System.Windows.Forms.DataGridView()
        Me.tabTrend = New System.Windows.Forms.TabPage()
        Me.dgvTrend = New System.Windows.Forms.DataGridView()
        Me.tlpRoot.SuspendLayout()
        Me.pnlFilters.SuspendLayout()
        Me.tlpFilters.SuspendLayout()
        Me.flpFilterLeft.SuspendLayout()
        CType(Me.numYear, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.flpFilterRight.SuspendLayout()
        Me.tlpKpis.SuspendLayout()
        Me.pnlKpi1.SuspendLayout()
        Me.tlpKpi1.SuspendLayout()
        Me.pnlKpi2.SuspendLayout()
        Me.tlpKpi2.SuspendLayout()
        Me.pnlKpi3.SuspendLayout()
        Me.tlpKpi3.SuspendLayout()
        Me.pnlKpi4.SuspendLayout()
        Me.tlpKpi4.SuspendLayout()
        Me.tabMain.SuspendLayout()
        Me.tabTransactions.SuspendLayout()
        CType(Me.dgvRelief, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tabTrend.SuspendLayout()
        CType(Me.dgvTrend, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 4
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlFilters, 0, 1)
        Me.tlpRoot.Controls.Add(Me.tlpKpis, 0, 2)
        Me.tlpRoot.Controls.Add(Me.tabMain, 0, 3)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.UseMnemonic = False
        Me.lblTitle.Text = "BIR VAT RELIEF"

        Me.pnlFilters.AutoSize = True
        Me.pnlFilters.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlFilters.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlFilters.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlFilters.Name = "pnlFilters"
        Me.pnlFilters.Controls.Add(Me.tlpFilters)

        Me.tlpFilters.AutoSize = True
        Me.tlpFilters.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpFilters.ColumnCount = 2
        Me.tlpFilters.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpFilters.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFilters.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpFilters.Name = "tlpFilters"
        Me.tlpFilters.RowCount = 1
        Me.tlpFilters.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFilters.Controls.Add(Me.flpFilterLeft, 0, 0)
        Me.tlpFilters.Controls.Add(Me.flpFilterRight, 1, 0)

        Me.flpFilterLeft.AutoSize = True
        Me.flpFilterLeft.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpFilterLeft.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpFilterLeft.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpFilterLeft.Margin = New System.Windows.Forms.Padding(0)
        Me.flpFilterLeft.Name = "flpFilterLeft"
        Me.flpFilterLeft.WrapContents = False
        Me.flpFilterLeft.Controls.Add(Me.lblType)
        Me.flpFilterLeft.Controls.Add(Me.cmbType)
        Me.flpFilterLeft.Controls.Add(Me.lblYear)
        Me.flpFilterLeft.Controls.Add(Me.numYear)
        Me.flpFilterLeft.Controls.Add(Me.lblMonth)
        Me.flpFilterLeft.Controls.Add(Me.cmbMonth)

        Me.lblType.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblType.AutoSize = True
        Me.lblType.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblType.Name = "lblType"
        Me.lblType.Text = "List:"

        Me.cmbType.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.cmbType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbType.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.cmbType.Name = "cmbType"
        Me.cmbType.Size = New System.Drawing.Size(230, 24)

        Me.lblYear.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblYear.AutoSize = True
        Me.lblYear.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblYear.Name = "lblYear"
        Me.lblYear.Text = "Year:"

        Me.numYear.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.numYear.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.numYear.Maximum = New Decimal(New Integer() {2100, 0, 0, 0})
        Me.numYear.Minimum = New Decimal(New Integer() {2000, 0, 0, 0})
        Me.numYear.Name = "numYear"
        Me.numYear.Size = New System.Drawing.Size(72, 24)
        Me.numYear.Value = New Decimal(New Integer() {2026, 0, 0, 0})

        Me.lblMonth.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblMonth.AutoSize = True
        Me.lblMonth.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblMonth.Name = "lblMonth"
        Me.lblMonth.Text = "Month:"

        Me.cmbMonth.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.cmbMonth.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbMonth.Margin = New System.Windows.Forms.Padding(0, 3, 0, 3)
        Me.cmbMonth.Name = "cmbMonth"
        Me.cmbMonth.Size = New System.Drawing.Size(124, 24)

        Me.flpFilterRight.AutoSize = True
        Me.flpFilterRight.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpFilterRight.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpFilterRight.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpFilterRight.Margin = New System.Windows.Forms.Padding(8, 0, 0, 0)
        Me.flpFilterRight.Name = "flpFilterRight"
        Me.flpFilterRight.WrapContents = False
        Me.flpFilterRight.Controls.Add(Me.btnRefresh)
        Me.flpFilterRight.Controls.Add(Me.btnExportCsv)
        Me.flpFilterRight.Controls.Add(Me.btnExportPdf)

        Me.btnRefresh.AutoSize = True
        Me.btnRefresh.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.Text = "Refresh"

        Me.btnExportCsv.AutoSize = True
        Me.btnExportCsv.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnExportCsv.Name = "btnExportCsv"
        Me.btnExportCsv.Text = "Export CSV"

        Me.btnExportPdf.AutoSize = True
        Me.btnExportPdf.Margin = New System.Windows.Forms.Padding(0)
        Me.btnExportPdf.Name = "btnExportPdf"
        Me.btnExportPdf.Text = "Export PDF"

        Me.tlpKpis.AutoSize = True
        Me.tlpKpis.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpKpis.ColumnCount = 4
        Me.tlpKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25.0!))
        Me.tlpKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25.0!))
        Me.tlpKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25.0!))
        Me.tlpKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25.0!))
        Me.tlpKpis.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpKpis.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpKpis.Name = "tlpKpis"
        Me.tlpKpis.RowCount = 1
        Me.tlpKpis.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpKpis.Controls.Add(Me.pnlKpi1, 0, 0)
        Me.tlpKpis.Controls.Add(Me.pnlKpi2, 1, 0)
        Me.tlpKpis.Controls.Add(Me.pnlKpi3, 2, 0)
        Me.tlpKpis.Controls.Add(Me.pnlKpi4, 3, 0)

        ConfigureKpiCard(Me.pnlKpi1, "pnlKpi1", New System.Windows.Forms.Padding(0, 0, 6, 0), Me.tlpKpi1, "tlpKpi1", Me.lblKpi1Title, "lblKpi1Title", "Period Record Count", Me.lblKpi1Val, "lblKpi1Val", "0")
        ConfigureKpiCard(Me.pnlKpi2, "pnlKpi2", New System.Windows.Forms.Padding(3, 0, 3, 0), Me.tlpKpi2, "tlpKpi2", Me.lblKpi2Title, "lblKpi2Title", "Total Vatable", Me.lblKpi2Val, "lblKpi2Val", "₱0.00")
        ConfigureKpiCard(Me.pnlKpi3, "pnlKpi3", New System.Windows.Forms.Padding(3, 0, 3, 0), Me.tlpKpi3, "tlpKpi3", Me.lblKpi3Title, "lblKpi3Title", "Total Exempt / Zero-Rated", Me.lblKpi3Val, "lblKpi3Val", "₱0.00")
        ConfigureKpiCard(Me.pnlKpi4, "pnlKpi4", New System.Windows.Forms.Padding(6, 0, 0, 0), Me.tlpKpi4, "tlpKpi4", Me.lblKpi4Title, "lblKpi4Title", "Total VAT", Me.lblKpi4Val, "lblKpi4Val", "₱0.00")

        Me.tabMain.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tabMain.Margin = New System.Windows.Forms.Padding(0)
        Me.tabMain.Name = "tabMain"
        Me.tabMain.Padding = New System.Drawing.Point(12, 4)
        Me.tabMain.Controls.Add(Me.tabTransactions)
        Me.tabMain.Controls.Add(Me.tabTrend)

        Me.tabTransactions.Name = "tabTransactions"
        Me.tabTransactions.Padding = New System.Windows.Forms.Padding(4)
        Me.tabTransactions.Text = "Period Transactions"
        Me.tabTransactions.Controls.Add(Me.dgvRelief)

        Me.dgvRelief.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvRelief.Name = "dgvRelief"

        Me.tabTrend.Name = "tabTrend"
        Me.tabTrend.Padding = New System.Windows.Forms.Padding(4)
        Me.tabTrend.Text = "Trailing 12-Month Trend"
        Me.tabTrend.Controls.Add(Me.dgvTrend)

        Me.dgvTrend.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvTrend.Name = "dgvTrend"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "VatReliefControl"
        Me.Size = New System.Drawing.Size(1015, 574)
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlFilters.ResumeLayout(False)
        Me.tlpFilters.ResumeLayout(False)
        Me.tlpFilters.PerformLayout()
        Me.flpFilterLeft.ResumeLayout(False)
        Me.flpFilterLeft.PerformLayout()
        CType(Me.numYear, System.ComponentModel.ISupportInitialize).EndInit()
        Me.flpFilterRight.ResumeLayout(False)
        Me.flpFilterRight.PerformLayout()
        Me.tlpKpis.ResumeLayout(False)
        Me.tlpKpis.PerformLayout()
        Me.pnlKpi1.ResumeLayout(False)
        Me.tlpKpi1.ResumeLayout(False)
        Me.tlpKpi1.PerformLayout()
        Me.pnlKpi2.ResumeLayout(False)
        Me.tlpKpi2.ResumeLayout(False)
        Me.tlpKpi2.PerformLayout()
        Me.pnlKpi3.ResumeLayout(False)
        Me.tlpKpi3.ResumeLayout(False)
        Me.tlpKpi3.PerformLayout()
        Me.pnlKpi4.ResumeLayout(False)
        Me.tlpKpi4.ResumeLayout(False)
        Me.tlpKpi4.PerformLayout()
        Me.tabMain.ResumeLayout(False)
        Me.tabTransactions.ResumeLayout(False)
        CType(Me.dgvRelief, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tabTrend.ResumeLayout(False)
        CType(Me.dgvTrend, System.ComponentModel.ISupportInitialize).EndInit()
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
        valText As String)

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
        tlp.RowCount = 2
        tlp.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        tlp.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        tlp.Controls.Add(lblTitle, 0, 0)
        tlp.Controls.Add(lblVal, 0, 1)

        lblTitle.AutoSize = True
        lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 2)
        lblTitle.Name = titleName
        lblTitle.Text = titleText

        lblVal.AutoSize = True
        lblVal.Margin = New System.Windows.Forms.Padding(0)
        lblVal.Name = valName
        lblVal.Text = valText
    End Sub
End Class
