<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class IncomeStatementControl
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
    Friend WithEvents flpHeaderActions As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnRecordExpense As System.Windows.Forms.Button
    Friend WithEvents btnManagePeriods As System.Windows.Forms.Button
    Friend WithEvents pnlFilters As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpFilters As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpFilterLeft As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents rdoMonthly As System.Windows.Forms.RadioButton
    Friend WithEvents rdoQuarterly As System.Windows.Forms.RadioButton
    Friend WithEvents rdoAnnual As System.Windows.Forms.RadioButton
    Friend WithEvents lblYear As System.Windows.Forms.Label
    Friend WithEvents numYear As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblPeriod As System.Windows.Forms.Label
    Friend WithEvents cmbPeriod As System.Windows.Forms.ComboBox
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents flpFilterRight As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnExportTools As System.Windows.Forms.Button
    Friend WithEvents insightBanner As VISTA.Accounting.InsightBannerControl
    Friend WithEvents tabMain As System.Windows.Forms.TabControl
    Friend WithEvents tabStatement As System.Windows.Forms.TabPage
    Friend WithEvents dgvStatement As System.Windows.Forms.DataGridView
    Friend WithEvents tabMargins As System.Windows.Forms.TabPage
    Friend WithEvents dgvMargins As System.Windows.Forms.DataGridView
    Friend WithEvents tabExpenses As System.Windows.Forms.TabPage
    Friend WithEvents tlpExpenses As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpExpenseFilter As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblCategory As System.Windows.Forms.Label
    Friend WithEvents cmbCategory As System.Windows.Forms.ComboBox
    Friend WithEvents dgvExpenses As System.Windows.Forms.DataGridView

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.flpHeaderActions = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnRecordExpense = New System.Windows.Forms.Button()
        Me.btnManagePeriods = New System.Windows.Forms.Button()
        Me.pnlFilters = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpFilters = New System.Windows.Forms.TableLayoutPanel()
        Me.flpFilterLeft = New System.Windows.Forms.FlowLayoutPanel()
        Me.rdoMonthly = New System.Windows.Forms.RadioButton()
        Me.rdoQuarterly = New System.Windows.Forms.RadioButton()
        Me.rdoAnnual = New System.Windows.Forms.RadioButton()
        Me.lblYear = New System.Windows.Forms.Label()
        Me.numYear = New System.Windows.Forms.NumericUpDown()
        Me.lblPeriod = New System.Windows.Forms.Label()
        Me.cmbPeriod = New System.Windows.Forms.ComboBox()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.flpFilterRight = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnExportTools = New System.Windows.Forms.Button()
        Me.insightBanner = New VISTA.Accounting.InsightBannerControl()
        Me.tabMain = New System.Windows.Forms.TabControl()
        Me.tabStatement = New System.Windows.Forms.TabPage()
        Me.dgvStatement = New System.Windows.Forms.DataGridView()
        Me.tabMargins = New System.Windows.Forms.TabPage()
        Me.dgvMargins = New System.Windows.Forms.DataGridView()
        Me.tabExpenses = New System.Windows.Forms.TabPage()
        Me.tlpExpenses = New System.Windows.Forms.TableLayoutPanel()
        Me.flpExpenseFilter = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblCategory = New System.Windows.Forms.Label()
        Me.cmbCategory = New System.Windows.Forms.ComboBox()
        Me.dgvExpenses = New System.Windows.Forms.DataGridView()
        Me.tlpRoot.SuspendLayout()
        Me.tlpHeader.SuspendLayout()
        Me.flpHeaderActions.SuspendLayout()
        Me.pnlFilters.SuspendLayout()
        Me.tlpFilters.SuspendLayout()
        Me.flpFilterLeft.SuspendLayout()
        Me.flpFilterRight.SuspendLayout()
        CType(Me.numYear, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tabMain.SuspendLayout()
        Me.tabStatement.SuspendLayout()
        CType(Me.dgvStatement, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tabMargins.SuspendLayout()
        CType(Me.dgvMargins, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tabExpenses.SuspendLayout()
        Me.tlpExpenses.SuspendLayout()
        Me.flpExpenseFilter.SuspendLayout()
        CType(Me.dgvExpenses, System.ComponentModel.ISupportInitialize).BeginInit()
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
        Me.tlpRoot.Controls.Add(Me.tlpHeader, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlFilters, 0, 1)
        Me.tlpRoot.Controls.Add(Me.insightBanner, 0, 2)
        Me.tlpRoot.Controls.Add(Me.tabMain, 0, 3)

        Me.tlpHeader.AutoSize = True
        Me.tlpHeader.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpHeader.ColumnCount = 2
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpHeader.Margin = New System.Windows.Forms.Padding(0, 0, 0, 2)
        Me.tlpHeader.Name = "tlpHeader"
        Me.tlpHeader.RowCount = 1
        Me.tlpHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpHeader.Controls.Add(Me.flpHeaderActions, 1, 0)

        Me.lblTitle.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblTitle.AutoSize = True
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.UseMnemonic = False
        Me.lblTitle.Text = "Income Statement (P&L)"

        Me.flpHeaderActions.AutoSize = True
        Me.flpHeaderActions.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpHeaderActions.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpHeaderActions.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpHeaderActions.Margin = New System.Windows.Forms.Padding(0)
        Me.flpHeaderActions.Name = "flpHeaderActions"
        Me.flpHeaderActions.WrapContents = False
        Me.flpHeaderActions.Controls.Add(Me.btnRecordExpense)
        Me.flpHeaderActions.Controls.Add(Me.btnManagePeriods)

        Me.btnRecordExpense.AutoSize = True
        Me.btnRecordExpense.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnRecordExpense.Name = "btnRecordExpense"
        Me.btnRecordExpense.Text = "+ Record Operating Expense..."

        Me.btnManagePeriods.AutoSize = True
        Me.btnManagePeriods.Margin = New System.Windows.Forms.Padding(0)
        Me.btnManagePeriods.Name = "btnManagePeriods"
        Me.btnManagePeriods.Text = "Financial Periods..."

        Me.pnlFilters.AutoSize = True
        Me.pnlFilters.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlFilters.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlFilters.Margin = New System.Windows.Forms.Padding(0, 0, 0, 2)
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
        Me.flpFilterLeft.Controls.Add(Me.rdoMonthly)
        Me.flpFilterLeft.Controls.Add(Me.rdoQuarterly)
        Me.flpFilterLeft.Controls.Add(Me.rdoAnnual)
        Me.flpFilterLeft.Controls.Add(Me.lblYear)
        Me.flpFilterLeft.Controls.Add(Me.numYear)
        Me.flpFilterLeft.Controls.Add(Me.lblPeriod)
        Me.flpFilterLeft.Controls.Add(Me.cmbPeriod)
        Me.flpFilterLeft.Controls.Add(Me.btnRefresh)

        Me.rdoMonthly.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.rdoMonthly.AutoSize = False
        Me.rdoMonthly.Margin = New System.Windows.Forms.Padding(0, 3, 6, 3)
        Me.rdoMonthly.Name = "rdoMonthly"
        Me.rdoMonthly.Size = New System.Drawing.Size(82, 22)
        Me.rdoMonthly.Text = "Monthly"

        Me.rdoQuarterly.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.rdoQuarterly.AutoSize = False
        Me.rdoQuarterly.Margin = New System.Windows.Forms.Padding(0, 3, 6, 3)
        Me.rdoQuarterly.Name = "rdoQuarterly"
        Me.rdoQuarterly.Size = New System.Drawing.Size(90, 22)
        Me.rdoQuarterly.Text = "Quarterly"

        Me.rdoAnnual.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.rdoAnnual.AutoSize = False
        Me.rdoAnnual.Margin = New System.Windows.Forms.Padding(0, 3, 10, 3)
        Me.rdoAnnual.Name = "rdoAnnual"
        Me.rdoAnnual.Size = New System.Drawing.Size(74, 22)
        Me.rdoAnnual.Text = "Annual"

        Me.lblYear.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblYear.AutoSize = True
        Me.lblYear.Margin = New System.Windows.Forms.Padding(0, 4, 4, 4)
        Me.lblYear.Name = "lblYear"
        Me.lblYear.Text = "Year:"

        Me.numYear.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.numYear.Margin = New System.Windows.Forms.Padding(0, 3, 10, 3)
        Me.numYear.Maximum = New Decimal(New Integer() {2100, 0, 0, 0})
        Me.numYear.Minimum = New Decimal(New Integer() {2000, 0, 0, 0})
        Me.numYear.Name = "numYear"
        Me.numYear.Size = New System.Drawing.Size(72, 24)
        Me.numYear.Value = New Decimal(New Integer() {2026, 0, 0, 0})

        Me.lblPeriod.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblPeriod.AutoSize = True
        Me.lblPeriod.Margin = New System.Windows.Forms.Padding(0, 4, 4, 4)
        Me.lblPeriod.Name = "lblPeriod"
        Me.lblPeriod.Text = "Period:"

        Me.cmbPeriod.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.cmbPeriod.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbPeriod.Margin = New System.Windows.Forms.Padding(0, 3, 10, 3)
        Me.cmbPeriod.Name = "cmbPeriod"
        Me.cmbPeriod.Size = New System.Drawing.Size(126, 24)

        Me.btnRefresh.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.btnRefresh.AutoSize = True
        Me.btnRefresh.Margin = New System.Windows.Forms.Padding(0)
        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.Text = "Refresh"

        Me.flpFilterRight.AutoSize = True
        Me.flpFilterRight.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpFilterRight.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpFilterRight.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpFilterRight.Margin = New System.Windows.Forms.Padding(8, 0, 0, 0)
        Me.flpFilterRight.Name = "flpFilterRight"
        Me.flpFilterRight.WrapContents = False
        Me.flpFilterRight.Controls.Add(Me.btnExportTools)

        Me.btnExportTools.AutoSize = True
        Me.btnExportTools.Margin = New System.Windows.Forms.Padding(0)
        Me.btnExportTools.Name = "btnExportTools"
        Me.btnExportTools.Text = "Export / Tools ▾"

        Me.insightBanner.Dock = System.Windows.Forms.DockStyle.Top
        Me.insightBanner.Margin = New System.Windows.Forms.Padding(0, 0, 0, 2)
        Me.insightBanner.Name = "insightBanner"

        Me.tabMain.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tabMain.Margin = New System.Windows.Forms.Padding(0)
        Me.tabMain.Name = "tabMain"
        Me.tabMain.Padding = New System.Drawing.Point(12, 4)
        Me.tabMain.Controls.Add(Me.tabStatement)
        Me.tabMain.Controls.Add(Me.tabMargins)
        Me.tabMain.Controls.Add(Me.tabExpenses)

        Me.tabStatement.Name = "tabStatement"
        Me.tabStatement.Padding = New System.Windows.Forms.Padding(2)
        Me.tabStatement.Text = "P&L Statement"
        Me.tabStatement.Controls.Add(Me.dgvStatement)

        Me.dgvStatement.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvStatement.Name = "dgvStatement"

        Me.tabMargins.Name = "tabMargins"
        Me.tabMargins.Padding = New System.Windows.Forms.Padding(4)
        Me.tabMargins.Text = "Per-Product Margins"
        Me.tabMargins.Controls.Add(Me.dgvMargins)

        Me.dgvMargins.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvMargins.Name = "dgvMargins"

        Me.tabExpenses.Name = "tabExpenses"
        Me.tabExpenses.Padding = New System.Windows.Forms.Padding(4)
        Me.tabExpenses.Text = "Operating & Shrinkage Expenses"
        Me.tabExpenses.Controls.Add(Me.tlpExpenses)

        Me.tlpExpenses.ColumnCount = 1
        Me.tlpExpenses.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpExpenses.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpExpenses.Name = "tlpExpenses"
        Me.tlpExpenses.RowCount = 2
        Me.tlpExpenses.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpExpenses.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpExpenses.Controls.Add(Me.flpExpenseFilter, 0, 0)
        Me.tlpExpenses.Controls.Add(Me.dgvExpenses, 0, 1)

        Me.flpExpenseFilter.AutoSize = True
        Me.flpExpenseFilter.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpExpenseFilter.Dock = System.Windows.Forms.DockStyle.Top
        Me.flpExpenseFilter.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpExpenseFilter.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.flpExpenseFilter.Name = "flpExpenseFilter"
        Me.flpExpenseFilter.WrapContents = False
        Me.flpExpenseFilter.Controls.Add(Me.lblCategory)
        Me.flpExpenseFilter.Controls.Add(Me.cmbCategory)

        Me.lblCategory.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblCategory.AutoSize = True
        Me.lblCategory.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblCategory.Name = "lblCategory"
        Me.lblCategory.Text = "Category:"

        Me.cmbCategory.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.cmbCategory.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbCategory.Margin = New System.Windows.Forms.Padding(0, 2, 0, 2)
        Me.cmbCategory.Name = "cmbCategory"
        Me.cmbCategory.Size = New System.Drawing.Size(148, 24)

        Me.dgvExpenses.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvExpenses.Name = "dgvExpenses"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "IncomeStatementControl"
        Me.Size = New System.Drawing.Size(1015, 567)
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpHeader.ResumeLayout(False)
        Me.tlpHeader.PerformLayout()
        Me.flpHeaderActions.ResumeLayout(False)
        Me.flpHeaderActions.PerformLayout()
        Me.pnlFilters.ResumeLayout(False)
        Me.tlpFilters.ResumeLayout(False)
        Me.tlpFilters.PerformLayout()
        Me.flpFilterLeft.ResumeLayout(False)
        Me.flpFilterLeft.PerformLayout()
        Me.flpFilterRight.ResumeLayout(False)
        Me.flpFilterRight.PerformLayout()
        CType(Me.numYear, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tabMain.ResumeLayout(False)
        Me.tabStatement.ResumeLayout(False)
        CType(Me.dgvStatement, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tabMargins.ResumeLayout(False)
        CType(Me.dgvMargins, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tabExpenses.ResumeLayout(False)
        Me.tlpExpenses.ResumeLayout(False)
        Me.tlpExpenses.PerformLayout()
        Me.flpExpenseFilter.ResumeLayout(False)
        Me.flpExpenseFilter.PerformLayout()
        CType(Me.dgvExpenses, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
    End Sub
End Class
