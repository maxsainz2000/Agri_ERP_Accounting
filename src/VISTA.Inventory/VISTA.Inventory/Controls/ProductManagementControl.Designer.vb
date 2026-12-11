<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ProductManagementControl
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
    Friend WithEvents tblRoot As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlToolbarCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tblToolbar As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlFilters As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblSearch As System.Windows.Forms.Label
    Friend WithEvents txtSearch As System.Windows.Forms.TextBox
    Friend WithEvents lblCategory As System.Windows.Forms.Label
    Friend WithEvents cboCategory As System.Windows.Forms.ComboBox
    Friend WithEvents chkShowArchived As System.Windows.Forms.CheckBox
    Friend WithEvents pnlActions As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnAdd As System.Windows.Forms.Button
    Friend WithEvents btnEdit As System.Windows.Forms.Button
    Friend WithEvents btnArchiveRestore As System.Windows.Forms.Button
    Friend WithEvents btnCategories As System.Windows.Forms.Button
    Friend WithEvents btnPriceHistory As System.Windows.Forms.Button
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvProducts As System.Windows.Forms.DataGridView
    Friend WithEvents stateOverlay As Global.VISTA.Shared.UI.VistaStateOverlay

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tblRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlToolbarCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tblToolbar = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlFilters = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblSearch = New System.Windows.Forms.Label()
        Me.txtSearch = New System.Windows.Forms.TextBox()
        Me.lblCategory = New System.Windows.Forms.Label()
        Me.cboCategory = New System.Windows.Forms.ComboBox()
        Me.chkShowArchived = New System.Windows.Forms.CheckBox()
        Me.pnlActions = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnAdd = New System.Windows.Forms.Button()
        Me.btnEdit = New System.Windows.Forms.Button()
        Me.btnArchiveRestore = New System.Windows.Forms.Button()
        Me.btnCategories = New System.Windows.Forms.Button()
        Me.btnPriceHistory = New System.Windows.Forms.Button()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvProducts = New System.Windows.Forms.DataGridView()
        Me.stateOverlay = New Global.VISTA.Shared.UI.VistaStateOverlay()
        CType(Me.dgvProducts, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tblRoot.SuspendLayout()
        Me.pnlToolbarCard.SuspendLayout()
        Me.tblToolbar.SuspendLayout()
        Me.pnlFilters.SuspendLayout()
        Me.pnlActions.SuspendLayout()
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
        Me.pnlToolbarCard.Controls.Add(Me.tblToolbar)

        Me.tblToolbar.AutoSize = True
        Me.tblToolbar.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tblToolbar.ColumnCount = 1
        Me.tblToolbar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tblToolbar.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tblToolbar.Name = "tblToolbar"
        Me.tblToolbar.RowCount = 2
        Me.tblToolbar.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tblToolbar.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tblToolbar.Controls.Add(Me.pnlFilters, 0, 0)
        Me.tblToolbar.Controls.Add(Me.pnlActions, 0, 1)

        Me.pnlFilters.AutoSize = True
        Me.pnlFilters.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlFilters.Name = "pnlFilters"
        Me.pnlFilters.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlFilters.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.pnlFilters.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.pnlFilters.WrapContents = False
        Me.pnlFilters.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.lblSearch, Me.txtSearch, Me.lblCategory, Me.cboCategory, Me.chkShowArchived
        })

        Me.lblSearch.Name = "lblSearch"
        Me.lblSearch.AutoSize = True
        Me.lblSearch.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblSearch.Text = "Search:"

        Me.txtSearch.Name = "txtSearch"
        Me.txtSearch.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.txtSearch.PlaceholderText = "Search SKU or product name..."
        Me.txtSearch.Size = New System.Drawing.Size(220, 24)

        Me.lblCategory.Name = "lblCategory"
        Me.lblCategory.AutoSize = True
        Me.lblCategory.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblCategory.Text = "Category:"

        Me.cboCategory.Name = "cboCategory"
        Me.cboCategory.Margin = New System.Windows.Forms.Padding(0, 3, 14, 3)
        Me.cboCategory.Size = New System.Drawing.Size(200, 24)
        Me.cboCategory.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList

        Me.chkShowArchived.Name = "chkShowArchived"
        Me.chkShowArchived.AutoSize = True
        Me.chkShowArchived.Margin = New System.Windows.Forms.Padding(0, 5, 0, 3)
        Me.chkShowArchived.Padding = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.chkShowArchived.Text = "Show Archived"

        Me.pnlActions.AutoSize = True
        Me.pnlActions.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlActions.Name = "pnlActions"
        Me.pnlActions.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlActions.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.pnlActions.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlActions.WrapContents = False
        Me.pnlActions.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.btnAdd, Me.btnEdit, Me.btnArchiveRestore, Me.btnCategories, Me.btnPriceHistory, Me.btnRefresh
        })

        Me.btnAdd.Name = "btnAdd"
        Me.btnAdd.AutoSize = True
        Me.btnAdd.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnAdd.Text = "Add Product"

        Me.btnEdit.Name = "btnEdit"
        Me.btnEdit.AutoSize = True
        Me.btnEdit.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnEdit.Text = "Edit Product"

        Me.btnArchiveRestore.Name = "btnArchiveRestore"
        Me.btnArchiveRestore.AutoSize = True
        Me.btnArchiveRestore.Margin = New System.Windows.Forms.Padding(0, 0, 14, 0)
        Me.btnArchiveRestore.Text = "Archive"

        Me.btnCategories.Name = "btnCategories"
        Me.btnCategories.AutoSize = True
        Me.btnCategories.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnCategories.Text = "Categories"

        Me.btnPriceHistory.Name = "btnPriceHistory"
        Me.btnPriceHistory.AutoSize = True
        Me.btnPriceHistory.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnPriceHistory.Text = "Price History"

        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.AutoSize = True
        Me.btnRefresh.Margin = New System.Windows.Forms.Padding(0)
        Me.btnRefresh.Text = "Refresh"

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvProducts)
        Me.pnlGridCard.Controls.Add(Me.stateOverlay)

        Me.dgvProducts.Name = "dgvProducts"
        Me.dgvProducts.Dock = System.Windows.Forms.DockStyle.Fill

        Me.stateOverlay.Name = "stateOverlay"
        Me.stateOverlay.Dock = System.Windows.Forms.DockStyle.Fill
        Me.stateOverlay.Visible = False

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Name = "ProductManagementControl"
        Me.Size = New System.Drawing.Size(990, 560)
        Me.Controls.Add(Me.tblRoot)
        CType(Me.dgvProducts, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tblRoot.ResumeLayout(False)
        Me.tblRoot.PerformLayout()
        Me.pnlToolbarCard.ResumeLayout(False)
        Me.pnlToolbarCard.PerformLayout()
        Me.tblToolbar.ResumeLayout(False)
        Me.tblToolbar.PerformLayout()
        Me.pnlFilters.ResumeLayout(False)
        Me.pnlFilters.PerformLayout()
        Me.pnlActions.ResumeLayout(False)
        Me.pnlActions.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
