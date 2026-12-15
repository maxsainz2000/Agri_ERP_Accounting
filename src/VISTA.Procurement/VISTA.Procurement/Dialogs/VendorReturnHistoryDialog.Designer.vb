<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class VendorReturnHistoryDialog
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
    Friend WithEvents dgvReturns As System.Windows.Forms.DataGridView
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnUpdateRef As System.Windows.Forms.Button
    Friend WithEvents btnPrintPdf As System.Windows.Forms.Button
    Friend WithEvents btnClose As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblHeading = New System.Windows.Forms.Label()
        Me.dgvReturns = New System.Windows.Forms.DataGridView()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnUpdateRef = New System.Windows.Forms.Button()
        Me.btnPrintPdf = New System.Windows.Forms.Button()
        Me.btnClose = New System.Windows.Forms.Button()
        CType(Me.dgvReturns, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.flpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.Padding = New System.Windows.Forms.Padding(14)
        Me.tlpRoot.RowCount = 3
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.lblHeading, 0, 0)
        Me.tlpRoot.Controls.Add(Me.dgvReturns, 0, 1)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 2)

        Me.lblHeading.AutoSize = True
        Me.lblHeading.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.lblHeading.Name = "lblHeading"
        Me.lblHeading.Text = "Supplier Returns && Debit Memos (RTV)"

        Me.dgvReturns.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvReturns.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.dgvReturns.Name = "dgvReturns"

        Me.flpButtons.AutoSize = True
        Me.flpButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpButtons.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpButtons.Margin = New System.Windows.Forms.Padding(0)
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.Controls.Add(Me.btnUpdateRef)
        Me.flpButtons.Controls.Add(Me.btnPrintPdf)
        Me.flpButtons.Controls.Add(Me.btnClose)

        Me.btnUpdateRef.AutoSize = True
        Me.btnUpdateRef.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnUpdateRef.Name = "btnUpdateRef"
        Me.btnUpdateRef.Text = "Record Supplier Ref..."

        Me.btnPrintPdf.AutoSize = True
        Me.btnPrintPdf.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnPrintPdf.Name = "btnPrintPdf"
        Me.btnPrintPdf.Text = "Print Debit Memo PDF..."

        Me.btnClose.AutoSize = True
        Me.btnClose.DialogResult = System.Windows.Forms.DialogResult.Cancel
        Me.btnClose.Margin = New System.Windows.Forms.Padding(0)
        Me.btnClose.Name = "btnClose"
        Me.btnClose.Text = "Close"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnClose
        Me.ClientSize = New System.Drawing.Size(880, 500)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "VendorReturnHistoryDialog"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Supplier Returns (RTV)"
        CType(Me.dgvReturns, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.flpButtons.ResumeLayout(False)
        Me.flpButtons.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
