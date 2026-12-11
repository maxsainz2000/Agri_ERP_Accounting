<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class CreditManagementControl
    Inherits System.Windows.Forms.UserControl

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing Then
                CancelPendingRefresh()
                If components IsNot Nothing Then
                    components.Dispose()
                End If
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    Private components As System.ComponentModel.IContainer
    Friend WithEvents tlpRoot As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents tblKpis As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlToolbar As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents pnlAgingStrip As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents lblAgingSummary As System.Windows.Forms.Label
    Friend WithEvents tlpToolbar As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpSearch As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents txtSearch As System.Windows.Forms.TextBox
    Friend WithEvents cboFilter As System.Windows.Forms.ComboBox
    Friend WithEvents btnSearch As System.Windows.Forms.Button
    Friend WithEvents btnNewAccount As System.Windows.Forms.Button
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvAccounts As System.Windows.Forms.DataGridView
    Friend WithEvents stateOverlay As Global.VISTA.Shared.UI.VistaStateOverlay
    Friend WithEvents pnlActions As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents flpActions As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnRecordPayment As System.Windows.Forms.Button
    Friend WithEvents btnHistory As System.Windows.Forms.Button
    Friend WithEvents btnEdit As System.Windows.Forms.Button
    Friend WithEvents btnArchive As System.Windows.Forms.Button
    Friend WithEvents btnExportTools As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.tblKpis = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlToolbar = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.pnlAgingStrip = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.lblAgingSummary = New System.Windows.Forms.Label()
        Me.tlpToolbar = New System.Windows.Forms.TableLayoutPanel()
        Me.flpSearch = New System.Windows.Forms.FlowLayoutPanel()
        Me.txtSearch = New System.Windows.Forms.TextBox()
        Me.cboFilter = New System.Windows.Forms.ComboBox()
        Me.btnSearch = New System.Windows.Forms.Button()
        Me.btnNewAccount = New System.Windows.Forms.Button()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvAccounts = New System.Windows.Forms.DataGridView()
        Me.stateOverlay = New Global.VISTA.Shared.UI.VistaStateOverlay()
        Me.pnlActions = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.flpActions = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnRecordPayment = New System.Windows.Forms.Button()
        Me.btnHistory = New System.Windows.Forms.Button()
        Me.btnEdit = New System.Windows.Forms.Button()
        Me.btnArchive = New System.Windows.Forms.Button()
        Me.btnExportTools = New System.Windows.Forms.Button()

        Me.tlpRoot.SuspendLayout()
        Me.pnlToolbar.SuspendLayout()
        Me.pnlAgingStrip.SuspendLayout()
        Me.tlpToolbar.SuspendLayout()
        Me.flpSearch.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        CType(Me.dgvAccounts, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pnlActions.SuspendLayout()
        Me.flpActions.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 5
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 106.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.tblKpis, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlToolbar, 0, 1)
        Me.tlpRoot.Controls.Add(Me.pnlAgingStrip, 0, 2)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 3)
        Me.tlpRoot.Controls.Add(Me.pnlActions, 0, 4)

        Me.tblKpis.ColumnCount = 3
        Me.tblKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33!))
        Me.tblKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33!))
        Me.tblKpis.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.34!))
        Me.tblKpis.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tblKpis.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tblKpis.Name = "tblKpis"
        Me.tblKpis.RowCount = 1
        Me.tblKpis.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))

        Me.pnlToolbar.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlToolbar.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlToolbar.Name = "pnlToolbar"
        Me.pnlToolbar.Size = New System.Drawing.Size(1016, 58)
        Me.pnlToolbar.Controls.Add(Me.tlpToolbar)

        Me.tlpToolbar.ColumnCount = 2
        Me.tlpToolbar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpToolbar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpToolbar.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpToolbar.Name = "tlpToolbar"
        Me.tlpToolbar.RowCount = 1
        Me.tlpToolbar.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpToolbar.Controls.Add(Me.flpSearch, 0, 0)
        Me.tlpToolbar.Controls.Add(Me.btnNewAccount, 1, 0)

        Me.flpSearch.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpSearch.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpSearch.Name = "flpSearch"
        Me.flpSearch.WrapContents = False
        Me.flpSearch.Controls.Add(Me.txtSearch)
        Me.flpSearch.Controls.Add(Me.cboFilter)
        Me.flpSearch.Controls.Add(Me.btnSearch)

        Me.txtSearch.Margin = New System.Windows.Forms.Padding(0, 4, 8, 0)
        Me.txtSearch.Name = "txtSearch"
        Me.txtSearch.PlaceholderText = "Search customer or phone..."
        Me.txtSearch.Size = New System.Drawing.Size(280, 24)

        Me.cboFilter.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboFilter.Margin = New System.Windows.Forms.Padding(0, 4, 8, 0)
        Me.cboFilter.Name = "cboFilter"
        Me.cboFilter.Size = New System.Drawing.Size(175, 24)

        Me.btnSearch.Margin = New System.Windows.Forms.Padding(0)
        Me.btnSearch.Name = "btnSearch"
        Me.btnSearch.Size = New System.Drawing.Size(92, 32)
        Me.btnSearch.Text = "Search"

        Me.btnNewAccount.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.btnNewAccount.Margin = New System.Windows.Forms.Padding(8, 1, 0, 0)
        Me.btnNewAccount.Name = "btnNewAccount"
        Me.btnNewAccount.Size = New System.Drawing.Size(152, 32)
        Me.btnNewAccount.Text = "+ New Account"

        Me.pnlAgingStrip.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlAgingStrip.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlAgingStrip.Name = "pnlAgingStrip"
        Me.pnlAgingStrip.Size = New System.Drawing.Size(1016, 36)
        Me.pnlAgingStrip.Controls.Add(Me.lblAgingSummary)

        Me.lblAgingSummary.AutoSize = True
        Me.lblAgingSummary.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lblAgingSummary.Name = "lblAgingSummary"
        Me.lblAgingSummary.Text = "AR Aging (PHT): 0-30d: ₱0.00  |  31-60d: ₱0.00  |  61-90d: ₱0.00  |  90+d: ₱0.00"
        Me.lblAgingSummary.TextAlign = System.Drawing.ContentAlignment.MiddleLeft

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.stateOverlay)
        Me.pnlGridCard.Controls.Add(Me.dgvAccounts)

        Me.dgvAccounts.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvAccounts.Name = "dgvAccounts"

        Me.stateOverlay.Dock = System.Windows.Forms.DockStyle.Fill
        Me.stateOverlay.Name = "stateOverlay"
        Me.stateOverlay.Visible = False

        Me.pnlActions.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pnlActions.Margin = New System.Windows.Forms.Padding(0, 8, 0, 0)
        Me.pnlActions.Name = "pnlActions"
        Me.pnlActions.Size = New System.Drawing.Size(1016, 54)
        Me.pnlActions.Controls.Add(Me.flpActions)

        Me.flpActions.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpActions.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpActions.Name = "flpActions"
        Me.flpActions.WrapContents = False
        Me.flpActions.Controls.Add(Me.btnRecordPayment)
        Me.flpActions.Controls.Add(Me.btnHistory)
        Me.flpActions.Controls.Add(Me.btnEdit)
        Me.flpActions.Controls.Add(Me.btnArchive)
        Me.flpActions.Controls.Add(Me.btnExportTools)

        Me.btnRecordPayment.Margin = New System.Windows.Forms.Padding(0, 1, 8, 0)
        Me.btnRecordPayment.Name = "btnRecordPayment"
        Me.btnRecordPayment.Size = New System.Drawing.Size(156, 32)
        Me.btnRecordPayment.Text = "Record Payment"

        Me.btnHistory.Margin = New System.Windows.Forms.Padding(0, 1, 8, 0)
        Me.btnHistory.Name = "btnHistory"
        Me.btnHistory.Size = New System.Drawing.Size(152, 32)
        Me.btnHistory.Text = "Account History"

        Me.btnEdit.Margin = New System.Windows.Forms.Padding(0, 1, 8, 0)
        Me.btnEdit.Name = "btnEdit"
        Me.btnEdit.Size = New System.Drawing.Size(96, 32)
        Me.btnEdit.Text = "Edit"

        Me.btnArchive.Margin = New System.Windows.Forms.Padding(0, 1, 8, 0)
        Me.btnArchive.Name = "btnArchive"
        Me.btnArchive.Size = New System.Drawing.Size(100, 32)
        Me.btnArchive.Text = "Archive"

        Me.btnExportTools.Margin = New System.Windows.Forms.Padding(0, 1, 0, 0)
        Me.btnExportTools.Name = "btnExportTools"
        Me.btnExportTools.Size = New System.Drawing.Size(156, 32)
        Me.btnExportTools.Text = "Export / Tools ▾"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.AutoScroll = True
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "CreditManagementControl"
        Me.Size = New System.Drawing.Size(1016, 560)
        Me.tlpRoot.ResumeLayout(False)
        Me.pnlToolbar.ResumeLayout(False)
        Me.pnlAgingStrip.ResumeLayout(False)
        Me.pnlAgingStrip.PerformLayout()
        Me.tlpToolbar.ResumeLayout(False)
        Me.flpSearch.ResumeLayout(False)
        Me.flpSearch.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        CType(Me.dgvAccounts, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pnlActions.ResumeLayout(False)
        Me.flpActions.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
