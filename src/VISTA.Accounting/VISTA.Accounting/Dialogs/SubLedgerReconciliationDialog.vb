Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Shared.UI

Public Class SubLedgerReconciliationDialog
    Public Sub New(summary As SubLedgerReconciliationSummary)
        InitializeComponent()
        ApplyTheme()
        ConfigureGrid()
        BindSummary(If(summary, New SubLedgerReconciliationSummary()))
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlGridCard.CardPaddingLogical = 1
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblSummary.Font = UiThemePalette.BodyFont
        VistaControlStyling.StyleSecondaryButton(btnClose, UiDensityProfile.ErpOperational)
        dgvChecks.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvChecks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    End Sub

    Private Sub ConfigureGrid()
        dgvChecks.Columns.Clear()
        Dim colCheck = dgvChecks.AddNotSortableColumn("colCheck", "Reconciliation Check", 190, VistaColumnKind.EllipsizableText)
        colCheck.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCheck.Width = VistaDpiHelper.ScalePx(190, Me)

        Dim colGl = dgvChecks.AddNotSortableColumn("colGl", "GL Account", 220, VistaColumnKind.EllipsizableText)
        colGl.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colGl.MinimumWidth = VistaDpiHelper.ScalePx(220, Me)

        Dim colGlBal = dgvChecks.AddNotSortableColumn("colGlBal", "GL Balance", 115, VistaColumnKind.CriticalData)
        colGlBal.ApplyCurrencyColumn()
        colGlBal.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colGlBal.Width = VistaDpiHelper.ScalePx(115, Me)

        Dim colSubBal = dgvChecks.AddNotSortableColumn("colSubBal", "Sub-Ledger", 115, VistaColumnKind.CriticalData)
        colSubBal.ApplyCurrencyColumn()
        colSubBal.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colSubBal.Width = VistaDpiHelper.ScalePx(115, Me)

        Dim colVar = dgvChecks.AddNotSortableColumn("colVar", "Variance", 95, VistaColumnKind.CriticalData)
        colVar.ApplyCurrencyColumn()
        colVar.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colVar.Width = VistaDpiHelper.ScalePx(95, Me)

        Dim colStatus = dgvChecks.AddNotSortableColumn("colStatus", "Status", 90, VistaColumnKind.CriticalData)
        colStatus.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colStatus.Width = VistaDpiHelper.ScalePx(90, Me)
    End Sub

    Private Sub BindSummary(summary As SubLedgerReconciliationSummary)
        lblSummary.Text = If(
            summary.IsReconciled,
            $"Period {summary.PeriodLabel}: All checks reconciled to the exact centavo.",
            $"Period {summary.PeriodLabel}: One or more sub-ledgers show a variance.")
        lblSummary.ForeColor = If(summary.IsReconciled, UiThemePalette.Primary, UiThemePalette.DangerText)

        dgvChecks.Rows.Clear()
        For Each item As SubLedgerReconciliationItemDto In summary.Items
            Dim statusText As String = If(item.IsReconciled, "Match", "Variance")
            Dim glLabel As String = If(item.GlAccountLabel, String.Empty) _
                .Replace("Acc_RevenueRecords", "Revenue Ledger") _
                .Replace("Acc_ExpenseRecords", "Expense Ledger")
            Dim idx As Integer = dgvChecks.Rows.Add(
                item.CheckName,
                glLabel,
                item.GlBalance,
                item.SubLedgerBalance,
                item.Variance,
                statusText)
            dgvChecks.Rows(idx).Cells("colStatus").ApplyStatusCellStyle(If(item.IsReconciled, VistaStatusTone.Success, VistaStatusTone.Danger))
        Next
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        Close()
    End Sub
End Class
