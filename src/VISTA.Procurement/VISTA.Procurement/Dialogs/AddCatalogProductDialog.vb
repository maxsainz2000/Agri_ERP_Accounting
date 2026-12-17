Option Strict On
Option Explicit On
Option Compare Binary

Imports System.ComponentModel
Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Services
Imports VISTA.Shared.UI

Public Class AddCatalogProductDialog
    Private ReadOnly _catalogService As VendorProductService
    Private ReadOnly _vendorId As Integer
    Private ReadOnly _allProducts As List(Of ProductLookupDto)

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property AddedEntry As VendorProduct

    Public Sub New(
        catalogService As VendorProductService,
        vendorId As Integer,
        vendorName As String,
        activeProducts As IReadOnlyList(Of ProductLookupDto))

        InitializeComponent()
        _catalogService = catalogService
        _vendorId = vendorId
        _allProducts = If(activeProducts, Array.Empty(Of ProductLookupDto)()).ToList()
        lblHeading.Text = $"Add Product to {vendorName}"
        ApplyTheme()
        FilterProducts()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        ForeColor = UiThemePalette.Text
        Font = UiThemePalette.BodyFont
        tlpRoot.BackColor = UiThemePalette.Surface
        tlpSearch.BackColor = UiThemePalette.Surface
        tlpFields.BackColor = UiThemePalette.Surface
        flpButtons.BackColor = UiThemePalette.Surface
        lblHeading.Font = UiThemePalette.SectionHeaderFont
        lblHeading.ForeColor = UiThemePalette.Text
        lblError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StylePrimaryButton(btnAdd, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub FilterProducts()
        Dim term As String = If(txtSearch.Text, String.Empty).Trim()
        Dim filtered As List(Of ProductLookupDto) = _allProducts _
            .Where(Function(p) String.IsNullOrEmpty(term) OrElse
                               p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) OrElse
                               p.Sku.Contains(term, StringComparison.OrdinalIgnoreCase)) _
            .ToList()

        lstProducts.DataSource = Nothing
        lstProducts.DisplayMember = NameOf(ProductLookupDto.DisplayLabel)
        lstProducts.ValueMember = "Id"
        lstProducts.DataSource = filtered
    End Sub

    Private Sub txtSearch_TextChanged(sender As Object, e As EventArgs) Handles txtSearch.TextChanged
        FilterProducts()
    End Sub

    Private Async Sub btnAdd_Click(sender As Object, e As EventArgs) Handles btnAdd.Click
        lblError.Visible = False
        Dim selected As ProductLookupDto = TryCast(lstProducts.SelectedItem, ProductLookupDto)
        If selected Is Nothing Then
            lblError.Text = "Select an active product."
            lblError.Visible = True
            Return
        End If

        btnAdd.Enabled = False
        Try
            AddedEntry = Await _catalogService.AddCatalogEntryAsync(_vendorId, selected.Id, nudUnitCost.Value, txtNotes.Text)
            DialogResult = DialogResult.OK
            Close()
        Catch ex As Exception
            lblError.Text = ex.Message
            lblError.Visible = True
        Finally
            If Not IsDisposed Then
                btnAdd.Enabled = True
            End If
        End Try
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub
End Class
