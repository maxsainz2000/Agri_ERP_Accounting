<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ReorderConfigEditDialog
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
    Friend WithEvents lblProductCaption As System.Windows.Forms.Label
    Friend WithEvents lblProductName As System.Windows.Forms.Label
    Friend WithEvents lblVendor As System.Windows.Forms.Label
    Friend WithEvents cboVendor As System.Windows.Forms.ComboBox
    Friend WithEvents lblMinThreshold As System.Windows.Forms.Label
    Friend WithEvents nudMinThreshold As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblSafetyStock As System.Windows.Forms.Label
    Friend WithEvents nudSafetyStock As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblOrderQty As System.Windows.Forms.Label
    Friend WithEvents nudOrderQty As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblLeadTime As System.Windows.Forms.Label
    Friend WithEvents nudLeadTime As System.Windows.Forms.NumericUpDown
    Friend WithEvents chkSeasonal As System.Windows.Forms.CheckBox
    Friend WithEvents lblMultiplier As System.Windows.Forms.Label
    Friend WithEvents nudMultiplier As System.Windows.Forms.NumericUpDown
    Friend WithEvents chkActive As System.Windows.Forms.CheckBox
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
        Me.lblProductCaption = New System.Windows.Forms.Label()
        Me.lblProductName = New System.Windows.Forms.Label()
        Me.lblVendor = New System.Windows.Forms.Label()
        Me.cboVendor = New System.Windows.Forms.ComboBox()
        Me.lblMinThreshold = New System.Windows.Forms.Label()
        Me.nudMinThreshold = New System.Windows.Forms.NumericUpDown()
        Me.lblSafetyStock = New System.Windows.Forms.Label()
        Me.nudSafetyStock = New System.Windows.Forms.NumericUpDown()
        Me.lblOrderQty = New System.Windows.Forms.Label()
        Me.nudOrderQty = New System.Windows.Forms.NumericUpDown()
        Me.lblLeadTime = New System.Windows.Forms.Label()
        Me.nudLeadTime = New System.Windows.Forms.NumericUpDown()
        Me.chkSeasonal = New System.Windows.Forms.CheckBox()
        Me.lblMultiplier = New System.Windows.Forms.Label()
        Me.nudMultiplier = New System.Windows.Forms.NumericUpDown()
        Me.chkActive = New System.Windows.Forms.CheckBox()
        Me.lblError = New System.Windows.Forms.Label()
        Me.pnlSpacer = New System.Windows.Forms.Panel()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnSave = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        CType(Me.nudMinThreshold, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudSafetyStock, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudOrderQty, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudLeadTime, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudMultiplier, System.ComponentModel.ISupportInitialize).BeginInit()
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
        Me.lblHeading.Text = "Edit Reorder Configuration"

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
        Me.tlpFields.Controls.Add(Me.lblProductCaption, 0, 0)
        Me.tlpFields.Controls.Add(Me.lblProductName, 1, 0)
        Me.tlpFields.Controls.Add(Me.lblVendor, 0, 1)
        Me.tlpFields.Controls.Add(Me.cboVendor, 1, 1)
        Me.tlpFields.Controls.Add(Me.lblMinThreshold, 0, 2)
        Me.tlpFields.Controls.Add(Me.nudMinThreshold, 1, 2)
        Me.tlpFields.Controls.Add(Me.lblSafetyStock, 0, 3)
        Me.tlpFields.Controls.Add(Me.nudSafetyStock, 1, 3)
        Me.tlpFields.Controls.Add(Me.lblOrderQty, 0, 4)
        Me.tlpFields.Controls.Add(Me.nudOrderQty, 1, 4)
        Me.tlpFields.Controls.Add(Me.lblLeadTime, 0, 5)
        Me.tlpFields.Controls.Add(Me.nudLeadTime, 1, 5)
        Me.tlpFields.Controls.Add(Me.chkSeasonal, 1, 6)
        Me.tlpFields.Controls.Add(Me.lblMultiplier, 0, 7)
        Me.tlpFields.Controls.Add(Me.nudMultiplier, 1, 7)
        Me.tlpFields.Controls.Add(Me.chkActive, 1, 8)

        Me.lblProductCaption.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblProductCaption.AutoSize = True
        Me.lblProductCaption.Margin = New System.Windows.Forms.Padding(0, 2, 12, 8)
        Me.lblProductCaption.Name = "lblProductCaption"
        Me.lblProductCaption.Text = "Product:"

        Me.lblProductName.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblProductName.AutoSize = True
        Me.lblProductName.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.lblProductName.Name = "lblProductName"
        Me.lblProductName.Text = "Product"

        Me.lblVendor.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblVendor.AutoSize = True
        Me.lblVendor.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblVendor.Name = "lblVendor"
        Me.lblVendor.Text = "Preferred Supplier"

        Me.cboVendor.Dock = System.Windows.Forms.DockStyle.Top
        Me.cboVendor.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboVendor.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.cboVendor.Name = "cboVendor"

        Me.lblMinThreshold.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblMinThreshold.AutoSize = True
        Me.lblMinThreshold.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblMinThreshold.Name = "lblMinThreshold"
        Me.lblMinThreshold.Text = "Minimum Threshold"

        Me.nudMinThreshold.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.nudMinThreshold.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.nudMinThreshold.Maximum = New Decimal(New Integer() {999999, 0, 0, 0})
        Me.nudMinThreshold.Name = "nudMinThreshold"
        Me.nudMinThreshold.Size = New System.Drawing.Size(120, 24)

        Me.lblSafetyStock.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblSafetyStock.AutoSize = True
        Me.lblSafetyStock.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblSafetyStock.Name = "lblSafetyStock"
        Me.lblSafetyStock.Text = "Safety Stock"

        Me.nudSafetyStock.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.nudSafetyStock.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.nudSafetyStock.Maximum = New Decimal(New Integer() {999999, 0, 0, 0})
        Me.nudSafetyStock.Name = "nudSafetyStock"
        Me.nudSafetyStock.Size = New System.Drawing.Size(120, 24)

        Me.lblOrderQty.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblOrderQty.AutoSize = True
        Me.lblOrderQty.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblOrderQty.Name = "lblOrderQty"
        Me.lblOrderQty.Text = "Default Order Qty"

        Me.nudOrderQty.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.nudOrderQty.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.nudOrderQty.Maximum = New Decimal(New Integer() {999999, 0, 0, 0})
        Me.nudOrderQty.Name = "nudOrderQty"
        Me.nudOrderQty.Size = New System.Drawing.Size(120, 24)

        Me.lblLeadTime.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblLeadTime.AutoSize = True
        Me.lblLeadTime.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblLeadTime.Name = "lblLeadTime"
        Me.lblLeadTime.Text = "Lead Time (days)"

        Me.nudLeadTime.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.nudLeadTime.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.nudLeadTime.Maximum = New Decimal(New Integer() {365, 0, 0, 0})
        Me.nudLeadTime.Name = "nudLeadTime"
        Me.nudLeadTime.Size = New System.Drawing.Size(120, 24)

        Me.chkSeasonal.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.chkSeasonal.AutoSize = True
        Me.chkSeasonal.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.chkSeasonal.Name = "chkSeasonal"
        Me.chkSeasonal.Padding = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.chkSeasonal.Text = "Seasonal Item"

        Me.lblMultiplier.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblMultiplier.AutoSize = True
        Me.lblMultiplier.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblMultiplier.Name = "lblMultiplier"
        Me.lblMultiplier.Text = "Seasonal Multiplier"

        Me.nudMultiplier.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.nudMultiplier.DecimalPlaces = 2
        Me.nudMultiplier.Increment = New Decimal(New Integer() {25, 0, 0, 131072})
        Me.nudMultiplier.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.nudMultiplier.Maximum = New Decimal(New Integer() {500, 0, 0, 131072})
        Me.nudMultiplier.Minimum = New Decimal(New Integer() {100, 0, 0, 131072})
        Me.nudMultiplier.Name = "nudMultiplier"
        Me.nudMultiplier.Size = New System.Drawing.Size(120, 24)
        Me.nudMultiplier.Value = New Decimal(New Integer() {100, 0, 0, 131072})

        Me.chkActive.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.chkActive.AutoSize = True
        Me.chkActive.Margin = New System.Windows.Forms.Padding(0, 2, 0, 0)
        Me.chkActive.Name = "chkActive"
        Me.chkActive.Padding = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.chkActive.Text = "Reorder Monitoring Active"

        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.lblError.MaximumSize = New System.Drawing.Size(450, 0)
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
        Me.ClientSize = New System.Drawing.Size(500, 440)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "ReorderConfigEditDialog"
        Me.Padding = New System.Windows.Forms.Padding(20)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Reorder Configuration"
        CType(Me.nudMinThreshold, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudSafetyStock, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudOrderQty, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudLeadTime, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudMultiplier, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpFields.ResumeLayout(False)
        Me.tlpFields.PerformLayout()
        Me.flpButtons.ResumeLayout(False)
        Me.flpButtons.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
