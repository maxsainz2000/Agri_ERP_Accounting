<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class VatReturnControl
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
    Friend WithEvents tlpHeader As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents lblStatusBadge As System.Windows.Forms.Label
    Friend WithEvents pnlFilters As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents flpFilters As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblYear As System.Windows.Forms.Label
    Friend WithEvents cboYear As System.Windows.Forms.ComboBox
    Friend WithEvents lblForm As System.Windows.Forms.Label
    Friend WithEvents cmbForm As System.Windows.Forms.ComboBox
    Friend WithEvents lblPeriod As System.Windows.Forms.Label
    Friend WithEvents cmbPeriod As System.Windows.Forms.ComboBox
    Friend WithEvents lblAmend As System.Windows.Forms.Label
    Friend WithEvents cmbAmendment As System.Windows.Forms.ComboBox
    Friend WithEvents tlpActions As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpActionsLeft As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnPreview As System.Windows.Forms.Button
    Friend WithEvents btnGenerate As System.Windows.Forms.Button
    Friend WithEvents btnFile As System.Windows.Forms.Button
    Friend WithEvents btnAmend As System.Windows.Forms.Button
    Friend WithEvents flpActionsRight As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnExportCsv As System.Windows.Forms.Button
    Friend WithEvents btnExportPdf As System.Windows.Forms.Button
    Friend WithEvents pnlSummaryCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpSummary As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblSummary As System.Windows.Forms.Label
    Friend WithEvents tlpPayableCallout As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblPayableCap As System.Windows.Forms.Label
    Friend WithEvents lblPayableVal As System.Windows.Forms.Label
    Friend WithEvents pnlGridCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvLines As System.Windows.Forms.DataGridView
    Friend WithEvents stateOverlay As Global.VISTA.Shared.UI.VistaStateOverlay

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.lblStatusBadge = New System.Windows.Forms.Label()
        Me.pnlFilters = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.flpFilters = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblYear = New System.Windows.Forms.Label()
        Me.cboYear = New System.Windows.Forms.ComboBox()
        Me.lblForm = New System.Windows.Forms.Label()
        Me.cmbForm = New System.Windows.Forms.ComboBox()
        Me.lblPeriod = New System.Windows.Forms.Label()
        Me.cmbPeriod = New System.Windows.Forms.ComboBox()
        Me.lblAmend = New System.Windows.Forms.Label()
        Me.cmbAmendment = New System.Windows.Forms.ComboBox()
        Me.tlpActions = New System.Windows.Forms.TableLayoutPanel()
        Me.flpActionsLeft = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnPreview = New System.Windows.Forms.Button()
        Me.btnGenerate = New System.Windows.Forms.Button()
        Me.btnFile = New System.Windows.Forms.Button()
        Me.btnAmend = New System.Windows.Forms.Button()
        Me.flpActionsRight = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnExportCsv = New System.Windows.Forms.Button()
        Me.btnExportPdf = New System.Windows.Forms.Button()
        Me.pnlSummaryCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpSummary = New System.Windows.Forms.TableLayoutPanel()
        Me.lblSummary = New System.Windows.Forms.Label()
        Me.tlpPayableCallout = New System.Windows.Forms.TableLayoutPanel()
        Me.lblPayableCap = New System.Windows.Forms.Label()
        Me.lblPayableVal = New System.Windows.Forms.Label()
        Me.pnlGridCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvLines = New System.Windows.Forms.DataGridView()
        Me.stateOverlay = New Global.VISTA.Shared.UI.VistaStateOverlay()
        Me.tlpRoot.SuspendLayout()
        Me.tlpHeader.SuspendLayout()
        Me.pnlFilters.SuspendLayout()
        Me.flpFilters.SuspendLayout()
        Me.tlpActions.SuspendLayout()
        Me.flpActionsLeft.SuspendLayout()
        Me.flpActionsRight.SuspendLayout()
        Me.pnlSummaryCard.SuspendLayout()
        Me.tlpSummary.SuspendLayout()
        Me.tlpPayableCallout.SuspendLayout()
        Me.pnlGridCard.SuspendLayout()
        CType(Me.dgvLines, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 5
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Controls.Add(Me.tlpHeader, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlFilters, 0, 1)
        Me.tlpRoot.Controls.Add(Me.tlpActions, 0, 2)
        Me.tlpRoot.Controls.Add(Me.pnlSummaryCard, 0, 3)
        Me.tlpRoot.Controls.Add(Me.pnlGridCard, 0, 4)

        Me.tlpHeader.AutoSize = True
        Me.tlpHeader.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpHeader.ColumnCount = 2
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpHeader.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.tlpHeader.Name = "tlpHeader"
        Me.tlpHeader.RowCount = 1
        Me.tlpHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpHeader.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpHeader.Controls.Add(Me.lblStatusBadge, 1, 0)

        Me.lblTitle.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblTitle.AutoSize = True
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.UseMnemonic = False
        Me.lblTitle.Text = "BIR VAT & Percentage Tax Returns"

        Me.lblStatusBadge.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.lblStatusBadge.AutoSize = True
        Me.lblStatusBadge.Margin = New System.Windows.Forms.Padding(8, 0, 0, 0)
        Me.lblStatusBadge.Padding = New System.Windows.Forms.Padding(10, 4, 10, 4)
        Me.lblStatusBadge.Name = "lblStatusBadge"
        Me.lblStatusBadge.UseMnemonic = False
        Me.lblStatusBadge.Text = "Status: Draft"

        Me.pnlFilters.AutoSize = True
        Me.pnlFilters.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlFilters.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlFilters.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.pnlFilters.Name = "pnlFilters"
        Me.pnlFilters.Controls.Add(Me.flpFilters)

        Me.flpFilters.AutoSize = True
        Me.flpFilters.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpFilters.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpFilters.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpFilters.Margin = New System.Windows.Forms.Padding(0)
        Me.flpFilters.Name = "flpFilters"
        Me.flpFilters.WrapContents = False
        Me.flpFilters.Controls.Add(Me.lblYear)
        Me.flpFilters.Controls.Add(Me.cboYear)
        Me.flpFilters.Controls.Add(Me.lblForm)
        Me.flpFilters.Controls.Add(Me.cmbForm)
        Me.flpFilters.Controls.Add(Me.lblPeriod)
        Me.flpFilters.Controls.Add(Me.cmbPeriod)
        Me.flpFilters.Controls.Add(Me.lblAmend)
        Me.flpFilters.Controls.Add(Me.cmbAmendment)

        Me.lblYear.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblYear.AutoSize = True
        Me.lblYear.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblYear.Name = "lblYear"
        Me.lblYear.Text = "Year:"

        Me.cboYear.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.cboYear.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboYear.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.cboYear.Name = "cboYear"
        Me.cboYear.Size = New System.Drawing.Size(78, 24)

        Me.lblForm.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblForm.AutoSize = True
        Me.lblForm.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblForm.Name = "lblForm"
        Me.lblForm.Text = "Form:"

        Me.cmbForm.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.cmbForm.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbForm.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.cmbForm.Name = "cmbForm"
        Me.cmbForm.Size = New System.Drawing.Size(200, 24)

        Me.lblPeriod.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblPeriod.AutoSize = True
        Me.lblPeriod.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblPeriod.Name = "lblPeriod"
        Me.lblPeriod.Text = "Period:"

        Me.cmbPeriod.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.cmbPeriod.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbPeriod.Margin = New System.Windows.Forms.Padding(0, 3, 12, 3)
        Me.cmbPeriod.Name = "cmbPeriod"
        Me.cmbPeriod.Size = New System.Drawing.Size(116, 24)

        Me.lblAmend.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblAmend.AutoSize = True
        Me.lblAmend.Margin = New System.Windows.Forms.Padding(0, 4, 6, 4)
        Me.lblAmend.Name = "lblAmend"
        Me.lblAmend.Text = "Version:"

        Me.cmbAmendment.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.cmbAmendment.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbAmendment.Margin = New System.Windows.Forms.Padding(0, 3, 0, 3)
        Me.cmbAmendment.Name = "cmbAmendment"
        Me.cmbAmendment.Size = New System.Drawing.Size(172, 24)

        Me.tlpActions.AutoSize = True
        Me.tlpActions.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpActions.ColumnCount = 2
        Me.tlpActions.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpActions.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpActions.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpActions.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.tlpActions.Name = "tlpActions"
        Me.tlpActions.RowCount = 1
        Me.tlpActions.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpActions.Controls.Add(Me.flpActionsLeft, 0, 0)
        Me.tlpActions.Controls.Add(Me.flpActionsRight, 1, 0)

        Me.flpActionsLeft.AutoSize = True
        Me.flpActionsLeft.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpActionsLeft.Dock = System.Windows.Forms.DockStyle.Fill
        Me.flpActionsLeft.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpActionsLeft.Margin = New System.Windows.Forms.Padding(0)
        Me.flpActionsLeft.Name = "flpActionsLeft"
        Me.flpActionsLeft.WrapContents = False
        Me.flpActionsLeft.Controls.Add(Me.btnPreview)
        Me.flpActionsLeft.Controls.Add(Me.btnGenerate)
        Me.flpActionsLeft.Controls.Add(Me.btnFile)
        Me.flpActionsLeft.Controls.Add(Me.btnAmend)

        Me.btnPreview.AutoSize = True
        Me.btnPreview.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnPreview.Name = "btnPreview"
        Me.btnPreview.Text = "Preview"

        Me.btnGenerate.AutoSize = True
        Me.btnGenerate.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnGenerate.Name = "btnGenerate"
        Me.btnGenerate.Text = "Generate"

        Me.btnFile.AutoSize = True
        Me.btnFile.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnFile.Name = "btnFile"
        Me.btnFile.Text = "File with BIR"

        Me.btnAmend.AutoSize = True
        Me.btnAmend.Margin = New System.Windows.Forms.Padding(0)
        Me.btnAmend.Name = "btnAmend"
        Me.btnAmend.Text = "Amend Return"

        Me.flpActionsRight.AutoSize = True
        Me.flpActionsRight.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.flpActionsRight.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpActionsRight.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpActionsRight.Margin = New System.Windows.Forms.Padding(8, 0, 0, 0)
        Me.flpActionsRight.Name = "flpActionsRight"
        Me.flpActionsRight.WrapContents = False
        Me.flpActionsRight.Controls.Add(Me.btnExportCsv)
        Me.flpActionsRight.Controls.Add(Me.btnExportPdf)

        Me.btnExportCsv.AutoSize = True
        Me.btnExportCsv.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        Me.btnExportCsv.Name = "btnExportCsv"
        Me.btnExportCsv.Text = "Export CSV"

        Me.btnExportPdf.AutoSize = True
        Me.btnExportPdf.Margin = New System.Windows.Forms.Padding(0)
        Me.btnExportPdf.Name = "btnExportPdf"
        Me.btnExportPdf.Text = "Export PDF"

        Me.pnlSummaryCard.AutoSize = True
        Me.pnlSummaryCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlSummaryCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlSummaryCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.pnlSummaryCard.Name = "pnlSummaryCard"
        Me.pnlSummaryCard.Controls.Add(Me.tlpSummary)

        Me.tlpSummary.AutoSize = True
        Me.tlpSummary.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpSummary.ColumnCount = 2
        Me.tlpSummary.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpSummary.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpSummary.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpSummary.Margin = New System.Windows.Forms.Padding(0)
        Me.tlpSummary.Name = "tlpSummary"
        Me.tlpSummary.RowCount = 1
        Me.tlpSummary.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpSummary.Controls.Add(Me.lblSummary, 0, 0)
        Me.tlpSummary.Controls.Add(Me.tlpPayableCallout, 1, 0)

        Me.lblSummary.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblSummary.AutoSize = True
        Me.lblSummary.Margin = New System.Windows.Forms.Padding(0, 0, 12, 0)
        Me.lblSummary.Name = "lblSummary"
        Me.lblSummary.UseMnemonic = False
        Me.lblSummary.Text = "Select Year, Form, and Period."

        Me.tlpPayableCallout.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.tlpPayableCallout.AutoSize = True
        Me.tlpPayableCallout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpPayableCallout.ColumnCount = 1
        Me.tlpPayableCallout.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpPayableCallout.Margin = New System.Windows.Forms.Padding(0)
        Me.tlpPayableCallout.Name = "tlpPayableCallout"
        Me.tlpPayableCallout.RowCount = 2
        Me.tlpPayableCallout.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpPayableCallout.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpPayableCallout.Visible = False
        Me.tlpPayableCallout.Controls.Add(Me.lblPayableCap, 0, 0)
        Me.tlpPayableCallout.Controls.Add(Me.lblPayableVal, 0, 1)

        Me.lblPayableCap.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.lblPayableCap.AutoSize = True
        Me.lblPayableCap.Margin = New System.Windows.Forms.Padding(0)
        Me.lblPayableCap.Name = "lblPayableCap"
        Me.lblPayableCap.Text = "Tax Payable"
        Me.lblPayableCap.UseMnemonic = False

        Me.lblPayableVal.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.lblPayableVal.AutoSize = True
        Me.lblPayableVal.Margin = New System.Windows.Forms.Padding(0)
        Me.lblPayableVal.Name = "lblPayableVal"
        Me.lblPayableVal.Text = "₱0.00"
        Me.lblPayableVal.UseMnemonic = False

        Me.pnlGridCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlGridCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlGridCard.Name = "pnlGridCard"
        Me.pnlGridCard.Controls.Add(Me.dgvLines)
        Me.pnlGridCard.Controls.Add(Me.stateOverlay)

        Me.dgvLines.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvLines.Name = "dgvLines"

        Me.stateOverlay.Dock = System.Windows.Forms.DockStyle.Fill
        Me.stateOverlay.Name = "stateOverlay"
        Me.stateOverlay.Visible = False

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "VatReturnControl"
        Me.Size = New System.Drawing.Size(1015, 574)
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpHeader.ResumeLayout(False)
        Me.tlpHeader.PerformLayout()
        Me.pnlFilters.ResumeLayout(False)
        Me.flpFilters.ResumeLayout(False)
        Me.flpFilters.PerformLayout()
        Me.tlpActions.ResumeLayout(False)
        Me.tlpActions.PerformLayout()
        Me.flpActionsLeft.ResumeLayout(False)
        Me.flpActionsLeft.PerformLayout()
        Me.flpActionsRight.ResumeLayout(False)
        Me.flpActionsRight.PerformLayout()
        Me.pnlSummaryCard.ResumeLayout(False)
        Me.pnlSummaryCard.PerformLayout()
        Me.tlpSummary.ResumeLayout(False)
        Me.tlpSummary.PerformLayout()
        Me.tlpPayableCallout.ResumeLayout(False)
        Me.tlpPayableCallout.PerformLayout()
        Me.pnlGridCard.ResumeLayout(False)
        CType(Me.dgvLines, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
    End Sub
End Class
