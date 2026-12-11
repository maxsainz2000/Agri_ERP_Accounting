Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Shared.UI

Public Class CartDiscountDialog
    Private ReadOnly _maxSubtotal As Decimal

    Public ReadOnly Property DiscountAmount As Decimal
        Get
            Return nudDiscount.Value
        End Get
    End Property

    Public Sub New(maxSubtotal As Decimal, currentDiscount As Decimal)
        InitializeComponent()
        _maxSubtotal = Math.Max(0D, maxSubtotal)
        nudDiscount.Maximum = _maxSubtotal
        nudDiscount.Value = Math.Min(_maxSubtotal, Math.Max(0D, currentDiscount))
        lblMaxInfo.Text = $"Maximum allowed discount: ₱{_maxSubtotal:N2}"
        ApplyTheme()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblDiscount.Font = UiThemePalette.BodyFont
        lblDiscount.ForeColor = UiThemePalette.Text
        lblMaxInfo.Font = UiThemePalette.CaptionFont
        lblMaxInfo.ForeColor = UiThemePalette.Muted
        VistaControlStyling.StylePrimaryButton(btnApply, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub btnApply_Click(sender As Object, e As EventArgs) Handles btnApply.Click
        Dim val As Decimal = nudDiscount.Value
        If Math.Round(val, 2, MidpointRounding.ToEven) <> val Then
            UiPreviewContext.ShowWarning(Me, "Discount cannot exceed 2 decimal places.", "Cart Discount")
            Return
        End If
        If val < 0D OrElse val > _maxSubtotal Then
            UiPreviewContext.ShowWarning(Me, $"Discount must be between ₱0.00 and ₱{_maxSubtotal:N2}.", "Cart Discount")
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
