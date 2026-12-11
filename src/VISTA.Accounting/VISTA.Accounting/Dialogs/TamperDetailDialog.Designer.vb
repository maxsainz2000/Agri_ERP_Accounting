<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class TamperDetailDialog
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
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents pnlMetaCard As Global.VISTA.Shared.UI.VistaCardPanel
    Friend WithEvents tlpMeta As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblReceipt As System.Windows.Forms.Label
    Friend WithEvents lblReceiptVal As System.Windows.Forms.Label
    Friend WithEvents lblKind As System.Windows.Forms.Label
    Friend WithEvents lblKindVal As System.Windows.Forms.Label
    Friend WithEvents lblDetected As System.Windows.Forms.Label
    Friend WithEvents lblDetectedVal As System.Windows.Forms.Label
    Friend WithEvents lblService As System.Windows.Forms.Label
    Friend WithEvents lblServiceVal As System.Windows.Forms.Label
    Friend WithEvents lblUser As System.Windows.Forms.Label
    Friend WithEvents lblUserVal As System.Windows.Forms.Label
    Friend WithEvents lblMachine As System.Windows.Forms.Label
    Friend WithEvents lblMachineVal As System.Windows.Forms.Label
    Friend WithEvents tlpValues As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents lblExpected As System.Windows.Forms.Label
    Friend WithEvents txtExpected As System.Windows.Forms.TextBox
    Friend WithEvents lblActual As System.Windows.Forms.Label
    Friend WithEvents txtActual As System.Windows.Forms.TextBox
    Friend WithEvents lblContext As System.Windows.Forms.Label
    Friend WithEvents txtContext As System.Windows.Forms.TextBox
    Friend WithEvents btnClose As System.Windows.Forms.Button

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.lblTitle = New System.Windows.Forms.Label()
        Me.pnlMetaCard = New Global.VISTA.Shared.UI.VistaCardPanel()
        Me.tlpMeta = New System.Windows.Forms.TableLayoutPanel()
        Me.lblReceipt = New System.Windows.Forms.Label()
        Me.lblReceiptVal = New System.Windows.Forms.Label()
        Me.lblKind = New System.Windows.Forms.Label()
        Me.lblKindVal = New System.Windows.Forms.Label()
        Me.lblDetected = New System.Windows.Forms.Label()
        Me.lblDetectedVal = New System.Windows.Forms.Label()
        Me.lblService = New System.Windows.Forms.Label()
        Me.lblServiceVal = New System.Windows.Forms.Label()
        Me.lblUser = New System.Windows.Forms.Label()
        Me.lblUserVal = New System.Windows.Forms.Label()
        Me.lblMachine = New System.Windows.Forms.Label()
        Me.lblMachineVal = New System.Windows.Forms.Label()
        Me.tlpValues = New System.Windows.Forms.TableLayoutPanel()
        Me.lblExpected = New System.Windows.Forms.Label()
        Me.txtExpected = New System.Windows.Forms.TextBox()
        Me.lblActual = New System.Windows.Forms.Label()
        Me.txtActual = New System.Windows.Forms.TextBox()
        Me.lblContext = New System.Windows.Forms.Label()
        Me.txtContext = New System.Windows.Forms.TextBox()
        Me.btnClose = New System.Windows.Forms.Button()
        Me.tlpRoot.SuspendLayout()
        Me.pnlMetaCard.SuspendLayout()
        Me.tlpMeta.SuspendLayout()
        Me.tlpValues.SuspendLayout()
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
        Me.tlpRoot.Controls.Add(Me.lblTitle, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlMetaCard, 0, 1)
        Me.tlpRoot.Controls.Add(Me.tlpValues, 0, 2)
        Me.tlpRoot.Controls.Add(Me.lblContext, 0, 3)
        Me.tlpRoot.Controls.Add(Me.txtContext, 0, 4)
        Me.tlpRoot.Controls.Add(Me.btnClose, 0, 5)

        Me.lblTitle.AutoSize = True
        Me.lblTitle.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.lblTitle.Name = "lblTitle"
        Me.lblTitle.Text = "Tamper Incident Details"

        Me.pnlMetaCard.AutoSize = True
        Me.pnlMetaCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.pnlMetaCard.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlMetaCard.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.pnlMetaCard.Name = "pnlMetaCard"
        Me.pnlMetaCard.Controls.Add(Me.tlpMeta)

        Me.tlpMeta.AutoSize = True
        Me.tlpMeta.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpMeta.ColumnCount = 4
        Me.tlpMeta.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 118.0!))
        Me.tlpMeta.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tlpMeta.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 104.0!))
        Me.tlpMeta.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
        Me.tlpMeta.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpMeta.Name = "tlpMeta"
        Me.tlpMeta.RowCount = 3
        Me.tlpMeta.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpMeta.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpMeta.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpMeta.Controls.Add(Me.lblReceipt, 0, 0)
        Me.tlpMeta.Controls.Add(Me.lblReceiptVal, 1, 0)
        Me.tlpMeta.Controls.Add(Me.lblKind, 2, 0)
        Me.tlpMeta.Controls.Add(Me.lblKindVal, 3, 0)
        Me.tlpMeta.Controls.Add(Me.lblDetected, 0, 1)
        Me.tlpMeta.Controls.Add(Me.lblDetectedVal, 1, 1)
        Me.tlpMeta.Controls.Add(Me.lblService, 2, 1)
        Me.tlpMeta.Controls.Add(Me.lblServiceVal, 3, 1)
        Me.tlpMeta.Controls.Add(Me.lblUser, 0, 2)
        Me.tlpMeta.Controls.Add(Me.lblUserVal, 1, 2)
        Me.tlpMeta.Controls.Add(Me.lblMachine, 2, 2)
        Me.tlpMeta.Controls.Add(Me.lblMachineVal, 3, 2)

        For Each lbl As System.Windows.Forms.Label In {Me.lblReceipt, Me.lblKind, Me.lblDetected, Me.lblService, Me.lblUser, Me.lblMachine}
            lbl.AutoSize = True
            lbl.Margin = New System.Windows.Forms.Padding(0, 2, 4, 4)
        Next
        For Each valLbl As System.Windows.Forms.Label In {Me.lblReceiptVal, Me.lblKindVal, Me.lblDetectedVal, Me.lblServiceVal, Me.lblUserVal, Me.lblMachineVal}
            valLbl.AutoSize = True
            valLbl.Margin = New System.Windows.Forms.Padding(0, 2, 8, 4)
            valLbl.UseMnemonic = False
        Next

        Me.lblReceipt.Name = "lblReceipt"
        Me.lblReceipt.Text = "Receipt #:"
        Me.lblReceiptVal.Name = "lblReceiptVal"
        Me.lblReceiptVal.Text = "--"

        Me.lblKind.Name = "lblKind"
        Me.lblKind.Text = "Tamper Kind:"
        Me.lblKindVal.Name = "lblKindVal"
        Me.lblKindVal.Text = "--"

        Me.lblDetected.Name = "lblDetected"
        Me.lblDetected.Text = "Detected (PHT):"
        Me.lblDetectedVal.Name = "lblDetectedVal"
        Me.lblDetectedVal.Text = "--"

        Me.lblService.Name = "lblService"
        Me.lblService.Text = "Service:"
        Me.lblServiceVal.Name = "lblServiceVal"
        Me.lblServiceVal.Text = "--"

        Me.lblUser.Name = "lblUser"
        Me.lblUser.Text = "Operating User:"
        Me.lblUserVal.Name = "lblUserVal"
        Me.lblUserVal.Text = "--"

        Me.lblMachine.Name = "lblMachine"
        Me.lblMachine.Text = "Machine:"
        Me.lblMachineVal.Name = "lblMachineVal"
        Me.lblMachineVal.Text = "--"

        Me.tlpValues.AutoSize = True
        Me.tlpValues.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink
        Me.tlpValues.ColumnCount = 2
        Me.tlpValues.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 120.0!))
        Me.tlpValues.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpValues.Dock = System.Windows.Forms.DockStyle.Top
        Me.tlpValues.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.tlpValues.Name = "tlpValues"
        Me.tlpValues.RowCount = 2
        Me.tlpValues.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpValues.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize))
        Me.tlpValues.Controls.Add(Me.lblExpected, 0, 0)
        Me.tlpValues.Controls.Add(Me.txtExpected, 1, 0)
        Me.tlpValues.Controls.Add(Me.lblActual, 0, 1)
        Me.tlpValues.Controls.Add(Me.txtActual, 1, 1)

        Me.lblExpected.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblExpected.AutoSize = True
        Me.lblExpected.Margin = New System.Windows.Forms.Padding(0, 4, 6, 8)
        Me.lblExpected.Name = "lblExpected"
        Me.lblExpected.Text = "Expected Value:"

        Me.txtExpected.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtExpected.Margin = New System.Windows.Forms.Padding(0, 0, 0, 8)
        Me.txtExpected.Name = "txtExpected"
        Me.txtExpected.ReadOnly = True

        Me.lblActual.Anchor = System.Windows.Forms.AnchorStyles.Left
        Me.lblActual.AutoSize = True
        Me.lblActual.Margin = New System.Windows.Forms.Padding(0, 4, 6, 0)
        Me.lblActual.Name = "lblActual"
        Me.lblActual.Text = "Actual Value:"

        Me.txtActual.Dock = System.Windows.Forms.DockStyle.Top
        Me.txtActual.Margin = New System.Windows.Forms.Padding(0)
        Me.txtActual.Name = "txtActual"
        Me.txtActual.ReadOnly = True

        Me.lblContext.AutoSize = True
        Me.lblContext.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.lblContext.Name = "lblContext"
        Me.lblContext.Text = "Additional Context JSON:"

        Me.txtContext.Dock = System.Windows.Forms.DockStyle.Fill
        Me.txtContext.Font = New System.Drawing.Font("Consolas", 9.0!)
        Me.txtContext.Margin = New System.Windows.Forms.Padding(0, 0, 0, 10)
        Me.txtContext.Multiline = True
        Me.txtContext.Name = "txtContext"
        Me.txtContext.ReadOnly = True
        Me.txtContext.ScrollBars = System.Windows.Forms.ScrollBars.Vertical

        Me.btnClose.Anchor = System.Windows.Forms.AnchorStyles.Right
        Me.btnClose.AutoSize = True
        Me.btnClose.Margin = New System.Windows.Forms.Padding(0)
        Me.btnClose.Name = "btnClose"
        Me.btnClose.Text = "Close"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.CancelButton = Me.btnClose
        Me.ClientSize = New System.Drawing.Size(760, 520)
        Me.Controls.Add(Me.tlpRoot)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "TamperDetailDialog"
        Me.Padding = New System.Windows.Forms.Padding(18)
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Tamper Audit Details"
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpRoot.PerformLayout()
        Me.pnlMetaCard.ResumeLayout(False)
        Me.tlpMeta.ResumeLayout(False)
        Me.tlpMeta.PerformLayout()
        Me.tlpValues.ResumeLayout(False)
        Me.tlpValues.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
