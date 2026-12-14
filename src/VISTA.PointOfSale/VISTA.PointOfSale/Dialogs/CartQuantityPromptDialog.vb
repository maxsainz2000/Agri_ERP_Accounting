Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Windows.Forms
Imports VISTA.Shared.UI

Public Class CartQuantityPromptDialog
    Private ReadOnly _maxAvailable As Integer

    Public ReadOnly Property SelectedQuantity As Integer
        Get
            Return CInt(nudQuantity.Value)
        End Get
    End Property

    Public Sub New(productName As String, currentQuantity As Integer, availableStock As Integer)
        InitializeComponent()
        _maxAvailable = Math.Max(1, availableStock)
        lblProduct.Text = If(String.IsNullOrWhiteSpace(productName), "Selected Item", productName.Trim())
        nudQuantity.Minimum = 1D
        nudQuantity.Maximum = CDec(_maxAvailable)
        nudQuantity.Value = CDec(Math.Max(1, Math.Min(_maxAvailable, currentQuantity)))
        lblAvailable.Text = $"Available stock: {availableStock} (Max allowed: {_maxAvailable})"
        ApplyTheme()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblProduct.Font = UiThemePalette.HeaderFont
        lblProduct.ForeColor = UiThemePalette.Text
        lblQuantity.Font = UiThemePalette.BodyFont
        lblQuantity.ForeColor = UiThemePalette.Text
        lblAvailable.Font = UiThemePalette.CaptionFont
        lblAvailable.ForeColor = UiThemePalette.Muted
        VistaControlStyling.StylePrimaryButton(btnApply, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub btnApply_Click(sender As Object, e As EventArgs) Handles btnApply.Click
        Dim qty As Integer = CInt(nudQuantity.Value)
        If qty < 1 OrElse qty > _maxAvailable Then
            UiPreviewContext.ShowWarning(Me, $"Quantity must be between 1 and {_maxAvailable}.", "Set Line Quantity")
            Return
        End If
        DialogResult = DialogResult.OK
        Close()
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub
End Class
