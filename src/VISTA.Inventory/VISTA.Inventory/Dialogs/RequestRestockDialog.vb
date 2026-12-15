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

Public Class RequestRestockDialog
    Private ReadOnly _restockService As RestockRequestService
    Private ReadOnly _selectedProduct As ProductDashboardRowDto
    Private ReadOnly _role As UserRole
    Private ReadOnly _openHistoryTab As Boolean
    Private _requests As IReadOnlyList(Of RestockRequest) = Array.Empty(Of RestockRequest)()

    Private _wasMutated As Boolean

    Public ReadOnly Property WasMutated As Boolean
        Get
            Return _wasMutated
        End Get
    End Property

    Public Sub New(
        restockService As RestockRequestService,
        Optional selectedProduct As ProductDashboardRowDto = Nothing,
        Optional role As UserRole = UserRole.InventoryClerk,
        Optional openHistoryTab As Boolean = False)

        InitializeComponent()
        _restockService = restockService
        _selectedProduct = selectedProduct
        _role = role
        _openHistoryTab = openHistoryTab

        ApplyTheme()
        ConfigureGrid()
        BindInitialState()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        pnlSnapshotCard.AccentColor = UiThemePalette.Primary
        pnlSnapshotCard.CardPaddingLogical = 10
        tlpSnapshot.BackColor = UiThemePalette.Surface
        lblProductVal.Font = UiThemePalette.HeaderFont
        lblProductVal.ForeColor = UiThemePalette.Text
        lblMetricsVal.Font = UiThemePalette.BodyFont
        lblMetricsVal.ForeColor = UiThemePalette.Muted

        VistaControlStyling.StylePrimaryButton(btnSubmit, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnClose, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleDangerButton(btnCancelRequest, UiDensityProfile.ErpOperational)
        dgvRequests.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvRequests.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

        AddHandler Shown, Async Sub(s, e)
                                If _restockService IsNot Nothing Then
                                    Await RefreshRequestsAsync()
                                Else
                                    LoadPreviewSampleData()
                                End If
                            End Sub
    End Sub

    Private Sub ConfigureGrid()
        dgvRequests.Columns.Clear()
        dgvRequests.AddNotSortableColumn("colCode", "Request #", 92, VistaColumnKind.CriticalData)
        dgvRequests.AddNotSortableColumn("colProduct", "Product", 170, VistaColumnKind.EllipsizableText)
        dgvRequests.AddNotSortableColumn("colQty", "Qty", 60, VistaColumnKind.CriticalData)
        dgvRequests.AddNotSortableColumn("colUrgency", "Urgency", 76, VistaColumnKind.CriticalData)
        dgvRequests.AddNotSortableColumn("colStatus", "Status", 104, VistaColumnKind.CriticalData)
        dgvRequests.AddNotSortableColumn("colPoRef", "PO Ref", 84, VistaColumnKind.CriticalData)
        dgvRequests.AddNotSortableColumn("colNotes", "Reason / Review", 160, VistaColumnKind.EllipsizableText)
        AddHandler dgvRequests.SelectionChanged, Sub(s, e) UpdateActionState()
    End Sub

    Private Sub BindInitialState()
        cboUrgency.Items.Clear()
        For Each u As String In RestockUrgency.Allowed
            cboUrgency.Items.Add(u)
        Next

        Dim isOwner As Boolean = (_role = UserRole.Owner)
        If isOwner Then
            btnSubmit.Visible = False
            btnCancelRequest.Visible = False
        End If

        If _selectedProduct IsNot Nothing AndAlso Not isOwner Then
            lblProductVal.Text = $"{_selectedProduct.Sku} — {_selectedProduct.ProductName}"
            Dim runwayText As String = If(
                _selectedProduct.DaysUntilStockout.HasValue,
                $"{_selectedProduct.DaysUntilStockout.Value:N1} days",
                "N/A")
            lblMetricsVal.Text =
                $"Stock: {_selectedProduct.CurrentStock:N0} {_selectedProduct.Unit} | " &
                $"Min Thr: {_selectedProduct.MinimumThreshold:N0} | " &
                $"30d Avg/Day: {_selectedProduct.AvgDailySales:N2} | " &
                $"Est. Runway: {runwayText}"

            Dim defaultUrgency As String = RestockUrgency.Normal
            If _selectedProduct.CurrentStock <= 0 OrElse
               (_selectedProduct.DaysUntilStockout.HasValue AndAlso _selectedProduct.DaysUntilStockout.Value <= 7.0D) Then
                defaultUrgency = RestockUrgency.Critical
            ElseIf _selectedProduct.CurrentStock <= _selectedProduct.MinimumThreshold OrElse
                   (_selectedProduct.DaysUntilStockout.HasValue AndAlso _selectedProduct.DaysUntilStockout.Value <= 14.0D) Then
                defaultUrgency = RestockUrgency.High
            End If
            cboUrgency.SelectedItem = defaultUrgency

            Dim recommended As Integer
            If _selectedProduct.AvgDailySales > 0D Then
                recommended = Math.Max(1, CInt(Math.Ceiling(_selectedProduct.AvgDailySales * 14D)) - _selectedProduct.CurrentStock)
            Else
                recommended = Math.Max(1, (_selectedProduct.MinimumThreshold * 2) - _selectedProduct.CurrentStock)
            End If
            nudQuantity.Value = Math.Min(nudQuantity.Maximum, CDec(recommended))
            txtReason.Text = $"Low stock alert ({_selectedProduct.CurrentStock:N0} remaining; 14-day cover)."
        Else
            If tabMain.TabPages.Contains(tabNewRequest) AndAlso (_selectedProduct Is Nothing OrElse isOwner) Then
                tabMain.TabPages.Remove(tabNewRequest)
            End If
        End If

        If _openHistoryTab OrElse Not tabMain.TabPages.Contains(tabNewRequest) Then
            tabMain.SelectedTab = tabSubmitted
        End If
        UpdateActionState()
    End Sub

    Private Sub tabMain_SelectedIndexChanged(sender As Object, e As EventArgs) Handles tabMain.SelectedIndexChanged
        UpdateActionState()
    End Sub

    Private Sub UpdateActionState()
        Dim onNewTab As Boolean = (tabMain.SelectedTab Is tabNewRequest)
        Dim isOwner As Boolean = (_role = UserRole.Owner)
        btnSubmit.Visible = (Not isOwner) AndAlso onNewTab AndAlso (_selectedProduct IsNot Nothing)
        btnSubmit.Enabled = btnSubmit.Visible

        Dim selectedReq As RestockRequest = SelectedRequest()
        btnCancelRequest.Enabled = (Not isOwner) AndAlso (selectedReq IsNot Nothing) AndAlso
            String.Equals(selectedReq.Status, RestockRequestStatus.Open, StringComparison.Ordinal)
    End Sub

    Private Function SelectedRequest() As RestockRequest
        If dgvRequests.SelectedRows.Count = 0 Then Return Nothing
        Return TryCast(dgvRequests.SelectedRows(0).Tag, RestockRequest)
    End Function

    Private Async Function RefreshRequestsAsync() As Task
        If _restockService Is Nothing Then Return
        Try
            _requests = Await _restockService.GetRequestsAsync(limit:=200)
            BindGrid(_requests)
        Catch ex As Exception
            InventoryShellHelper.ShowWarning(Me, ex.Message)
        End Try
    End Function

    Private Sub BindGrid(items As IReadOnlyList(Of RestockRequest))
        dgvRequests.Rows.Clear()
        For Each r As RestockRequest In items
            Dim poRef As String = If(r.ConvertedToPOId.HasValue, $"PO #{r.ConvertedToPOId.Value}", "-")
            Dim noteText As String = If(String.IsNullOrWhiteSpace(r.ReviewNotes), r.Reason, $"{r.Reason} — {r.ReviewNotes}")
            Dim idx As Integer = dgvRequests.Rows.Add(
                r.DisplayCode,
                r.ProductName,
                r.RequestedQuantity.ToString("N0"),
                r.Urgency,
                r.Status,
                poRef,
                noteText)
            dgvRequests.Rows(idx).Tag = r

            Dim urgencyTone As VistaStatusTone = If(
                r.Urgency = RestockUrgency.Critical,
                VistaStatusTone.Danger,
                If(r.Urgency = RestockUrgency.High, VistaStatusTone.Warning, VistaStatusTone.Info))
            dgvRequests.Rows(idx).Cells("colUrgency").ApplyStatusCellStyle(urgencyTone)

            Dim statusTone As VistaStatusTone = If(
                r.Status = RestockRequestStatus.ConvertedToPO,
                VistaStatusTone.Success,
                If(r.Status = RestockRequestStatus.Open, VistaStatusTone.Warning, VistaStatusTone.Info))
            dgvRequests.Rows(idx).Cells("colStatus").ApplyStatusCellStyle(statusTone)
        Next
        UpdateActionState()
    End Sub

    Private Async Sub btnSubmit_Click(sender As Object, e As EventArgs) Handles btnSubmit.Click
        If _restockService Is Nothing OrElse _selectedProduct Is Nothing Then Return
        btnSubmit.Enabled = False
        Try
            Await _restockService.CreateRequestAsync(New CreateRestockRequestDto() With {
                .ProductId = _selectedProduct.ProductId,
                .RequestedQuantity = CInt(nudQuantity.Value),
                .Urgency = If(cboUrgency.SelectedItem?.ToString(), RestockUrgency.Normal),
                .Reason = txtReason.Text
            })
            _wasMutated = True
            Await RefreshRequestsAsync()
            tabMain.SelectedTab = tabSubmitted
        Catch ex As Exception
            InventoryShellHelper.ShowWarning(Me, ex.Message)
        Finally
            UpdateActionState()
        End Try
    End Sub

    Private Async Sub btnCancelRequest_Click(sender As Object, e As EventArgs) Handles btnCancelRequest.Click
        Dim req As RestockRequest = SelectedRequest()
        If req Is Nothing OrElse _restockService Is Nothing Then Return
        btnCancelRequest.Enabled = False
        Dim shouldRefresh As Boolean = False
        Try
            Await _restockService.CancelRequestAsync(req.Id, req.RowVersion)
            _wasMutated = True
            shouldRefresh = True
        Catch ex As ConcurrencyConflictException
            InventoryShellHelper.ShowWarning(Me, ex.Message)
            shouldRefresh = True
        Catch ex As Exception
            InventoryShellHelper.ShowWarning(Me, ex.Message)
        Finally
            UpdateActionState()
        End Try
        If shouldRefresh Then
            Await RefreshRequestsAsync()
        End If
    End Sub

    Public Sub LoadPreviewSampleData()
        BindGrid({
            New RestockRequest() With {
                .Id = 1, .ProductId = 1, .ProductName = "Complete Fertilizer (14-14-14)",
                .RequestedQuantity = 25, .Urgency = RestockUrgency.Critical,
                .Status = RestockRequestStatus.Open, .Reason = "2 days runway remaining.",
                .RequestedBy = "invclerk", .RowVersion = 1UL
            },
            New RestockRequest() With {
                .Id = 2, .ProductId = 3, .ProductName = "Hybrid Corn Seeds 5kg",
                .RequestedQuantity = 15, .Urgency = RestockUrgency.High,
                .Status = RestockRequestStatus.ConvertedToPO, .ConvertedToPOId = 12,
                .Reason = "Planting season surge.", .ReviewNotes = "Added to Draft PO",
                .RequestedBy = "invclerk", .RowVersion = 2UL
            }
        })
    End Sub
End Class
