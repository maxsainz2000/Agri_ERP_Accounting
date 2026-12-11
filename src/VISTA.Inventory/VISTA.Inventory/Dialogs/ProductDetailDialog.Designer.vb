<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ProductDetailDialog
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
    Friend WithEvents pnlHeaderCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpHeader As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents lblSummary As System.Windows.Forms.Label
    Friend WithEvents tabDetails As System.Windows.Forms.TabControl
    Friend WithEvents tabBatches As System.Windows.Forms.TabPage
    Friend WithEvents dgvBatches As System.Windows.Forms.DataGridView
    Friend WithEvents tabShrinkage As System.Windows.Forms.TabPage
    Friend WithEvents dgvShrinkage As System.Windows.Forms.DataGridView
    Friend WithEvents tabMovements As System.Windows.Forms.TabPage
    Friend WithEvents dgvMovements As System.Windows.Forms.DataGridView
    Friend WithEvents flpFooter As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnClose As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlHeaderCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.lblSummary = New System.Windows.Forms.Label()
        Me.tabDetails = New System.Windows.Forms.TabControl()
        Me.tabBatches = New System.Windows.Forms.TabPage()
        Me.dgvBatches = New System.Windows.Forms.DataGridView()
        Me.tabShrinkage = New System.Windows.Forms.TabPage()
        Me.dgvShrinkage = New System.Windows.Forms.DataGridView()
        Me.tabMovements = New System.Windows.Forms.TabPage()
        Me.dgvMovements = New System.Windows.Forms.DataGridView()
        Me.flpFooter = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnClose = New System.Windows.Forms.Button()
        CType(Me.dgvBatches, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dgvShrinkage, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dgvMovements, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.pnlHeaderCard.SuspendLayout()
        Me.tlpHeader.SuspendLayout()
        Me.tabDetails.SuspendLayout()
        Me.tabBatches.SuspendLayout()
        Me.tabShrinkage.SuspendLayout()
        Me.tabMovements.SuspendLayout()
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
        Me.tlpRoot.Controls.Add(Me.tabDetails, 0, 1)
        Me.tlpRoot.Controls.Add(Me.flpFooter, 0, 2)

        Me.pnlHeaderCard.AutoSize = True
        Me.pnlHeaderCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlHeaderCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlHeaderCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlHeaderCard.Name = "pnlHeaderCard"
        Me.pnlHeaderCard.Controls.Add(Me.tlpHeader)

        Me.tlpHeader.AutoSize = True
        Me.tlpHeader.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpHeader.ColumnCount = 1
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeader.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpHeader.Name = "tlpHeader"
        Me.tlpHeader.RowCount = 2
        Me.tlpHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpHeader.Controls.Add(Me.lblSummary, 0, 1)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Product Detail"

        Me.lblSummary.AutoSize = True
        Me.lblSummary.Margin = New System.Windows.Forms.Padding(0)
        Me.lblSummary.Name = "lblSummary"
        Me.lblSummary.Text = "Loading..."

        Me.tabDetails.Name = "tabDetails"
        Me.tabDetails.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tabDetails.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tabDetails.Padding = New System.Drawing.Point(12, 4)
        Me.tabDetails.Controls.Add(Me.tabBatches)
        Me.tabDetails.Controls.Add(Me.tabShrinkage)
        Me.tabDetails.Controls.Add(Me.tabMovements)

        Me.tabBatches.Name = "tabBatches"
        Me.tabBatches.Text = "Stock Batches"
        Me.tabBatches.Padding = New System.Windows.Forms.Padding(8)
        Me.dgvBatches.Name = "dgvBatches"
        Me.dgvBatches.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tabBatches.Controls.Add(Me.dgvBatches)

        Me.tabShrinkage.Name = "tabShrinkage"
        Me.tabShrinkage.Text = "Shrinkage History"
        Me.tabShrinkage.Padding = New System.Windows.Forms.Padding(8)
        Me.dgvShrinkage.Name = "dgvShrinkage"
        Me.dgvShrinkage.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tabShrinkage.Controls.Add(Me.dgvShrinkage)

        Me.tabMovements.Name = "tabMovements"
        Me.tabMovements.Text = "Recent Movements (30d)"
        Me.tabMovements.Padding = New System.Windows.Forms.Padding(8)
        Me.dgvMovements.Name = "dgvMovements"
        Me.dgvMovements.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tabMovements.Controls.Add(Me.dgvMovements)

        Me.flpFooter.AutoSize = True
        Me.flpFooter.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpFooter.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpFooter.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpFooter.Margin = New System.Windows.Forms.Padding(0)
        Me.flpFooter.Name = "flpFooter"
        Me.flpFooter.WrapContents = False
        Me.flpFooter.Controls.Add(Me.btnClose)

        Me.btnClose.AutoSize = True
        Me.btnClose.Margin = New System.Windows.Forms.Padding(0)
        Me.btnClose.Name = "btnClose"
        Me.btnClose.Text = "Close"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnClose
        Me.ClientSize = New System.Drawing.Size(920, 580)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "ProductDetailDialog"
        Me.Padding = New System.Windows.Forms.Padding(16)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Product Stock Detail"
        Me.Controls.Add(Me.tlpRoot)
        CType(Me.dgvBatches, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dgvShrinkage, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dgvMovements, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlHeaderCard.ResumeLayout(False)
        Me.pnlHeaderCard.PerformLayout()
        Me.tlpHeader.ResumeLayout(False)
        Me.tlpHeader.PerformLayout()
        Me.tabDetails.ResumeLayout(False)
        Me.tabBatches.ResumeLayout(False)
        Me.tabShrinkage.ResumeLayout(False)
        Me.tabMovements.ResumeLayout(False)
        Me.flpFooter.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
