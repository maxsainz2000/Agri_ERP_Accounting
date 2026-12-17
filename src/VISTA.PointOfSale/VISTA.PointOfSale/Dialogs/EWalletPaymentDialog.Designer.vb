<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class EWalletPaymentDialog
    Inherits System.Windows.Forms.Form

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing Then
                StopPolling()
            End If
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
    Friend WithEvents pnlCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpDetails As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblAmountVal As System.Windows.Forms.Label
    Friend WithEvents lblRefVal As System.Windows.Forms.Label
    Friend WithEvents lblStatusVal As System.Windows.Forms.Label
    Friend WithEvents lblCountdown As System.Windows.Forms.Label
    Friend WithEvents flpLinks As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnOpenBrowser As System.Windows.Forms.Button
    Friend WithEvents btnCopyLink As System.Windows.Forms.Button
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnCancelPayment As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.pnlCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpDetails = New System.Windows.Forms.TableLayoutPanel()
        Me.lblAmountVal = New System.Windows.Forms.Label()
        Me.lblRefVal = New System.Windows.Forms.Label()
        Me.lblStatusVal = New System.Windows.Forms.Label()
        Me.lblCountdown = New System.Windows.Forms.Label()
        Me.flpLinks = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnOpenBrowser = New System.Windows.Forms.Button()
        Me.btnCopyLink = New System.Windows.Forms.Button()
        Me.lblError = New System.Windows.Forms.Label()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnCancelPayment = New System.Windows.Forms.Button()
        Me.tlpRoot.SuspendLayout()
        Me.pnlCard.SuspendLayout()
        Me.tlpDetails.SuspendLayout()
        Me.flpLinks.SuspendLayout()
        Me.flpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.Padding = New System.Windows.Forms.Padding(16)
        Me.tlpRoot.RowCount = 5
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlCard, 0, 1)
        Me.tlpRoot.Controls.Add(Me.flpLinks, 0, 2)
        Me.tlpRoot.Controls.Add(Me.lblError, 0, 3)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 4)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Awaiting E-Wallet / QRPh Payment"

        Me.pnlCard.AutoSize = True
        Me.pnlCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 12)
        Me.pnlCard.Name = "pnlCard"
        Me.pnlCard.Controls.Add(Me.tlpDetails)

        Me.tlpDetails.AutoSize = True
        Me.tlpDetails.ColumnCount = 1
        Me.tlpDetails.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpDetails.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpDetails.Name = "tlpDetails"
        Me.tlpDetails.RowCount = 4
        Me.tlpDetails.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpDetails.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpDetails.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpDetails.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpDetails.Controls.Add(Me.lblAmountVal, 0, 0)
        Me.tlpDetails.Controls.Add(Me.lblRefVal, 0, 1)
        Me.tlpDetails.Controls.Add(Me.lblStatusVal, 0, 2)
        Me.tlpDetails.Controls.Add(Me.lblCountdown, 0, 3)

        Me.lblAmountVal.AutoSize = True
        Me.lblAmountVal.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblAmountVal.Name = "lblAmountVal"
        Me.lblAmountVal.Text = "₱0.00"

        Me.lblRefVal.AutoSize = True
        Me.lblRefVal.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblRefVal.Name = "lblRefVal"
        Me.lblRefVal.Text = "Reference: --"

        Me.lblStatusVal.AutoSize = True
        Me.lblStatusVal.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblStatusVal.Name = "lblStatusVal"
        Me.lblStatusVal.Text = "Status: Pending customer authorization..."

        Me.lblCountdown.AutoSize = True
        Me.lblCountdown.Name = "lblCountdown"
        Me.lblCountdown.Text = "Expires in: 03:00"

        Me.flpLinks.AutoSize = True
        Me.flpLinks.Dock = System.Windows.Forms.DockStyle.Top
        Me.flpLinks.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpLinks.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.flpLinks.Name = "flpLinks"
        Me.flpLinks.WrapContents = False
        Me.flpLinks.Controls.Add(Me.btnOpenBrowser)
        Me.flpLinks.Controls.Add(Me.btnCopyLink)

        Me.btnOpenBrowser.AutoSize = True
        Me.btnOpenBrowser.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnOpenBrowser.Name = "btnOpenBrowser"
        Me.btnOpenBrowser.Text = "Open Checkout Page in Browser"

        Me.btnCopyLink.AutoSize = True
        Me.btnCopyLink.Name = "btnCopyLink"
        Me.btnCopyLink.Text = "Copy Payment Link"

        Me.lblError.AutoSize = True
        Me.lblError.MaximumSize = New System.Drawing.Size(560, 0)
        Me.lblError.Name = "lblError"
        Me.lblError.Visible = False

        Me.flpButtons.AutoSize = True
        Me.flpButtons.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.Controls.Add(Me.btnCancelPayment)

        Me.btnCancelPayment.AutoSize = True
        Me.btnCancelPayment.Name = "btnCancelPayment"
        Me.btnCancelPayment.Text = "Cancel Payment"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.ClientSize = New System.Drawing.Size(600, 380)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "EWalletPaymentDialog"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "E-Wallet / QRPh Checkout"
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlCard.ResumeLayout(False)
        Me.pnlCard.PerformLayout()
        Me.tlpDetails.ResumeLayout(False)
        Me.tlpDetails.PerformLayout()
        Me.flpLinks.ResumeLayout(False)
        Me.flpLinks.PerformLayout()
        Me.flpButtons.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
