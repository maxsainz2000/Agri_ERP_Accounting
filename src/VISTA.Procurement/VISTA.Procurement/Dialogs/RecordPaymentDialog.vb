Option Strict On
Option Explicit On
Option Compare Binary

Imports System.ComponentModel
Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.UI

Public Class RecordPaymentDialog
    Private ReadOnly _apService As AccountsPayableService
    Private _entry As AccountsPayableEntry

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property UpdatedEntry As AccountsPayableEntry

    Public Sub New(apService As AccountsPayableService, entry As AccountsPayableEntry)
        InitializeComponent()
        _apService = apService
        _entry = entry
        cboPaymentMethod.Items.AddRange(New Object() {"Cash", "Bank Transfer"})
        cboPaymentMethod.SelectedIndex = 0
        ApplyTheme()
        BindSummary()
    End Sub

    Private Function SelectedPaymentMethod() As PaymentMethod
        Return If(cboPaymentMethod.SelectedIndex = 1, PaymentMethod.BankTransfer, PaymentMethod.Cash)
    End Function

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        ForeColor = UiThemePalette.Text
        Font = UiThemePalette.BodyFont
        tlpRoot.BackColor = UiThemePalette.Bg
        pnlSummaryCard.AccentColor = UiThemePalette.Primary
        pnlSummaryCard.CardPaddingLogical = 12
        tlpSummary.BackColor = UiThemePalette.Surface
        tlpFields.BackColor = UiThemePalette.Bg
        flpButtons.BackColor = UiThemePalette.Bg
        lblHeading.Font = UiThemePalette.SectionHeaderFont
        lblHeading.ForeColor = UiThemePalette.Text
        lblSummary.Font = UiThemePalette.BodyFont
        lblSummary.ForeColor = UiThemePalette.Muted
        lblBalanceCaption.Font = UiThemePalette.BodyFont
        lblBalanceCaption.ForeColor = UiThemePalette.Muted
        lblBalanceValue.Font = UiThemePalette.TitleFont
        lblBalanceValue.ForeColor = UiThemePalette.Primary
        lblError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StylePrimaryButton(btnSubmit, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub BindSummary()
        lblSummary.Text = $"Supplier: {_entry.VendorName} | Invoice: {_entry.InvoiceNumber} | PO: {_entry.OrderNumber}"
        lblBalanceValue.Text = $"₱{_entry.Balance:N2}"
        nudAmount.Value = Math.Max(0.01D, Math.Round(_entry.Balance, 2, MidpointRounding.ToEven))
    End Sub

    Private Async Sub btnSubmit_Click(sender As Object, e As EventArgs) Handles btnSubmit.Click
        lblError.Visible = False
        Dim amount As Decimal = nudAmount.Value
        If amount <= 0D OrElse amount > _entry.Balance Then
            lblError.Text = $"Payment must be between ₱0.01 and ₱{_entry.Balance:N2}."
            lblError.Visible = True
            Return
        End If

        btnSubmit.Enabled = False
        Dim conflictEx As ConcurrencyConflictException = Nothing
        Try
            UpdatedEntry = Await _apService.RecordPaymentAsync(_entry.Id, amount, txtNotes.Text, _entry.RowVersion, SelectedPaymentMethod(), txtReferenceNumber.Text)
            DialogResult = DialogResult.OK
            Close()
            Return
        Catch ex As ConcurrencyConflictException
            conflictEx = ex
        Catch ex As Exception
            lblError.Text = ex.Message
            lblError.Visible = True
        Finally
            If Not IsDisposed Then
                btnSubmit.Enabled = True
            End If
        End Try

        If conflictEx IsNot Nothing Then
            Using conflict As New ConcurrencyConflictForm(conflictEx.Message)
                If conflict.ShowDialog(Me) = DialogResult.Retry Then
                    Dim freshList As IReadOnlyList(Of AccountsPayableEntry) = Await _apService.GetEntriesAsync(AccountsPayableFilter.All, _entry.VendorId)
                    Dim fresh As AccountsPayableEntry = freshList.FirstOrDefault(Function(x) x.Id = _entry.Id)
                    If fresh IsNot Nothing AndAlso Not fresh.IsPaid Then
                        _entry = fresh
                        BindSummary()
                    Else
                        DialogResult = DialogResult.Cancel
                        Close()
                    End If
                Else
                    DialogResult = DialogResult.Cancel
                    Close()
                End If
            End Using
        End If
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub
End Class
