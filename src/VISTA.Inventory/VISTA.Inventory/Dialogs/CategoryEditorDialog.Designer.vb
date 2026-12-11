<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class CategoryEditorDialog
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
    Friend WithEvents pnlHeaderCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpHeader As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents chkShowArchived As System.Windows.Forms.CheckBox
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvCategories As System.Windows.Forms.DataGridView
    Friend WithEvents pnlEditorCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpEditor As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpFields As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblName As System.Windows.Forms.Label
    Friend WithEvents txtName As System.Windows.Forms.TextBox
    Friend WithEvents lblDescription As System.Windows.Forms.Label
    Friend WithEvents txtDescription As System.Windows.Forms.TextBox
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents tlpButtons As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpLeftButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnNew As System.Windows.Forms.Button
    Friend WithEvents btnSave As System.Windows.Forms.Button
    Friend WithEvents btnArchiveRestore As System.Windows.Forms.Button
    Friend WithEvents btnClose As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlHeaderCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.chkShowArchived = New System.Windows.Forms.CheckBox()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvCategories = New System.Windows.Forms.DataGridView()
        Me.pnlEditorCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpEditor = New System.Windows.Forms.TableLayoutPanel()
        Me.flpFields = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblName = New System.Windows.Forms.Label()
        Me.txtName = New System.Windows.Forms.TextBox()
        Me.lblDescription = New System.Windows.Forms.Label()
        Me.txtDescription = New System.Windows.Forms.TextBox()
        Me.lblError = New System.Windows.Forms.Label()
        Me.tlpButtons = New System.Windows.Forms.TableLayoutPanel()
        Me.flpLeftButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnNew = New System.Windows.Forms.Button()
        Me.btnSave = New System.Windows.Forms.Button()
        Me.btnArchiveRestore = New System.Windows.Forms.Button()
        Me.btnClose = New System.Windows.Forms.Button()
        CType(Me.dgvCategories, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.pnlHeaderCard.SuspendLayout()
        Me.tlpHeader.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        Me.pnlEditorCard.SuspendLayout()
        Me.tlpEditor.SuspendLayout()
        Me.flpFields.SuspendLayout()
        Me.tlpButtons.SuspendLayout()
        Me.flpLeftButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowCount = 3
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.pnlHeaderCard, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 1)
        Me.tlpRoot.Controls.Add(Me.pnlEditorCard, 0, 2)

        Me.pnlHeaderCard.AutoSize = True
        Me.pnlHeaderCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlHeaderCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlHeaderCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlHeaderCard.Name = "pnlHeaderCard"
        Me.pnlHeaderCard.Controls.Add(Me.tlpHeader)

        Me.tlpHeader.AutoSize = True
        Me.tlpHeader.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpHeader.ColumnCount = 2
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpHeader.Name = "tlpHeader"
        Me.tlpHeader.RowCount = 1
        Me.tlpHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpHeader.Controls.Add(Me.chkShowArchived, 1, 0)

        Me.lblTitle.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 2, 12, 2)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Product Categories"

        Me.chkShowArchived.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.chkShowArchived.AutoSize = True
        Me.chkShowArchived.Margin = New System.Windows.Forms.Padding(0, 2, 0, 2)
        Me.chkShowArchived.Name = "chkShowArchived"
        Me.chkShowArchived.Padding = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.chkShowArchived.Text = "Show Archived"

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvCategories)

        Me.dgvCategories.Name = "dgvCategories"
        Me.dgvCategories.Dock = System.Windows.Forms.DockStyle.Fill

        Me.pnlEditorCard.AutoSize = True
        Me.pnlEditorCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlEditorCard.Dock = System.Windows.Forms.DockStyle.Bottom
        Me.pnlEditorCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlEditorCard.Name = "pnlEditorCard"
        Me.pnlEditorCard.Controls.Add(Me.tlpEditor)

        Me.tlpEditor.AutoSize = True
        Me.tlpEditor.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpEditor.ColumnCount = 1
        Me.tlpEditor.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpEditor.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpEditor.Name = "tlpEditor"
        Me.tlpEditor.RowCount = 3
        Me.tlpEditor.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpEditor.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpEditor.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpEditor.Controls.Add(Me.flpFields, 0, 0)
        Me.tlpEditor.Controls.Add(Me.lblError, 0, 1)
        Me.tlpEditor.Controls.Add(Me.tlpButtons, 0, 2)

        Me.flpFields.AutoSize = True
        Me.flpFields.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpFields.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpFields.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpFields.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.flpFields.Name = "flpFields"
        Me.flpFields.WrapContents = False
        Me.flpFields.Controls.AddRange(New System.Windows.Forms.Control() {
            Me.lblName, Me.txtName, Me.lblDescription, Me.txtDescription
        })

        Me.lblName.Name = "lblName"
        Me.lblName.AutoSize = True
        Me.lblName.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblName.Text = "Name *"

        Me.txtName.Name = "txtName"
        Me.txtName.Margin = New System.Windows.Forms.Padding(0, 3, 14, 3)
        Me.txtName.Size = New System.Drawing.Size(230, 24)
        Me.txtName.MaxLength = 255

        Me.lblDescription.Name = "lblDescription"
        Me.lblDescription.AutoSize = True
        Me.lblDescription.Margin = New System.Windows.Forms.Padding(0, 6, 4, 0)
        Me.lblDescription.Text = "Description"

        Me.txtDescription.Name = "txtDescription"
        Me.txtDescription.Margin = New System.Windows.Forms.Padding(0, 3, 0, 3)
        Me.txtDescription.Size = New System.Drawing.Size(340, 24)

        Me.lblError.Name = "lblError"
        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.lblError.MaximumSize = New System.Drawing.Size(720, 0)
        Me.lblError.Visible = False

        Me.tlpButtons.AutoSize = True
        Me.tlpButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpButtons.ColumnCount = 2
        Me.tlpButtons.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpButtons.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpButtons.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpButtons.Margin = New System.Windows.Forms.Padding(0)
        Me.tlpButtons.Name = "tlpButtons"
        Me.tlpButtons.RowCount = 1
        Me.tlpButtons.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpButtons.Controls.Add(Me.flpLeftButtons, 0, 0)
        Me.tlpButtons.Controls.Add(Me.btnClose, 1, 0)

        Me.flpLeftButtons.AutoSize = True
        Me.flpLeftButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpLeftButtons.Dock = System.Windows.Forms.DockStyle.Left
        Me.flpLeftButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpLeftButtons.Margin = New System.Windows.Forms.Padding(0)
        Me.flpLeftButtons.Name = "flpLeftButtons"
        Me.flpLeftButtons.WrapContents = False
        Me.flpLeftButtons.Controls.Add(Me.btnNew)
        Me.flpLeftButtons.Controls.Add(Me.btnSave)
        Me.flpLeftButtons.Controls.Add(Me.btnArchiveRestore)

        Me.btnNew.AutoSize = True
        Me.btnNew.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnNew.Name = "btnNew"
        Me.btnNew.Text = "New Category"

        Me.btnSave.AutoSize = True
        Me.btnSave.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnSave.Name = "btnSave"
        Me.btnSave.Text = "Save"

        Me.btnArchiveRestore.AutoSize = True
        Me.btnArchiveRestore.Margin = New System.Windows.Forms.Padding(0)
        Me.btnArchiveRestore.Name = "btnArchiveRestore"
        Me.btnArchiveRestore.Text = "Archive"

        Me.btnClose.AutoSize = True
        Me.btnClose.Margin = New System.Windows.Forms.Padding(0)
        Me.btnClose.Name = "btnClose"
        Me.btnClose.Text = "Close"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnClose
        Me.ClientSize = New System.Drawing.Size(780, 520)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "CategoryEditorDialog"
        Me.Padding = New System.Windows.Forms.Padding(16)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Manage Categories"
        Me.Controls.Add(Me.tlpRoot)
        CType(Me.dgvCategories, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlHeaderCard.ResumeLayout(False)
        Me.pnlHeaderCard.PerformLayout()
        Me.tlpHeader.ResumeLayout(False)
        Me.tlpHeader.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        Me.pnlEditorCard.ResumeLayout(False)
        Me.pnlEditorCard.PerformLayout()
        Me.tlpEditor.ResumeLayout(False)
        Me.tlpEditor.PerformLayout()
        Me.flpFields.ResumeLayout(False)
        Me.flpFields.PerformLayout()
        Me.tlpButtons.ResumeLayout(False)
        Me.tlpButtons.PerformLayout()
        Me.flpLeftButtons.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
