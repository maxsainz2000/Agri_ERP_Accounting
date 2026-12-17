<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class TaxSettingsControl
    Inherits System.Windows.Forms.UserControl

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing Then
                CancelPendingRefresh()
                If components IsNot Nothing Then
                    components.Dispose()
                End If
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    Private components As System.ComponentModel.IContainer
    Friend WithEvents tblCenter As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpForm As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents chkIsVatRegistered As System.Windows.Forms.CheckBox
    Friend WithEvents lblTinCap As System.Windows.Forms.Label
    Friend WithEvents txtTin As System.Windows.Forms.TextBox
    Friend WithEvents lblTinGuide As System.Windows.Forms.Label
    Friend WithEvents lblVatRateCap As System.Windows.Forms.Label
    Friend WithEvents nudVatRate As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblPctRateCap As System.Windows.Forms.Label
    Friend WithEvents nudPctRate As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblBizNameCap As System.Windows.Forms.Label
    Friend WithEvents txtBusinessName As System.Windows.Forms.TextBox
    Friend WithEvents lblBizAddrCap As System.Windows.Forms.Label
    Friend WithEvents txtBusinessAddress As System.Windows.Forms.TextBox
    Friend WithEvents lblEffectiveCap As System.Windows.Forms.Label
    Friend WithEvents lblEffectiveVal As System.Windows.Forms.Label
    Friend WithEvents lblStatus As System.Windows.Forms.Label
    Friend WithEvents btnSave As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tblCenter = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpForm = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.chkIsVatRegistered = New System.Windows.Forms.CheckBox()
        Me.lblTinCap = New System.Windows.Forms.Label()
        Me.txtTin = New System.Windows.Forms.TextBox()
        Me.lblTinGuide = New System.Windows.Forms.Label()
        Me.lblVatRateCap = New System.Windows.Forms.Label()
        Me.nudVatRate = New System.Windows.Forms.NumericUpDown()
        Me.lblPctRateCap = New System.Windows.Forms.Label()
        Me.nudPctRate = New System.Windows.Forms.NumericUpDown()
        Me.lblBizNameCap = New System.Windows.Forms.Label()
        Me.txtBusinessName = New System.Windows.Forms.TextBox()
        Me.lblBizAddrCap = New System.Windows.Forms.Label()
        Me.txtBusinessAddress = New System.Windows.Forms.TextBox()
        Me.lblEffectiveCap = New System.Windows.Forms.Label()
        Me.lblEffectiveVal = New System.Windows.Forms.Label()
        Me.lblStatus = New System.Windows.Forms.Label()
        Me.btnSave = New System.Windows.Forms.Button()

        Me.tblCenter.SuspendLayout()
        Me.pnlCard.SuspendLayout()
        Me.tlpForm.SuspendLayout()
        CType(Me.nudVatRate, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudPctRate, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()

        Me.tblCenter.ColumnCount = 3
        Me.tblCenter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tblCenter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 700.0!))
        Me.tblCenter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tblCenter.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tblCenter.Name = "tblCenter"
        Me.tblCenter.RowCount = 2
        Me.tblCenter.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tblCenter.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tblCenter.Controls.Add(Me.pnlCard, 1, 0)

        Me.pnlCard.AutoSize = True
        Me.pnlCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlCard.Margin = New System.Windows.Forms.Padding(0, 8, 0, 0)
        Me.pnlCard.Name = "pnlCard"
        Me.pnlCard.Controls.Add(Me.tlpForm)

        Me.tlpForm.AutoSize = True
        Me.tlpForm.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpForm.ColumnCount = 2
        Me.tlpForm.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 240.0!))
        Me.tlpForm.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpForm.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpForm.Name = "tlpForm"
        Me.tlpForm.RowCount = 11
        For i As Integer = 0 To 10
            Me.tlpForm.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Next
        Me.tlpForm.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpForm.SetColumnSpan(Me.lblTitle, 2)
        Me.tlpForm.Controls.Add(Me.chkIsVatRegistered, 1, 1)
        Me.tlpForm.Controls.Add(Me.lblTinCap, 0, 2)
        Me.tlpForm.Controls.Add(Me.txtTin, 1, 2)
        Me.tlpForm.Controls.Add(Me.lblTinGuide, 1, 3)
        Me.tlpForm.Controls.Add(Me.lblVatRateCap, 0, 4)
        Me.tlpForm.Controls.Add(Me.nudVatRate, 1, 4)
        Me.tlpForm.Controls.Add(Me.lblPctRateCap, 0, 5)
        Me.tlpForm.Controls.Add(Me.nudPctRate, 1, 5)
        Me.tlpForm.Controls.Add(Me.lblBizNameCap, 0, 6)
        Me.tlpForm.Controls.Add(Me.txtBusinessName, 1, 6)
        Me.tlpForm.Controls.Add(Me.lblBizAddrCap, 0, 7)
        Me.tlpForm.Controls.Add(Me.txtBusinessAddress, 1, 7)
        Me.tlpForm.Controls.Add(Me.lblEffectiveCap, 0, 8)
        Me.tlpForm.Controls.Add(Me.lblEffectiveVal, 1, 8)
        Me.tlpForm.Controls.Add(Me.lblStatus, 1, 9)
        Me.tlpForm.Controls.Add(Me.btnSave, 1, 10)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Store BIR VAT && Percentage Tax Configuration"

        Me.chkIsVatRegistered.AutoSize = False
        Me.chkIsVatRegistered.Margin = New System.Windows.Forms.Padding(0, 2, 0, 6)
        Me.chkIsVatRegistered.Name = "chkIsVatRegistered"
        Me.chkIsVatRegistered.Size = New System.Drawing.Size(220, 24)
        Me.chkIsVatRegistered.Text = "Store is BIR VAT-Registered"

        Me.lblTinCap.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblTinCap.AutoSize = True
        Me.lblTinCap.Name = "lblTinCap"
        Me.lblTinCap.Text = "Business TIN"

        Me.txtTin.MaxLength = 64
        Me.txtTin.Name = "txtTin"
        Me.txtTin.Size = New System.Drawing.Size(260, 24)
        Me.txtTin.Margin = New System.Windows.Forms.Padding(0, 3, 0, 2)

        Me.lblTinGuide.AutoSize = True
        Me.lblTinGuide.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblTinGuide.Name = "lblTinGuide"
        Me.lblTinGuide.Text = "Format: XXX-XXX-XXX-000"

        Me.lblVatRateCap.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblVatRateCap.AutoSize = True
        Me.lblVatRateCap.Name = "lblVatRateCap"
        Me.lblVatRateCap.Text = "VAT Rate (decimal)"

        Me.nudVatRate.DecimalPlaces = 4
        Me.nudVatRate.Increment = New Decimal(New Integer() {1, 0, 0, 131072})
        Me.nudVatRate.Maximum = New Decimal(New Integer() {9999, 0, 0, 262144})
        Me.nudVatRate.Minimum = New Decimal(New Integer() {1, 0, 0, 262144})
        Me.nudVatRate.Name = "nudVatRate"
        Me.nudVatRate.Size = New System.Drawing.Size(140, 24)
        Me.nudVatRate.Value = New Decimal(New Integer() {1200, 0, 0, 262144})
        Me.nudVatRate.Margin = New System.Windows.Forms.Padding(0, 3, 0, 6)

        Me.lblPctRateCap.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblPctRateCap.AutoSize = True
        Me.lblPctRateCap.Name = "lblPctRateCap"
        Me.lblPctRateCap.Text = "Non-VAT Percentage Rate (decimal)"

        Me.nudPctRate.DecimalPlaces = 4
        Me.nudPctRate.Increment = New Decimal(New Integer() {1, 0, 0, 131072})
        Me.nudPctRate.Maximum = New Decimal(New Integer() {9999, 0, 0, 262144})
        Me.nudPctRate.Minimum = New Decimal(New Integer() {1, 0, 0, 262144})
        Me.nudPctRate.Name = "nudPctRate"
        Me.nudPctRate.Size = New System.Drawing.Size(140, 24)
        Me.nudPctRate.Value = New Decimal(New Integer() {300, 0, 0, 262144})
        Me.nudPctRate.Margin = New System.Windows.Forms.Padding(0, 3, 0, 6)

        Me.lblBizNameCap.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblBizNameCap.AutoSize = True
        Me.lblBizNameCap.Name = "lblBizNameCap"
        Me.lblBizNameCap.Text = "Business Name"

        Me.txtBusinessName.MaxLength = 255
        Me.txtBusinessName.Name = "txtBusinessName"
        Me.txtBusinessName.Size = New System.Drawing.Size(410, 24)
        Me.txtBusinessName.Margin = New System.Windows.Forms.Padding(0, 3, 0, 6)

        Me.lblBizAddrCap.Anchor = System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Top
        Me.lblBizAddrCap.AutoSize = True
        Me.lblBizAddrCap.Margin = New System.Windows.Forms.Padding(0, 6, 0, 0)
        Me.lblBizAddrCap.Name = "lblBizAddrCap"
        Me.lblBizAddrCap.Text = "Business Address"

        Me.txtBusinessAddress.MaxLength = 512
        Me.txtBusinessAddress.Multiline = True
        Me.txtBusinessAddress.Name = "txtBusinessAddress"
        Me.txtBusinessAddress.Size = New System.Drawing.Size(410, 52)
        Me.txtBusinessAddress.Margin = New System.Windows.Forms.Padding(0, 3, 0, 6)

        Me.lblEffectiveCap.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblEffectiveCap.AutoSize = True
        Me.lblEffectiveCap.Name = "lblEffectiveCap"
        Me.lblEffectiveCap.Text = "Effective From"

        Me.lblEffectiveVal.AutoSize = True
        Me.lblEffectiveVal.Margin = New System.Windows.Forms.Padding(0, 4, 0, 6)
        Me.lblEffectiveVal.Name = "lblEffectiveVal"
        Me.lblEffectiveVal.Text = "—"

        Me.lblStatus.AutoSize = True
        Me.lblStatus.Margin = New System.Windows.Forms.Padding(0, 2, 0, 6)
        Me.lblStatus.Name = "lblStatus"
        Me.lblStatus.Visible = False

        Me.btnSave.AutoSize = True
        Me.btnSave.Margin = New System.Windows.Forms.Padding(0, 4, 0, 0)
        Me.btnSave.Name = "btnSave"
        Me.btnSave.Size = New System.Drawing.Size(168, 32)
        Me.btnSave.Text = "Save Tax Settings"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tblCenter)
        Me.Name = "TaxSettingsControl"
        Me.Size = New System.Drawing.Size(990, 520)

        Me.tblCenter.ResumeLayout(False)
        Me.tblCenter.PerformLayout()
        Me.pnlCard.ResumeLayout(False)
        Me.pnlCard.PerformLayout()
        Me.tlpForm.ResumeLayout(False)
        Me.tlpForm.PerformLayout()
        CType(Me.nudVatRate, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudPctRate, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
    End Sub
End Class
