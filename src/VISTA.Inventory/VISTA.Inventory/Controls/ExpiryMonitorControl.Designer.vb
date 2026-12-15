<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ExpiryMonitorControl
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
    Friend WithEvents tblRoot As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlToolbarCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents pnlToolbar As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblLookahead As System.Windows.Forms.Label
    Friend WithEvents cboLookahead As System.Windows.Forms.ComboBox
    Friend WithEvents lblAtRiskKpi As System.Windows.Forms.Label
    Friend WithEvents btnWriteOff As System.Windows.Forms.Button
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents btnExportTools As System.Windows.Forms.Button
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvExpiry As System.Windows.Forms.DataGridView
    Friend WithEvents stateOverlay As Global.VISTA.Shared.UI.VistaStateOverlay

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tblRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlToolbarCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.pnlToolbar = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblLookahead = New System.Windows.Forms.Label()
        Me.cboLookahead = New System.Windows.Forms.ComboBox()
        Me.lblAtRiskKpi = New System.Windows.Forms.Label()
        Me.btnWriteOff = New System.Windows.Forms.Button()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.btnExportTools = New System.Windows.Forms.Button()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvExpiry = New System.Windows.Forms.DataGridView()
        Me.stateOverlay = New Global.VISTA.Shared.UI.VistaStateOverlay()
        CType(Me.dgvExpiry, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tblRoot.SuspendLayout()
        Me.pnlToolbarCard.SuspendLayout()
        Me.pnlToolbar.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        Me.SuspendLayout()

        Me.tblRoot.Name = "tblRoot"
        Me.tblRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tblRoot.ColumnCount = 1
        Me.tblRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tblRoot.RowCount = 2
        Me.tblRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tblRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tblRoot.Controls.Add(Me.pnlToolbarCard, 0, 0)
        Me.tblRoot.Controls.Add(Me.pnlGridCard, 0, 1)

        Me.pnlToolbarCard.AutoSize = True
        Me.pnlToolbarCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlToolbarCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlToolbarCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlToolbarCard.Name = "pnlToolbarCard"
        Me.pnlToolbarCard.Controls.Add(Me.pnlToolbar)

        Me.pnlToolbar.AutoSize = True
        Me.pnlToolbar.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlToolbar.Name = "pnlToolbar"
        Me.pnlToolbar.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlToolbar.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.pnlToolbar.WrapContents = False
        Me.pnlToolbar.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.lblLookahead, Me.cboLookahead, Me.lblAtRiskKpi, Me.btnWriteOff, Me.btnRefresh
        })

        Me.lblLookahead.Name = "lblLookahead"
        Me.lblLookahead.AutoSize = True
        Me.lblLookahead.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblLookahead.Text = "Lookahead (days):"

        Me.cboLookahead.Name = "cboLookahead"
        Me.cboLookahead.Margin = New System.Windows.Forms.Padding(0, 3, 14, 3)
        Me.cboLookahead.Size = New System.Drawing.Size(85, 24)
        Me.cboLookahead.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList

        Me.lblAtRiskKpi.Name = "lblAtRiskKpi"
        Me.lblAtRiskKpi.AutoSize = True
        Me.lblAtRiskKpi.Margin = New System.Windows.Forms.Padding(0, 6, 12, 0)
        Me.lblAtRiskKpi.Text = "Total At-Risk Value: ₱0.00"

        Me.btnWriteOff.Name = "btnWriteOff"
        Me.btnWriteOff.AutoSize = True
        Me.btnWriteOff.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnWriteOff.Text = "Write Off Expired Batch"

        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.AutoSize = True
        Me.btnRefresh.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnRefresh.Text = "Refresh"

        Me.btnExportTools.Name = "btnExportTools"
        Me.btnExportTools.AutoSize = True
        Me.btnExportTools.Margin = New System.Windows.Forms.Padding(0)
        Me.btnExportTools.Text = "Export / Tools ▾"

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvExpiry)
        Me.pnlGridCard.Controls.Add(Me.stateOverlay)

        Me.dgvExpiry.Name = "dgvExpiry"
        Me.dgvExpiry.Dock = System.Windows.Forms.DockStyle.Fill

        Me.stateOverlay.Name = "stateOverlay"
        Me.stateOverlay.Dock = System.Windows.Forms.DockStyle.Fill
        Me.stateOverlay.Visible = False

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Name = "ExpiryMonitorControl"
        Me.Size = New System.Drawing.Size(990, 560)
        Me.Controls.Add(Me.tblRoot)
        CType(Me.dgvExpiry, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tblRoot.ResumeLayout(False)
        Me.tblRoot.PerformLayout()
        Me.pnlToolbarCard.ResumeLayout(False)
        Me.pnlToolbarCard.PerformLayout()
        Me.pnlToolbar.ResumeLayout(False)
        Me.pnlToolbar.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
