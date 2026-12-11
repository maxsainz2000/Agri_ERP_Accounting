Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Shared.UI

Public Class ConcurrencyConflictForm
    Public Sub New(Optional detailMessage As String = Nothing)
        InitializeComponent()
        BackColor = UiThemePalette.Surface
        tlpRoot.BackColor = UiThemePalette.Surface
        flpButtons.BackColor = UiThemePalette.Surface
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.DangerText
        lblMessage.Font = UiThemePalette.BodyFont
        lblMessage.ForeColor = UiThemePalette.Text
        If Not String.IsNullOrWhiteSpace(detailMessage) Then
            lblMessage.Text = detailMessage
        End If
        VistaControlStyling.StylePrimaryButton(btnRefresh, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        DialogResult = DialogResult.Retry
        Close()
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub
End Class
