Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Text.Json
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Shared.UI

Public Class TamperDetailDialog
    Public Sub New(entry As TamperAuditLogEntry)
        InitializeComponent()
        ApplyTheme()
        If entry IsNot Nothing Then
            BindEntry(entry)
        End If
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        lblTitle.Font = UiThemePalette.TitleFont
        lblTitle.ForeColor = UiThemePalette.Primary
        pnlMetaCard.AccentColor = UiThemePalette.Danger
        pnlMetaCard.CardPaddingLogical = 12
        tlpMeta.BackColor = UiThemePalette.Surface

        For Each lbl As Label In {lblReceipt, lblKind, lblDetected, lblService, lblUser, lblMachine, lblExpected, lblActual, lblContext}
            lbl.Font = UiThemePalette.BodyFont
            lbl.ForeColor = UiThemePalette.Muted
        Next
        For Each valLbl As Label In {lblReceiptVal, lblDetectedVal, lblServiceVal, lblUserVal, lblMachineVal}
            valLbl.Font = UiThemePalette.BodyFont
            valLbl.ForeColor = UiThemePalette.Text
        Next
        lblKindVal.Font = UiThemePalette.HeaderFont
        lblKindVal.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StyleSecondaryButton(btnClose, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub BindEntry(entry As TamperAuditLogEntry)
        lblReceiptVal.Text = $"{entry.ReceiptNumber} (Id: {entry.ReceiptId})"
        lblKindVal.Text = entry.TamperKind
        lblDetectedVal.Text = AccountingDateNormalization.ToManilaDateTime(entry.DetectedAt).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) & " PHT"
        lblServiceVal.Text = entry.DetectedByService
        lblUserVal.Text = entry.OperatingUser
        lblMachineVal.Text = entry.MachineName
        txtExpected.Text = If(entry.ExpectedValue, "(null)")
        txtActual.Text = If(entry.ActualValue, "(null)")
        txtContext.Text = FormatContextJson(entry.AdditionalContextJson)
    End Sub

    Private Shared Function FormatContextJson(raw As String) As String
        If String.IsNullOrWhiteSpace(raw) Then Return String.Empty
        Try
            Using doc As JsonDocument = JsonDocument.Parse(raw)
                Return JsonSerializer.Serialize(doc.RootElement, New JsonSerializerOptions() With {.WriteIndented = True})
            End Using
        Catch
            Return raw
        End Try
    End Function

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        Close()
    End Sub
End Class
