<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ShrinkageControl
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
    Friend WithEvents lblBatch As System.Windows.Forms.Label
    Friend WithEvents cboBatch As System.Windows.Forms.ComboBox
    Friend WithEvents lblQtyLost As System.Windows.Forms.Label
    Friend WithEvents nudQtyLost As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblReason As System.Windows.Forms.Label
    Friend WithEvents cboReason As System.Windows.Forms.ComboBox
    Friend WithEvents lblNotes As System.Windows.Forms.Label
    Friend WithEvents txtNotes As System.Windows.Forms.TextBox
    Friend WithEvents btnRecord As System.Windows.Forms.Button
    Friend WithEvents pnlToolbarCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents pnlToolbar As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblMonthlyTotal As System.Windows.Forms.Label
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents btnExportTools As System.Windows.Forms.Button
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvShrinkage As System.Windows.Forms.DataGridView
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
        Me.lblBatch = New System.Windows.Forms.Label()
        Me.cboBatch = New System.Windows.Forms.ComboBox()
        Me.lblQtyLost = New System.Windows.Forms.Label()
        Me.nudQtyLost = New System.Windows.Forms.NumericUpDown()
        Me.lblReason = New System.Windows.Forms.Label()
        Me.cboReason = New System.Windows.Forms.ComboBox()
        Me.lblNotes = New System.Windows.Forms.Label()
        Me.txtNotes = New System.Windows.Forms.TextBox()
        Me.btnRecord = New System.Windows.Forms.Button()
        Me.pnlToolbarCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.pnlToolbar = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblMonthlyTotal = New System.Windows.Forms.Label()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.btnExportTools = New System.Windows.Forms.Button()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvShrinkage = New System.Windows.Forms.DataGridView()
        Me.stateOverlay = New Global.VISTA.Shared.UI.VistaStateOverlay()
        CType(Me.nudQtyLost, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dgvShrinkage, System.ComponentModel.ISupportInitialize).BeginInit()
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
            Me.lblProduct, Me.cboProduct, Me.lblBatch, Me.cboBatch, Me.lblQtyLost, Me.nudQtyLost
        })

        Me.lblProduct.Name = "lblProduct"
        Me.lblProduct.AutoSize = True
        Me.lblProduct.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblProduct.Text = "Product:"

        Me.cboProduct.Name = "cboProduct"
        Me.cboProduct.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.cboProduct.Size = New System.Drawing.Size(235, 24)
        Me.cboProduct.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList

        Me.lblBatch.Name = "lblBatch"
        Me.lblBatch.AutoSize = True
        Me.lblBatch.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblBatch.Text = "Batch:"

        Me.cboBatch.Name = "cboBatch"
        Me.cboBatch.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.cboBatch.Size = New System.Drawing.Size(250, 24)
        Me.cboBatch.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList

        Me.lblQtyLost.Name = "lblQtyLost"
        Me.lblQtyLost.AutoSize = True
        Me.lblQtyLost.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblQtyLost.Text = "Qty Lost:"

        Me.nudQtyLost.Name = "nudQtyLost"
        Me.nudQtyLost.Margin = New System.Windows.Forms.Padding(0, 3, 0, 3)
        Me.nudQtyLost.Size = New System.Drawing.Size(85, 24)
        Me.nudQtyLost.Minimum = New Decimal(1)
        Me.nudQtyLost.Maximum = New Decimal(999999)

        Me.flpEntryRow2.AutoSize = True
        Me.flpEntryRow2.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpEntryRow2.Name = "flpEntryRow2"
        Me.flpEntryRow2.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpEntryRow2.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpEntryRow2.Margin = New System.Windows.Forms.Padding(0)
        Me.flpEntryRow2.WrapContents = False
        Me.flpEntryRow2.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.lblReason, Me.cboReason, Me.lblNotes, Me.txtNotes, Me.btnRecord
        })

        Me.lblReason.Name = "lblReason"
        Me.lblReason.AutoSize = True
        Me.lblReason.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblReason.Text = "Stock Out / Shrinkage (Reason):"

        Me.cboReason.Name = "cboReason"
        Me.cboReason.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.cboReason.Size = New System.Drawing.Size(145, 24)
        Me.cboReason.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList

        Me.lblNotes.Name = "lblNotes"
        Me.lblNotes.AutoSize = True
        Me.lblNotes.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblNotes.Text = "Notes:"

        Me.txtNotes.Name = "txtNotes"
        Me.txtNotes.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.txtNotes.PlaceholderText = "Required explanation for loss write-off..."
        Me.txtNotes.Size = New System.Drawing.Size(300, 24)

        Me.btnRecord.Name = "btnRecord"
        Me.btnRecord.AutoSize = True
        Me.btnRecord.Margin = New System.Windows.Forms.Padding(0)
        Me.btnRecord.Text = "Record Shrinkage"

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
            Me.lblMonthlyTotal, Me.btnRefresh, Me.btnExportTools
        })

        Me.lblMonthlyTotal.Name = "lblMonthlyTotal"
        Me.lblMonthlyTotal.AutoSize = True
        Me.lblMonthlyTotal.Margin = New System.Windows.Forms.Padding(0, 6, 20, 0)
        Me.lblMonthlyTotal.Text = "Current Month Total Loss: ₱0.00"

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
        Me.pnlGridCard.Controls.Add(Me.dgvShrinkage)
        Me.pnlGridCard.Controls.Add(Me.stateOverlay)

        Me.dgvShrinkage.Name = "dgvShrinkage"
        Me.dgvShrinkage.Dock = System.Windows.Forms.DockStyle.Fill

        Me.stateOverlay.Name = "stateOverlay"
        Me.stateOverlay.Dock = System.Windows.Forms.DockStyle.Fill
        Me.stateOverlay.Visible = False

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Name = "ShrinkageControl"
        Me.Size = New System.Drawing.Size(990, 560)
        Me.Controls.Add(Me.tblRoot)
        CType(Me.nudQtyLost, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dgvShrinkage, System.ComponentModel.ISupportInitialize).EndInit()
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
