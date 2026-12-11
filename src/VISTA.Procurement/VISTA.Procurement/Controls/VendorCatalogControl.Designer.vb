<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class VendorCatalogControl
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
    Friend WithEvents splitMain As System.Windows.Forms.SplitContainer
    Friend WithEvents pnlLeftCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpLeft As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblVendorsHeading As System.Windows.Forms.Label
    Friend WithEvents lstVendors As System.Windows.Forms.ListBox
    Friend WithEvents pnlRightCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpRight As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents tlpRightHeader As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblCatalogHeading As System.Windows.Forms.Label
    Friend WithEvents flpRightActions As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents chkShowArchived As System.Windows.Forms.CheckBox
    Friend WithEvents btnAddProduct As System.Windows.Forms.Button
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents dgvCatalog As System.Windows.Forms.DataGridView

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.splitMain = New System.Windows.Forms.SplitContainer()
        Me.pnlLeftCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpLeft = New System.Windows.Forms.TableLayoutPanel()
        Me.lblVendorsHeading = New System.Windows.Forms.Label()
        Me.lstVendors = New System.Windows.Forms.ListBox()
        Me.pnlRightCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpRight = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpRightHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.lblCatalogHeading = New System.Windows.Forms.Label()
        Me.flpRightActions = New System.Windows.Forms.FlowLayoutPanel()
        Me.chkShowArchived = New System.Windows.Forms.CheckBox()
        Me.btnAddProduct = New System.Windows.Forms.Button()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.dgvCatalog = New System.Windows.Forms.DataGridView()
        CType(Me.splitMain, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.splitMain.Panel1.SuspendLayout()
        Me.splitMain.Panel2.SuspendLayout()
        Me.splitMain.SuspendLayout()
        Me.pnlLeftCard.SuspendLayout()
        Me.tlpLeft.SuspendLayout()
        Me.pnlRightCard.SuspendLayout()
        Me.tlpRight.SuspendLayout()
        Me.tlpRightHeader.SuspendLayout()
        Me.flpRightActions.SuspendLayout()
        CType(Me.dgvCatalog, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()

        Me.splitMain.Size = New System.Drawing.Size(990, 560)
        Me.splitMain.Dock = System.Windows.Forms.DockStyle.Fill
        Me.splitMain.FixedPanel = System.Windows.Forms.FixedPanel.Panel1
        Me.splitMain.Name = "splitMain"
        Me.splitMain.SplitterDistance = 230
        Me.splitMain.SplitterWidth = 8

        Me.pnlLeftCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlLeftCard.Name = "pnlLeftCard"
        Me.pnlLeftCard.Controls.Add(Me.tlpLeft)

        Me.tlpLeft.ColumnCount = 1
        Me.tlpLeft.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpLeft.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpLeft.Name = "tlpLeft"
        Me.tlpLeft.RowCount = 2
        Me.tlpLeft.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpLeft.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpLeft.Controls.Add(Me.lblVendorsHeading, 0, 0)
        Me.tlpLeft.Controls.Add(Me.lstVendors, 0, 1)

        Me.lblVendorsHeading.AutoSize = True
        Me.lblVendorsHeading.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblVendorsHeading.Name = "lblVendorsHeading"
        Me.lblVendorsHeading.Text = "Active Vendors"

        Me.lstVendors.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.lstVendors.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lstVendors.Margin = New System.Windows.Forms.Padding(0)
        Me.lstVendors.Name = "lstVendors"

        Me.splitMain.Panel1.Controls.Add(Me.pnlLeftCard)

        Me.pnlRightCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlRightCard.Name = "pnlRightCard"
        Me.pnlRightCard.Controls.Add(Me.tlpRight)

        Me.tlpRight.ColumnCount = 1
        Me.tlpRight.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRight.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRight.Name = "tlpRight"
        Me.tlpRight.RowCount = 2
        Me.tlpRight.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRight.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRight.Controls.Add(Me.tlpRightHeader, 0, 0)
        Me.tlpRight.Controls.Add(Me.dgvCatalog, 0, 1)

        Me.tlpRightHeader.AutoSize = True
        Me.tlpRightHeader.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpRightHeader.ColumnCount = 2
        Me.tlpRightHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRightHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRightHeader.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpRightHeader.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.tlpRightHeader.Name = "tlpRightHeader"
        Me.tlpRightHeader.RowCount = 1
        Me.tlpRightHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRightHeader.Controls.Add(Me.lblCatalogHeading, 0, 0)
        Me.tlpRightHeader.Controls.Add(Me.flpRightActions, 1, 0)

        Me.lblCatalogHeading.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblCatalogHeading.AutoSize = True
        Me.lblCatalogHeading.Name = "lblCatalogHeading"
        Me.lblCatalogHeading.Text = "Vendor Catalog"

        Me.flpRightActions.AutoSize = True
        Me.flpRightActions.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpRightActions.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpRightActions.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpRightActions.Margin = New System.Windows.Forms.Padding(0)
        Me.flpRightActions.Name = "flpRightActions"
        Me.flpRightActions.WrapContents = False
        Me.flpRightActions.Controls.Add(Me.chkShowArchived)
        Me.flpRightActions.Controls.Add(Me.btnAddProduct)
        Me.flpRightActions.Controls.Add(Me.btnRefresh)

        Me.chkShowArchived.AutoSize = True
        Me.chkShowArchived.Margin = New System.Windows.Forms.Padding(0, 5, 8, 5)
        Me.chkShowArchived.Name = "chkShowArchived"
        Me.chkShowArchived.Padding = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.chkShowArchived.Text = "Show Archived"

        Me.btnAddProduct.AutoSize = True
        Me.btnAddProduct.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnAddProduct.Name = "btnAddProduct"
        Me.btnAddProduct.Text = "+ Add Product"

        Me.btnRefresh.AutoSize = True
        Me.btnRefresh.Margin = New System.Windows.Forms.Padding(0)
        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.Text = "Refresh"

        Me.dgvCatalog.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvCatalog.Margin = New System.Windows.Forms.Padding(0)
        Me.dgvCatalog.Name = "dgvCatalog"

        Me.splitMain.Panel2.Controls.Add(Me.pnlRightCard)

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.splitMain)
        Me.Name = "VendorCatalogControl"
        Me.Size = New System.Drawing.Size(990, 560)
        Me.splitMain.Panel1.ResumeLayout(False)
        Me.splitMain.Panel2.ResumeLayout(False)
        CType(Me.splitMain, System.ComponentModel.ISupportInitialize).EndInit()
        Me.splitMain.ResumeLayout(False)
        Me.pnlLeftCard.ResumeLayout(False)
        Me.tlpLeft.ResumeLayout(False)
        Me.tlpLeft.PerformLayout()
        Me.pnlRightCard.ResumeLayout(False)
        Me.tlpRight.ResumeLayout(False)
        Me.tlpRight.PerformLayout()
        Me.tlpRightHeader.ResumeLayout(False)
        Me.tlpRightHeader.PerformLayout()
        Me.flpRightActions.ResumeLayout(False)
        Me.flpRightActions.PerformLayout()
        CType(Me.dgvCatalog, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
    End Sub
End Class
