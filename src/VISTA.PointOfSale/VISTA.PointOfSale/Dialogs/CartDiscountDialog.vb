Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Globalization
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class CartDiscountDialog
    Private ReadOnly _maxSubtotal As Decimal
    Private ReadOnly _authService As AuthenticationService
    Private _isInitializing As Boolean = True
    Private _hasAcceptedDiscount As Boolean
    Private _acceptedDiscount As Decimal
    Private _discountAuthorizedBy As String

    Public Shared ReadOnly Categories As String() = {
        "Manual",
        "Bulk / Wholesale",
        "Seasonal Promo",
        "Loyalty / Suki",
        "Clearance / Damaged"
    }

    Public ReadOnly Property DiscountAmount As Decimal
        Get
            If _hasAcceptedDiscount Then
                Return _acceptedDiscount
            End If
            Return ComputePesoDiscount()
        End Get
    End Property

    Public ReadOnly Property DiscountCategory As String
        Get
            Dim sel As String = TryCast(cboCategory.SelectedItem, String)
            Return If(String.IsNullOrWhiteSpace(sel), "Manual", sel.Trim())
        End Get
    End Property

    Public ReadOnly Property DiscountAuthorizedBy As String
        Get
            Return _discountAuthorizedBy
        End Get
    End Property

    Public Sub New(
        maxSubtotal As Decimal,
        currentDiscount As Decimal,
        Optional currentCategory As String = "Manual",
        Optional authService As AuthenticationService = Nothing)

        InitializeComponent()
        _maxSubtotal = Math.Max(0D, maxSubtotal)
        _authService = authService
        cboCategory.Items.AddRange(Categories)
        Dim catIdx As Integer = Array.FindIndex(Categories, Function(c) String.Equals(c, If(currentCategory, String.Empty).Trim(), StringComparison.OrdinalIgnoreCase))
        cboCategory.SelectedIndex = If(catIdx >= 0, catIdx, 0)

        rdoAmount.Checked = True
        Dim initial As Decimal = Math.Min(_maxSubtotal, Math.Max(0D, currentDiscount))
        nudDiscount.Value = initial
        _acceptedDiscount = initial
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

    Private Sub DiscountMode_CheckedChanged(sender As Object, e As EventArgs) Handles rdoAmount.CheckedChanged, rdoPercent.CheckedChanged
        If _isInitializing Then Return
        Dim rdo As RadioButton = TryCast(sender, RadioButton)
        If rdo Is Nothing OrElse Not rdo.Checked Then Return

        _isInitializing = True
        Try
            If rdo Is rdoPercent Then
                Dim currentPeso As Decimal = Math.Min(_maxSubtotal, Math.Max(0D, nudDiscount.Value))
                lblDiscount.Text = "Discount Percent (%):"
                nudDiscount.Value = If(_maxSubtotal > 0D, Math.Min(100D, Math.Round((currentPeso * 100D) / _maxSubtotal, 2, MidpointRounding.ToEven)), 0D)
            Else
                Dim pct As Decimal = Math.Min(100D, Math.Max(0D, nudDiscount.Value))
                Dim computedPeso As Decimal = Math.Min(_maxSubtotal, Math.Max(0D, Math.Round(_maxSubtotal * (pct / 100D), 2, MidpointRounding.ToEven)))
                lblDiscount.Text = "Discount Amount (₱):"
                nudDiscount.Value = computedPeso
            End If
        Finally
            _isInitializing = False
        End Try
        ClearValidationError()
        UpdateComputedLabel()
    End Sub

    Private Sub nudDiscount_TextChanged(sender As Object, e As EventArgs) Handles nudDiscount.TextChanged
        ClearValidationError()
        If Not _isInitializing Then
            UpdateComputedLabel()
        End If
    End Sub

    Private Sub nudDiscount_ValueChanged(sender As Object, e As EventArgs) Handles nudDiscount.ValueChanged
        ClearValidationError()
        If Not _isInitializing Then
            UpdateComputedLabel()
        End If
    End Sub

    Private Sub btnApply_Click(sender As Object, e As EventArgs) Handles btnApply.Click
        Dim rawText As String = If(nudDiscount.Text, String.Empty).Trim().Replace("₱", String.Empty).Replace("%", String.Empty).Trim()
        Dim val As Decimal
        If String.IsNullOrEmpty(rawText) OrElse
           (Not Decimal.TryParse(rawText, NumberStyles.Number, CultureInfo.CurrentCulture, val) AndAlso
            Not Decimal.TryParse(rawText, NumberStyles.Number, CultureInfo.InvariantCulture, val)) Then
            ShowValidationError(If(rdoPercent.Checked, "Enter a valid discount percentage.", "Enter a valid discount amount."))
            Return
        End If
        If val < 0D Then
            ShowValidationError("Discount cannot be negative.")
            Return
        End If
        If Math.Round(val, 2, MidpointRounding.ToEven) <> val Then
            ShowValidationError("Discount cannot exceed 2 decimal places.")
            Return
        End If

        If rdoPercent.Checked Then
            If val > 100D Then
                ShowValidationError("Discount percentage cannot exceed 100%.")
                Return
            End If
            _acceptedDiscount = Math.Min(_maxSubtotal, Math.Max(0D, Math.Round(_maxSubtotal * (val / 100D), 2, MidpointRounding.ToEven)))
        Else
            If val > _maxSubtotal Then
                ShowValidationError($"Discount cannot exceed subtotal (₱{_maxSubtotal:N2}).")
                Return
            End If
            _acceptedDiscount = val
        End If

        If SessionContext.IsAuthenticated AndAlso SessionContext.CurrentRole = UserRole.Cashier Then
            Dim maxCashierDiscount As Decimal = Math.Round(_maxSubtotal * 0.20D, 2, MidpointRounding.ToEven)
            If _acceptedDiscount > maxCashierDiscount Then
                Using mgrDlg As New ManagerOverrideDialog(
                    $"Authorize cashier cart discount of ₱{_acceptedDiscount:N2} (> 20% of ₱{_maxSubtotal:N2})",
                    _authService)
                    If mgrDlg.ShowDialog(Me) <> DialogResult.OK OrElse mgrDlg.OverrideResult Is Nothing OrElse Not mgrDlg.OverrideResult.Authorized Then
                        _hasAcceptedDiscount = False
                        _discountAuthorizedBy = Nothing
                        ShowValidationError("Manager override is required for cashier discounts exceeding 20%.")
                        Return
                    End If
                    _discountAuthorizedBy = mgrDlg.OverrideResult.ManagerUsername
                End Using
            Else
                _discountAuthorizedBy = Nothing
            End If
        Else
            _discountAuthorizedBy = Nothing
        End If

        _hasAcceptedDiscount = True
        ClearValidationError()
        DialogResult = DialogResult.OK
        Close()
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub
End Class
