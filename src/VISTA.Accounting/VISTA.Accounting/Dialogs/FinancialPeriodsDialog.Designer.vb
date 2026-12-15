<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class FinancialPeriodsDialog
    Inherits System.Windows.Forms.Form

    Public Sub New()
        InitializeComponent()
    End Sub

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
    Friend WithEvents tlpRoot As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents flpCreate As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblYear As System.Windows.Forms.Label
    Friend WithEvents numYear As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblMonth As System.Windows.Forms.Label
    Friend WithEvents numMonth As System.Windows.Forms.NumericUpDown
    Friend WithEvents btnCreateMonth As System.Windows.Forms.Button
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvPeriods As System.Windows.Forms.DataGridView
    Friend WithEvents tlpFooter As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpFooterLeft As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnCheckReadiness As System.Windows.Forms.Button
    Friend WithEvents btnCloseSelected As System.Windows.Forms.Button
    Friend WithEvents btnDone As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.flpCreate = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblYear = New System.Windows.Forms.Label()
        Me.numYear = New System.Windows.Forms.NumericUpDown()
        Me.lblMonth = New System.Windows.Forms.Label()
        Me.numMonth = New System.Windows.Forms.NumericUpDown()
        Me.btnCreateMonth = New System.Windows.Forms.Button()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvPeriods = New System.Windows.Forms.DataGridView()
        Me.tlpFooter = New System.Windows.Forms.TableLayoutPanel()
        Me.flpFooterLeft = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnCheckReadiness = New System.Windows.Forms.Button()
        Me.btnCloseSelected = New System.Windows.Forms.Button()
        Me.btnDone = New System.Windows.Forms.Button()
        Me.tlpRoot.SuspendLayout()
        Me.flpCreate.SuspendLayout()
        CType(Me.numYear, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.numMonth, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pnlGridCard.SuspendLayout()
        CType(Me.dgvPeriods, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpFooter.SuspendLayout()
        Me.flpFooterLeft.SuspendLayout()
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
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.flpCreate, 0, 1)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 2)
        Me.tlpRoot.Controls.Add(Me.tlpFooter, 0, 3)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Monthly Financial Periods"

        Me.flpCreate.AutoSize = True
        Me.flpCreate.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpCreate.Dock = System.Windows.Forms.DockStyle.Top
        Me.flpCreate.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpCreate.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.flpCreate.Name = "flpCreate"
        Me.flpCreate.WrapContents = False
        Me.flpCreate.Controls.Add(Me.lblYear)
        Me.flpCreate.Controls.Add(Me.numYear)
        Me.flpCreate.Controls.Add(Me.lblMonth)
        Me.flpCreate.Controls.Add(Me.numMonth)
        Me.flpCreate.Controls.Add(Me.btnCreateMonth)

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
        Me.numYear.Size = New System.Drawing.Size(76, 24)
        Me.numYear.Value = New Decimal(New Integer() {2026, 0, 0, 0})

        Me.lblMonth.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblMonth.AutoSize = True
        Me.lblMonth.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblMonth.Name = "lblMonth"
        Me.lblMonth.Text = "Month:"

        Me.numMonth.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.numMonth.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.numMonth.Maximum = New Decimal(New Integer() {12, 0, 0, 0})
        Me.numMonth.Minimum = New Decimal(New Integer() {1, 0, 0, 0})
        Me.numMonth.Name = "numMonth"
        Me.numMonth.Size = New System.Drawing.Size(64, 24)
        Me.numMonth.Value = New Decimal(New Integer() {1, 0, 0, 0})

        Me.btnCreateMonth.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.btnCreateMonth.AutoSize = True
        Me.btnCreateMonth.Margin = New System.Windows.Forms.Padding(0)
        Me.btnCreateMonth.Name = "btnCreateMonth"
        Me.btnCreateMonth.Text = "Create Month"

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvPeriods)

        Me.dgvPeriods.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvPeriods.Name = "dgvPeriods"

        Me.tlpFooter.AutoSize = True
        Me.tlpFooter.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpFooter.ColumnCount = 2
        Me.tlpFooter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpFooter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFooter.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpFooter.Margin = New System.Windows.Forms.Padding(0)
        Me.tlpFooter.Name = "tlpFooter"
        Me.tlpFooter.RowCount = 1
        Me.tlpFooter.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFooter.Controls.Add(Me.flpFooterLeft, 0, 0)
        Me.tlpFooter.Controls.Add(Me.btnDone, 1, 0)

        Me.flpFooterLeft.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.flpFooterLeft.AutoSize = True
        Me.flpFooterLeft.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpFooterLeft.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpFooterLeft.Margin = New System.Windows.Forms.Padding(0)
        Me.flpFooterLeft.Name = "flpFooterLeft"
        Me.flpFooterLeft.WrapContents = False
        Me.flpFooterLeft.Controls.Add(Me.btnCheckReadiness)
        Me.flpFooterLeft.Controls.Add(Me.btnCloseSelected)

        Me.btnCheckReadiness.AutoSize = True
        Me.btnCheckReadiness.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnCheckReadiness.Name = "btnCheckReadiness"
        Me.btnCheckReadiness.Text = "Check Readiness"

        Me.btnCloseSelected.AutoSize = True
        Me.btnCloseSelected.Margin = New System.Windows.Forms.Padding(0)
        Me.btnCloseSelected.Name = "btnCloseSelected"
        Me.btnCloseSelected.Text = "Close Selected Period"

        Me.btnDone.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.btnDone.AutoSize = True
        Me.btnDone.Name = "btnDone"
        Me.btnDone.Text = "Done"

        Me.AcceptButton = Me.btnDone
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnDone
        Me.ClientSize = New System.Drawing.Size(700, 480)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "FinancialPeriodsDialog"
        Me.Padding = New System.Windows.Forms.Padding(16)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Financial Periods"
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.flpCreate.ResumeLayout(False)
        Me.flpCreate.PerformLayout()
        CType(Me.numYear, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.numMonth, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pnlGridCard.ResumeLayout(False)
        CType(Me.dgvPeriods, System.ComponentModel.ISupportInitialize).EndInit()
        Me.flpFooterLeft.ResumeLayout(False)
        Me.flpFooterLeft.PerformLayout()
        Me.tlpFooter.ResumeLayout(False)
        Me.tlpFooter.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
