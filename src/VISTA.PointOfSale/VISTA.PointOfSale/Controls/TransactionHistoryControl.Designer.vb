<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class TransactionHistoryControl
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
    Friend WithEvents tlpTopBar As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpSegmented As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnTabSales As System.Windows.Forms.Button
    Friend WithEvents btnTabIntents As System.Windows.Forms.Button
    Friend WithEvents pnlFilters As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents flpFilters As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblFrom As System.Windows.Forms.Label
    Friend WithEvents dtpFrom As System.Windows.Forms.DateTimePicker
    Friend WithEvents lblTo As System.Windows.Forms.Label
    Friend WithEvents dtpTo As System.Windows.Forms.DateTimePicker
    Friend WithEvents txtQuery As System.Windows.Forms.TextBox
    Friend WithEvents cboMethod As System.Windows.Forms.ComboBox
    Friend WithEvents btnSearch As System.Windows.Forms.Button
    Friend WithEvents btnLoadMore As System.Windows.Forms.Button
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvTransactions As System.Windows.Forms.DataGridView
    Friend WithEvents dgvIntents As System.Windows.Forms.DataGridView
    Friend WithEvents stateOverlay As Global.VISTA.Shared.UI.VistaStateOverlay
    Friend WithEvents pnlActions As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents flpActions As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnPreview As System.Windows.Forms.Button
    Friend WithEvents btnVerifyHash As System.Windows.Forms.Button
    Friend WithEvents btnReturn As System.Windows.Forms.Button
    Friend WithEvents btnPrintReturnSlip As System.Windows.Forms.Button
    Friend WithEvents btnVoid As System.Windows.Forms.Button
    Friend WithEvents btnRetryIntent As System.Windows.Forms.Button
    Friend WithEvents btnGatewayRefund As System.Windows.Forms.Button
    Friend WithEvents btnCashRefund As System.Windows.Forms.Button
    Friend WithEvents btnOverrideCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpTopBar = New System.Windows.Forms.TableLayoutPanel()
        Me.flpSegmented = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnTabSales = New System.Windows.Forms.Button()
        Me.btnTabIntents = New System.Windows.Forms.Button()
        Me.pnlFilters = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.flpFilters = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblFrom = New System.Windows.Forms.Label()
        Me.dtpFrom = New System.Windows.Forms.DateTimePicker()
        Me.lblTo = New System.Windows.Forms.Label()
        Me.dtpTo = New System.Windows.Forms.DateTimePicker()
        Me.txtQuery = New System.Windows.Forms.TextBox()
        Me.cboMethod = New System.Windows.Forms.ComboBox()
        Me.btnSearch = New System.Windows.Forms.Button()
        Me.btnLoadMore = New System.Windows.Forms.Button()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvTransactions = New System.Windows.Forms.DataGridView()
        Me.dgvIntents = New System.Windows.Forms.DataGridView()
        Me.stateOverlay = New Global.VISTA.Shared.UI.VistaStateOverlay()
        Me.pnlActions = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.flpActions = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnPreview = New System.Windows.Forms.Button()
        Me.btnVerifyHash = New System.Windows.Forms.Button()
        Me.btnReturn = New System.Windows.Forms.Button()
        Me.btnPrintReturnSlip = New System.Windows.Forms.Button()
        Me.btnVoid = New System.Windows.Forms.Button()
        Me.btnRetryIntent = New System.Windows.Forms.Button()
        Me.btnGatewayRefund = New System.Windows.Forms.Button()
        Me.btnCashRefund = New System.Windows.Forms.Button()
        Me.btnOverrideCancel = New System.Windows.Forms.Button()

        Me.tlpRoot.SuspendLayout()
        Me.tlpTopBar.SuspendLayout()
        Me.flpSegmented.SuspendLayout()
        Me.pnlFilters.SuspendLayout()
        Me.flpFilters.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        CType(Me.dgvTransactions, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dgvIntents, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pnlActions.SuspendLayout()
        Me.flpActions.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 4
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.tlpTopBar, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlFilters, 0, 1)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 2)
        Me.tlpRoot.Controls.Add(Me.pnlActions, 0, 3)

        Me.tlpTopBar.ColumnCount = 1
        Me.tlpTopBar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTopBar.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpTopBar.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.tlpTopBar.Name = "tlpTopBar"
        Me.tlpTopBar.RowCount = 1
        Me.tlpTopBar.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTopBar.Controls.Add(Me.flpSegmented, 0, 0)

        Me.flpSegmented.AutoSize = True
        Me.flpSegmented.Dock = System.Windows.Forms.DockStyle.Left
        Me.flpSegmented.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpSegmented.Margin = New System.Windows.Forms.Padding(0)
        Me.flpSegmented.Name = "flpSegmented"
        Me.flpSegmented.WrapContents = False
        Me.flpSegmented.Controls.Add(Me.btnTabSales)
        Me.flpSegmented.Controls.Add(Me.btnTabIntents)

        Me.btnTabSales.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnTabSales.Name = "btnTabSales"
        Me.btnTabSales.Size = New System.Drawing.Size(210, 32)
        Me.btnTabSales.Text = "Completed & Voided Sales"
        Me.btnTabSales.UseMnemonic = False

        Me.btnTabIntents.Margin = New System.Windows.Forms.Padding(0)
        Me.btnTabIntents.Name = "btnTabIntents"
        Me.btnTabIntents.Size = New System.Drawing.Size(230, 32)
        Me.btnTabIntents.Text = "Unreconciled E-Wallet Intents"

        Me.pnlFilters.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlFilters.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlFilters.Name = "pnlFilters"
        Me.pnlFilters.Size = New System.Drawing.Size(1016, 54)
        Me.pnlFilters.Controls.Add(Me.flpFilters)

        Me.flpFilters.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpFilters.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpFilters.Name = "flpFilters"
        Me.flpFilters.WrapContents = False
        Me.flpFilters.Controls.Add(Me.lblFrom)
        Me.flpFilters.Controls.Add(Me.dtpFrom)
        Me.flpFilters.Controls.Add(Me.lblTo)
        Me.flpFilters.Controls.Add(Me.dtpTo)
        Me.flpFilters.Controls.Add(Me.txtQuery)
        Me.flpFilters.Controls.Add(Me.cboMethod)
        Me.flpFilters.Controls.Add(Me.btnSearch)
        Me.flpFilters.Controls.Add(Me.btnLoadMore)

        Me.lblFrom.AutoSize = True
        Me.lblFrom.Margin = New System.Windows.Forms.Padding(0, 8, 4, 0)
        Me.lblFrom.Name = "lblFrom"
        Me.lblFrom.Text = "From:"

        Me.dtpFrom.Format = System.Windows.Forms.DateTimePickerFormat.Short
        Me.dtpFrom.Margin = New System.Windows.Forms.Padding(0, 4, 8, 0)
        Me.dtpFrom.Name = "dtpFrom"
        Me.dtpFrom.Size = New System.Drawing.Size(104, 24)

        Me.lblTo.AutoSize = True
        Me.lblTo.Margin = New System.Windows.Forms.Padding(0, 8, 4, 0)
        Me.lblTo.Name = "lblTo"
        Me.lblTo.Text = "To:"

        Me.dtpTo.Format = System.Windows.Forms.DateTimePickerFormat.Short
        Me.dtpTo.Margin = New System.Windows.Forms.Padding(0, 4, 8, 0)
        Me.dtpTo.Name = "dtpTo"
        Me.dtpTo.Size = New System.Drawing.Size(104, 24)

        Me.txtQuery.Margin = New System.Windows.Forms.Padding(0, 4, 8, 0)
        Me.txtQuery.Name = "txtQuery"
        Me.txtQuery.PlaceholderText = "TX # or OR #..."
        Me.txtQuery.Size = New System.Drawing.Size(175, 24)

        Me.cboMethod.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboMethod.Margin = New System.Windows.Forms.Padding(0, 4, 8, 0)
        Me.cboMethod.Name = "cboMethod"
        Me.cboMethod.Size = New System.Drawing.Size(132, 24)

        Me.btnSearch.Margin = New System.Windows.Forms.Padding(0, 1, 8, 0)
        Me.btnSearch.Name = "btnSearch"
        Me.btnSearch.Size = New System.Drawing.Size(88, 32)
        Me.btnSearch.Text = "Search"

        Me.btnLoadMore.Margin = New System.Windows.Forms.Padding(0, 1, 0, 0)
        Me.btnLoadMore.Name = "btnLoadMore"
        Me.btnLoadMore.Size = New System.Drawing.Size(142, 32)
        Me.btnLoadMore.Text = "Load More 100"

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.stateOverlay)
        Me.pnlGridCard.Controls.Add(Me.dgvIntents)
        Me.pnlGridCard.Controls.Add(Me.dgvTransactions)

        Me.dgvTransactions.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvTransactions.Name = "dgvTransactions"

        Me.dgvIntents.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvIntents.Name = "dgvIntents"
        Me.dgvIntents.Visible = False

        Me.stateOverlay.Dock = System.Windows.Forms.DockStyle.Fill
        Me.stateOverlay.Name = "stateOverlay"
        Me.stateOverlay.Visible = False

        Me.pnlActions.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pnlActions.Margin = New System.Windows.Forms.Padding(0, 8, 0, 0)
        Me.pnlActions.Name = "pnlActions"
        Me.pnlActions.Size = New System.Drawing.Size(1016, 54)
        Me.pnlActions.Controls.Add(Me.flpActions)

        Me.flpActions.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpActions.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpActions.Name = "flpActions"
        Me.flpActions.WrapContents = False
        Me.flpActions.Controls.Add(Me.btnPreview)
        Me.flpActions.Controls.Add(Me.btnVerifyHash)
        Me.flpActions.Controls.Add(Me.btnReturn)
        Me.flpActions.Controls.Add(Me.btnPrintReturnSlip)
        Me.flpActions.Controls.Add(Me.btnVoid)
        Me.flpActions.Controls.Add(Me.btnRetryIntent)
        Me.flpActions.Controls.Add(Me.btnGatewayRefund)
        Me.flpActions.Controls.Add(Me.btnCashRefund)
        Me.flpActions.Controls.Add(Me.btnOverrideCancel)

        Me.btnPreview.Margin = New System.Windows.Forms.Padding(0, 1, 8, 0)
        Me.btnPreview.Name = "btnPreview"
        Me.btnPreview.Size = New System.Drawing.Size(156, 32)
        Me.btnPreview.Text = "Receipt Preview"

        Me.btnVerifyHash.Margin = New System.Windows.Forms.Padding(0, 1, 8, 0)
        Me.btnVerifyHash.Name = "btnVerifyHash"
        Me.btnVerifyHash.Size = New System.Drawing.Size(124, 32)
        Me.btnVerifyHash.Text = "Verify Hash"

        Me.btnReturn.Margin = New System.Windows.Forms.Padding(0, 1, 8, 0)
        Me.btnReturn.Name = "btnReturn"
        Me.btnReturn.Size = New System.Drawing.Size(116, 32)
        Me.btnReturn.Text = "Return..."

        Me.btnPrintReturnSlip.Margin = New System.Windows.Forms.Padding(0, 1, 8, 0)
        Me.btnPrintReturnSlip.Name = "btnPrintReturnSlip"
        Me.btnPrintReturnSlip.Size = New System.Drawing.Size(156, 32)
        Me.btnPrintReturnSlip.Text = "Print Return Slip..."

        Me.btnVoid.Margin = New System.Windows.Forms.Padding(0, 1, 8, 0)
        Me.btnVoid.Name = "btnVoid"
        Me.btnVoid.Size = New System.Drawing.Size(116, 32)
        Me.btnVoid.Text = "Void..."

        Me.btnRetryIntent.Margin = New System.Windows.Forms.Padding(0, 1, 8, 0)
        Me.btnRetryIntent.Name = "btnRetryIntent"
        Me.btnRetryIntent.Size = New System.Drawing.Size(142, 32)
        Me.btnRetryIntent.Text = "Retry Checkout"
        Me.btnRetryIntent.Visible = False

        Me.btnGatewayRefund.Margin = New System.Windows.Forms.Padding(0, 1, 8, 0)
        Me.btnGatewayRefund.Name = "btnGatewayRefund"
        Me.btnGatewayRefund.Size = New System.Drawing.Size(146, 32)
        Me.btnGatewayRefund.Text = "Gateway Refund"
        Me.btnGatewayRefund.Visible = False

        Me.btnCashRefund.Margin = New System.Windows.Forms.Padding(0, 1, 8, 0)
        Me.btnCashRefund.Name = "btnCashRefund"
        Me.btnCashRefund.Size = New System.Drawing.Size(146, 32)
        Me.btnCashRefund.Text = "Cash Refund (Mgr)"
        Me.btnCashRefund.Visible = False

        Me.btnOverrideCancel.Margin = New System.Windows.Forms.Padding(0, 1, 0, 0)
        Me.btnOverrideCancel.Name = "btnOverrideCancel"
        Me.btnOverrideCancel.Size = New System.Drawing.Size(196, 32)
        Me.btnOverrideCancel.Text = "Cancel Expired Pending (Mgr)"
        Me.btnOverrideCancel.Visible = False

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.AutoScroll = True
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "TransactionHistoryControl"
        Me.Size = New System.Drawing.Size(1016, 560)
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpTopBar.ResumeLayout(False)
        Me.flpSegmented.ResumeLayout(False)
        Me.pnlFilters.ResumeLayout(False)
        Me.flpFilters.ResumeLayout(False)
        Me.flpFilters.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        CType(Me.dgvTransactions, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dgvIntents, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pnlActions.ResumeLayout(False)
        Me.flpActions.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
