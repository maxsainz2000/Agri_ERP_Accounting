Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class ProductEditorDialog
    Private ReadOnly _catalogService As ProductCatalogService
    Private ReadOnly _authService As AuthenticationService
    Private ReadOnly _categories As IReadOnlyList(Of ProductCategory)
    Private _editingProduct As Product
    Private _originalRetailPrice As Decimal
#If DEBUG Then
    Private _initialLoadTask As Task = Task.CompletedTask

    Friend ReadOnly Property InitialLoadTask As Task
        Get
            Return _initialLoadTask
        End Get
    End Property
#End If

    Public Sub New(
        catalogService As ProductCatalogService,
        authService As AuthenticationService,
        categories As IReadOnlyList(Of ProductCategory),
        Optional existing As Product = Nothing)

        InitializeComponent()
        _catalogService = catalogService
        _authService = authService
        _categories = If(categories, Array.Empty(Of ProductCategory)())
        _editingProduct = existing

        ApplyTheme()
        BindDropdowns()
        LoadProductFields(existing)
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Surface
        Font = UiThemePalette.BodyFont
        tlpRoot.BackColor = UiThemePalette.Surface
        flpFlags.BackColor = UiThemePalette.Surface
        flpButtons.BackColor = UiThemePalette.Surface

        lblHeading.Font = UiThemePalette.SectionHeaderFont
        lblHeading.ForeColor = UiThemePalette.Primary
        lblMarginInfo.Font = UiThemePalette.CaptionFont
        lblMarginInfo.ForeColor = UiThemePalette.Muted
        lblError.Font = UiThemePalette.BodyFont
        lblError.ForeColor = UiThemePalette.DangerText

        VistaControlStyling.StylePrimaryButton(btnSave, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub BindDropdowns()
        cboCategory.DisplayMember = "Name"
        cboCategory.ValueMember = "Id"
        cboCategory.DataSource = _categories.ToList()

        cboVat.DataSource = New VatTreatment() {
            VatTreatment.Vatable,
            VatTreatment.Exempt,
            VatTreatment.ZeroRated
        }
    End Sub

    Private Sub LoadProductFields(existing As Product)
        If existing Is Nothing Then
            lblHeading.Text = "Add New Product"
            Text = "Add Product"
            nudRetailPrice.Value = 1.00D
            nudMinThreshold.Value = 5
            chkIsActive.Checked = True
            lblPriceReason.Visible = False
            txtPriceReason.Visible = False
            Return
        End If

        lblHeading.Text = $"Edit Product — {existing.Sku}"
        Text = "Edit Product"
        txtSku.Text = existing.Sku
        txtName.Text = existing.Name
        cboCategory.SelectedValue = existing.CategoryId
        txtUnit.Text = existing.Unit
        cboVat.SelectedItem = existing.DefaultVatTreatment
        nudRetailPrice.Value = Math.Max(0.01D, existing.RetailPrice)
        _originalRetailPrice = existing.RetailPrice
        nudMinThreshold.Value = Math.Max(0, existing.MinimumThreshold)
        chkHasExpiry.Checked = existing.HasExpiry
        chkIsActive.Checked = existing.IsActive
        txtDescription.Text = existing.Description
        lblPriceReason.Visible = True
        txtPriceReason.Visible = True
    End Sub

    Private Async Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        lblError.Visible = False
        If _catalogService Is Nothing Then
            DialogResult = DialogResult.Cancel
            Close()
            Return
        End If

        If cboCategory.SelectedValue Is Nothing Then
            ShowError("Please select a category.")
            Return
        End If

        Dim categoryId As Integer = CInt(cboCategory.SelectedValue)
        Dim vatTreatment As VatTreatment = CType(cboVat.SelectedItem, VatTreatment)
        Dim candidatePrice As Decimal = nudRetailPrice.Value
        Dim priceChanged As Boolean = (_editingProduct IsNot Nothing AndAlso _originalRetailPrice <> candidatePrice)

        btnSave.Enabled = False
        Dim conflictEx As ConcurrencyConflictException = Nothing
        Try
            Dim margin As RetailMarginCheckResult = Await _catalogService.EvaluateRetailPriceMarginAsync(
                If(_editingProduct IsNot Nothing, CType(_editingProduct.Id, Integer?), CType(Nothing, Integer?)),
                candidatePrice,
                vatTreatment)

            If margin.IsBelowCost Then
                Dim msg As String =
                    $"Ex-VAT retail revenue (₱{margin.ExVatRetailPrice:N2}) is below oldest FIFO unit cost (₱{margin.FifoUnitCost:N2}).{Environment.NewLine}" &
                    $"Unit margin: ₱{margin.UnitMargin:N2}.{Environment.NewLine}{Environment.NewLine}Continue saving this price?"
                If MessageBox.Show(Me, msg, "Negative Margin Warning", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then
                    Return
                End If
            End If

            Dim authorizedBy As String = String.Empty
            If priceChanged Then
                If String.IsNullOrWhiteSpace(txtPriceReason.Text) Then
                    ShowError("A Price Change Reason is required when changing Retail Price.")
                    txtPriceReason.Focus()
                    Return
                End If

                If SessionContext.CurrentRole = UserRole.InventoryClerk Then
                    Using ovr As New ManagerOverrideDialog($"Authorize retail price change for {txtSku.Text.Trim()} (₱{_originalRetailPrice:N2} -> ₱{candidatePrice:N2})", _authService)
                        If ovr.ShowDialog(Me) <> DialogResult.OK Then
                            Return
                        End If
                        authorizedBy = ovr.AuthorizedBy
                    End Using
                End If
            End If

            Dim req As New SaveProductRequest() With {
                .Sku = txtSku.Text,
                .Name = txtName.Text,
                .CategoryId = categoryId,
                .Unit = txtUnit.Text,
                .DefaultVatTreatment = vatTreatment,
                .RetailPrice = candidatePrice,
                .MinimumThreshold = CInt(nudMinThreshold.Value),
                .HasExpiry = chkHasExpiry.Checked,
                .IsActive = chkIsActive.Checked,
                .Description = txtDescription.Text,
                .PriceChangeReason = txtPriceReason.Text,
                .AuthorizedBy = authorizedBy
            }

            If _editingProduct Is Nothing Then
                Await _catalogService.CreateProductAsync(req)
            Else
                Await _catalogService.UpdateProductAsync(_editingProduct.Id, req, _editingProduct.RowVersion)
            End If

            DialogResult = DialogResult.OK
            Close()
        Catch ex As ConcurrencyConflictException
            conflictEx = ex
        Catch ex As Exception
            ShowError(ex.Message)
        Finally
            btnSave.Enabled = True
        End Try

        If conflictEx IsNot Nothing Then
            If InventoryShellHelper.ShowConcurrencyConflict(Me, conflictEx.Message) AndAlso _editingProduct IsNot Nothing Then
                Dim freshList = Await _catalogService.GetProductsAsync(True)
                Dim fresh = freshList.FirstOrDefault(Function(p) p.Id = _editingProduct.Id)
                If fresh IsNot Nothing Then
                    _editingProduct = fresh
                    LoadProductFields(fresh)
                End If
            Else
                DialogResult = DialogResult.Cancel
                Close()
            End If
        End If
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub

    Private Sub ShowError(message As String)
        lblError.Text = message
        lblError.Visible = True
    End Sub

    Private Async Sub ProductEditorDialog_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
        Dim t = UpdateInlineMarginAsync()
#If DEBUG Then
        _initialLoadTask = t
#End If
        Await t
    End Sub

    Private Async Sub nudRetailPrice_ValueChanged(sender As Object, e As EventArgs) Handles nudRetailPrice.ValueChanged
        If IsHandleCreated Then
            Await UpdateInlineMarginAsync()
        End If
    End Sub

    Private Async Sub cboVat_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboVat.SelectedIndexChanged
        If IsHandleCreated Then
            Await UpdateInlineMarginAsync()
        End If
    End Sub

    Private Async Function UpdateInlineMarginAsync() As Task
        If _catalogService Is Nothing OrElse IsDisposed OrElse Disposing OrElse cboVat.SelectedItem Is Nothing Then
            Return
        End If

        Try
            Dim vatTreatment As VatTreatment = CType(cboVat.SelectedItem, VatTreatment)
            Dim margin As RetailMarginCheckResult = Await _catalogService.EvaluateRetailPriceMarginAsync(
                If(_editingProduct IsNot Nothing, CType(_editingProduct.Id, Integer?), CType(Nothing, Integer?)),
                nudRetailPrice.Value,
                vatTreatment)

            If IsDisposed OrElse Disposing Then Return

            If margin.FifoUnitCost > 0D Then
                If margin.IsBelowCost Then
                    lblMarginInfo.ForeColor = UiThemePalette.DangerText
                    lblMarginInfo.Text = $"Warning: Ex-VAT ₱{margin.ExVatRetailPrice:N2} < FIFO Cost ₱{margin.FifoUnitCost:N2} (Margin: ₱{margin.UnitMargin:N2})"
                Else
                    lblMarginInfo.ForeColor = UiThemePalette.SuccessText
                    lblMarginInfo.Text = $"Ex-VAT ₱{margin.ExVatRetailPrice:N2} | FIFO Cost ₱{margin.FifoUnitCost:N2} | Margin: ₱{margin.UnitMargin:N2}"
                End If
            Else
                lblMarginInfo.ForeColor = UiThemePalette.Muted
                lblMarginInfo.Text = $"Ex-VAT ₱{margin.ExVatRetailPrice:N2} (no active FIFO batch cost yet)"
            End If
        Catch
            If Not IsDisposed AndAlso Not Disposing Then
                lblMarginInfo.Text = String.Empty
            End If
        End Try
    End Function
End Class
