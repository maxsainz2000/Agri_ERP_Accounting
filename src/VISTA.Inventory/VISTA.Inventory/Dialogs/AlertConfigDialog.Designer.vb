<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class AlertConfigDialog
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
    Friend WithEvents lblProduct As System.Windows.Forms.Label
    Friend WithEvents lblMinThresholdCap As System.Windows.Forms.Label
    Friend WithEvents lblMinThresholdVal As System.Windows.Forms.Label
    Friend WithEvents lblExpiryDays As System.Windows.Forms.Label
    Friend WithEvents nudExpiryDays As System.Windows.Forms.NumericUpDown
    Friend WithEvents chkAlertEnabled As System.Windows.Forms.CheckBox
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents pnlSpacer As System.Windows.Forms.Panel
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnSave As System.Windows.Forms.Button
    Friend WithEvents btnCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblHeading = New System.Windows.Forms.Label()
        Me.lblProduct = New System.Windows.Forms.Label()
        Me.lblMinThresholdCap = New System.Windows.Forms.Label()
        Me.lblMinThresholdVal = New System.Windows.Forms.Label()
        Me.lblExpiryDays = New System.Windows.Forms.Label()
        Me.nudExpiryDays = New System.Windows.Forms.NumericUpDown()
        Me.chkAlertEnabled = New System.Windows.Forms.CheckBox()
        Me.lblError = New System.Windows.Forms.Label()
        Me.pnlSpacer = New System.Windows.Forms.Panel()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnSave = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        CType(Me.nudExpiryDays, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.flpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.ColumnCount = 2
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 210.0!))
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowCount = 8
        For r As Integer = 0 To 5
            Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Next
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))

        Me.tlpRoot.Controls.Add(Me.lblHeading, 0, 0)
        Me.tlpRoot.SetColumnSpan(Me.lblHeading, 2)
        Me.tlpRoot.Controls.Add(Me.lblProduct, 0, 1)
        Me.tlpRoot.SetColumnSpan(Me.lblProduct, 2)
        Me.tlpRoot.Controls.Add(Me.lblMinThresholdCap, 0, 2)
        Me.tlpRoot.Controls.Add(Me.lblMinThresholdVal, 1, 2)
        Me.tlpRoot.Controls.Add(Me.lblExpiryDays, 0, 3)
        Me.tlpRoot.Controls.Add(Me.nudExpiryDays, 1, 3)
        Me.tlpRoot.Controls.Add(Me.chkAlertEnabled, 1, 4)
        Me.tlpRoot.Controls.Add(Me.lblError, 0, 5)
        Me.tlpRoot.SetColumnSpan(Me.lblError, 2)
        Me.tlpRoot.Controls.Add(Me.pnlSpacer, 0, 6)
        Me.tlpRoot.SetColumnSpan(Me.pnlSpacer, 2)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 7)
        Me.tlpRoot.SetColumnSpan(Me.flpButtons, 2)

        Me.lblHeading.Name = "lblHeading"
        Me.lblHeading.AutoSize = True
        Me.lblHeading.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblHeading.Text = "Stock Alert Preferences"

        Me.lblProduct.Name = "lblProduct"
        Me.lblProduct.AutoSize = True
        Me.lblProduct.Margin = New System.Windows.Forms.Padding(0, 0, 0, 14)
        Me.lblProduct.Text = "Product"

        Me.lblMinThresholdCap.Name = "lblMinThresholdCap"
        Me.lblMinThresholdCap.AutoSize = True
        Me.lblMinThresholdCap.Margin = New System.Windows.Forms.Padding(0, 4, 8, 10)
        Me.lblMinThresholdCap.Text = "Min Stock Threshold (Read-Only)"

        Me.lblMinThresholdVal.Name = "lblMinThresholdVal"
        Me.lblMinThresholdVal.AutoSize = True
        Me.lblMinThresholdVal.Margin = New System.Windows.Forms.Padding(0, 4, 0, 10)
        Me.lblMinThresholdVal.Text = "0"

        Me.lblExpiryDays.Name = "lblExpiryDays"
        Me.lblExpiryDays.AutoSize = True
        Me.lblExpiryDays.Margin = New System.Windows.Forms.Padding(0, 6, 8, 10)
        Me.lblExpiryDays.Text = "Expiry Alert Lead Days *"

        Me.nudExpiryDays.Name = "nudExpiryDays"
        Me.nudExpiryDays.Margin = New System.Windows.Forms.Padding(0, 2, 0, 10)
        Me.nudExpiryDays.Size = New System.Drawing.Size(120, 24)
        Me.nudExpiryDays.Minimum = New Decimal(1)
        Me.nudExpiryDays.Maximum = New Decimal(365)

        Me.chkAlertEnabled.Name = "chkAlertEnabled"
        Me.chkAlertEnabled.AutoSize = True
        Me.chkAlertEnabled.Margin = New System.Windows.Forms.Padding(0, 2, 0, 10)
        Me.chkAlertEnabled.Padding = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.chkAlertEnabled.Text = "Enable Low-Stock Alerts"
        Me.chkAlertEnabled.Checked = True

        Me.lblError.Name = "lblError"
        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.lblError.MaximumSize = New System.Drawing.Size(430, 0)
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
        Me.ClientSize = New System.Drawing.Size(480, 310)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "AlertConfigDialog"
        Me.Padding = New System.Windows.Forms.Padding(20)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Alert Settings"
        CType(Me.nudExpiryDays, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.flpButtons.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
