<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class OpeningBalancesDialog
    Inherits System.Windows.Forms.Form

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
    Friend WithEvents lblHint As System.Windows.Forms.Label
    Friend WithEvents tlpHeader As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblDate As System.Windows.Forms.Label
    Friend WithEvents dtpDate As System.Windows.Forms.DateTimePicker
    Friend WithEvents lblDesc As System.Windows.Forms.Label
    Friend WithEvents txtDesc As System.Windows.Forms.TextBox
    Friend WithEvents flpLineBuilder As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents cboAccount As System.Windows.Forms.ComboBox
    Friend WithEvents nudDebit As System.Windows.Forms.NumericUpDown
    Friend WithEvents nudCredit As System.Windows.Forms.NumericUpDown
    Friend WithEvents btnAddLine As System.Windows.Forms.Button
    Friend WithEvents btnRemoveLine As System.Windows.Forms.Button
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvLines As System.Windows.Forms.DataGridView
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents tlpFooter As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTotals As System.Windows.Forms.Label
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnPost As System.Windows.Forms.Button
    Friend WithEvents btnCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.lblHint = New System.Windows.Forms.Label()
        Me.tlpHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.lblDate = New System.Windows.Forms.Label()
        Me.dtpDate = New System.Windows.Forms.DateTimePicker()
        Me.lblDesc = New System.Windows.Forms.Label()
        Me.txtDesc = New System.Windows.Forms.TextBox()
        Me.flpLineBuilder = New System.Windows.Forms.FlowLayoutPanel()
        Me.cboAccount = New System.Windows.Forms.ComboBox()
        Me.nudDebit = New System.Windows.Forms.NumericUpDown()
        Me.nudCredit = New System.Windows.Forms.NumericUpDown()
        Me.btnAddLine = New System.Windows.Forms.Button()
        Me.btnRemoveLine = New System.Windows.Forms.Button()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvLines = New System.Windows.Forms.DataGridView()
        Me.lblError = New System.Windows.Forms.Label()
        Me.tlpFooter = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTotals = New System.Windows.Forms.Label()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnPost = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        Me.tlpRoot.SuspendLayout()
        Me.tlpHeader.SuspendLayout()
        Me.flpLineBuilder.SuspendLayout()
        CType(Me.nudDebit, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudCredit, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pnlGridCard.SuspendLayout()
        CType(Me.dgvLines, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpFooter.SuspendLayout()
        Me.flpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.Padding = New System.Windows.Forms.Padding(16)
        Me.tlpRoot.RowCount = 7
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.lblHint, 0, 1)
        Me.tlpRoot.Controls.Add(Me.tlpHeader, 0, 2)
        Me.tlpRoot.Controls.Add(Me.flpLineBuilder, 0, 3)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 4)
        Me.tlpRoot.Controls.Add(Me.lblError, 0, 5)
        Me.tlpRoot.Controls.Add(Me.tlpFooter, 0, 6)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Post Opening Balances (One-Time)"

        Me.lblHint.AutoSize = True
        Me.lblHint.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.lblHint.Name = "lblHint"
        Me.lblHint.Text = "Record initial Cash, Bank, and Owner's Capital balances. Can only be posted once."

        Me.tlpHeader.AutoSize = True
        Me.tlpHeader.ColumnCount = 4
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 150.0!))
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeader.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpHeader.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpHeader.Name = "tlpHeader"
        Me.tlpHeader.RowCount = 1
        Me.tlpHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Controls.Add(Me.lblDate, 0, 0)
        Me.tlpHeader.Controls.Add(Me.dtpDate, 1, 0)
        Me.tlpHeader.Controls.Add(Me.lblDesc, 2, 0)
        Me.tlpHeader.Controls.Add(Me.txtDesc, 3, 0)

        Me.lblDate.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblDate.AutoSize = True
        Me.lblDate.Margin = New System.Windows.Forms.Padding(0, 4, 8, 4)
        Me.lblDate.Name = "lblDate"
        Me.lblDate.Text = "Date (PHT):"

        Me.dtpDate.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dtpDate.Format = System.Windows.Forms.DateTimePickerFormat.Short
        Me.dtpDate.Margin = New System.Windows.Forms.Padding(0, 2, 12, 4)
        Me.dtpDate.Name = "dtpDate"

        Me.lblDesc.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblDesc.AutoSize = True
        Me.lblDesc.Margin = New System.Windows.Forms.Padding(0, 4, 8, 4)
        Me.lblDesc.Name = "lblDesc"
        Me.lblDesc.Text = "Description *:"

        Me.txtDesc.Dock = System.Windows.Forms.DockStyle.Fill
        Me.txtDesc.Margin = New System.Windows.Forms.Padding(0, 2, 0, 4)
        Me.txtDesc.Name = "txtDesc"
        Me.txtDesc.Text = "Initial store opening capital and cash balances"

        Me.flpLineBuilder.AutoSize = True
        Me.flpLineBuilder.Dock = System.Windows.Forms.DockStyle.Top
        Me.flpLineBuilder.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpLineBuilder.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.flpLineBuilder.Name = "flpLineBuilder"
        Me.flpLineBuilder.WrapContents = False
        Me.flpLineBuilder.Controls.Add(Me.cboAccount)
        Me.flpLineBuilder.Controls.Add(Me.nudDebit)
        Me.flpLineBuilder.Controls.Add(Me.nudCredit)
        Me.flpLineBuilder.Controls.Add(Me.btnAddLine)
        Me.flpLineBuilder.Controls.Add(Me.btnRemoveLine)

        Me.cboAccount.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboAccount.Margin = New System.Windows.Forms.Padding(0, 2, 6, 2)
        Me.cboAccount.Name = "cboAccount"
        Me.cboAccount.Size = New System.Drawing.Size(280, 24)

        Me.nudDebit.DecimalPlaces = 2
        Me.nudDebit.Margin = New System.Windows.Forms.Padding(0, 2, 6, 2)
        Me.nudDebit.Maximum = New Decimal(New Integer() {99999999, 0, 0, 0})
        Me.nudDebit.Name = "nudDebit"
        Me.nudDebit.Size = New System.Drawing.Size(120, 24)
        Me.nudDebit.TextAlign = System.Windows.Forms.HorizontalAlignment.Right

        Me.nudCredit.DecimalPlaces = 2
        Me.nudCredit.Margin = New System.Windows.Forms.Padding(0, 2, 6, 2)
        Me.nudCredit.Maximum = New Decimal(New Integer() {99999999, 0, 0, 0})
        Me.nudCredit.Name = "nudCredit"
        Me.nudCredit.Size = New System.Drawing.Size(120, 24)
        Me.nudCredit.TextAlign = System.Windows.Forms.HorizontalAlignment.Right

        Me.btnAddLine.AutoSize = True
        Me.btnAddLine.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnAddLine.Name = "btnAddLine"
        Me.btnAddLine.Text = "+ Line"

        Me.btnRemoveLine.AutoSize = True
        Me.btnRemoveLine.Name = "btnRemoveLine"
        Me.btnRemoveLine.Text = "Remove"

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvLines)

        Me.dgvLines.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvLines.Name = "dgvLines"

        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblError.Name = "lblError"
        Me.lblError.Visible = False

        Me.tlpFooter.AutoSize = True
        Me.tlpFooter.ColumnCount = 2
        Me.tlpFooter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpFooter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFooter.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.tlpFooter.Name = "tlpFooter"
        Me.tlpFooter.RowCount = 1
        Me.tlpFooter.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFooter.Controls.Add(Me.lblTotals, 0, 0)
        Me.tlpFooter.Controls.Add(Me.flpButtons, 1, 0)

        Me.lblTotals.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblTotals.AutoSize = True
        Me.lblTotals.Name = "lblTotals"
        Me.lblTotals.Text = "Debit: ₱0.00 | Credit: ₱0.00"

        Me.flpButtons.AutoSize = True
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.WrapContents = False
        Me.flpButtons.Controls.Add(Me.btnPost)
        Me.flpButtons.Controls.Add(Me.btnCancel)

        Me.btnPost.AutoSize = True
        Me.btnPost.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnPost.Name = "btnPost"
        Me.btnPost.Text = "Post Opening Balances"

        Me.btnCancel.AutoSize = True
        Me.btnCancel.Name = "btnCancel"
        Me.btnCancel.Text = "Cancel"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(820, 540)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "OpeningBalancesDialog"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Opening Balances"
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpHeader.ResumeLayout(False)
        Me.tlpHeader.PerformLayout()
        Me.flpLineBuilder.ResumeLayout(False)
        Me.flpLineBuilder.PerformLayout()
        CType(Me.nudDebit, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudCredit, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pnlGridCard.ResumeLayout(False)
        CType(Me.dgvLines, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpFooter.ResumeLayout(False)
        Me.tlpFooter.PerformLayout()
        Me.flpButtons.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
