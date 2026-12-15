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
    Friend WithEvents flpToolbar As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents cboStatus As System.Windows.Forms.ComboBox
    Friend WithEvents cboSupplier As System.Windows.Forms.ComboBox
    Friend WithEvents txtSearch As System.Windows.Forms.TextBox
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
        Me.flpToolbar = New System.Windows.Forms.FlowLayoutPanel()
        Me.cboStatus = New System.Windows.Forms.ComboBox()
        Me.cboSupplier = New System.Windows.Forms.ComboBox()
        Me.txtSearch = New System.Windows.Forms.TextBox()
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

        Me.cboStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboStatus.Margin = New System.Windows.Forms.Padding(0, 3, 3, 3)
        Me.cboStatus.Name = "cboStatus"
        Me.cboStatus.Width = 74

        Me.cboSupplier.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboSupplier.Margin = New System.Windows.Forms.Padding(0, 3, 3, 3)
        Me.cboSupplier.Name = "cboSupplier"
        Me.cboSupplier.Width = 120

        Me.txtSearch.Margin = New System.Windows.Forms.Padding(0, 3, 4, 3)
        Me.txtSearch.Name = "txtSearch"
        Me.txtSearch.PlaceholderText = "Search PO..."
        Me.txtSearch.Width = 78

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

        Me.flpToolbar.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.cboStatus, Me.cboSupplier, Me.txtSearch, Me.btnNew, Me.btnEdit, Me.btnSubmit,
            Me.btnVerify, Me.btnClosePo, Me.btnCancelPo, Me.btnReturnToSupplier, Me.btnDelete, Me.btnExportTools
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
        Me.flpToolbar.ResumeLayout(False)
        Me.flpToolbar.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
