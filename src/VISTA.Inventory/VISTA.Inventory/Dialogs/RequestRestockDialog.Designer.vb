<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class RequestRestockDialog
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
    Friend WithEvents tabMain As System.Windows.Forms.TabControl
    Friend WithEvents tabNewRequest As System.Windows.Forms.TabPage
    Friend WithEvents tlpNew As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlSnapshotCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpSnapshot As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblProductVal As System.Windows.Forms.Label
    Friend WithEvents lblMetricsVal As System.Windows.Forms.Label
    Friend WithEvents tlpForm As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblQty As System.Windows.Forms.Label
    Friend WithEvents nudQuantity As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblUrgency As System.Windows.Forms.Label
    Friend WithEvents cboUrgency As System.Windows.Forms.ComboBox
    Friend WithEvents lblReason As System.Windows.Forms.Label
    Friend WithEvents txtReason As System.Windows.Forms.TextBox
    Friend WithEvents tabSubmitted As System.Windows.Forms.TabPage
    Friend WithEvents tlpSubmitted As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents dgvRequests As System.Windows.Forms.DataGridView
    Friend WithEvents flpSubmittedActions As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnCancelRequest As System.Windows.Forms.Button
    Friend WithEvents flpFooter As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnSubmit As System.Windows.Forms.Button
    Friend WithEvents btnClose As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.tabMain = New System.Windows.Forms.TabControl()
        Me.tabNewRequest = New System.Windows.Forms.TabPage()
        Me.tlpNew = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlSnapshotCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpSnapshot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblProductVal = New System.Windows.Forms.Label()
        Me.lblMetricsVal = New System.Windows.Forms.Label()
        Me.tlpForm = New System.Windows.Forms.TableLayoutPanel()
        Me.lblQty = New System.Windows.Forms.Label()
        Me.nudQuantity = New System.Windows.Forms.NumericUpDown()
        Me.lblUrgency = New System.Windows.Forms.Label()
        Me.cboUrgency = New System.Windows.Forms.ComboBox()
        Me.lblReason = New System.Windows.Forms.Label()
        Me.txtReason = New System.Windows.Forms.TextBox()
        Me.tabSubmitted = New System.Windows.Forms.TabPage()
        Me.tlpSubmitted = New System.Windows.Forms.TableLayoutPanel()
        Me.dgvRequests = New System.Windows.Forms.DataGridView()
        Me.flpSubmittedActions = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnCancelRequest = New System.Windows.Forms.Button()
        Me.flpFooter = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnSubmit = New System.Windows.Forms.Button()
        Me.btnClose = New System.Windows.Forms.Button()
        CType(Me.nudQuantity, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dgvRequests, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.tabMain.SuspendLayout()
        Me.tabNewRequest.SuspendLayout()
        Me.tlpNew.SuspendLayout()
        Me.pnlSnapshotCard.SuspendLayout()
        Me.tlpSnapshot.SuspendLayout()
        Me.tlpForm.SuspendLayout()
        Me.tabSubmitted.SuspendLayout()
        Me.tlpSubmitted.SuspendLayout()
        Me.flpSubmittedActions.SuspendLayout()
        Me.flpFooter.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.Padding = New System.Windows.Forms.Padding(12)
        Me.tlpRoot.RowCount = 2
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.tabMain, 0, 0)
        Me.tlpRoot.Controls.Add(Me.flpFooter, 0, 1)

        Me.tabMain.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tabMain.Name = "tabMain"
        Me.tabMain.Padding = New System.Drawing.Point(12, 4)

        Me.tabNewRequest.Name = "tabNewRequest"
        Me.tabNewRequest.Padding = New System.Windows.Forms.Padding(10)
        Me.tabNewRequest.Text = "New Request"
        Me.tabNewRequest.Controls.Add(Me.tlpNew)

        Me.tlpNew.ColumnCount = 1
        Me.tlpNew.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpNew.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpNew.Name = "tlpNew"
        Me.tlpNew.RowCount = 2
        Me.tlpNew.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpNew.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpNew.Controls.Add(Me.pnlSnapshotCard, 0, 0)
        Me.tlpNew.Controls.Add(Me.tlpForm, 0, 1)

        Me.pnlSnapshotCard.AutoSize = True
        Me.pnlSnapshotCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlSnapshotCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlSnapshotCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.pnlSnapshotCard.Name = "pnlSnapshotCard"
        Me.pnlSnapshotCard.Controls.Add(Me.tlpSnapshot)

        Me.tlpSnapshot.AutoSize = True
        Me.tlpSnapshot.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpSnapshot.ColumnCount = 1
        Me.tlpSnapshot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpSnapshot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpSnapshot.Name = "tlpSnapshot"
        Me.tlpSnapshot.RowCount = 2
        Me.tlpSnapshot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpSnapshot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpSnapshot.Controls.Add(Me.lblProductVal, 0, 0)
        Me.tlpSnapshot.Controls.Add(Me.lblMetricsVal, 0, 1)

        Me.lblProductVal.AutoSize = True
        Me.lblProductVal.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblProductVal.Name = "lblProductVal"
        Me.lblProductVal.Text = "Select a product on Stock Dashboard"

        Me.lblMetricsVal.AutoSize = True
        Me.lblMetricsVal.Margin = New System.Windows.Forms.Padding(0)
        Me.lblMetricsVal.Name = "lblMetricsVal"
        Me.lblMetricsVal.Text = "Stock: - | 30d Avg/Day: - | Est. Runway: -"

        Me.tlpForm.ColumnCount = 2
        Me.tlpForm.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 160.0!))
        Me.tlpForm.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpForm.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpForm.Name = "tlpForm"
        Me.tlpForm.RowCount = 3
        Me.tlpForm.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpForm.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpForm.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpForm.Controls.Add(Me.lblQty, 0, 0)
        Me.tlpForm.Controls.Add(Me.nudQuantity, 1, 0)
        Me.tlpForm.Controls.Add(Me.lblUrgency, 0, 1)
        Me.tlpForm.Controls.Add(Me.cboUrgency, 1, 1)
        Me.tlpForm.Controls.Add(Me.lblReason, 0, 2)
        Me.tlpForm.Controls.Add(Me.txtReason, 1, 2)

        Me.lblQty.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblQty.AutoSize = True
        Me.lblQty.Margin = New System.Windows.Forms.Padding(0, 6, 8, 6)
        Me.lblQty.Name = "lblQty"
        Me.lblQty.Text = "Requested Quantity:"

        Me.nudQuantity.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.nudQuantity.Margin = New System.Windows.Forms.Padding(0, 4, 0, 8)
        Me.nudQuantity.Maximum = New Decimal(New Integer() {100000, 0, 0, 0})
        Me.nudQuantity.Minimum = New Decimal(New Integer() {1, 0, 0, 0})
        Me.nudQuantity.Name = "nudQuantity"
        Me.nudQuantity.Size = New System.Drawing.Size(140, 24)
        Me.nudQuantity.Value = New Decimal(New Integer() {10, 0, 0, 0})

        Me.lblUrgency.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblUrgency.AutoSize = True
        Me.lblUrgency.Margin = New System.Windows.Forms.Padding(0, 6, 8, 6)
        Me.lblUrgency.Name = "lblUrgency"
        Me.lblUrgency.Text = "Urgency:"

        Me.cboUrgency.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.cboUrgency.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboUrgency.Margin = New System.Windows.Forms.Padding(0, 4, 0, 8)
        Me.cboUrgency.Name = "cboUrgency"
        Me.cboUrgency.Size = New System.Drawing.Size(180, 24)

        Me.lblReason.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left
        Me.lblReason.AutoSize = True
        Me.lblReason.Margin = New System.Windows.Forms.Padding(0, 8, 8, 6)
        Me.lblReason.Name = "lblReason"
        Me.lblReason.Text = "Reason / Notes:"

        Me.txtReason.Dock = System.Windows.Forms.DockStyle.Fill
        Me.txtReason.Margin = New System.Windows.Forms.Padding(0, 4, 0, 4)
        Me.txtReason.MaxLength = 500
        Me.txtReason.Multiline = True
        Me.txtReason.Name = "txtReason"
        Me.txtReason.PlaceholderText = "Explain urgency, seasonal demand, or stockout risk..."

        Me.tabSubmitted.Name = "tabSubmitted"
        Me.tabSubmitted.Padding = New System.Windows.Forms.Padding(8)
        Me.tabSubmitted.Text = "Submitted Requests"
        Me.tabSubmitted.Controls.Add(Me.tlpSubmitted)

        Me.tlpSubmitted.ColumnCount = 1
        Me.tlpSubmitted.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpSubmitted.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpSubmitted.Name = "tlpSubmitted"
        Me.tlpSubmitted.RowCount = 2
        Me.tlpSubmitted.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpSubmitted.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpSubmitted.Controls.Add(Me.dgvRequests, 0, 0)
        Me.tlpSubmitted.Controls.Add(Me.flpSubmittedActions, 0, 1)

        Me.dgvRequests.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvRequests.Name = "dgvRequests"

        Me.flpSubmittedActions.AutoSize = True
        Me.flpSubmittedActions.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpSubmittedActions.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpSubmittedActions.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft
        Me.flpSubmittedActions.Margin = New System.Windows.Forms.Padding(0, 8, 0, 0)
        Me.flpSubmittedActions.Name = "flpSubmittedActions"
        Me.flpSubmittedActions.Controls.Add(Me.btnCancelRequest)

        Me.btnCancelRequest.AutoSize = True
        Me.btnCancelRequest.Margin = New System.Windows.Forms.Padding(0)
        Me.btnCancelRequest.Name = "btnCancelRequest"
        Me.btnCancelRequest.Text = "Cancel Request"

        Me.tabMain.Controls.Add(Me.tabNewRequest)
        Me.tabMain.Controls.Add(Me.tabSubmitted)

        Me.flpFooter.AutoSize = True
        Me.flpFooter.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpFooter.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpFooter.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft
        Me.flpFooter.Margin = New System.Windows.Forms.Padding(0, 10, 0, 0)
        Me.flpFooter.Name = "flpFooter"
        Me.flpFooter.Controls.Add(Me.btnClose)
        Me.flpFooter.Controls.Add(Me.btnSubmit)

        Me.btnSubmit.AutoSize = True
        Me.btnSubmit.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnSubmit.Name = "btnSubmit"
        Me.btnSubmit.Text = "Submit Request"

        Me.btnClose.AutoSize = True
        Me.btnClose.DialogResult = System.Windows.Forms.DialogResult.Cancel
        Me.btnClose.Margin = New System.Windows.Forms.Padding(0)
        Me.btnClose.Name = "btnClose"
        Me.btnClose.Text = "Close"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnClose
        Me.ClientSize = New System.Drawing.Size(760, 490)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "RequestRestockDialog"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Restock Request"
        CType(Me.nudQuantity, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dgvRequests, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tabMain.ResumeLayout(False)
        Me.tabNewRequest.ResumeLayout(False)
        Me.tlpNew.ResumeLayout(False)
        Me.tlpNew.PerformLayout()
        Me.pnlSnapshotCard.ResumeLayout(False)
        Me.pnlSnapshotCard.PerformLayout()
        Me.tlpSnapshot.ResumeLayout(False)
        Me.tlpSnapshot.PerformLayout()
        Me.tlpForm.ResumeLayout(False)
        Me.tlpForm.PerformLayout()
        Me.tabSubmitted.ResumeLayout(False)
        Me.tlpSubmitted.ResumeLayout(False)
        Me.tlpSubmitted.PerformLayout()
        Me.flpSubmittedActions.ResumeLayout(False)
        Me.flpSubmittedActions.PerformLayout()
        Me.flpFooter.ResumeLayout(False)
        Me.flpFooter.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
