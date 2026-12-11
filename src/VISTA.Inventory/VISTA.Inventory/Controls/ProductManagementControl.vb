Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class ProductManagementControl
    Private ReadOnly _catalogService As ProductCatalogService
    Private ReadOnly _authService As AuthenticationService
    Private ReadOnly _role As UserRole
    Private _categories As IReadOnlyList(Of ProductCategory) = Array.Empty(Of ProductCategory)()
    Private _products As IReadOnlyList(Of Product) = Array.Empty(Of Product)()
    Private _suppressFilterEvents As Boolean
    Private _refreshCts As CancellationTokenSource
    Private _searchDebounceCts As CancellationTokenSource

    Public Sub New(catalogService As ProductCatalogService, authService As AuthenticationService, role As UserRole)
        InitializeComponent()
        _catalogService = catalogService
        _authService = authService
        _role = role

        ApplyTheme()
        ConfigureGrid()

        If role = UserRole.Owner Then
            btnAdd.Visible = False
            btnEdit.Visible = False
            btnArchiveRestore.Visible = False
        End If
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        pnlToolbarCard.CardPaddingLogical = 10
        pnlGridCard.CardPaddingLogical = 10
        tblToolbar.BackColor = UiThemePalette.Surface
        pnlFilters.BackColor = UiThemePalette.Surface
        pnlActions.BackColor = UiThemePalette.Surface

        VistaControlStyling.StylePrimaryButton(btnAdd, UiDensityProfile.ErpOperational)
        For Each btn As Button In {btnEdit, btnArchiveRestore, btnCategories, btnPriceHistory, btnRefresh}
            VistaControlStyling.StyleSecondaryButton(btn, UiDensityProfile.ErpOperational)
        Next

        dgvProducts.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvProducts.Columns.Clear()
        dgvProducts.AddNotSortableColumn("colSku", "SKU", VistaDpiHelper.ScalePx(96, Me), VistaColumnKind.CriticalData)

        Dim colName = dgvProducts.AddNotSortableColumn("colName", "Product Name", 180, VistaColumnKind.EllipsizableText)
        colName.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colName.MinimumWidth = VistaDpiHelper.ScalePx(180, Me)

        dgvProducts.AddNotSortableColumn("colCategory", "Category", VistaDpiHelper.ScalePx(140, Me), VistaColumnKind.EllipsizableText)
        dgvProducts.AddNotSortableColumn("colUnit", "Unit", VistaDpiHelper.ScalePx(65, Me), VistaColumnKind.CriticalData)
        dgvProducts.AddNotSortableColumn("colVat", "VAT", VistaDpiHelper.ScalePx(90, Me), VistaColumnKind.CriticalData)

        Dim colRetail = dgvProducts.AddNotSortableColumn("colRetail", "Retail", VistaDpiHelper.ScalePx(100, Me), VistaColumnKind.CriticalData)
        colRetail.ApplyCurrencyColumn()

        Dim colMinThr = dgvProducts.AddNotSortableColumn("colMinThr", "Min Thr", VistaDpiHelper.ScalePx(75, Me), VistaColumnKind.CriticalData)
        colMinThr.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colMinThr.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        dgvProducts.AddNotSortableColumn("colExpiry", "Expiry?", VistaDpiHelper.ScalePx(72, Me), VistaColumnKind.CriticalData)
        dgvProducts.AddNotSortableColumn("colStatus", "Status", VistaDpiHelper.ScalePx(85, Me), VistaColumnKind.CriticalData)
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _catalogService Is Nothing OrElse IsDisposed Then Return

        If _refreshCts IsNot Nothing Then
            _refreshCts.Cancel()
            _refreshCts.Dispose()
        End If
        _refreshCts = New CancellationTokenSource()
        Dim ct As CancellationToken = _refreshCts.Token

        Try
            _categories = Await _catalogService.GetCategoriesAsync(False, ct)
            If ct.IsCancellationRequested OrElse IsDisposed Then Return
            SyncCategoryDropdown()

            Dim catFilter As Integer? = GetSelectedCategoryId()
            _products = Await _catalogService.GetProductsAsync(chkShowArchived.Checked, catFilter, txtSearch.Text, ct)
            If ct.IsCancellationRequested OrElse IsDisposed Then Return
            BindGrid(_products)
        Catch ex As OperationCanceledException
            Return
        Catch ex As Exception
            If IsDisposed Then Return
            dgvProducts.Rows.Clear()
            dgvProducts.Visible = False
            stateOverlay.ShowError(
                "Unable to load product catalog",
                ex.Message,
                "Retry",
                Sub()
                    Dim t = RefreshDataAsync()
                End Sub)
        End Try
    End Function

    Private Sub SyncCategoryDropdown()
        Dim prevId As Integer? = GetSelectedCategoryId()
        Dim items As New List(Of ProductCategory)()
        items.Add(New ProductCategory() With {.Id = 0, .Name = "All Categories"})
        items.AddRange(_categories)

        _suppressFilterEvents = True
        Try
            cboCategory.DisplayMember = "Name"
            cboCategory.ValueMember = "Id"
            cboCategory.DataSource = items
            If prevId.HasValue Then
                cboCategory.SelectedValue = prevId.Value
            Else
                cboCategory.SelectedIndex = 0
            End If
        Finally
            _suppressFilterEvents = False
        End Try
    End Sub

    Private Function GetSelectedCategoryId() As Integer?
        Dim selected = TryCast(cboCategory.SelectedItem, ProductCategory)
        If selected Is Nothing OrElse selected.Id = 0 Then Return Nothing
        Return selected.Id
    End Function

    Private Sub BindGrid(products As IReadOnlyList(Of Product))
        dgvProducts.Rows.Clear()
        If products.Count = 0 Then
            dgvProducts.Visible = False
            stateOverlay.ShowEmpty(
                "No products match these filters",
                "Clear the search box, category filter, or Show Archived toggle to view products.",
                "Clear Filters",
                AddressOf ClearFiltersAndReload)
            UpdateActionButtons()
            Return
        End If

        dgvProducts.Visible = True
        stateOverlay.HideOverlay()
        For Each p As Product In products
            Dim statusText As String = If(p.IsDeleted, "Archived", If(p.IsActive, "Active", "Inactive"))
            Dim idx As Integer = dgvProducts.Rows.Add(
                p.Sku,
                p.Name,
                p.CategoryName,
                p.Unit,
                p.DefaultVatTreatment.ToString(),
                p.RetailPrice,
                p.MinimumThreshold,
                If(p.HasExpiry, "Yes", "No"),
                statusText)
            dgvProducts.Rows(idx).Tag = p

            Dim tone As VistaStatusTone = If(p.IsDeleted, VistaStatusTone.Info, If(p.IsActive, VistaStatusTone.Success, VistaStatusTone.Warning))
            dgvProducts.Rows(idx).Cells("colStatus").ApplyStatusCellStyle(tone)
        Next
        UpdateActionButtons()
    End Sub

    Private Sub ClearFiltersAndReload()
        _suppressFilterEvents = True
        Try
            txtSearch.Clear()
            cboCategory.SelectedIndex = 0
            chkShowArchived.Checked = False
        Finally
            _suppressFilterEvents = False
        End Try
        Dim t = RefreshDataAsync()
    End Sub

    Private Sub UpdateActionButtons()
        Dim selected = GetSelectedProduct()
        If selected Is Nothing Then
            btnEdit.Enabled = False
            btnArchiveRestore.Enabled = False
            btnArchiveRestore.Text = "Archive"
            Return
        End If
        btnEdit.Enabled = (_role <> UserRole.Owner AndAlso Not selected.IsDeleted)
        btnArchiveRestore.Enabled = (_role <> UserRole.Owner)
        btnArchiveRestore.Text = If(selected.IsDeleted, "Restore", "Archive")
    End Sub

    Private Function GetSelectedProduct() As Product
        If dgvProducts.SelectedRows.Count = 0 Then Return Nothing
        Return TryCast(dgvProducts.SelectedRows(0).Tag, Product)
    End Function

    Public Sub LoadPreviewSampleData(role As UserRole)
        _categories = New ProductCategory() {
            New ProductCategory() With {.Id = 1, .Name = "Fertilizers"},
            New ProductCategory() With {.Id = 2, .Name = "Pesticides/Chemicals"},
            New ProductCategory() With {.Id = 3, .Name = "Seeds"}
        }
        SyncCategoryDropdown()
        BindGrid(New Product() {
            New Product() With {.Id = 1, .Sku = "FERT-001", .Name = "Complete Fertilizer 14-14-14", .CategoryName = "Fertilizers", .Unit = "bag", .DefaultVatTreatment = VatTreatment.Vatable, .RetailPrice = 1250D, .MinimumThreshold = 10, .HasExpiry = False, .IsActive = True},
            New Product() With {.Id = 6, .Sku = "PEST-001", .Name = "Malathion 57 EC", .CategoryName = "Pesticides/Chemicals", .Unit = "bottle", .DefaultVatTreatment = VatTreatment.Vatable, .RetailPrice = 480D, .MinimumThreshold = 5, .HasExpiry = True, .IsActive = True},
            New Product() With {.Id = 11, .Sku = "SEED-001", .Name = "Hybrid Rice RC222", .CategoryName = "Seeds", .Unit = "kg", .DefaultVatTreatment = VatTreatment.Exempt, .RetailPrice = 1950D, .MinimumThreshold = 5, .HasExpiry = True, .IsActive = True}
        })
    End Sub

    Private Sub CancelPendingRefreshes()
        If _searchDebounceCts IsNot Nothing Then
            _searchDebounceCts.Cancel()
            _searchDebounceCts.Dispose()
            _searchDebounceCts = Nothing
        End If
        If _refreshCts IsNot Nothing Then
            _refreshCts.Cancel()
            _refreshCts.Dispose()
            _refreshCts = Nothing
        End If
    End Sub

    Protected Overrides Sub OnHandleDestroyed(e As EventArgs)
        CancelPendingRefreshes()
        MyBase.OnHandleDestroyed(e)
    End Sub

    Private Sub dgvProducts_SelectionChanged(sender As Object, e As EventArgs) Handles dgvProducts.SelectionChanged
        UpdateActionButtons()
    End Sub

    Private Async Sub txtSearch_TextChanged(sender As Object, e As EventArgs) Handles txtSearch.TextChanged
        If _suppressFilterEvents OrElse _catalogService Is Nothing OrElse Not IsHandleCreated Then Return

        If _searchDebounceCts IsNot Nothing Then
            _searchDebounceCts.Cancel()
            _searchDebounceCts.Dispose()
        End If
        _searchDebounceCts = New CancellationTokenSource()
        Dim debounceCt As CancellationToken = _searchDebounceCts.Token
        Try
            Await Task.Delay(150, debounceCt)
        Catch ex As OperationCanceledException
            Return
        End Try

        If Not IsDisposed AndAlso Not _suppressFilterEvents AndAlso Not debounceCt.IsCancellationRequested Then
            Await RefreshDataAsync()
        End If
    End Sub

    Private Async Sub cboCategory_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboCategory.SelectedIndexChanged
        If _suppressFilterEvents OrElse _catalogService Is Nothing OrElse Not IsHandleCreated OrElse Not Visible Then Return
        Await RefreshDataAsync()
    End Sub

    Private Async Sub chkShowArchived_CheckedChanged(sender As Object, e As EventArgs) Handles chkShowArchived.CheckedChanged
        If _suppressFilterEvents OrElse _catalogService Is Nothing OrElse Not IsHandleCreated Then Return
        Await RefreshDataAsync()
    End Sub

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await RefreshDataAsync()
    End Sub

    Private Async Sub btnAdd_Click(sender As Object, e As EventArgs) Handles btnAdd.Click
        If _catalogService Is Nothing OrElse _role = UserRole.Owner Then Return
        Using dlg As New ProductEditorDialog(_catalogService, _authService, _categories, Nothing)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Await RefreshDataAsync()
            End If
        End Using
    End Sub

    Private Async Sub btnEdit_Click(sender As Object, e As EventArgs) Handles btnEdit.Click
        Dim selected = GetSelectedProduct()
        If _catalogService Is Nothing OrElse selected Is Nothing OrElse selected.IsDeleted OrElse _role = UserRole.Owner Then Return
        Using dlg As New ProductEditorDialog(_catalogService, _authService, _categories, selected)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Await RefreshDataAsync()
            End If
        End Using
    End Sub

    Private Async Sub btnArchiveRestore_Click(sender As Object, e As EventArgs) Handles btnArchiveRestore.Click
        Dim selected = GetSelectedProduct()
        If _catalogService Is Nothing OrElse selected Is Nothing OrElse _role = UserRole.Owner Then Return
        Dim conflictEx As ConcurrencyConflictException = Nothing
        Try
            If selected.IsDeleted Then
                Await _catalogService.RestoreProductAsync(selected.Id, selected.RowVersion)
            Else
                If MessageBox.Show(Me, $"Archive '{selected.Name}' ({selected.Sku})?", "Confirm Archive", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                    Return
                End If
                Await _catalogService.SoftDeleteProductAsync(selected.Id, selected.RowVersion)
            End If
            Await RefreshDataAsync()
        Catch ex As ConcurrencyConflictException
            conflictEx = ex
        Catch ex As Exception
            InventoryShellHelper.ShowWarning(Me, ex.Message)
        End Try

        If conflictEx IsNot Nothing AndAlso InventoryShellHelper.ShowConcurrencyConflict(Me, conflictEx.Message) Then
            Await RefreshDataAsync()
        End If
    End Sub

    Private Async Sub btnCategories_Click(sender As Object, e As EventArgs) Handles btnCategories.Click
        If _catalogService Is Nothing Then Return
        Using dlg As New CategoryEditorDialog(_catalogService, _role)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Await RefreshDataAsync()
            End If
        End Using
    End Sub

    Private Sub btnPriceHistory_Click(sender As Object, e As EventArgs) Handles btnPriceHistory.Click
        If _catalogService Is Nothing Then Return
        Dim selected = GetSelectedProduct()
        Using dlg As New PriceHistoryDialog(
            _catalogService,
            If(selected IsNot Nothing, CType(selected.Id, Integer?), CType(Nothing, Integer?)),
            selected?.Name)
            dlg.ShowDialog(Me)
        End Using
    End Sub
End Class
