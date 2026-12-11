<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ProductEditorDialog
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
    Friend WithEvents lblSku As System.Windows.Forms.Label
    Friend WithEvents txtSku As System.Windows.Forms.TextBox
    Friend WithEvents lblName As System.Windows.Forms.Label
    Friend WithEvents txtName As System.Windows.Forms.TextBox
    Friend WithEvents lblCategory As System.Windows.Forms.Label
    Friend WithEvents cboCategory As System.Windows.Forms.ComboBox
    Friend WithEvents lblUnit As System.Windows.Forms.Label
    Friend WithEvents txtUnit As System.Windows.Forms.TextBox
    Friend WithEvents lblVat As System.Windows.Forms.Label
    Friend WithEvents cboVat As System.Windows.Forms.ComboBox
    Friend WithEvents lblRetailPrice As System.Windows.Forms.Label
    Friend WithEvents nudRetailPrice As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblMinThreshold As System.Windows.Forms.Label
    Friend WithEvents nudMinThreshold As System.Windows.Forms.NumericUpDown
    Friend WithEvents flpFlags As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents chkHasExpiry As System.Windows.Forms.CheckBox
    Friend WithEvents chkIsActive As System.Windows.Forms.CheckBox
    Friend WithEvents lblDescription As System.Windows.Forms.Label
    Friend WithEvents txtDescription As System.Windows.Forms.TextBox
    Friend WithEvents lblPriceReason As System.Windows.Forms.Label
    Friend WithEvents txtPriceReason As System.Windows.Forms.TextBox
    Friend WithEvents lblMarginInfo As System.Windows.Forms.Label
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents pnlSpacer As System.Windows.Forms.Panel
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnSave As System.Windows.Forms.Button
    Friend WithEvents btnCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblHeading = New System.Windows.Forms.Label()
        Me.lblSku = New System.Windows.Forms.Label()
        Me.txtSku = New System.Windows.Forms.TextBox()
        Me.lblName = New System.Windows.Forms.Label()
        Me.txtName = New System.Windows.Forms.TextBox()
        Me.lblCategory = New System.Windows.Forms.Label()
        Me.cboCategory = New System.Windows.Forms.ComboBox()
        Me.lblUnit = New System.Windows.Forms.Label()
        Me.txtUnit = New System.Windows.Forms.TextBox()
        Me.lblVat = New System.Windows.Forms.Label()
        Me.cboVat = New System.Windows.Forms.ComboBox()
        Me.lblRetailPrice = New System.Windows.Forms.Label()
        Me.nudRetailPrice = New System.Windows.Forms.NumericUpDown()
        Me.lblMinThreshold = New System.Windows.Forms.Label()
        Me.nudMinThreshold = New System.Windows.Forms.NumericUpDown()
        Me.flpFlags = New System.Windows.Forms.FlowLayoutPanel()
        Me.chkHasExpiry = New System.Windows.Forms.CheckBox()
        Me.chkIsActive = New System.Windows.Forms.CheckBox()
        Me.lblDescription = New System.Windows.Forms.Label()
        Me.txtDescription = New System.Windows.Forms.TextBox()
        Me.lblPriceReason = New System.Windows.Forms.Label()
        Me.txtPriceReason = New System.Windows.Forms.TextBox()
        Me.lblMarginInfo = New System.Windows.Forms.Label()
        Me.lblError = New System.Windows.Forms.Label()
        Me.pnlSpacer = New System.Windows.Forms.Panel()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnSave = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        CType(Me.nudRetailPrice, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudMinThreshold, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.flpFlags.SuspendLayout()
        Me.flpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.ColumnCount = 2
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 165.0!))
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowCount = 15
        For r As Integer = 0 To 12
            Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Next
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))

        Me.tlpRoot.Controls.Add(Me.lblHeading, 0, 0)
        Me.tlpRoot.SetColumnSpan(Me.lblHeading, 2)
        Me.tlpRoot.Controls.Add(Me.lblSku, 0, 1)
        Me.tlpRoot.Controls.Add(Me.txtSku, 1, 1)
        Me.tlpRoot.Controls.Add(Me.lblName, 0, 2)
        Me.tlpRoot.Controls.Add(Me.txtName, 1, 2)
        Me.tlpRoot.Controls.Add(Me.lblCategory, 0, 3)
        Me.tlpRoot.Controls.Add(Me.cboCategory, 1, 3)
        Me.tlpRoot.Controls.Add(Me.lblUnit, 0, 4)
        Me.tlpRoot.Controls.Add(Me.txtUnit, 1, 4)
        Me.tlpRoot.Controls.Add(Me.lblVat, 0, 5)
        Me.tlpRoot.Controls.Add(Me.cboVat, 1, 5)
        Me.tlpRoot.Controls.Add(Me.lblRetailPrice, 0, 6)
        Me.tlpRoot.Controls.Add(Me.nudRetailPrice, 1, 6)
        Me.tlpRoot.Controls.Add(Me.lblMinThreshold, 0, 7)
        Me.tlpRoot.Controls.Add(Me.nudMinThreshold, 1, 7)
        Me.tlpRoot.Controls.Add(Me.flpFlags, 1, 8)
        Me.tlpRoot.Controls.Add(Me.lblDescription, 0, 9)
        Me.tlpRoot.Controls.Add(Me.txtDescription, 1, 9)
        Me.tlpRoot.Controls.Add(Me.lblPriceReason, 0, 10)
        Me.tlpRoot.Controls.Add(Me.txtPriceReason, 1, 10)
        Me.tlpRoot.Controls.Add(Me.lblMarginInfo, 0, 11)
        Me.tlpRoot.SetColumnSpan(Me.lblMarginInfo, 2)
        Me.tlpRoot.Controls.Add(Me.lblError, 0, 12)
        Me.tlpRoot.SetColumnSpan(Me.lblError, 2)
        Me.tlpRoot.Controls.Add(Me.pnlSpacer, 0, 13)
        Me.tlpRoot.SetColumnSpan(Me.pnlSpacer, 2)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 14)
        Me.tlpRoot.SetColumnSpan(Me.flpButtons, 2)

        Me.lblHeading.Name = "lblHeading"
        Me.lblHeading.AutoSize = True
        Me.lblHeading.Margin = New System.Windows.Forms.Padding(0, 0, 0, 12)
        Me.lblHeading.Text = "Product Profile"

        Me.lblSku.Name = "lblSku"
        Me.lblSku.AutoSize = True
        Me.lblSku.Margin = New System.Windows.Forms.Padding(0, 6, 8, 8)
        Me.lblSku.Text = "SKU *"

        Me.txtSku.Name = "txtSku"
        Me.txtSku.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtSku.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.txtSku.MaxLength = 128

        Me.lblName.Name = "lblName"
        Me.lblName.AutoSize = True
        Me.lblName.Margin = New System.Windows.Forms.Padding(0, 6, 8, 8)
        Me.lblName.Text = "Product Name *"

        Me.txtName.Name = "txtName"
        Me.txtName.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtName.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.txtName.MaxLength = 255

        Me.lblCategory.Name = "lblCategory"
        Me.lblCategory.AutoSize = True
        Me.lblCategory.Margin = New System.Windows.Forms.Padding(0, 6, 8, 8)
        Me.lblCategory.Text = "Category *"

        Me.cboCategory.Name = "cboCategory"
        Me.cboCategory.Dock = System.Windows.Forms.DockStyle.Top
        Me.cboCategory.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.cboCategory.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList

        Me.lblUnit.Name = "lblUnit"
        Me.lblUnit.AutoSize = True
        Me.lblUnit.Margin = New System.Windows.Forms.Padding(0, 6, 8, 8)
        Me.lblUnit.Text = "Unit (e.g. bag) *"

        Me.txtUnit.Name = "txtUnit"
        Me.txtUnit.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.txtUnit.Size = New System.Drawing.Size(160, 24)
        Me.txtUnit.MaxLength = 64

        Me.lblVat.Name = "lblVat"
        Me.lblVat.AutoSize = True
        Me.lblVat.Margin = New System.Windows.Forms.Padding(0, 6, 8, 8)
        Me.lblVat.Text = "VAT Treatment *"

        Me.cboVat.Name = "cboVat"
        Me.cboVat.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.cboVat.Size = New System.Drawing.Size(200, 24)
        Me.cboVat.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList

        Me.lblRetailPrice.Name = "lblRetailPrice"
        Me.lblRetailPrice.AutoSize = True
        Me.lblRetailPrice.Margin = New System.Windows.Forms.Padding(0, 6, 8, 8)
        Me.lblRetailPrice.Text = "Retail Price (₱) *"

        Me.nudRetailPrice.Name = "nudRetailPrice"
        Me.nudRetailPrice.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.nudRetailPrice.Size = New System.Drawing.Size(160, 24)
        Me.nudRetailPrice.DecimalPlaces = 2
        Me.nudRetailPrice.Minimum = New Decimal(New Integer() {1, 0, 0, 131072})
        Me.nudRetailPrice.Maximum = New Decimal(New Integer() {9999999, 0, 0, 0})

        Me.lblMinThreshold.Name = "lblMinThreshold"
        Me.lblMinThreshold.AutoSize = True
        Me.lblMinThreshold.Margin = New System.Windows.Forms.Padding(0, 6, 8, 8)
        Me.lblMinThreshold.Text = "Min Stock Threshold *"

        Me.nudMinThreshold.Name = "nudMinThreshold"
        Me.nudMinThreshold.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.nudMinThreshold.Size = New System.Drawing.Size(160, 24)
        Me.nudMinThreshold.Minimum = New Decimal(0)
        Me.nudMinThreshold.Maximum = New Decimal(999999)

        Me.flpFlags.AutoSize = True
        Me.flpFlags.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpFlags.Dock = System.Windows.Forms.DockStyle.Top
        Me.flpFlags.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpFlags.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.flpFlags.Name = "flpFlags"
        Me.flpFlags.WrapContents = False
        Me.flpFlags.Controls.Add(Me.chkHasExpiry)
        Me.flpFlags.Controls.Add(Me.chkIsActive)

        Me.chkHasExpiry.Name = "chkHasExpiry"
        Me.chkHasExpiry.AutoSize = True
        Me.chkHasExpiry.Margin = New System.Windows.Forms.Padding(0, 0, 18, 0)
        Me.chkHasExpiry.Padding = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.chkHasExpiry.Text = "Tracks Expiration Date"

        Me.chkIsActive.Name = "chkIsActive"
        Me.chkIsActive.AutoSize = True
        Me.chkIsActive.Margin = New System.Windows.Forms.Padding(0)
        Me.chkIsActive.Padding = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.chkIsActive.Text = "Active SKU"
        Me.chkIsActive.Checked = True

        Me.lblDescription.Name = "lblDescription"
        Me.lblDescription.AutoSize = True
        Me.lblDescription.Margin = New System.Windows.Forms.Padding(0, 6, 8, 8)
        Me.lblDescription.Text = "Description"

        Me.txtDescription.Name = "txtDescription"
        Me.txtDescription.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtDescription.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.txtDescription.Multiline = True
        Me.txtDescription.Size = New System.Drawing.Size(360, 50)

        Me.lblPriceReason.Name = "lblPriceReason"
        Me.lblPriceReason.AutoSize = True
        Me.lblPriceReason.Margin = New System.Windows.Forms.Padding(0, 6, 8, 8)
        Me.lblPriceReason.Text = "Price Change Reason"

        Me.txtPriceReason.Name = "txtPriceReason"
        Me.txtPriceReason.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtPriceReason.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)

        Me.lblMarginInfo.Name = "lblMarginInfo"
        Me.lblMarginInfo.AutoSize = True
        Me.lblMarginInfo.Margin = New System.Windows.Forms.Padding(0, 4, 0, 6)
        Me.lblMarginInfo.MaximumSize = New System.Drawing.Size(530, 0)
        Me.lblMarginInfo.Text = String.Empty

        Me.lblError.Name = "lblError"
        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.lblError.MaximumSize = New System.Drawing.Size(530, 0)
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
        Me.AutoScroll = True
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(580, 590)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "ProductEditorDialog"
        Me.Padding = New System.Windows.Forms.Padding(20)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Product Editor"
        CType(Me.nudRetailPrice, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudMinThreshold, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.flpFlags.ResumeLayout(False)
        Me.flpFlags.PerformLayout()
        Me.flpButtons.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
