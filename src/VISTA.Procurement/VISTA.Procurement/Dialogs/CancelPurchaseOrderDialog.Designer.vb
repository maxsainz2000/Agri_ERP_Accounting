<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class CancelPurchaseOrderDialog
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
    Friend WithEvents lblHeading As System.Windows.Forms.Label
    Friend WithEvents lblSummary As System.Windows.Forms.Label
    Friend WithEvents lblReason As System.Windows.Forms.Label
    Friend WithEvents txtReason As System.Windows.Forms.TextBox
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnConfirmCancel As System.Windows.Forms.Button
    Friend WithEvents btnClose As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblHeading = New System.Windows.Forms.Label()
        Me.lblSummary = New System.Windows.Forms.Label()
        Me.lblReason = New System.Windows.Forms.Label()
        Me.txtReason = New System.Windows.Forms.TextBox()
        Me.lblError = New System.Windows.Forms.Label()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnConfirmCancel = New System.Windows.Forms.Button()
        Me.btnClose = New System.Windows.Forms.Button()
        Me.tlpRoot.SuspendLayout()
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
        Me.tlpRoot.Controls.Add(Me.lblHeading, 0, 0)
        Me.tlpRoot.Controls.Add(Me.lblSummary, 0, 1)
        Me.tlpRoot.Controls.Add(Me.lblReason, 0, 2)
        Me.tlpRoot.Controls.Add(Me.txtReason, 0, 3)
        Me.tlpRoot.Controls.Add(Me.lblError, 0, 4)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 5)

        Me.lblHeading.AutoSize = True
        Me.lblHeading.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblHeading.Name = "lblHeading"
        Me.lblHeading.Text = "Cancel Submitted Purchase Order"

        Me.lblSummary.AutoSize = True
        Me.lblSummary.Margin = New System.Windows.Forms.Padding(0, 0, 0, 12)
        Me.lblSummary.Name = "lblSummary"
        Me.lblSummary.Text = "PO-2026-0001 — Supplier"

        Me.lblReason.AutoSize = True
        Me.lblReason.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblReason.Name = "lblReason"
        Me.lblReason.Text = "Cancellation Reason *"

        Me.txtReason.Dock = System.Windows.Forms.DockStyle.Fill
        Me.txtReason.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.txtReason.MaxLength = 500
        Me.txtReason.Multiline = True
        Me.txtReason.Name = "txtReason"
        Me.txtReason.PlaceholderText = "Supplier rejected order, out of stock, or duplicate submission..."

        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.lblError.Name = "lblError"
        Me.lblError.Visible = False

        Me.flpButtons.AutoSize = True
        Me.flpButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpButtons.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpButtons.Margin = New System.Windows.Forms.Padding(0)
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.Controls.Add(Me.btnConfirmCancel)
        Me.flpButtons.Controls.Add(Me.btnClose)

        Me.btnConfirmCancel.AutoSize = True
        Me.btnConfirmCancel.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnConfirmCancel.Name = "btnConfirmCancel"
        Me.btnConfirmCancel.Text = "Confirm Cancellation"

        Me.btnClose.AutoSize = True
        Me.btnClose.DialogResult = System.Windows.Forms.DialogResult.Cancel
        Me.btnClose.Margin = New System.Windows.Forms.Padding(0)
        Me.btnClose.Name = "btnClose"
        Me.btnClose.Text = "Keep PO"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnClose
        Me.ClientSize = New System.Drawing.Size(480, 290)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "CancelPurchaseOrderDialog"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Cancel Purchase Order"
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.flpButtons.ResumeLayout(False)
        Me.flpButtons.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
