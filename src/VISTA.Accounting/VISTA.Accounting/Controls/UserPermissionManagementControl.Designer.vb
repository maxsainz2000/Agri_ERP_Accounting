<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class UserPermissionManagementControl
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
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents tabMain As System.Windows.Forms.TabControl
    Friend WithEvents tabUsers As System.Windows.Forms.TabPage
    Friend WithEvents tlpUsers As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpUserActions As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnNewUser As System.Windows.Forms.Button
    Friend WithEvents btnEditUser As System.Windows.Forms.Button
    Friend WithEvents btnUnlock As System.Windows.Forms.Button
    Friend WithEvents btnResetPassword As System.Windows.Forms.Button
    Friend WithEvents dgvUsers As System.Windows.Forms.DataGridView
    Friend WithEvents tabPermissions As System.Windows.Forms.TabPage
    Friend WithEvents tlpPermissions As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents tlpPermToolbar As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpRoleFilter As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblRole As System.Windows.Forms.Label
    Friend WithEvents cmbRole As System.Windows.Forms.ComboBox
    Friend WithEvents btnSavePermissions As System.Windows.Forms.Button
    Friend WithEvents dgvPermissions As System.Windows.Forms.DataGridView

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.tabMain = New System.Windows.Forms.TabControl()
        Me.tabUsers = New System.Windows.Forms.TabPage()
        Me.tlpUsers = New System.Windows.Forms.TableLayoutPanel()
        Me.flpUserActions = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnNewUser = New System.Windows.Forms.Button()
        Me.btnEditUser = New System.Windows.Forms.Button()
        Me.btnUnlock = New System.Windows.Forms.Button()
        Me.btnResetPassword = New System.Windows.Forms.Button()
        Me.dgvUsers = New System.Windows.Forms.DataGridView()
        Me.tabPermissions = New System.Windows.Forms.TabPage()
        Me.tlpPermissions = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpPermToolbar = New System.Windows.Forms.TableLayoutPanel()
        Me.flpRoleFilter = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblRole = New System.Windows.Forms.Label()
        Me.cmbRole = New System.Windows.Forms.ComboBox()
        Me.btnSavePermissions = New System.Windows.Forms.Button()
        Me.dgvPermissions = New System.Windows.Forms.DataGridView()
        Me.tlpRoot.SuspendLayout()
        Me.tabMain.SuspendLayout()
        Me.tabUsers.SuspendLayout()
        Me.tlpUsers.SuspendLayout()
        Me.flpUserActions.SuspendLayout()
        CType(Me.dgvUsers, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tabPermissions.SuspendLayout()
        Me.tlpPermissions.SuspendLayout()
        Me.tlpPermToolbar.SuspendLayout()
        Me.flpRoleFilter.SuspendLayout()
        CType(Me.dgvPermissions, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 2
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.tabMain, 0, 1)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.UseMnemonic = False
        Me.lblTitle.Text = "User Accounts & Role Permissions"

        Me.tabMain.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tabMain.Margin = New System.Windows.Forms.Padding(0)
        Me.tabMain.Name = "tabMain"
        Me.tabMain.Padding = New System.Drawing.Point(12, 4)
        Me.tabMain.Controls.Add(Me.tabUsers)
        Me.tabMain.Controls.Add(Me.tabPermissions)

        Me.tabUsers.Name = "tabUsers"
        Me.tabUsers.Padding = New System.Windows.Forms.Padding(6)
        Me.tabUsers.Text = "Users"
        Me.tabUsers.Controls.Add(Me.tlpUsers)

        Me.tlpUsers.ColumnCount = 1
        Me.tlpUsers.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpUsers.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpUsers.Name = "tlpUsers"
        Me.tlpUsers.RowCount = 2
        Me.tlpUsers.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpUsers.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpUsers.Controls.Add(Me.flpUserActions, 0, 0)
        Me.tlpUsers.Controls.Add(Me.dgvUsers, 0, 1)

        Me.flpUserActions.AutoSize = True
        Me.flpUserActions.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpUserActions.Dock = System.Windows.Forms.DockStyle.Top
        Me.flpUserActions.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpUserActions.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.flpUserActions.Name = "flpUserActions"
        Me.flpUserActions.WrapContents = False
        Me.flpUserActions.Controls.Add(Me.btnNewUser)
        Me.flpUserActions.Controls.Add(Me.btnEditUser)
        Me.flpUserActions.Controls.Add(Me.btnUnlock)
        Me.flpUserActions.Controls.Add(Me.btnResetPassword)

        Me.btnNewUser.AutoSize = True
        Me.btnNewUser.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnNewUser.Name = "btnNewUser"
        Me.btnNewUser.Text = "New User..."

        Me.btnEditUser.AutoSize = True
        Me.btnEditUser.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnEditUser.Name = "btnEditUser"
        Me.btnEditUser.Text = "Edit User..."

        Me.btnUnlock.AutoSize = True
        Me.btnUnlock.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnUnlock.Name = "btnUnlock"
        Me.btnUnlock.Text = "Unlock"

        Me.btnResetPassword.AutoSize = True
        Me.btnResetPassword.Margin = New System.Windows.Forms.Padding(0)
        Me.btnResetPassword.Name = "btnResetPassword"
        Me.btnResetPassword.Text = "Reset Password..."

        Me.dgvUsers.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvUsers.Name = "dgvUsers"

        Me.tabPermissions.Name = "tabPermissions"
        Me.tabPermissions.Padding = New System.Windows.Forms.Padding(6)
        Me.tabPermissions.Text = "Role Permissions"
        Me.tabPermissions.Controls.Add(Me.tlpPermissions)

        Me.tlpPermissions.ColumnCount = 1
        Me.tlpPermissions.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpPermissions.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpPermissions.Name = "tlpPermissions"
        Me.tlpPermissions.RowCount = 2
        Me.tlpPermissions.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpPermissions.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpPermissions.Controls.Add(Me.tlpPermToolbar, 0, 0)
        Me.tlpPermissions.Controls.Add(Me.dgvPermissions, 0, 1)

        Me.tlpPermToolbar.AutoSize = True
        Me.tlpPermToolbar.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpPermToolbar.ColumnCount = 2
        Me.tlpPermToolbar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpPermToolbar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpPermToolbar.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpPermToolbar.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpPermToolbar.Name = "tlpPermToolbar"
        Me.tlpPermToolbar.RowCount = 1
        Me.tlpPermToolbar.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpPermToolbar.Controls.Add(Me.flpRoleFilter, 0, 0)
        Me.tlpPermToolbar.Controls.Add(Me.btnSavePermissions, 1, 0)

        Me.flpRoleFilter.AutoSize = True
        Me.flpRoleFilter.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpRoleFilter.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpRoleFilter.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpRoleFilter.Margin = New System.Windows.Forms.Padding(0)
        Me.flpRoleFilter.Name = "flpRoleFilter"
        Me.flpRoleFilter.WrapContents = False
        Me.flpRoleFilter.Controls.Add(Me.lblRole)
        Me.flpRoleFilter.Controls.Add(Me.cmbRole)

        Me.lblRole.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblRole.AutoSize = True
        Me.lblRole.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblRole.Name = "lblRole"
        Me.lblRole.Text = "Role:"

        Me.cmbRole.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.cmbRole.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbRole.Margin = New System.Windows.Forms.Padding(0, 3, 0, 3)
        Me.cmbRole.Name = "cmbRole"
        Me.cmbRole.Size = New System.Drawing.Size(188, 24)

        Me.btnSavePermissions.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.btnSavePermissions.AutoSize = True
        Me.btnSavePermissions.Name = "btnSavePermissions"
        Me.btnSavePermissions.Text = "Save Permissions"

        Me.dgvPermissions.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvPermissions.Name = "dgvPermissions"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "UserPermissionManagementControl"
        Me.Size = New System.Drawing.Size(1015, 574)
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tabMain.ResumeLayout(False)
        Me.tabUsers.ResumeLayout(False)
        Me.tlpUsers.ResumeLayout(False)
        Me.tlpUsers.PerformLayout()
        Me.flpUserActions.ResumeLayout(False)
        Me.flpUserActions.PerformLayout()
        CType(Me.dgvUsers, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tabPermissions.ResumeLayout(False)
        Me.tlpPermissions.ResumeLayout(False)
        Me.tlpPermissions.PerformLayout()
        Me.tlpPermToolbar.ResumeLayout(False)
        Me.tlpPermToolbar.PerformLayout()
        Me.flpRoleFilter.ResumeLayout(False)
        Me.flpRoleFilter.PerformLayout()
        CType(Me.dgvPermissions, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
    End Sub
End Class
