<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class FinancialStatementsControl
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
    Friend WithEvents tlpTopBar As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpSegmented As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents flpTools As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnReconBadge As System.Windows.Forms.Button
    Friend WithEvents btnExportTools As System.Windows.Forms.Button
    Friend WithEvents pnlBodyHost As System.Windows.Forms.Panel
    Friend WithEvents tlpStatementView As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlStatementFilters As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents flpStatementFilters As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblFrom As System.Windows.Forms.Label
    Friend WithEvents dtpFrom As System.Windows.Forms.DateTimePicker
    Friend WithEvents lblTo As System.Windows.Forms.Label
    Friend WithEvents dtpTo As System.Windows.Forms.DateTimePicker
    Friend WithEvents btnLoadStatement As System.Windows.Forms.Button
    Friend WithEvents lblStatementSummary As System.Windows.Forms.Label
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvStatements As System.Windows.Forms.DataGridView

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpTopBar = New System.Windows.Forms.TableLayoutPanel()
        Me.flpSegmented = New System.Windows.Forms.FlowLayoutPanel()
        Me.flpTools = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnReconBadge = New System.Windows.Forms.Button()
        Me.btnExportTools = New System.Windows.Forms.Button()
        Me.pnlBodyHost = New System.Windows.Forms.Panel()
        Me.tlpStatementView = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlStatementFilters = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.flpStatementFilters = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblFrom = New System.Windows.Forms.Label()
        Me.dtpFrom = New System.Windows.Forms.DateTimePicker()
        Me.lblTo = New System.Windows.Forms.Label()
        Me.dtpTo = New System.Windows.Forms.DateTimePicker()
        Me.btnLoadStatement = New System.Windows.Forms.Button()
        Me.lblStatementSummary = New System.Windows.Forms.Label()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvStatements = New System.Windows.Forms.DataGridView()
        Me.tlpRoot.SuspendLayout()
        Me.tlpTopBar.SuspendLayout()
        Me.flpTools.SuspendLayout()
        Me.pnlBodyHost.SuspendLayout()
        Me.tlpStatementView.SuspendLayout()
        Me.pnlStatementFilters.SuspendLayout()
        Me.flpStatementFilters.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        CType(Me.dgvStatements, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 2
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Controls.Add(Me.tlpTopBar, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlBodyHost, 0, 1)

        Me.tlpTopBar.AutoSize = True
        Me.tlpTopBar.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpTopBar.ColumnCount = 2
        Me.tlpTopBar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTopBar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTopBar.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpTopBar.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.tlpTopBar.Name = "tlpTopBar"
        Me.tlpTopBar.RowCount = 1
        Me.tlpTopBar.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTopBar.Controls.Add(Me.flpSegmented, 0, 0)
        Me.tlpTopBar.Controls.Add(Me.flpTools, 1, 0)

        Me.flpSegmented.AutoSize = True
        Me.flpSegmented.Dock = System.Windows.Forms.DockStyle.Left
        Me.flpSegmented.Name = "flpSegmented"

        Me.flpTools.AutoSize = True
        Me.flpTools.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpTools.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpTools.Margin = New System.Windows.Forms.Padding(0)
        Me.flpTools.Name = "flpTools"
        Me.flpTools.WrapContents = False
        Me.flpTools.Controls.Add(Me.btnReconBadge)
        Me.flpTools.Controls.Add(Me.btnExportTools)

        Me.btnReconBadge.AutoSize = True
        Me.btnReconBadge.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnReconBadge.Name = "btnReconBadge"
        Me.btnReconBadge.Text = "Reconciled"

        Me.btnExportTools.AutoSize = True
        Me.btnExportTools.Margin = New System.Windows.Forms.Padding(0)
        Me.btnExportTools.Name = "btnExportTools"
        Me.btnExportTools.Text = "Export / Tools ▾"

        Me.pnlBodyHost.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlBodyHost.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlBodyHost.Name = "pnlBodyHost"
        Me.pnlBodyHost.Controls.Add(Me.tlpStatementView)

        Me.tlpStatementView.ColumnCount = 1
        Me.tlpStatementView.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpStatementView.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpStatementView.Name = "tlpStatementView"
        Me.tlpStatementView.RowCount = 3
        Me.tlpStatementView.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpStatementView.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpStatementView.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpStatementView.Visible = False
        Me.tlpStatementView.Controls.Add(Me.pnlStatementFilters, 0, 0)
        Me.tlpStatementView.Controls.Add(Me.lblStatementSummary, 0, 1)
        Me.tlpStatementView.Controls.Add(Me.pnlGridCard, 0, 2)

        Me.pnlStatementFilters.AutoSize = True
        Me.pnlStatementFilters.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlStatementFilters.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlStatementFilters.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.pnlStatementFilters.Name = "pnlStatementFilters"
        Me.pnlStatementFilters.Controls.Add(Me.flpStatementFilters)

        Me.flpStatementFilters.AutoSize = True
        Me.flpStatementFilters.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpStatementFilters.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpStatementFilters.Name = "flpStatementFilters"
        Me.flpStatementFilters.WrapContents = False
        Me.flpStatementFilters.Controls.Add(Me.lblFrom)
        Me.flpStatementFilters.Controls.Add(Me.dtpFrom)
        Me.flpStatementFilters.Controls.Add(Me.lblTo)
        Me.flpStatementFilters.Controls.Add(Me.dtpTo)
        Me.flpStatementFilters.Controls.Add(Me.btnLoadStatement)

        Me.lblFrom.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblFrom.AutoSize = True
        Me.lblFrom.Margin = New System.Windows.Forms.Padding(0, 4, 4, 4)
        Me.lblFrom.Name = "lblFrom"
        Me.lblFrom.Text = "From:"

        Me.dtpFrom.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.dtpFrom.Format = System.Windows.Forms.DateTimePickerFormat.Short
        Me.dtpFrom.Margin = New System.Windows.Forms.Padding(0, 2, 10, 2)
        Me.dtpFrom.Name = "dtpFrom"
        Me.dtpFrom.Size = New System.Drawing.Size(115, 24)

        Me.lblTo.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblTo.AutoSize = True
        Me.lblTo.Margin = New System.Windows.Forms.Padding(0, 4, 4, 4)
        Me.lblTo.Name = "lblTo"
        Me.lblTo.Text = "As Of:"

        Me.dtpTo.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.dtpTo.Format = System.Windows.Forms.DateTimePickerFormat.Short
        Me.dtpTo.Margin = New System.Windows.Forms.Padding(0, 2, 10, 2)
        Me.dtpTo.Name = "dtpTo"
        Me.dtpTo.Size = New System.Drawing.Size(115, 24)

        Me.btnLoadStatement.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.btnLoadStatement.AutoSize = True
        Me.btnLoadStatement.Name = "btnLoadStatement"
        Me.btnLoadStatement.Text = "Refresh"

        Me.lblStatementSummary.AutoSize = True
        Me.lblStatementSummary.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblStatementSummary.Name = "lblStatementSummary"
        Me.lblStatementSummary.Text = "Statement ready."

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvStatements)

        Me.dgvStatements.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvStatements.Name = "dgvStatements"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "FinancialStatementsControl"
        Me.Size = New System.Drawing.Size(1015, 567)
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpTopBar.ResumeLayout(False)
        Me.tlpTopBar.PerformLayout()
        Me.flpTools.ResumeLayout(False)
        Me.flpTools.PerformLayout()
        Me.pnlBodyHost.ResumeLayout(False)
        Me.tlpStatementView.ResumeLayout(False)
        Me.tlpStatementView.PerformLayout()
        Me.pnlStatementFilters.ResumeLayout(False)
        Me.pnlStatementFilters.PerformLayout()
        Me.flpStatementFilters.ResumeLayout(False)
        Me.flpStatementFilters.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        CType(Me.dgvStatements, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
    End Sub
End Class
