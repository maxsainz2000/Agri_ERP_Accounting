Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Globalization
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.PointOfSale.Calculators
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Printing
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class SalesCartControl
    Public Event DataMutated As EventHandler

    Private ReadOnly _checkoutService As CheckoutService
    Private ReadOnly _creditService As CreditManagementService
    Private ReadOnly _vatService As VatSettingsService
    Private ReadOnly _integrityService As ReceiptIntegrityService
    Private ReadOnly _printer As WinFormsReceiptPrinter
    Private ReadOnly _terminalId As String
    Private ReadOnly _shiftService As CashierShiftService
    Private ReadOnly _paymentIntentService As PaymentIntentService
    Private ReadOnly _authService As AuthenticationService

    Private _refreshCts As CancellationTokenSource
    Private _searchCts As CancellationTokenSource
    Private _searchDebounceTimer As System.Windows.Forms.Timer
    Private _suppressSearchTextChanged As Boolean
    Private _catalogItems As IReadOnlyList(Of PosProductCatalogItem) = Array.Empty(Of PosProductCatalogItem)()
    Private ReadOnly _cartLines As New List(Of CartLineState)()
    Private _heldCart As HeldCartSnapshot
    Private _cartDiscountAmount As Decimal = 0D
    Private _cartDiscountCategory As String = "Manual"
    Private _cartDiscountAuthorizedBy As String
    Private _selectedCustomer As CreditAccount
    Private _vatConfig As New VatConfiguration() With {.IsVatRegistered = False, .VatRate = 0.12D, .NonVatPercentageTaxRate = 0.03D, .BusinessName = "Villon Farm Supply"}
    Private _lastCalc As CheckoutCalculationResult
    Private _checkoutBusy As Boolean
    Private _activeShiftId As Integer?

    Public Sub New(
        checkoutService As CheckoutService,
        creditService As CreditManagementService,
        vatService As VatSettingsService,
        integrityService As ReceiptIntegrityService,
        printer As WinFormsReceiptPrinter,
        terminalId As String,
        Optional shiftService As CashierShiftService = Nothing,
        Optional paymentIntentService As PaymentIntentService = Nothing,
        Optional authService As AuthenticationService = Nothing)

        InitializeComponent()
        _checkoutService = checkoutService
        _creditService = creditService
        _vatService = vatService
        _integrityService = integrityService
        _printer = printer
        _terminalId = If(String.IsNullOrWhiteSpace(terminalId), "POS-01", terminalId.Trim())
        _shiftService = shiftService
        _paymentIntentService = paymentIntentService
        _authService = authService

        ApplyTheme()
        ConfigureGrids()
        cboPaymentMethod.Items.AddRange(New Object() {"Cash", "GCash", "Bank Transfer", "Credit (Utang)"})
        cboPaymentMethod.SelectedIndex = 0
        RecalculateAndBindCart()
    End Sub

    Public Sub CancelPendingRefresh()
        If _searchDebounceTimer IsNot Nothing Then
            _searchDebounceTimer.Stop()
            RemoveHandler _searchDebounceTimer.Tick, AddressOf OnSearchDebounceTick
            _searchDebounceTimer.Dispose()
            _searchDebounceTimer = Nothing
        End If
        If _searchCts IsNot Nothing Then
            Try
                _searchCts.Cancel()
            Catch
            End Try
            _searchCts.Dispose()
            _searchCts = Nothing
        End If
        If _refreshCts IsNot Nothing Then
            Try
                _refreshCts.Cancel()
            Catch
            End Try
            _refreshCts.Dispose()
            _refreshCts = Nothing
        End If
    End Sub

    Public Async Function RefreshDataAsync() As Task
        If _checkoutService Is Nothing OrElse _vatService Is Nothing Then Return
        CancelPendingRefresh()
        _refreshCts = New CancellationTokenSource()
        Dim ct As CancellationToken = _refreshCts.Token

        Try
            Dim vatTask = _vatService.GetCurrentAsync(ct)
            Dim catTask = _checkoutService.SearchCatalogAsync(txtSearch.Text, 100, ct)
            Await Task.WhenAll(vatTask, catTask)

            _vatConfig = vatTask.Result
            _catalogItems = catTask.Result
            If _shiftService IsNot Nothing Then
                Dim openShift = Await _shiftService.GetOpenShiftAsync(_terminalId, ct)
                _activeShiftId = If(openShift IsNot Nothing, CType(openShift.Id, Integer?), Nothing)
                lblCartTitle.Text = If(_activeShiftId.HasValue, $"Active Sales Cart — Shift #{_activeShiftId.Value} Open", "Active Sales Cart — No Open Shift")
                lblCartTitle.ForeColor = If(_activeShiftId.HasValue, UiThemePalette.Primary, UiThemePalette.DangerText)
            End If
            BindCatalogGrid()
            RecalculateAndBindCart()
        Catch ex As OperationCanceledException
        Catch ex As Exception
            ShowNotice(ex.Message, True)
        End Try
    End Function

    Friend Sub SeedPreviewCart()
        _cartLines.Clear()
        Dim prod1 As PosProductCatalogItem = _catalogItems.FirstOrDefault(Function(i) i.ProductId = 1)
        Dim prod11 As PosProductCatalogItem = _catalogItems.FirstOrDefault(Function(i) i.ProductId = 11)
        If prod1 IsNot Nothing Then
            _cartLines.Add(New CartLineState() With {.ProductId = prod1.ProductId, .Sku = prod1.Sku, .ProductName = prod1.ProductName, .Quantity = 1, .UnitPrice = prod1.RetailPrice, .AvailableStock = prod1.AvailableStock, .Treatment = prod1.DefaultVatTreatment})
        Else
            _cartLines.Add(New CartLineState() With {.ProductId = 1, .Sku = "FERT-001", .ProductName = "Complete Fertilizer 14-14-14", .Quantity = 1, .UnitPrice = 1344D, .AvailableStock = 40, .Treatment = VatTreatment.Vatable})
        End If
        If prod11 IsNot Nothing Then
            _cartLines.Add(New CartLineState() With {.ProductId = prod11.ProductId, .Sku = prod11.Sku, .ProductName = prod11.ProductName, .Quantity = 1, .UnitPrice = prod11.RetailPrice, .AvailableStock = prod11.AvailableStock, .Treatment = prod11.DefaultVatTreatment})
        Else
            _cartLines.Add(New CartLineState() With {.ProductId = 11, .Sku = "SEED-001", .ProductName = "Hybrid Rice RC222", .Quantity = 1, .UnitPrice = 656D, .AvailableStock = 25, .Treatment = VatTreatment.Exempt})
        End If
        _cartDiscountAmount = 100D
        nudTendered.Value = 2000D
        RecalculateAndBindCart()
    End Sub

    Public Sub LoadPreviewSampleData()
        _vatConfig = New VatConfiguration() With {
            .Id = 1,
            .IsVatRegistered = True,
            .VatRate = 0.12D,
            .NonVatPercentageTaxRate = 0.03D,
            .BusinessTIN = "123-456-789-000",
            .BusinessName = "Villon Farm Supply"
        }
        _catalogItems = New PosProductCatalogItem() {
            New PosProductCatalogItem() With {.ProductId = 1, .Sku = "FERT-001", .ProductName = "Complete Fertilizer 14-14-14", .DefaultVatTreatment = VatTreatment.Vatable, .RetailPrice = 1344D, .AvailableStock = 40, .IsActive = True},
            New PosProductCatalogItem() With {.ProductId = 11, .Sku = "SEED-001", .ProductName = "Hybrid Rice RC222", .DefaultVatTreatment = VatTreatment.Exempt, .RetailPrice = 656D, .AvailableStock = 25, .IsActive = True},
            New PosProductCatalogItem() With {.ProductId = 6, .Sku = "PEST-001", .ProductName = "Malathion 57 EC", .DefaultVatTreatment = VatTreatment.Vatable, .RetailPrice = 480D, .AvailableStock = 5, .IsLowStock = True, .IsActive = True}
        }
        _cartLines.Clear()
        _cartLines.Add(New CartLineState() With {.ProductId = 1, .Sku = "FERT-001", .ProductName = "Complete Fertilizer 14-14-14", .Quantity = 1, .UnitPrice = 1344D, .AvailableStock = 40, .Treatment = VatTreatment.Vatable})
        _cartLines.Add(New CartLineState() With {.ProductId = 11, .Sku = "SEED-001", .ProductName = "Hybrid Rice RC222", .Quantity = 1, .UnitPrice = 656D, .AvailableStock = 25, .Treatment = VatTreatment.Exempt})
        _cartDiscountAmount = 100D
        nudTendered.Value = 2000D
        BindCatalogGrid()
        RecalculateAndBindCart()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg

        pnlCatalogPane.CardPaddingLogical = 10
        pnlCartPane.CardPaddingLogical = 10
        pnlTenderPane.CardPaddingLogical = 10

        pnlGrandTotalCard.AccentColor = UiThemePalette.Primary
        pnlGrandTotalCard.CardPaddingLogical = 10
        pnlGrandTotalCard.Height = VistaDpiHelper.ScalePx(74, Me)

        lblCatalogTitle.Font = UiThemePalette.SectionHeaderFont
        lblCatalogTitle.ForeColor = UiThemePalette.Primary
        lblCartTitle.Font = UiThemePalette.SectionHeaderFont
        lblCartTitle.ForeColor = UiThemePalette.Primary
        lblTenderTitle.Font = UiThemePalette.SectionHeaderFont
        lblTenderTitle.ForeColor = UiThemePalette.Primary

        lblCustomerCap.Font = UiThemePalette.CaptionFont
        lblCustomerCap.ForeColor = UiThemePalette.Muted
        lblCustomerName.Font = UiThemePalette.HeaderFont
        lblCustomerName.ForeColor = UiThemePalette.Text

        lblSubtotalCap.Font = UiThemePalette.BodyFont
        lblSubtotalCap.ForeColor = UiThemePalette.Muted
        lblSubtotalVal.Font = UiThemePalette.BodyFont
        lblSubtotalVal.ForeColor = UiThemePalette.Text

        lblDiscountCap.Font = UiThemePalette.BodyFont
        lblDiscountCap.ForeColor = UiThemePalette.Muted
        lblDiscountVal.Font = UiThemePalette.BodyFont
        lblDiscountVal.ForeColor = UiThemePalette.Text

        lblVatCap.Font = UiThemePalette.CaptionFont
        lblVatCap.ForeColor = UiThemePalette.Muted
        lblVatVal.Font = UiThemePalette.CaptionFont
        lblVatVal.ForeColor = UiThemePalette.Muted

        lblGrandTotalCap.Font = UiThemePalette.CaptionFont
        lblGrandTotalCap.ForeColor = UiThemePalette.Muted
        lblGrandTotalVal.Font = UiThemePalette.KpiValueFont
        lblGrandTotalVal.ForeColor = UiThemePalette.Primary

        lblMethodCap.Font = UiThemePalette.CaptionFont
        lblMethodCap.ForeColor = UiThemePalette.Muted
        lblTenderedCap.Font = UiThemePalette.CaptionFont
        lblTenderedCap.ForeColor = UiThemePalette.Muted
        lblChangeCap.Font = UiThemePalette.BodyFont
        lblChangeCap.ForeColor = UiThemePalette.Muted
        lblChangeVal.Font = UiThemePalette.TitleFont
        lblChangeVal.ForeColor = UiThemePalette.Text
        tlpChange.BackColor = UiThemePalette.SurfaceMuted

        lblNoticeBanner.Font = UiThemePalette.CaptionFont
        lblBlockedAlert.Font = UiThemePalette.CaptionFont
        lblBlockedAlert.ForeColor = UiThemePalette.DangerText
        lblShortcutHints.Font = UiThemePalette.CaptionFont
        lblShortcutHints.ForeColor = UiThemePalette.Muted

        dgvCatalog.ApplyVistaGridStyle(UiDensityProfile.PosCounter)
        dgvCatalog.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvCart.ApplyVistaGridStyle(UiDensityProfile.PosCounter)
        dgvCart.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

        VistaControlStyling.StylePrimaryButton(btnPay, UiDensityProfile.PosCounter)
        VistaControlStyling.StyleSecondaryButton(btnSearch, UiDensityProfile.PosCounter)
        btnSearch.Padding = New Padding(VistaDpiHelper.ScalePx(10, Me), 0, VistaDpiHelper.ScalePx(10, Me), 0)
        VistaControlStyling.StyleSecondaryButton(btnPickCustomer, UiDensityProfile.PosCounter)
        btnPickCustomer.Padding = New Padding(VistaDpiHelper.ScalePx(8, Me), 0, VistaDpiHelper.ScalePx(8, Me), 0)

        Dim tightPadX As Integer = VistaDpiHelper.ScalePx(6, Me)
        For Each b As Button In {btnPlusQty, btnMinusQty, btnRemove, btnCartTools}
            VistaControlStyling.StyleSecondaryButton(b, UiDensityProfile.PosCounter)
            b.Padding = New Padding(tightPadX, 0, tightPadX, 0)
        Next

        VistaControlStyling.AttachPosFocusTint(txtSearch)
        VistaControlStyling.AttachPosFocusTint(cboPaymentMethod)
        VistaControlStyling.AttachPosFocusTint(nudTendered)
    End Sub

    Private Sub ConfigureGrids()
        dgvCatalog.Columns.Clear()
        Dim colCatName = dgvCatalog.AddNotSortableColumn("colCatName", "Product", 100, VistaColumnKind.EllipsizableText)
        colCatName.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colCatName.MinimumWidth = VistaDpiHelper.ScalePx(100, Me)

        Dim colCatPrice = dgvCatalog.AddNotSortableColumn("colCatPrice", "Price", 72, VistaColumnKind.CriticalData)
        colCatPrice.ApplyCurrencyColumn()
        colCatPrice.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCatPrice.Width = VistaDpiHelper.ScalePx(72, Me)

        Dim colCatAvail = dgvCatalog.AddNotSortableColumn("colCatAvail", "Avail", 64, VistaColumnKind.CriticalData)
        colCatAvail.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colCatAvail.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
        colCatAvail.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCatAvail.Width = VistaDpiHelper.ScalePx(64, Me)

        dgvCart.Columns.Clear()
        Dim colCartItem = dgvCart.AddNotSortableColumn("colCartItem", "Item", 130, VistaColumnKind.EllipsizableText)
        colCartItem.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colCartItem.MinimumWidth = VistaDpiHelper.ScalePx(130, Me)

        Dim colCartQty = dgvCart.AddNotSortableColumn("colCartQty", "Qty", 46, VistaColumnKind.CriticalData)
        colCartQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colCartQty.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
        colCartQty.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCartQty.Width = VistaDpiHelper.ScalePx(46, Me)

        Dim colCartPrice = dgvCart.AddNotSortableColumn("colCartPrice", "Price", 78, VistaColumnKind.CriticalData)
        colCartPrice.ApplyCurrencyColumn()
        colCartPrice.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCartPrice.Width = VistaDpiHelper.ScalePx(78, Me)

        Dim colCartTotal = dgvCart.AddNotSortableColumn("colCartTotal", "Net Total", 88, VistaColumnKind.CriticalData)
        colCartTotal.ApplyCurrencyColumn()
        colCartTotal.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCartTotal.Width = VistaDpiHelper.ScalePx(88, Me)
    End Sub

    Private Sub BindCatalogGrid()
        dgvCatalog.Rows.Clear()
        For Each item As PosProductCatalogItem In _catalogItems
            Dim availText As String = If(item.AvailableStock > 0 AndAlso item.IsLowStock, $"Low ({item.AvailableStock})", item.AvailableStock.ToString(CultureInfo.InvariantCulture))
            Dim idx As Integer = dgvCatalog.Rows.Add(item.ProductName, item.RetailPrice, availText)
            dgvCatalog.Rows(idx).Tag = item
            If item.AvailableStock <= 0 Then
                dgvCatalog.Rows(idx).DefaultCellStyle.ForeColor = UiThemePalette.Muted
            ElseIf item.IsLowStock Then
                dgvCatalog.Rows(idx).Cells("colCatAvail").ApplyStatusCellStyle(VistaStatusTone.Warning)
            End If
        Next
    End Sub

    Private Sub AddItemToCart(item As PosProductCatalogItem)
        If item Is Nothing OrElse Not item.IsActive Then
            ShowNotice("Selected product is unavailable or inactive.", True)
            Return
        End If
        If item.AvailableStock <= 0 Then
            ShowNotice($"'{item.ProductName}' is out of stock (0 available).", True)
            Return
        End If

        Dim existing As CartLineState = _cartLines.FirstOrDefault(Function(l) l.ProductId = item.ProductId)
        If existing IsNot Nothing Then
            If existing.Quantity + 1 > item.AvailableStock Then
                ShowNotice($"Stock limit reached for '{item.ProductName}' ({item.AvailableStock} available).", True)
                Return
            End If
            existing.Quantity += 1
            existing.UnitPrice = item.RetailPrice
            existing.AvailableStock = item.AvailableStock
            existing.Treatment = item.DefaultVatTreatment
            existing.IsOverStock = False
        Else
            _cartLines.Add(New CartLineState() With {
                .ProductId = item.ProductId,
                .Sku = item.Sku,
                .ProductName = item.ProductName,
                .Quantity = 1,
                .UnitPrice = item.RetailPrice,
                .AvailableStock = item.AvailableStock,
                .Treatment = item.DefaultVatTreatment,
                .IsOverStock = False
            })
        End If

        ClearNotice()
        RecalculateAndBindCart()
    End Sub

    Private Sub RecalculateAndBindCart()
        Dim selectedMethod As PaymentMethod = GetSelectedPaymentMethod()

        If _cartLines.Count = 0 Then
            _lastCalc = Nothing
            _cartDiscountAmount = 0D
            _cartDiscountCategory = "Manual"
            _cartDiscountAuthorizedBy = Nothing
            nudTendered.Value = 0D
            dgvCart.Rows.Clear()
            lblSubtotalVal.Text = "₱0.00"
            lblDiscountVal.Text = "₱0.00"
            lblVatCap.Text = If(_vatConfig.IsVatRegistered, $"Output VAT ({FormatVatRatePct(_vatConfig.VatRate)}%):", "Non-VAT:")
            lblVatVal.Text = "₱0.00"
            lblGrandTotalVal.Text = "₱0.00"
            SyncTenderControls(0D, 0D, selectedMethod)
            Return
        End If

        Dim rawSubtotal As Decimal = _cartLines.Sum(Function(l) Math.Round(CDec(l.Quantity) * l.UnitPrice, 2, MidpointRounding.ToEven))
        If SessionContext.IsAuthenticated AndAlso SessionContext.CurrentRole = UserRole.Cashier AndAlso
           _cartDiscountAmount > Math.Round(rawSubtotal * 0.20D, 2, MidpointRounding.ToEven) AndAlso
           String.IsNullOrWhiteSpace(_cartDiscountAuthorizedBy) Then
            _cartDiscountAmount = 0D
            _cartDiscountCategory = "Manual"
        End If
        Dim discountExceedsSubtotal As Boolean = (_cartDiscountAmount > rawSubtotal)
        Dim calcInputs As List(Of CheckoutCalculationInput) = _cartLines.Select(
            Function(l) New CheckoutCalculationInput() With {
                .ProductId = l.ProductId,
                .Quantity = l.Quantity,
                .UnitPrice = l.UnitPrice,
                .Treatment = l.Treatment
            }).ToList()

        Dim calcResult As CheckoutCalculationResult = PosVatAndDiscountCalculator.ComputeCheckoutLines(
            calcInputs,
            If(discountExceedsSubtotal, 0D, _cartDiscountAmount),
            _vatConfig)
        _lastCalc = If(discountExceedsSubtotal, Nothing, calcResult)

        dgvCart.Rows.Clear()
        For i As Integer = 0 To _cartLines.Count - 1
            Dim cartLine As CartLineState = _cartLines(i)
            Dim vatLine As CheckoutVatLineResult = calcResult.Lines(i)
            cartLine.AllocatedDiscount = vatLine.AllocatedDiscount
            cartLine.LineTotal = vatLine.NetAmount
            cartLine.IsOverStock = (cartLine.Quantity > cartLine.AvailableStock)

            Dim itemLabel As String = If(cartLine.IsOverStock, $"[OVER {cartLine.AvailableStock}] {cartLine.ProductName}", cartLine.ProductName)
            Dim idx As Integer = dgvCart.Rows.Add(itemLabel, cartLine.Quantity, cartLine.UnitPrice, cartLine.LineTotal)
            dgvCart.Rows(idx).Tag = cartLine
            If cartLine.IsOverStock Then
                dgvCart.Rows(idx).DefaultCellStyle.ForeColor = UiThemePalette.DangerText
            End If
        Next

        lblSubtotalVal.Text = $"₱{calcResult.SubTotal:N2}"
        lblDiscountVal.Text = If(_cartDiscountAmount > 0D, $"-₱{_cartDiscountAmount:N2}", "₱0.00")
        lblVatCap.Text = If(_vatConfig.IsVatRegistered, $"Output VAT ({FormatVatRatePct(_vatConfig.VatRate)}%):", "Non-VAT:")
        If discountExceedsSubtotal Then
            lblVatVal.Text = "₱0.00"
            lblGrandTotalVal.Text = "₱0.00"
            ShowNotice($"Cart discount (₱{_cartDiscountAmount:N2}) exceeds live subtotal (₱{rawSubtotal:N2}). Adjust discount before paying.", True)
            SyncTenderControls(rawSubtotal, 0D, selectedMethod)
        Else
            lblVatVal.Text = $"₱{calcResult.VatAmount:N2}"
            lblGrandTotalVal.Text = $"₱{calcResult.GrandTotal:N2}"
            SyncTenderControls(calcResult.SubTotal, calcResult.GrandTotal, selectedMethod)
        End If
    End Sub

    Private Sub SyncTenderControls(subTotal As Decimal, grandTotal As Decimal, method As PaymentMethod)
        Dim hasOverStock As Boolean = _cartLines.Any(Function(l) l.IsOverStock OrElse l.Quantity > l.AvailableStock)

        If _selectedCustomer IsNot Nothing Then
            lblCustomerName.Text = _selectedCustomer.CustomerName
            If _selectedCustomer.IsBlocked OrElse _selectedCustomer.CurrentBalance > 0D Then
                lblBlockedAlert.Text = $"Utang blocked: balance ₱{_selectedCustomer.CurrentBalance:N2}"
                lblBlockedAlert.Visible = True
            Else
                lblBlockedAlert.Visible = False
            End If
        Else
            lblCustomerName.Text = "Walk-in Customer"
            lblBlockedAlert.Visible = False
        End If

        Select Case method
            Case PaymentMethod.Cash
                nudTendered.Enabled = (_cartLines.Count > 0)
                Dim change As Decimal = Math.Max(0D, nudTendered.Value - grandTotal)
                lblChangeVal.Text = $"₱{change:N2}"
                btnPay.Enabled = (Not _checkoutBusy) AndAlso _cartLines.Count > 0 AndAlso (Not hasOverStock) AndAlso (_cartDiscountAmount <= subTotal) AndAlso (nudTendered.Value >= grandTotal)
            Case PaymentMethod.GCash, PaymentMethod.BankTransfer
                nudTendered.Enabled = False
                nudTendered.Value = Math.Min(nudTendered.Maximum, Math.Max(0D, grandTotal))
                lblChangeVal.Text = "₱0.00"
                btnPay.Enabled = (Not _checkoutBusy) AndAlso _cartLines.Count > 0 AndAlso (Not hasOverStock) AndAlso (_cartDiscountAmount <= subTotal)
            Case PaymentMethod.Credit
                nudTendered.Enabled = False
                nudTendered.Value = 0D
                lblChangeVal.Text = "₱0.00"
                Dim customerEligible As Boolean = _selectedCustomer IsNot Nothing AndAlso Not _selectedCustomer.IsBlocked AndAlso _selectedCustomer.CurrentBalance = 0.0000D
                btnPay.Enabled = (Not _checkoutBusy) AndAlso _cartLines.Count > 0 AndAlso (Not hasOverStock) AndAlso (_cartDiscountAmount <= subTotal) AndAlso (grandTotal > 0D) AndAlso customerEligible
        End Select
    End Sub

    Private Function GetSelectedPaymentMethod() As PaymentMethod
        Select Case cboPaymentMethod.SelectedIndex
            Case 1
                Return PaymentMethod.GCash
            Case 2
                Return PaymentMethod.BankTransfer
            Case 3
                Return PaymentMethod.Credit
            Case Else
                Return PaymentMethod.Cash
        End Select
    End Function

    Private Shared Function FormatVatRatePct(rate As Decimal) As String
        Return Math.Round(rate * 100D, 2, MidpointRounding.ToEven).ToString("0.##", CultureInfo.InvariantCulture)
    End Function

    Private Sub ShowNotice(msg As String, isError As Boolean)
        lblNoticeBanner.Text = msg
        lblNoticeBanner.ForeColor = If(isError, UiThemePalette.DangerText, UiThemePalette.Primary)
        lblNoticeBanner.Visible = True
    End Sub

    Private Sub ClearNotice()
        lblNoticeBanner.Visible = False
    End Sub

    Private Async Sub btnSearch_Click(sender As Object, e As EventArgs) Handles btnSearch.Click
        Await RefreshDataAsync()
    End Sub

    Private Sub txtSearch_TextChanged(sender As Object, e As EventArgs) Handles txtSearch.TextChanged
        If _suppressSearchTextChanged OrElse _checkoutService Is Nothing OrElse IsDisposed Then Return
        If _searchDebounceTimer Is Nothing Then
            _searchDebounceTimer = New System.Windows.Forms.Timer() With {.Interval = 150}
            AddHandler _searchDebounceTimer.Tick, AddressOf OnSearchDebounceTick
        End If
        _searchDebounceTimer.Stop()
        _searchDebounceTimer.Start()
    End Sub

    Private Async Sub OnSearchDebounceTick(sender As Object, e As EventArgs)
        If _searchDebounceTimer IsNot Nothing Then _searchDebounceTimer.Stop()
        If _checkoutService Is Nothing OrElse IsDisposed OrElse Disposing Then Return

        If _searchCts IsNot Nothing Then
            Try
                _searchCts.Cancel()
            Catch
            End Try
            _searchCts.Dispose()
            _searchCts = Nothing
        End If
        _searchCts = New CancellationTokenSource()
        Dim searchCt As CancellationToken = _searchCts.Token

        Try
            Dim items = Await _checkoutService.SearchCatalogAsync(txtSearch.Text, 100, searchCt)
            If searchCt.IsCancellationRequested OrElse IsDisposed OrElse Disposing OrElse Not IsHandleCreated Then Return
            _catalogItems = items
            BindCatalogGrid()
        Catch ex As OperationCanceledException
        Catch ex As Exception
            If Not IsDisposed AndAlso IsHandleCreated Then ShowNotice(ex.Message, True)
        End Try
    End Sub

    Protected Overrides Sub OnHandleDestroyed(e As EventArgs)
        CancelPendingRefresh()
        If _searchDebounceTimer IsNot Nothing Then
            RemoveHandler _searchDebounceTimer.Tick, AddressOf OnSearchDebounceTick
            _searchDebounceTimer.Dispose()
            _searchDebounceTimer = Nothing
        End If
        MyBase.OnHandleDestroyed(e)
    End Sub

    Private Async Sub txtSearch_KeyDown(sender As Object, e As KeyEventArgs) Handles txtSearch.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            If _searchDebounceTimer IsNot Nothing Then _searchDebounceTimer.Stop()
            If _searchCts IsNot Nothing Then
                Try
                    _searchCts.Cancel()
                Catch
                End Try
            End If
            Await RefreshDataAsync()
            RaiseEvent DataMutated(Me, EventArgs.Empty)
            Dim q As String = txtSearch.Text.Trim()
            Dim exactMatch As PosProductCatalogItem = _catalogItems.FirstOrDefault(Function(i) String.Equals(i.Sku, q, StringComparison.OrdinalIgnoreCase))
            If exactMatch IsNot Nothing Then
                AddItemToCart(exactMatch)
                _suppressSearchTextChanged = True
                txtSearch.Clear()
                _suppressSearchTextChanged = False
            ElseIf _catalogItems.Count = 1 Then
                AddItemToCart(_catalogItems(0))
                _suppressSearchTextChanged = True
                txtSearch.Clear()
                _suppressSearchTextChanged = False
            End If
        End If
    End Sub

    Private Sub dgvCatalog_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvCatalog.CellDoubleClick
        If e.RowIndex < 0 Then Return
        Dim item As PosProductCatalogItem = TryCast(dgvCatalog.Rows(e.RowIndex).Tag, PosProductCatalogItem)
        AddItemToCart(item)
    End Sub

    Private Sub dgvCart_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvCart.CellDoubleClick
        If e.RowIndex < 0 Then Return
        Dim line As CartLineState = TryCast(dgvCart.Rows(e.RowIndex).Tag, CartLineState)
        If line Is Nothing Then Return
        If line.AvailableStock <= 0 Then
            ShowNotice($"'{line.ProductName}' has 0 available stock. Remove the line to proceed.", True)
            Return
        End If
        Using dlg As New CartQuantityPromptDialog(line.ProductName, line.Quantity, line.AvailableStock)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                line.Quantity = dlg.SelectedQuantity
                line.IsOverStock = (line.Quantity > line.AvailableStock)
                ClearNotice()
                RecalculateAndBindCart()
            End If
        End Using
    End Sub

    Private Sub btnPlusQty_Click(sender As Object, e As EventArgs) Handles btnPlusQty.Click
        If dgvCart.SelectedRows.Count = 0 Then Return
        Dim line As CartLineState = TryCast(dgvCart.SelectedRows(0).Tag, CartLineState)
        If line Is Nothing Then Return
        If line.Quantity + 1 > line.AvailableStock Then
            ShowNotice($"Stock limit reached for '{line.ProductName}' ({line.AvailableStock} available).", True)
            Return
        End If
        line.Quantity += 1
        line.IsOverStock = False
        ClearNotice()
        RecalculateAndBindCart()
    End Sub

    Private Sub btnMinusQty_Click(sender As Object, e As EventArgs) Handles btnMinusQty.Click
        If dgvCart.SelectedRows.Count = 0 Then Return
        Dim line As CartLineState = TryCast(dgvCart.SelectedRows(0).Tag, CartLineState)
        If line Is Nothing Then Return
        If line.Quantity <= 1 Then
            _cartLines.Remove(line)
        Else
            line.Quantity -= 1
            line.IsOverStock = (line.Quantity > line.AvailableStock)
        End If
        ClearNotice()
        RecalculateAndBindCart()
    End Sub

    Private Sub btnRemove_Click(sender As Object, e As EventArgs) Handles btnRemove.Click
        If dgvCart.SelectedRows.Count = 0 Then Return
        Dim line As CartLineState = TryCast(dgvCart.SelectedRows(0).Tag, CartLineState)
        If line Is Nothing Then Return
        _cartLines.Remove(line)
        ClearNotice()
        RecalculateAndBindCart()
    End Sub

    Private Sub OpenDiscountDialog()
        If _cartLines.Count = 0 Then Return
        Dim subTotal As Decimal = _cartLines.Sum(Function(l) Math.Round(CDec(l.Quantity) * l.UnitPrice, 2, MidpointRounding.ToEven))
        Using dlg As New CartDiscountDialog(subTotal, _cartDiscountAmount, _cartDiscountCategory, _authService)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                _cartDiscountAmount = dlg.DiscountAmount
                _cartDiscountCategory = dlg.DiscountCategory
                _cartDiscountAuthorizedBy = dlg.DiscountAuthorizedBy
                RecalculateAndBindCart()
            End If
        End Using
    End Sub

    Private Sub HoldCurrentCart()
        If _cartLines.Count = 0 Then Return
        If _heldCart IsNot Nothing Then
            Dim confirm As DialogResult = MessageBox.Show("Replace the currently held cart?", "Hold Cart", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
            If confirm <> DialogResult.Yes Then Return
        End If

        _heldCart = New HeldCartSnapshot() With {
            .CartDiscountAmount = _cartDiscountAmount,
            .CartDiscountCategory = _cartDiscountCategory,
            .DiscountAuthorizedBy = _cartDiscountAuthorizedBy,
            .SelectedCustomerId = If(_selectedCustomer IsNot Nothing, CType(_selectedCustomer.Id, Integer?), Nothing),
            .SelectedCustomerName = If(_selectedCustomer IsNot Nothing, _selectedCustomer.CustomerName, Nothing),
            .Lines = _cartLines.Select(Function(l) New CartLineState() With {
                .ProductId = l.ProductId,
                .Sku = l.Sku,
                .ProductName = l.ProductName,
                .Quantity = l.Quantity,
                .UnitPrice = l.UnitPrice,
                .AvailableStock = l.AvailableStock,
                .Treatment = l.Treatment
            }).ToList()
        }
        ResetActiveCart()
        ShowNotice("Cart placed on hold (1-slot memory).", False)
    End Sub

    Private Async Function RecallHeldCartAsync() As Task
        If _heldCart Is Nothing Then Return
        If _cartLines.Count > 0 Then
            Dim confirm As DialogResult = MessageBox.Show("Discard current active cart and recall the held cart?", "Recall Cart", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
            If confirm <> DialogResult.Yes Then Return
        End If

        Dim snapshot As HeldCartSnapshot = _heldCart
        _heldCart = Nothing
        _cartLines.Clear()
        _cartDiscountAmount = snapshot.CartDiscountAmount
        _cartDiscountCategory = If(String.IsNullOrWhiteSpace(snapshot.CartDiscountCategory), "Manual", snapshot.CartDiscountCategory)
        _cartDiscountAuthorizedBy = snapshot.DiscountAuthorizedBy

        CancelPendingRefresh()
        _refreshCts = New CancellationTokenSource()
        Dim ct As CancellationToken = _refreshCts.Token

        Dim removedNames As New List(Of String)()
        Dim priceChanged As Boolean = False
        Dim vatChanged As Boolean = False
        Dim hasOverStock As Boolean = False

        Try
            If snapshot.SelectedCustomerId.HasValue AndAlso _creditService IsNot Nothing Then
                _selectedCustomer = Await _creditService.GetAccountByIdAsync(snapshot.SelectedCustomerId.Value, ct)
            Else
                _selectedCustomer = Nothing
            End If

            If _checkoutService IsNot Nothing AndAlso _vatService IsNot Nothing AndAlso snapshot.Lines.Count > 0 Then
                Dim prevVatRegistered As Boolean = _vatConfig.IsVatRegistered
                Dim prevVatRate As Decimal = _vatConfig.VatRate

                Dim ids As List(Of Integer) = snapshot.Lines.Select(Function(l) l.ProductId).Distinct().ToList()
                Dim liveItems = Await _checkoutService.GetCatalogItemsByIdsAsync(ids, ct)
                _vatConfig = Await _vatService.GetCurrentAsync(ct)

                If _vatConfig.IsVatRegistered <> prevVatRegistered OrElse _vatConfig.VatRate <> prevVatRate Then
                    vatChanged = True
                End If

                For Each heldLine As CartLineState In snapshot.Lines
                    Dim liveItem As PosProductCatalogItem = Nothing
                    If Not liveItems.TryGetValue(heldLine.ProductId, liveItem) OrElse Not liveItem.IsActive OrElse liveItem.AvailableStock <= 0 Then
                        removedNames.Add(heldLine.ProductName)
                        Continue For
                    End If
                    If liveItem.RetailPrice <> heldLine.UnitPrice Then
                        priceChanged = True
                    End If
                    If liveItem.DefaultVatTreatment <> heldLine.Treatment Then
                        vatChanged = True
                    End If
                    Dim lineOverStock As Boolean = (heldLine.Quantity > liveItem.AvailableStock)
                    If lineOverStock Then
                        hasOverStock = True
                    End If
                    _cartLines.Add(New CartLineState() With {
                        .ProductId = liveItem.ProductId,
                        .Sku = liveItem.Sku,
                        .ProductName = liveItem.ProductName,
                        .Quantity = heldLine.Quantity,
                        .UnitPrice = liveItem.RetailPrice,
                        .AvailableStock = liveItem.AvailableStock,
                        .Treatment = liveItem.DefaultVatTreatment,
                        .IsOverStock = lineOverStock
                    })
                Next
            Else
                _cartLines.AddRange(snapshot.Lines)
            End If

            RecalculateAndBindCart()

            Dim liveSubtotal As Decimal = _cartLines.Sum(Function(l) Math.Round(CDec(l.Quantity) * l.UnitPrice, 2, MidpointRounding.ToEven))
            Dim discountExceeded As Boolean = (_cartLines.Count > 0 AndAlso _cartDiscountAmount > liveSubtotal)
            If removedNames.Count > 0 OrElse priceChanged OrElse vatChanged OrElse hasOverStock OrElse discountExceeded Then
                Dim parts As New List(Of String)()
                If removedNames.Count > 0 Then parts.Add($"Removed unavailable/0-stock: {String.Join(", ", removedNames)}")
                If priceChanged Then parts.Add("Live prices updated")
                If vatChanged Then parts.Add("VAT treatment/rate refreshed")
                If hasOverStock Then parts.Add("Over-stock lines flagged (adjust qty)")
                If discountExceeded Then parts.Add("Cart discount exceeds live subtotal")
                ShowNotice(String.Join(" | ", parts), removedNames.Count > 0 OrElse hasOverStock OrElse discountExceeded)
            Else
                ShowNotice("Held cart recalled with live stock and VAT state.", False)
            End If
        Catch ex As OperationCanceledException
        Catch ex As Exception
            ShowNotice($"Unable to recall held cart: {ex.Message}", True)
        End Try
    End Function

    Private Sub btnCartTools_Click(sender As Object, e As EventArgs) Handles btnCartTools.Click
        Dim recallLabel As String = If(_heldCart Is Nothing, "Recall Cart", "Recall Held Cart (1)")
        PosShellHelper.ShowToolsMenu(btnCartTools, {
            ("Discount (F4)...", _cartLines.Count > 0, Sub() OpenDiscountDialog()),
            ("Hold Cart (F8)", _cartLines.Count > 0, Sub() HoldCurrentCart()),
            (recallLabel, _heldCart IsNot Nothing, Sub() RecallHeldCartFireAndForget()),
            ("Clear Cart", _cartLines.Count > 0, Sub()
                                                    ResetActiveCart()
                                                    ClearNotice()
                                                End Sub)
        })
    End Sub

    Private Async Sub RecallHeldCartFireAndForget()
        Await RecallHeldCartAsync()
    End Sub

    Private Sub btnPickCustomer_Click(sender As Object, e As EventArgs) Handles btnPickCustomer.Click
        If _creditService Is Nothing Then Return
        Using dlg As New CreditCustomerPickerDialog(_creditService)
            If dlg.ShowDialog(Me) = DialogResult.OK AndAlso dlg.SelectedAccount IsNot Nothing Then
                _selectedCustomer = dlg.SelectedAccount
                RecalculateAndBindCart()
            End If
        End Using
    End Sub

    Private Sub cboPaymentMethod_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboPaymentMethod.SelectedIndexChanged
        Dim grandTotal As Decimal = If(_lastCalc IsNot Nothing, _lastCalc.GrandTotal, 0D)
        Dim subTotal As Decimal = If(_lastCalc IsNot Nothing, _lastCalc.SubTotal, 0D)
        SyncTenderControls(subTotal, grandTotal, GetSelectedPaymentMethod())
    End Sub

    Private Sub nudTendered_ValueChanged(sender As Object, e As EventArgs) Handles nudTendered.ValueChanged
        Dim grandTotal As Decimal = If(_lastCalc IsNot Nothing, _lastCalc.GrandTotal, 0D)
        Dim subTotal As Decimal = If(_lastCalc IsNot Nothing, _lastCalc.SubTotal, 0D)
        SyncTenderControls(subTotal, grandTotal, GetSelectedPaymentMethod())
    End Sub

    Private Async Sub btnPay_Click(sender As Object, e As EventArgs) Handles btnPay.Click
        Await ExecuteCheckoutAsync()
    End Sub

    Private Async Function ExecuteCheckoutAsync() As Task
        If _checkoutBusy OrElse _checkoutService Is Nothing OrElse _lastCalc Is Nothing OrElse _cartLines.Count = 0 Then Return

        _checkoutBusy = True
        btnPay.Enabled = False
        Dim conflictMessage As String = Nothing
        Try
            If _shiftService IsNot Nothing AndAlso Not _activeShiftId.HasValue Then
                Dim openShift = Await _shiftService.GetOpenShiftAsync(_terminalId)
                If openShift Is Nothing Then
                    ShowNotice("Open a cashier shift in Shifts (X/Z) before processing checkouts.", True)
                    UiPreviewContext.ShowWarning(Me, "No open cashier shift found on this terminal. Open a shift in Shifts (X/Z) first.", "Shift Required")
                    Return
                End If
                _activeShiftId = openShift.Id
            End If

            Dim method As PaymentMethod = GetSelectedPaymentMethod()
            Dim req As New CheckoutRequest() With {
                .TerminalId = _terminalId,
                .ShiftId = _activeShiftId,
                .CustomerName = If(_selectedCustomer IsNot Nothing, _selectedCustomer.CustomerName, Nothing),
                .Items = _cartLines.Select(Function(l) New CheckoutItemRequest() With {
                    .ProductId = l.ProductId,
                    .Quantity = l.Quantity,
                    .ExpectedUnitPrice = l.UnitPrice
                }).ToList(),
                .CartDiscountAmount = _cartDiscountAmount,
                .DiscountCategory = _cartDiscountCategory,
                .DiscountAuthorizedBy = _cartDiscountAuthorizedBy,
                .ExpectedIsVatRegistered = _vatConfig.IsVatRegistered,
                .ExpectedVatAmount = _lastCalc.VatAmount,
                .ExpectedGrandTotal = _lastCalc.GrandTotal,
                .PaymentMethod = method,
                .AmountTendered = nudTendered.Value,
                .CreditAccountId = If(method = PaymentMethod.Credit AndAlso _selectedCustomer IsNot Nothing, CType(_selectedCustomer.Id, Integer?), Nothing)
            }

            Dim result As CheckoutResult = Nothing
            If (method = PaymentMethod.GCash OrElse method = PaymentMethod.BankTransfer) AndAlso _paymentIntentService IsNot Nothing Then
                Dim intent As PaymentIntent = Await _paymentIntentService.CreatePaymentIntentAsync(New CreatePaymentIntentRequest() With {.CheckoutRequest = req})
                Using gwDlg As New EWalletPaymentDialog(_paymentIntentService, intent)
                    Dim dr As DialogResult = gwDlg.ShowDialog(Me)
                    If dr = DialogResult.OK AndAlso gwDlg.CompletedCheckoutResult IsNot Nothing Then
                        result = gwDlg.CompletedCheckoutResult
                    Else
                        Await RefreshDataAsync()
            RaiseEvent DataMutated(Me, EventArgs.Empty)
                        Return
                    End If
                End Using
            Else
                result = Await _checkoutService.CompleteCheckoutAsync(req)
            End If

            ResetActiveCart()
            ShowNotice($"Committed {result.Transaction.TransactionNumber} / {result.Receipt.ReceiptNumber}.", False)

            Try
                If _printer IsNot Nothing Then
                    Dim model As ReceiptPrintModel = BirCompliantReceiptBodyComposer.Compose(result.Receipt, result.Transaction)
                    _printer.Print(model)
                End If
            Catch printEx As Exception
                Dim retryPreview As DialogResult = MessageBox.Show(
                    $"Sale committed ({result.Transaction.TransactionNumber} / {result.Receipt.ReceiptNumber}), but printing failed: {printEx.Message}{Environment.NewLine}{Environment.NewLine}Open Receipt Preview to reprint?",
                    "Printer Warning",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning)
                If retryPreview = DialogResult.Yes AndAlso _integrityService IsNot Nothing Then
                    Using previewDlg As New ReceiptPreviewDialog(_integrityService, _printer, result.Receipt.Id)
                        previewDlg.ShowDialog(Me)
                    End Using
                End If
            End Try

            Await RefreshDataAsync()
            RaiseEvent DataMutated(Me, EventArgs.Empty)
        Catch ex As ConcurrencyConflictException
            conflictMessage = ex.Message
        Catch ex As CreditBlockedException
            ShowNotice(ex.Message, True)
            UiPreviewContext.ShowWarning(Me, ex.Message, "Credit Blocked")
        Catch ex As Exception
            ShowNotice(ex.Message, True)
            UiPreviewContext.ShowWarning(Me, ex.Message, "Checkout Error")
        Finally
            _checkoutBusy = False
            RecalculateAndBindCart()
        End Try

        If conflictMessage IsNot Nothing Then
            Await RefreshCartQuotesAfterConflictAsync(conflictMessage)
        End If
    End Function

    Private Async Function RefreshCartQuotesAfterConflictAsync(conflictMsg As String) As Task
        If _checkoutService Is Nothing OrElse _vatService Is Nothing Then Return
        CancelPendingRefresh()
        _refreshCts = New CancellationTokenSource()
        Dim ct As CancellationToken = _refreshCts.Token
        Try
            Dim ids As List(Of Integer) = _cartLines.Select(Function(l) l.ProductId).Distinct().ToList()
            Dim liveItems = Await _checkoutService.GetCatalogItemsByIdsAsync(ids, ct)
            _vatConfig = Await _vatService.GetCurrentAsync(ct)
            For i As Integer = _cartLines.Count - 1 To 0 Step -1
                Dim line As CartLineState = _cartLines(i)
                Dim liveItem As PosProductCatalogItem = Nothing
                If Not liveItems.TryGetValue(line.ProductId, liveItem) OrElse Not liveItem.IsActive OrElse liveItem.AvailableStock <= 0 Then
                    _cartLines.RemoveAt(i)
                Else
                    line.UnitPrice = liveItem.RetailPrice
                    line.AvailableStock = liveItem.AvailableStock
                    line.Treatment = liveItem.DefaultVatTreatment
                End If
            Next
            RecalculateAndBindCart()
            ShowNotice($"Price/VAT updated: {conflictMsg} Confirm totals and click Pay again.", True)
        Catch ex As OperationCanceledException
        Catch ex As Exception
            ShowNotice($"Unable to refresh cart quotes: {ex.Message}", True)
        End Try
    End Function

    Private Sub ResetActiveCart()
        _cartLines.Clear()
        _cartDiscountAmount = 0D
        _cartDiscountCategory = "Manual"
        _cartDiscountAuthorizedBy = Nothing
        _selectedCustomer = Nothing
        nudTendered.Value = 0D
        cboPaymentMethod.SelectedIndex = 0
        RecalculateAndBindCart()
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = Keys.F2 Then
            txtSearch.Focus()
            txtSearch.SelectAll()
            Return True
        End If
        If keyData = Keys.F4 Then
            If _cartLines.Count > 0 Then
                OpenDiscountDialog()
                Return True
            End If
        End If
        If keyData = Keys.F8 Then
            If _cartLines.Count > 0 Then
                HoldCurrentCart()
                Return True
            ElseIf _heldCart IsNot Nothing Then
                RecallHeldCartFireAndForget()
                Return True
            End If
        End If
        If keyData = Keys.F12 AndAlso btnPay.Enabled Then
            btnPay.PerformClick()
            Return True
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function
End Class
