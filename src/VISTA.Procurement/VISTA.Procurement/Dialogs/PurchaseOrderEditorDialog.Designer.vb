<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class PurchaseOrderEditorDialog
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
    Friend WithEvents lblHeading As System.Windows.Forms.Label
    Friend WithEvents tlpHeaderFields As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblVendor As System.Windows.Forms.Label
    Friend WithEvents cboVendor As System.Windows.Forms.ComboBox
    Friend WithEvents lblExpected As System.Windows.Forms.Label
    Friend WithEvents dtpExpected As System.Windows.Forms.DateTimePicker
    Friend WithEvents lblNotes As System.Windows.Forms.Label
    Friend WithEvents txtNotes As System.Windows.Forms.TextBox
    Friend WithEvents pnlAddLineCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpAddLine As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblProduct As System.Windows.Forms.Label
    Friend WithEvents cboProduct As System.Windows.Forms.ComboBox
    Friend WithEvents lblQty As System.Windows.Forms.Label
    Friend WithEvents nudQty As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblCost As System.Windows.Forms.Label
    Friend WithEvents nudCost As System.Windows.Forms.NumericUpDown
    Friend WithEvents btnAddLine As System.Windows.Forms.Button
    Friend WithEvents pnlLinesCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvLines As System.Windows.Forms.DataGridView
    Friend WithEvents tlpFooter As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents lblTotal As System.Windows.Forms.Label
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnSave As System.Windows.Forms.Button
    Friend WithEvents btnCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblHeading = New System.Windows.Forms.Label()
        Me.tlpHeaderFields = New System.Windows.Forms.TableLayoutPanel()
        Me.lblVendor = New System.Windows.Forms.Label()
        Me.cboVendor = New System.Windows.Forms.ComboBox()
        Me.lblExpected = New System.Windows.Forms.Label()
        Me.dtpExpected = New System.Windows.Forms.DateTimePicker()
        Me.lblNotes = New System.Windows.Forms.Label()
        Me.txtNotes = New System.Windows.Forms.TextBox()
        Me.pnlAddLineCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpAddLine = New System.Windows.Forms.TableLayoutPanel()
        Me.lblProduct = New System.Windows.Forms.Label()
        Me.cboProduct = New System.Windows.Forms.ComboBox()
        Me.lblQty = New System.Windows.Forms.Label()
        Me.nudQty = New System.Windows.Forms.NumericUpDown()
        Me.lblCost = New System.Windows.Forms.Label()
        Me.nudCost = New System.Windows.Forms.NumericUpDown()
        Me.btnAddLine = New System.Windows.Forms.Button()
        Me.pnlLinesCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvLines = New System.Windows.Forms.DataGridView()
        Me.tlpFooter = New System.Windows.Forms.TableLayoutPanel()
        Me.lblError = New System.Windows.Forms.Label()
        Me.lblTotal = New System.Windows.Forms.Label()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnSave = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        CType(Me.nudQty, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudCost, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dgvLines, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.tlpHeaderFields.SuspendLayout()
        Me.pnlAddLineCard.SuspendLayout()
        Me.tlpAddLine.SuspendLayout()
        Me.pnlLinesCard.SuspendLayout()
        Me.tlpFooter.SuspendLayout()
        Me.flpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 5
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.lblHeading, 0, 0)
        Me.tlpRoot.Controls.Add(Me.tlpHeaderFields, 0, 1)
        Me.tlpRoot.Controls.Add(Me.pnlAddLineCard, 0, 2)
        Me.tlpRoot.Controls.Add(Me.pnlLinesCard, 0, 3)
        Me.tlpRoot.Controls.Add(Me.tlpFooter, 0, 4)

        Me.lblHeading.AutoSize = True
        Me.lblHeading.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.lblHeading.Name = "lblHeading"
        Me.lblHeading.Text = "Purchase Order"

        Me.tlpHeaderFields.AutoSize = True
        Me.tlpHeaderFields.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpHeaderFields.ColumnCount = 4
        Me.tlpHeaderFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeaderFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 55.0!))
        Me.tlpHeaderFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeaderFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 45.0!))
        Me.tlpHeaderFields.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpHeaderFields.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.tlpHeaderFields.Name = "tlpHeaderFields"
        Me.tlpHeaderFields.RowCount = 2
        Me.tlpHeaderFields.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeaderFields.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeaderFields.Controls.Add(Me.lblVendor, 0, 0)
        Me.tlpHeaderFields.Controls.Add(Me.cboVendor, 1, 0)
        Me.tlpHeaderFields.Controls.Add(Me.lblExpected, 2, 0)
        Me.tlpHeaderFields.Controls.Add(Me.dtpExpected, 3, 0)
        Me.tlpHeaderFields.Controls.Add(Me.lblNotes, 0, 1)
        Me.tlpHeaderFields.Controls.Add(Me.txtNotes, 1, 1)
        Me.tlpHeaderFields.SetColumnSpan(Me.txtNotes, 3)

        Me.lblVendor.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblVendor.AutoSize = True
        Me.lblVendor.Margin = New System.Windows.Forms.Padding(0, 4, 8, 8)
        Me.lblVendor.Name = "lblVendor"
        Me.lblVendor.Text = "Supplier *"

        Me.cboVendor.Dock = System.Windows.Forms.DockStyle.Top
        Me.cboVendor.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboVendor.Margin = New System.Windows.Forms.Padding(0, 0, 16, 8)
        Me.cboVendor.Name = "cboVendor"

        Me.lblExpected.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblExpected.AutoSize = True
        Me.lblExpected.Margin = New System.Windows.Forms.Padding(0, 4, 8, 8)
        Me.lblExpected.Name = "lblExpected"
        Me.lblExpected.Text = "Expected Delivery"

        Me.dtpExpected.Dock = System.Windows.Forms.DockStyle.Top
        Me.dtpExpected.Format = System.Windows.Forms.DateTimePickerFormat.Short
        Me.dtpExpected.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.dtpExpected.Name = "dtpExpected"
        Me.dtpExpected.ShowCheckBox = True

        Me.lblNotes.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblNotes.AutoSize = True
        Me.lblNotes.Margin = New System.Windows.Forms.Padding(0, 4, 8, 0)
        Me.lblNotes.Name = "lblNotes"
        Me.lblNotes.Text = "Notes"

        Me.txtNotes.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtNotes.Margin = New System.Windows.Forms.Padding(0)
        Me.txtNotes.Name = "txtNotes"

        Me.pnlAddLineCard.AutoSize = True
        Me.pnlAddLineCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlAddLineCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlAddLineCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.pnlAddLineCard.Name = "pnlAddLineCard"
        Me.pnlAddLineCard.Controls.Add(Me.tlpAddLine)

        Me.tlpAddLine.AutoSize = True
        Me.tlpAddLine.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpAddLine.ColumnCount = 7
        Me.tlpAddLine.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpAddLine.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpAddLine.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpAddLine.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 84.0!))
        Me.tlpAddLine.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpAddLine.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 110.0!))
        Me.tlpAddLine.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpAddLine.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpAddLine.Name = "tlpAddLine"
        Me.tlpAddLine.RowCount = 1
        Me.tlpAddLine.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpAddLine.Controls.Add(Me.lblProduct, 0, 0)
        Me.tlpAddLine.Controls.Add(Me.cboProduct, 1, 0)
        Me.tlpAddLine.Controls.Add(Me.lblQty, 2, 0)
        Me.tlpAddLine.Controls.Add(Me.nudQty, 3, 0)
        Me.tlpAddLine.Controls.Add(Me.lblCost, 4, 0)
        Me.tlpAddLine.Controls.Add(Me.nudCost, 5, 0)
        Me.tlpAddLine.Controls.Add(Me.btnAddLine, 6, 0)

        Me.lblProduct.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblProduct.AutoSize = True
        Me.lblProduct.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblProduct.Name = "lblProduct"
        Me.lblProduct.Text = "Product"

        Me.cboProduct.Anchor = CType((System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.cboProduct.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboProduct.Margin = New System.Windows.Forms.Padding(0, 2, 10, 2)
        Me.cboProduct.Name = "cboProduct"

        Me.lblQty.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblQty.AutoSize = True
        Me.lblQty.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblQty.Name = "lblQty"
        Me.lblQty.Text = "Qty"

        Me.nudQty.Anchor = CType((System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.nudQty.Margin = New System.Windows.Forms.Padding(0, 2, 10, 2)
        Me.nudQty.Maximum = New Decimal(New Integer() {999999, 0, 0, 0})
        Me.nudQty.Minimum = New Decimal(New Integer() {1, 0, 0, 0})
        Me.nudQty.Name = "nudQty"
        Me.nudQty.Value = New Decimal(New Integer() {10, 0, 0, 0})

        Me.lblCost.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblCost.AutoSize = True
        Me.lblCost.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblCost.Name = "lblCost"
        Me.lblCost.Text = "Cost"

        Me.nudCost.Anchor = CType((System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.nudCost.DecimalPlaces = 2
        Me.nudCost.Margin = New System.Windows.Forms.Padding(0, 2, 10, 2)
        Me.nudCost.Maximum = New Decimal(New Integer() {9999999, 0, 0, 0})
        Me.nudCost.Minimum = New Decimal(New Integer() {1, 0, 0, 131072})
        Me.nudCost.Name = "nudCost"
        Me.nudCost.Value = New Decimal(New Integer() {100, 0, 0, 0})

        Me.btnAddLine.AutoSize = True
        Me.btnAddLine.Margin = New System.Windows.Forms.Padding(0)
        Me.btnAddLine.Name = "btnAddLine"
        Me.btnAddLine.Text = "+ Add Line"

        Me.pnlLinesCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlLinesCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.pnlLinesCard.Name = "pnlLinesCard"
        Me.pnlLinesCard.Controls.Add(Me.dgvLines)

        Me.dgvLines.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvLines.Name = "dgvLines"

        Me.tlpFooter.AutoSize = True
        Me.tlpFooter.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpFooter.ColumnCount = 2
        Me.tlpFooter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpFooter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFooter.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.tlpFooter.Margin = New System.Windows.Forms.Padding(0)
        Me.tlpFooter.Name = "tlpFooter"
        Me.tlpFooter.RowCount = 2
        Me.tlpFooter.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFooter.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFooter.Controls.Add(Me.lblError, 0, 0)
        Me.tlpFooter.Controls.Add(Me.lblTotal, 1, 0)
        Me.tlpFooter.Controls.Add(Me.flpButtons, 1, 1)

        Me.lblError.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 2, 12, 6)
        Me.lblError.MaximumSize = New System.Drawing.Size(520, 0)
        Me.lblError.Name = "lblError"
        Me.lblError.Visible = False

        Me.lblTotal.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.lblTotal.AutoSize = True
        Me.lblTotal.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.lblTotal.Name = "lblTotal"
        Me.lblTotal.Text = "Total: ₱0.00"

        Me.flpButtons.AutoSize = True
        Me.flpButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpButtons.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpButtons.Margin = New System.Windows.Forms.Padding(0)
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.WrapContents = False
        Me.flpButtons.Controls.Add(Me.btnSave)
        Me.flpButtons.Controls.Add(Me.btnCancel)

        Me.btnSave.AutoSize = True
        Me.btnSave.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnSave.Name = "btnSave"
        Me.btnSave.Text = "Save Draft"

        Me.btnCancel.AutoSize = True
        Me.btnCancel.Margin = New System.Windows.Forms.Padding(0)
        Me.btnCancel.Name = "btnCancel"
        Me.btnCancel.Text = "Cancel"

        Me.AcceptButton = Me.btnSave
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(820, 520)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "PurchaseOrderEditorDialog"
        Me.Padding = New System.Windows.Forms.Padding(16)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        CType(Me.nudQty, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudCost, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dgvLines, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpHeaderFields.ResumeLayout(False)
        Me.tlpHeaderFields.PerformLayout()
        Me.pnlAddLineCard.ResumeLayout(False)
        Me.pnlAddLineCard.PerformLayout()
        Me.tlpAddLine.ResumeLayout(False)
        Me.tlpAddLine.PerformLayout()
        Me.pnlLinesCard.ResumeLayout(False)
        Me.tlpFooter.ResumeLayout(False)
        Me.tlpFooter.PerformLayout()
        Me.flpButtons.ResumeLayout(False)
        Me.flpButtons.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
