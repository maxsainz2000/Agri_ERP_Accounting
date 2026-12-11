<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ReceiptPreviewDialog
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
    Friend WithEvents pnlTamperBanner As System.Windows.Forms.Panel
    Friend WithEvents lblTamperBanner As System.Windows.Forms.Label
    Friend WithEvents txtReceiptBody As System.Windows.Forms.TextBox
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnPrint As System.Windows.Forms.Button
    Friend WithEvents btnClose As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.pnlTamperBanner = New System.Windows.Forms.Panel()
        Me.lblTamperBanner = New System.Windows.Forms.Label()
        Me.txtReceiptBody = New System.Windows.Forms.TextBox()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnPrint = New System.Windows.Forms.Button()
        Me.btnClose = New System.Windows.Forms.Button()
        Me.tlpRoot.SuspendLayout()
        Me.pnlTamperBanner.SuspendLayout()
        Me.flpButtons.SuspendLayout()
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
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlTamperBanner, 0, 1)
        Me.tlpRoot.Controls.Add(Me.txtReceiptBody, 0, 2)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 3)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Official Receipt Preview & Integrity Check"
        Me.lblTitle.UseMnemonic = False

        Me.pnlTamperBanner.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlTamperBanner.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlTamperBanner.Name = "pnlTamperBanner"
        Me.pnlTamperBanner.Padding = New System.Windows.Forms.Padding(8)
        Me.pnlTamperBanner.Size = New System.Drawing.Size(520, 38)
        Me.pnlTamperBanner.Visible = False
        Me.pnlTamperBanner.Controls.Add(Me.lblTamperBanner)

        Me.lblTamperBanner.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lblTamperBanner.Name = "lblTamperBanner"
        Me.lblTamperBanner.TextAlign = System.Drawing.ContentAlignment.MiddleCenter

        Me.txtReceiptBody.Dock = System.Windows.Forms.DockStyle.Fill
        Me.txtReceiptBody.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.txtReceiptBody.Multiline = True
        Me.txtReceiptBody.Name = "txtReceiptBody"
        Me.txtReceiptBody.ReadOnly = True
        Me.txtReceiptBody.ScrollBars = System.Windows.Forms.ScrollBars.Vertical

        Me.flpButtons.AutoSize = True
        Me.flpButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpButtons.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpButtons.Margin = New System.Windows.Forms.Padding(0)
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.WrapContents = False
        Me.flpButtons.Controls.Add(Me.btnPrint)
        Me.flpButtons.Controls.Add(Me.btnClose)

        Me.btnPrint.Enabled = False
        Me.btnPrint.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnPrint.Name = "btnPrint"
        Me.btnPrint.Size = New System.Drawing.Size(102, 32)
        Me.btnPrint.Text = "Reprint"

        Me.btnClose.Margin = New System.Windows.Forms.Padding(0)
        Me.btnClose.Name = "btnClose"
        Me.btnClose.Size = New System.Drawing.Size(96, 32)
        Me.btnClose.Text = "Close"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.AutoScroll = True
        Me.CancelButton = Me.btnClose
        Me.ClientSize = New System.Drawing.Size(560, 600)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "ReceiptPreviewDialog"
        Me.Padding = New System.Windows.Forms.Padding(20)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Receipt Preview"
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlTamperBanner.ResumeLayout(False)
        Me.flpButtons.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
