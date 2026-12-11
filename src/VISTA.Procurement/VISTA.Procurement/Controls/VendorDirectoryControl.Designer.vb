<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class VendorDirectoryControl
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
    Friend WithEvents pnlToolbarCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents flpToolbar As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents txtSearch As System.Windows.Forms.TextBox
    Friend WithEvents chkShowArchived As System.Windows.Forms.CheckBox
    Friend WithEvents btnAdd As System.Windows.Forms.Button
    Friend WithEvents btnEdit As System.Windows.Forms.Button
    Friend WithEvents btnDelete As System.Windows.Forms.Button
    Friend WithEvents btnRestore As System.Windows.Forms.Button
    Friend WithEvents btnRefresh As System.Windows.Forms.Button
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvVendors As System.Windows.Forms.DataGridView
    Friend WithEvents stateOverlay As Global.VISTA.Shared.UI.VistaStateOverlay

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlToolbarCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.flpToolbar = New System.Windows.Forms.FlowLayoutPanel()
        Me.txtSearch = New System.Windows.Forms.TextBox()
        Me.chkShowArchived = New System.Windows.Forms.CheckBox()
        Me.btnAdd = New System.Windows.Forms.Button()
        Me.btnEdit = New System.Windows.Forms.Button()
        Me.btnDelete = New System.Windows.Forms.Button()
        Me.btnRestore = New System.Windows.Forms.Button()
        Me.btnRefresh = New System.Windows.Forms.Button()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvVendors = New System.Windows.Forms.DataGridView()
        Me.stateOverlay = New Global.VISTA.Shared.UI.VistaStateOverlay()
        CType(Me.dgvVendors, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.pnlToolbarCard.SuspendLayout()
        Me.flpToolbar.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 2
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Controls.Add(Me.pnlToolbarCard, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 1)

        Me.pnlToolbarCard.AutoSize = True
        Me.pnlToolbarCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlToolbarCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlToolbarCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlToolbarCard.Name = "pnlToolbarCard"
        Me.pnlToolbarCard.Controls.Add(Me.flpToolbar)

        Me.flpToolbar.AutoSize = True
        Me.flpToolbar.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpToolbar.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpToolbar.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpToolbar.Name = "flpToolbar"
        Me.flpToolbar.WrapContents = False

        Me.txtSearch.Margin = New System.Windows.Forms.Padding(0, 3, 8, 3)
        Me.txtSearch.Name = "txtSearch"
        Me.txtSearch.PlaceholderText = "Search vendor name, phone, email..."
        Me.txtSearch.Width = 220

        Me.chkShowArchived.AutoSize = True
        Me.chkShowArchived.Margin = New System.Windows.Forms.Padding(0, 5, 8, 5)
        Me.chkShowArchived.Name = "chkShowArchived"
        Me.chkShowArchived.Padding = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.chkShowArchived.Text = "Show Archived"

        Me.btnAdd.AutoSize = True
        Me.btnAdd.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnAdd.Name = "btnAdd"
        Me.btnAdd.Text = "Add Vendor"

        Me.btnEdit.AutoSize = True
        Me.btnEdit.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnEdit.Name = "btnEdit"
        Me.btnEdit.Text = "Edit"

        Me.btnDelete.AutoSize = True
        Me.btnDelete.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnDelete.Name = "btnDelete"
        Me.btnDelete.Text = "Archive"

        Me.btnRestore.AutoSize = True
        Me.btnRestore.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnRestore.Name = "btnRestore"
        Me.btnRestore.Text = "Restore"

        Me.btnRefresh.AutoSize = True
        Me.btnRefresh.Margin = New System.Windows.Forms.Padding(0)
        Me.btnRefresh.Name = "btnRefresh"
        Me.btnRefresh.Text = "Refresh"

        Me.flpToolbar.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.txtSearch, Me.chkShowArchived, Me.btnAdd, Me.btnEdit, Me.btnDelete, Me.btnRestore, Me.btnRefresh
        })

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvVendors)
        Me.pnlGridCard.Controls.Add(Me.stateOverlay)

        Me.dgvVendors.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvVendors.Name = "dgvVendors"

        Me.stateOverlay.Dock = System.Windows.Forms.DockStyle.Fill
        Me.stateOverlay.Name = "stateOverlay"
        Me.stateOverlay.Visible = False

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "VendorDirectoryControl"
        Me.Size = New System.Drawing.Size(990, 560)
        CType(Me.dgvVendors, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlToolbarCard.ResumeLayout(False)
        Me.pnlToolbarCard.PerformLayout()
        Me.flpToolbar.ResumeLayout(False)
        Me.flpToolbar.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
