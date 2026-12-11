<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class AccountsPayableControl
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
    Friend WithEvents tlpRoot As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlHeaderCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpHeader As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTotalOutstanding As System.Windows.Forms.Label
    Friend WithEvents flpFilters As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents cboFilter As System.Windows.Forms.ComboBox
    Friend WithEvents cboVendor As System.Windows.Forms.ComboBox
    Friend WithEvents btnRecordPayment As System.Windows.Forms.Button
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents btnExportTools As System.Windows.Forms.Button
    Friend WithEvents pnlAgingStrip As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents lblAgingSummary As System.Windows.Forms.Label
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvPayables As System.Windows.Forms.DataGridView
    Friend WithEvents stateOverlay As Global.VISTA.Shared.UI.VistaStateOverlay

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlHeaderCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTotalOutstanding = New System.Windows.Forms.Label()
        Me.flpFilters = New System.Windows.Forms.FlowLayoutPanel()
        Me.cboFilter = New System.Windows.Forms.ComboBox()
        Me.cboVendor = New System.Windows.Forms.ComboBox()
        Me.btnRecordPayment = New System.Windows.Forms.Button()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.btnExportTools = New System.Windows.Forms.Button()
        Me.pnlAgingStrip = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.lblAgingSummary = New System.Windows.Forms.Label()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvPayables = New System.Windows.Forms.DataGridView()
        Me.stateOverlay = New Global.VISTA.Shared.UI.VistaStateOverlay()
        CType(Me.dgvPayables, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.pnlHeaderCard.SuspendLayout()
        Me.tlpHeader.SuspendLayout()
        Me.flpFilters.SuspendLayout()
        Me.pnlAgingStrip.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 3
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Controls.Add(Me.pnlHeaderCard, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlAgingStrip, 0, 1)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 2)

        Me.pnlHeaderCard.AutoSize = True
        Me.pnlHeaderCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlHeaderCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlHeaderCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlHeaderCard.Name = "pnlHeaderCard"
        Me.pnlHeaderCard.Controls.Add(Me.tlpHeader)

        Me.tlpHeader.AutoSize = True
        Me.tlpHeader.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpHeader.ColumnCount = 2
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpHeader.Name = "tlpHeader"
        Me.tlpHeader.RowCount = 1
        Me.tlpHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Controls.Add(Me.lblTotalOutstanding, 0, 0)
        Me.tlpHeader.Controls.Add(Me.flpFilters, 1, 0)

        Me.lblTotalOutstanding.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblTotalOutstanding.AutoSize = True
        Me.lblTotalOutstanding.Name = "lblTotalOutstanding"
        Me.lblTotalOutstanding.Text = "Total Outstanding: ₱0.00"

        Me.flpFilters.AutoSize = True
        Me.flpFilters.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpFilters.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpFilters.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpFilters.Margin = New System.Windows.Forms.Padding(0)
        Me.flpFilters.Name = "flpFilters"
        Me.flpFilters.WrapContents = False

        Me.cboFilter.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboFilter.Margin = New System.Windows.Forms.Padding(0, 3, 6, 3)
        Me.cboFilter.Name = "cboFilter"
        Me.cboFilter.Width = 115

        Me.cboVendor.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboVendor.Margin = New System.Windows.Forms.Padding(0, 3, 8, 3)
        Me.cboVendor.Name = "cboVendor"
        Me.cboVendor.Width = 180

        Me.btnRecordPayment.AutoSize = True
        Me.btnRecordPayment.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnRecordPayment.Name = "btnRecordPayment"
        Me.btnRecordPayment.Text = "Record Payment"

        Me.btnRefresh.AutoSize = True
        Me.btnRefresh.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.Text = "Refresh"

        Me.btnExportTools.AutoSize = True
        Me.btnExportTools.Margin = New System.Windows.Forms.Padding(0)
        Me.btnExportTools.Name = "btnExportTools"
        Me.btnExportTools.Text = "Export / Tools ▾"

        Me.flpFilters.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.cboFilter, Me.cboVendor, Me.btnRecordPayment, Me.btnRefresh, Me.btnExportTools
        })

        Me.pnlAgingStrip.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlAgingStrip.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlAgingStrip.Name = "pnlAgingStrip"
        Me.pnlAgingStrip.Size = New System.Drawing.Size(990, 36)
        Me.pnlAgingStrip.Controls.Add(Me.lblAgingSummary)

        Me.lblAgingSummary.AutoSize = True
        Me.lblAgingSummary.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lblAgingSummary.Name = "lblAgingSummary"
        Me.lblAgingSummary.Text = "AP Aging (PHT): 0-30d: ₱0.00  |  31-60d: ₱0.00  |  61-90d: ₱0.00  |  90+d: ₱0.00"
        Me.lblAgingSummary.TextAlign = System.Drawing.ContentAlignment.MiddleLeft

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvPayables)
        Me.pnlGridCard.Controls.Add(Me.stateOverlay)

        Me.dgvPayables.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvPayables.Name = "dgvPayables"

        Me.stateOverlay.Dock = System.Windows.Forms.DockStyle.Fill
        Me.stateOverlay.Name = "stateOverlay"
        Me.stateOverlay.Visible = False

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "AccountsPayableControl"
        Me.Size = New System.Drawing.Size(990, 560)
        CType(Me.dgvPayables, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlHeaderCard.ResumeLayout(False)
        Me.pnlHeaderCard.PerformLayout()
        Me.tlpHeader.ResumeLayout(False)
        Me.tlpHeader.PerformLayout()
        Me.flpFilters.ResumeLayout(False)
        Me.flpFilters.PerformLayout()
        Me.pnlAgingStrip.ResumeLayout(False)
        Me.pnlAgingStrip.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
