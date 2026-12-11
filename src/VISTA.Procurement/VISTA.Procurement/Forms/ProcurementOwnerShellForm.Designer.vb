<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ProcurementOwnerShellForm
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
    Friend WithEvents pnlSidebar As System.Windows.Forms.Panel
    Friend WithEvents pnlNavHost As System.Windows.Forms.Panel
    Friend WithEvents pnlBrand As System.Windows.Forms.Panel
    Friend WithEvents lblShellTitle As System.Windows.Forms.Label
    Friend WithEvents pnlSidebarFooter As System.Windows.Forms.Panel
    Friend WithEvents btnSignOut As System.Windows.Forms.Button
    Friend WithEvents pnlHeader As System.Windows.Forms.Panel
    Friend WithEvents tlpHeader As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblHeaderTitle As System.Windows.Forms.Label
    Friend WithEvents lblUserBadge As System.Windows.Forms.Label
    Friend WithEvents pnlOwnerBanner As System.Windows.Forms.Panel
    Friend WithEvents lblOwnerBanner As System.Windows.Forms.Label
    Friend WithEvents pnlContentHost As System.Windows.Forms.Panel
    Friend WithEvents stsBar As System.Windows.Forms.StatusStrip
    Friend WithEvents stsConnection As System.Windows.Forms.ToolStripStatusLabel
    Friend WithEvents stsUserRole As System.Windows.Forms.ToolStripStatusLabel
    Friend WithEvents stsFreshness As System.Windows.Forms.ToolStripStatusLabel

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.pnlSidebar = New System.Windows.Forms.Panel()
        Me.pnlNavHost = New System.Windows.Forms.Panel()
        Me.pnlBrand = New System.Windows.Forms.Panel()
        Me.lblShellTitle = New System.Windows.Forms.Label()
        Me.pnlSidebarFooter = New System.Windows.Forms.Panel()
        Me.btnSignOut = New System.Windows.Forms.Button()
        Me.pnlHeader = New System.Windows.Forms.Panel()
        Me.tlpHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.lblHeaderTitle = New System.Windows.Forms.Label()
        Me.lblUserBadge = New System.Windows.Forms.Label()
        Me.pnlOwnerBanner = New System.Windows.Forms.Panel()
        Me.lblOwnerBanner = New System.Windows.Forms.Label()
        Me.pnlContentHost = New System.Windows.Forms.Panel()
        Me.stsBar = New System.Windows.Forms.StatusStrip()
        Me.stsConnection = New System.Windows.Forms.ToolStripStatusLabel()
        Me.stsUserRole = New System.Windows.Forms.ToolStripStatusLabel()
        Me.stsFreshness = New System.Windows.Forms.ToolStripStatusLabel()
        Me.pnlSidebar.SuspendLayout()
        Me.pnlBrand.SuspendLayout()
        Me.pnlSidebarFooter.SuspendLayout()
        Me.pnlHeader.SuspendLayout()
        Me.tlpHeader.SuspendLayout()
        Me.pnlOwnerBanner.SuspendLayout()
        Me.stsBar.SuspendLayout()
        Me.SuspendLayout()

        Me.pnlSidebar.Dock = System.Windows.Forms.DockStyle.Left
        Me.pnlSidebar.Name = "pnlSidebar"
        Me.pnlSidebar.Size = New System.Drawing.Size(216, 653)
        Me.pnlSidebar.Controls.Add(Me.pnlNavHost)
        Me.pnlSidebar.Controls.Add(Me.pnlBrand)
        Me.pnlSidebar.Controls.Add(Me.pnlSidebarFooter)

        Me.pnlNavHost.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlNavHost.Name = "pnlNavHost"

        Me.pnlBrand.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlBrand.Name = "pnlBrand"
        Me.pnlBrand.Size = New System.Drawing.Size(216, 52)
        Me.pnlBrand.Controls.Add(Me.lblShellTitle)

        Me.lblShellTitle.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lblShellTitle.Name = "lblShellTitle"
        Me.lblShellTitle.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        Me.lblShellTitle.Text = "VISTA Procurement"

        Me.pnlSidebarFooter.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pnlSidebarFooter.Name = "pnlSidebarFooter"
        Me.pnlSidebarFooter.Padding = New System.Windows.Forms.Padding(8)
        Me.pnlSidebarFooter.Size = New System.Drawing.Size(216, 50)
        Me.pnlSidebarFooter.Controls.Add(Me.btnSignOut)

        Me.btnSignOut.Dock = System.Windows.Forms.DockStyle.Fill
        Me.btnSignOut.Name = "btnSignOut"
        Me.btnSignOut.Text = "Sign Out"

        Me.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlHeader.Name = "pnlHeader"
        Me.pnlHeader.Size = New System.Drawing.Size(1048, 52)
        Me.pnlHeader.Controls.Add(Me.tlpHeader)

        Me.tlpHeader.ColumnCount = 2
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpHeader.Name = "tlpHeader"
        Me.tlpHeader.Padding = New System.Windows.Forms.Padding(16, 0, 16, 0)
        Me.tlpHeader.RowCount = 1
        Me.tlpHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeader.Controls.Add(Me.lblHeaderTitle, 0, 0)
        Me.tlpHeader.Controls.Add(Me.lblUserBadge, 1, 0)

        Me.lblHeaderTitle.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblHeaderTitle.AutoSize = True
        Me.lblHeaderTitle.Name = "lblHeaderTitle"
        Me.lblHeaderTitle.UseMnemonic = False
        Me.lblHeaderTitle.Text = "Procurement (Read-Only)"

        Me.lblUserBadge.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.lblUserBadge.AutoSize = True
        Me.lblUserBadge.Name = "lblUserBadge"
        Me.lblUserBadge.TextAlign = System.Drawing.ContentAlignment.MiddleRight
        Me.lblUserBadge.Text = "User"

        Me.pnlOwnerBanner.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlOwnerBanner.Name = "pnlOwnerBanner"
        Me.pnlOwnerBanner.Size = New System.Drawing.Size(1048, 34)
        Me.pnlOwnerBanner.Visible = False
        Me.pnlOwnerBanner.Controls.Add(Me.lblOwnerBanner)

        Me.lblOwnerBanner.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lblOwnerBanner.Name = "lblOwnerBanner"
        Me.lblOwnerBanner.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        Me.lblOwnerBanner.Text = "Owner Read-Only Mode — All mutating operations are disabled."

        Me.pnlContentHost.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlContentHost.Name = "pnlContentHost"
        Me.pnlContentHost.Padding = New System.Windows.Forms.Padding(16)

        Me.stsBar.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.stsBar.Items.AddRange(New System.Windows.Forms.ToolStripItem() {Me.stsConnection, Me.stsUserRole, Me.stsFreshness})
        Me.stsBar.Name = "stsBar"
        Me.stsBar.Size = New System.Drawing.Size(1264, 28)

        Me.stsConnection.Name = "stsConnection"
        Me.stsConnection.Text = "Database: Online"

        Me.stsUserRole.Name = "stsUserRole"
        Me.stsUserRole.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left
        Me.stsUserRole.Text = "User: —"

        Me.stsFreshness.Name = "stsFreshness"
        Me.stsFreshness.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left
        Me.stsFreshness.Spring = True
        Me.stsFreshness.TextAlign = System.Drawing.ContentAlignment.MiddleRight
        Me.stsFreshness.Text = "Updated: —"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.ClientSize = New System.Drawing.Size(1264, 681)
        Me.MinimumSize = New System.Drawing.Size(1024, 576)
        Me.Controls.Add(Me.pnlContentHost)
        Me.Controls.Add(Me.pnlOwnerBanner)
        Me.Controls.Add(Me.pnlHeader)
        Me.Controls.Add(Me.pnlSidebar)
        Me.Controls.Add(Me.stsBar)
        Me.Name = "ProcurementOwnerShellForm"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "VISTA Procurement — Procurement (Read-Only)"
        Me.pnlSidebar.ResumeLayout(False)
        Me.pnlBrand.ResumeLayout(False)
        Me.pnlSidebarFooter.ResumeLayout(False)
        Me.pnlHeader.ResumeLayout(False)
        Me.tlpHeader.ResumeLayout(False)
        Me.tlpHeader.PerformLayout()
        Me.pnlOwnerBanner.ResumeLayout(False)
        Me.stsBar.ResumeLayout(False)
        Me.stsBar.PerformLayout()
        Me.ResumeLayout(False)
        Me.PerformLayout()
    End Sub
End Class