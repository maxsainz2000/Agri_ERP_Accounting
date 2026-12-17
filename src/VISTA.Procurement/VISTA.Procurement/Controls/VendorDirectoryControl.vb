Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class VendorDirectoryControl
    Private ReadOnly _vendorService As VendorService
    Private _vendors As List(Of Vendor) = New List(Of Vendor)()
    Private _searchDebounceTimer As System.Windows.Forms.Timer
    Private _suppressSearchTextChanged As Boolean

    Public Sub New()
        InitializeComponent()
        ApplyTheme()
        ConfigureGrid()
        InitializeSearchTimer()
    End Sub

    Public Sub New(vendorService As VendorService)
        Me.New()
        _vendorService = vendorService
        ApplyRolePermissions(SessionContext.CurrentRole)
    End Sub

    Public Sub ApplyRolePermissions(role As UserRole)
        Dim canManage As Boolean = (role = UserRole.Manager OrElse role = UserRole.SuperAdmin)
        btnAdd.Visible = canManage
        btnEdit.Visible = canManage
        btnDelete.Visible = canManage
        btnRestore.Visible = canManage
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        pnlToolbarCard.CardPaddingLogical = 10
        pnlGridCard.CardPaddingLogical = 10
        flpToolbar.BackColor = UiThemePalette.Surface
        chkShowArchived.ForeColor = UiThemePalette.Text

        dgvVendors.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnAdd, UiDensityProfile.ErpOperational)
        For Each btn As Button In {btnEdit, btnRestore}
            VistaControlStyling.StyleSecondaryButton(btn, UiDensityProfile.ErpOperational)
        Next
        VistaControlStyling.StyleDangerButton(btnDelete, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvVendors.Columns.Clear()
        dgvVendors.AddNotSortableColumn("colName", "Supplier Name", VistaDpiHelper.ScalePx(180, Me), VistaColumnKind.EllipsizableText)
        dgvVendors.AddNotSortableColumn("colContact", "Contact Person", VistaDpiHelper.ScalePx(132, Me), VistaColumnKind.EllipsizableText)
        dgvVendors.AddNotSortableColumn("colPhone", "Phone", VistaDpiHelper.ScalePx(110, Me), VistaColumnKind.CriticalData)
        dgvVendors.AddNotSortableColumn("colEmail", "Email", VistaDpiHelper.ScalePx(168, Me), VistaColumnKind.EllipsizableText)

        Dim colLead = dgvVendors.AddNotSortableColumn("colLead", "Lead (d)", VistaDpiHelper.ScalePx(72, Me), VistaColumnKind.CriticalData)
        colLead.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colLead.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colTerms = dgvVendors.AddNotSortableColumn("colTerms", "Terms (d)", VistaDpiHelper.ScalePx(80, Me), VistaColumnKind.CriticalData)
        colTerms.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colTerms.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        dgvVendors.AddNotSortableColumn("colStatus", "Status", VistaDpiHelper.ScalePx(80, Me), VistaColumnKind.CriticalData)

        Dim colNotes = dgvVendors.AddNotSortableColumn("colNotes", "Notes", 110, VistaColumnKind.EllipsizableText)
        colNotes.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colNotes.MinimumWidth = VistaDpiHelper.ScalePx(110, Me)
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _vendorService Is Nothing Then Return
        Try
            _vendors = (Await _vendorService.GetAllAsync(chkShowArchived.Checked, txtSearch.Text)).ToList()
            BindGrid()
        Catch ex As Exception
            _vendors.Clear()
            dgvVendors.Rows.Clear()
            dgvVendors.Visible = False
            stateOverlay.ShowError(
                "Unable to load suppliers",
                ex.Message,
                "Retry",
                Sub()
                    Dim t = RefreshDataAsync()
                End Sub)
        End Try
    End Function

    Public Sub LoadPreviewSampleData(role As UserRole)
        ApplyRolePermissions(role)
        _vendors = New List(Of Vendor) From {
            New Vendor() With {.Id = 1, .Name = "AgriChem Supplies", .ContactPerson = "Juan dela Cruz", .Phone = "09171234567", .Email = "sales@agrichemsupplies.ph", .DefaultLeadTimeDays = 5, .PaymentTermsDays = 30, .Notes = "Pesticides & fertilizers"},
            New Vendor() With {.Id = 2, .Name = "FarmFresh Seeds Corp.", .ContactPerson = "Maria Santos", .Phone = "09189876543", .Email = "orders@farmfreshseeds.ph", .DefaultLeadTimeDays = 7, .PaymentTermsDays = 15, .Notes = "Certified seeds"},
            New Vendor() With {.Id = 3, .Name = "Golden Feeds Trading", .ContactPerson = "Pedro Reyes", .Phone = "09205551234", .Email = "info@goldenfeedstrading.ph", .DefaultLeadTimeDays = 3, .PaymentTermsDays = 45, .Notes = "Livestock feeds"}
        }
        BindGrid()
    End Sub

    Private Sub BindGrid()
        dgvVendors.Rows.Clear()
        If _vendors.Count = 0 Then
            dgvVendors.Visible = False
            stateOverlay.ShowEmpty(
                "No suppliers match these filters",
                "Clear your search text or toggle Show Archived to view all suppliers.",
                "Clear Filters",
                Sub()
                    _suppressSearchTextChanged = True
                    Try
                        If _searchDebounceTimer IsNot Nothing Then _searchDebounceTimer.Stop()
                        txtSearch.Clear()
                    Finally
                        _suppressSearchTextChanged = False
                    End Try
                    chkShowArchived.Checked = False
                    Dim t = RefreshDataAsync()
                End Sub)
            Return
        End If

        dgvVendors.Visible = True
        stateOverlay.HideOverlay()
        For Each v As Vendor In _vendors
            Dim rowIdx As Integer = dgvVendors.Rows.Add(
                v.Name,
                v.ContactPerson,
                v.Phone,
                If(v.Email, String.Empty),
                v.DefaultLeadTimeDays,
                v.PaymentTermsDays,
                If(v.IsDeleted, "Archived", "Active"),
                If(v.Notes, String.Empty))
            dgvVendors.Rows(rowIdx).Cells("colStatus").ApplyStatusCellStyle(If(v.IsDeleted, VistaStatusTone.Info, VistaStatusTone.Success))
            If v.IsDeleted Then
                dgvVendors.Rows(rowIdx).DefaultCellStyle.ForeColor = UiThemePalette.Muted
            End If
        Next
    End Sub

    Private Function GetSelectedVendor() As Vendor
        If dgvVendors.CurrentRow Is Nothing OrElse dgvVendors.CurrentRow.Index < 0 OrElse dgvVendors.CurrentRow.Index >= _vendors.Count Then
            Return Nothing
        End If
        Return _vendors(dgvVendors.CurrentRow.Index)
    End Function

    Private Async Sub btnAdd_Click(sender As Object, e As EventArgs) Handles btnAdd.Click
        If _vendorService Is Nothing Then Return
        Using dlg As New VendorEditorDialog(_vendorService)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                Await RefreshDataAsync()
            End If
        End Using
    End Sub

    Private Async Sub btnEdit_Click(sender As Object, e As EventArgs) Handles btnEdit.Click
        Dim selected As Vendor = GetSelectedVendor()
        If selected Is Nothing OrElse _vendorService Is Nothing Then Return
        If selected.IsDeleted Then
            ProcurementShellHelper.ShowWarning(FindForm(), "Restore archived supplier before editing.")
            Return
        End If
        Using dlg As New VendorEditorDialog(_vendorService, selected)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                Await RefreshDataAsync()
            End If
        End Using
    End Sub

    Private Async Sub btnDelete_Click(sender As Object, e As EventArgs) Handles btnDelete.Click
        Dim selected As Vendor = GetSelectedVendor()
        If selected Is Nothing OrElse _vendorService Is Nothing OrElse selected.IsDeleted Then Return
        If MessageBox.Show($"Archive supplier '{selected.Name}'?", "Confirm Archive", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then
            Return
        End If
        Dim shouldRefresh As Boolean = False
        Try
            Await _vendorService.DeleteAsync(selected.Id, selected.RowVersion)
            shouldRefresh = True
        Catch ex As ConcurrencyConflictException
            Using conflict As New ConcurrencyConflictForm(ex.Message)
                conflict.ShowDialog(FindForm())
            End Using
            shouldRefresh = True
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(FindForm(), ex.Message)
        End Try
        If shouldRefresh Then Await RefreshDataAsync()
    End Sub

    Private Async Sub btnRestore_Click(sender As Object, e As EventArgs) Handles btnRestore.Click
        Dim selected As Vendor = GetSelectedVendor()
        If selected Is Nothing OrElse _vendorService Is Nothing OrElse Not selected.IsDeleted Then Return
        Dim shouldRefresh As Boolean = False
        Try
            Await _vendorService.RestoreVendorAsync(selected.Id, selected.RowVersion)
            shouldRefresh = True
        Catch ex As ConcurrencyConflictException
            Using conflict As New ConcurrencyConflictForm(ex.Message)
                conflict.ShowDialog(FindForm())
            End Using
            shouldRefresh = True
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(FindForm(), ex.Message)
        End Try
        If shouldRefresh Then Await RefreshDataAsync()
    End Sub

    Private Async Sub chkShowArchived_CheckedChanged(sender As Object, e As EventArgs) Handles chkShowArchived.CheckedChanged
        If _vendorService IsNot Nothing Then
            Await RefreshDataAsync()
        End If
    End Sub

    Private Sub InitializeSearchTimer()
        _searchDebounceTimer = New System.Windows.Forms.Timer() With {.Interval = 250}
        AddHandler _searchDebounceTimer.Tick, AddressOf OnSearchDebounceTick
    End Sub

    Private Sub DisposeSearchTimer()
        If _searchDebounceTimer IsNot Nothing Then
            RemoveHandler _searchDebounceTimer.Tick, AddressOf OnSearchDebounceTick
            _searchDebounceTimer.Stop()
            _searchDebounceTimer.Dispose()
            _searchDebounceTimer = Nothing
        End If
    End Sub

    Protected Overrides Sub OnHandleDestroyed(e As EventArgs)
        DisposeSearchTimer()
        MyBase.OnHandleDestroyed(e)
    End Sub

    Private Sub txtSearch_TextChanged(sender As Object, e As EventArgs) Handles txtSearch.TextChanged
        If _suppressSearchTextChanged OrElse _vendorService Is Nothing OrElse _searchDebounceTimer Is Nothing OrElse IsDisposed Then Return
        _searchDebounceTimer.Stop()
        _searchDebounceTimer.Start()
    End Sub

    Private Async Sub txtSearch_KeyDown(sender As Object, e As KeyEventArgs) Handles txtSearch.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            If _searchDebounceTimer IsNot Nothing Then _searchDebounceTimer.Stop()
            If _vendorService IsNot Nothing Then
                Await RefreshDataAsync()
            End If
        End If
    End Sub

    Private Async Sub OnSearchDebounceTick(sender As Object, e As EventArgs)
        If _searchDebounceTimer IsNot Nothing Then _searchDebounceTimer.Stop()
        If IsDisposed OrElse Not IsHandleCreated OrElse _vendorService Is Nothing Then Return
        Await RefreshDataAsync()
    End Sub
End Class
