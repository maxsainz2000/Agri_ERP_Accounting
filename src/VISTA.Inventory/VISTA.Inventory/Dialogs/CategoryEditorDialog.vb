Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.UI

Public Class CategoryEditorDialog
    Private ReadOnly _catalogService As ProductCatalogService
    Private ReadOnly _isReadOnly As Boolean
    Private _categories As IReadOnlyList(Of ProductCategory) = Array.Empty(Of ProductCategory)()
    Private _selectedCategory As ProductCategory
    Private _changed As Boolean
#If DEBUG Then
    Private _initialLoadTask As Task = Task.CompletedTask

    Friend ReadOnly Property InitialLoadTask As Task
        Get
            Return _initialLoadTask
        End Get
    End Property
#End If

    Public ReadOnly Property Changed As Boolean
        Get
            Return _changed
        End Get
    End Property

    Public Sub New(catalogService As ProductCatalogService, role As UserRole)
        InitializeComponent()
        _catalogService = catalogService
        _isReadOnly = (role = UserRole.Owner)

        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        pnlHeaderCard.AccentColor = UiThemePalette.Primary
        pnlHeaderCard.CardPaddingLogical = 10
        pnlGridCard.CardPaddingLogical = 10
        pnlEditorCard.CardPaddingLogical = 10
        tlpHeader.BackColor = UiThemePalette.Surface
        tlpEditor.BackColor = UiThemePalette.Surface
        flpFields.BackColor = UiThemePalette.Surface
        tlpButtons.BackColor = UiThemePalette.Surface
        flpLeftButtons.BackColor = UiThemePalette.Surface

        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblError.Font = UiThemePalette.BodyFont
        lblError.ForeColor = UiThemePalette.DangerText

        VistaControlStyling.StyleSecondaryButton(btnNew, UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnSave, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnArchiveRestore, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnClose, UiDensityProfile.ErpOperational)

        dgvCategories.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        ConfigureColumns()

        If _isReadOnly Then
            txtName.Enabled = False
            txtDescription.Enabled = False
            btnNew.Visible = False
            btnSave.Visible = False
            btnArchiveRestore.Visible = False
        End If

        AddHandler Shown, Async Sub(s, e)
                                Dim t = LoadCategoriesAsync()
#If DEBUG Then
                                _initialLoadTask = t
