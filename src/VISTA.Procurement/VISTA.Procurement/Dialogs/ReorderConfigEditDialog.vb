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

Public Class ReorderConfigEditDialog
    Private ReadOnly _reorderService As ReorderService
    Private ReadOnly _vendors As IReadOnlyList(Of Vendor)
    Private _config As ReorderConfig

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property SavedConfig As ReorderConfig

    Public Sub New(reorderService As ReorderService, config As ReorderConfig, activeVendors As IReadOnlyList(Of Vendor))
        InitializeComponent()
        _reorderService = reorderService
        _config = config
        _vendors = If(activeVendors, Array.Empty(Of Vendor)())
        ApplyTheme()
        BindVendors()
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
        lblProductName.Font = UiThemePalette.HeaderFont
        lblError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StylePrimaryButton(btnSave, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub BindVendors()
        Dim items As New List(Of VendorItem) From {
            New VendorItem() With {.Id = Nothing, .Name = "(Auto-Select Lowest Cost)"}
        }
        For Each v As Vendor In _vendors.Where(Function(x) Not x.IsDeleted).OrderBy(Function(x) x.Name)
            items.Add(New VendorItem() With {.Id = v.Id, .Name = v.Name})
        Next
        cboVendor.DisplayMember = "Name"
        cboVendor.ValueMember = "Id"
        cboVendor.DataSource = items
    End Sub

    Private Sub BindFields()
        lblProductName.Text = _config.ProductName
        nudMinThreshold.Value = Math.Max(0, _config.MinimumThreshold)
        nudSafetyStock.Value = Math.Max(0, _config.SafetyStock)
        nudOrderQty.Value = Math.Max(0, _config.DefaultOrderQuantity)
        nudLeadTime.Value = Math.Max(0, Math.Min(365, _config.LeadTimeDays))
        chkSeasonal.Checked = _config.IsSeasonalItem
        nudMultiplier.Value = Math.Max(1.00D, Math.Min(5.00D, _config.SeasonalMultiplier))
        nudMultiplier.Enabled = chkSeasonal.Checked
        chkActive.Checked = _config.IsActive

        Dim items As List(Of VendorItem) = TryCast(cboVendor.DataSource, List(Of VendorItem))
        If items IsNot Nothing Then
            Dim idx As Integer = items.FindIndex(Function(i) Nullable.Equals(i.Id, _config.PreferredVendorId))
            cboVendor.SelectedIndex = If(idx >= 0, idx, 0)
        End If
    End Sub

    Private Sub chkSeasonal_CheckedChanged(sender As Object, e As EventArgs) Handles chkSeasonal.CheckedChanged
        nudMultiplier.Enabled = chkSeasonal.Checked
        If Not chkSeasonal.Checked Then
            nudMultiplier.Value = 1.00D
        End If
    End Sub

    Private Async Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        lblError.Visible = False
        btnSave.Enabled = False
        Dim conflictEx As ConcurrencyConflictException = Nothing
        Try
            Dim selectedVendor As VendorItem = TryCast(cboVendor.SelectedItem, VendorItem)
            Dim req As New SaveReorderConfigRequest() With {
                .ConfigId = If(_config.Id > 0, CType(_config.Id, Integer?), Nothing),
                .ProductId = _config.ProductId,
                .ProductName = _config.ProductName,
                .PreferredVendorId = If(selectedVendor IsNot Nothing, selectedVendor.Id, Nothing),
                .MinimumThreshold = CInt(nudMinThreshold.Value),
                .SafetyStock = CInt(nudSafetyStock.Value),
                .DefaultOrderQuantity = CInt(nudOrderQty.Value),
                .LeadTimeDays = CInt(nudLeadTime.Value),
                .IsSeasonalItem = chkSeasonal.Checked,
                .SeasonalMultiplier = If(chkSeasonal.Checked, nudMultiplier.Value, 1.00D),
                .IsActive = chkActive.Checked
            }

            Dim expectedRv As ULong? = If(_config.Id > 0, CType(_config.RowVersion, ULong?), Nothing)
            SavedConfig = Await _reorderService.SaveConfigAsync(req, expectedRv)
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
                If conflict.ShowDialog(Me) = DialogResult.Retry Then
                    Dim rows As IReadOnlyList(Of ReorderConfig) = Await _reorderService.GetConfigurationRowsAsync()
                    Dim fresh As ReorderConfig = rows.FirstOrDefault(Function(r) r.ProductId = _config.ProductId)
                    If fresh IsNot Nothing Then
                        _config = fresh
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

    Private NotInheritable Class VendorItem
        Public Property Id As Integer?
        Public Property Name As String = String.Empty
    End Class
End Class
