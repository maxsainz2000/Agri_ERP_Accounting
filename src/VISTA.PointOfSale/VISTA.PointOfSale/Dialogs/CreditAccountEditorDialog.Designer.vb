<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class CreditAccountEditorDialog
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
    Friend WithEvents tlpForm As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblName As System.Windows.Forms.Label
    Friend WithEvents txtName As System.Windows.Forms.TextBox
    Friend WithEvents lblPhone As System.Windows.Forms.Label
    Friend WithEvents txtPhone As System.Windows.Forms.TextBox
    Friend WithEvents lblAddress As System.Windows.Forms.Label
    Friend WithEvents txtAddress As System.Windows.Forms.TextBox
    Friend WithEvents lblNotes As System.Windows.Forms.Label
    Friend WithEvents txtNotes As System.Windows.Forms.TextBox
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents pnlSpacer As System.Windows.Forms.Panel
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnSave As System.Windows.Forms.Button
    Friend WithEvents btnCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.tlpForm = New System.Windows.Forms.TableLayoutPanel()
        Me.lblName = New System.Windows.Forms.Label()
        Me.txtName = New System.Windows.Forms.TextBox()
        Me.lblPhone = New System.Windows.Forms.Label()
        Me.txtPhone = New System.Windows.Forms.TextBox()
        Me.lblAddress = New System.Windows.Forms.Label()
        Me.txtAddress = New System.Windows.Forms.TextBox()
        Me.lblNotes = New System.Windows.Forms.Label()
        Me.txtNotes = New System.Windows.Forms.TextBox()
        Me.lblError = New System.Windows.Forms.Label()
        Me.pnlSpacer = New System.Windows.Forms.Panel()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnSave = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        Me.tlpRoot.SuspendLayout()
        Me.tlpForm.SuspendLayout()
        Me.flpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 5
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.tlpForm, 0, 1)
        Me.tlpRoot.Controls.Add(Me.lblError, 0, 2)
        Me.tlpRoot.Controls.Add(Me.pnlSpacer, 0, 3)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 4)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 12)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "New Credit Account"

        Me.tlpForm.AutoSize = True
        Me.tlpForm.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpForm.ColumnCount = 2
        Me.tlpForm.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 140.0!))
        Me.tlpForm.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpForm.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpForm.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpForm.Name = "tlpForm"
        Me.tlpForm.RowCount = 4
        Me.tlpForm.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpForm.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpForm.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpForm.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpForm.Controls.Add(Me.lblName, 0, 0)
        Me.tlpForm.Controls.Add(Me.txtName, 1, 0)
        Me.tlpForm.Controls.Add(Me.lblPhone, 0, 1)
        Me.tlpForm.Controls.Add(Me.txtPhone, 1, 1)
        Me.tlpForm.Controls.Add(Me.lblAddress, 0, 2)
        Me.tlpForm.Controls.Add(Me.txtAddress, 1, 2)
        Me.tlpForm.Controls.Add(Me.lblNotes, 0, 3)
        Me.tlpForm.Controls.Add(Me.txtNotes, 1, 3)

        Me.lblName.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblName.AutoSize = True
        Me.lblName.Margin = New System.Windows.Forms.Padding(0, 4, 8, 10)
        Me.lblName.Name = "lblName"
        Me.lblName.Text = "Customer Name *:"

        Me.txtName.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtName.Margin = New System.Windows.Forms.Padding(0, 2, 0, 10)
        Me.txtName.MaxLength = 255
        Me.txtName.Name = "txtName"

        Me.lblPhone.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblPhone.AutoSize = True
        Me.lblPhone.Margin = New System.Windows.Forms.Padding(0, 4, 8, 10)
        Me.lblPhone.Name = "lblPhone"
        Me.lblPhone.Text = "Phone:"

        Me.txtPhone.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtPhone.Margin = New System.Windows.Forms.Padding(0, 2, 0, 10)
        Me.txtPhone.MaxLength = 64
        Me.txtPhone.Name = "txtPhone"

        Me.lblAddress.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
        Me.lblAddress.AutoSize = True
        Me.lblAddress.Margin = New System.Windows.Forms.Padding(0, 6, 8, 10)
        Me.lblAddress.Name = "lblAddress"
        Me.lblAddress.Text = "Address:"

        Me.txtAddress.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtAddress.Margin = New System.Windows.Forms.Padding(0, 2, 0, 10)
        Me.txtAddress.MaxLength = 512
        Me.txtAddress.Multiline = True
        Me.txtAddress.Name = "txtAddress"
        Me.txtAddress.Size = New System.Drawing.Size(340, 54)

        Me.lblNotes.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
        Me.lblNotes.AutoSize = True
        Me.lblNotes.Margin = New System.Windows.Forms.Padding(0, 6, 8, 4)
        Me.lblNotes.Name = "lblNotes"
        Me.lblNotes.Text = "Notes:"

        Me.txtNotes.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtNotes.Margin = New System.Windows.Forms.Padding(0, 2, 0, 4)
        Me.txtNotes.Multiline = True
        Me.txtNotes.Name = "txtNotes"
        Me.txtNotes.Size = New System.Drawing.Size(340, 64)

        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 2, 0, 6)
        Me.lblError.MaximumSize = New System.Drawing.Size(470, 0)
        Me.lblError.Name = "lblError"
        Me.lblError.Visible = False

        Me.pnlSpacer.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlSpacer.Name = "pnlSpacer"

        Me.flpButtons.AutoSize = True
        Me.flpButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpButtons.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpButtons.Margin = New System.Windows.Forms.Padding(0)
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.WrapContents = False
        Me.flpButtons.Controls.Add(Me.btnSave)
        Me.flpButtons.Controls.Add(Me.btnCancel)

        Me.btnSave.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnSave.Name = "btnSave"
        Me.btnSave.Size = New System.Drawing.Size(96, 32)
        Me.btnSave.Text = "Save"

        Me.btnCancel.Margin = New System.Windows.Forms.Padding(0)
        Me.btnCancel.Name = "btnCancel"
        Me.btnCancel.Size = New System.Drawing.Size(96, 32)
        Me.btnCancel.Text = "Cancel"

        Me.AcceptButton = Me.btnSave
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.AutoScroll = True
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(520, 420)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "CreditAccountEditorDialog"
        Me.Padding = New System.Windows.Forms.Padding(20)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "New Credit Account"
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpForm.ResumeLayout(False)
        Me.tlpForm.PerformLayout()
        Me.flpButtons.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
