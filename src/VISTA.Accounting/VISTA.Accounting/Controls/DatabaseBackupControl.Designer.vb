<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class DatabaseBackupControl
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
    Friend WithEvents tblCenter As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents pnlCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpContent As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents lblSubtitle As System.Windows.Forms.Label
    Friend WithEvents lblWarning As System.Windows.Forms.Label
    Friend WithEvents btnExportBackup As System.Windows.Forms.Button
    Friend WithEvents lblStatus As System.Windows.Forms.Label
    Friend WithEvents tlpRunbookHeader As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblRunbookHeader As System.Windows.Forms.Label
    Friend WithEvents btnCopyRunbook As System.Windows.Forms.Button
    Friend WithEvents txtRunbook As System.Windows.Forms.TextBox

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tblCenter = New System.Windows.Forms.TableLayoutPanel()
        Me.pnlCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpContent = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.lblSubtitle = New System.Windows.Forms.Label()
        Me.lblWarning = New System.Windows.Forms.Label()
        Me.btnExportBackup = New System.Windows.Forms.Button()
        Me.lblStatus = New System.Windows.Forms.Label()
        Me.tlpRunbookHeader = New System.Windows.Forms.TableLayoutPanel()
        Me.lblRunbookHeader = New System.Windows.Forms.Label()
        Me.btnCopyRunbook = New System.Windows.Forms.Button()
        Me.txtRunbook = New System.Windows.Forms.TextBox()

        Me.tblCenter.SuspendLayout()
        Me.pnlCard.SuspendLayout()
        Me.tlpContent.SuspendLayout()
        Me.tlpRunbookHeader.SuspendLayout()
        Me.SuspendLayout()

        Me.tblCenter.ColumnCount = 3
        Me.tblCenter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tblCenter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 860.0!))
        Me.tblCenter.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tblCenter.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tblCenter.Name = "tblCenter"
        Me.tblCenter.RowCount = 2
        Me.tblCenter.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tblCenter.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tblCenter.Controls.Add(Me.pnlCard, 1, 0)

        Me.pnlCard.AutoSize = True
        Me.pnlCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlCard.Margin = New System.Windows.Forms.Padding(0, 12, 0, 0)
        Me.pnlCard.Name = "pnlCard"
        Me.pnlCard.Controls.Add(Me.tlpContent)

        Me.tlpContent.AutoSize = True
        Me.tlpContent.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpContent.ColumnCount = 1
        Me.tlpContent.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpContent.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpContent.Name = "tlpContent"
        Me.tlpContent.RowCount = 7
        For i As Integer = 0 To 6
            Me.tlpContent.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Next
        Me.tlpContent.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpContent.Controls.Add(Me.lblSubtitle, 0, 1)
        Me.tlpContent.Controls.Add(Me.lblWarning, 0, 2)
        Me.tlpContent.Controls.Add(Me.btnExportBackup, 0, 3)
        Me.tlpContent.Controls.Add(Me.lblStatus, 0, 4)
        Me.tlpContent.Controls.Add(Me.tlpRunbookHeader, 0, 5)
        Me.tlpContent.Controls.Add(Me.txtRunbook, 0, 6)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Database Backup (SuperAdmin)"

        Me.lblSubtitle.AutoSize = True
        Me.lblSubtitle.MaximumSize = New System.Drawing.Size(800, 0)
        Me.lblSubtitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.lblSubtitle.Name = "lblSubtitle"
        Me.lblSubtitle.Text = "Exports a consistent, single-transaction SQL snapshot of all base tables using your current Accounting database credentials (with automatic pure-MySqlConnector fallback when mysqldump is unavailable)."

        Me.lblWarning.AutoSize = True
        Me.lblWarning.MaximumSize = New System.Drawing.Size(800, 0)
        Me.lblWarning.Margin = New System.Windows.Forms.Padding(0, 0, 0, 12)
        Me.lblWarning.Padding = New System.Windows.Forms.Padding(10, 8, 10, 8)
        Me.lblWarning.Name = "lblWarning"
        Me.lblWarning.Text = "Security Notice: The exported .sql snapshot includes user accounts, Argon2id password hashes, and BIR/financial records. Store it in an encrypted or access-restricted location."

        Me.btnExportBackup.AutoSize = True
        Me.btnExportBackup.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.btnExportBackup.Name = "btnExportBackup"
        Me.btnExportBackup.Size = New System.Drawing.Size(210, 32)
        Me.btnExportBackup.Text = "Export SQL Backup..."

        Me.lblStatus.AutoSize = True
        Me.lblStatus.MaximumSize = New System.Drawing.Size(800, 0)
        Me.lblStatus.Margin = New System.Windows.Forms.Padding(0, 0, 0, 12)
        Me.lblStatus.Name = "lblStatus"
        Me.lblStatus.Text = "Ready to export."

        Me.tlpRunbookHeader.AutoSize = True
        Me.tlpRunbookHeader.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpRunbookHeader.ColumnCount = 2
        Me.tlpRunbookHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRunbookHeader.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRunbookHeader.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpRunbookHeader.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.tlpRunbookHeader.Name = "tlpRunbookHeader"
        Me.tlpRunbookHeader.RowCount = 1
        Me.tlpRunbookHeader.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpRunbookHeader.Controls.Add(Me.lblRunbookHeader, 0, 0)
        Me.tlpRunbookHeader.Controls.Add(Me.btnCopyRunbook, 1, 0)

        Me.lblRunbookHeader.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblRunbookHeader.AutoSize = True
        Me.lblRunbookHeader.Margin = New System.Windows.Forms.Padding(0, 4, 8, 4)
        Me.lblRunbookHeader.Name = "lblRunbookHeader"
        Me.lblRunbookHeader.Text = "Post-Restore Runbook (Re-apply Views, Triggers && Grants):"

        Me.btnCopyRunbook.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.btnCopyRunbook.AutoSize = True
        Me.btnCopyRunbook.Margin = New System.Windows.Forms.Padding(0)
        Me.btnCopyRunbook.Name = "btnCopyRunbook"
        Me.btnCopyRunbook.Text = "Copy Runbook"

        Me.txtRunbook.Multiline = True
        Me.txtRunbook.ReadOnly = True
        Me.txtRunbook.ScrollBars = System.Windows.Forms.ScrollBars.None
        Me.txtRunbook.Margin = New System.Windows.Forms.Padding(0)
        Me.txtRunbook.Name = "txtRunbook"
        Me.txtRunbook.Size = New System.Drawing.Size(800, 74)

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tblCenter)
        Me.Name = "DatabaseBackupControl"
        Me.Size = New System.Drawing.Size(990, 520)

        Me.tblCenter.ResumeLayout(False)
        Me.tblCenter.PerformLayout()
        Me.pnlCard.ResumeLayout(False)
        Me.pnlCard.PerformLayout()
        Me.tlpContent.ResumeLayout(False)
        Me.tlpContent.PerformLayout()
        Me.tlpRunbookHeader.ResumeLayout(False)
        Me.tlpRunbookHeader.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
