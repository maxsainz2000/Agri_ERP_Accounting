Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.IO
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Exporting
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.UI

Public Class VatReliefControl
    Implements IAccountingModuleControl

    Private ReadOnly _vatService As VatReportingService
    Private _loadCts As CancellationTokenSource
    Private _currentSummary As VatReliefSummaryDto
    Private _isBindingYears As Boolean

    Public Sub New(vatService As VatReportingService)
        InitializeComponent()
        _vatService = vatService
        Dim todayManila As Date = ManilaBusinessClock.TodayManila()
        BindYearOptions(New Integer() {todayManila.Year}, todayManila.Year)
        cmbType.Items.AddRange(New Object() {"SLS (Summary List of Sales)", "SLP (Summary List of Purchases)"})
        cmbType.SelectedIndex = 0
        For m As Integer = 1 To 12
            cmbMonth.Items.Add(New Date(2026, m, 1).ToString("MMMM", CultureInfo.InvariantCulture))
        Next
        cmbMonth.SelectedIndex = todayManila.Month - 1
        ApplyTheme()
        ConfigureGrids()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        lblTitle.Font = UiThemePalette.TitleFont
        lblTitle.ForeColor = UiThemePalette.Text
        pnlFilters.CardPaddingLogical = 8
        pnlFilters.BackColor = UiThemePalette.Surface
        tlpFilters.BackColor = UiThemePalette.Surface
        flpFilterLeft.BackColor = UiThemePalette.Surface
        flpFilterRight.BackColor = UiThemePalette.Surface
        tabTransactions.BackColor = UiThemePalette.Surface
        tabTrend.BackColor = UiThemePalette.Surface

        For Each lbl As Label In {lblType, lblYear, lblMonth}
            lbl.Font = UiThemePalette.BodyFont
            lbl.ForeColor = UiThemePalette.Muted
        Next

        VistaControlStyling.StylePrimaryButton(btnRefresh, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnExportCsv, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnExportPdf, UiDensityProfile.ErpOperational)

        For Each card As VistaCardPanel In {pnlKpi1, pnlKpi2, pnlKpi3, pnlKpi4}
            card.CardPaddingLogical = 10
        Next
        pnlKpi1.AccentColor = UiThemePalette.Primary
        pnlKpi2.AccentColor = UiThemePalette.Success
        pnlKpi3.AccentColor = UiThemePalette.PrimaryHover
        pnlKpi4.AccentColor = UiThemePalette.Warning

        For Each hdr As Label In {lblKpi1Title, lblKpi2Title, lblKpi3Title, lblKpi4Title}
            hdr.Font = UiThemePalette.CaptionFont
            hdr.ForeColor = UiThemePalette.Muted
        Next
        For Each valLbl As Label In {lblKpi1Val, lblKpi2Val, lblKpi3Val, lblKpi4Val}
            valLbl.Font = UiThemePalette.TitleFont
            valLbl.ForeColor = UiThemePalette.Text
        Next
    End Sub

    Private Sub ConfigureGrids()
        dgvRelief.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvRelief.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvRelief.Columns.Clear()

        Dim colDate = dgvRelief.AddNotSortableColumn("colDate", "Date (PHT)", 118, VistaColumnKind.CriticalData)
        colDate.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colDate.Width = VistaDpiHelper.ScalePx(118, Me)

        Dim colRef = dgvRelief.AddNotSortableColumn("colRef", "Ref #", 122, VistaColumnKind.CriticalData)
        colRef.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colRef.Width = VistaDpiHelper.ScalePx(122, Me)

        Dim colParty = dgvRelief.AddNotSortableColumn("colParty", "Customer / Vendor", 100, VistaColumnKind.EllipsizableText)
        colParty.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colParty.MinimumWidth = VistaDpiHelper.ScalePx(160, Me)

        Dim colVatable = dgvRelief.AddNotSortableColumn("colVatable", "Vatable", 122, VistaColumnKind.CriticalData)
        colVatable.ApplyCurrencyColumn()
        colVatable.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colVatable.Width = VistaDpiHelper.ScalePx(122, Me)

        Dim colExZero = dgvRelief.AddNotSortableColumn("colExZero", "Exempt / Zero", 136, VistaColumnKind.CriticalData)
        colExZero.ApplyCurrencyColumn()
        colExZero.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colExZero.Width = VistaDpiHelper.ScalePx(136, Me)

        Dim colTreat = dgvRelief.AddNotSortableColumn("colTreat", "Treatment", 104, VistaColumnKind.CriticalData)
        colTreat.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colTreat.Width = VistaDpiHelper.ScalePx(104, Me)

        Dim colVat = dgvRelief.AddNotSortableColumn("colVat", "VAT", 112, VistaColumnKind.CriticalData)
        colVat.ApplyCurrencyColumn()
        colVat.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colVat.Width = VistaDpiHelper.ScalePx(112, Me)

        dgvTrend.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvTrend.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvTrend.Columns.Clear()

        Dim colMonth = dgvTrend.AddNotSortableColumn("colMonth", "Month", 160, VistaColumnKind.CriticalData)
        colMonth.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colMonth.MinimumWidth = VistaDpiHelper.ScalePx(140, Me)

        Dim colRecs = dgvTrend.AddNotSortableColumn("colRecs", "Records", 120, VistaColumnKind.CriticalData)
        colRecs.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colRecs.Width = VistaDpiHelper.ScalePx(120, Me)
        colRecs.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colRecs.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colTotVatable = dgvTrend.AddNotSortableColumn("colTotVatable", "Total Vatable", 220, VistaColumnKind.CriticalData)
        colTotVatable.ApplyCurrencyColumn()
        colTotVatable.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill

        Dim colTotVat = dgvTrend.AddNotSortableColumn("colTotVat", "Total VAT", 220, VistaColumnKind.CriticalData)
        colTotVat.ApplyCurrencyColumn()
        colTotVat.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
    End Sub

    Public Async Function ReloadAsync(ct As CancellationToken) As Task Implements IAccountingModuleControl.ReloadAsync
        If _vatService Is Nothing Then Return
        CancelPendingRefresh()
        _loadCts = CancellationTokenSource.CreateLinkedTokenSource(ct)
        Dim token As CancellationToken = _loadCts.Token

        Try
            Dim availableYears As IReadOnlyList(Of Integer) = Await _vatService.GetAvailableFiscalYearsAsync(token)
            If IsDisposed OrElse token.IsCancellationRequested Then Return
            BindYearOptions(availableYears, GetSelectedYear())

            Dim rType As VatReliefType = If(cmbType.SelectedIndex = 1, VatReliefType.PurchasesSlp, VatReliefType.SalesSls)
            Dim yr As Integer = GetSelectedYear()
            Dim mo As Integer = Math.Max(1, cmbMonth.SelectedIndex + 1)

            Dim dto As VatReliefSummaryDto = Await _vatService.GetVatReliefAsync(rType, yr, mo, includeAllLines:=False, token)
            If IsDisposed OrElse token.IsCancellationRequested Then Return
            _currentSummary = dto
            BindDto(dto)
        Catch ex As OperationCanceledException
        Catch ex As ObjectDisposedException
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(Me, ex.Message, "BIR VAT RELIEF")
        End Try
    End Function

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
        If _loadCts IsNot Nothing Then
            _loadCts.Cancel()
            _loadCts.Dispose()
            _loadCts = Nothing
        End If
    End Sub

    Private Sub BindDto(dto As VatReliefSummaryDto)
        lblTitle.Text = $"BIR VAT RELIEF ({dto.ReliefType}) — {dto.PeriodLabel}"
        lblKpi1Val.Text = dto.TotalLineCount.ToString(CultureInfo.InvariantCulture)
        lblKpi2Val.Text = AccountingShellHelper.FormatSignedPeso(dto.TotalVatableAmount)
        lblKpi3Val.Text = AccountingShellHelper.FormatSignedPeso(dto.TotalVatExemptAmount + dto.TotalZeroRatedAmount)
        lblKpi4Val.Text = AccountingShellHelper.FormatSignedPeso(dto.TotalVatAmount)

        dgvRelief.Rows.Clear()
        For Each row As VatReliefRowDto In dto.Lines
            Dim idx As Integer = dgvRelief.Rows.Add(
                row.TransactionDateManila.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                row.ReferenceNumber,
                row.PartyName,
                row.VatableAmount,
                row.VatExemptAmount + row.ZeroRatedAmount,
                row.Treatment.ToString(),
                row.VatAmount)
            Dim tone As VistaStatusTone = If(row.Treatment = VatTreatment.Vatable, VistaStatusTone.Success, If(row.Treatment = VatTreatment.Exempt, VistaStatusTone.Info, VistaStatusTone.Warning))
            dgvRelief.Rows(idx).Cells("colTreat").ApplyStatusCellStyle(tone)
        Next

        dgvTrend.Rows.Clear()
        For Each tr As VatReliefTrendRowDto In dto.MonthlyTrend
            dgvTrend.Rows.Add(
                tr.PeriodLabel,
                tr.RecordCount,
                tr.TotalVatableAmount,
                tr.TotalVatAmount)
        Next
    End Sub

    Private Function GetSelectedYear() As Integer
        If cboYear.SelectedItem IsNot Nothing Then
            Dim parsed As Integer
            If Integer.TryParse(cboYear.SelectedItem.ToString(), parsed) Then
                Return parsed
            End If
        End If
        Return ManilaBusinessClock.TodayManila().Year
    End Function

    Private Sub BindYearOptions(years As IReadOnlyList(Of Integer), preferredYear As Integer)
        Dim list As List(Of Integer) = If(years IsNot Nothing AndAlso years.Count > 0, years.Distinct().OrderByDescending(Function(y) y).ToList(), New List(Of Integer) From {ManilaBusinessClock.TodayManila().Year})
        _isBindingYears = True
        Try
            cboYear.Items.Clear()
            For Each y As Integer In list
                cboYear.Items.Add(y)
            Next
            Dim idx As Integer = list.IndexOf(preferredYear)
            cboYear.SelectedIndex = If(idx >= 0, idx, 0)
        Finally
            _isBindingYears = False
        End Try
    End Sub

    Private Async Sub cboYear_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboYear.SelectedIndexChanged
        If _isBindingYears Then Return
        If IsHandleCreated AndAlso _vatService IsNot Nothing Then
            Await ReloadAsync(CancellationToken.None)
        End If
    End Sub

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await ReloadAsync(CancellationToken.None)
    End Sub

    Private Async Sub btnExportCsv_Click(sender As Object, e As EventArgs) Handles btnExportCsv.Click
        If _vatService Is Nothing Then Return
        Try
            Dim rType As VatReliefType = If(cmbType.SelectedIndex = 1, VatReliefType.PurchasesSlp, VatReliefType.SalesSls)
            Dim yr As Integer = GetSelectedYear()
            Dim mo As Integer = Math.Max(1, cmbMonth.SelectedIndex + 1)
            Dim fullSummary = Await _vatService.GetVatReliefAsync(rType, yr, mo, includeAllLines:=True)
            Dim csvBytes = CsvReportExporter.ExportVatReliefCsv(fullSummary)
            Using sfd As New SaveFileDialog()
                sfd.Filter = "CSV Files (*.csv)|*.csv"
                sfd.FileName = CsvReportExporter.SanitizeFileName($"RELIEF_{rType}_{yr}-{mo:D2}.csv")
                If sfd.ShowDialog(FindForm()) = DialogResult.OK Then
                    File.WriteAllBytes(sfd.FileName, csvBytes)
                    MessageBox.Show(FindForm(), $"Exported CSV to {sfd.FileName}.", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End Using
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "Export CSV")
        End Try
    End Sub

    Private Sub btnExportPdf_Click(sender As Object, e As EventArgs) Handles btnExportPdf.Click
        If _currentSummary Is Nothing Then Return
        Try
            Dim pdfRes = QuestPdfReportExporter.GenerateVatReliefPdf(_currentSummary)
            Using dlg As New ReportPreviewDialog(pdfRes)
                dlg.ShowDialog(FindForm())
            End Using
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "Export PDF")
        End Try
    End Sub
End Class
