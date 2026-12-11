<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ExpiryAndShrinkageCompositeControl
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
    Friend WithEvents tlpTopBar As System.Windows.Forms.TableLayoutPanel
    Friend WithEvents flpSegmented As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents pnlBodyHost As System.Windows.Forms.Panel

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.tlpRoot = New System.Windows.Forms.TableLayoutPanel()
        Me.tlpTopBar = New System.Windows.Forms.TableLayoutPanel()
        Me.flpSegmented = New System.Windows.Forms.FlowLayoutPanel()
        Me.pnlBodyHost = New System.Windows.Forms.Panel()

        Me.tlpRoot.SuspendLayout()
        Me.tlpTopBar.SuspendLayout()
        Me.SuspendLayout()

        Me.tlpRoot.ColumnCount = 1
        Me.tlpRoot.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpRoot.Name = "tlpRoot"
        Me.tlpRoot.RowCount = 2
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36.0!))
        Me.tlpRoot.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpRoot.Controls.Add(Me.tlpTopBar, 0, 0)
        Me.tlpRoot.Controls.Add(Me.pnlBodyHost, 0, 1)

        Me.tlpTopBar.ColumnCount = 1
        Me.tlpTopBar.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTopBar.Dock = System.Windows.Forms.DockStyle.Fill
        Me.tlpTopBar.Margin = New System.Windows.Forms.Padding(0, 0, 0, 4)
        Me.tlpTopBar.Name = "tlpTopBar"
        Me.tlpTopBar.RowCount = 1
        Me.tlpTopBar.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
        Me.tlpTopBar.Controls.Add(Me.flpSegmented, 0, 0)

        Me.flpSegmented.AutoSize = True
        Me.flpSegmented.Dock = System.Windows.Forms.DockStyle.Left
        Me.flpSegmented.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight
        Me.flpSegmented.Margin = New System.Windows.Forms.Padding(0)
        Me.flpSegmented.Name = "flpSegmented"
        Me.flpSegmented.WrapContents = False

        Me.pnlBodyHost.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlBodyHost.Margin = New System.Windows.Forms.Padding(0)
        Me.pnlBodyHost.Name = "pnlBodyHost"

        Me.AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        Me.Controls.Add(Me.tlpRoot)
        Me.Name = "ExpiryAndShrinkageCompositeControl"
        Me.Size = New System.Drawing.Size(1016, 560)
        Me.tlpRoot.ResumeLayout(False)
        Me.tlpTopBar.ResumeLayout(False)
        Me.tlpTopBar.PerformLayout()
        Me.ResumeLayout(False)
    End Sub
End Class
