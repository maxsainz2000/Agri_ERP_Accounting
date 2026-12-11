<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ChartOfAccountsDialog
    Inherits System.Windows.Forms.Form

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
    Friend WithEvents tlpHeader As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents txtSearch As System.Windows.Forms.TextBox
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvAccounts As System.Windows.Forms.DataGridView
    Friend WithEvents pnlEditorCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpEditor As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents txtCode As System.Windows.Forms.TextBox
    Friend WithEvents txtName As System.Windows.Forms.TextBox
    Friend WithEvents cboType As System.Windows.Forms.ComboBox
    Friend WithEvents cboNormal As System.Windows.Forms.ComboBox
    Friend WithEvents cboCf As System.Windows.Forms.ComboBox
    Friend WithEvents chkManual As System.Windows.Forms.CheckBox
    Friend WithEvents btnSaveAccount As System.Windows.Forms.Button
    Friend WithEvents btnDeactivate As System.Windows.Forms.Button
    Friend WithEvents btnNewAccount As System.Windows.Forms.Button
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnClose As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.txtSearch = New System.Windows.Forms.TextBox()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvAccounts = New System.Windows.Forms.DataGridView()
        Me.pnlEditorCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpEditor = New System.Windows.Forms.TableLayoutPanel()
        Me.txtCode = New System.Windows.Forms.TextBox()
        Me.txtName = New System.Windows.Forms.TextBox()
        Me.cboType = New System.Windows.Forms.ComboBox()
        Me.cboNormal = New System.Windows.Forms.ComboBox()
        Me.cboCf = New System.Windows.Forms.ComboBox()
        Me.chkManual = New System.Windows.Forms.CheckBox()
        Me.btnSaveAccount = New System.Windows.Forms.Button()
        Me.btnDeactivate = New System.Windows.Forms.Button()
        Me.btnNewAccount = New System.Windows.Forms.Button()
        Me.lblError = New System.Windows.Forms.Label()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnClose = New System.Windows.Forms.Button()
        Me.tlpRoot.SuspendLayout()
        Me.tlpHeader.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        CType(Me.dgvAccounts, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pnlEditorCard.SuspendLayout()
        Me.tlpEditor.SuspendLayout()
        Me.flpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.Padding = New System.Windows.Forms.Padding(16)
        Me.tlpRoot.RowCount = 5
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.tlpHeader, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 1)
        Me.tlpRoot.Controls.Add(Me.pnlEditorCard, 0, 2)
        Me.tlpRoot.Controls.Add(Me.lblError, 0, 3)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 4)

        Me.tlpHeader.AutoSize = True
        Me.tlpHeader.ColumnCount = 2
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 240.0!))
        Me.tlpHeader.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpHeader.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpHeader.Name = "tlpHeader"
        Me.tlpHeader.RowCount = 1
        Me.tlpHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpHeader.Controls.Add(Me.txtSearch, 1, 0)

        Me.lblTitle.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblTitle.AutoSize = True
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Chart of Accounts (1010–6080)"

        Me.txtSearch.Dock = System.Windows.Forms.DockStyle.Fill
        Me.txtSearch.Name = "txtSearch"
        Me.txtSearch.PlaceholderText = "Filter by code or name..."

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvAccounts)

        Me.dgvAccounts.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvAccounts.Name = "dgvAccounts"

        Me.pnlEditorCard.AutoSize = True
        Me.pnlEditorCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlEditorCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.pnlEditorCard.Name = "pnlEditorCard"
        Me.pnlEditorCard.Controls.Add(Me.tlpEditor)

        Me.tlpEditor.AutoSize = True
        Me.tlpEditor.ColumnCount = 6
        Me.tlpEditor.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 95.0!))
        Me.tlpEditor.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpEditor.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 110.0!))
        Me.tlpEditor.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 95.0!))
        Me.tlpEditor.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 145.0!))
        Me.tlpEditor.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 126.0!))
        Me.tlpEditor.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpEditor.Name = "tlpEditor"
        Me.tlpEditor.RowCount = 2
        Me.tlpEditor.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpEditor.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpEditor.Controls.Add(Me.txtCode, 0, 0)
        Me.tlpEditor.Controls.Add(Me.txtName, 1, 0)
        Me.tlpEditor.Controls.Add(Me.cboType, 2, 0)
        Me.tlpEditor.Controls.Add(Me.cboNormal, 3, 0)
        Me.tlpEditor.Controls.Add(Me.cboCf, 4, 0)
        Me.tlpEditor.Controls.Add(Me.chkManual, 5, 0)
        Me.tlpEditor.Controls.Add(Me.btnNewAccount, 0, 1)
        Me.tlpEditor.Controls.Add(Me.btnSaveAccount, 4, 1)
        Me.tlpEditor.Controls.Add(Me.btnDeactivate, 5, 1)

        Me.txtCode.Dock = System.Windows.Forms.DockStyle.Fill
        Me.txtCode.Margin = New System.Windows.Forms.Padding(0, 2, 6, 6)
        Me.txtCode.Name = "txtCode"
        Me.txtCode.PlaceholderText = "Code"

        Me.txtName.Dock = System.Windows.Forms.DockStyle.Fill
        Me.txtName.Margin = New System.Windows.Forms.Padding(0, 2, 6, 6)
        Me.txtName.Name = "txtName"
        Me.txtName.PlaceholderText = "Account name..."

        Me.cboType.Dock = System.Windows.Forms.DockStyle.Fill
        Me.cboType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboType.Margin = New System.Windows.Forms.Padding(0, 2, 6, 6)
        Me.cboType.Name = "cboType"

        Me.cboNormal.Dock = System.Windows.Forms.DockStyle.Fill
        Me.cboNormal.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboNormal.Margin = New System.Windows.Forms.Padding(0, 2, 6, 6)
        Me.cboNormal.Name = "cboNormal"

        Me.cboCf.Dock = System.Windows.Forms.DockStyle.Fill
        Me.cboCf.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboCf.Margin = New System.Windows.Forms.Padding(0, 2, 6, 6)
        Me.cboCf.Name = "cboCf"

        Me.chkManual.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.chkManual.AutoSize = True
        Me.chkManual.Checked = True
        Me.chkManual.CheckState = System.Windows.Forms.CheckState.Checked
        Me.chkManual.Margin = New System.Windows.Forms.Padding(0, 2, 0, 6)
        Me.chkManual.Name = "chkManual"
        Me.chkManual.Padding = New System.Windows.Forms.Padding(0, 0, 10, 0)
        Me.chkManual.Text = "Manual JE"

        Me.btnNewAccount.AutoSize = True
        Me.btnNewAccount.Name = "btnNewAccount"
        Me.btnNewAccount.Text = "New"

        Me.btnSaveAccount.AutoSize = True
        Me.btnSaveAccount.Name = "btnSaveAccount"
        Me.btnSaveAccount.Text = "Save Account"

        Me.btnDeactivate.AutoSize = True
        Me.btnDeactivate.MinimumSize = New System.Drawing.Size(116, 30)
        Me.btnDeactivate.Name = "btnDeactivate"
        Me.btnDeactivate.Text = "Deactivate"

        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblError.Name = "lblError"
        Me.lblError.Visible = False

        Me.flpButtons.AutoSize = True
        Me.flpButtons.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.Controls.Add(Me.btnClose)

        Me.btnClose.AutoSize = True
        Me.btnClose.Name = "btnClose"
        Me.btnClose.Text = "Close"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnClose
        Me.ClientSize = New System.Drawing.Size(920, 560)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "ChartOfAccountsDialog"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Chart of Accounts"
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpHeader.ResumeLayout(False)
        Me.tlpHeader.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        CType(Me.dgvAccounts, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pnlEditorCard.ResumeLayout(False)
        Me.pnlEditorCard.PerformLayout()
        Me.tlpEditor.ResumeLayout(False)
        Me.tlpEditor.PerformLayout()
        Me.flpButtons.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
