Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Globalization
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class VendorCatalogControl
    Private ReadOnly _vendorService As VendorService
    Private ReadOnly _catalogService As VendorProductService
    Private _vendors As List(Of Vendor) = New List(Of Vendor)()
    Private _entries As List(Of VendorProduct) = New List(Of VendorProduct)()
    Private _canManage As Boolean

    Public Sub New()
        InitializeComponent()
        ApplyTheme()
        ConfigureGrid()
    End Sub

    Public Sub New(vendorService As VendorService, catalogService As VendorProductService)
        Me.New()
        _vendorService = vendorService
        _catalogService = catalogService
        ApplyRolePermissions(SessionContext.CurrentRole)
    End Sub

    Public Sub ApplyRolePermissions(role As UserRole)
        _canManage = (role = UserRole.Manager OrElse role = UserRole.SuperAdmin)
        btnAddProduct.Visible = _canManage
        dgvCatalog.ReadOnly = Not _canManage
        If dgvCatalog.Columns.Contains("colCost") Then dgvCatalog.Columns("colCost").ReadOnly = Not _canManage
        If dgvCatalog.Columns.Contains("colNotes") Then dgvCatalog.Columns("colNotes").ReadOnly = Not _canManage
        If dgvCatalog.Columns.Contains("colSave") Then dgvCatalog.Columns("colSave").Visible = _canManage
        If dgvCatalog.Columns.Contains("colRemove") Then dgvCatalog.Columns("colRemove").Visible = _canManage
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        splitMain.BackColor = UiThemePalette.Bg
        pnlLeftCard.CardPaddingLogical = 10
        pnlRightCard.CardPaddingLogical = 10
        tlpLeft.BackColor = UiThemePalette.Surface
        tlpRight.BackColor = UiThemePalette.Surface
        tlpRightHeader.BackColor = UiThemePalette.Surface
        flpRightActions.BackColor = UiThemePalette.Surface
        lstVendors.BackColor = UiThemePalette.Surface
        lstVendors.ForeColor = UiThemePalette.Text
        lblVendorsHeading.Font = UiThemePalette.SectionHeaderFont
        lblVendorsHeading.ForeColor = UiThemePalette.Text
        lblCatalogHeading.Font = UiThemePalette.SectionHeaderFont
        lblCatalogHeading.ForeColor = UiThemePalette.Text
        chkShowArchived.ForeColor = UiThemePalette.Text
        VistaControlStyling.StylePrimaryButton(btnAddProduct, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnRefresh, UiDensityProfile.ErpOperational)
        dgvCatalog.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvCatalog.Columns.Clear()
        Dim colProd = dgvCatalog.AddNotSortableColumn("colProduct", "Product", 180, VistaColumnKind.EllipsizableText)
        colProd.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProd.MinimumWidth = VistaDpiHelper.ScalePx(180, Me)
        colProd.ReadOnly = True

        Dim colSku = dgvCatalog.AddNotSortableColumn("colSku", "SKU", VistaDpiHelper.ScalePx(96, Me), VistaColumnKind.CriticalData)
        colSku.ReadOnly = True

        Dim colCost = dgvCatalog.AddNotSortableColumn("colCost", "Last Cost", VistaDpiHelper.ScalePx(98, Me), VistaColumnKind.CriticalData)
        colCost.ReadOnly = False
        colCost.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colCost.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colNotes = dgvCatalog.AddNotSortableColumn("colNotes", "Notes", 120, VistaColumnKind.EllipsizableText)
        colNotes.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colNotes.MinimumWidth = VistaDpiHelper.ScalePx(120, Me)
        colNotes.ReadOnly = False

        dgvCatalog.AddNotSortableColumn(New DataGridViewButtonColumn() With {.Name = "colSave", .HeaderText = "Save", .Text = "Save", .UseColumnTextForButtonValue = True, .Width = VistaDpiHelper.ScalePx(68, Me)}, VistaColumnKind.CriticalData)
        dgvCatalog.AddNotSortableColumn(New DataGridViewButtonColumn() With {.Name = "colRemove", .HeaderText = "Archive", .Width = VistaDpiHelper.ScalePx(78, Me)}, VistaColumnKind.CriticalData)
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _vendorService Is Nothing OrElse _catalogService Is Nothing Then Return
        _vendors = (Await _vendorService.GetAllAsync(False)).ToList()
        lstVendors.DataSource = Nothing
        lstVendors.DisplayMember = "Name"
        lstVendors.ValueMember = "Id"
        lstVendors.DataSource = _vendors
        Await LoadSelectedVendorCatalogAsync()
    End Function

    Public Sub LoadPreviewSampleData(role As UserRole)
        ApplyRolePermissions(role)
        _vendors = New List(Of Vendor) From {
            New Vendor() With {.Id = 1, .Name = "AgriChem Supplies"},
            New Vendor() With {.Id = 2, .Name = "FarmFresh Seeds Corp."},
            New Vendor() With {.Id = 3, .Name = "Golden Feeds Trading"}
        }
        lstVendors.DataSource = Nothing
        lstVendors.DisplayMember = "Name"
        lstVendors.ValueMember = "Id"
        lstVendors.DataSource = _vendors

        _entries = New List(Of VendorProduct) From {
            New VendorProduct() With {.Id = 1, .VendorId = 1, .ProductId = 1, .Sku = "FERT-001", .ProductName = "Complete Fertilizer 14-14-14", .LastUnitCost = 1050D, .Notes = "50kg bag"},
            New VendorProduct() With {.Id = 2, .VendorId = 1, .ProductId = 2, .Sku = "FERT-002", .ProductName = "Urea 46-0-0", .LastUnitCost = 1220D, .Notes = "50kg bag"}
        }
        BindCatalogGrid()
    End Sub

    Private Async Function LoadSelectedVendorCatalogAsync() As Task
        If _catalogService Is Nothing Then Return
        Dim v As Vendor = TryCast(lstVendors.SelectedItem, Vendor)
        If v Is Nothing Then
            _entries.Clear()
            BindCatalogGrid()
            Return
        End If
        lblCatalogHeading.Text = $"Catalog — {v.Name}"
        _entries = (Await _catalogService.GetByVendorAsync(v.Id, chkShowArchived.Checked)).ToList()
        BindCatalogGrid()
    End Function

    Private Sub BindCatalogGrid()
        dgvCatalog.Rows.Clear()
        For Each entry As VendorProduct In _entries
            Dim rowIdx As Integer = dgvCatalog.Rows.Add(
                entry.ProductName,
                entry.Sku,
                entry.LastUnitCost.ToString("0.00", CultureInfo.InvariantCulture),
                If(entry.Notes, String.Empty),
                "Save",
                If(entry.IsDeleted, "Restore", "Remove"))
            If entry.IsDeleted Then
                dgvCatalog.Rows(rowIdx).DefaultCellStyle.ForeColor = UiThemePalette.Muted
            End If
        Next
    End Sub

    Private Async Sub lstVendors_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lstVendors.SelectedIndexChanged
        If _catalogService IsNot Nothing Then
            Await LoadSelectedVendorCatalogAsync()
        End If
    End Sub

    Private Async Sub chkShowArchived_CheckedChanged(sender As Object, e As EventArgs) Handles chkShowArchived.CheckedChanged
        If _catalogService IsNot Nothing Then
            Await LoadSelectedVendorCatalogAsync()
        End If
    End Sub

    Private Async Sub btnAddProduct_Click(sender As Object, e As EventArgs) Handles btnAddProduct.Click
        Dim v As Vendor = TryCast(lstVendors.SelectedItem, Vendor)
        If v Is Nothing OrElse _catalogService Is Nothing Then Return
        Dim products = Await _catalogService.GetActiveProductsLookupAsync()
        Using dlg As New AddCatalogProductDialog(_catalogService, v.Id, v.Name, products)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                Await LoadSelectedVendorCatalogAsync()
            End If
        End Using
    End Sub

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await RefreshDataAsync()
    End Sub

    Private Async Sub dgvCatalog_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvCatalog.CellContentClick
        If Not _canManage OrElse _catalogService Is Nothing Then Return
        If e.RowIndex < 0 OrElse e.RowIndex >= _entries.Count Then Return

        Dim colName As String = dgvCatalog.Columns(e.ColumnIndex).Name
        Dim entry As VendorProduct = _entries(e.RowIndex)

        Dim shouldRefresh As Boolean = False
        Try
            If colName = "colSave" Then
                If entry.IsDeleted Then
                    ProcurementShellHelper.ShowWarning(FindForm(), "Restore archived catalog item before editing.")
                    Return
                End If
                Dim row As DataGridViewRow = dgvCatalog.Rows(e.RowIndex)
                Dim cost As Decimal
                If Not Decimal.TryParse(Convert.ToString(row.Cells("colCost").Value, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, cost) OrElse cost < 0.01D Then
                    ProcurementShellHelper.ShowWarning(FindForm(), "Last Cost must be at least 0.01.")
                    Return
                End If
                Dim notes As String = Convert.ToString(row.Cells("colNotes").Value, CultureInfo.InvariantCulture)
                Await _catalogService.UpdateCatalogEntryAsync(entry.Id, cost, notes, entry.RowVersion)
                shouldRefresh = True
            ElseIf colName = "colRemove" Then
                If entry.IsDeleted Then
                    Await _catalogService.RestoreCatalogEntryAsync(entry.Id, entry.RowVersion)
                Else
                    Await _catalogService.RemoveCatalogEntryAsync(entry.Id, entry.RowVersion)
                End If
                shouldRefresh = True
            End If
        Catch ex As ConcurrencyConflictException
            Using conflict As New ConcurrencyConflictForm(ex.Message)
                conflict.ShowDialog(FindForm())
            End Using
            shouldRefresh = True
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(FindForm(), ex.Message)
        End Try
        If shouldRefresh Then Await LoadSelectedVendorCatalogAsync()
    End Sub
End Class
