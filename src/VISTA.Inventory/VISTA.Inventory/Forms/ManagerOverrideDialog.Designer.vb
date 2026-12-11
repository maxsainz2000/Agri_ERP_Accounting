<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ManagerOverrideDialog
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
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents lblReason As System.Windows.Forms.Label
    Friend WithEvents lblUsername As System.Windows.Forms.Label
    Friend WithEvents txtUsername As System.Windows.Forms.TextBox
    Friend WithEvents lblPassword As System.Windows.Forms.Label
    Friend WithEvents txtPassword As System.Windows.Forms.TextBox
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents pnlSpacer As System.Windows.Forms.Panel
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnAuthorize As System.Windows.Forms.Button
    Friend WithEvents btnCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.lblReason = New System.Windows.Forms.Label()
        Me.lblUsername = New System.Windows.Forms.Label()
        Me.txtUsername = New System.Windows.Forms.TextBox()
        Me.lblPassword = New System.Windows.Forms.Label()
        Me.txtPassword = New System.Windows.Forms.TextBox()
        Me.lblError = New System.Windows.Forms.Label()
        Me.pnlSpacer = New System.Windows.Forms.Panel()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnAuthorize = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        Me.tlpRoot.SuspendLayout()
        Me.flpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 9
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.lblReason, 0, 1)
        Me.tlpRoot.Controls.Add(Me.lblUsername, 0, 2)
        Me.tlpRoot.Controls.Add(Me.txtUsername, 0, 3)
        Me.tlpRoot.Controls.Add(Me.lblPassword, 0, 4)
        Me.tlpRoot.Controls.Add(Me.txtPassword, 0, 5)
        Me.tlpRoot.Controls.Add(Me.lblError, 0, 6)
        Me.tlpRoot.Controls.Add(Me.pnlSpacer, 0, 7)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 8)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Manager Elevation Required"

        Me.lblReason.AutoSize = True
        Me.lblReason.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.lblReason.MaximumSize = New System.Drawing.Size(390, 0)
        Me.lblReason.Name = "lblReason"
        Me.lblReason.Text = "Enter Manager or SuperAdmin credentials to authorize this action."

        Me.lblUsername.AutoSize = True
        Me.lblUsername.Margin = New System.Windows.Forms.Padding(0, 0, 0, 3)
        Me.lblUsername.Name = "lblUsername"
        Me.lblUsername.Text = "Manager Username"

        Me.txtUsername.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtUsername.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.txtUsername.Name = "txtUsername"

        Me.lblPassword.AutoSize = True
        Me.lblPassword.Margin = New System.Windows.Forms.Padding(0, 0, 0, 3)
        Me.lblPassword.Name = "lblPassword"
        Me.lblPassword.Text = "Manager Password"

        Me.txtPassword.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtPassword.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.txtPassword.Name = "txtPassword"
        Me.txtPassword.PasswordChar = "*"c

        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblError.MaximumSize = New System.Drawing.Size(390, 0)
        Me.lblError.Name = "lblError"
        Me.lblError.Visible = False

        Me.pnlSpacer.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlSpacer.Name = "pnlSpacer"

        Me.flpButtons.AutoSize = True
        Me.flpButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpButtons.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpButtons.Margin = New System.Windows.Forms.Padding(0)
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.WrapContents = False
        Me.flpButtons.Controls.Add(Me.btnAuthorize)
        Me.flpButtons.Controls.Add(Me.btnCancel)

        Me.btnAuthorize.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnAuthorize.Name = "btnAuthorize"
        Me.btnAuthorize.Size = New System.Drawing.Size(120, 32)
        Me.btnAuthorize.Text = "Authorize"

        Me.btnCancel.Margin = New System.Windows.Forms.Padding(0)
        Me.btnCancel.Name = "btnCancel"
        Me.btnCancel.Size = New System.Drawing.Size(96, 32)
        Me.btnCancel.Text = "Cancel"

        Me.AcceptButton = Me.btnAuthorize
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.AutoScroll = True
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(440, 290)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "ManagerOverrideDialog"
        Me.Padding = New System.Windows.Forms.Padding(20)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Manager Override"
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.flpButtons.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
