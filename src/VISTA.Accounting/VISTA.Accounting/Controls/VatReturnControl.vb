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
Imports VISTA.Shared.Security
Imports VISTA.Shared.UI

Public Class VatReturnControl
    Implements IAccountingModuleControl

    Public Event DataMutated As EventHandler

    Private ReadOnly _vatService As VatReportingService
    Private _loadCts As CancellationTokenSource
    Private _currentReturn As VatReturn
    Private _history As IReadOnlyList(Of VatReturnVersionOption) = Array.Empty(Of VatReturnVersionOption)()
    Private _isBindingHistory As Boolean
    Private _isBindingYears As Boolean

    Public Sub New(vatService As VatReportingService)
        InitializeComponent()
        _vatService = vatService
        Dim todayManila As Date = ManilaBusinessClock.TodayManila()
        BindYearOptions(New Integer() {todayManila.Year}, todayManila.Year)
        cmbForm.Items.AddRange(New Object() {"Form 2550M (Monthly VAT)", "Form 2550Q (Quarterly VAT)", "Form 2551Q (Quarterly 3%)"})
        cmbForm.SelectedIndex = 0
        PopulatePeriodCombo()
        ApplyTheme()
        ConfigureGrid()
        ApplyRoleAccess()
        UpdateActionButtons()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        lblTitle.Font = UiThemePalette.TitleFont
        lblTitle.ForeColor = UiThemePalette.Text
        pnlFilters.CardPaddingLogical = 8
        pnlFilters.BackColor = UiThemePalette.Surface
        flpFilters.BackColor = UiThemePalette.Surface
        For Each lbl As Label In {lblYear, lblForm, lblPeriod, lblAmend}
            lbl.Font = UiThemePalette.BodyFont
            lbl.ForeColor = UiThemePalette.Muted
        Next

        pnlSummaryCard.CardPaddingLogical = 10
        pnlSummaryCard.AccentColor = UiThemePalette.Primary
        tlpSummary.BackColor = UiThemePalette.Surface
        tlpPayableCallout.BackColor = UiThemePalette.Surface
        lblSummary.Font = UiThemePalette.BodyFont
        lblSummary.ForeColor = UiThemePalette.Text
        lblPayableCap.Font = UiThemePalette.CaptionFont
        lblPayableCap.ForeColor = UiThemePalette.Muted
        lblPayableVal.Font = UiThemePalette.TitleFont
        lblPayableVal.ForeColor = UiThemePalette.Primary
        pnlGridCard.CardPaddingLogical = 1

        lblStatusBadge.Font = UiThemePalette.HeaderFont
        lblStatusBadge.BackColor = UiThemePalette.InfoBg
        lblStatusBadge.ForeColor = UiThemePalette.InfoText

        VistaControlStyling.StyleSecondaryButton(btnPreview, UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnGenerate, UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnFile, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnAmend, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnExportCsv, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnExportPdf, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvLines.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvLines.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvLines.Columns.Clear()

        Dim colDate = dgvLines.AddNotSortableColumn("colDate", "Date (PHT)", 128, VistaColumnKind.CriticalData)
        colDate.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colDate.Width = VistaDpiHelper.ScalePx(128, Me)

        Dim colMod = dgvLines.AddNotSortableColumn("colMod", "Module", 100, VistaColumnKind.CriticalData)
        colMod.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colMod.MinimumWidth = VistaDpiHelper.ScalePx(96, Me)

        Dim colRow = dgvLines.AddNotSortableColumn("colRow", "Ref Row", 86, VistaColumnKind.CriticalData)
        colRow.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colRow.Width = VistaDpiHelper.ScalePx(86, Me)
        colRow.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        colRow.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight

        Dim colTreat = dgvLines.AddNotSortableColumn("colTreat", "Treatment", 104, VistaColumnKind.CriticalData)
        colTreat.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colTreat.Width = VistaDpiHelper.ScalePx(104, Me)

        Dim colVatable = dgvLines.AddNotSortableColumn("colVatable", "Vatable", 118, VistaColumnKind.CriticalData)
        colVatable.ApplyCurrencyColumn()
        colVatable.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colVatable.Width = VistaDpiHelper.ScalePx(118, Me)

        Dim colExZero = dgvLines.AddNotSortableColumn("colExZero", "Exempt / Zero", 132, VistaColumnKind.CriticalData)
        colExZero.ApplyCurrencyColumn()
        colExZero.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colExZero.Width = VistaDpiHelper.ScalePx(132, Me)

        Dim colOutVat = dgvLines.AddNotSortableColumn("colOutVat", "Output VAT", 118, VistaColumnKind.CriticalData)
        colOutVat.ApplyCurrencyColumn()
        colOutVat.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colOutVat.Width = VistaDpiHelper.ScalePx(118, Me)

        Dim colInVat = dgvLines.AddNotSortableColumn("colInVat", "Input VAT", 118, VistaColumnKind.CriticalData)
        colInVat.ApplyCurrencyColumn()
        colInVat.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colInVat.Width = VistaDpiHelper.ScalePx(118, Me)
    End Sub

    Public Sub ApplyRoleAccess() Implements IAccountingModuleControl.ApplyRoleAccess
        Dim isOwner As Boolean = SessionContext.IsAuthenticated AndAlso SessionContext.CurrentRole = UserRole.Owner
        btnGenerate.Visible = Not isOwner
        btnFile.Visible = Not isOwner
        btnAmend.Visible = Not isOwner
        UpdateActionButtons()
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

            Dim yr As Integer = GetSelectedYear()
            Dim pd As Integer = GetSelectedPeriod()
            Dim formType As BirFormType = GetSelectedFormType()

            Dim hist = Await _vatService.GetReturnHistoryAsync(yr, pd, formType, token)
            If IsDisposed OrElse token.IsCancellationRequested Then Return

            _history = hist
            _isBindingHistory = True
            cmbAmendment.Items.Clear()
            If hist.Count = 0 Then
                cmbAmendment.Items.Add("(None — Preview / Generate)")
                cmbAmendment.SelectedIndex = 0
                _currentReturn = Nothing
                BindReturn(Nothing)
            Else
                For Each opt As VatReturnVersionOption In hist
                    cmbAmendment.Items.Add($"Rev #{opt.AmendmentNumber} ({opt.FilingStatus})")
                Next
                cmbAmendment.SelectedIndex = 0
                Dim loaded = Await _vatService.GetReturnWithLinesAsync(hist(0).VatReturnId, 500, token)
                If IsDisposed OrElse token.IsCancellationRequested Then Return
                _currentReturn = loaded
                BindReturn(loaded)
            End If
        Catch ex As OperationCanceledException
        Catch ex As ObjectDisposedException
        Catch ex As Exception
            dgvLines.Rows.Clear()
            lblStatusBadge.Text = "Status: Load Error"
            lblStatusBadge.BackColor = UiThemePalette.DangerBg
            lblStatusBadge.ForeColor = UiThemePalette.DangerText
            lblSummary.Text = "Unable to load BIR return summary from the database."
            tlpPayableCallout.Visible = False
            dgvLines.Visible = False
            stateOverlay.ShowError(
                "Unable to load BIR tax return",
                ex.Message,
                "Retry",
                Sub()
                    Dim t = ReloadAsync(CancellationToken.None)
                End Sub)
        Finally
            _isBindingHistory = False
            UpdateActionButtons()
        End Try
    End Function

    Public Sub CancelPendingRefresh() Implements IAccountingModuleControl.CancelPendingRefresh
        If _loadCts IsNot Nothing Then
            _loadCts.Cancel()
            _loadCts.Dispose()
            _loadCts = Nothing
        End If
    End Sub

#If DEBUG Then
    Friend Sub ApplyPreviewState(state As String)
        Select Case If(state, String.Empty).Trim().ToLowerInvariant()
            Case "empty"
                _currentReturn = Nothing
                dgvLines.Rows.Clear()
                lblStatusBadge.Text = "Status: Not Generated"
                lblStatusBadge.BackColor = UiThemePalette.InfoBg
                lblStatusBadge.ForeColor = UiThemePalette.InfoText
                lblSummary.Text = "No BIR return lines available for this period. Click Preview or Generate."
                tlpPayableCallout.Visible = False
                dgvLines.Visible = False
                stateOverlay.ShowEmpty(
                    "No BIR tax return lines for this period",
                    "Click Preview to inspect live tax figures or Generate to save a draft return.",
                    "Preview Return",
                    Sub() btnPreview.PerformClick())
                UpdateActionButtons()
            Case "error"
                _currentReturn = Nothing
                dgvLines.Rows.Clear()
                lblStatusBadge.Text = "Status: Load Error"
                lblStatusBadge.BackColor = UiThemePalette.DangerBg
                lblStatusBadge.ForeColor = UiThemePalette.DangerText
                lblSummary.Text = "Unable to load BIR return summary from the database."
                tlpPayableCallout.Visible = False
                dgvLines.Visible = False
                stateOverlay.ShowError(
                    "Unable to load BIR tax return",
                    "The accounting client could not reach the central database. Check your LAN connection and retry.",
                    "Retry",
                    Sub()
                        Dim t = ReloadAsync(CancellationToken.None)
                    End Sub)
                UpdateActionButtons()
            Case Else
                dgvLines.Visible = True
                stateOverlay.HideOverlay()
                UpdateActionButtons()
        End Select
    End Sub
#End If

    Private Sub BindReturn(ret As VatReturn)
        dgvLines.Rows.Clear()
        If ret Is Nothing Then
            lblStatusBadge.Text = "Status: Not Generated"
            lblStatusBadge.BackColor = UiThemePalette.InfoBg
            lblStatusBadge.ForeColor = UiThemePalette.InfoText
            lblSummary.Text = "Select Year, Form, and Period, then click Preview or Generate."
            tlpPayableCallout.Visible = False
            dgvLines.Visible = False
            stateOverlay.ShowEmpty(
                "No saved BIR return for this period",
                "Click Preview to compute live VAT figures or Generate to create a draft return.",
                "Preview Return",
                Sub() btnPreview.PerformClick())
            UpdateActionButtons()
            Return
        End If

        lblStatusBadge.Text = $"Status: {ret.FilingStatus} (Rev #{ret.AmendmentNumber})"
        If ret.FilingStatus >= VatFilingStatus.Filed Then
            lblStatusBadge.BackColor = UiThemePalette.SuccessBg
            lblStatusBadge.ForeColor = UiThemePalette.SuccessText
        Else
            lblStatusBadge.BackColor = UiThemePalette.WarningBg
            lblStatusBadge.ForeColor = UiThemePalette.WarningText
        End If

        Dim refLine As String = If(
            String.IsNullOrWhiteSpace(ret.ExternalFilingReference),
            String.Empty,
            $"{Environment.NewLine}External Filing Ref (eBIRForms / eFPS): {ret.ExternalFilingReference.Trim()}")
        lblSummary.Text =
            $"Vatable Sales: {AccountingShellHelper.FormatSignedPeso(ret.TotalVatableSales)}  |  " &
            $"Exempt Sales: {AccountingShellHelper.FormatSignedPeso(ret.TotalVatExemptSales)}  |  " &
            $"Output VAT: {AccountingShellHelper.FormatSignedPeso(ret.TotalOutputVat)}{Environment.NewLine}" &
            $"Vatable Purchases: {AccountingShellHelper.FormatSignedPeso(ret.TotalVatablePurchases)}  |  " &
            $"Input VAT: {AccountingShellHelper.FormatSignedPeso(ret.TotalInputVat)}{refLine}"
        lblPayableVal.Text = AccountingShellHelper.FormatSignedPeso(ret.VatPayable)
        tlpPayableCallout.Visible = True

        If ret.Lines IsNot Nothing Then
            For Each ln As VatReturnLine In ret.Lines.Take(500)
                Dim idx As Integer = dgvLines.Rows.Add(
                    AccountingDateNormalization.ToManilaDateTime(ln.TransactionDate).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                    ln.SourceModule,
                    ln.SourceRowId,
                    ln.Treatment.ToString(),
                    ln.VatableAmount,
                    ln.VatExemptAmount + ln.ZeroRatedAmount,
                    ln.OutputVat,
                    ln.InputVat)
                Dim tone As VistaStatusTone = If(ln.Treatment = VatTreatment.Vatable, VistaStatusTone.Success, If(ln.Treatment = VatTreatment.Exempt, VistaStatusTone.Info, VistaStatusTone.Warning))
                dgvLines.Rows(idx).Cells("colTreat").ApplyStatusCellStyle(tone)
            Next
        End If

        If dgvLines.Rows.Count = 0 Then
            dgvLines.Visible = False
            stateOverlay.ShowEmpty(
                "No taxable sales or purchase lines in this period",
                "There are zero POS revenue or Procurement intake lines recorded for the selected period.",
                Nothing,
                Nothing)
        Else
            dgvLines.Visible = True
            stateOverlay.HideOverlay()
        End If

        UpdateActionButtons()
    End Sub

    Private Sub UpdateActionButtons()
        Dim isOwner As Boolean = SessionContext.IsAuthenticated AndAlso SessionContext.CurrentRole = UserRole.Owner
        btnPreview.Enabled = True
        Dim hasReturn As Boolean = (_currentReturn IsNot Nothing)
        btnExportCsv.Enabled = hasReturn
        btnExportPdf.Enabled = hasReturn

        If isOwner Then
            btnGenerate.Enabled = False
            btnFile.Enabled = False
            btnAmend.Enabled = False
            Return
        End If

        Dim hasFiled As Boolean =
            _history.Any(Function(h) h.FilingStatus >= VatFilingStatus.Filed) OrElse
            (_currentReturn IsNot Nothing AndAlso _currentReturn.FilingStatus >= VatFilingStatus.Filed)
        btnGenerate.Enabled = Not hasFiled
        If hasFiled Then
            VistaControlStyling.StyleSecondaryButton(btnGenerate, UiDensityProfile.ErpOperational)
        Else
            VistaControlStyling.StylePrimaryButton(btnGenerate, UiDensityProfile.ErpOperational)
        End If
        btnFile.Enabled = (_currentReturn IsNot Nothing AndAlso _currentReturn.Id > 0 AndAlso _currentReturn.FilingStatus = VatFilingStatus.Generated)
        btnAmend.Enabled = (_currentReturn IsNot Nothing AndAlso _currentReturn.Id > 0 AndAlso _currentReturn.FilingStatus >= VatFilingStatus.Filed)
    End Sub

    Private Function GetSelectedFormType() As BirFormType
        Select Case cmbForm.SelectedIndex
            Case 1 : Return BirFormType.Form2550Q
            Case 2 : Return BirFormType.Form2551Q
            Case Else : Return BirFormType.Form2550M
        End Select
    End Function

    Private Function GetSelectedPeriod() As Integer
        Return If(cmbPeriod.SelectedIndex >= 0, cmbPeriod.SelectedIndex + 1, 1)
    End Function

    Private Sub PopulatePeriodCombo()
        Dim todayManila As Date = ManilaBusinessClock.TodayManila()
        cmbPeriod.Items.Clear()
        If GetSelectedFormType() = BirFormType.Form2550M Then
            For m As Integer = 1 To 12
                cmbPeriod.Items.Add(New Date(2026, m, 1).ToString("MMMM", CultureInfo.InvariantCulture))
            Next
            cmbPeriod.SelectedIndex = todayManila.Month - 1
        Else
            For q As Integer = 1 To 4
                cmbPeriod.Items.Add($"Q{q}")
            Next
            cmbPeriod.SelectedIndex = ((todayManila.Month - 1) \ 3)
        End If
    End Sub

    Private Async Sub cmbForm_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbForm.SelectedIndexChanged
        PopulatePeriodCombo()
        If IsHandleCreated AndAlso _vatService IsNot Nothing Then
            Await ReloadAsync(CancellationToken.None)
        End If
    End Sub

    Private Async Sub cmbPeriod_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbPeriod.SelectedIndexChanged
        If IsHandleCreated AndAlso _vatService IsNot Nothing Then
            Await ReloadAsync(CancellationToken.None)
        End If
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

    Private Async Sub cmbAmendment_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbAmendment.SelectedIndexChanged
        If _isBindingHistory OrElse _vatService Is Nothing OrElse cmbAmendment.SelectedIndex < 0 OrElse cmbAmendment.SelectedIndex >= _history.Count Then
            Return
        End If
        Try
            Dim loaded = Await _vatService.GetReturnWithLinesAsync(_history(cmbAmendment.SelectedIndex).VatReturnId, 500)
            _currentReturn = loaded
            BindReturn(loaded)
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "Load Amendment")
        End Try
    End Sub

    Private Async Sub btnPreview_Click(sender As Object, e As EventArgs) Handles btnPreview.Click
        If _vatService Is Nothing Then Return
        Try
            Dim preview = Await _vatService.PreviewReturnAsync(New GenerateVatReturnRequest() With {
                .Year = GetSelectedYear(),
                .Period = GetSelectedPeriod(),
                .FormType = GetSelectedFormType()
            }, includeLines:=True)
            _currentReturn = preview
            BindReturn(preview)
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "Preview Return")
        End Try
    End Sub

    Private Async Sub btnGenerate_Click(sender As Object, e As EventArgs) Handles btnGenerate.Click
        If _vatService Is Nothing Then Return
        Dim shouldReload As Boolean = False
        Try
            Await _vatService.GenerateReturnAsync(New GenerateVatReturnRequest() With {
                .Year = GetSelectedYear(),
                .Period = GetSelectedPeriod(),
                .FormType = GetSelectedFormType()
            })
            shouldReload = True
        Catch ex As ConcurrencyConflictException
            shouldReload = AccountingShellHelper.ShowConcurrencyConflict(FindForm(), ex.Message)
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "Generate Return")
        End Try
        If shouldReload Then
            Await ReloadAsync(CancellationToken.None)
            RaiseEvent DataMutated(Me, EventArgs.Empty)
        End If
    End Sub

    Private Async Sub btnFile_Click(sender As Object, e As EventArgs) Handles btnFile.Click
        If _vatService Is Nothing OrElse _currentReturn Is Nothing OrElse _currentReturn.Id <= 0 Then Return
        Dim refPrompt = AccountingShellHelper.PromptForText(
            FindForm(),
            "File BIR Return",
            "Optional eBIRForms / eFPS Confirmation Reference # (leave blank if not yet assigned):",
            128,
            required:=False)
        If Not refPrompt.Confirmed Then Return

        Dim shouldReload As Boolean = False
        Try
            Await _vatService.FileReturnAsync(New FileVatReturnRequest() With {
                .VatReturnId = _currentReturn.Id,
                .ExpectedRowVersion = _currentReturn.RowVersion,
                .ExternalFilingReference = refPrompt.Value
            })
            shouldReload = True
        Catch ex As ConcurrencyConflictException
            shouldReload = AccountingShellHelper.ShowConcurrencyConflict(FindForm(), ex.Message)
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "File Return")
        End Try
        If shouldReload Then
            Await ReloadAsync(CancellationToken.None)
            RaiseEvent DataMutated(Me, EventArgs.Empty)
        End If
    End Sub

    Private Async Sub btnAmend_Click(sender As Object, e As EventArgs) Handles btnAmend.Click
        If _vatService Is Nothing OrElse _currentReturn Is Nothing OrElse _currentReturn.Id <= 0 Then Return
        Dim refPrompt = AccountingShellHelper.PromptForText(
            FindForm(),
            "Amend BIR Return",
            "Optional eBIRForms / eFPS Confirmation Reference # for this amendment:",
            128,
            required:=False)
        If Not refPrompt.Confirmed Then Return

        Try
            Await _vatService.AmendReturnAsync(New AmendVatReturnRequest() With {
                .SourceVatReturnId = _currentReturn.Id,
                .ExternalFilingReference = refPrompt.Value
            })
            Await ReloadAsync(CancellationToken.None)
            RaiseEvent DataMutated(Me, EventArgs.Empty)
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "Amend Return")
        End Try
    End Sub

    Private Async Sub btnExportCsv_Click(sender As Object, e As EventArgs) Handles btnExportCsv.Click
        If _currentReturn Is Nothing OrElse _vatService Is Nothing Then Return
        Try
            Dim fullReturn As VatReturn
            If _currentReturn.Id > 0 Then
                fullReturn = Await _vatService.GetReturnWithLinesAsync(_currentReturn.Id, lineLimit:=Nothing)
            Else
                fullReturn = Await _vatService.PreviewReturnAsync(New GenerateVatReturnRequest() With {
                    .Year = _currentReturn.Year,
                    .Period = _currentReturn.Period,
                    .FormType = _currentReturn.FormType
                }, includeLines:=True)
            End If
            Dim seller = Await _vatService.GetVatConfigurationAsync()
            Dim csvBytes As Byte() = CsvReportExporter.ExportVatReturnCsv(fullReturn, seller)
            Using sfd As New SaveFileDialog()
                sfd.Filter = "CSV Files (*.csv)|*.csv"
                sfd.FileName = CsvReportExporter.SanitizeFileName($"BIR_{fullReturn.FormType}_{fullReturn.Year}_{fullReturn.Period}_Rev{fullReturn.AmendmentNumber}.csv")
                If sfd.ShowDialog(FindForm()) = DialogResult.OK Then
                    File.WriteAllBytes(sfd.FileName, csvBytes)
                    MessageBox.Show(FindForm(), $"Exported CSV to {sfd.FileName}.", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End Using
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "Export CSV")
        End Try
    End Sub

    Private Async Sub btnExportPdf_Click(sender As Object, e As EventArgs) Handles btnExportPdf.Click
        If _currentReturn Is Nothing OrElse _vatService Is Nothing Then Return
        Try
            Dim seller = Await _vatService.GetVatConfigurationAsync()
            Dim pdfRes = QuestPdfReportExporter.GenerateVatReturnPdf(_currentReturn, seller)
            Using dlg As New ReportPreviewDialog(pdfRes)
                dlg.ShowDialog(FindForm())
            End Using
        Catch ex As Exception
            AccountingShellHelper.ShowWarning(FindForm(), ex.Message, "Export PDF")
        End Try
    End Sub
End Class
