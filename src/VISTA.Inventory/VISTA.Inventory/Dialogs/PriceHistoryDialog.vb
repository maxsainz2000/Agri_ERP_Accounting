Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Windows.Forms
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Services
Imports VISTA.Shared.UI

Public Class PriceHistoryDialog
    Private ReadOnly _catalogService As ProductCatalogService
    Private ReadOnly _selectedProductId As Integer?
    Private ReadOnly _selectedProductName As String
#If DEBUG Then
    Private _initialLoadTask As Task = Task.CompletedTask

    Friend ReadOnly Property InitialLoadTask As Task
        Get
            Return _initialLoadTask
        End Get
    End Property
#End If

    Public Sub New(catalogService As ProductCatalogService, Optional selectedProductId As Integer? = Nothing, Optional selectedProductName As String = Nothing)
        InitializeComponent()
        _catalogService = catalogService
        _selectedProductId = selectedProductId
        _selectedProductName = selectedProductName

        BackColor = UiThemePalette.Bg
        Font = UiThemePalette.BodyFont
        pnlHeaderCard.AccentColor = UiThemePalette.Primary
        pnlHeaderCard.CardPaddingLogical = 10
        pnlGridCard.CardPaddingLogical = 10
        tlpHeader.BackColor = UiThemePalette.Surface
        flpFooter.BackColor = UiThemePalette.Bg

        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        VistaControlStyling.StyleSecondaryButton(btnClose, UiDensityProfile.ErpOperational)

        dgvHistory.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        ConfigureColumns()

        If Not _selectedProductId.HasValue Then
            chkAllProducts.Checked = True
            chkAllProducts.Enabled = False
        Else
            chkAllProducts.Checked = False
            lblTitle.Text = $"Retail Price History — {_selectedProductName}"
        End If

        AddHandler Shown, Async Sub(s, e)
                                Dim t = LoadHistoryAsync()
#If DEBUG Then
                                _initialLoadTask = t
#End If
                                Await t
                            End Sub
    End Sub

    Private Sub ConfigureColumns()
        dgvHistory.Columns.Clear()
        dgvHistory.AddNotSortableColumn("colChangedAt", "Changed (PHT)", VistaDpiHelper.ScalePx(118, Me), VistaColumnKind.CriticalData)

        Dim colProduct = dgvHistory.AddNotSortableColumn("colProduct", "Product", 170, VistaColumnKind.EllipsizableText)
        colProduct.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProduct.MinimumWidth = VistaDpiHelper.ScalePx(170, Me)
        colProduct.FillWeight = 45.0F

        Dim colOldPrice = dgvHistory.AddNotSortableColumn("colOldPrice", "Old Price", VistaDpiHelper.ScalePx(92, Me), VistaColumnKind.CriticalData)
        colOldPrice.ApplyCurrencyColumn()

        Dim colNewPrice = dgvHistory.AddNotSortableColumn("colNewPrice", "New Price", VistaDpiHelper.ScalePx(92, Me), VistaColumnKind.CriticalData)
        colNewPrice.ApplyCurrencyColumn()

        dgvHistory.AddNotSortableColumn("colChangedBy", "Changed By", VistaDpiHelper.ScalePx(96, Me), VistaColumnKind.CriticalData)
        dgvHistory.AddNotSortableColumn("colAuthorizedBy", "Authorized By", VistaDpiHelper.ScalePx(106, Me), VistaColumnKind.CriticalData)

        Dim colReason = dgvHistory.AddNotSortableColumn("colReason", "Reason", 160, VistaColumnKind.EllipsizableText)
        colReason.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colReason.MinimumWidth = VistaDpiHelper.ScalePx(160, Me)
        colReason.FillWeight = 55.0F
    End Sub

    Private Async Function LoadHistoryAsync() As Task
        If _catalogService Is Nothing OrElse IsDisposed Then Return
        Try
            Dim filterId As Integer? = If(chkAllProducts.Checked, CType(Nothing, Integer?), _selectedProductId)
            lblTitle.Text = If(chkAllProducts.Checked OrElse Not _selectedProductId.HasValue,
                               "Retail Price Change History — All Products",
                               $"Retail Price Change History — {_selectedProductName}")

            Dim rows As IReadOnlyList(Of ProductPriceHistoryEntry) = Await _catalogService.GetPriceHistoryAsync(filterId, 200)
            If IsDisposed Then Return

            dgvHistory.Rows.Clear()
            If rows.Count = 0 Then
                dgvHistory.Visible = False
                stateOverlay.ShowEmpty(
                    "No price changes recorded",
                    "Retail price updates with an audit reason will appear here.",
                    Nothing,
                    Nothing)
                Return
            End If

            dgvHistory.Visible = True
            stateOverlay.HideOverlay()
            For Each r In rows
                dgvHistory.Rows.Add(
                    InventoryDateNormalization.ToManilaDate(r.ChangedAt).ToString("yyyy-MM-dd"),
                    r.ProductName,
                    r.OldPrice,
                    r.NewPrice,
                    r.ChangedBy,
                    If(r.AuthorizedBy, "—"),
                    r.Reason)
            Next
        Catch ex As Exception
            If IsDisposed Then Return
            dgvHistory.Rows.Clear()
            dgvHistory.Visible = False
            stateOverlay.ShowError(
                "Unable to load price history",
                ex.Message,
                "Retry",
                Sub()
                    Dim t = LoadHistoryAsync()
                End Sub)
        End Try
    End Function

    Private Async Sub chkAllProducts_CheckedChanged(sender As Object, e As EventArgs) Handles chkAllProducts.CheckedChanged
        If IsHandleCreated AndAlso Visible Then
            Await LoadHistoryAsync()
        End If
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        Close()
    End Sub
End Class
