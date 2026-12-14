<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class DailySummaryControl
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
    Friend WithEvents tlpRoot As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlToolbar As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents flpToolbar As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents cboMode As System.Windows.Forms.ComboBox
    Friend WithEvents dtpDate As System.Windows.Forms.DateTimePicker
    Friend WithEvents nudYear As System.Windows.Forms.NumericUpDown
    Friend WithEvents nudMonth As System.Windows.Forms.NumericUpDown
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents lblPeriodLabel As System.Windows.Forms.Label
    Friend WithEvents tblKpis As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents tabSummary As System.Windows.Forms.TabControl
    Friend WithEvents tpBreakdown As System.Windows.Forms.TabPage
    Friend WithEvents tpReferences As System.Windows.Forms.TabPage
    Friend WithEvents pnlReferencesCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvReferences As System.Windows.Forms.DataGridView
    Friend WithEvents tblGrids As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlLeftCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpLeft As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblBreakdownTitle As System.Windows.Forms.Label
    Friend WithEvents dgvBreakdown As System.Windows.Forms.DataGridView
    Friend WithEvents pnlRightCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpRight As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTopTitle As System.Windows.Forms.Label
    Friend WithEvents dgvTopProducts As System.Windows.Forms.DataGridView

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlToolbar = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.flpToolbar = New System.Windows.Forms.FlowLayoutPanel()
        Me.cboMode = New System.Windows.Forms.ComboBox()
        Me.dtpDate = New System.Windows.Forms.DateTimePicker()
        Me.nudYear = New System.Windows.Forms.NumericUpDown()
        Me.nudMonth = New System.Windows.Forms.NumericUpDown()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.lblPeriodLabel = New System.Windows.Forms.Label()
        Me.tblKpis = New System.Windows.Forms.TableLayoutPanel()
        Me.tabSummary = New System.Windows.Forms.TabControl()
        Me.tpBreakdown = New System.Windows.Forms.TabPage()
        Me.tpReferences = New System.Windows.Forms.TabPage()
        Me.pnlReferencesCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvReferences = New System.Windows.Forms.DataGridView()
        Me.tblGrids = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlLeftCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpLeft = New System.Windows.Forms.TableLayoutPanel()
        Me.lblBreakdownTitle = New System.Windows.Forms.Label()
        Me.dgvBreakdown = New System.Windows.Forms.DataGridView()
        Me.pnlRightCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpRight = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTopTitle = New System.Windows.Forms.Label()
        Me.dgvTopProducts = New System.Windows.Forms.DataGridView()

        Me.tlpRoot.SuspendLayout()
        Me.pnlToolbar.SuspendLayout()
        Me.flpToolbar.SuspendLayout()
        CType(Me.nudYear, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudMonth, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tabSummary.SuspendLayout()
        Me.tpBreakdown.SuspendLayout()
        Me.tpReferences.SuspendLayout()
        Me.pnlReferencesCard.SuspendLayout()
        CType(Me.dgvReferences, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tblGrids.SuspendLayout()
        Me.pnlLeftCard.SuspendLayout()
        Me.tlpLeft.SuspendLayout()
        CType(Me.dgvBreakdown, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pnlRightCard.SuspendLayout()
        Me.tlpRight.SuspendLayout()
        CType(Me.dgvTopProducts, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 3
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 106.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Controls.Add(Me.pnlToolbar, 0, 0)
        Me.tlpRoot.Controls.Add(Me.tblKpis, 0, 1)
        Me.tlpRoot.Controls.Add(Me.tabSummary, 0, 2)

        Me.pnlToolbar.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlToolbar.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlToolbar.Name = "pnlToolbar"
        Me.pnlToolbar.Size = New System.Drawing.Size(1016, 54)
        Me.pnlToolbar.Controls.Add(Me.flpToolbar)

        Me.flpToolbar.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpToolbar.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpToolbar.Name = "flpToolbar"
        Me.flpToolbar.WrapContents = False
        Me.flpToolbar.Controls.Add(Me.cboMode)
        Me.flpToolbar.Controls.Add(Me.dtpDate)
        Me.flpToolbar.Controls.Add(Me.nudYear)
        Me.flpToolbar.Controls.Add(Me.nudMonth)
        Me.flpToolbar.Controls.Add(Me.btnRefresh)
        Me.flpToolbar.Controls.Add(Me.lblPeriodLabel)

        Me.cboMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboMode.Margin = New System.Windows.Forms.Padding(0, 4, 8, 0)
        Me.cboMode.Name = "cboMode"
        Me.cboMode.Size = New System.Drawing.Size(120, 24)

        Me.dtpDate.Format = System.Windows.Forms.DateTimePickerFormat.Short
        Me.dtpDate.Margin = New System.Windows.Forms.Padding(0, 4, 8, 0)
        Me.dtpDate.Name = "dtpDate"
        Me.dtpDate.Size = New System.Drawing.Size(130, 24)

        Me.nudYear.Margin = New System.Windows.Forms.Padding(0, 4, 6, 0)
        Me.nudYear.Maximum = New Decimal(New Integer() {2100, 0, 0, 0})
        Me.nudYear.Minimum = New Decimal(New Integer() {2020, 0, 0, 0})
        Me.nudYear.Name = "nudYear"
        Me.nudYear.Size = New System.Drawing.Size(72, 24)
        Me.nudYear.Value = New Decimal(New Integer() {2026, 0, 0, 0})
        Me.nudYear.Visible = False

        Me.nudMonth.Margin = New System.Windows.Forms.Padding(0, 4, 8, 0)
        Me.nudMonth.Maximum = New Decimal(New Integer() {12, 0, 0, 0})
        Me.nudMonth.Minimum = New Decimal(New Integer() {1, 0, 0, 0})
        Me.nudMonth.Name = "nudMonth"
        Me.nudMonth.Size = New System.Drawing.Size(52, 24)
        Me.nudMonth.Value = New Decimal(New Integer() {12, 0, 0, 0})
        Me.nudMonth.Visible = False

        Me.btnRefresh.Margin = New System.Windows.Forms.Padding(0, 1, 12, 0)
        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.Size = New System.Drawing.Size(96, 32)
        Me.btnRefresh.Text = "Refresh"

        Me.lblPeriodLabel.AutoSize = True
        Me.lblPeriodLabel.Margin = New System.Windows.Forms.Padding(0, 7, 0, 0)
        Me.lblPeriodLabel.Name = "lblPeriodLabel"
        Me.lblPeriodLabel.Text = "Period: -"

        Me.tblKpis.ColumnCount = 4
        Me.tblKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25.0!))
        Me.tblKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25.0!))
        Me.tblKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25.0!))
        Me.tblKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25.0!))
        Me.tblKpis.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tblKpis.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.tblKpis.Name = "tblKpis"
        Me.tblKpis.RowCount = 1
        Me.tblKpis.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))

        Me.tabSummary.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tabSummary.Margin = New System.Windows.Forms.Padding(0)
        Me.tabSummary.Name = "tabSummary"
        Me.tabSummary.Padding = New System.Drawing.Point(16, 4)
        Me.tabSummary.SelectedIndex = 0
        Me.tabSummary.Controls.Add(Me.tpBreakdown)
        Me.tabSummary.Controls.Add(Me.tpReferences)

        Me.tpBreakdown.Controls.Add(Me.tblGrids)
        Me.tpBreakdown.Name = "tpBreakdown"
        Me.tpBreakdown.Padding = New System.Windows.Forms.Padding(6)
        Me.tpBreakdown.Text = "Breakdown & Top Products"

        Me.tpReferences.Controls.Add(Me.pnlReferencesCard)
        Me.tpReferences.Name = "tpReferences"
        Me.tpReferences.Padding = New System.Windows.Forms.Padding(6)
        Me.tpReferences.Text = "Period Reference Numbers"

        Me.pnlReferencesCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlReferencesCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlReferencesCard.Name = "pnlReferencesCard"
        Me.pnlReferencesCard.Controls.Add(Me.dgvReferences)

        Me.dgvReferences.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvReferences.Margin = New System.Windows.Forms.Padding(0)
        Me.dgvReferences.Name = "dgvReferences"

        Me.tblGrids.ColumnCount = 3
        Me.tblGrids.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tblGrids.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 12.0!))
        Me.tblGrids.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tblGrids.Controls.Add(Me.pnlLeftCard, 0, 0)
        Me.tblGrids.Controls.Add(Me.pnlRightCard, 2, 0)
        Me.tblGrids.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tblGrids.Margin = New System.Windows.Forms.Padding(0)
        Me.tblGrids.Name = "tblGrids"
        Me.tblGrids.RowCount = 1
        Me.tblGrids.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))

        Me.pnlLeftCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlLeftCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlLeftCard.Name = "pnlLeftCard"
        Me.pnlLeftCard.Controls.Add(Me.tlpLeft)

        Me.tlpLeft.ColumnCount = 1
        Me.tlpLeft.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpLeft.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpLeft.Name = "tlpLeft"
        Me.tlpLeft.RowCount = 2
        Me.tlpLeft.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpLeft.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpLeft.Controls.Add(Me.lblBreakdownTitle, 0, 0)
        Me.tlpLeft.Controls.Add(Me.dgvBreakdown, 0, 1)

        Me.lblBreakdownTitle.AutoSize = True
        Me.lblBreakdownTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.lblBreakdownTitle.Name = "lblBreakdownTitle"
        Me.lblBreakdownTitle.Text = "Payment Method Breakdown"

        Me.dgvBreakdown.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvBreakdown.Margin = New System.Windows.Forms.Padding(0)
        Me.dgvBreakdown.Name = "dgvBreakdown"

        Me.pnlRightCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlRightCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlRightCard.Name = "pnlRightCard"
        Me.pnlRightCard.Controls.Add(Me.tlpRight)

        Me.tlpRight.ColumnCount = 1
        Me.tlpRight.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRight.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRight.Name = "tlpRight"
        Me.tlpRight.RowCount = 2
        Me.tlpRight.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRight.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRight.Controls.Add(Me.lblTopTitle, 0, 0)
        Me.tlpRight.Controls.Add(Me.dgvTopProducts, 0, 1)

        Me.lblTopTitle.AutoSize = True
        Me.lblTopTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.lblTopTitle.Name = "lblTopTitle"
        Me.lblTopTitle.Text = "Top 5 Selling Products"

        Me.dgvTopProducts.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvTopProducts.Margin = New System.Windows.Forms.Padding(0)
        Me.dgvTopProducts.Name = "dgvTopProducts"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.AutoScroll = True
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "DailySummaryControl"
        Me.Size = New System.Drawing.Size(1016, 560)
        Me.tlpRoot.ResumeLayout(False)
        Me.pnlToolbar.ResumeLayout(False)
        Me.flpToolbar.ResumeLayout(False)
        Me.flpToolbar.PerformLayout()
        CType(Me.nudYear, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudMonth, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tabSummary.ResumeLayout(False)
        Me.tpBreakdown.ResumeLayout(False)
        Me.tpReferences.ResumeLayout(False)
        Me.pnlReferencesCard.ResumeLayout(False)
        CType(Me.dgvReferences, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tblGrids.ResumeLayout(False)
        Me.pnlLeftCard.ResumeLayout(False)
        Me.tlpLeft.ResumeLayout(False)
        Me.tlpLeft.PerformLayout()
        CType(Me.dgvBreakdown, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pnlRightCard.ResumeLayout(False)
        Me.tlpRight.ResumeLayout(False)
        Me.tlpRight.PerformLayout()
        CType(Me.dgvTopProducts, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
    End Sub
End Class
