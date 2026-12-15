Option Strict On
Option Explicit On
Option Compare Binary

Imports System.ComponentModel
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.UI

Public Class CancelPurchaseOrderDialog
    Private ReadOnly _poService As PurchaseOrderService
    Private ReadOnly _po As PurchaseOrder

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property CancelledOrder As PurchaseOrder

    Public Sub New(poService As PurchaseOrderService, po As PurchaseOrder)
        InitializeComponent()
        _poService = poService
        _po = po

        BackColor = UiThemePalette.Surface
        ForeColor = UiThemePalette.Text
        Font = UiThemePalette.BodyFont
        tlpRoot.BackColor = UiThemePalette.Surface
        flpButtons.BackColor = UiThemePalette.Surface
        lblHeading.Font = UiThemePalette.SectionHeaderFont
        lblHeading.ForeColor = UiThemePalette.Text
        lblSummary.Font = UiThemePalette.HeaderFont
        lblSummary.ForeColor = UiThemePalette.Muted
        lblError.ForeColor = UiThemePalette.DangerText

        VistaControlStyling.StyleDangerButton(btnConfirmCancel, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnClose, UiDensityProfile.ErpOperational)

        If _po IsNot Nothing Then
            lblSummary.Text = $"{_po.OrderNumber} — {_po.VendorName} (₱{_po.TotalAmount:N2})"
        End If
    End Sub

    Private Async Sub btnConfirmCancel_Click(sender As Object, e As EventArgs) Handles btnConfirmCancel.Click
        If _poService Is Nothing OrElse _po Is Nothing Then Return
        lblError.Visible = False
        btnConfirmCancel.Enabled = False
        Dim conflictMessage As String = Nothing
        Try
            CancelledOrder = Await _poService.CancelSubmittedAsync(_po.Id, _po.RowVersion, txtReason.Text)
            DialogResult = DialogResult.OK
            Close()
            Return
        Catch ex As ConcurrencyConflictException
            conflictMessage = ex.Message
        Catch ex As Exception
            lblError.Text = ex.Message
            lblError.Visible = True
        Finally
            If Not IsDisposed Then btnConfirmCancel.Enabled = True
        End Try

        If conflictMessage IsNot Nothing Then
            Using conflict As New ConcurrencyConflictForm(conflictMessage)
                If conflict.ShowDialog(Me) = DialogResult.Retry Then
                    DialogResult = DialogResult.Retry
                    Close()
                End If
            End Using
        End If
    End Sub
End Class
