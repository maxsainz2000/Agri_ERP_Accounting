<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class GoodsReceivingControl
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
    Friend WithEvents tlpRoot As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlHeaderCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents flpHeader As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblSelectPo As System.Windows.Forms.Label
    Friend WithEvents cboSubmittedPo As System.Windows.Forms.ComboBox
    Friend WithEvents lblSupplierInvoice As System.Windows.Forms.Label
    Friend WithEvents txtSupplierInvoice As System.Windows.Forms.TextBox
    Friend WithEvents lblSupplierDr As System.Windows.Forms.Label
    Friend WithEvents txtSupplierDr As System.Windows.Forms.TextBox
    Friend WithEvents lblNotes As System.Windows.Forms.Label
    Friend WithEvents txtNotes As System.Windows.Forms.TextBox
    Friend WithEvents btnConfirm As System.Windows.Forms.Button
    Friend WithEvents btnTools As System.Windows.Forms.Button
    Friend WithEvents pnlLegend As System.Windows.Forms.Panel
    Friend WithEvents lblLegend As System.Windows.Forms.Label
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvIntake As System.Windows.Forms.DataGridView
    Friend WithEvents pnlTotalsCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpTotals As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblExVatCaption As System.Windows.Forms.Label
    Friend WithEvents lblExVatValue As System.Windows.Forms.Label
    Friend WithEvents lblVatCaption As System.Windows.Forms.Label
    Friend WithEvents lblVatValue As System.Windows.Forms.Label
    Friend WithEvents lblGrossCaption As System.Windows.Forms.Label
    Friend WithEvents lblGrossValue As System.Windows.Forms.Label

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlHeaderCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.flpHeader = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblSelectPo = New System.Windows.Forms.Label()
        Me.cboSubmittedPo = New System.Windows.Forms.ComboBox()
        Me.lblSupplierInvoice = New System.Windows.Forms.Label()
        Me.txtSupplierInvoice = New System.Windows.Forms.TextBox()
        Me.lblSupplierDr = New System.Windows.Forms.Label()
        Me.txtSupplierDr = New System.Windows.Forms.TextBox()
        Me.lblNotes = New System.Windows.Forms.Label()
        Me.txtNotes = New System.Windows.Forms.TextBox()
        Me.btnConfirm = New System.Windows.Forms.Button()
        Me.btnTools = New System.Windows.Forms.Button()
        Me.pnlLegend = New System.Windows.Forms.Panel()
        Me.lblLegend = New System.Windows.Forms.Label()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvIntake = New System.Windows.Forms.DataGridView()
        Me.pnlTotalsCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpTotals = New System.Windows.Forms.TableLayoutPanel()
        Me.lblExVatCaption = New System.Windows.Forms.Label()
        Me.lblExVatValue = New System.Windows.Forms.Label()
        Me.lblVatCaption = New System.Windows.Forms.Label()
        Me.lblVatValue = New System.Windows.Forms.Label()
        Me.lblGrossCaption = New System.Windows.Forms.Label()
        Me.lblGrossValue = New System.Windows.Forms.Label()
        CType(Me.dgvIntake, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.pnlHeaderCard.SuspendLayout()
        Me.flpHeader.SuspendLayout()
        Me.pnlLegend.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        Me.pnlTotalsCard.SuspendLayout()
        Me.tlpTotals.SuspendLayout()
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
        Me.tlpRoot.Controls.Add(Me.pnlHeaderCard, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlLegend, 0, 1)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 2)
        Me.tlpRoot.Controls.Add(Me.pnlTotalsCard, 0, 3)

        Me.pnlHeaderCard.AutoSize = True
        Me.pnlHeaderCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlHeaderCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlHeaderCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.pnlHeaderCard.Name = "pnlHeaderCard"
        Me.pnlHeaderCard.Controls.Add(Me.flpHeader)

        Me.flpHeader.AutoSize = True
        Me.flpHeader.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpHeader.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpHeader.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpHeader.Name = "flpHeader"
        Me.flpHeader.WrapContents = False

        Me.lblSelectPo.AutoSize = True
        Me.lblSelectPo.Margin = New System.Windows.Forms.Padding(0, 6, 4, 6)
        Me.lblSelectPo.Name = "lblSelectPo"
        Me.lblSelectPo.Text = "PO:"

        Me.cboSubmittedPo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboSubmittedPo.Margin = New System.Windows.Forms.Padding(0, 3, 6, 3)
        Me.cboSubmittedPo.Name = "cboSubmittedPo"
        Me.cboSubmittedPo.Width = 132

        Me.lblSupplierInvoice.AutoSize = True
        Me.lblSupplierInvoice.Margin = New System.Windows.Forms.Padding(0, 6, 4, 6)
        Me.lblSupplierInvoice.Name = "lblSupplierInvoice"
        Me.lblSupplierInvoice.Text = "Inv #:"

        Me.txtSupplierInvoice.Margin = New System.Windows.Forms.Padding(0, 3, 6, 3)
        Me.txtSupplierInvoice.MaxLength = 128
        Me.txtSupplierInvoice.Name = "txtSupplierInvoice"
        Me.txtSupplierInvoice.PlaceholderText = "Supplier Invoice #..."
        Me.txtSupplierInvoice.Width = 96

        Me.lblSupplierDr.AutoSize = True
        Me.lblSupplierDr.Margin = New System.Windows.Forms.Padding(0, 6, 4, 6)
        Me.lblSupplierDr.Name = "lblSupplierDr"
        Me.lblSupplierDr.Text = "DR #:"

        Me.txtSupplierDr.Margin = New System.Windows.Forms.Padding(0, 3, 6, 3)
        Me.txtSupplierDr.MaxLength = 128
        Me.txtSupplierDr.Name = "txtSupplierDr"
        Me.txtSupplierDr.PlaceholderText = "Supplier DR #..."
        Me.txtSupplierDr.Width = 92

        Me.lblNotes.AutoSize = True
        Me.lblNotes.Margin = New System.Windows.Forms.Padding(0, 6, 4, 6)
        Me.lblNotes.Name = "lblNotes"
        Me.lblNotes.Text = "Notes:"

        Me.txtNotes.Margin = New System.Windows.Forms.Padding(0, 3, 6, 3)
        Me.txtNotes.Name = "txtNotes"
        Me.txtNotes.PlaceholderText = "Receipt notes..."
        Me.txtNotes.Width = 108

        Me.btnConfirm.AutoSize = True
        Me.btnConfirm.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnConfirm.Name = "btnConfirm"
        Me.btnConfirm.Text = "Confirm Receipt"

        Me.btnTools.AutoSize = True
        Me.btnTools.Margin = New System.Windows.Forms.Padding(0)
        Me.btnTools.Name = "btnTools"
        Me.btnTools.Text = "Tools ▾"

        Me.flpHeader.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.lblSelectPo, Me.cboSubmittedPo, Me.lblSupplierInvoice, Me.txtSupplierInvoice,
            Me.lblSupplierDr, Me.txtSupplierDr, Me.lblNotes, Me.txtNotes, Me.btnConfirm, Me.btnTools
        })

        Me.pnlLegend.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlLegend.Height = 28
        Me.pnlLegend.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.pnlLegend.Name = "pnlLegend"
        Me.pnlLegend.Padding = New System.Windows.Forms.Padding(10, 0, 10, 0)
        Me.pnlLegend.Controls.Add(Me.lblLegend)

        Me.lblLegend.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lblLegend.Name = "lblLegend"
        Me.lblLegend.Text = "Highlighted rows indicate a quantity discrepancy (Discrepancy Notes required). Expiry format: yyyy-MM-dd."
        Me.lblLegend.TextAlign = System.Drawing.ContentAlignment.MiddleLeft

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvIntake)

        Me.dgvIntake.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvIntake.Name = "dgvIntake"

        Me.pnlTotalsCard.AutoSize = True
        Me.pnlTotalsCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlTotalsCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlTotalsCard.Margin = New System.Windows.Forms.Padding(0, 6, 0, 0)
        Me.pnlTotalsCard.Name = "pnlTotalsCard"
        Me.pnlTotalsCard.Controls.Add(Me.tlpTotals)

        Me.tlpTotals.AutoSize = True
        Me.tlpTotals.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpTotals.ColumnCount = 7
        Me.tlpTotals.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTotals.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTotals.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTotals.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTotals.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTotals.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTotals.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTotals.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpTotals.Name = "tlpTotals"
        Me.tlpTotals.RowCount = 1
        Me.tlpTotals.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))

        Me.lblExVatCaption.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblExVatCaption.AutoSize = True
        Me.lblExVatCaption.Margin = New System.Windows.Forms.Padding(0, 2, 4, 2)
        Me.lblExVatCaption.Name = "lblExVatCaption"
        Me.lblExVatCaption.Text = "Ex-VAT Subtotal:"

        Me.lblExVatValue.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblExVatValue.AutoSize = True
        Me.lblExVatValue.Margin = New System.Windows.Forms.Padding(0, 2, 20, 2)
        Me.lblExVatValue.Name = "lblExVatValue"
        Me.lblExVatValue.Text = "₱0.00"

        Me.lblVatCaption.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblVatCaption.AutoSize = True
        Me.lblVatCaption.Margin = New System.Windows.Forms.Padding(0, 2, 4, 2)
        Me.lblVatCaption.Name = "lblVatCaption"
        Me.lblVatCaption.Text = "Total VAT:"

        Me.lblVatValue.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblVatValue.AutoSize = True
        Me.lblVatValue.Margin = New System.Windows.Forms.Padding(0, 2, 20, 2)
        Me.lblVatValue.Name = "lblVatValue"
        Me.lblVatValue.Text = "₱0.00"

        Me.lblGrossCaption.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblGrossCaption.AutoSize = True
        Me.lblGrossCaption.Margin = New System.Windows.Forms.Padding(0, 2, 4, 2)
        Me.lblGrossCaption.Name = "lblGrossCaption"
        Me.lblGrossCaption.Text = "Gross Total:"

        Me.lblGrossValue.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblGrossValue.AutoSize = True
        Me.lblGrossValue.Margin = New System.Windows.Forms.Padding(0, 2, 0, 2)
        Me.lblGrossValue.Name = "lblGrossValue"
        Me.lblGrossValue.Text = "₱0.00"

        Me.tlpTotals.Controls.Add(Me.lblExVatCaption, 1, 0)
        Me.tlpTotals.Controls.Add(Me.lblExVatValue, 2, 0)
        Me.tlpTotals.Controls.Add(Me.lblVatCaption, 3, 0)
        Me.tlpTotals.Controls.Add(Me.lblVatValue, 4, 0)
        Me.tlpTotals.Controls.Add(Me.lblGrossCaption, 5, 0)
        Me.tlpTotals.Controls.Add(Me.lblGrossValue, 6, 0)

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "GoodsReceivingControl"
        Me.Size = New System.Drawing.Size(990, 560)
        CType(Me.dgvIntake, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlHeaderCard.ResumeLayout(False)
        Me.pnlHeaderCard.PerformLayout()
        Me.flpHeader.ResumeLayout(False)
        Me.flpHeader.PerformLayout()
        Me.pnlLegend.ResumeLayout(False)
        Me.pnlGridCard.ResumeLayout(False)
        Me.pnlTotalsCard.ResumeLayout(False)
        Me.pnlTotalsCard.PerformLayout()
        Me.tlpTotals.ResumeLayout(False)
        Me.tlpTotals.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
