<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class VendorReturnDialog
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
    Friend WithEvents pnlMetaCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpMeta As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblReason As System.Windows.Forms.Label
    Friend WithEvents cboReason As System.Windows.Forms.ComboBox
    Friend WithEvents lblSettlement As System.Windows.Forms.Label
    Friend WithEvents cboSettlement As System.Windows.Forms.ComboBox
    Friend WithEvents lblMemoRef As System.Windows.Forms.Label
    Friend WithEvents txtMemoRef As System.Windows.Forms.TextBox
    Friend WithEvents lblNotes As System.Windows.Forms.Label
    Friend WithEvents txtNotes As System.Windows.Forms.TextBox
    Friend WithEvents dgvLines As System.Windows.Forms.DataGridView
    Friend WithEvents tlpFooter As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTotal As System.Windows.Forms.Label
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnPostReturn As System.Windows.Forms.Button
    Friend WithEvents btnCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblHeading = New System.Windows.Forms.Label()
        Me.pnlMetaCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpMeta = New System.Windows.Forms.TableLayoutPanel()
        Me.lblReason = New System.Windows.Forms.Label()
        Me.cboReason = New System.Windows.Forms.ComboBox()
        Me.lblSettlement = New System.Windows.Forms.Label()
        Me.cboSettlement = New System.Windows.Forms.ComboBox()
        Me.lblMemoRef = New System.Windows.Forms.Label()
        Me.txtMemoRef = New System.Windows.Forms.TextBox()
        Me.lblNotes = New System.Windows.Forms.Label()
        Me.txtNotes = New System.Windows.Forms.TextBox()
        Me.dgvLines = New System.Windows.Forms.DataGridView()
        Me.tlpFooter = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTotal = New System.Windows.Forms.Label()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnPostReturn = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        CType(Me.dgvLines, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.pnlMetaCard.SuspendLayout()
        Me.tlpMeta.SuspendLayout()
        Me.tlpFooter.SuspendLayout()
        Me.flpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.Padding = New System.Windows.Forms.Padding(14)
        Me.tlpRoot.RowCount = 4
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 44.0!))
        Me.tlpRoot.Controls.Add(Me.lblHeading, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlMetaCard, 0, 1)
        Me.tlpRoot.Controls.Add(Me.dgvLines, 0, 2)
        Me.tlpRoot.Controls.Add(Me.tlpFooter, 0, 3)

        Me.lblHeading.AutoSize = True
        Me.lblHeading.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.lblHeading.Name = "lblHeading"
        Me.lblHeading.Text = "Return to Supplier (RTV)"

        Me.pnlMetaCard.AutoSize = True
        Me.pnlMetaCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlMetaCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlMetaCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlMetaCard.Name = "pnlMetaCard"
        Me.pnlMetaCard.Controls.Add(Me.tlpMeta)

        Me.tlpMeta.AutoSize = True
        Me.tlpMeta.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpMeta.ColumnCount = 4
        Me.tlpMeta.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpMeta.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tlpMeta.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpMeta.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tlpMeta.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpMeta.Name = "tlpMeta"
        Me.tlpMeta.RowCount = 2
        Me.tlpMeta.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpMeta.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpMeta.Controls.Add(Me.lblReason, 0, 0)
        Me.tlpMeta.Controls.Add(Me.cboReason, 1, 0)
        Me.tlpMeta.Controls.Add(Me.lblSettlement, 2, 0)
        Me.tlpMeta.Controls.Add(Me.cboSettlement, 3, 0)
        Me.tlpMeta.Controls.Add(Me.lblMemoRef, 0, 1)
        Me.tlpMeta.Controls.Add(Me.txtMemoRef, 1, 1)
        Me.tlpMeta.Controls.Add(Me.lblNotes, 2, 1)
        Me.tlpMeta.Controls.Add(Me.txtNotes, 3, 1)

        Me.lblReason.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblReason.AutoSize = True
        Me.lblReason.Margin = New System.Windows.Forms.Padding(0, 4, 8, 6)
        Me.lblReason.Name = "lblReason"
        Me.lblReason.Text = "Reason *"

        Me.cboReason.Dock = System.Windows.Forms.DockStyle.Top
        Me.cboReason.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboReason.Margin = New System.Windows.Forms.Padding(0, 0, 12, 6)
        Me.cboReason.Name = "cboReason"

        Me.lblSettlement.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblSettlement.AutoSize = True
        Me.lblSettlement.Margin = New System.Windows.Forms.Padding(0, 4, 8, 6)
        Me.lblSettlement.Name = "lblSettlement"
        Me.lblSettlement.Text = "Settlement *"

        Me.cboSettlement.Dock = System.Windows.Forms.DockStyle.Top
        Me.cboSettlement.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboSettlement.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.cboSettlement.Name = "cboSettlement"

        Me.lblMemoRef.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblMemoRef.AutoSize = True
        Me.lblMemoRef.Margin = New System.Windows.Forms.Padding(0, 4, 8, 0)
        Me.lblMemoRef.Name = "lblMemoRef"
        Me.lblMemoRef.Text = "Credit Memo Ref"

        Me.txtMemoRef.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtMemoRef.Margin = New System.Windows.Forms.Padding(0, 0, 12, 0)
        Me.txtMemoRef.MaxLength = 128
        Me.txtMemoRef.Name = "txtMemoRef"
        Me.txtMemoRef.PlaceholderText = "Optional supplier credit memo #"

        Me.lblNotes.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblNotes.AutoSize = True
        Me.lblNotes.Margin = New System.Windows.Forms.Padding(0, 4, 8, 0)
        Me.lblNotes.Name = "lblNotes"
        Me.lblNotes.Text = "Notes"

        Me.txtNotes.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtNotes.Margin = New System.Windows.Forms.Padding(0)
        Me.txtNotes.MaxLength = 500
        Me.txtNotes.Name = "txtNotes"
        Me.txtNotes.PlaceholderText = "Optional inspection / return notes..."

        Me.dgvLines.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvLines.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.dgvLines.Name = "dgvLines"

        Me.tlpFooter.AutoSize = True
        Me.tlpFooter.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpFooter.ColumnCount = 2
        Me.tlpFooter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpFooter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFooter.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpFooter.Name = "tlpFooter"
        Me.tlpFooter.RowCount = 1
        Me.tlpFooter.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFooter.Controls.Add(Me.lblTotal, 0, 0)
        Me.tlpFooter.Controls.Add(Me.flpButtons, 1, 0)

        Me.lblTotal.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblTotal.AutoSize = True
        Me.lblTotal.Margin = New System.Windows.Forms.Padding(0)
        Me.lblTotal.Name = "lblTotal"
        Me.lblTotal.Text = "Estimated Return Credit: ₱0.00"

        Me.flpButtons.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.flpButtons.AutoSize = True
        Me.flpButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpButtons.Margin = New System.Windows.Forms.Padding(0)
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.WrapContents = False
        Me.flpButtons.Controls.Add(Me.btnPostReturn)
        Me.flpButtons.Controls.Add(Me.btnCancel)

        Me.btnPostReturn.AutoSize = True
        Me.btnPostReturn.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnPostReturn.Name = "btnPostReturn"
        Me.btnPostReturn.Text = "Post Supplier Return"

        Me.btnCancel.AutoSize = True
        Me.btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel
        Me.btnCancel.Margin = New System.Windows.Forms.Padding(0)
        Me.btnCancel.Name = "btnCancel"
        Me.btnCancel.Text = "Cancel"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(880, 520)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "VendorReturnDialog"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Return to Supplier (RTV)"
        CType(Me.dgvLines, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlMetaCard.ResumeLayout(False)
        Me.pnlMetaCard.PerformLayout()
        Me.tlpMeta.ResumeLayout(False)
        Me.tlpMeta.PerformLayout()
        Me.tlpFooter.ResumeLayout(False)
        Me.tlpFooter.PerformLayout()
        Me.flpButtons.ResumeLayout(False)
        Me.flpButtons.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
