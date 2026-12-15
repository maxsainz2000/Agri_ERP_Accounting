Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Shared.UI

Public Class CartDiscountDialog
    Private ReadOnly _maxSubtotal As Decimal
    Private _isInitializing As Boolean = True

    Public Shared ReadOnly Categories As String() = {
        "Manual",
        "Bulk / Wholesale",
        "Seasonal Promo",
        "Loyalty / Suki",
        "Clearance / Damaged"
    }

    Public ReadOnly Property DiscountAmount As Decimal
        Get
            Return ComputePesoDiscount()
        End Get
    End Property

    Public ReadOnly Property DiscountCategory As String
        Get
            Dim sel As String = TryCast(cboCategory.SelectedItem, String)
            Return If(String.IsNullOrWhiteSpace(sel), "Manual", sel.Trim())
        End Get
    End Property

    Public Sub New(maxSubtotal As Decimal, currentDiscount As Decimal, Optional currentCategory As String = "Manual")
        InitializeComponent()
        _maxSubtotal = Math.Max(0D, maxSubtotal)
        cboCategory.Items.AddRange(Categories)
        Dim catIdx As Integer = Array.FindIndex(Categories, Function(c) String.Equals(c, If(currentCategory, String.Empty).Trim(), StringComparison.OrdinalIgnoreCase))
        cboCategory.SelectedIndex = If(catIdx >= 0, catIdx, 0)

        rdoAmount.Checked = True
        nudDiscount.Maximum = _maxSubtotal
        nudDiscount.Value = Math.Min(_maxSubtotal, Math.Max(0D, currentDiscount))
        lblMaxInfo.Text = $"Maximum allowed discount: ₱{_maxSubtotal:N2}"
        _isInitializing = False
        UpdateComputedLabel()
        ApplyTheme()
    End Sub

    Private Function ComputePesoDiscount() As Decimal
        If rdoPercent.Checked Then
            Dim pct As Decimal = Math.Min(100D, Math.Max(0D, nudDiscount.Value))
            Return Math.Min(_maxSubtotal, Math.Max(0D, Math.Round(_maxSubtotal * (pct / 100D), 2, MidpointRounding.ToEven)))
        End If
        Return Math.Min(_maxSubtotal, Math.Max(0D, nudDiscount.Value))
    End Function

    Private Sub UpdateComputedLabel()
        lblComputedAmount.Text = $"Computed Discount: ₱{ComputePesoDiscount():N2}"
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblCategory.Font = UiThemePalette.BodyFont
        lblCategory.ForeColor = UiThemePalette.Text
        lblMode.Font = UiThemePalette.BodyFont
        lblMode.ForeColor = UiThemePalette.Text
        rdoAmount.Font = UiThemePalette.BodyFont
        rdoAmount.ForeColor = UiThemePalette.Text
        rdoPercent.Font = UiThemePalette.BodyFont
        rdoPercent.ForeColor = UiThemePalette.Text
        lblDiscount.Font = UiThemePalette.BodyFont
        lblDiscount.ForeColor = UiThemePalette.Text
        lblComputedAmount.Font = UiThemePalette.HeaderFont
        lblComputedAmount.ForeColor = UiThemePalette.Primary
        lblMaxInfo.Font = UiThemePalette.CaptionFont
        lblMaxInfo.ForeColor = UiThemePalette.Muted
        VistaControlStyling.StylePrimaryButton(btnApply, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub DiscountMode_CheckedChanged(sender As Object, e As EventArgs) Handles rdoAmount.CheckedChanged, rdoPercent.CheckedChanged
        If _isInitializing Then Return
        Dim rdo As RadioButton = TryCast(sender, RadioButton)
        If rdo Is Nothing OrElse Not rdo.Checked Then Return

        _isInitializing = True
        Try
            If rdo Is rdoPercent Then
                Dim currentPeso As Decimal = Math.Min(_maxSubtotal, Math.Max(0D, nudDiscount.Value))
                lblDiscount.Text = "Discount Percent (%):"
                nudDiscount.Maximum = 100D
                nudDiscount.Value = If(_maxSubtotal > 0D, Math.Min(100D, Math.Round((currentPeso * 100D) / _maxSubtotal, 2, MidpointRounding.ToEven)), 0D)
            Else
                Dim pct As Decimal = Math.Min(100D, Math.Max(0D, nudDiscount.Value))
                Dim computedPeso As Decimal = Math.Min(_maxSubtotal, Math.Max(0D, Math.Round(_maxSubtotal * (pct / 100D), 2, MidpointRounding.ToEven)))
                lblDiscount.Text = "Discount Amount (₱):"
                nudDiscount.Maximum = _maxSubtotal
                nudDiscount.Value = computedPeso
            End If
        Finally
            _isInitializing = False
        End Try
        UpdateComputedLabel()
    End Sub

    Private Sub nudDiscount_ValueChanged(sender As Object, e As EventArgs) Handles nudDiscount.ValueChanged
        If _isInitializing Then Return
        UpdateComputedLabel()
    End Sub

    Private Sub btnApply_Click(sender As Object, e As EventArgs) Handles btnApply.Click
        Dim val As Decimal = ComputePesoDiscount()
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
