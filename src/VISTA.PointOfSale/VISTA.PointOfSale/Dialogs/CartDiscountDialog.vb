Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Globalization
Imports System.Windows.Forms
Imports VISTA.Shared.UI

Public Class CartDiscountDialog
    Private ReadOnly _maxSubtotal As Decimal
    Private _acceptedDiscount As Decimal

    Public ReadOnly Property DiscountAmount As Decimal
        Get
            Return _acceptedDiscount
        End Get
    End Property

    Public Sub New(maxSubtotal As Decimal, currentDiscount As Decimal)
        InitializeComponent()
        _maxSubtotal = Math.Max(0D, maxSubtotal)
        Dim initial As Decimal = Math.Min(_maxSubtotal, Math.Max(0D, currentDiscount))
        nudDiscount.Value = initial
        _acceptedDiscount = initial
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
        lblValidationError.Font = UiThemePalette.CaptionFont
        lblValidationError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StylePrimaryButton(btnApply, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ShowValidationError(message As String)
        lblValidationError.Text = message
        lblValidationError.Visible = True
    End Sub

    Private Sub ClearValidationError()
        If lblValidationError.Visible Then
            lblValidationError.Visible = False
            lblValidationError.Text = String.Empty
        End If
    End Sub

    Private Sub nudDiscount_TextChanged(sender As Object, e As EventArgs) Handles nudDiscount.TextChanged
        ClearValidationError()
    End Sub

    Private Sub nudDiscount_ValueChanged(sender As Object, e As EventArgs) Handles nudDiscount.ValueChanged
        ClearValidationError()
    End Sub

    Private Sub btnApply_Click(sender As Object, e As EventArgs) Handles btnApply.Click
        Dim rawText As String = If(nudDiscount.Text, String.Empty).Trim().Replace("₱", String.Empty).Trim()
        Dim val As Decimal
        If String.IsNullOrEmpty(rawText) OrElse
           (Not Decimal.TryParse(rawText, NumberStyles.Number, CultureInfo.CurrentCulture, val) AndAlso
            Not Decimal.TryParse(rawText, NumberStyles.Number, CultureInfo.InvariantCulture, val)) Then
            ShowValidationError("Enter a valid discount amount.")
            Return
        End If
        If val < 0D Then
            ShowValidationError("Discount cannot be negative.")
            Return
        End If
        If val > _maxSubtotal Then
            ShowValidationError($"Discount cannot exceed subtotal (₱{_maxSubtotal:N2}).")
            Return
        End If
        If Math.Round(val, 2, MidpointRounding.ToEven) <> val Then
            ShowValidationError("Discount cannot exceed 2 decimal places.")
            Return
        End If

        ClearValidationError()
        _acceptedDiscount = val
        DialogResult = DialogResult.OK
        Close()
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub
End Class
