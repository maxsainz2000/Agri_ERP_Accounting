<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class InsightBannerControl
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
    Friend WithEvents pnlCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpBody As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents lblSummary As System.Windows.Forms.Label

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.pnlCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpBody = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.lblSummary = New System.Windows.Forms.Label()
        Me.pnlCard.SuspendLayout()
        Me.tlpBody.SuspendLayout()
        Me.SuspendLayout()

        Me.pnlCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlCard.Name = "pnlCard"
        Me.pnlCard.Controls.Add(Me.tlpBody)

        Me.tlpBody.ColumnCount = 1
        Me.tlpBody.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpBody.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpBody.Name = "tlpBody"
        Me.tlpBody.RowCount = 2
        Me.tlpBody.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpBody.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpBody.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpBody.Controls.Add(Me.lblSummary, 0, 1)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 3)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.UseMnemonic = False
        Me.lblTitle.Text = "What This Means"

        Me.lblSummary.AutoSize = True
        Me.lblSummary.Margin = New System.Windows.Forms.Padding(0)
        Me.lblSummary.Name = "lblSummary"
        Me.lblSummary.UseMnemonic = False
        Me.lblSummary.Text = "Loading financial insight..."

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.pnlCard)
        Me.Name = "InsightBannerControl"
        Me.Size = New System.Drawing.Size(995, 76)
        Me.pnlCard.ResumeLayout(False)
        Me.tlpBody.ResumeLayout(False)
        Me.tlpBody.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
