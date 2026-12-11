<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ShiftManagementControl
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
    Friend WithEvents tlpTopBar As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpSegmented As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnExportTools As System.Windows.Forms.Button
    Friend WithEvents pnlBodyHost As System.Windows.Forms.Panel
    Friend WithEvents tlpShiftsView As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlActiveShiftCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpActiveShift As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblShiftStatus As System.Windows.Forms.Label
    Friend WithEvents flpShiftActions As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblFloatCap As System.Windows.Forms.Label
    Friend WithEvents nudOpeningFloat As System.Windows.Forms.NumericUpDown
    Friend WithEvents btnOpenShift As System.Windows.Forms.Button
    Friend WithEvents btnCloseShift As System.Windows.Forms.Button
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvShifts As System.Windows.Forms.DataGridView

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpTopBar = New System.Windows.Forms.TableLayoutPanel()
        Me.flpSegmented = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnExportTools = New System.Windows.Forms.Button()
        Me.pnlBodyHost = New System.Windows.Forms.Panel()
        Me.tlpShiftsView = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlActiveShiftCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpActiveShift = New System.Windows.Forms.TableLayoutPanel()
        Me.lblShiftStatus = New System.Windows.Forms.Label()
        Me.flpShiftActions = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblFloatCap = New System.Windows.Forms.Label()
        Me.nudOpeningFloat = New System.Windows.Forms.NumericUpDown()
        Me.btnOpenShift = New System.Windows.Forms.Button()
        Me.btnCloseShift = New System.Windows.Forms.Button()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvShifts = New System.Windows.Forms.DataGridView()
        Me.tlpRoot.SuspendLayout()
        Me.tlpTopBar.SuspendLayout()
        Me.pnlBodyHost.SuspendLayout()
        Me.tlpShiftsView.SuspendLayout()
        Me.pnlActiveShiftCard.SuspendLayout()
        Me.tlpActiveShift.SuspendLayout()
        Me.flpShiftActions.SuspendLayout()
        CType(Me.nudOpeningFloat, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pnlGridCard.SuspendLayout()
        CType(Me.dgvShifts, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 2
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Controls.Add(Me.tlpTopBar, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlBodyHost, 0, 1)

        Me.tlpTopBar.AutoSize = True
        Me.tlpTopBar.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpTopBar.ColumnCount = 2
        Me.tlpTopBar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTopBar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTopBar.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpTopBar.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.tlpTopBar.Name = "tlpTopBar"
        Me.tlpTopBar.RowCount = 1
        Me.tlpTopBar.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpTopBar.Controls.Add(Me.flpSegmented, 0, 0)
        Me.tlpTopBar.Controls.Add(Me.btnExportTools, 1, 0)

        Me.flpSegmented.AutoSize = True
        Me.flpSegmented.Dock = System.Windows.Forms.DockStyle.Left
        Me.flpSegmented.Name = "flpSegmented"

        Me.btnExportTools.AutoSize = True
        Me.btnExportTools.Dock = System.Windows.Forms.DockStyle.Right
        Me.btnExportTools.Name = "btnExportTools"
        Me.btnExportTools.Text = "Export / Tools ▾"

        Me.pnlBodyHost.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlBodyHost.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlBodyHost.Name = "pnlBodyHost"
        Me.pnlBodyHost.Controls.Add(Me.tlpShiftsView)

        Me.tlpShiftsView.ColumnCount = 1
        Me.tlpShiftsView.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpShiftsView.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpShiftsView.Name = "tlpShiftsView"
        Me.tlpShiftsView.RowCount = 2
        Me.tlpShiftsView.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpShiftsView.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpShiftsView.Controls.Add(Me.pnlActiveShiftCard, 0, 0)
        Me.tlpShiftsView.Controls.Add(Me.pnlGridCard, 0, 1)

        Me.pnlActiveShiftCard.AutoSize = True
        Me.pnlActiveShiftCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlActiveShiftCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlActiveShiftCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlActiveShiftCard.Name = "pnlActiveShiftCard"
        Me.pnlActiveShiftCard.Controls.Add(Me.tlpActiveShift)

        Me.tlpActiveShift.AutoSize = True
        Me.tlpActiveShift.ColumnCount = 2
        Me.tlpActiveShift.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpActiveShift.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpActiveShift.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpActiveShift.Name = "tlpActiveShift"
        Me.tlpActiveShift.RowCount = 1
        Me.tlpActiveShift.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpActiveShift.Controls.Add(Me.lblShiftStatus, 0, 0)
        Me.tlpActiveShift.Controls.Add(Me.flpShiftActions, 1, 0)

        Me.lblShiftStatus.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblShiftStatus.AutoSize = True
        Me.lblShiftStatus.Name = "lblShiftStatus"
        Me.lblShiftStatus.Text = "No active cashier shift open."

        Me.flpShiftActions.AutoSize = True
        Me.flpShiftActions.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpShiftActions.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpShiftActions.Name = "flpShiftActions"
        Me.flpShiftActions.WrapContents = False
        Me.flpShiftActions.Controls.Add(Me.lblFloatCap)
        Me.flpShiftActions.Controls.Add(Me.nudOpeningFloat)
        Me.flpShiftActions.Controls.Add(Me.btnOpenShift)
        Me.flpShiftActions.Controls.Add(Me.btnCloseShift)

        Me.lblFloatCap.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblFloatCap.AutoSize = True
        Me.lblFloatCap.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblFloatCap.Name = "lblFloatCap"
        Me.lblFloatCap.Text = "Opening Float:"

        Me.nudOpeningFloat.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.nudOpeningFloat.DecimalPlaces = 2
        Me.nudOpeningFloat.Margin = New System.Windows.Forms.Padding(0, 2, 8, 2)
        Me.nudOpeningFloat.Maximum = New Decimal(New Integer() {99999999, 0, 0, 0})
        Me.nudOpeningFloat.Name = "nudOpeningFloat"
        Me.nudOpeningFloat.Size = New System.Drawing.Size(120, 24)
        Me.nudOpeningFloat.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        Me.nudOpeningFloat.Value = New Decimal(New Integer() {2000, 0, 0, 0})

        Me.btnOpenShift.AutoSize = True
        Me.btnOpenShift.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnOpenShift.Name = "btnOpenShift"
        Me.btnOpenShift.Text = "Open Shift"

        Me.btnCloseShift.AutoSize = True
        Me.btnCloseShift.Name = "btnCloseShift"
        Me.btnCloseShift.Text = "Close Shift (Z-Reading)..."

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvShifts)

        Me.dgvShifts.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvShifts.Name = "dgvShifts"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "ShiftManagementControl"
        Me.Size = New System.Drawing.Size(1015, 567)
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpTopBar.ResumeLayout(False)
        Me.tlpTopBar.PerformLayout()
        Me.pnlBodyHost.ResumeLayout(False)
        Me.tlpShiftsView.ResumeLayout(False)
        Me.tlpShiftsView.PerformLayout()
        Me.pnlActiveShiftCard.ResumeLayout(False)
        Me.pnlActiveShiftCard.PerformLayout()
        Me.tlpActiveShift.ResumeLayout(False)
        Me.tlpActiveShift.PerformLayout()
        Me.flpShiftActions.ResumeLayout(False)
        Me.flpShiftActions.PerformLayout()
        CType(Me.nudOpeningFloat, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pnlGridCard.ResumeLayout(False)
        CType(Me.dgvShifts, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
    End Sub
End Class
