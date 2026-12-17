<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class LoginForm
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
    Friend WithEvents pnlCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpCard As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblAppTitle As System.Windows.Forms.Label
    Friend WithEvents lblSubtitle As System.Windows.Forms.Label
    Friend WithEvents lblUsername As System.Windows.Forms.Label
    Friend WithEvents txtUsername As System.Windows.Forms.TextBox
    Friend WithEvents lblPassword As System.Windows.Forms.Label
    Friend WithEvents txtPassword As System.Windows.Forms.TextBox
    Friend WithEvents pnlRotation As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblNewPassword As System.Windows.Forms.Label
    Friend WithEvents txtNewPassword As System.Windows.Forms.TextBox
    Friend WithEvents lblConfirmPassword As System.Windows.Forms.Label
    Friend WithEvents txtConfirmPassword As System.Windows.Forms.TextBox
    Friend WithEvents chkShowPassword As System.Windows.Forms.CheckBox
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents pnlSpacer As System.Windows.Forms.Panel
    Friend WithEvents tlpButtons As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents btnSignIn As System.Windows.Forms.Button
    Friend WithEvents btnCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.pnlCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpCard = New System.Windows.Forms.TableLayoutPanel()
        Me.lblAppTitle = New System.Windows.Forms.Label()
        Me.lblSubtitle = New System.Windows.Forms.Label()
        Me.lblUsername = New System.Windows.Forms.Label()
        Me.txtUsername = New System.Windows.Forms.TextBox()
        Me.lblPassword = New System.Windows.Forms.Label()
        Me.txtPassword = New System.Windows.Forms.TextBox()
        Me.pnlRotation = New System.Windows.Forms.TableLayoutPanel()
        Me.lblNewPassword = New System.Windows.Forms.Label()
        Me.txtNewPassword = New System.Windows.Forms.TextBox()
        Me.lblConfirmPassword = New System.Windows.Forms.Label()
        Me.txtConfirmPassword = New System.Windows.Forms.TextBox()
        Me.chkShowPassword = New System.Windows.Forms.CheckBox()
        Me.lblError = New System.Windows.Forms.Label()
        Me.pnlSpacer = New System.Windows.Forms.Panel()
        Me.tlpButtons = New System.Windows.Forms.TableLayoutPanel()
        Me.btnSignIn = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        Me.pnlCard.SuspendLayout()
        Me.tlpCard.SuspendLayout()
        Me.pnlRotation.SuspendLayout()
        Me.tlpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.pnlCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlCard.Name = "pnlCard"
        Me.pnlCard.Controls.Add(Me.tlpCard)

        Me.tlpCard.ColumnCount = 1
        Me.tlpCard.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpCard.Name = "tlpCard"
        Me.tlpCard.RowCount = 11
        Me.tlpCard.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCard.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCard.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCard.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCard.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCard.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCard.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCard.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCard.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCard.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCard.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpCard.Controls.Add(Me.lblAppTitle, 0, 0)
        Me.tlpCard.Controls.Add(Me.lblSubtitle, 0, 1)
        Me.tlpCard.Controls.Add(Me.lblUsername, 0, 2)
        Me.tlpCard.Controls.Add(Me.txtUsername, 0, 3)
        Me.tlpCard.Controls.Add(Me.lblPassword, 0, 4)
        Me.tlpCard.Controls.Add(Me.txtPassword, 0, 5)
        Me.tlpCard.Controls.Add(Me.pnlRotation, 0, 6)
        Me.tlpCard.Controls.Add(Me.chkShowPassword, 0, 7)
        Me.tlpCard.Controls.Add(Me.lblError, 0, 8)
        Me.tlpCard.Controls.Add(Me.pnlSpacer, 0, 9)
        Me.tlpCard.Controls.Add(Me.tlpButtons, 0, 10)

        Me.lblAppTitle.AutoSize = True
        Me.lblAppTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 2)
        Me.lblAppTitle.Name = "lblAppTitle"
        Me.lblAppTitle.Text = "VISTA Point of Sale"

        Me.lblSubtitle.AutoSize = True
        Me.lblSubtitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 14)
        Me.lblSubtitle.Name = "lblSubtitle"
        Me.lblSubtitle.Text = "Sign in with your assigned VISTA credentials."

        Me.lblUsername.AutoSize = True
        Me.lblUsername.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblUsername.Name = "lblUsername"
        Me.lblUsername.Text = "Username"

        Me.txtUsername.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtUsername.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.txtUsername.Name = "txtUsername"

        Me.lblPassword.AutoSize = True
        Me.lblPassword.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblPassword.Name = "lblPassword"
        Me.lblPassword.Text = "Password"

        Me.txtPassword.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtPassword.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.txtPassword.Name = "txtPassword"
        Me.txtPassword.PasswordChar = "*"c

        Me.pnlRotation.AutoSize = True
        Me.pnlRotation.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlRotation.ColumnCount = 1
        Me.pnlRotation.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.pnlRotation.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlRotation.Margin = New System.Windows.Forms.Padding(0, 4, 0, 8)
        Me.pnlRotation.Name = "pnlRotation"
        Me.pnlRotation.RowCount = 4
        Me.pnlRotation.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.pnlRotation.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.pnlRotation.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.pnlRotation.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.pnlRotation.Visible = False
        Me.pnlRotation.Controls.Add(Me.lblNewPassword, 0, 0)
        Me.pnlRotation.Controls.Add(Me.txtNewPassword, 0, 1)
        Me.pnlRotation.Controls.Add(Me.lblConfirmPassword, 0, 2)
        Me.pnlRotation.Controls.Add(Me.txtConfirmPassword, 0, 3)

        Me.lblNewPassword.AutoSize = True
        Me.lblNewPassword.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblNewPassword.Name = "lblNewPassword"
        Me.lblNewPassword.Text = "New Password"

        Me.txtNewPassword.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtNewPassword.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.txtNewPassword.Name = "txtNewPassword"
        Me.txtNewPassword.PasswordChar = "*"c

        Me.lblConfirmPassword.AutoSize = True
        Me.lblConfirmPassword.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblConfirmPassword.Name = "lblConfirmPassword"
        Me.lblConfirmPassword.Text = "Confirm Password"

        Me.txtConfirmPassword.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtConfirmPassword.Margin = New System.Windows.Forms.Padding(0)
        Me.txtConfirmPassword.Name = "txtConfirmPassword"
        Me.txtConfirmPassword.PasswordChar = "*"c

        Me.chkShowPassword.AutoSize = True
        Me.chkShowPassword.Checked = False
        Me.chkShowPassword.Dock = System.Windows.Forms.DockStyle.Top
        Me.chkShowPassword.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.chkShowPassword.Name = "chkShowPassword"
        Me.chkShowPassword.Text = "Show password"
        Me.chkShowPassword.UseVisualStyleBackColor = True

        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 2, 0, 6)
        Me.lblError.MaximumSize = New System.Drawing.Size(410, 0)
        Me.lblError.Name = "lblError"
        Me.lblError.Visible = False

        Me.pnlSpacer.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlSpacer.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlSpacer.Name = "pnlSpacer"
        Me.pnlSpacer.Visible = False

        Me.tlpButtons.AutoSize = True
        Me.tlpButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpButtons.ColumnCount = 2
        Me.tlpButtons.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 65.0!))
        Me.tlpButtons.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 35.0!))
        Me.tlpButtons.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpButtons.Margin = New System.Windows.Forms.Padding(0, 6, 0, 0)
        Me.tlpButtons.Name = "tlpButtons"
        Me.tlpButtons.RowCount = 1
        Me.tlpButtons.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpButtons.Controls.Add(Me.btnSignIn, 0, 0)
        Me.tlpButtons.Controls.Add(Me.btnCancel, 1, 0)

        Me.btnSignIn.Dock = System.Windows.Forms.DockStyle.Fill
        Me.btnSignIn.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnSignIn.Name = "btnSignIn"
        Me.btnSignIn.Size = New System.Drawing.Size(260, 34)
        Me.btnSignIn.Text = "Sign In"

        Me.btnCancel.Dock = System.Windows.Forms.DockStyle.Fill
        Me.btnCancel.Margin = New System.Windows.Forms.Padding(6, 0, 0, 0)
        Me.btnCancel.Name = "btnCancel"
        Me.btnCancel.Size = New System.Drawing.Size(120, 34)
        Me.btnCancel.Text = "Cancel"

        Me.AcceptButton = Me.btnSignIn
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(500, 460)
        Me.Controls.Add(Me.pnlCard)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "LoginForm"
        Me.Padding = New System.Windows.Forms.Padding(20)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "VISTA Point of Sale — Sign In"
        Me.pnlCard.ResumeLayout(False)
        Me.tlpCard.ResumeLayout(False)
        Me.tlpCard.PerformLayout()
        Me.pnlRotation.ResumeLayout(False)
        Me.pnlRotation.PerformLayout()
        Me.tlpButtons.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
