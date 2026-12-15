<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class CartDiscountDialog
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
    Friend WithEvents tlpForm As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblCategory As System.Windows.Forms.Label
    Friend WithEvents cboCategory As System.Windows.Forms.ComboBox
    Friend WithEvents lblMode As System.Windows.Forms.Label
    Friend WithEvents flpMode As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents rdoAmount As System.Windows.Forms.RadioButton
    Friend WithEvents rdoPercent As System.Windows.Forms.RadioButton
    Friend WithEvents lblDiscount As System.Windows.Forms.Label
    Friend WithEvents nudDiscount As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblComputedAmount As System.Windows.Forms.Label
    Friend WithEvents lblMaxInfo As System.Windows.Forms.Label
    Friend WithEvents lblValidationError As System.Windows.Forms.Label
    Friend WithEvents pnlSpacer As System.Windows.Forms.Panel
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnApply As System.Windows.Forms.Button
    Friend WithEvents btnCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.tlpForm = New System.Windows.Forms.TableLayoutPanel()
        Me.lblCategory = New System.Windows.Forms.Label()
        Me.cboCategory = New System.Windows.Forms.ComboBox()
        Me.lblMode = New System.Windows.Forms.Label()
        Me.flpMode = New System.Windows.Forms.FlowLayoutPanel()
        Me.rdoAmount = New System.Windows.Forms.RadioButton()
        Me.rdoPercent = New System.Windows.Forms.RadioButton()
        Me.lblDiscount = New System.Windows.Forms.Label()
        Me.nudDiscount = New System.Windows.Forms.NumericUpDown()
        Me.lblComputedAmount = New System.Windows.Forms.Label()
        Me.lblMaxInfo = New System.Windows.Forms.Label()
        Me.lblValidationError = New System.Windows.Forms.Label()
        Me.pnlSpacer = New System.Windows.Forms.Panel()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnApply = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        Me.tlpRoot.SuspendLayout()
        Me.tlpForm.SuspendLayout()
        Me.flpMode.SuspendLayout()
        CType(Me.nudDiscount, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.flpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 7
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.tlpForm, 0, 1)
        Me.tlpRoot.Controls.Add(Me.lblComputedAmount, 0, 2)
        Me.tlpRoot.Controls.Add(Me.lblMaxInfo, 0, 3)
        Me.tlpRoot.Controls.Add(Me.lblValidationError, 0, 4)
        Me.tlpRoot.Controls.Add(Me.pnlSpacer, 0, 5)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 6)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 12)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Apply Cart Discount"

        Me.tlpForm.AutoSize = True
        Me.tlpForm.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpForm.ColumnCount = 2
        Me.tlpForm.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 156.0!))
        Me.tlpForm.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpForm.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpForm.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpForm.Name = "tlpForm"
        Me.tlpForm.RowCount = 3
        Me.tlpForm.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpForm.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpForm.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpForm.Controls.Add(Me.lblCategory, 0, 0)
        Me.tlpForm.Controls.Add(Me.cboCategory, 1, 0)
        Me.tlpForm.Controls.Add(Me.lblMode, 0, 1)
        Me.tlpForm.Controls.Add(Me.flpMode, 1, 1)
        Me.tlpForm.Controls.Add(Me.lblDiscount, 0, 2)
        Me.tlpForm.Controls.Add(Me.nudDiscount, 1, 2)

        Me.lblCategory.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblCategory.AutoSize = True
        Me.lblCategory.Margin = New System.Windows.Forms.Padding(0, 3, 8, 6)
        Me.lblCategory.Name = "lblCategory"
        Me.lblCategory.Text = "Category:"

        Me.cboCategory.Dock = System.Windows.Forms.DockStyle.Top
        Me.cboCategory.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboCategory.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.cboCategory.Name = "cboCategory"

        Me.lblMode.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblMode.AutoSize = True
        Me.lblMode.Margin = New System.Windows.Forms.Padding(0, 3, 8, 6)
        Me.lblMode.Name = "lblMode"
        Me.lblMode.Text = "Discount Mode:"

        Me.flpMode.AutoSize = True
        Me.flpMode.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpMode.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpMode.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpMode.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.flpMode.Name = "flpMode"
        Me.flpMode.WrapContents = False
        Me.flpMode.Controls.Add(Me.rdoAmount)
        Me.flpMode.Controls.Add(Me.rdoPercent)

        Me.rdoAmount.AutoSize = False
        Me.rdoAmount.Checked = True
        Me.rdoAmount.Margin = New System.Windows.Forms.Padding(0, 2, 12, 2)
        Me.rdoAmount.Name = "rdoAmount"
        Me.rdoAmount.Size = New System.Drawing.Size(112, 24)
        Me.rdoAmount.Text = "Amount (₱)"

        Me.rdoPercent.AutoSize = False
        Me.rdoPercent.Margin = New System.Windows.Forms.Padding(0, 2, 0, 2)
        Me.rdoPercent.Name = "rdoPercent"
        Me.rdoPercent.Size = New System.Drawing.Size(112, 24)
        Me.rdoPercent.Text = "Percent (%)"

        Me.lblDiscount.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblDiscount.AutoSize = True
        Me.lblDiscount.Margin = New System.Windows.Forms.Padding(0, 3, 8, 3)
        Me.lblDiscount.Name = "lblDiscount"
        Me.lblDiscount.Text = "Discount Amount (₱):"

        Me.nudDiscount.DecimalPlaces = 2
        Me.nudDiscount.Dock = System.Windows.Forms.DockStyle.Top
        Me.nudDiscount.Margin = New System.Windows.Forms.Padding(0)
        Me.nudDiscount.Maximum = New Decimal(New Integer() {9999999, 0, 0, 0})
        Me.nudDiscount.Minimum = New Decimal(New Integer() {9999999, 0, 0, -2147483648})
        Me.nudDiscount.Name = "nudDiscount"
        Me.nudDiscount.TextAlign = System.Windows.Forms.HorizontalAlignment.Right

        Me.lblComputedAmount.AutoSize = True
        Me.lblComputedAmount.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblComputedAmount.Name = "lblComputedAmount"
        Me.lblComputedAmount.Text = "Computed Discount: ₱0.00"

        Me.lblMaxInfo.AutoSize = True
        Me.lblMaxInfo.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblMaxInfo.Name = "lblMaxInfo"
        Me.lblMaxInfo.Text = "Maximum allowed discount: ₱0.00"

        Me.lblValidationError.AutoSize = True
        Me.lblValidationError.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.lblValidationError.MaximumSize = New System.Drawing.Size(420, 0)
        Me.lblValidationError.Name = "lblValidationError"
        Me.lblValidationError.Text = ""
        Me.lblValidationError.Visible = False

        Me.pnlSpacer.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlSpacer.Name = "pnlSpacer"

        Me.flpButtons.AutoSize = True
        Me.flpButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpButtons.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpButtons.Margin = New System.Windows.Forms.Padding(0)
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.WrapContents = False
        Me.flpButtons.Controls.Add(Me.btnApply)
        Me.flpButtons.Controls.Add(Me.btnCancel)

        Me.btnApply.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnApply.Name = "btnApply"
        Me.btnApply.Size = New System.Drawing.Size(96, 32)
        Me.btnApply.Text = "Apply"

        Me.btnCancel.Margin = New System.Windows.Forms.Padding(0)
        Me.btnCancel.Name = "btnCancel"
        Me.btnCancel.Size = New System.Drawing.Size(96, 32)
        Me.btnCancel.Text = "Cancel"

        Me.AcceptButton = Me.btnApply
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.AutoScroll = True
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(460, 310)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "CartDiscountDialog"
        Me.Padding = New System.Windows.Forms.Padding(20)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Cart Discount"
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpForm.ResumeLayout(False)
        Me.tlpForm.PerformLayout()
        Me.flpMode.ResumeLayout(False)
        Me.flpMode.PerformLayout()
        CType(Me.nudDiscount, System.ComponentModel.ISupportInitialize).EndInit()
        Me.flpButtons.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
