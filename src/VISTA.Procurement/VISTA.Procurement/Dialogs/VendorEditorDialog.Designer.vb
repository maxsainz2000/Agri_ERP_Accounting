<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class VendorEditorDialog
    Inherits System.Windows.Forms.Form

    Public Sub New()
        InitializeComponent()
    End Sub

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
    Friend WithEvents tlpFields As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblName As System.Windows.Forms.Label
    Friend WithEvents txtName As System.Windows.Forms.TextBox
    Friend WithEvents lblContact As System.Windows.Forms.Label
    Friend WithEvents txtContact As System.Windows.Forms.TextBox
    Friend WithEvents lblPhone As System.Windows.Forms.Label
    Friend WithEvents txtPhone As System.Windows.Forms.TextBox
    Friend WithEvents lblEmail As System.Windows.Forms.Label
    Friend WithEvents txtEmail As System.Windows.Forms.TextBox
    Friend WithEvents lblAddress As System.Windows.Forms.Label
    Friend WithEvents txtAddress As System.Windows.Forms.TextBox
    Friend WithEvents lblLeadTime As System.Windows.Forms.Label
    Friend WithEvents nudLeadTime As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblTaxId As System.Windows.Forms.Label
    Friend WithEvents txtTaxId As System.Windows.Forms.TextBox
    Friend WithEvents lblPaymentTerms As System.Windows.Forms.Label
    Friend WithEvents nudPaymentTerms As System.Windows.Forms.NumericUpDown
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
        Me.lblHeading = New System.Windows.Forms.Label()
        Me.tlpFields = New System.Windows.Forms.TableLayoutPanel()
        Me.lblName = New System.Windows.Forms.Label()
        Me.txtName = New System.Windows.Forms.TextBox()
        Me.lblContact = New System.Windows.Forms.Label()
        Me.txtContact = New System.Windows.Forms.TextBox()
        Me.lblPhone = New System.Windows.Forms.Label()
        Me.txtPhone = New System.Windows.Forms.TextBox()
        Me.lblEmail = New System.Windows.Forms.Label()
        Me.txtEmail = New System.Windows.Forms.TextBox()
        Me.lblAddress = New System.Windows.Forms.Label()
        Me.txtAddress = New System.Windows.Forms.TextBox()
        Me.lblLeadTime = New System.Windows.Forms.Label()
        Me.nudLeadTime = New System.Windows.Forms.NumericUpDown()
        Me.lblTaxId = New System.Windows.Forms.Label()
        Me.txtTaxId = New System.Windows.Forms.TextBox()
        Me.lblPaymentTerms = New System.Windows.Forms.Label()
        Me.nudPaymentTerms = New System.Windows.Forms.NumericUpDown()
        Me.lblNotes = New System.Windows.Forms.Label()
        Me.txtNotes = New System.Windows.Forms.TextBox()
        Me.lblError = New System.Windows.Forms.Label()
        Me.pnlSpacer = New System.Windows.Forms.Panel()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnSave = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        CType(Me.nudLeadTime, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudPaymentTerms, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.tlpFields.SuspendLayout()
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
        Me.tlpRoot.Controls.Add(Me.lblHeading, 0, 0)
        Me.tlpRoot.Controls.Add(Me.tlpFields, 0, 1)
        Me.tlpRoot.Controls.Add(Me.lblError, 0, 2)
        Me.tlpRoot.Controls.Add(Me.pnlSpacer, 0, 3)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 4)

        Me.lblHeading.AutoSize = True
        Me.lblHeading.Margin = New System.Windows.Forms.Padding(0, 0, 0, 12)
        Me.lblHeading.Name = "lblHeading"
        Me.lblHeading.Text = "Supplier Profile"

        Me.tlpFields.AutoSize = True
        Me.tlpFields.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpFields.ColumnCount = 2
        Me.tlpFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpFields.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpFields.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpFields.Name = "tlpFields"
        Me.tlpFields.RowCount = 9
        For i As Integer = 0 To 8
            Me.tlpFields.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Next
        Me.tlpFields.Controls.Add(Me.lblName, 0, 0)
        Me.tlpFields.Controls.Add(Me.txtName, 1, 0)
        Me.tlpFields.Controls.Add(Me.lblContact, 0, 1)
        Me.tlpFields.Controls.Add(Me.txtContact, 1, 1)
        Me.tlpFields.Controls.Add(Me.lblPhone, 0, 2)
        Me.tlpFields.Controls.Add(Me.txtPhone, 1, 2)
        Me.tlpFields.Controls.Add(Me.lblEmail, 0, 3)
        Me.tlpFields.Controls.Add(Me.txtEmail, 1, 3)
        Me.tlpFields.Controls.Add(Me.lblAddress, 0, 4)
        Me.tlpFields.Controls.Add(Me.txtAddress, 1, 4)
        Me.tlpFields.Controls.Add(Me.lblTaxId, 0, 5)
        Me.tlpFields.Controls.Add(Me.txtTaxId, 1, 5)
        Me.tlpFields.Controls.Add(Me.lblLeadTime, 0, 6)
        Me.tlpFields.Controls.Add(Me.nudLeadTime, 1, 6)
        Me.tlpFields.Controls.Add(Me.lblPaymentTerms, 0, 7)
        Me.tlpFields.Controls.Add(Me.nudPaymentTerms, 1, 7)
        Me.tlpFields.Controls.Add(Me.lblNotes, 0, 8)
        Me.tlpFields.Controls.Add(Me.txtNotes, 1, 8)

        Me.lblName.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblName.AutoSize = True
        Me.lblName.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblName.Name = "lblName"
        Me.lblName.Text = "Supplier Name *"

        Me.txtName.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtName.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.txtName.MaxLength = 255
        Me.txtName.Name = "txtName"

        Me.lblContact.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblContact.AutoSize = True
        Me.lblContact.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblContact.Name = "lblContact"
        Me.lblContact.Text = "Contact Person *"

        Me.txtContact.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtContact.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.txtContact.MaxLength = 255
        Me.txtContact.Name = "txtContact"

        Me.lblPhone.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblPhone.AutoSize = True
        Me.lblPhone.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblPhone.Name = "lblPhone"
        Me.lblPhone.Text = "Phone *"

        Me.txtPhone.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtPhone.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.txtPhone.MaxLength = 64
        Me.txtPhone.Name = "txtPhone"

        Me.lblEmail.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblEmail.AutoSize = True
        Me.lblEmail.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblEmail.Name = "lblEmail"
        Me.lblEmail.Text = "Email"

        Me.txtEmail.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtEmail.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.txtEmail.MaxLength = 255
        Me.txtEmail.Name = "txtEmail"

        Me.lblAddress.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblAddress.AutoSize = True
        Me.lblAddress.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblAddress.Name = "lblAddress"
        Me.lblAddress.Text = "Address *"

        Me.txtAddress.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtAddress.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.txtAddress.MaxLength = 512
        Me.txtAddress.Name = "txtAddress"

        Me.lblLeadTime.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblLeadTime.AutoSize = True
        Me.lblLeadTime.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblLeadTime.Name = "lblLeadTime"
        Me.lblLeadTime.Text = "Lead Time (days)"

        Me.nudLeadTime.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.nudLeadTime.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.nudLeadTime.Maximum = New Decimal(New Integer() {365, 0, 0, 0})
        Me.nudLeadTime.Minimum = New Decimal(New Integer() {0, 0, 0, 0})
        Me.nudLeadTime.Name = "nudLeadTime"
        Me.nudLeadTime.Size = New System.Drawing.Size(120, 24)

        Me.lblTaxId.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblTaxId.AutoSize = True
        Me.lblTaxId.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblTaxId.Name = "lblTaxId"
        Me.lblTaxId.Text = "TIN (Optional)"

        Me.txtTaxId.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtTaxId.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.txtTaxId.MaxLength = 32
        Me.txtTaxId.Name = "txtTaxId"
        Me.txtTaxId.PlaceholderText = "000-000-000-000"

        Me.lblPaymentTerms.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblPaymentTerms.AutoSize = True
        Me.lblPaymentTerms.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblPaymentTerms.Name = "lblPaymentTerms"
        Me.lblPaymentTerms.Text = "Payment Terms (days)"

        Me.nudPaymentTerms.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.nudPaymentTerms.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.nudPaymentTerms.Maximum = New Decimal(New Integer() {365, 0, 0, 0})
        Me.nudPaymentTerms.Minimum = New Decimal(New Integer() {0, 0, 0, 0})
        Me.nudPaymentTerms.Name = "nudPaymentTerms"
        Me.nudPaymentTerms.Size = New System.Drawing.Size(120, 24)
        Me.nudPaymentTerms.Value = New Decimal(New Integer() {30, 0, 0, 0})

        Me.lblNotes.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
        Me.lblNotes.AutoSize = True
        Me.lblNotes.Margin = New System.Windows.Forms.Padding(0, 4, 12, 0)
        Me.lblNotes.Name = "lblNotes"
        Me.lblNotes.Text = "Notes"

        Me.txtNotes.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtNotes.Margin = New System.Windows.Forms.Padding(0)
        Me.txtNotes.Multiline = True
        Me.txtNotes.Name = "txtNotes"
        Me.txtNotes.Size = New System.Drawing.Size(300, 56)

        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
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

        Me.btnSave.AutoSize = True
        Me.btnSave.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnSave.Name = "btnSave"
        Me.btnSave.Text = "Save"

        Me.btnCancel.AutoSize = True
        Me.btnCancel.Margin = New System.Windows.Forms.Padding(0)
        Me.btnCancel.Name = "btnCancel"
        Me.btnCancel.Text = "Cancel"

        Me.AcceptButton = Me.btnSave
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(520, 440)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "VendorEditorDialog"
        Me.Padding = New System.Windows.Forms.Padding(20)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        CType(Me.nudLeadTime, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudPaymentTerms, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpFields.ResumeLayout(False)
        Me.tlpFields.PerformLayout()
        Me.flpButtons.ResumeLayout(False)
        Me.flpButtons.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
