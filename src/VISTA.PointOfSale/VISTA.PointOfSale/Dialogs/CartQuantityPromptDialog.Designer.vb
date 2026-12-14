<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class CartQuantityPromptDialog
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
    Friend WithEvents lblProduct As System.Windows.Forms.Label
    Friend WithEvents tlpForm As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblQuantity As System.Windows.Forms.Label
    Friend WithEvents nudQuantity As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblAvailable As System.Windows.Forms.Label
    Friend WithEvents pnlSpacer As System.Windows.Forms.Panel
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnApply As System.Windows.Forms.Button
    Friend WithEvents btnCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.lblProduct = New System.Windows.Forms.Label()
        Me.tlpForm = New System.Windows.Forms.TableLayoutPanel()
        Me.lblQuantity = New System.Windows.Forms.Label()
        Me.nudQuantity = New System.Windows.Forms.NumericUpDown()
        Me.lblAvailable = New System.Windows.Forms.Label()
        Me.pnlSpacer = New System.Windows.Forms.Panel()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnApply = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        Me.tlpRoot.SuspendLayout()
        Me.tlpForm.SuspendLayout()
        CType(Me.nudQuantity, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.flpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 6
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.lblProduct, 0, 1)
        Me.tlpRoot.Controls.Add(Me.tlpForm, 0, 2)
        Me.tlpRoot.Controls.Add(Me.lblAvailable, 0, 3)
        Me.tlpRoot.Controls.Add(Me.pnlSpacer, 0, 4)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 5)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Update Line Quantity"

        Me.lblProduct.AutoSize = True
        Me.lblProduct.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.lblProduct.Name = "lblProduct"
        Me.lblProduct.Text = "Product"

        Me.tlpForm.AutoSize = True
        Me.tlpForm.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpForm.ColumnCount = 2
        Me.tlpForm.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 130.0!))
        Me.tlpForm.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpForm.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpForm.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpForm.Name = "tlpForm"
        Me.tlpForm.RowCount = 1
        Me.tlpForm.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpForm.Controls.Add(Me.lblQuantity, 0, 0)
        Me.tlpForm.Controls.Add(Me.nudQuantity, 1, 0)

        Me.lblQuantity.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblQuantity.AutoSize = True
        Me.lblQuantity.Margin = New System.Windows.Forms.Padding(0, 3, 8, 3)
        Me.lblQuantity.Name = "lblQuantity"
        Me.lblQuantity.Text = "Quantity:"

        Me.nudQuantity.DecimalPlaces = 0
        Me.nudQuantity.Dock = System.Windows.Forms.DockStyle.Top
        Me.nudQuantity.Margin = New System.Windows.Forms.Padding(0)
        Me.nudQuantity.Minimum = New Decimal(New Integer() {1, 0, 0, 0})
        Me.nudQuantity.Maximum = New Decimal(New Integer() {99999, 0, 0, 0})
        Me.nudQuantity.Name = "nudQuantity"
        Me.nudQuantity.TextAlign = System.Windows.Forms.HorizontalAlignment.Right

        Me.lblAvailable.AutoSize = True
        Me.lblAvailable.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.lblAvailable.Name = "lblAvailable"
        Me.lblAvailable.Text = "Available stock: 1"

        Me.pnlSpacer.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlSpacer.Name = "pnlSpacer"

        Me.flpButtons.AutoSize = True
        Me.flpButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpButtons.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpButtons.Margin = New System.Windows.Forms.Padding(0)
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.WrapContents = False
        Me.flpButtons.Controls.Add(Me.btnApply)
        Me.flpButtons.Controls.Add(Me.btnCancel)

        Me.btnApply.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnApply.Name = "btnApply"
        Me.btnApply.Size = New System.Drawing.Size(96, 32)
        Me.btnApply.Text = "Update"

        Me.btnCancel.Margin = New System.Windows.Forms.Padding(0)
        Me.btnCancel.Name = "btnCancel"
        Me.btnCancel.Size = New System.Drawing.Size(96, 32)
        Me.btnCancel.Text = "Cancel"

        Me.AcceptButton = Me.btnApply
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.AutoScroll = True
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(420, 230)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "CartQuantityPromptDialog"
        Me.Padding = New System.Windows.Forms.Padding(20)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Set Line Quantity"
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpForm.ResumeLayout(False)
        Me.tlpForm.PerformLayout()
        CType(Me.nudQuantity, System.ComponentModel.ISupportInitialize).EndInit()
        Me.flpButtons.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
