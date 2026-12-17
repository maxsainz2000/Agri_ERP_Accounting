<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class RecordPaymentDialog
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
    Friend WithEvents pnlSummaryCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpSummary As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblSummary As System.Windows.Forms.Label
    Friend WithEvents lblBalanceCaption As System.Windows.Forms.Label
    Friend WithEvents lblBalanceValue As System.Windows.Forms.Label
    Friend WithEvents tlpFields As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblAmount As System.Windows.Forms.Label
    Friend WithEvents nudAmount As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblPaymentMethod As System.Windows.Forms.Label
    Friend WithEvents cboPaymentMethod As System.Windows.Forms.ComboBox
    Friend WithEvents lblReferenceNumber As System.Windows.Forms.Label
    Friend WithEvents txtReferenceNumber As System.Windows.Forms.TextBox
    Friend WithEvents lblNotes As System.Windows.Forms.Label
    Friend WithEvents txtNotes As System.Windows.Forms.TextBox
    Friend WithEvents lblError As System.Windows.Forms.Label
    Friend WithEvents pnlSpacer As System.Windows.Forms.Panel
    Friend WithEvents flpButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnSubmit As System.Windows.Forms.Button
    Friend WithEvents btnCancel As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblHeading = New System.Windows.Forms.Label()
        Me.pnlSummaryCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpSummary = New System.Windows.Forms.TableLayoutPanel()
        Me.lblSummary = New System.Windows.Forms.Label()
        Me.lblBalanceCaption = New System.Windows.Forms.Label()
        Me.lblBalanceValue = New System.Windows.Forms.Label()
        Me.tlpFields = New System.Windows.Forms.TableLayoutPanel()
        Me.lblAmount = New System.Windows.Forms.Label()
        Me.nudAmount = New System.Windows.Forms.NumericUpDown()
        Me.lblPaymentMethod = New System.Windows.Forms.Label()
        Me.cboPaymentMethod = New System.Windows.Forms.ComboBox()
        Me.lblReferenceNumber = New System.Windows.Forms.Label()
        Me.txtReferenceNumber = New System.Windows.Forms.TextBox()
        Me.lblNotes = New System.Windows.Forms.Label()
        Me.txtNotes = New System.Windows.Forms.TextBox()
        Me.lblError = New System.Windows.Forms.Label()
        Me.pnlSpacer = New System.Windows.Forms.Panel()
        Me.flpButtons = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnSubmit = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        CType(Me.nudAmount, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.tlpRoot.SuspendLayout()
        Me.pnlSummaryCard.SuspendLayout()
        Me.tlpSummary.SuspendLayout()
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
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.Controls.Add(Me.lblHeading, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlSummaryCard, 0, 1)
        Me.tlpRoot.Controls.Add(Me.tlpFields, 0, 2)
        Me.tlpRoot.Controls.Add(Me.lblError, 0, 3)
        Me.tlpRoot.Controls.Add(Me.pnlSpacer, 0, 4)
        Me.tlpRoot.Controls.Add(Me.flpButtons, 0, 5)

        Me.lblHeading.AutoSize = True
        Me.lblHeading.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.lblHeading.Name = "lblHeading"
        Me.lblHeading.Text = "Record Accounts Payable Payment"

        Me.pnlSummaryCard.AutoSize = True
        Me.pnlSummaryCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlSummaryCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlSummaryCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 12)
        Me.pnlSummaryCard.Name = "pnlSummaryCard"
        Me.pnlSummaryCard.Controls.Add(Me.tlpSummary)

        Me.tlpSummary.AutoSize = True
        Me.tlpSummary.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpSummary.ColumnCount = 2
        Me.tlpSummary.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpSummary.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpSummary.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpSummary.Name = "tlpSummary"
        Me.tlpSummary.RowCount = 2
        Me.tlpSummary.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpSummary.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpSummary.Controls.Add(Me.lblSummary, 0, 0)
        Me.tlpSummary.SetColumnSpan(Me.lblSummary, 2)
        Me.tlpSummary.Controls.Add(Me.lblBalanceCaption, 0, 1)
        Me.tlpSummary.Controls.Add(Me.lblBalanceValue, 1, 1)

        Me.lblSummary.AutoSize = True
        Me.lblSummary.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblSummary.MaximumSize = New System.Drawing.Size(410, 0)
        Me.lblSummary.Name = "lblSummary"
        Me.lblSummary.Text = "Invoice Summary"

        Me.lblBalanceCaption.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblBalanceCaption.AutoSize = True
        Me.lblBalanceCaption.Margin = New System.Windows.Forms.Padding(0, 2, 10, 0)
        Me.lblBalanceCaption.Name = "lblBalanceCaption"
        Me.lblBalanceCaption.Text = "Remaining Balance:"

        Me.lblBalanceValue.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblBalanceValue.AutoSize = True
        Me.lblBalanceValue.Margin = New System.Windows.Forms.Padding(0)
        Me.lblBalanceValue.Name = "lblBalanceValue"
        Me.lblBalanceValue.Text = "₱0.00"

        Me.tlpFields.AutoSize = True
        Me.tlpFields.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpFields.ColumnCount = 2
        Me.tlpFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 140.0!))
        Me.tlpFields.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpFields.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpFields.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.tlpFields.Name = "tlpFields"
        Me.tlpFields.RowCount = 4
        Me.tlpFields.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFields.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFields.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFields.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpFields.Controls.Add(Me.lblAmount, 0, 0)
        Me.tlpFields.Controls.Add(Me.nudAmount, 1, 0)
        Me.tlpFields.Controls.Add(Me.lblPaymentMethod, 0, 1)
        Me.tlpFields.Controls.Add(Me.cboPaymentMethod, 1, 1)
        Me.tlpFields.Controls.Add(Me.lblReferenceNumber, 0, 2)
        Me.tlpFields.Controls.Add(Me.txtReferenceNumber, 1, 2)
        Me.tlpFields.Controls.Add(Me.lblNotes, 0, 3)
        Me.tlpFields.Controls.Add(Me.txtNotes, 1, 3)

        Me.lblAmount.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblAmount.AutoSize = True
        Me.lblAmount.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblAmount.Name = "lblAmount"
        Me.lblAmount.Text = "Payment Amount *"

        Me.nudAmount.DecimalPlaces = 2
        Me.nudAmount.Dock = System.Windows.Forms.DockStyle.Top
        Me.nudAmount.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.nudAmount.Maximum = New Decimal(New Integer() {99999999, 0, 0, 0})
        Me.nudAmount.Minimum = New Decimal(New Integer() {1, 0, 0, 131072})
        Me.nudAmount.Name = "nudAmount"
        Me.nudAmount.Size = New System.Drawing.Size(160, 24)
        Me.nudAmount.TextAlign = System.Windows.Forms.HorizontalAlignment.Right
        Me.nudAmount.ThousandsSeparator = True

        Me.lblPaymentMethod.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblPaymentMethod.AutoSize = True
        Me.lblPaymentMethod.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblPaymentMethod.Name = "lblPaymentMethod"
        Me.lblPaymentMethod.Text = "Method *"

        Me.cboPaymentMethod.Dock = System.Windows.Forms.DockStyle.Top
        Me.cboPaymentMethod.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboPaymentMethod.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.cboPaymentMethod.Name = "cboPaymentMethod"
        Me.cboPaymentMethod.Size = New System.Drawing.Size(260, 24)

        Me.lblReferenceNumber.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblReferenceNumber.AutoSize = True
        Me.lblReferenceNumber.Margin = New System.Windows.Forms.Padding(0, 4, 12, 8)
        Me.lblReferenceNumber.Name = "lblReferenceNumber"
        Me.lblReferenceNumber.Text = "Reference #"

        Me.txtReferenceNumber.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtReferenceNumber.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.txtReferenceNumber.MaxLength = 80
        Me.txtReferenceNumber.Name = "txtReferenceNumber"
        Me.txtReferenceNumber.PlaceholderText = "Check / Bank Transfer Ref (optional)"
        Me.txtReferenceNumber.Size = New System.Drawing.Size(260, 24)

        Me.lblNotes.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
        Me.lblNotes.AutoSize = True
        Me.lblNotes.Margin = New System.Windows.Forms.Padding(0, 4, 12, 0)
        Me.lblNotes.Name = "lblNotes"
        Me.lblNotes.Text = "Notes"

        Me.txtNotes.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtNotes.Margin = New System.Windows.Forms.Padding(0)
        Me.txtNotes.Multiline = True
        Me.txtNotes.Name = "txtNotes"
        Me.txtNotes.Size = New System.Drawing.Size(260, 56)

        Me.lblError.AutoSize = True
        Me.lblError.Margin = New System.Windows.Forms.Padding(0, 2, 0, 8)
        Me.lblError.MaximumSize = New System.Drawing.Size(430, 0)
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
        Me.flpButtons.Controls.Add(Me.btnSubmit)
        Me.flpButtons.Controls.Add(Me.btnCancel)

        Me.btnSubmit.AutoSize = True
        Me.btnSubmit.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnSubmit.Name = "btnSubmit"
        Me.btnSubmit.Text = "Record Payment"

        Me.btnCancel.AutoSize = True
        Me.btnCancel.Margin = New System.Windows.Forms.Padding(0)
        Me.btnCancel.Name = "btnCancel"
        Me.btnCancel.Text = "Cancel"

        Me.AcceptButton = Me.btnSubmit
        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(480, 420)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "RecordPaymentDialog"
        Me.Padding = New System.Windows.Forms.Padding(20)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Record Payment"
        CType(Me.nudAmount, System.ComponentModel.ISupportInitialize).EndInit()
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlSummaryCard.ResumeLayout(False)
        Me.pnlSummaryCard.PerformLayout()
        Me.tlpSummary.ResumeLayout(False)
        Me.tlpSummary.PerformLayout()
        Me.tlpFields.ResumeLayout(False)
        Me.tlpFields.PerformLayout()
        Me.flpButtons.ResumeLayout(False)
        Me.flpButtons.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
