<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class TamperAuditControl
    Inherits System.Windows.Forms.UserControl

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing Then
                CancelPendingRefresh()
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
    Friend WithEvents pnlToolbar As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpToolbar As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpLeft As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblYear As System.Windows.Forms.Label
    Friend WithEvents cmbFiscalYear As System.Windows.Forms.ComboBox
    Friend WithEvents btnVerifyChain As System.Windows.Forms.Button
    Friend WithEvents flpRight As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnViewDetails As System.Windows.Forms.Button
    Friend WithEvents btnExportCsv As System.Windows.Forms.Button
    Friend WithEvents btnExportPdf As System.Windows.Forms.Button
    Friend WithEvents pnlStatusStrip As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents lblStatus As System.Windows.Forms.Label
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvAudit As System.Windows.Forms.DataGridView

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.pnlToolbar = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpToolbar = New System.Windows.Forms.TableLayoutPanel()
        Me.flpLeft = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblYear = New System.Windows.Forms.Label()
        Me.cmbFiscalYear = New System.Windows.Forms.ComboBox()
        Me.btnVerifyChain = New System.Windows.Forms.Button()
        Me.flpRight = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnViewDetails = New System.Windows.Forms.Button()
        Me.btnExportCsv = New System.Windows.Forms.Button()
        Me.btnExportPdf = New System.Windows.Forms.Button()
        Me.pnlStatusStrip = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.lblStatus = New System.Windows.Forms.Label()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvAudit = New System.Windows.Forms.DataGridView()
        Me.tlpRoot.SuspendLayout()
        Me.pnlToolbar.SuspendLayout()
        Me.tlpToolbar.SuspendLayout()
        Me.flpLeft.SuspendLayout()
        Me.flpRight.SuspendLayout()
        Me.pnlStatusStrip.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        CType(Me.dgvAudit, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 4
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlToolbar, 0, 1)
        Me.tlpRoot.Controls.Add(Me.pnlStatusStrip, 0, 2)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 3)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.UseMnemonic = False
        Me.lblTitle.Text = "Receipt Integrity & Tamper Audit"

        Me.pnlToolbar.AutoSize = True
        Me.pnlToolbar.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlToolbar.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlToolbar.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.pnlToolbar.Name = "pnlToolbar"
        Me.pnlToolbar.Controls.Add(Me.tlpToolbar)

        Me.tlpToolbar.AutoSize = True
        Me.tlpToolbar.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpToolbar.ColumnCount = 2
        Me.tlpToolbar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpToolbar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpToolbar.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpToolbar.Name = "tlpToolbar"
        Me.tlpToolbar.RowCount = 1
        Me.tlpToolbar.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpToolbar.Controls.Add(Me.flpLeft, 0, 0)
        Me.tlpToolbar.Controls.Add(Me.flpRight, 1, 0)

        Me.flpLeft.AutoSize = True
        Me.flpLeft.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpLeft.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpLeft.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpLeft.Margin = New System.Windows.Forms.Padding(0)
        Me.flpLeft.Name = "flpLeft"
        Me.flpLeft.WrapContents = False
        Me.flpLeft.Controls.Add(Me.lblYear)
        Me.flpLeft.Controls.Add(Me.cmbFiscalYear)
        Me.flpLeft.Controls.Add(Me.btnVerifyChain)

        Me.lblYear.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblYear.AutoSize = True
        Me.lblYear.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblYear.Name = "lblYear"
        Me.lblYear.Text = "Scan Fiscal Year:"

        Me.cmbFiscalYear.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.cmbFiscalYear.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbFiscalYear.Margin = New System.Windows.Forms.Padding(0, 3, 10, 3)
        Me.cmbFiscalYear.Name = "cmbFiscalYear"
        Me.cmbFiscalYear.Size = New System.Drawing.Size(118, 24)

        Me.btnVerifyChain.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.btnVerifyChain.AutoSize = True
        Me.btnVerifyChain.Margin = New System.Windows.Forms.Padding(0)
        Me.btnVerifyChain.Name = "btnVerifyChain"
        Me.btnVerifyChain.UseMnemonic = False
        Me.btnVerifyChain.Text = "Verify Chain & Log Tamper"

        Me.flpRight.AutoSize = True
        Me.flpRight.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpRight.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpRight.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpRight.Margin = New System.Windows.Forms.Padding(8, 0, 0, 0)
        Me.flpRight.Name = "flpRight"
        Me.flpRight.WrapContents = False
        Me.flpRight.Controls.Add(Me.btnViewDetails)
        Me.flpRight.Controls.Add(Me.btnExportCsv)
        Me.flpRight.Controls.Add(Me.btnExportPdf)

        Me.btnViewDetails.AutoSize = True
        Me.btnViewDetails.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnViewDetails.Name = "btnViewDetails"
        Me.btnViewDetails.Text = "View Details..."

        Me.btnExportCsv.AutoSize = True
        Me.btnExportCsv.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnExportCsv.Name = "btnExportCsv"
        Me.btnExportCsv.Text = "Export CSV"

        Me.btnExportPdf.AutoSize = True
        Me.btnExportPdf.Margin = New System.Windows.Forms.Padding(0)
        Me.btnExportPdf.Name = "btnExportPdf"
        Me.btnExportPdf.Text = "Export PDF"

        Me.pnlStatusStrip.AutoSize = True
        Me.pnlStatusStrip.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlStatusStrip.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlStatusStrip.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlStatusStrip.Name = "pnlStatusStrip"
        Me.pnlStatusStrip.Controls.Add(Me.lblStatus)

        Me.lblStatus.AutoSize = True
        Me.lblStatus.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lblStatus.Name = "lblStatus"
        Me.lblStatus.UseMnemonic = False
        Me.lblStatus.Text = "Scanned: --  |  Valid: --  |  Breaks: --  |  Mismatches: --"

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvAudit)

        Me.dgvAudit.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvAudit.Name = "dgvAudit"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "TamperAuditControl"
        Me.Size = New System.Drawing.Size(1015, 574)
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlToolbar.ResumeLayout(False)
        Me.tlpToolbar.ResumeLayout(False)
        Me.tlpToolbar.PerformLayout()
        Me.flpLeft.ResumeLayout(False)
        Me.flpLeft.PerformLayout()
        Me.flpRight.ResumeLayout(False)
        Me.flpRight.PerformLayout()
        Me.pnlStatusStrip.ResumeLayout(False)
        Me.pnlStatusStrip.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        CType(Me.dgvAudit, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
    End Sub
End Class
