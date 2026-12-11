<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class SalesReturnDialog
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
    Friend WithEvents lblTxInfo As System.Windows.Forms.Label
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvLines As System.Windows.Forms.DataGridView
    Friend WithEvents flpQtyRow As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblQty As System.Windows.Forms.Label
    Friend WithEvents nudQty As System.Windows.Forms.NumericUpDown
    Friend WithEvents chkRestock As System.Windows.Forms.CheckBox
    Friend WithEvents flpRefundMethod As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblRefundMethod As System.Windows.Forms.Label
    Friend WithEvents cboRefundMethod As System.Windows.Forms.ComboBox
    Friend WithEvents lblReason As System.Windows.Forms.Label
    Friend WithEvents txtReason As System.Windows.Forms.TextBox
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnProcess As System.Windows.Forms.Button
    Friend WithEvents btnCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.lblTxInfo = New System.Windows.Forms.Label()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvLines = New System.Windows.Forms.DataGridView()
        Me.flpQtyRow = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblQty = New System.Windows.Forms.Label()
        Me.nudQty = New System.Windows.Forms.NumericUpDown()
        Me.chkRestock = New System.Windows.Forms.CheckBox()
        Me.flpRefundMethod = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblRefundMethod = New System.Windows.Forms.Label()
        Me.cboRefundMethod = New System.Windows.Forms.ComboBox()
        Me.lblReason = New System.Windows.Forms.Label()
        Me.txtReason = New System.Windows.Forms.TextBox()
        Me.lblError = New System.Windows.Forms.Label()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnProcess = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        Me.tlpRoot.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        CType(Me.dgvLines, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.flpQtyRow.SuspendLayout()
        Me.flpRefundMethod.SuspendLayout()
        CType(Me.nudQty, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.flpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 9
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.lblTxInfo, 0, 1)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 2)
        Me.tlpRoot.Controls.Add(Me.flpQtyRow, 0, 3)
        Me.tlpRoot.Controls.Add(Me.flpRefundMethod, 0, 4)
        Me.tlpRoot.Controls.Add(Me.lblReason, 0, 5)
        Me.tlpRoot.Controls.Add(Me.txtReason, 0, 6)
        Me.tlpRoot.Controls.Add(Me.lblError, 0, 7)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 8)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Process Sales Return"

        Me.lblTxInfo.AutoSize = True
        Me.lblTxInfo.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.lblTxInfo.Name = "lblTxInfo"
        Me.lblTxInfo.Text = "TX #: -"

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvLines)

        Me.dgvLines.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvLines.Name = "dgvLines"

        Me.flpQtyRow.AutoSize = True
        Me.flpQtyRow.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpQtyRow.Dock = System.Windows.Forms.DockStyle.Top
        Me.flpQtyRow.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpQtyRow.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.flpQtyRow.Name = "flpQtyRow"
        Me.flpQtyRow.WrapContents = False
        Me.flpQtyRow.Controls.Add(Me.lblQty)
        Me.flpQtyRow.Controls.Add(Me.nudQty)
        Me.flpQtyRow.Controls.Add(Me.chkRestock)

        Me.lblQty.AutoSize = True
        Me.lblQty.Margin = New System.Windows.Forms.Padding(0, 4, 8, 0)
        Me.lblQty.Name = "lblQty"
        Me.lblQty.Text = "Qty to Return:"

        Me.nudQty.Margin = New System.Windows.Forms.Padding(0, 0, 18, 0)
        Me.nudQty.Minimum = New Decimal(New Integer() {1, 0, 0, 0})
        Me.nudQty.Name = "nudQty"
        Me.nudQty.Size = New System.Drawing.Size(96, 24)
        Me.nudQty.TextAlign = System.Windows.Forms.HorizontalAlignment.Right

        Me.chkRestock.AutoSize = True
        Me.chkRestock.Checked = True
        Me.chkRestock.CheckState = System.Windows.Forms.CheckState.Checked
        Me.chkRestock.Margin = New System.Windows.Forms.Padding(0, 3, 0, 0)
        Me.chkRestock.Name = "chkRestock"
        Me.chkRestock.Padding = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.chkRestock.Text = "Restock returned units to FIFO batches"

        Me.flpRefundMethod.AutoSize = True
        Me.flpRefundMethod.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpRefundMethod.Dock = System.Windows.Forms.DockStyle.Top
        Me.flpRefundMethod.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpRefundMethod.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.flpRefundMethod.Name = "flpRefundMethod"
        Me.flpRefundMethod.Visible = False
        Me.flpRefundMethod.WrapContents = False
        Me.flpRefundMethod.Controls.Add(Me.lblRefundMethod)
        Me.flpRefundMethod.Controls.Add(Me.cboRefundMethod)

        Me.lblRefundMethod.AutoSize = True
        Me.lblRefundMethod.Margin = New System.Windows.Forms.Padding(0, 4, 8, 0)
        Me.lblRefundMethod.Name = "lblRefundMethod"
        Me.lblRefundMethod.Text = "Refund Method:"

        Me.cboRefundMethod.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboRefundMethod.Margin = New System.Windows.Forms.Padding(0)
        Me.cboRefundMethod.Name = "cboRefundMethod"
        Me.cboRefundMethod.Size = New System.Drawing.Size(340, 24)

        Me.lblReason.AutoSize = True
        Me.lblReason.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblReason.Name = "lblReason"
        Me.lblReason.Text = "Return Reason (Required):"

        Me.txtReason.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtReason.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.txtReason.MaxLength = 255
        Me.txtReason.Multiline = True
        Me.txtReason.Name = "txtReason"
        Me.txtReason.Size = New System.Drawing.Size(620, 54)

        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.lblError.MaximumSize = New System.Drawing.Size(610, 0)
        Me.lblError.Name = "lblError"
        Me.lblError.Visible = False

        Me.flpButtons.AutoSize = True
        Me.flpButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpButtons.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpButtons.Margin = New System.Windows.Forms.Padding(0)
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.WrapContents = False
        Me.flpButtons.Controls.Add(Me.btnProcess)
        Me.flpButtons.Controls.Add(Me.btnCancel)

        Me.btnProcess.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnProcess.Name = "btnProcess"
        Me.btnProcess.Size = New System.Drawing.Size(142, 32)
        Me.btnProcess.Text = "Process Return"

        Me.btnCancel.Margin = New System.Windows.Forms.Padding(0)
        Me.btnCancel.Name = "btnCancel"
        Me.btnCancel.Size = New System.Drawing.Size(96, 32)
        Me.btnCancel.Text = "Cancel"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.AutoScroll = True
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(660, 540)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "SalesReturnDialog"
        Me.Padding = New System.Windows.Forms.Padding(20)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Sales Return"
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        CType(Me.dgvLines, System.ComponentModel.ISupportInitialize).EndInit()
        Me.flpQtyRow.ResumeLayout(False)
        Me.flpQtyRow.PerformLayout()
        Me.flpRefundMethod.ResumeLayout(False)
        Me.flpRefundMethod.PerformLayout()
        CType(Me.nudQty, System.ComponentModel.ISupportInitialize).EndInit()
        Me.flpButtons.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
