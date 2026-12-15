<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ReorderSuggestionsControl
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
    Friend WithEvents lblHeading As System.Windows.Forms.Label
    Friend WithEvents flpActions As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnGenerate As System.Windows.Forms.Button
    Friend WithEvents btnBuildPo As System.Windows.Forms.Button
    Friend WithEvents tabMain As System.Windows.Forms.TabControl
    Friend WithEvents tabSuggestions As System.Windows.Forms.TabPage
    Friend WithEvents dgvSuggestions As System.Windows.Forms.DataGridView
    Friend WithEvents tabRestockRequests As System.Windows.Forms.TabPage
    Friend WithEvents dgvRestockRequests As System.Windows.Forms.DataGridView
    Friend WithEvents tabConfigs As System.Windows.Forms.TabPage
    Friend WithEvents dgvConfigs As System.Windows.Forms.DataGridView

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlHeaderCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.lblHeading = New System.Windows.Forms.Label()
        Me.flpActions = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnGenerate = New System.Windows.Forms.Button()
        Me.btnBuildPo = New System.Windows.Forms.Button()
        Me.tabMain = New System.Windows.Forms.TabControl()
        Me.tabSuggestions = New System.Windows.Forms.TabPage()
        Me.dgvSuggestions = New System.Windows.Forms.DataGridView()
        Me.tabRestockRequests = New System.Windows.Forms.TabPage()
        Me.dgvRestockRequests = New System.Windows.Forms.DataGridView()
        Me.tabConfigs = New System.Windows.Forms.TabPage()
        Me.dgvConfigs = New System.Windows.Forms.DataGridView()
        CType(Me.dgvSuggestions, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dgvRestockRequests, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dgvConfigs, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.pnlHeaderCard.SuspendLayout()
        Me.tlpHeader.SuspendLayout()
        Me.flpActions.SuspendLayout()
        Me.tabMain.SuspendLayout()
        Me.tabSuggestions.SuspendLayout()
        Me.tabRestockRequests.SuspendLayout()
        Me.tabConfigs.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 2
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Controls.Add(Me.pnlHeaderCard, 0, 0)
        Me.tlpRoot.Controls.Add(Me.tabMain, 0, 1)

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
        Me.tlpHeader.Controls.Add(Me.lblHeading, 0, 0)
        Me.tlpHeader.Controls.Add(Me.flpActions, 1, 0)

        Me.lblHeading.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblHeading.AutoSize = True
        Me.lblHeading.Name = "lblHeading"
        Me.lblHeading.Text = "Automated Stock Replenishment"

        Me.flpActions.AutoSize = True
        Me.flpActions.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpActions.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpActions.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpActions.Margin = New System.Windows.Forms.Padding(0)
        Me.flpActions.Name = "flpActions"
        Me.flpActions.WrapContents = False
        Me.flpActions.Controls.Add(Me.btnBuildPo)
        Me.flpActions.Controls.Add(Me.btnGenerate)

        Me.btnBuildPo.AutoSize = True
        Me.btnBuildPo.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnBuildPo.Name = "btnBuildPo"
        Me.btnBuildPo.Text = "Build Draft PO..."

        Me.btnGenerate.AutoSize = True
        Me.btnGenerate.Margin = New System.Windows.Forms.Padding(0)
        Me.btnGenerate.Name = "btnGenerate"
        Me.btnGenerate.Text = "Generate Suggestions"

        Me.tabMain.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tabMain.Margin = New System.Windows.Forms.Padding(0)
        Me.tabMain.Name = "tabMain"
        Me.tabMain.Padding = New System.Drawing.Point(14, 4)

        Me.tabSuggestions.Name = "tabSuggestions"
        Me.tabSuggestions.Padding = New System.Windows.Forms.Padding(4)
        Me.tabSuggestions.Text = "Suggestions"
        Me.tabSuggestions.Controls.Add(Me.dgvSuggestions)

        Me.dgvSuggestions.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvSuggestions.Name = "dgvSuggestions"

        Me.tabRestockRequests.Name = "tabRestockRequests"
        Me.tabRestockRequests.Padding = New System.Windows.Forms.Padding(4)
        Me.tabRestockRequests.Text = "Inventory Requests"
        Me.tabRestockRequests.Controls.Add(Me.dgvRestockRequests)

        Me.dgvRestockRequests.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvRestockRequests.Name = "dgvRestockRequests"

        Me.tabConfigs.Name = "tabConfigs"
        Me.tabConfigs.Padding = New System.Windows.Forms.Padding(4)
        Me.tabConfigs.Text = "Configuration"
        Me.tabConfigs.Controls.Add(Me.dgvConfigs)

        Me.dgvConfigs.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvConfigs.Name = "dgvConfigs"

        Me.tabMain.Controls.Add(Me.tabSuggestions)
        Me.tabMain.Controls.Add(Me.tabRestockRequests)
        Me.tabMain.Controls.Add(Me.tabConfigs)

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "ReorderSuggestionsControl"
        Me.Size = New System.Drawing.Size(990, 560)
        CType(Me.dgvSuggestions, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dgvRestockRequests, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dgvConfigs, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlHeaderCard.ResumeLayout(False)
        Me.pnlHeaderCard.PerformLayout()
        Me.tlpHeader.ResumeLayout(False)
        Me.tlpHeader.PerformLayout()
        Me.flpActions.ResumeLayout(False)
        Me.flpActions.PerformLayout()
        Me.tabMain.ResumeLayout(False)
        Me.tabSuggestions.ResumeLayout(False)
        Me.tabRestockRequests.ResumeLayout(False)
        Me.tabConfigs.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