#End If
                                Await t
                            End Sub
    End Sub

    Private Sub ConfigureColumns()
        dgvCategories.Columns.Clear()

        Dim colName = dgvCategories.AddNotSortableColumn("colName", "Category Name", 200, VistaColumnKind.EllipsizableText)
        colName.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colName.MinimumWidth = VistaDpiHelper.ScalePx(200, Me)
        colName.FillWeight = 40.0F

        Dim colDesc = dgvCategories.AddNotSortableColumn("colDescription", "Description", 320, VistaColumnKind.EllipsizableText)
        colDesc.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colDesc.MinimumWidth = VistaDpiHelper.ScalePx(300, Me)
        colDesc.FillWeight = 60.0F

        dgvCategories.AddNotSortableColumn("colStatus", "Status", VistaDpiHelper.ScalePx(95, Me), VistaColumnKind.CriticalData)
    End Sub

    Private Async Function LoadCategoriesAsync() As Task
        If _catalogService Is Nothing OrElse IsDisposed Then Return
        _categories = Await _catalogService.GetCategoriesAsync(chkShowArchived.Checked)
        If IsDisposed Then Return
        dgvCategories.Rows.Clear()
        For Each c In _categories
            Dim idx As Integer = dgvCategories.Rows.Add(c.Name, c.Description, If(c.IsDeleted, "Archived", "Active"))
            dgvCategories.Rows(idx).Tag = c
            dgvCategories.Rows(idx).Cells("colStatus").ApplyStatusCellStyle(If(c.IsDeleted, VistaStatusTone.Info, VistaStatusTone.Success))
        Next
        If _categories.Count > 0 Then
            dgvCategories.Rows(0).Selected = True
            BindSelection(TryCast(dgvCategories.Rows(0).Tag, ProductCategory))
        Else
            ClearEditorForNew()
        End If
    End Function

    Private Sub BindSelection(cat As ProductCategory)
        _selectedCategory = cat
        If cat Is Nothing Then
            ClearEditorForNew()
            Return
        End If

        txtName.Text = cat.Name
        txtDescription.Text = cat.Description
        btnArchiveRestore.Enabled = Not _isReadOnly
        btnArchiveRestore.Text = If(cat.IsDeleted, "Restore", "Archive")
        btnSave.Enabled = (Not _isReadOnly AndAlso Not cat.IsDeleted)
    End Sub

    Private Sub ClearEditorForNew()
        _selectedCategory = Nothing
        txtName.Text = String.Empty
        txtDescription.Text = String.Empty
        btnArchiveRestore.Enabled = False
        btnArchiveRestore.Text = "Archive"
        btnSave.Enabled = Not _isReadOnly
        txtName.Focus()
    End Sub

    Private Sub dgvCategories_SelectionChanged(sender As Object, e As EventArgs) Handles dgvCategories.SelectionChanged
        If dgvCategories.SelectedRows.Count = 0 Then Return
        BindSelection(TryCast(dgvCategories.SelectedRows(0).Tag, ProductCategory))
    End Sub

    Private Async Sub chkShowArchived_CheckedChanged(sender As Object, e As EventArgs) Handles chkShowArchived.CheckedChanged
        If IsHandleCreated AndAlso Visible Then
            Await LoadCategoriesAsync()
        End If
    End Sub

    Private Sub btnNew_Click(sender As Object, e As EventArgs) Handles btnNew.Click
        lblError.Visible = False
        dgvCategories.ClearSelection()
        ClearEditorForNew()
    End Sub

    Private Async Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        lblError.Visible = False
        If _catalogService Is Nothing Then Return
        btnSave.Enabled = False
        Dim conflictEx As ConcurrencyConflictException = Nothing
        Try
            Dim req As New SaveCategoryRequest() With {
                .Name = txtName.Text,
                .Description = txtDescription.Text
            }
            If _selectedCategory Is Nothing Then
                Await _catalogService.CreateCategoryAsync(req)
            Else
                Await _catalogService.UpdateCategoryAsync(_selectedCategory.Id, req, _selectedCategory.RowVersion)
            End If
            _changed = True
            Await LoadCategoriesAsync()
        Catch ex As ConcurrencyConflictException
            conflictEx = ex
        Catch ex As Exception
            lblError.Text = ex.Message
            lblError.Visible = True
        Finally
            btnSave.Enabled = Not _isReadOnly
        End Try

        If conflictEx IsNot Nothing AndAlso InventoryShellHelper.ShowConcurrencyConflict(Me, conflictEx.Message) Then
            Await LoadCategoriesAsync()
        End If
    End Sub

    Private Async Sub btnArchiveRestore_Click(sender As Object, e As EventArgs) Handles btnArchiveRestore.Click
        lblError.Visible = False
        If _catalogService Is Nothing OrElse _selectedCategory Is Nothing Then Return
        btnArchiveRestore.Enabled = False
        Dim conflictEx As ConcurrencyConflictException = Nothing
        Try
            If _selectedCategory.IsDeleted Then
                Await _catalogService.RestoreCategoryAsync(_selectedCategory.Id, _selectedCategory.RowVersion)
            Else
                Await _catalogService.SoftDeleteCategoryAsync(_selectedCategory.Id, _selectedCategory.RowVersion)
            End If
            _changed = True
            Await LoadCategoriesAsync()
        Catch ex As ConcurrencyConflictException
            conflictEx = ex
        Catch ex As Exception
            lblError.Text = ex.Message
            lblError.Visible = True
        Finally
            btnArchiveRestore.Enabled = Not _isReadOnly
        End Try

        If conflictEx IsNot Nothing AndAlso InventoryShellHelper.ShowConcurrencyConflict(Me, conflictEx.Message) Then
            Await LoadCategoriesAsync()
        End If
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        DialogResult = If(Changed, DialogResult.OK, DialogResult.Cancel)
        Close()
    End Sub
End Class
