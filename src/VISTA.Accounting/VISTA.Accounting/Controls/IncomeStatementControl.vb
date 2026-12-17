Option Strict On
Option Explicit On
Option Compare Binary

Imports System.ComponentModel
Imports System.Drawing
Imports System.Globalization
Imports System.IO
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Exporting
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Exporting
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class IncomeStatementControl
    Implements IAccountingModuleControl

    Public Event DataMutated As EventHandler

    Private ReadOnly _incomeService As IncomeStatementService
    Private ReadOnly _vatService As VatReportingService
    Private _loadCts As CancellationTokenSource
    Private _currentStatement As IncomeStatementDto
    Private _currentExpenses As IReadOnlyList(Of ExpenseRecord) = Array.Empty(Of ExpenseRecord)()
    Private _isEmbeddedInComposite As Boolean
    Private _isBindingYears As Boolean

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property IsEmbeddedInComposite As Boolean
        Get
            Return _isEmbeddedInComposite
        End Get
        Set(value As Boolean)
            _isEmbeddedInComposite = value
            If lblTitle IsNot Nothing Then
                lblTitle.Visible = Not value
            End If
        End Set
    End Property

    Public Sub New(incomeService As IncomeStatementService, vatService As VatReportingService)
        InitializeComponent()
        _incomeService = incomeService
        _vatService = vatService
        Dim todayManila As Date = ManilaBusinessClock.TodayManila()
        BindYearOptions(New Integer() {todayManila.Year}, todayManila.Year)
        rdoMonthly.Checked = True
        PopulatePeriodCombo()
        cmbCategory.Items.AddRange(New Object() {"All", "Operating", "Shrinkage"})
        cmbCategory.SelectedIndex = 0
        ApplyTheme()
        ConfigureGrids()
        ApplyRoleAccess()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        lblTitle.Font = UiThemePalette.TitleFont
        lblTitle.ForeColor = UiThemePalette.Text
        pnlFilters.CardPaddingLogical = 4
        pnlFilters.BackColor = UiThemePalette.Surface
        tlpFilters.BackColor = UiThemePalette.Surface
        flpFilterLeft.BackColor = UiThemePalette.Surface
        flpFilterRight.BackColor = UiThemePalette.Surface
        tabStatement.BackColor = UiThemePalette.Surface
        tabMargins.BackColor = UiThemePalette.Surface
        tabExpenses.BackColor = UiThemePalette.Surface

        For Each lbl As Label In {lblYear, lblPeriod, lblCategory}
            lbl.Font = UiThemePalette.BodyFont
            lbl.ForeColor = UiThemePalette.Muted
        Next
        For Each rdo As RadioButton In {rdoMonthly, rdoQuarterly, rdoAnnual}
            rdo.Font = UiThemePalette.BodyFont
            rdo.ForeColor = UiThemePalette.Text
        Next

        VistaControlStyling.StyleSecondaryButton(btnRefresh, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnExportTools, UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnRecordExpense, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnManagePeriods, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrids()
        dgvStatement.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvStatement.DefaultCellStyle.SelectionBackColor = UiThemePalette.InfoBg
        dgvStatement.RowTemplate.Height = VistaDpiHelper.ScalePx(26, Me)
        dgvStatement.ColumnHeadersHeight = VistaDpiHelper.ScalePx(28, Me)
        dgvStatement.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvStatement.Columns.Clear()

        Dim colItem = dgvStatement.AddNotSortableColumn("colItem", "Line Item", 36, VistaColumnKind.CriticalData)
        colItem.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colItem.MinimumWidth = VistaDpiHelper.ScalePx(220, Me)

        Dim colBasis = dgvStatement.AddNotSortableColumn("colBasis", "Description", 44, VistaColumnKind.EllipsizableText)
        colBasis.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colBasis.MinimumWidth = VistaDpiHelper.ScalePx(240, Me)

        Dim colAmt = dgvStatement.AddNotSortableColumn("colAmt", "Amount (₱)", 150, VistaColumnKind.CriticalData)
        colAmt.ApplyCurrencyColumn()
        colAmt.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colAmt.Width = VistaDpiHelper.ScalePx(150, Me)

        dgvMargins.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvMargins.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvMargins.Columns.Clear()

        Dim colProd = dgvMargins.AddNotSortableColumn("colProd", "Product", 100, VistaColumnKind.EllipsizableText)
        colProd.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colProd.MinimumWidth = VistaDpiHelper.ScalePx(180, Me)

        Dim colUnits = dgvMargins.AddNotSortableColumn("colUnits", "Net Units", 92, VistaColumnKind.CriticalData)
        colUnits.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colUnits.Width = VistaDpiHelper.ScalePx(92, Me)
        colUnits.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colUnits.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colNet = dgvMargins.AddNotSortableColumn("colNet", "Net Sales Ex-VAT", 142, VistaColumnKind.CriticalData)
        colNet.ApplyCurrencyColumn()
        colNet.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colNet.Width = VistaDpiHelper.ScalePx(142, Me)

        Dim colCogs = dgvMargins.AddNotSortableColumn("colCogs", "COGS", 132, VistaColumnKind.CriticalData)
        colCogs.ApplyCurrencyColumn()
        colCogs.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCogs.Width = VistaDpiHelper.ScalePx(132, Me)

        Dim colProfit = dgvMargins.AddNotSortableColumn("colProfit", "Gross Profit", 132, VistaColumnKind.CriticalData)
        colProfit.ApplyCurrencyColumn()
        colProfit.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colProfit.Width = VistaDpiHelper.ScalePx(132, Me)

        Dim colPct = dgvMargins.AddNotSortableColumn("colPct", "Margin %", 92, VistaColumnKind.CriticalData)
        colPct.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colPct.Width = VistaDpiHelper.ScalePx(92, Me)
        colPct.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colPct.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        dgvExpenses.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvExpenses.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvExpenses.Columns.Clear()

        Dim colDate = dgvExpenses.AddNotSortableColumn("colDate", "Date (PHT)", 132, VistaColumnKind.CriticalData)
        colDate.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colDate.Width = VistaDpiHelper.ScalePx(132, Me)

        Dim colCat = dgvExpenses.AddNotSortableColumn("colCat", "Category", 104, VistaColumnKind.CriticalData)
        colCat.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCat.Width = VistaDpiHelper.ScalePx(104, Me)

        Dim colSrc = dgvExpenses.AddNotSortableColumn("colSrc", "Source", 136, VistaColumnKind.CriticalData)
        colSrc.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colSrc.Width = VistaDpiHelper.ScalePx(136, Me)

        Dim colDesc = dgvExpenses.AddNotSortableColumn("colDesc", "Description", 100, VistaColumnKind.EllipsizableText)
        colDesc.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colDesc.MinimumWidth = VistaDpiHelper.ScalePx(180, Me)

        Dim colExpAmt = dgvExpenses.AddNotSortableColumn("colExpAmt", "Amount", 122, VistaColumnKind.CriticalData)
        colExpAmt.ApplyCurrencyColumn()
        colExpAmt.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colExpAmt.Width = VistaDpiHelper.ScalePx(122, Me)

        Dim colBy = dgvExpenses.AddNotSortableColumn("colBy", "Recorded By", 112, VistaColumnKind.CriticalData)
        colBy.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colBy.Width = VistaDpiHelper.ScalePx(112, Me)
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
        Dim isOwner As Boolean = SessionContext.IsAuthenticated AndAlso SessionContext.CurrentRole = UserRole.Owner
        btnRecordExpense.Visible = Not isOwner
        btnRecordExpense.Enabled = Not isOwner
        btnManagePeriods.Visible = Not isOwner
        btnManagePeriods.Enabled = Not isOwner
    End Sub

    Public Async Function ReloadAsync(ct As CancellationToken) As Task Implements IAccountingModuleControl.ReloadAsync
        If _incomeService Is Nothing Then Return
        CancelPendingRefresh()
        _loadCts = CancellationTokenSource.CreateLinkedTokenSource(ct)
        Dim token As CancellationToken = _loadCts.Token

        Try
            Dim availableYears As IReadOnlyList(Of Integer) = Await _incomeService.GetAvailableFiscalYearsAsync(token)
            If IsDisposed OrElse token.IsCancellationRequested Then Return
            BindYearOptions(availableYears, GetSelectedYear())

            Dim scope As ReportPeriodScope = GetSelectedScope()
            Dim yr As Integer = GetSelectedYear()
            Dim pd As Integer = GetSelectedPeriodOrMonth()
            Dim catFilter As ExpenseCategoryFilter = GetSelectedExpenseCategoryFilter()

            Dim stmt As IncomeStatementDto = Await _incomeService.GetIncomeStatementAsync(scope, yr, pd, token)
            Dim exps As IReadOnlyList(Of ExpenseRecord) = Await _incomeService.GetExpenseRecordsAsync(scope, yr, pd, catFilter, 500, token)
            If IsDisposed OrElse token.IsCancellationRequested Then Return

            _currentStatement = stmt
            _currentExpenses = exps
            BindData(stmt, exps)
        Catch ex As OperationCanceledException
        Catch ex As ObjectDisposedException
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(Me, ex.Message, "Income Statement")
        End Try
    End Function

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
        If _loadCts IsNot Nothing Then
            _loadCts.Cancel()
            _loadCts.Dispose()
            _loadCts = Nothing
        End If
    End Sub

    Private Sub BindData(stmt As IncomeStatementDto, exps As IReadOnlyList(Of ExpenseRecord))
        lblTitle.Text = $"Income Statement (P&L) — {stmt.PeriodLabel}"
        insightBanner.SetInsight("What This Means", stmt.PlainLanguageSummary)

        dgvStatement.Rows.Clear()
        AddStatementRow("Gross Sales", "Gross POS sales before discounts", AccountingShellHelper.FormatSignedPeso(stmt.GrossSales), False)
        AddStatementRow("Less: Sales Discounts", "Line and cart discounts granted", AccountingShellHelper.FormatSignedPeso(stmt.SalesDiscounts), False)
        AddStatementRow("Less: Return & Void Reversals", "Customer returns and voided sales", AccountingShellHelper.FormatSignedPeso(stmt.ReturnAndVoidReversals), False)
        AddStatementRow("Less: Output VAT", "12% Output VAT collected on VATable sales", AccountingShellHelper.FormatSignedPeso(stmt.TotalOutputVat), False)
        AddStatementRow("Net Sales (Ex-VAT)", "Gross sales less discounts, reversals & VAT", AccountingShellHelper.FormatSignedPeso(stmt.NetSalesExVat), True)
        AddStatementRow("Less: Cost of Goods Sold (COGS)", "FIFO batch cost of goods sold", AccountingShellHelper.FormatSignedPeso(stmt.TotalCOGS), False)
        AddStatementRow("Gross Margin", "Net sales (ex-VAT) less COGS", AccountingShellHelper.FormatSignedPeso(stmt.GrossMargin), True)
        AddStatementRow("Gross Margin %", "Gross margin as % of net sales", $"{stmt.GrossMarginPercent:N2}%", False)
        AddStatementRow("Less: Shrinkage Expenses", "Expired, damaged, or audit stock write-offs", AccountingShellHelper.FormatSignedPeso(stmt.ShrinkageExpenses), False)
        AddStatementRow("Less: Operating Expenses", "Recorded store operating expenses", AccountingShellHelper.FormatSignedPeso(stmt.OperatingExpenses), False)
        AddStatementRow("Total Expenses", "Shrinkage plus operating expenses", AccountingShellHelper.FormatSignedPeso(stmt.TotalExpenses), True)

        Dim netIdx As Integer = dgvStatement.Rows.Add("Net Income", "Gross margin less total expenses", AccountingShellHelper.FormatSignedPeso(stmt.NetIncome))
        Dim netRow As DataGridViewRow = dgvStatement.Rows(netIdx)
        netRow.DefaultCellStyle.Font = UiThemePalette.HeaderFont
        If stmt.NetIncome < 0D Then
            netRow.DefaultCellStyle.BackColor = UiThemePalette.DangerBg
            netRow.DefaultCellStyle.ForeColor = UiThemePalette.DangerText
        Else
            netRow.DefaultCellStyle.BackColor = UiThemePalette.SelectionTint
            netRow.DefaultCellStyle.ForeColor = UiThemePalette.Primary
        End If

        dgvMargins.Rows.Clear()
        For Each m As ProductMarginDto In stmt.ProductMargins
            dgvMargins.Rows.Add(
                m.ProductName,
                m.NetUnitsSold,
                m.NetSalesExVat,
                m.TotalCOGS,
                m.GrossProfit,
                $"{m.MarginPercent:N2}%")
        Next

        dgvExpenses.Rows.Clear()
        For Each e As ExpenseRecord In exps
            Dim idx As Integer = dgvExpenses.Rows.Add(
                AccountingDateNormalization.ToManilaDateTime(e.RecordDate).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                e.Category,
                e.SourceApp,
                e.Description,
                e.Amount,
                e.CreatedBy)
            Dim tone As VistaStatusTone = If(String.Equals(e.Category, "Shrinkage", StringComparison.OrdinalIgnoreCase), VistaStatusTone.Warning, VistaStatusTone.Info)
            dgvExpenses.Rows(idx).Cells("colCat").ApplyStatusCellStyle(tone)
        Next
    End Sub

    Private Sub AddStatementRow(item As String, basis As String, amountText As String, isSummary As Boolean)
        Dim idx As Integer = dgvStatement.Rows.Add(item, basis, amountText)
        Dim r As DataGridViewRow = dgvStatement.Rows(idx)
        If isSummary Then
            r.DefaultCellStyle.Font = UiThemePalette.HeaderFont
            r.DefaultCellStyle.BackColor = UiThemePalette.SurfaceMuted
        ElseIf item.StartsWith("Less:", StringComparison.OrdinalIgnoreCase) Then
            r.Cells("colItem").Style.Padding = New Padding(VistaDpiHelper.ScalePx(16, Me), 0, 0, 0)
            r.Cells("colItem").Style.WrapMode = DataGridViewTriState.False
        End If
    End Sub

    Private Function GetSelectedExpenseCategoryFilter() As ExpenseCategoryFilter
        Dim selected As String = Convert.ToString(cmbCategory.SelectedItem)
        If String.Equals(selected, "Operating", StringComparison.OrdinalIgnoreCase) Then
            Return ExpenseCategoryFilter.Operating
        End If
        If String.Equals(selected, "Shrinkage", StringComparison.OrdinalIgnoreCase) Then
            Return ExpenseCategoryFilter.Shrinkage
        End If
        Return ExpenseCategoryFilter.All
    End Function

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
        If IsHandleCreated AndAlso _incomeService IsNot Nothing Then
            Await ReloadAsync(CancellationToken.None)
        End If
    End Sub

    Private Function GetSelectedScope() As ReportPeriodScope
        If rdoQuarterly.Checked Then Return ReportPeriodScope.Quarterly
        If rdoAnnual.Checked Then Return ReportPeriodScope.Annual
        Return ReportPeriodScope.Monthly
    End Function

    Private Function GetSelectedPeriodOrMonth() As Integer
        If rdoAnnual.Checked Then Return 1
        Return If(cmbPeriod.SelectedIndex >= 0, cmbPeriod.SelectedIndex + 1, 1)
    End Function

    Private Sub PopulatePeriodCombo()
        Dim todayManila As Date = ManilaBusinessClock.TodayManila()
        cmbPeriod.Items.Clear()
        If rdoMonthly.Checked Then
            For m As Integer = 1 To 12
                cmbPeriod.Items.Add(New Date(2026, m, 1).ToString("MMMM", CultureInfo.InvariantCulture))
            Next
            cmbPeriod.SelectedIndex = todayManila.Month - 1
            cmbPeriod.Enabled = True
        ElseIf rdoQuarterly.Checked Then
            For q As Integer = 1 To 4
                cmbPeriod.Items.Add($"Q{q}")
            Next
            cmbPeriod.SelectedIndex = ((todayManila.Month - 1) \ 3)
            cmbPeriod.Enabled = True
        Else
            cmbPeriod.Items.Add("Full Year")
            cmbPeriod.SelectedIndex = 0
            cmbPeriod.Enabled = False
        End If
    End Sub

    Private Sub OnScopeChanged(sender As Object, e As EventArgs) Handles rdoMonthly.CheckedChanged, rdoQuarterly.CheckedChanged, rdoAnnual.CheckedChanged
        PopulatePeriodCombo()
    End Sub

    Private Async Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
        Await ReloadAsync(CancellationToken.None)
    End Sub

    Private Async Sub cmbCategory_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbCategory.SelectedIndexChanged
        If IsHandleCreated AndAlso _incomeService IsNot Nothing Then
            Await ReloadAsync(CancellationToken.None)
        End If
    End Sub

    Private Async Sub btnRecordExpense_Click(sender As Object, e As EventArgs) Handles btnRecordExpense.Click
        Dim expenseAccounts As IReadOnlyList(Of ChartOfAccount) = Array.Empty(Of ChartOfAccount)()
        If _incomeService IsNot Nothing Then
            Try
                expenseAccounts = Await _incomeService.GetPostableOperatingExpenseAccountsAsync()
            Catch
            End Try
        End If
        Using dlg As New OperatingExpenseDialog(_incomeService, expenseAccounts)
            If dlg.ShowDialog(FindForm()) = DialogResult.OK Then
                Await ReloadAsync(CancellationToken.None)
                RaiseEvent DataMutated(Me, EventArgs.Empty)
            End If
        End Using
    End Sub

    Private Async Sub btnManagePeriods_Click(sender As Object, e As EventArgs) Handles btnManagePeriods.Click
        Using dlg As New FinancialPeriodsDialog(_incomeService)
            dlg.ShowDialog(FindForm())
        End Using
        Await ReloadAsync(CancellationToken.None)
        RaiseEvent DataMutated(Me, EventArgs.Empty)
    End Sub

    Private Sub btnExportTools_Click(sender As Object, e As EventArgs) Handles btnExportTools.Click
        Dim canExport As Boolean = _currentStatement IsNot Nothing AndAlso _incomeService IsNot Nothing AndAlso _vatService IsNot Nothing
        AccountingShellHelper.ShowToolsMenu(btnExportTools, {
            ("Export CSV...", canExport, Sub() ExportCsvAsync()),
            ("Preview / Save PDF...", canExport, Sub() ExportPdfAsync())
        })
    End Sub

    Private Async Sub ExportCsvAsync()
        If _currentStatement Is Nothing OrElse _incomeService Is Nothing OrElse _vatService Is Nothing Then Return
        Try
            Dim scope As ReportPeriodScope = GetSelectedScope()
            Dim yr As Integer = GetSelectedYear()
            Dim pd As Integer = GetSelectedPeriodOrMonth()
            Dim catFilter As ExpenseCategoryFilter = GetSelectedExpenseCategoryFilter()

            Dim allExpenses = Await _incomeService.GetExpenseRecordsAsync(scope, yr, pd, catFilter, limit:=Nothing)
            Dim seller = Await _vatService.GetVatConfigurationAsync()
            Dim csvBytes As Byte() = CsvReportExporter.ExportIncomeStatementCsv(_currentStatement, allExpenses, seller)

            Using sfd As New SaveFileDialog()
                sfd.Filter = "CSV Files (*.csv)|*.csv"
                sfd.FileName = CsvReportExporter.SanitizeFileName($"IncomeStatement_{_currentStatement.PeriodLabel}.csv")
                If sfd.ShowDialog(FindForm()) = DialogResult.OK Then
                    File.WriteAllBytes(sfd.FileName, csvBytes)
                    MessageBox.Show(FindForm(), $"Exported CSV to {sfd.FileName}.", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End Using
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "Export CSV")
        End Try
    End Sub

    Private Async Sub ExportPdfAsync()
        If _currentStatement Is Nothing OrElse _incomeService Is Nothing OrElse _vatService Is Nothing Then Return
        Try
            Dim scope As ReportPeriodScope = GetSelectedScope()
            Dim yr As Integer = GetSelectedYear()
            Dim pd As Integer = GetSelectedPeriodOrMonth()
            Dim catFilter As ExpenseCategoryFilter = GetSelectedExpenseCategoryFilter()

            Dim pdfExpenses = Await _incomeService.GetExpenseRecordsAsync(scope, yr, pd, catFilter, limit:=501)
            Dim seller = Await _vatService.GetVatConfigurationAsync()
            Dim pdfRes As ReportPdfResult = QuestPdfReportExporter.GenerateIncomeStatementPdf(_currentStatement, pdfExpenses, seller)
            Using dlg As New ReportPreviewDialog(pdfRes)
                dlg.ShowDialog(FindForm())
            End Using
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "Export PDF")
        End Try
    End Sub
End Class
