<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class PurchaseOrderListControl
    Inherits System.Windows.Forms.UserControl

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing Then
                DisposeSearchTimer()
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
    Friend WithEvents pnlToolbarCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpToolbar As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpFilters As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblStatusFilter As System.Windows.Forms.Label
    Friend WithEvents cboStatus As System.Windows.Forms.ComboBox
    Friend WithEvents lblSupplierFilter As System.Windows.Forms.Label
    Friend WithEvents cboSupplier As System.Windows.Forms.ComboBox
    Friend WithEvents lblSearchFilter As System.Windows.Forms.Label
    Friend WithEvents txtSearch As System.Windows.Forms.TextBox
    Friend WithEvents tlpActions As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpPrimaryActions As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents flpDangerActions As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnNew As System.Windows.Forms.Button
    Friend WithEvents btnEdit As System.Windows.Forms.Button
    Friend WithEvents btnSubmit As System.Windows.Forms.Button
    Friend WithEvents btnVerify As System.Windows.Forms.Button
    Friend WithEvents btnClosePo As System.Windows.Forms.Button
    Friend WithEvents btnCancelPo As System.Windows.Forms.Button
    Friend WithEvents btnReturnToSupplier As System.Windows.Forms.Button
    Friend WithEvents btnDelete As System.Windows.Forms.Button
    Friend WithEvents btnExportTools As System.Windows.Forms.Button
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvOrders As System.Windows.Forms.DataGridView
    Friend WithEvents stateOverlay As Global.VISTA.Shared.UI.VistaStateOverlay

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlToolbarCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpToolbar = New System.Windows.Forms.TableLayoutPanel()
        Me.flpFilters = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblStatusFilter = New System.Windows.Forms.Label()
        Me.cboStatus = New System.Windows.Forms.ComboBox()
        Me.lblSupplierFilter = New System.Windows.Forms.Label()
        Me.cboSupplier = New System.Windows.Forms.ComboBox()
        Me.lblSearchFilter = New System.Windows.Forms.Label()
        Me.txtSearch = New System.Windows.Forms.TextBox()
        Me.tlpActions = New System.Windows.Forms.TableLayoutPanel()
        Me.flpPrimaryActions = New System.Windows.Forms.FlowLayoutPanel()
        Me.flpDangerActions = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnNew = New System.Windows.Forms.Button()
        Me.btnEdit = New System.Windows.Forms.Button()
        Me.btnSubmit = New System.Windows.Forms.Button()
        Me.btnVerify = New System.Windows.Forms.Button()
        Me.btnClosePo = New System.Windows.Forms.Button()
        Me.btnCancelPo = New System.Windows.Forms.Button()
        Me.btnReturnToSupplier = New System.Windows.Forms.Button()
        Me.btnDelete = New System.Windows.Forms.Button()
        Me.btnExportTools = New System.Windows.Forms.Button()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvOrders = New System.Windows.Forms.DataGridView()
        Me.stateOverlay = New Global.VISTA.Shared.UI.VistaStateOverlay()
        CType(Me.dgvOrders, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.pnlToolbarCard.SuspendLayout()
        Me.tlpToolbar.SuspendLayout()
        Me.flpFilters.SuspendLayout()
        Me.tlpActions.SuspendLayout()
        Me.flpPrimaryActions.SuspendLayout()
        Me.flpDangerActions.SuspendLayout()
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
        Me.pnlToolbarCard.Controls.Add(Me.tlpToolbar)

        Me.tlpToolbar.AutoSize = True
        Me.tlpToolbar.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpToolbar.ColumnCount = 1
        Me.tlpToolbar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpToolbar.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpToolbar.Margin = New System.Windows.Forms.Padding(0)
        Me.tlpToolbar.Name = "tlpToolbar"
        Me.tlpToolbar.RowCount = 2
        Me.tlpToolbar.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpToolbar.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpToolbar.Controls.Add(Me.flpFilters, 0, 0)
        Me.tlpToolbar.Controls.Add(Me.tlpActions, 0, 1)

        Me.flpFilters.AutoSize = True
        Me.flpFilters.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpFilters.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpFilters.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpFilters.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.flpFilters.Name = "flpFilters"
        Me.flpFilters.WrapContents = False

        Me.lblStatusFilter.AutoSize = True
        Me.lblStatusFilter.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblStatusFilter.Name = "lblStatusFilter"
        Me.lblStatusFilter.Text = "Status:"

        Me.cboStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboStatus.Margin = New System.Windows.Forms.Padding(0, 3, 10, 3)
        Me.cboStatus.Name = "cboStatus"
        Me.cboStatus.Width = 96

        Me.lblSupplierFilter.AutoSize = True
        Me.lblSupplierFilter.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblSupplierFilter.Name = "lblSupplierFilter"
        Me.lblSupplierFilter.Text = "Supplier:"

        Me.cboSupplier.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboSupplier.Margin = New System.Windows.Forms.Padding(0, 3, 10, 3)
        Me.cboSupplier.Name = "cboSupplier"
        Me.cboSupplier.Width = 150

        Me.lblSearchFilter.AutoSize = True
        Me.lblSearchFilter.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblSearchFilter.Name = "lblSearchFilter"
        Me.lblSearchFilter.Text = "Search:"

        Me.txtSearch.Margin = New System.Windows.Forms.Padding(0, 3, 0, 3)
        Me.txtSearch.Name = "txtSearch"
        Me.txtSearch.PlaceholderText = "Search PO..."
        Me.txtSearch.Width = 240

        Me.flpFilters.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.lblStatusFilter, Me.cboStatus, Me.lblSupplierFilter, Me.cboSupplier, Me.lblSearchFilter, Me.txtSearch
        })

        Me.tlpActions.AutoSize = True
        Me.tlpActions.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpActions.ColumnCount = 3
        Me.tlpActions.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpActions.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpActions.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpActions.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpActions.Margin = New System.Windows.Forms.Padding(0)
        Me.tlpActions.Name = "tlpActions"
        Me.tlpActions.RowCount = 1
        Me.tlpActions.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpActions.Controls.Add(Me.flpPrimaryActions, 0, 0)
        Me.tlpActions.Controls.Add(Me.flpDangerActions, 2, 0)

        Me.flpPrimaryActions.AutoSize = True
        Me.flpPrimaryActions.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpPrimaryActions.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpPrimaryActions.Margin = New System.Windows.Forms.Padding(0)
        Me.flpPrimaryActions.Name = "flpPrimaryActions"
        Me.flpPrimaryActions.WrapContents = False

        Me.flpDangerActions.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.flpDangerActions.AutoSize = True
        Me.flpDangerActions.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpDangerActions.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpDangerActions.Margin = New System.Windows.Forms.Padding(0)
        Me.flpDangerActions.Name = "flpDangerActions"
        Me.flpDangerActions.WrapContents = False

        Me.btnNew.AutoSize = True
        Me.btnNew.Margin = New System.Windows.Forms.Padding(0, 0, 2, 0)
        Me.btnNew.Name = "btnNew"
        Me.btnNew.Text = "New PO"

        Me.btnEdit.AutoSize = True
        Me.btnEdit.Margin = New System.Windows.Forms.Padding(0, 0, 2, 0)
        Me.btnEdit.Name = "btnEdit"
        Me.btnEdit.Text = "Edit"

        Me.btnSubmit.AutoSize = True
        Me.btnSubmit.Margin = New System.Windows.Forms.Padding(0, 0, 2, 0)
        Me.btnSubmit.Name = "btnSubmit"
        Me.btnSubmit.Text = "Submit"

        Me.btnVerify.AutoSize = True
        Me.btnVerify.Margin = New System.Windows.Forms.Padding(0, 0, 2, 0)
        Me.btnVerify.Name = "btnVerify"
        Me.btnVerify.Text = "Verify"

        Me.btnClosePo.AutoSize = True
        Me.btnClosePo.Margin = New System.Windows.Forms.Padding(0, 0, 2, 0)
        Me.btnClosePo.Name = "btnClosePo"
        Me.btnClosePo.Text = "Close"

        Me.btnCancelPo.AutoSize = True
        Me.btnCancelPo.Margin = New System.Windows.Forms.Padding(0, 0, 2, 0)
        Me.btnCancelPo.Name = "btnCancelPo"
        Me.btnCancelPo.Text = "Cancel"

        Me.btnReturnToSupplier.AutoSize = True
        Me.btnReturnToSupplier.Margin = New System.Windows.Forms.Padding(0, 0, 2, 0)
        Me.btnReturnToSupplier.Name = "btnReturnToSupplier"
        Me.btnReturnToSupplier.Text = "Return"

        Me.btnDelete.AutoSize = True
        Me.btnDelete.Margin = New System.Windows.Forms.Padding(0, 0, 2, 0)
        Me.btnDelete.Name = "btnDelete"
        Me.btnDelete.Text = "Delete"

        Me.btnExportTools.AutoSize = True
        Me.btnExportTools.Margin = New System.Windows.Forms.Padding(0)
        Me.btnExportTools.Name = "btnExportTools"
        Me.btnExportTools.Text = "Tools ▾"

        Me.flpPrimaryActions.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.btnNew, Me.btnEdit, Me.btnSubmit, Me.btnVerify, Me.btnClosePo, Me.btnReturnToSupplier, Me.btnExportTools
        })
        Me.flpDangerActions.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.btnCancelPo, Me.btnDelete
        })

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvOrders)
        Me.pnlGridCard.Controls.Add(Me.stateOverlay)

        Me.dgvOrders.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvOrders.Name = "dgvOrders"

        Me.stateOverlay.Dock = System.Windows.Forms.DockStyle.Fill
        Me.stateOverlay.Name = "stateOverlay"
        Me.stateOverlay.Visible = False

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "PurchaseOrderListControl"
        Me.Size = New System.Drawing.Size(990, 560)
        CType(Me.dgvOrders, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlToolbarCard.ResumeLayout(False)
        Me.pnlToolbarCard.PerformLayout()
        Me.tlpToolbar.ResumeLayout(False)
        Me.tlpToolbar.PerformLayout()
        Me.flpFilters.ResumeLayout(False)
        Me.flpFilters.PerformLayout()
        Me.tlpActions.ResumeLayout(False)
        Me.tlpActions.PerformLayout()
        Me.flpPrimaryActions.ResumeLayout(False)
        Me.flpPrimaryActions.PerformLayout()
        Me.flpDangerActions.ResumeLayout(False)
        Me.flpDangerActions.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
