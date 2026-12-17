<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class AddCatalogProductDialog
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
    Friend WithEvents lblHeading As System.Windows.Forms.Label
    Friend WithEvents tlpSearch As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblSearch As System.Windows.Forms.Label
    Friend WithEvents txtSearch As System.Windows.Forms.TextBox
    Friend WithEvents lstProducts As System.Windows.Forms.ListBox
    Friend WithEvents tlpFields As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblUnitCost As System.Windows.Forms.Label
    Friend WithEvents nudUnitCost As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblNotes As System.Windows.Forms.Label
    Friend WithEvents txtNotes As System.Windows.Forms.TextBox
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnAdd As System.Windows.Forms.Button
    Friend WithEvents btnCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblHeading = New System.Windows.Forms.Label()
        Me.tlpSearch = New System.Windows.Forms.TableLayoutPanel()
        Me.lblSearch = New System.Windows.Forms.Label()
        Me.txtSearch = New System.Windows.Forms.TextBox()
        Me.lstProducts = New System.Windows.Forms.ListBox()
        Me.tlpFields = New System.Windows.Forms.TableLayoutPanel()
        Me.lblUnitCost = New System.Windows.Forms.Label()
        Me.nudUnitCost = New System.Windows.Forms.NumericUpDown()
        Me.lblNotes = New System.Windows.Forms.Label()
        Me.txtNotes = New System.Windows.Forms.TextBox()
        Me.lblError = New System.Windows.Forms.Label()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnAdd = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        CType(Me.nudUnitCost, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.tlpSearch.SuspendLayout()
        Me.tlpFields.SuspendLayout()
        Me.flpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 6
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.lblHeading, 0, 0)
        Me.tlpRoot.Controls.Add(Me.tlpSearch, 0, 1)
        Me.tlpRoot.Controls.Add(Me.lstProducts, 0, 2)
        Me.tlpRoot.Controls.Add(Me.tlpFields, 0, 3)
        Me.tlpRoot.Controls.Add(Me.lblError, 0, 4)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 5)

        Me.lblHeading.AutoSize = True
        Me.lblHeading.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.lblHeading.Name = "lblHeading"
        Me.lblHeading.Text = "Add Product to Supplier Catalog"

        Me.tlpSearch.AutoSize = True
        Me.tlpSearch.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpSearch.ColumnCount = 2
        Me.tlpSearch.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpSearch.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpSearch.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpSearch.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpSearch.Name = "tlpSearch"
        Me.tlpSearch.RowCount = 1
        Me.tlpSearch.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpSearch.Controls.Add(Me.lblSearch, 0, 0)
        Me.tlpSearch.Controls.Add(Me.txtSearch, 1, 0)

        Me.lblSearch.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblSearch.AutoSize = True
        Me.lblSearch.Margin = New System.Windows.Forms.Padding(0, 4, 12, 4)
        Me.lblSearch.Name = "lblSearch"
        Me.lblSearch.Text = "Search Product"

        Me.txtSearch.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtSearch.Margin = New System.Windows.Forms.Padding(0)
        Me.txtSearch.Name = "txtSearch"

        Me.lstProducts.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lstProducts.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.lstProducts.Name = "lstProducts"

        Me.tlpFields.AutoSize = True
        Me.tlpFields.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpFields.ColumnCount = 2
        Me.tlpFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpFields.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpFields.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpFields.Name = "tlpFields"
        Me.tlpFields.RowCount = 2
        Me.tlpFields.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFields.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFields.Controls.Add(Me.lblUnitCost, 0, 0)
        Me.tlpFields.Controls.Add(Me.nudUnitCost, 1, 0)
        Me.tlpFields.Controls.Add(Me.lblNotes, 0, 1)
        Me.tlpFields.Controls.Add(Me.txtNotes, 1, 1)

        Me.lblUnitCost.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblUnitCost.AutoSize = True
        Me.lblUnitCost.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblUnitCost.Name = "lblUnitCost"
        Me.lblUnitCost.Text = "Last Unit Cost (₱) *"

        Me.nudUnitCost.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.nudUnitCost.DecimalPlaces = 2
        Me.nudUnitCost.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.nudUnitCost.Maximum = New Decimal(New Integer() {9999999, 0, 0, 0})
        Me.nudUnitCost.Minimum = New Decimal(New Integer() {1, 0, 0, 131072})
        Me.nudUnitCost.Name = "nudUnitCost"
        Me.nudUnitCost.Size = New System.Drawing.Size(150, 24)
        Me.nudUnitCost.Value = New Decimal(New Integer() {100, 0, 0, 0})

        Me.lblNotes.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
        Me.lblNotes.AutoSize = True
        Me.lblNotes.Margin = New System.Windows.Forms.Padding(0, 4, 12, 0)
        Me.lblNotes.Name = "lblNotes"
        Me.lblNotes.Text = "Notes"

        Me.txtNotes.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtNotes.Margin = New System.Windows.Forms.Padding(0)
        Me.txtNotes.Multiline = True
        Me.txtNotes.Name = "txtNotes"
        Me.txtNotes.Size = New System.Drawing.Size(300, 48)

        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.lblError.MaximumSize = New System.Drawing.Size(450, 0)
        Me.lblError.Name = "lblError"
        Me.lblError.Visible = False

        Me.flpButtons.AutoSize = True
        Me.flpButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpButtons.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpButtons.Margin = New System.Windows.Forms.Padding(0)
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.WrapContents = False
        Me.flpButtons.Controls.Add(Me.btnAdd)
        Me.flpButtons.Controls.Add(Me.btnCancel)

        Me.btnAdd.AutoSize = True
        Me.btnAdd.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnAdd.Name = "btnAdd"
        Me.btnAdd.Text = "Add Product"

        Me.btnCancel.AutoSize = True
        Me.btnCancel.Margin = New System.Windows.Forms.Padding(0)
        Me.btnCancel.Name = "btnCancel"
        Me.btnCancel.Text = "Cancel"

        Me.AcceptButton = Me.btnAdd
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(500, 430)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "AddCatalogProductDialog"
        Me.Padding = New System.Windows.Forms.Padding(20)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Add Catalog Product"
        CType(Me.nudUnitCost, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpSearch.ResumeLayout(False)
        Me.tlpSearch.PerformLayout()
        Me.tlpFields.ResumeLayout(False)
        Me.tlpFields.PerformLayout()
        Me.flpButtons.ResumeLayout(False)
        Me.flpButtons.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
