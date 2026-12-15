Option Strict On
Option Explicit On
Option Compare Binary

Imports System.ComponentModel
Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.UI

Public Class VendorEditorDialog
    Private ReadOnly _vendorService As VendorService
    Private _existing As Vendor

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property SavedVendor As Vendor

    Public Sub New(vendorService As VendorService, Optional existing As Vendor = Nothing)
        InitializeComponent()
        _vendorService = vendorService
        _existing = existing
        ApplyTheme()
        BindFields()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        ForeColor = UiThemePalette.Text
        Font = UiThemePalette.BodyFont
        tlpRoot.BackColor = UiThemePalette.Surface
        tlpFields.BackColor = UiThemePalette.Surface
        flpButtons.BackColor = UiThemePalette.Surface
        lblHeading.Font = UiThemePalette.SectionHeaderFont
        lblHeading.ForeColor = UiThemePalette.Text
        lblError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StylePrimaryButton(btnSave, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub BindFields()
        If _existing Is Nothing Then
            Text = "Add Supplier"
            lblHeading.Text = "New Supplier Profile"
            nudLeadTime.Value = 7D
            nudPaymentTerms.Value = 30D
            Return
        End If

        Text = "Edit Supplier"
        lblHeading.Text = $"Edit Supplier — {_existing.Name}"
        txtName.Text = _existing.Name
        txtContact.Text = _existing.ContactPerson
        txtPhone.Text = _existing.Phone
        txtEmail.Text = If(_existing.Email, String.Empty)
        txtAddress.Text = _existing.Address
        nudLeadTime.Value = Math.Max(0, Math.Min(365, _existing.DefaultLeadTimeDays))
        txtTaxId.Text = If(_existing.TaxIdNumber, String.Empty)
        nudPaymentTerms.Value = Math.Max(0, Math.Min(365, _existing.PaymentTermsDays))
        txtNotes.Text = If(_existing.Notes, String.Empty)
    End Sub

    Private Async Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        lblError.Visible = False
        btnSave.Enabled = False
        Dim conflictEx As ConcurrencyConflictException = Nothing
        Try
            Dim req As New SaveVendorRequest() With {
                .Name = txtName.Text,
                .ContactPerson = txtContact.Text,
                .Phone = txtPhone.Text,
                .Email = txtEmail.Text,
                .Address = txtAddress.Text,
                .DefaultLeadTimeDays = CInt(nudLeadTime.Value),
                .TaxIdNumber = txtTaxId.Text,
                .PaymentTermsDays = CInt(nudPaymentTerms.Value),
                .Notes = txtNotes.Text
            }

            If _existing Is Nothing Then
                SavedVendor = Await _vendorService.CreateAsync(req)
            Else
                SavedVendor = Await _vendorService.UpdateAsync(_existing.Id, req, _existing.RowVersion)
            End If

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
                btnSave.Enabled = True
            End If
        End Try

        If conflictEx IsNot Nothing Then
            Using conflict As New ConcurrencyConflictForm(conflictEx.Message)
                If conflict.ShowDialog(Me) = DialogResult.Retry AndAlso _existing IsNot Nothing Then
                    Dim fresh As Vendor = Await _vendorService.GetByIdAsync(_existing.Id)
                    If fresh IsNot Nothing Then
                        _existing = fresh
                        BindFields()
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
