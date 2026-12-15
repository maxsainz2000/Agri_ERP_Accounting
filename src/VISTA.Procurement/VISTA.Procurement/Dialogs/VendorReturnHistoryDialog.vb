Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Windows.Forms
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Exporting
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Exporting
Imports VISTA.Shared.UI

Public Class VendorReturnHistoryDialog
    Private ReadOnly _returnService As VendorReturnService
    Private ReadOnly _vendorService As VendorService
    Private ReadOnly _receivingService As GoodsReceivingService
    Private ReadOnly _role As UserRole

    Public Sub New(
        returnService As VendorReturnService,
        vendorService As VendorService,
        receivingService As GoodsReceivingService,
        Optional role As UserRole = UserRole.Manager)

        InitializeComponent()
        _returnService = returnService
        _vendorService = vendorService
        _receivingService = receivingService
        _role = role

        ApplyTheme()
        ConfigureGrid()

        AddHandler dgvReturns.SelectionChanged, Sub(s, e) UpdateButtonState()
        AddHandler Shown, Async Sub(s, e)
                                If _returnService IsNot Nothing Then
                                    Await LoadReturnsAsync()
                                Else
                                    LoadPreviewSampleData()
                                End If
                            End Sub
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        ForeColor = UiThemePalette.Text
        Font = UiThemePalette.BodyFont
        tlpRoot.BackColor = UiThemePalette.Bg
        flpButtons.BackColor = UiThemePalette.Bg
        lblHeading.Font = UiThemePalette.SectionHeaderFont

        dgvReturns.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnUpdateRef, UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnPrintPdf, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnClose, UiDensityProfile.ErpOperational)

        Dim canWrite As Boolean = (_role = UserRole.Manager OrElse _role = UserRole.SuperAdmin)
        btnUpdateRef.Visible = canWrite
    End Sub

    Private Sub ConfigureGrid()
        dgvReturns.Columns.Clear()
        dgvReturns.AddNotSortableColumn("colReturnNo", "RTV #", VistaDpiHelper.ScalePx(116, Me), VistaColumnKind.CriticalData)
        dgvReturns.AddNotSortableColumn("colPoNo", "PO #", VistaDpiHelper.ScalePx(116, Me), VistaColumnKind.CriticalData)
        Dim colSup = dgvReturns.AddNotSortableColumn("colSupplier", "Supplier", 160, VistaColumnKind.EllipsizableText)
        colSup.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colSup.MinimumWidth = VistaDpiHelper.ScalePx(150, Me)
        dgvReturns.AddNotSortableColumn("colDate", "Return Date", VistaDpiHelper.ScalePx(104, Me), VistaColumnKind.CriticalData)
        dgvReturns.AddNotSortableColumn("colMode", "Settlement", VistaDpiHelper.ScalePx(94, Me), VistaColumnKind.CriticalData)
        dgvReturns.AddNotSortableColumn("colMemoRef", "Supplier Ref", VistaDpiHelper.ScalePx(110, Me), VistaColumnKind.EllipsizableText)
        Dim colAmt = dgvReturns.AddNotSortableColumn("colAmount", "Gross Credit", VistaDpiHelper.ScalePx(106, Me), VistaColumnKind.CriticalData)
        colAmt.ApplyCurrencyColumn()
    End Sub

    Private Async Function LoadReturnsAsync() As Task
        Try
            Dim list = Await _returnService.GetVendorReturnsAsync()
            BindGrid(list)
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(Me, ex.Message)
        End Try
    End Function

    Private Sub BindGrid(items As IReadOnlyList(Of VendorReturn))
        dgvReturns.Rows.Clear()
        For Each r As VendorReturn In items
            Dim idx As Integer = dgvReturns.Rows.Add(
                r.ReturnNumber,
                r.OrderNumber,
                r.VendorName,
                ManilaBusinessClock.ToManila(r.ReturnDate).ToString("yyyy-MM-dd"),
                If(String.Equals(r.SettlementMode, "ApCredit", StringComparison.Ordinal), "AP Credit",
                   If(String.Equals(r.SettlementMode, "CashRefund", StringComparison.Ordinal), "Cash Refund",
                      If(String.Equals(r.SettlementMode, "BankRefund", StringComparison.Ordinal), "Bank Refund", r.SettlementMode))),
                If(r.SupplierCreditMemoRef, "-"),
                r.TotalGrossAmount.ToString("N2"))
            dgvReturns.Rows(idx).Tag = r
        Next
        UpdateButtonState()
    End Sub

    Private Function SelectedReturn() As VendorReturn
        If dgvReturns.SelectedRows.Count = 0 Then Return Nothing
        Return TryCast(dgvReturns.SelectedRows(0).Tag, VendorReturn)
    End Function

    Private Sub UpdateButtonState()
        Dim hasSel As Boolean = SelectedReturn() IsNot Nothing
        btnPrintPdf.Enabled = hasSel
        btnUpdateRef.Enabled = hasSel AndAlso (_role = UserRole.Manager OrElse _role = UserRole.SuperAdmin)
    End Sub

    Private Async Sub btnUpdateRef_Click(sender As Object, e As EventArgs) Handles btnUpdateRef.Click
        Dim sel As VendorReturn = SelectedReturn()
        If sel Is Nothing OrElse _returnService Is Nothing Then Return
        Dim newRef As String = Microsoft.VisualBasic.Interaction.InputBox(
            $"Enter Supplier Credit Memo reference for {sel.ReturnNumber}:",
            "Supplier Credit Memo Reference",
            If(sel.SupplierCreditMemoRef, String.Empty))
        If String.IsNullOrWhiteSpace(newRef) Then Return
        Try
            Await _returnService.UpdateSupplierCreditMemoRefAsync(sel.Id, sel.RowVersion, newRef, sel.Notes)
            Await LoadReturnsAsync()
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(Me, ex.Message)
        End Try
    End Sub

    Private Async Sub btnPrintPdf_Click(sender As Object, e As EventArgs) Handles btnPrintPdf.Click
        Dim sel As VendorReturn = SelectedReturn()
        If sel Is Nothing OrElse _returnService Is Nothing Then Return
        Try
            Dim fullRtv As VendorReturn = Await _returnService.GetVendorReturnByIdAsync(sel.Id)
            If fullRtv Is Nothing Then Return
            Dim vendor As Vendor = If(_vendorService IsNot Nothing, Await _vendorService.GetByIdAsync(fullRtv.VendorId), Nothing)
            Dim vatCfg As VatConfigSnapshot = If(_receivingService IsNot Nothing, Await _receivingService.GetVatConfigurationAsync(), Nothing)
            Dim pdf As ReportPdfResult = ProcurementPdfReportExporter.GenerateVendorReturnDebitMemoPdf(fullRtv, vendor, vatCfg)
            Using dlg As New ReportPreviewDialog(pdf)
                dlg.ShowDialog(Me)
            End Using
        Catch ex As Exception
            ProcurementShellHelper.ShowWarning(Me, ex.Message)
        End Try
    End Sub

    Public Sub LoadPreviewSampleData()
        BindGrid({
            New VendorReturn() With {
                .Id = 1, .ReturnNumber = "RTV-2026-0001", .OrderNumber = "PO-2026-0001",
                .VendorName = "AgriChem Supplies", .ReturnDate = ManilaBusinessClock.UtcNow(),
                .SettlementMode = VendorReturnSettlementModes.ApCredit,
                .SupplierCreditMemoRef = "CM-8842", .TotalGrossAmount = 2100.00D, .RowVersion = 1UL
            }
        })
    End Sub
End Class
