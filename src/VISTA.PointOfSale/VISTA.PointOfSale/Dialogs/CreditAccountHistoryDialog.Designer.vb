<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class CreditAccountHistoryDialog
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
    Friend WithEvents lblSummary As System.Windows.Forms.Label
    Friend WithEvents tabHistory As System.Windows.Forms.TabControl
    Friend WithEvents tabPayments As System.Windows.Forms.TabPage
    Friend WithEvents dgvPayments As System.Windows.Forms.DataGridView
    Friend WithEvents tabSales As System.Windows.Forms.TabPage
    Friend WithEvents dgvTransactions As System.Windows.Forms.DataGridView
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnPrintReceipt As System.Windows.Forms.Button
    Friend WithEvents btnClose As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.lblSummary = New System.Windows.Forms.Label()
        Me.tabHistory = New System.Windows.Forms.TabControl()
        Me.tabPayments = New System.Windows.Forms.TabPage()
        Me.dgvPayments = New System.Windows.Forms.DataGridView()
        Me.tabSales = New System.Windows.Forms.TabPage()
        Me.dgvTransactions = New System.Windows.Forms.DataGridView()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnPrintReceipt = New System.Windows.Forms.Button()
        Me.btnClose = New System.Windows.Forms.Button()
        Me.tlpRoot.SuspendLayout()
        Me.tabHistory.SuspendLayout()
        Me.tabPayments.SuspendLayout()
        CType(Me.dgvPayments, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tabSales.SuspendLayout()
        CType(Me.dgvTransactions, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.flpButtons.SuspendLayout()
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
        Me.tlpRoot.Controls.Add(Me.lblSummary, 0, 1)
        Me.tlpRoot.Controls.Add(Me.tabHistory, 0, 2)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 3)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Credit Account History"

        Me.lblSummary.AutoSize = True
        Me.lblSummary.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.lblSummary.Name = "lblSummary"
        Me.lblSummary.Text = "Balance: ₱0.00"

        Me.tabHistory.Controls.Add(Me.tabPayments)
        Me.tabHistory.Controls.Add(Me.tabSales)
        Me.tabHistory.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tabHistory.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.tabHistory.Name = "tabHistory"
        Me.tabHistory.Padding = New System.Drawing.Point(14, 4)

        Me.tabPayments.Controls.Add(Me.dgvPayments)
        Me.tabPayments.Name = "tabPayments"
        Me.tabPayments.Padding = New System.Windows.Forms.Padding(6)
        Me.tabPayments.Text = "Payment History"

        Me.dgvPayments.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvPayments.Name = "dgvPayments"

        Me.tabSales.Controls.Add(Me.dgvTransactions)
        Me.tabSales.Name = "tabSales"
        Me.tabSales.Padding = New System.Windows.Forms.Padding(6)
        Me.tabSales.Text = "Credit Sales"

        Me.dgvTransactions.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvTransactions.Name = "dgvTransactions"

        Me.flpButtons.AutoSize = True
        Me.flpButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpButtons.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpButtons.Margin = New System.Windows.Forms.Padding(0)
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.WrapContents = False
        Me.flpButtons.Controls.Add(Me.btnPrintReceipt)
        Me.flpButtons.Controls.Add(Me.btnClose)

        Me.btnPrintReceipt.AutoSize = True
        Me.btnPrintReceipt.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnPrintReceipt.Name = "btnPrintReceipt"
        Me.btnPrintReceipt.Text = "Print Receipt..."

        Me.btnClose.Margin = New System.Windows.Forms.Padding(0)
        Me.btnClose.Name = "btnClose"
        Me.btnClose.Size = New System.Drawing.Size(96, 32)
        Me.btnClose.Text = "Close"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.AutoScroll = True
        Me.CancelButton = Me.btnClose
        Me.ClientSize = New System.Drawing.Size(860, 540)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "CreditAccountHistoryDialog"
        Me.Padding = New System.Windows.Forms.Padding(20)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Credit Account History"
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tabHistory.ResumeLayout(False)
        Me.tabPayments.ResumeLayout(False)
        CType(Me.dgvPayments, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tabSales.ResumeLayout(False)
        CType(Me.dgvTransactions, System.ComponentModel.ISupportInitialize).EndInit()
        Me.flpButtons.ResumeLayout(False)
        Me.flpButtons.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
