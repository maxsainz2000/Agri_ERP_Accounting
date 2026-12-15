<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class AuditPriorityDialog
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
    Friend WithEvents pnlHeaderCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpHeader As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents lblSubtitle As System.Windows.Forms.Label
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvQueue As System.Windows.Forms.DataGridView
    Friend WithEvents stateOverlay As Global.VISTA.Shared.UI.VistaStateOverlay
    Friend WithEvents flpFooter As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnSelect As System.Windows.Forms.Button
    Friend WithEvents btnClose As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlHeaderCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.lblSubtitle = New System.Windows.Forms.Label()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvQueue = New System.Windows.Forms.DataGridView()
        Me.stateOverlay = New Global.VISTA.Shared.UI.VistaStateOverlay()
        Me.flpFooter = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnSelect = New System.Windows.Forms.Button()
        Me.btnClose = New System.Windows.Forms.Button()
        CType(Me.dgvQueue, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.pnlHeaderCard.SuspendLayout()
        Me.tlpHeader.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        Me.flpFooter.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowCount = 3
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.pnlHeaderCard, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 1)
        Me.tlpRoot.Controls.Add(Me.flpFooter, 0, 2)

        Me.pnlHeaderCard.Name = "pnlHeaderCard"
        Me.pnlHeaderCard.AutoSize = True
        Me.pnlHeaderCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlHeaderCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlHeaderCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlHeaderCard.Controls.Add(Me.tlpHeader)

        Me.tlpHeader.Name = "tlpHeader"
        Me.tlpHeader.AutoSize = True
        Me.tlpHeader.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpHeader.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpHeader.ColumnCount = 1
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeader.RowCount = 2
        Me.tlpHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpHeader.Controls.Add(Me.lblSubtitle, 0, 1)

        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 2)
        Me.lblTitle.Text = "Smart Cycle-Count Priority Queue"

        Me.lblSubtitle.Name = "lblSubtitle"
        Me.lblSubtitle.AutoSize = True
        Me.lblSubtitle.Margin = New System.Windows.Forms.Padding(0)
        Me.lblSubtitle.Text = "Ranked by audit staleness, 30-day sales velocity, recent shrinkage, and on-hand stock value."

        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.pnlGridCard.Controls.Add(Me.dgvQueue)
        Me.pnlGridCard.Controls.Add(Me.stateOverlay)

        Me.dgvQueue.Name = "dgvQueue"
        Me.dgvQueue.Dock = System.Windows.Forms.DockStyle.Fill

        Me.stateOverlay.Name = "stateOverlay"
        Me.stateOverlay.Dock = System.Windows.Forms.DockStyle.Fill
        Me.stateOverlay.Visible = False

        Me.flpFooter.Name = "flpFooter"
        Me.flpFooter.AutoSize = True
        Me.flpFooter.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpFooter.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpFooter.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpFooter.WrapContents = False
        Me.flpFooter.Margin = New System.Windows.Forms.Padding(0)
        Me.flpFooter.Controls.Add(Me.btnSelect)
        Me.flpFooter.Controls.Add(Me.btnClose)

        Me.btnSelect.Name = "btnSelect"
        Me.btnSelect.AutoSize = True
        Me.btnSelect.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnSelect.Text = "Select for Count"

        Me.btnClose.Name = "btnClose"
        Me.btnClose.AutoSize = True
        Me.btnClose.Margin = New System.Windows.Forms.Padding(0)
        Me.btnClose.Text = "Close"

        Me.AcceptButton = Me.btnSelect
        Me.CancelButton = Me.btnClose
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.ClientSize = New System.Drawing.Size(900, 560)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "AuditPriorityDialog"
        Me.Padding = New System.Windows.Forms.Padding(16)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Suggested Cycle Audits"
        CType(Me.dgvQueue, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlHeaderCard.ResumeLayout(False)
        Me.pnlHeaderCard.PerformLayout()
        Me.tlpHeader.ResumeLayout(False)
        Me.tlpHeader.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        Me.flpFooter.ResumeLayout(False)
        Me.flpFooter.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
