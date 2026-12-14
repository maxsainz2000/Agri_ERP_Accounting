<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ActivityLogsControl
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
    Friend WithEvents pnlFilterCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents flpFilters As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblSourceApp As System.Windows.Forms.Label
    Friend WithEvents cboSourceApp As System.Windows.Forms.ComboBox
    Friend WithEvents lblActionType As System.Windows.Forms.Label
    Friend WithEvents cboActionType As System.Windows.Forms.ComboBox
    Friend WithEvents lblUsername As System.Windows.Forms.Label
    Friend WithEvents txtUsername As System.Windows.Forms.TextBox
    Friend WithEvents lblFrom As System.Windows.Forms.Label
    Friend WithEvents dtpFrom As System.Windows.Forms.DateTimePicker
    Friend WithEvents lblTo As System.Windows.Forms.Label
    Friend WithEvents dtpTo As System.Windows.Forms.DateTimePicker
    Friend WithEvents btnApply As System.Windows.Forms.Button
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvLogs As System.Windows.Forms.DataGridView

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlFilterCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.flpFilters = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblSourceApp = New System.Windows.Forms.Label()
        Me.cboSourceApp = New System.Windows.Forms.ComboBox()
        Me.lblActionType = New System.Windows.Forms.Label()
        Me.cboActionType = New System.Windows.Forms.ComboBox()
        Me.lblUsername = New System.Windows.Forms.Label()
        Me.txtUsername = New System.Windows.Forms.TextBox()
        Me.lblFrom = New System.Windows.Forms.Label()
        Me.dtpFrom = New System.Windows.Forms.DateTimePicker()
        Me.lblTo = New System.Windows.Forms.Label()
        Me.dtpTo = New System.Windows.Forms.DateTimePicker()
        Me.btnApply = New System.Windows.Forms.Button()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvLogs = New System.Windows.Forms.DataGridView()

        Me.tlpRoot.SuspendLayout()
        Me.pnlFilterCard.SuspendLayout()
        Me.flpFilters.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        CType(Me.dgvLogs, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 2
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Controls.Add(Me.pnlFilterCard, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 1)

        Me.pnlFilterCard.AutoSize = True
        Me.pnlFilterCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlFilterCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlFilterCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlFilterCard.Name = "pnlFilterCard"
        Me.pnlFilterCard.Controls.Add(Me.flpFilters)

        Me.flpFilters.AutoSize = True
        Me.flpFilters.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpFilters.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpFilters.Name = "flpFilters"
        Me.flpFilters.WrapContents = False
        Me.flpFilters.Controls.Add(Me.lblSourceApp)
        Me.flpFilters.Controls.Add(Me.cboSourceApp)
        Me.flpFilters.Controls.Add(Me.lblActionType)
        Me.flpFilters.Controls.Add(Me.cboActionType)
        Me.flpFilters.Controls.Add(Me.lblUsername)
        Me.flpFilters.Controls.Add(Me.txtUsername)
        Me.flpFilters.Controls.Add(Me.lblFrom)
        Me.flpFilters.Controls.Add(Me.dtpFrom)
        Me.flpFilters.Controls.Add(Me.lblTo)
        Me.flpFilters.Controls.Add(Me.dtpTo)
        Me.flpFilters.Controls.Add(Me.btnApply)

        Me.lblSourceApp.AutoSize = True
        Me.lblSourceApp.Margin = New System.Windows.Forms.Padding(0, 7, 4, 3)
        Me.lblSourceApp.Name = "lblSourceApp"
        Me.lblSourceApp.Text = "App:"

        Me.cboSourceApp.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboSourceApp.Margin = New System.Windows.Forms.Padding(0, 3, 8, 3)
        Me.cboSourceApp.Name = "cboSourceApp"
        Me.cboSourceApp.Size = New System.Drawing.Size(134, 24)

        Me.lblActionType.AutoSize = True
        Me.lblActionType.Margin = New System.Windows.Forms.Padding(0, 7, 4, 3)
        Me.lblActionType.Name = "lblActionType"
        Me.lblActionType.Text = "Action:"

        Me.cboActionType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboActionType.Margin = New System.Windows.Forms.Padding(0, 3, 8, 3)
        Me.cboActionType.Name = "cboActionType"
        Me.cboActionType.Size = New System.Drawing.Size(166, 24)

        Me.lblUsername.AutoSize = True
        Me.lblUsername.Margin = New System.Windows.Forms.Padding(0, 7, 4, 3)
        Me.lblUsername.Name = "lblUsername"
        Me.lblUsername.Text = "User:"

        Me.txtUsername.Margin = New System.Windows.Forms.Padding(0, 3, 8, 3)
        Me.txtUsername.Name = "txtUsername"
        Me.txtUsername.PlaceholderText = "Username..."
        Me.txtUsername.Size = New System.Drawing.Size(110, 24)

        Me.lblFrom.AutoSize = True
        Me.lblFrom.Margin = New System.Windows.Forms.Padding(0, 7, 4, 3)
        Me.lblFrom.Name = "lblFrom"
        Me.lblFrom.Text = "From:"

        Me.dtpFrom.Format = System.Windows.Forms.DateTimePickerFormat.Short
        Me.dtpFrom.Margin = New System.Windows.Forms.Padding(0, 3, 8, 3)
        Me.dtpFrom.Name = "dtpFrom"
        Me.dtpFrom.Size = New System.Drawing.Size(102, 24)

        Me.lblTo.AutoSize = True
        Me.lblTo.Margin = New System.Windows.Forms.Padding(0, 7, 4, 3)
        Me.lblTo.Name = "lblTo"
        Me.lblTo.Text = "To:"

        Me.dtpTo.Format = System.Windows.Forms.DateTimePickerFormat.Short
        Me.dtpTo.Margin = New System.Windows.Forms.Padding(0, 3, 8, 3)
        Me.dtpTo.Name = "dtpTo"
        Me.dtpTo.Size = New System.Drawing.Size(102, 24)

        Me.btnApply.Margin = New System.Windows.Forms.Padding(0, 0, 0, 0)
        Me.btnApply.Name = "btnApply"
        Me.btnApply.Size = New System.Drawing.Size(82, 30)
        Me.btnApply.Text = "Filter"

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvLogs)

        Me.dgvLogs.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvLogs.Name = "dgvLogs"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "ActivityLogsControl"
        Me.Size = New System.Drawing.Size(990, 520)

        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlFilterCard.ResumeLayout(False)
        Me.pnlFilterCard.PerformLayout()
        Me.flpFilters.ResumeLayout(False)
        Me.flpFilters.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        CType(Me.dgvLogs, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
    End Sub
End Class
