Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Windows.Forms
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.UI

Public Class OpeningBalancesDialog
    Private ReadOnly _glService As GeneralLedgerService
    Private ReadOnly _lines As New List(Of ManualJournalLineInput)()
    Private _accounts As IReadOnlyList(Of ChartOfAccount) = Array.Empty(Of ChartOfAccount)()

    Public Sub New(glService As GeneralLedgerService, Optional accounts As IReadOnlyList(Of ChartOfAccount) = Nothing)
        InitializeComponent()
        _glService = glService
        dtpDate.Value = ManilaBusinessClock.TodayManila()
        ApplyTheme()
        ConfigureGrid()
        BindAccounts(accounts)
        UpdateTotals()
    End Sub

    Private Sub ApplyTheme()
        BackColor = UiThemePalette.Bg
        pnlGridCard.CardPaddingLogical = 1
        lblTitle.Font = UiThemePalette.SectionHeaderFont
        lblTitle.ForeColor = UiThemePalette.Primary
        lblHint.Font = UiThemePalette.CaptionFont
        lblHint.ForeColor = UiThemePalette.Muted
        lblTotals.Font = UiThemePalette.HeaderFont
        lblError.ForeColor = UiThemePalette.DangerText
        VistaControlStyling.StyleSecondaryButton(btnAddLine, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnRemoveLine, UiDensityProfile.ErpOperational)
        VistaControlStyling.StylePrimaryButton(btnPost, UiDensityProfile.ErpOperational)
        VistaControlStyling.StyleSecondaryButton(btnCancel, UiDensityProfile.ErpOperational)
        dgvLines.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
        dgvLines.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    End Sub

    Private Sub ConfigureGrid()
        dgvLines.Columns.Clear()
        Dim colCode = dgvLines.AddNotSortableColumn("colCode", "Code", 76, VistaColumnKind.CriticalData)
        colCode.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCode.Width = VistaDpiHelper.ScalePx(76, Me)

        Dim colName = dgvLines.AddNotSortableColumn("colName", "Account", 220, VistaColumnKind.EllipsizableText)
        colName.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colName.MinimumWidth = VistaDpiHelper.ScalePx(200, Me)

        Dim colDr = dgvLines.AddNotSortableColumn("colDr", "Debit", 120, VistaColumnKind.CriticalData)
        colDr.ApplyCurrencyColumn()
        colDr.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colDr.Width = VistaDpiHelper.ScalePx(120, Me)

        Dim colCr = dgvLines.AddNotSortableColumn("colCr", "Credit", 120, VistaColumnKind.CriticalData)
        colCr.ApplyCurrencyColumn()
        colCr.AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        colCr.Width = VistaDpiHelper.ScalePx(120, Me)
    End Sub

    Private Sub BindAccounts(accounts As IReadOnlyList(Of ChartOfAccount))
        Dim active = If(accounts, Array.Empty(Of ChartOfAccount)()).
            Where(Function(a) a.IsActive AndAlso a.AllowManualEntry).
            OrderBy(Function(a) a.AccountCode, StringComparer.Ordinal).
            ToArray()
        _accounts = active
        cboAccount.Items.Clear()
        For Each acc As ChartOfAccount In active
            cboAccount.Items.Add(New AccountChoice() With {.Code = acc.AccountCode, .Display = $"{acc.AccountCode} — {acc.AccountName}"})
        Next
        If cboAccount.Items.Count > 0 Then cboAccount.SelectedIndex = 0
    End Sub

    Private Sub btnAddLine_Click(sender As Object, e As EventArgs) Handles btnAddLine.Click
        lblError.Visible = False
        Dim choice = TryCast(cboAccount.SelectedItem, AccountChoice)
        If choice Is Nothing Then Return
        Dim dr As Decimal = Math.Round(nudDebit.Value, 2, MidpointRounding.ToEven)
        Dim cr As Decimal = Math.Round(nudCredit.Value, 2, MidpointRounding.ToEven)
        If (dr > 0D AndAlso cr > 0D) OrElse (dr <= 0D AndAlso cr <= 0D) Then
            ShowError("Enter either a Debit or a Credit amount.")
            Return
        End If
        _lines.Add(New ManualJournalLineInput() With {.AccountCode = choice.Code, .Debit = dr, .Credit = cr})
        nudDebit.Value = 0D
        nudCredit.Value = 0D
        BindGrid()
    End Sub

    Private Sub btnRemoveLine_Click(sender As Object, e As EventArgs) Handles btnRemoveLine.Click
        If dgvLines.SelectedRows.Count = 0 Then Return
        Dim idx As Integer = dgvLines.SelectedRows(0).Index
        If idx >= 0 AndAlso idx < _lines.Count Then
            _lines.RemoveAt(idx)
            BindGrid()
        End If
    End Sub

    Private Sub BindGrid()
        dgvLines.Rows.Clear()
        For Each ln As ManualJournalLineInput In _lines
            Dim acc = _accounts.FirstOrDefault(Function(a) a.AccountCode = ln.AccountCode)
            dgvLines.Rows.Add(
                ln.AccountCode,
                If(acc IsNot Nothing, acc.AccountName, ln.AccountCode),
                If(ln.Debit = 0D, CType(Nothing, Object), ln.Debit),
                If(ln.Credit = 0D, CType(Nothing, Object), ln.Credit))
        Next
        UpdateTotals()
    End Sub

    Private Sub UpdateTotals()
        Dim totalDr As Decimal = _lines.Sum(Function(l) l.Debit)
        Dim totalCr As Decimal = _lines.Sum(Function(l) l.Credit)
        Dim balanced As Boolean = _lines.Count >= 2 AndAlso totalDr > 0D AndAlso totalDr = totalCr
        lblTotals.Text = $"Debit: ₱{totalDr:N2} | Credit: ₱{totalCr:N2}"
        lblTotals.ForeColor = If(balanced, UiThemePalette.Primary, UiThemePalette.DangerText)
        btnPost.Enabled = balanced
    End Sub

    Private Async Sub btnPost_Click(sender As Object, e As EventArgs) Handles btnPost.Click
        lblError.Visible = False
        If _glService Is Nothing Then
            DialogResult = DialogResult.Cancel
            Close()
            Return
        End If
        btnPost.Enabled = False
        Try
            Await _glService.PostOpeningBalancesAsync(New PostOpeningBalancesRequest() With {
                .EntryDateManila = dtpDate.Value.Date,
                .Description = txtDesc.Text.Trim(),
                .Lines = _lines.ToArray()
            })
            DialogResult = DialogResult.OK
            Close()
        Catch ex As Exception
            ShowError(ex.Message)
            UpdateTotals()
        End Try
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        DialogResult = DialogResult.Cancel
        Close()
    End Sub

    Private Sub ShowError(msg As String)
        lblError.Text = msg
        lblError.Visible = True
    End Sub

    Private NotInheritable Class AccountChoice
        Public Property Code As String = String.Empty
        Public Property Display As String = String.Empty
        Public Overrides Function ToString() As String
            Return Display
        End Function
    End Class
End Class
