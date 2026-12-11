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
    Friend WithEvents txtNotes As System.Windows.Forms.TextBox
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents btnConfirm As System.Windows.Forms.Button
    Friend WithEvents btnTools As System.Windows.Forms.Button
    Friend WithEvents pnlLegend As System.Windows.Forms.Panel
    Friend WithEvents lblLegend As System.Windows.Forms.Label
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvIntake As System.Windows.Forms.DataGridView

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlHeaderCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.flpHeader = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblSelectPo = New System.Windows.Forms.Label()
        Me.cboSubmittedPo = New System.Windows.Forms.ComboBox()
        Me.txtNotes = New System.Windows.Forms.TextBox()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.btnConfirm = New System.Windows.Forms.Button()
        Me.btnTools = New System.Windows.Forms.Button()
        Me.pnlLegend = New System.Windows.Forms.Panel()
        Me.lblLegend = New System.Windows.Forms.Label()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvIntake = New System.Windows.Forms.DataGridView()
        CType(Me.dgvIntake, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.pnlHeaderCard.SuspendLayout()
        Me.flpHeader.SuspendLayout()
        Me.pnlLegend.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 3
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Controls.Add(Me.pnlHeaderCard, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlLegend, 0, 1)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 2)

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
        Me.lblSelectPo.Margin = New System.Windows.Forms.Padding(0, 6, 8, 6)
        Me.lblSelectPo.Name = "lblSelectPo"
        Me.lblSelectPo.Text = "Submitted PO:"

        Me.cboSubmittedPo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboSubmittedPo.Margin = New System.Windows.Forms.Padding(0, 3, 8, 3)
        Me.cboSubmittedPo.Name = "cboSubmittedPo"
        Me.cboSubmittedPo.Width = 175

        Me.txtNotes.Margin = New System.Windows.Forms.Padding(0, 3, 8, 3)
        Me.txtNotes.Name = "txtNotes"
        Me.txtNotes.PlaceholderText = "Receipt notes (optional)..."
        Me.txtNotes.Width = 220

        Me.btnRefresh.AutoSize = True
        Me.btnRefresh.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.Text = "Refresh"

        Me.btnConfirm.AutoSize = True
        Me.btnConfirm.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnConfirm.Name = "btnConfirm"
        Me.btnConfirm.Text = "Confirm Receipt"

        Me.btnTools.AutoSize = True
        Me.btnTools.Margin = New System.Windows.Forms.Padding(0)
        Me.btnTools.Name = "btnTools"
        Me.btnTools.Text = "Tools ▾"

        Me.flpHeader.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.lblSelectPo, Me.cboSubmittedPo, Me.txtNotes, Me.btnRefresh, Me.btnConfirm, Me.btnTools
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
        Me.ResumeLayout(False)
    End Sub
End Class
