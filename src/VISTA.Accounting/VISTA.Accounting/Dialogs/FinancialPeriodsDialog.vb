Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.UI

Public Class FinancialPeriodsDialog
    Private ReadOnly _incomeService As IncomeStatementService
    Private _periods As IReadOnlyList(Of FinancialPeriod) = Array.Empty(Of FinancialPeriod)()
    Private _initialLoadTask As Task = Task.CompletedTask

    Friend ReadOnly Property InitialLoadTask As Task
        Get
            Return _initialLoadTask
        End Get
    End Property

    Public Sub New(incomeService As IncomeStatementService)
        InitializeComponent()
        _incomeService = incomeService
        numYear.Value = ManilaBusinessClock.TodayManila().Year
        numMonth.Value = ManilaBusinessClock.TodayManila().Month
        ApplyTheme()
        ConfigureGrid()
        UpdateSelectionButtons()
        AddHandler Shown, Async Sub(s, e)
                                _initialLoadTask = LoadPeriodsAsync()
                                Await _initialLoadTask
                            End Sub
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        lblTitle.Font = UiThemePalette.TitleFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblYear.Font = UiThemePalette.BodyFont
        lblYear.ForeColor = UiThemePalette.Muted
        lblMonth.Font = UiThemePalette.BodyFont
        lblMonth.ForeColor = UiThemePalette.Muted
        pnlGridCard.CardPaddingLogical = 1
        VistaControlStyling.StylePrimaryButton(btnCreateMonth, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCheckReadiness, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCloseSelected, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnDone, UiDensityProfile.ErpOperational)
    End Sub

    Private Sub ConfigureGrid()
        dgvPeriods.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvPeriods.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvPeriods.Columns.Clear()

        Dim colPeriod = dgvPeriods.AddNotSortableColumn("colPeriod", "Period (PHT)", 118, VistaColumnKind.CriticalData)
        colPeriod.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colPeriod.Width = VistaDpiHelper.ScalePx(118, Me)

        Dim colStart = dgvPeriods.AddNotSortableColumn("colStart", "Start (PHT)", 148, VistaColumnKind.CriticalData)
        colStart.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colStart.Width = VistaDpiHelper.ScalePx(148, Me)

        Dim colEnd = dgvPeriods.AddNotSortableColumn("colEnd", "End (PHT)", 148, VistaColumnKind.CriticalData)
        colEnd.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colEnd.Width = VistaDpiHelper.ScalePx(148, Me)

        Dim colStatus = dgvPeriods.AddNotSortableColumn("colStatus", "Status", 92, VistaColumnKind.CriticalData)
        colStatus.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colStatus.Width = VistaDpiHelper.ScalePx(92, Me)

        Dim colModBy = dgvPeriods.AddNotSortableColumn("colModBy", "Modified By", 100, VistaColumnKind.EllipsizableText)
        colModBy.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colModBy.MinimumWidth = VistaDpiHelper.ScalePx(100, Me)
    End Sub

    Friend Shared Function FormatPeriodBoundsPht(startUtc As DateTime, endUtcExclusive As DateTime) As (StartPht As String, EndPht As String)
        Dim manilaStart As DateTime = AccountingDateNormalization.ToManilaDateTime(startUtc)
        Dim manilaEnd As DateTime = AccountingDateNormalization.ToManilaDateTime(endUtcExclusive)
        Dim displayEnd As DateTime = If(manilaEnd.TimeOfDay = TimeSpan.Zero AndAlso manilaEnd > manilaStart,
                                        manilaEnd.AddMinutes(-1),
                                        manilaEnd)
        Return (
            manilaStart.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            displayEnd.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))
    End Function

    Private Sub UpdateSelectionButtons()
        Dim selected As FinancialPeriod = If(dgvPeriods.SelectedRows.Count > 0, TryCast(dgvPeriods.SelectedRows(0).Tag, FinancialPeriod), Nothing)
        Dim hasSelection As Boolean = (selected IsNot Nothing)
        btnCheckReadiness.Enabled = hasSelection
        btnCloseSelected.Enabled = hasSelection AndAlso Not selected.IsClosed
    End Sub

    Private Sub dgvPeriods_SelectionChanged(sender As Object, e As EventArgs) Handles dgvPeriods.SelectionChanged
        UpdateSelectionButtons()
    End Sub

    Private Async Function LoadPeriodsAsync() As Task
        If _incomeService Is Nothing Then Return
        Try
            _periods = Await _incomeService.GetFinancialPeriodsAsync()
            dgvPeriods.Rows.Clear()
            For Each p As FinancialPeriod In _periods
                Dim manilaStart As DateTime = AccountingDateNormalization.ToManilaDateTime(p.StartDate)
                Dim bounds = FormatPeriodBoundsPht(p.StartDate, p.EndDate)
                Dim rowIdx As Integer = dgvPeriods.Rows.Add(
                    manilaStart.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                    bounds.StartPht,
                    bounds.EndPht,
                    If(p.IsClosed, "Closed", "Open"),
                    If(p.ModifiedBy, String.Empty))
                dgvPeriods.Rows(rowIdx).Tag = p
                dgvPeriods.Rows(rowIdx).Cells("colStatus").ApplyStatusCellStyle(If(p.IsClosed, VistaStatusTone.Info, VistaStatusTone.Success))
            Next
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Financial Periods")
        Finally
            UpdateSelectionButtons()
        End Try
    End Function

    Private Async Sub btnCreateMonth_Click(sender As Object, e As EventArgs) Handles btnCreateMonth.Click
        If _incomeService Is Nothing Then Return
        btnCreateMonth.Enabled = False
        Try
            Await _incomeService.CreateFinancialPeriodAsync(New CreateFinancialPeriodRequest() With {
                .Year = CInt(numYear.Value),
                .Month = CInt(numMonth.Value)
            })
            Await LoadPeriodsAsync()
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Create Financial Period")
        Finally
            btnCreateMonth.Enabled = True
        End Try
    End Sub

    Private Async Sub btnCheckReadiness_Click(sender As Object, e As EventArgs) Handles btnCheckReadiness.Click
        If _incomeService Is Nothing OrElse dgvPeriods.SelectedRows.Count = 0 Then Return
        Dim selected As FinancialPeriod = TryCast(dgvPeriods.SelectedRows(0).Tag, FinancialPeriod)
        If selected Is Nothing Then Return

        btnCheckReadiness.Enabled = False
        Try
            Dim readiness As PeriodCloseReadinessDto = Await _incomeService.GetPeriodCloseReadinessAsync(selected.Id)
            ShowReadinessSummary(readiness)
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Period Close Readiness")
        Finally
            UpdateSelectionButtons()
        End Try
    End Sub

    Private Sub ShowReadinessSummary(readiness As PeriodCloseReadinessDto)
        Dim lines As New List(Of String) From {
            $"Period: {readiness.PeriodLabel}",
            If(readiness.CanClose, "Status: READY TO CLOSE", "Status: BLOCKED (cannot close)")
        }
        If readiness.Blockers.Count > 0 Then
            lines.Add(String.Empty)
            lines.Add("Hard Blockers:")
            For Each b As String In readiness.Blockers
                lines.Add($"• {b}")
            Next
        End If
        If readiness.Warnings.Count > 0 Then
            lines.Add(String.Empty)
            lines.Add("Advisory Warnings:")
            For Each w As String In readiness.Warnings
                lines.Add($"• {w}")
            Next
        End If
        If readiness.Blockers.Count = 0 AndAlso readiness.Warnings.Count = 0 Then
            lines.Add(String.Empty)
            lines.Add("All pre-close checks passed with zero blockers or warnings.")
        End If

        MessageBox.Show(
            Me,
            String.Join(Environment.NewLine, lines),
            "Period Close Readiness",
            MessageBoxButtons.OK,
            If(readiness.CanClose, If(readiness.Warnings.Count > 0, MessageBoxIcon.Warning, MessageBoxIcon.Information), MessageBoxIcon.Error))
    End Sub

    Private Async Sub btnCloseSelected_Click(sender As Object, e As EventArgs) Handles btnCloseSelected.Click
        If _incomeService Is Nothing OrElse dgvPeriods.SelectedRows.Count = 0 Then Return
        Dim selected As FinancialPeriod = TryCast(dgvPeriods.SelectedRows(0).Tag, FinancialPeriod)
        If selected Is Nothing Then Return

        If selected.IsClosed Then
            MessageBox.Show(Me, "Selected period is already closed.", "Close Period", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        btnCloseSelected.Enabled = False
        btnCheckReadiness.Enabled = False
        Dim readiness As PeriodCloseReadinessDto = Nothing
        Try
            readiness = Await _incomeService.GetPeriodCloseReadinessAsync(selected.Id)
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Close Period Readiness")
            UpdateSelectionButtons()
            Return
        End Try

        If Not readiness.CanClose Then
            ShowReadinessSummary(readiness)
            UpdateSelectionButtons()
            Return
        End If

        Dim warningNote As String = If(
            readiness.Warnings.Count > 0,
            Environment.NewLine & Environment.NewLine & "Advisory Warnings:" & Environment.NewLine & String.Join(Environment.NewLine, readiness.Warnings.Select(Function(w) $"• {w}")),
            String.Empty)

        Dim confirm = MessageBox.Show(
            Me,
            $"Close financial period {AccountingDateNormalization.ToManilaDateTime(selected.StartDate):yyyy-MM}? Closed periods block all future operational postings.{warningNote}",
            "Confirm Period Close",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning)
        If confirm <> DialogResult.Yes Then
            UpdateSelectionButtons()
            Return
        End If

        Dim shouldReload As Boolean = False
        Try
            Await _incomeService.CloseFinancialPeriodAsync(New CloseFinancialPeriodRequest() With {
                .PeriodId = selected.Id,
                .ExpectedRowVersion = selected.RowVersion
            })
            shouldReload = True
        Catch ex As ConcurrencyConflictException
            shouldReload = AccountingShellHelper.ShowConcurrencyConflict(Me, ex.Message)
        Catch ex As Exception
            UiPreviewContext.ShowWarning(Me, ex.Message, "Close Period")
        Finally
            UpdateSelectionButtons()
        End Try
        If shouldReload Then
            Await LoadPeriodsAsync()
        End If
    End Sub

    Private Sub btnDone_Click(sender As Object, e As EventArgs) Handles btnDone.Click
        DialogResult = DialogResult.OK
        Close()
    End Sub
End Class
