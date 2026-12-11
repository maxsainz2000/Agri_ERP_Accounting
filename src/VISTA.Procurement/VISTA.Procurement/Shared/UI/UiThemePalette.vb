Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing

Namespace Global.VISTA.Shared.UI
    ''' <summary>
    ''' Declarative layout density presets for counter checkout vs. operational ERP views.
    ''' </summary>
    Public Enum UiDensityProfile
        PosCounter = 0
        ErpOperational = 1
    End Enum

    ''' <summary>
    ''' Canonical Fluent Light desktop colors, typography, semantic tokens, and DataGridView geometry constants.
    ''' </summary>
    Public NotInheritable Class UiThemePalette
        Public Shared ReadOnly Bg As Color = ColorTranslator.FromHtml("#F4F6F5")
        Public Shared ReadOnly Surface As Color = ColorTranslator.FromHtml("#FFFFFF")
        Public Shared ReadOnly SurfaceMuted As Color = ColorTranslator.FromHtml("#F8FAFC")
        Public Shared ReadOnly Primary As Color = ColorTranslator.FromHtml("#1B4332")
        Public Shared ReadOnly PrimaryHover As Color = ColorTranslator.FromHtml("#2D6A4F")
        Public Shared ReadOnly SelectionTint As Color = ColorTranslator.FromHtml("#E2F0E8")
        Public Shared ReadOnly Border As Color = ColorTranslator.FromHtml("#CBD5E1")
        Public Shared ReadOnly Text As Color = ColorTranslator.FromHtml("#0F172A")
        Public Shared ReadOnly Muted As Color = ColorTranslator.FromHtml("#475569")

        Public Shared ReadOnly Danger As Color = ColorTranslator.FromHtml("#DC2626")
        Public Shared ReadOnly Warning As Color = ColorTranslator.FromHtml("#D97706")
        Public Shared ReadOnly Success As Color = ColorTranslator.FromHtml("#15803D")
        Public Shared ReadOnly ReadOnlyBannerBg As Color = ColorTranslator.FromHtml("#FEF3C7")
        Public Shared ReadOnly ReadOnlyBannerText As Color = ColorTranslator.FromHtml("#78350F")

        Public Shared ReadOnly SuccessBg As Color = ColorTranslator.FromHtml("#DCFCE7")
        Public Shared ReadOnly SuccessText As Color = ColorTranslator.FromHtml("#166534")
        Public Shared ReadOnly WarningBg As Color = ColorTranslator.FromHtml("#FEF3C7")
        Public Shared ReadOnly WarningText As Color = ColorTranslator.FromHtml("#92400E")
        Public Shared ReadOnly DangerBg As Color = ColorTranslator.FromHtml("#FEE2E2")
        Public Shared ReadOnly DangerText As Color = ColorTranslator.FromHtml("#991B1B")
        Public Shared ReadOnly InfoBg As Color = ColorTranslator.FromHtml("#E2E8F0")
        Public Shared ReadOnly InfoText As Color = ColorTranslator.FromHtml("#334155")

        Public Shared ReadOnly BodyFont As New Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point)
        Public Shared ReadOnly HeaderFont As New Font("Segoe UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point)
        Public Shared ReadOnly SectionHeaderFont As New Font("Segoe UI", 10.5F, FontStyle.Bold, GraphicsUnit.Point)
        Public Shared ReadOnly TitleFont As New Font("Segoe UI", 14.0F, FontStyle.Bold, GraphicsUnit.Point)
        Public Shared ReadOnly KpiValueFont As New Font("Segoe UI", 20.0F, FontStyle.Bold, GraphicsUnit.Point)
        Public Shared ReadOnly CaptionFont As New Font("Segoe UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point)

        Public Const GridRowHeight As Integer = 26
        Public Const GridHeaderHeight As Integer = 28

        Private Sub New()
        End Sub
    End Class
End Namespace
