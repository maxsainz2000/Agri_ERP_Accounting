<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ShiftCloseDialog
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
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents pnlSummaryCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents lblXSummary As System.Windows.Forms.Label
    Friend WithEvents tlpFields As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblExpectedCap As System.Windows.Forms.Label
    Friend WithEvents lblExpectedVal As System.Windows.Forms.Label
    Friend WithEvents lblCountedCap As System.Windows.Forms.Label
    Friend WithEvents nudClosingFloat As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblVarianceCap As System.Windows.Forms.Label
    Friend WithEvents lblVarianceVal As System.Windows.Forms.Label
    Friend WithEvents lblNotesCap As System.Windows.Forms.Label
    Friend WithEvents txtNotes As System.Windows.Forms.TextBox
    Friend WithEvents pnlBlockingCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpBlocking As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblBlockingWarning As System.Windows.Forms.Label
    Friend WithEvents dgvBlocking As System.Windows.Forms.DataGridView
    Friend WithEvents btnOverridePending As System.Windows.Forms.Button
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnCloseShift As System.Windows.Forms.Button
    Friend WithEvents btnCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.pnlSummaryCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.lblXSummary = New System.Windows.Forms.Label()
        Me.tlpFields = New System.Windows.Forms.TableLayoutPanel()
        Me.lblExpectedCap = New System.Windows.Forms.Label()
        Me.lblExpectedVal = New System.Windows.Forms.Label()
        Me.lblCountedCap = New System.Windows.Forms.Label()
        Me.nudClosingFloat = New System.Windows.Forms.NumericUpDown()
        Me.lblVarianceCap = New System.Windows.Forms.Label()
        Me.lblVarianceVal = New System.Windows.Forms.Label()
        Me.lblNotesCap = New System.Windows.Forms.Label()
        Me.txtNotes = New System.Windows.Forms.TextBox()
        Me.pnlBlockingCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpBlocking = New System.Windows.Forms.TableLayoutPanel()
        Me.lblBlockingWarning = New System.Windows.Forms.Label()
        Me.dgvBlocking = New System.Windows.Forms.DataGridView()
        Me.btnOverridePending = New System.Windows.Forms.Button()
        Me.lblError = New System.Windows.Forms.Label()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnCloseShift = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        Me.tlpRoot.SuspendLayout()
        Me.pnlSummaryCard.SuspendLayout()
        Me.tlpFields.SuspendLayout()
        CType(Me.nudClosingFloat, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pnlBlockingCard.SuspendLayout()
        Me.tlpBlocking.SuspendLayout()
        CType(Me.dgvBlocking, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.flpButtons.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.Padding = New System.Windows.Forms.Padding(16)
        Me.tlpRoot.RowCount = 6
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlSummaryCard, 0, 1)
        Me.tlpRoot.Controls.Add(Me.tlpFields, 0, 2)
        Me.tlpRoot.Controls.Add(Me.pnlBlockingCard, 0, 3)
        Me.tlpRoot.Controls.Add(Me.lblError, 0, 4)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 5)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Close Cashier Shift (Z-Reading)"

        Me.pnlSummaryCard.AutoSize = True
        Me.pnlSummaryCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlSummaryCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlSummaryCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.pnlSummaryCard.Name = "pnlSummaryCard"
        Me.pnlSummaryCard.Controls.Add(Me.lblXSummary)

        Me.lblXSummary.AutoSize = True
        Me.lblXSummary.Dock = System.Windows.Forms.DockStyle.Fill
        Me.lblXSummary.MaximumSize = New System.Drawing.Size(640, 0)
        Me.lblXSummary.Name = "lblXSummary"
        Me.lblXSummary.Text = "Loading shift totals..."

        Me.tlpFields.AutoSize = True
        Me.tlpFields.ColumnCount = 2
        Me.tlpFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 165.0!))
        Me.tlpFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpFields.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpFields.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.tlpFields.Name = "tlpFields"
        Me.tlpFields.RowCount = 4
        Me.tlpFields.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFields.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFields.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFields.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFields.Controls.Add(Me.lblExpectedCap, 0, 0)
        Me.tlpFields.Controls.Add(Me.lblExpectedVal, 1, 0)
        Me.tlpFields.Controls.Add(Me.lblCountedCap, 0, 1)
        Me.tlpFields.Controls.Add(Me.nudClosingFloat, 1, 1)
        Me.tlpFields.Controls.Add(Me.lblVarianceCap, 0, 2)
        Me.tlpFields.Controls.Add(Me.lblVarianceVal, 1, 2)
        Me.tlpFields.Controls.Add(Me.lblNotesCap, 0, 3)
        Me.tlpFields.Controls.Add(Me.txtNotes, 1, 3)

        Me.lblExpectedCap.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblExpectedCap.AutoSize = True
        Me.lblExpectedCap.Margin = New System.Windows.Forms.Padding(0, 4, 8, 6)
        Me.lblExpectedCap.Name = "lblExpectedCap"
        Me.lblExpectedCap.Text = "Expected Cash:"

        Me.lblExpectedVal.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblExpectedVal.AutoSize = True
        Me.lblExpectedVal.Margin = New System.Windows.Forms.Padding(0, 4, 0, 6)
        Me.lblExpectedVal.Name = "lblExpectedVal"
        Me.lblExpectedVal.Text = "₱0.00"

        Me.lblCountedCap.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblCountedCap.AutoSize = True
        Me.lblCountedCap.Margin = New System.Windows.Forms.Padding(0, 4, 8, 6)
        Me.lblCountedCap.Name = "lblCountedCap"
        Me.lblCountedCap.Text = "Counted Closing Float *:"

        Me.nudClosingFloat.DecimalPlaces = 2
        Me.nudClosingFloat.Dock = System.Windows.Forms.DockStyle.Left
        Me.nudClosingFloat.Margin = New System.Windows.Forms.Padding(0, 2, 0, 6)
        Me.nudClosingFloat.Maximum = New Decimal(New Integer() {99999999, 0, 0, 0})
        Me.nudClosingFloat.Name = "nudClosingFloat"
        Me.nudClosingFloat.Size = New System.Drawing.Size(180, 24)
        Me.nudClosingFloat.TextAlign = System.Windows.Forms.HorizontalAlignment.Right

        Me.lblVarianceCap.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblVarianceCap.AutoSize = True
        Me.lblVarianceCap.Margin = New System.Windows.Forms.Padding(0, 4, 8, 6)
        Me.lblVarianceCap.Name = "lblVarianceCap"
        Me.lblVarianceCap.Text = "Cash Short / Over:"

        Me.lblVarianceVal.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblVarianceVal.AutoSize = True
        Me.lblVarianceVal.Margin = New System.Windows.Forms.Padding(0, 4, 0, 6)
        Me.lblVarianceVal.Name = "lblVarianceVal"
        Me.lblVarianceVal.Text = "₱0.00 (Exact)"

        Me.lblNotesCap.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblNotesCap.AutoSize = True
        Me.lblNotesCap.Margin = New System.Windows.Forms.Padding(0, 4, 8, 4)
        Me.lblNotesCap.Name = "lblNotesCap"
        Me.lblNotesCap.Text = "Shift Close Notes:"

        Me.txtNotes.Dock = System.Windows.Forms.DockStyle.Fill
        Me.txtNotes.Margin = New System.Windows.Forms.Padding(0, 2, 0, 4)
        Me.txtNotes.Name = "txtNotes"
        Me.txtNotes.PlaceholderText = "Optional variance or handover notes..."

        Me.pnlBlockingCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlBlockingCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlBlockingCard.Name = "pnlBlockingCard"
        Me.pnlBlockingCard.Visible = False
        Me.pnlBlockingCard.Controls.Add(Me.tlpBlocking)

        Me.tlpBlocking.ColumnCount = 1
        Me.tlpBlocking.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpBlocking.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpBlocking.Name = "tlpBlocking"
        Me.tlpBlocking.RowCount = 3
        Me.tlpBlocking.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpBlocking.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpBlocking.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpBlocking.Controls.Add(Me.lblBlockingWarning, 0, 0)
        Me.tlpBlocking.Controls.Add(Me.dgvBlocking, 0, 1)
        Me.tlpBlocking.Controls.Add(Me.btnOverridePending, 0, 2)

        Me.lblBlockingWarning.AutoSize = True
        Me.lblBlockingWarning.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblBlockingWarning.Name = "lblBlockingWarning"
        Me.lblBlockingWarning.Text = "Blocking E-Wallet Intents Detected"

        Me.dgvBlocking.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvBlocking.Name = "dgvBlocking"

        Me.btnOverridePending.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.btnOverridePending.AutoSize = True
        Me.btnOverridePending.Margin = New System.Windows.Forms.Padding(0, 6, 0, 0)
        Me.btnOverridePending.Name = "btnOverridePending"
        Me.btnOverridePending.Text = "Manager Override Cancel Pending..."

        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblError.Name = "lblError"
        Me.lblError.Visible = False

        Me.flpButtons.AutoSize = True
        Me.flpButtons.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpButtons.Name = "flpButtons"
        Me.flpButtons.WrapContents = False
        Me.flpButtons.Controls.Add(Me.btnCloseShift)
        Me.flpButtons.Controls.Add(Me.btnCancel)

        Me.btnCloseShift.AutoSize = True
        Me.btnCloseShift.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnCloseShift.Name = "btnCloseShift"
        Me.btnCloseShift.Text = "Close Shift & Issue Z-Reading"

        Me.btnCancel.AutoSize = True
        Me.btnCancel.Name = "btnCancel"
        Me.btnCancel.Text = "Cancel"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(720, 520)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "ShiftCloseDialog"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Close Cashier Shift"
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlSummaryCard.ResumeLayout(False)
        Me.pnlSummaryCard.PerformLayout()
        Me.tlpFields.ResumeLayout(False)
        Me.tlpFields.PerformLayout()
        CType(Me.nudClosingFloat, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pnlBlockingCard.ResumeLayout(False)
        Me.tlpBlocking.ResumeLayout(False)
        Me.tlpBlocking.PerformLayout()
        CType(Me.dgvBlocking, System.ComponentModel.ISupportInitialize).EndInit()
        Me.flpButtons.ResumeLayout(False)
        Me.ResumeLayout(False)
    End Sub
End Class
