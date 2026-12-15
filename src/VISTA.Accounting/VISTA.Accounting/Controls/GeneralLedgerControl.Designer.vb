<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class GeneralLedgerControl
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
    Friend WithEvents flpActions As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnAdjustingEntry As System.Windows.Forms.Button
    Friend WithEvents btnReverseEntry As System.Windows.Forms.Button
    Friend WithEvents btnExportTools As System.Windows.Forms.Button
    Friend WithEvents pnlFilters As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents flpFilters As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents lblAccount As System.Windows.Forms.Label
    Friend WithEvents cboAccount As System.Windows.Forms.ComboBox
    Friend WithEvents lblTbMode As System.Windows.Forms.Label
    Friend WithEvents cboTbMode As System.Windows.Forms.ComboBox
    Friend WithEvents lblEntryType As System.Windows.Forms.Label
    Friend WithEvents cboEntryType As System.Windows.Forms.ComboBox
    Friend WithEvents lblFrom As System.Windows.Forms.Label
    Friend WithEvents dtpFrom As System.Windows.Forms.DateTimePicker
    Friend WithEvents lblTo As System.Windows.Forms.Label
    Friend WithEvents dtpTo As System.Windows.Forms.DateTimePicker
    Friend WithEvents btnApplyFilter As System.Windows.Forms.Button
    Friend WithEvents lblStatusSummary As System.Windows.Forms.Label
    Friend WithEvents pnlBodyHost As System.Windows.Forms.Panel
    Friend WithEvents tlpJournalSplit As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlEntriesCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvEntries As System.Windows.Forms.DataGridView
    Friend WithEvents pnlLinesCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvLines As System.Windows.Forms.DataGridView
    Friend WithEvents pnlSingleCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents dgvSingle As System.Windows.Forms.DataGridView

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpTopBar = New System.Windows.Forms.TableLayoutPanel()
        Me.flpSegmented = New System.Windows.Forms.FlowLayoutPanel()
        Me.flpActions = New System.Windows.Forms.FlowLayoutPanel()
        Me.btnAdjustingEntry = New System.Windows.Forms.Button()
        Me.btnReverseEntry = New System.Windows.Forms.Button()
        Me.btnExportTools = New System.Windows.Forms.Button()
        Me.pnlFilters = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.flpFilters = New System.Windows.Forms.FlowLayoutPanel()
        Me.lblAccount = New System.Windows.Forms.Label()
        Me.cboAccount = New System.Windows.Forms.ComboBox()
        Me.lblTbMode = New System.Windows.Forms.Label()
        Me.cboTbMode = New System.Windows.Forms.ComboBox()
        Me.lblEntryType = New System.Windows.Forms.Label()
        Me.cboEntryType = New System.Windows.Forms.ComboBox()
        Me.lblFrom = New System.Windows.Forms.Label()
        Me.dtpFrom = New System.Windows.Forms.DateTimePicker()
        Me.lblTo = New System.Windows.Forms.Label()
        Me.dtpTo = New System.Windows.Forms.DateTimePicker()
        Me.btnApplyFilter = New System.Windows.Forms.Button()
        Me.lblStatusSummary = New System.Windows.Forms.Label()
        Me.pnlBodyHost = New System.Windows.Forms.Panel()
        Me.tlpJournalSplit = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlEntriesCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvEntries = New System.Windows.Forms.DataGridView()
        Me.pnlLinesCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvLines = New System.Windows.Forms.DataGridView()
        Me.pnlSingleCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.dgvSingle = New System.Windows.Forms.DataGridView()
        Me.tlpRoot.SuspendLayout()
        Me.tlpTopBar.SuspendLayout()
        Me.flpActions.SuspendLayout()
        Me.pnlFilters.SuspendLayout()
        Me.flpFilters.SuspendLayout()
        Me.pnlBodyHost.SuspendLayout()
        Me.tlpJournalSplit.SuspendLayout()
        Me.pnlEntriesCard.SuspendLayout()
        CType(Me.dgvEntries, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pnlLinesCard.SuspendLayout()
        CType(Me.dgvLines, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.pnlSingleCard.SuspendLayout()
        CType(Me.dgvSingle, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 4
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Controls.Add(Me.tlpTopBar, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlFilters, 0, 1)
        Me.tlpRoot.Controls.Add(Me.lblStatusSummary, 0, 2)
        Me.tlpRoot.Controls.Add(Me.pnlBodyHost, 0, 3)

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
        Me.tlpTopBar.Controls.Add(Me.flpActions, 1, 0)

        Me.flpSegmented.AutoSize = True
        Me.flpSegmented.Dock = System.Windows.Forms.DockStyle.Left
        Me.flpSegmented.Name = "flpSegmented"

        Me.flpActions.AutoSize = True
        Me.flpActions.Dock = System.Windows.Forms.DockStyle.Right
        Me.flpActions.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpActions.Margin = New System.Windows.Forms.Padding(0)
        Me.flpActions.Name = "flpActions"
        Me.flpActions.WrapContents = False
        Me.flpActions.Controls.Add(Me.btnAdjustingEntry)
        Me.flpActions.Controls.Add(Me.btnReverseEntry)
        Me.flpActions.Controls.Add(Me.btnExportTools)

        Me.btnAdjustingEntry.AutoSize = True
        Me.btnAdjustingEntry.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnAdjustingEntry.Name = "btnAdjustingEntry"
        Me.btnAdjustingEntry.Text = "+ Adjusting Entry..."

        Me.btnReverseEntry.AutoSize = True
        Me.btnReverseEntry.Margin = New System.Windows.Forms.Padding(0, 0, 6, 0)
        Me.btnReverseEntry.Name = "btnReverseEntry"
        Me.btnReverseEntry.Text = "Reverse Selected JE..."

        Me.btnExportTools.AutoSize = True
        Me.btnExportTools.Margin = New System.Windows.Forms.Padding(0)
        Me.btnExportTools.Name = "btnExportTools"
        Me.btnExportTools.Text = "Export / Tools ▾"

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
        Me.flpFilters.Name = "flpFilters"
        Me.flpFilters.WrapContents = False
        Me.flpFilters.Controls.Add(Me.lblAccount)
        Me.flpFilters.Controls.Add(Me.cboAccount)
        Me.flpFilters.Controls.Add(Me.lblTbMode)
        Me.flpFilters.Controls.Add(Me.cboTbMode)
        Me.flpFilters.Controls.Add(Me.lblEntryType)
        Me.flpFilters.Controls.Add(Me.cboEntryType)
        Me.flpFilters.Controls.Add(Me.lblFrom)
        Me.flpFilters.Controls.Add(Me.dtpFrom)
        Me.flpFilters.Controls.Add(Me.lblTo)
        Me.flpFilters.Controls.Add(Me.dtpTo)
        Me.flpFilters.Controls.Add(Me.btnApplyFilter)

        Me.lblAccount.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblAccount.AutoSize = True
        Me.lblAccount.Margin = New System.Windows.Forms.Padding(0, 4, 4, 4)
        Me.lblAccount.Name = "lblAccount"
        Me.lblAccount.Text = "Account:"

        Me.cboAccount.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.cboAccount.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboAccount.Margin = New System.Windows.Forms.Padding(0, 2, 10, 2)
        Me.cboAccount.Name = "cboAccount"
        Me.cboAccount.Size = New System.Drawing.Size(210, 24)

        Me.lblTbMode.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblTbMode.AutoSize = True
        Me.lblTbMode.Margin = New System.Windows.Forms.Padding(0, 4, 4, 4)
        Me.lblTbMode.Name = "lblTbMode"
        Me.lblTbMode.Text = "Stage:"

        Me.cboTbMode.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.cboTbMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboTbMode.Margin = New System.Windows.Forms.Padding(0, 2, 10, 2)
        Me.cboTbMode.Name = "cboTbMode"
        Me.cboTbMode.Size = New System.Drawing.Size(130, 24)

        Me.lblEntryType.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblEntryType.AutoSize = True
        Me.lblEntryType.Margin = New System.Windows.Forms.Padding(0, 4, 4, 4)
        Me.lblEntryType.Name = "lblEntryType"
        Me.lblEntryType.Text = "Type:"

        Me.cboEntryType.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.cboEntryType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboEntryType.Margin = New System.Windows.Forms.Padding(0, 2, 10, 2)
        Me.cboEntryType.Name = "cboEntryType"
        Me.cboEntryType.Size = New System.Drawing.Size(115, 24)

        Me.lblFrom.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblFrom.AutoSize = True
        Me.lblFrom.Margin = New System.Windows.Forms.Padding(0, 4, 4, 4)
        Me.lblFrom.Name = "lblFrom"
        Me.lblFrom.Text = "From:"

        Me.dtpFrom.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.dtpFrom.Format = System.Windows.Forms.DateTimePickerFormat.Short
        Me.dtpFrom.Margin = New System.Windows.Forms.Padding(0, 2, 8, 2)
        Me.dtpFrom.Name = "dtpFrom"
        Me.dtpFrom.Size = New System.Drawing.Size(108, 24)

        Me.lblTo.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblTo.AutoSize = True
        Me.lblTo.Margin = New System.Windows.Forms.Padding(0, 4, 4, 4)
        Me.lblTo.Name = "lblTo"
        Me.lblTo.Text = "To:"

        Me.dtpTo.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.dtpTo.Format = System.Windows.Forms.DateTimePickerFormat.Short
        Me.dtpTo.Margin = New System.Windows.Forms.Padding(0, 2, 10, 2)
        Me.dtpTo.Name = "dtpTo"
        Me.dtpTo.Size = New System.Drawing.Size(108, 24)

        Me.btnApplyFilter.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.btnApplyFilter.AutoSize = True
        Me.btnApplyFilter.Margin = New System.Windows.Forms.Padding(0)
        Me.btnApplyFilter.Name = "btnApplyFilter"
        Me.btnApplyFilter.Text = "Load"

        Me.lblStatusSummary.AutoSize = True
        Me.lblStatusSummary.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.lblStatusSummary.Name = "lblStatusSummary"
        Me.lblStatusSummary.Text = "General Ledger ready."

        Me.pnlBodyHost.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlBodyHost.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlBodyHost.Name = "pnlBodyHost"
        Me.pnlBodyHost.Controls.Add(Me.tlpJournalSplit)
        Me.pnlBodyHost.Controls.Add(Me.pnlSingleCard)

        Me.tlpJournalSplit.ColumnCount = 1
        Me.tlpJournalSplit.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpJournalSplit.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpJournalSplit.Name = "tlpJournalSplit"
        Me.tlpJournalSplit.RowCount = 2
        Me.tlpJournalSplit.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 58.0!))
        Me.tlpJournalSplit.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 42.0!))
        Me.tlpJournalSplit.Controls.Add(Me.pnlEntriesCard, 0, 0)
        Me.tlpJournalSplit.Controls.Add(Me.pnlLinesCard, 0, 1)

        Me.pnlEntriesCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlEntriesCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 6)
        Me.pnlEntriesCard.Name = "pnlEntriesCard"
        Me.pnlEntriesCard.Controls.Add(Me.dgvEntries)

        Me.dgvEntries.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvEntries.Name = "dgvEntries"

        Me.pnlLinesCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlLinesCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlLinesCard.Name = "pnlLinesCard"
        Me.pnlLinesCard.Controls.Add(Me.dgvLines)

        Me.dgvLines.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvLines.Name = "dgvLines"

        Me.pnlSingleCard.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlSingleCard.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlSingleCard.Name = "pnlSingleCard"
        Me.pnlSingleCard.Visible = False
        Me.pnlSingleCard.Controls.Add(Me.dgvSingle)

        Me.dgvSingle.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvSingle.Name = "dgvSingle"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "GeneralLedgerControl"
        Me.Size = New System.Drawing.Size(1015, 567)
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.tlpTopBar.ResumeLayout(False)
        Me.tlpTopBar.PerformLayout()
        Me.flpActions.ResumeLayout(False)
        Me.flpActions.PerformLayout()
        Me.pnlFilters.ResumeLayout(False)
        Me.pnlFilters.PerformLayout()
        Me.flpFilters.ResumeLayout(False)
        Me.flpFilters.PerformLayout()
        Me.pnlBodyHost.ResumeLayout(False)
        Me.tlpJournalSplit.ResumeLayout(False)
        Me.pnlEntriesCard.ResumeLayout(False)
        CType(Me.dgvEntries, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pnlLinesCard.ResumeLayout(False)
        CType(Me.dgvLines, System.ComponentModel.ISupportInitialize).EndInit()
        Me.pnlSingleCard.ResumeLayout(False)
        CType(Me.dgvSingle, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
    End Sub
End Class
