<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class AdjustingEntryDialog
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
    Friend WithEvents tlpHeaderFields As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblDate As System.Windows.Forms.Label
    Friend WithEvents dtpDate As System.Windows.Forms.DateTimePicker
    Friend WithEvents lblRef As System.Windows.Forms.Label
    Friend WithEvents txtRef As System.Windows.Forms.TextBox
    Friend WithEvents lblDesc As System.Windows.Forms.Label
    Friend WithEvents txtDesc As System.Windows.Forms.TextBox
    Friend WithEvents flpLineBuilder As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents cboAccount As System.Windows.Forms.ComboBox
    Friend WithEvents nudDebit As System.Windows.Forms.NumericUpDown
    Friend WithEvents nudCredit As System.Windows.Forms.NumericUpDown
    Friend WithEvents txtMemo As System.Windows.Forms.TextBox
    Friend WithEvents btnAddLine As System.Windows.Forms.Button
    Friend WithEvents btnRemoveLine As System.Windows.Forms.Button
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvLines As System.Windows.Forms.DataGridView
    Friend WithEvents tlpFooter As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTotals As System.Windows.Forms.Label
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnPost As System.Windows.Forms.Button
    Friend WithEvents btnCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.tlpHeaderFields = New System.Windows.Forms.TableLayoutPanel()
        Me.lblDate = New System.Windows.Forms.Label()
        Me.dtpDate = New System.Windows.Forms.DateTimePicker()
        Me.lblRef = New System.Windows.Forms.Label()
        Me.txtRef = New System.Windows.Forms.TextBox()
        Me.lblDesc = New System.Windows.Forms.Label()
        Me.txtDesc = New System.Windows.Forms.TextBox()
        Me.flpLineBuilder = New System.Windows.Forms.FlowLayoutPanel()
        Me.cboAccount = New System.Windows.Forms.ComboBox()
        Me.nudDebit = New System.Windows.Forms.NumericUpDown()
        Me.nudCredit = New System.Windows.Forms.NumericUpDown()
        Me.txtMemo = New System.Windows.Forms.TextBox()
        Me.btnAddLine = New System.Windows.Forms.Button()
        Me.btnRemoveLine = New System.Windows.Forms.Button()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvLines = New System.Windows.Forms.DataGridView()
        Me.tlpFooter = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTotals = New System.Windows.Forms.Label()
        Me.lblError = New System.Windows.Forms.Label()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnPost = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        Me.tlpRoot.SuspendLayout()
        Me.tlpHeaderFields.SuspendLayout()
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
        Me.tlpRoot.RowCount = 6
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.tlpHeaderFields, 0, 1)
        Me.tlpRoot.Controls.Add(Me.flpLineBuilder, 0, 2)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 3)
        Me.tlpRoot.Controls.Add(Me.lblError, 0, 4)
        Me.tlpRoot.Controls.Add(Me.tlpFooter, 0, 5)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Post Manual Adjusting Entry"

        Me.tlpHeaderFields.AutoSize = True
        Me.tlpHeaderFields.ColumnCount = 4
        Me.tlpHeaderFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeaderFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 160.0!))
        Me.tlpHeaderFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeaderFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeaderFields.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpHeaderFields.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpHeaderFields.Name = "tlpHeaderFields"
        Me.tlpHeaderFields.RowCount = 2
        Me.tlpHeaderFields.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeaderFields.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeaderFields.Controls.Add(Me.lblDate, 0, 0)
        Me.tlpHeaderFields.Controls.Add(Me.dtpDate, 1, 0)
        Me.tlpHeaderFields.Controls.Add(Me.lblRef, 2, 0)
        Me.tlpHeaderFields.Controls.Add(Me.txtRef, 3, 0)
        Me.tlpHeaderFields.Controls.Add(Me.lblDesc, 0, 1)
        Me.tlpHeaderFields.Controls.Add(Me.txtDesc, 1, 1)
        Me.tlpHeaderFields.SetColumnSpan(Me.txtDesc, 3)

        Me.lblDate.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblDate.AutoSize = True
        Me.lblDate.Margin = New System.Windows.Forms.Padding(0, 4, 8, 6)
        Me.lblDate.Name = "lblDate"
        Me.lblDate.Text = "Entry Date (PHT):"

        Me.dtpDate.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dtpDate.Format = System.Windows.Forms.DateTimePickerFormat.Short
        Me.dtpDate.Margin = New System.Windows.Forms.Padding(0, 2, 12, 6)
        Me.dtpDate.Name = "dtpDate"

        Me.lblRef.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblRef.AutoSize = True
        Me.lblRef.Margin = New System.Windows.Forms.Padding(0, 4, 8, 6)
        Me.lblRef.Name = "lblRef"
        Me.lblRef.Text = "Reference:"

        Me.txtRef.Dock = System.Windows.Forms.DockStyle.Fill
        Me.txtRef.Margin = New System.Windows.Forms.Padding(0, 2, 0, 6)
        Me.txtRef.Name = "txtRef"
        Me.txtRef.PlaceholderText = "Optional (e.g. ADJ-2026-12)"

        Me.lblDesc.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblDesc.AutoSize = True
        Me.lblDesc.Margin = New System.Windows.Forms.Padding(0, 4, 8, 4)
        Me.lblDesc.Name = "lblDesc"
        Me.lblDesc.Text = "Description *:"

        Me.txtDesc.Dock = System.Windows.Forms.DockStyle.Fill
        Me.txtDesc.Margin = New System.Windows.Forms.Padding(0, 2, 0, 4)
        Me.txtDesc.Name = "txtDesc"
        Me.txtDesc.PlaceholderText = "e.g. Monthly depreciation or accrued store utilities"

        Me.flpLineBuilder.AutoSize = True
        Me.flpLineBuilder.Dock = System.Windows.Forms.DockStyle.Top
        Me.flpLineBuilder.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpLineBuilder.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.flpLineBuilder.Name = "flpLineBuilder"
        Me.flpLineBuilder.WrapContents = False
        Me.flpLineBuilder.Controls.Add(Me.cboAccount)
        Me.flpLineBuilder.Controls.Add(Me.nudDebit)
        Me.flpLineBuilder.Controls.Add(Me.nudCredit)
        Me.flpLineBuilder.Controls.Add(Me.txtMemo)
        Me.flpLineBuilder.Controls.Add(Me.btnAddLine)
        Me.flpLineBuilder.Controls.Add(Me.btnRemoveLine)

        Me.cboAccount.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboAccount.Margin = New System.Windows.Forms.Padding(0, 2, 6, 2)
        Me.cboAccount.Name = "cboAccount"
        Me.cboAccount.Size = New System.Drawing.Size(190, 24)

        Me.nudDebit.DecimalPlaces = 2
        Me.nudDebit.Margin = New System.Windows.Forms.Padding(0, 2, 6, 2)
        Me.nudDebit.Maximum = New Decimal(New Integer() {99999999, 0, 0, 0})
        Me.nudDebit.Name = "nudDebit"
        Me.nudDebit.Size = New System.Drawing.Size(110, 24)
        Me.nudDebit.TextAlign = System.Windows.Forms.HorizontalAlignment.Right

        Me.nudCredit.DecimalPlaces = 2
        Me.nudCredit.Margin = New System.Windows.Forms.Padding(0, 2, 6, 2)
        Me.nudCredit.Maximum = New Decimal(New Integer() {99999999, 0, 0, 0})
        Me.nudCredit.Name = "nudCredit"
        Me.nudCredit.Size = New System.Drawing.Size(110, 24)
        Me.nudCredit.TextAlign = System.Windows.Forms.HorizontalAlignment.Right

        Me.txtMemo.Margin = New System.Windows.Forms.Padding(0, 2, 6, 2)
        Me.txtMemo.Name = "txtMemo"
        Me.txtMemo.PlaceholderText = "Line memo..."
        Me.txtMemo.Size = New System.Drawing.Size(145, 24)

        Me.btnAddLine.AutoSize = True
        Me.btnAddLine.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnAddLine.Name = "btnAddLine"
        Me.btnAddLine.Text = "+ Line"

        Me.btnRemoveLine.AutoSize = True
        Me.btnRemoveLine.Margin = New System.Windows.Forms.Padding(0)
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
        Me.btnPost.Text = "Post Adjusting Entry"

        Me.btnCancel.AutoSize = True
        Me.btnCancel.Name = "btnCancel"
        Me.btnCancel.Text = "Cancel"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(860, 540)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "AdjustingEntryDialog"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Adjusting Entry"
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpHeaderFields.ResumeLayout(False)
        Me.tlpHeaderFields.PerformLayout()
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
