<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class StockAuditControl
    Inherits System.Windows.Forms.UserControl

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
    Friend WithEvents tblRoot As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlEntryCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents pnlEntry As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpEntryRow1 As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents flpEntryRow2 As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblProduct As System.Windows.Forms.Label
    Friend WithEvents cboProduct As System.Windows.Forms.ComboBox
    Friend WithEvents lblExpectedCap As System.Windows.Forms.Label
    Friend WithEvents lblExpectedVal As System.Windows.Forms.Label
    Friend WithEvents lblCounted As System.Windows.Forms.Label
    Friend WithEvents nudCounted As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblVariancePreview As System.Windows.Forms.Label
    Friend WithEvents lblSurplusCost As System.Windows.Forms.Label
    Friend WithEvents nudSurplusCost As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblSurplusExpiry As System.Windows.Forms.Label
    Friend WithEvents dtpSurplusExpiry As System.Windows.Forms.DateTimePicker
    Friend WithEvents lblNotes As System.Windows.Forms.Label
    Friend WithEvents txtNotes As System.Windows.Forms.TextBox
    Friend WithEvents btnPostCount As System.Windows.Forms.Button
    Friend WithEvents lblBatchHistoryStatus As System.Windows.Forms.Label
    Friend WithEvents pnlToolbarCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents pnlToolbar As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents chkLatestPerSku As System.Windows.Forms.CheckBox
    Friend WithEvents btnSuggestedAudits As System.Windows.Forms.Button
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents btnExportTools As System.Windows.Forms.Button
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvAudit As System.Windows.Forms.DataGridView
    Friend WithEvents stateOverlay As Global.VISTA.Shared.UI.VistaStateOverlay

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tblRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlEntryCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.pnlEntry = New System.Windows.Forms.TableLayoutPanel()
        Me.flpEntryRow1 = New System.Windows.Forms.FlowLayoutPanel()
        Me.flpEntryRow2 = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblProduct = New System.Windows.Forms.Label()
        Me.cboProduct = New System.Windows.Forms.ComboBox()
        Me.lblExpectedCap = New System.Windows.Forms.Label()
        Me.lblExpectedVal = New System.Windows.Forms.Label()
        Me.lblCounted = New System.Windows.Forms.Label()
        Me.nudCounted = New System.Windows.Forms.NumericUpDown()
        Me.lblVariancePreview = New System.Windows.Forms.Label()
        Me.lblSurplusCost = New System.Windows.Forms.Label()
        Me.nudSurplusCost = New System.Windows.Forms.NumericUpDown()
        Me.lblSurplusExpiry = New System.Windows.Forms.Label()
        Me.dtpSurplusExpiry = New System.Windows.Forms.DateTimePicker()
        Me.lblNotes = New System.Windows.Forms.Label()
        Me.txtNotes = New System.Windows.Forms.TextBox()
        Me.btnPostCount = New System.Windows.Forms.Button()
        Me.lblBatchHistoryStatus = New System.Windows.Forms.Label()
        Me.pnlToolbarCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.pnlToolbar = New System.Windows.Forms.FlowLayoutPanel()
        Me.chkLatestPerSku = New System.Windows.Forms.CheckBox()
        Me.btnSuggestedAudits = New System.Windows.Forms.Button()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.btnExportTools = New System.Windows.Forms.Button()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvAudit = New System.Windows.Forms.DataGridView()
        Me.stateOverlay = New Global.VISTA.Shared.UI.VistaStateOverlay()
        CType(Me.nudCounted, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudSurplusCost, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dgvAudit, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tblRoot.SuspendLayout()
        Me.pnlEntryCard.SuspendLayout()
        Me.pnlEntry.SuspendLayout()
        Me.flpEntryRow1.SuspendLayout()
        Me.flpEntryRow2.SuspendLayout()
        Me.pnlToolbarCard.SuspendLayout()
        Me.pnlToolbar.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        Me.SuspendLayout()

        Me.tblRoot.Name = "tblRoot"
        Me.tblRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tblRoot.ColumnCount = 1
        Me.tblRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tblRoot.RowCount = 3
        Me.tblRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tblRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tblRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tblRoot.Controls.Add(Me.pnlEntryCard, 0, 0)
        Me.tblRoot.Controls.Add(Me.pnlToolbarCard, 0, 1)
        Me.tblRoot.Controls.Add(Me.pnlGridCard, 0, 2)

        Me.pnlEntryCard.AutoSize = True
        Me.pnlEntryCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlEntryCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlEntryCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlEntryCard.Name = "pnlEntryCard"
        Me.pnlEntryCard.Controls.Add(Me.pnlEntry)

        Me.pnlEntry.AutoSize = True
        Me.pnlEntry.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlEntry.Name = "pnlEntry"
        Me.pnlEntry.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlEntry.ColumnCount = 1
        Me.pnlEntry.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.pnlEntry.RowCount = 2
        Me.pnlEntry.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.pnlEntry.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.pnlEntry.Controls.Add(Me.flpEntryRow1, 0, 0)
        Me.pnlEntry.Controls.Add(Me.flpEntryRow2, 0, 1)

        Me.flpEntryRow1.AutoSize = True
        Me.flpEntryRow1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpEntryRow1.Name = "flpEntryRow1"
        Me.flpEntryRow1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpEntryRow1.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpEntryRow1.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.flpEntryRow1.WrapContents = False
        Me.flpEntryRow1.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.lblProduct, Me.cboProduct, Me.lblExpectedCap, Me.lblExpectedVal,
            Me.lblCounted, Me.nudCounted, Me.lblVariancePreview, Me.lblSurplusCost, Me.nudSurplusCost, Me.lblBatchHistoryStatus
        })

        Me.lblProduct.Name = "lblProduct"
        Me.lblProduct.AutoSize = True
        Me.lblProduct.Margin = New System.Windows.Forms.Padding(0, 6, 3, 0)
        Me.lblProduct.Text = "Product:"

        Me.cboProduct.Name = "cboProduct"
        Me.cboProduct.Margin = New System.Windows.Forms.Padding(0, 3, 8, 3)
        Me.cboProduct.Size = New System.Drawing.Size(220, 24)
        Me.cboProduct.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList

        Me.lblExpectedCap.Name = "lblExpectedCap"
        Me.lblExpectedCap.AutoSize = True
        Me.lblExpectedCap.Margin = New System.Windows.Forms.Padding(0, 6, 3, 0)
        Me.lblExpectedCap.Text = "Expected:"

        Me.lblExpectedVal.Name = "lblExpectedVal"
        Me.lblExpectedVal.AutoSize = True
        Me.lblExpectedVal.Margin = New System.Windows.Forms.Padding(0, 6, 8, 0)
        Me.lblExpectedVal.Text = "0"

        Me.lblCounted.Name = "lblCounted"
        Me.lblCounted.AutoSize = True
        Me.lblCounted.Margin = New System.Windows.Forms.Padding(0, 6, 3, 0)
        Me.lblCounted.Text = "Counted:"

        Me.nudCounted.Name = "nudCounted"
        Me.nudCounted.Margin = New System.Windows.Forms.Padding(0, 3, 6, 3)
        Me.nudCounted.Size = New System.Drawing.Size(64, 24)
        Me.nudCounted.Minimum = New Decimal(0)
        Me.nudCounted.Maximum = New Decimal(999999)

        Me.lblVariancePreview.Name = "lblVariancePreview"
        Me.lblVariancePreview.AutoSize = True
        Me.lblVariancePreview.Margin = New System.Windows.Forms.Padding(0, 4, 8, 0)
        Me.lblVariancePreview.Padding = New System.Windows.Forms.Padding(5, 2, 5, 2)
        Me.lblVariancePreview.Text = String.Empty

        Me.lblSurplusCost.Name = "lblSurplusCost"
        Me.lblSurplusCost.AutoSize = True
        Me.lblSurplusCost.Margin = New System.Windows.Forms.Padding(0, 6, 3, 0)
        Me.lblSurplusCost.Text = "Surplus Cost:"

        Me.nudSurplusCost.Name = "nudSurplusCost"
        Me.nudSurplusCost.Margin = New System.Windows.Forms.Padding(0, 3, 6, 3)
        Me.nudSurplusCost.Size = New System.Drawing.Size(76, 24)
        Me.nudSurplusCost.DecimalPlaces = 2
        Me.nudSurplusCost.Minimum = New Decimal(0)
        Me.nudSurplusCost.Maximum = New Decimal(9999999)

        Me.flpEntryRow2.AutoSize = True
        Me.flpEntryRow2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpEntryRow2.Name = "flpEntryRow2"
        Me.flpEntryRow2.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpEntryRow2.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpEntryRow2.Margin = New System.Windows.Forms.Padding(0)
        Me.flpEntryRow2.WrapContents = False
        Me.flpEntryRow2.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.lblSurplusExpiry, Me.dtpSurplusExpiry, Me.lblNotes, Me.txtNotes, Me.btnPostCount
        })

        Me.lblSurplusExpiry.Name = "lblSurplusExpiry"
        Me.lblSurplusExpiry.AutoSize = True
        Me.lblSurplusExpiry.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblSurplusExpiry.Text = "Surplus Expiry:"

        Me.dtpSurplusExpiry.Name = "dtpSurplusExpiry"
        Me.dtpSurplusExpiry.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.dtpSurplusExpiry.Size = New System.Drawing.Size(135, 24)
        Me.dtpSurplusExpiry.Format = System.Windows.Forms.DateTimePickerFormat.Short

        Me.lblNotes.Name = "lblNotes"
        Me.lblNotes.AutoSize = True
        Me.lblNotes.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblNotes.Text = "Notes:"

        Me.txtNotes.Name = "txtNotes"
        Me.txtNotes.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.txtNotes.PlaceholderText = "Required if physical count differs from expected..."
        Me.txtNotes.Size = New System.Drawing.Size(250, 24)

        Me.btnPostCount.Name = "btnPostCount"
        Me.btnPostCount.AutoSize = True
        Me.btnPostCount.Margin = New System.Windows.Forms.Padding(0)
        Me.btnPostCount.Text = "Post Count"

        Me.lblBatchHistoryStatus.Name = "lblBatchHistoryStatus"
        Me.lblBatchHistoryStatus.AutoSize = True
        Me.lblBatchHistoryStatus.Margin = New System.Windows.Forms.Padding(0, 6, 0, 0)
        Me.lblBatchHistoryStatus.Text = String.Empty

        Me.pnlToolbarCard.AutoSize = True
        Me.pnlToolbarCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlToolbarCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlToolbarCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlToolbarCard.Name = "pnlToolbarCard"
        Me.pnlToolbarCard.Controls.Add(Me.pnlToolbar)

        Me.pnlToolbar.AutoSize = True
        Me.pnlToolbar.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlToolbar.Name = "pnlToolbar"
        Me.pnlToolbar.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlToolbar.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.pnlToolbar.WrapContents = False
        Me.pnlToolbar.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.chkLatestPerSku, Me.btnSuggestedAudits, Me.btnRefresh, Me.btnExportTools
        })

        Me.chkLatestPerSku.Name = "chkLatestPerSku"
        Me.chkLatestPerSku.AutoSize = True
        Me.chkLatestPerSku.Margin = New System.Windows.Forms.Padding(0, 5, 14, 3)
        Me.chkLatestPerSku.Padding = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.chkLatestPerSku.Text = "Show Latest Audit Per SKU"

        Me.btnSuggestedAudits.Name = "btnSuggestedAudits"
        Me.btnSuggestedAudits.AutoSize = True
        Me.btnSuggestedAudits.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnSuggestedAudits.Text = "Suggested Audits..."

        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.AutoSize = True
        Me.btnRefresh.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnRefresh.Text = "Refresh"

        Me.btnExportTools.Name = "btnExportTools"
        Me.btnExportTools.AutoSize = True
        Me.btnExportTools.Margin = New System.Windows.Forms.Padding(0)
        Me.btnExportTools.Text = "Export / Tools ▾"

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvAudit)
        Me.pnlGridCard.Controls.Add(Me.stateOverlay)

        Me.dgvAudit.Name = "dgvAudit"
        Me.dgvAudit.Dock = System.Windows.Forms.DockStyle.Fill

        Me.stateOverlay.Name = "stateOverlay"
        Me.stateOverlay.Dock = System.Windows.Forms.DockStyle.Fill
        Me.stateOverlay.Visible = False

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Name = "StockAuditControl"
        Me.Size = New System.Drawing.Size(990, 560)
        Me.Controls.Add(Me.tblRoot)
        CType(Me.nudCounted, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudSurplusCost, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dgvAudit, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tblRoot.ResumeLayout(False)
        Me.tblRoot.PerformLayout()
        Me.pnlEntryCard.ResumeLayout(False)
        Me.pnlEntryCard.PerformLayout()
        Me.pnlEntry.ResumeLayout(False)
        Me.pnlEntry.PerformLayout()
        Me.flpEntryRow1.ResumeLayout(False)
        Me.flpEntryRow1.PerformLayout()
        Me.flpEntryRow2.ResumeLayout(False)
        Me.flpEntryRow2.PerformLayout()
        Me.pnlToolbarCard.ResumeLayout(False)
        Me.pnlToolbarCard.PerformLayout()
        Me.pnlToolbar.ResumeLayout(False)
        Me.pnlToolbar.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
