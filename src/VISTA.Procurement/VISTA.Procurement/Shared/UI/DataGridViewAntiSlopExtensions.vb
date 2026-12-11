Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Runtime.CompilerServices
Imports System.Windows.Forms

Namespace Global.VISTA.Shared.UI
    ''' <summary>
    ''' Classifies DataGridView columns for strict cell-truncation auditing.
    ''' </summary>
    Public Enum VistaColumnKind
        CriticalData = 0
        EllipsizableText = 1
    End Enum

    ''' <summary>
    ''' Semantic status tone for DataGridView cell badges.
    ''' </summary>
    Public Enum VistaStatusTone
        Success = 0
        Warning = 1
        Danger = 2
        Info = 3
    End Enum

    ''' <summary>
    ''' Applies VISTA Fluent Light, single-line, zero-slop styling to DataGridView controls.
    ''' </summary>
    Public Module DataGridViewAntiSlopExtensions
        <Extension()>
        Public Sub ApplyVistaGridStyle(grid As DataGridView)
            If grid Is Nothing Then Throw New ArgumentNullException(NameOf(grid))

            grid.BackgroundColor = UiThemePalette.Surface
            grid.BorderStyle = BorderStyle.None
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
            grid.GridColor = UiThemePalette.Border
            grid.EnableHeadersVisualStyles = False
            grid.RowHeadersVisible = False
            grid.AllowUserToAddRows = False
            grid.AllowUserToDeleteRows = False
            grid.AllowUserToResizeRows = False
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect
            grid.MultiSelect = False
            grid.ReadOnly = True
            grid.ShowCellToolTips = True
            grid.RowTemplate.Height = UiThemePalette.GridRowHeight
            grid.ColumnHeadersHeight = UiThemePalette.GridHeaderHeight
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single

            grid.ColumnHeadersDefaultCellStyle.BackColor = UiThemePalette.SurfaceMuted
            grid.ColumnHeadersDefaultCellStyle.ForeColor = UiThemePalette.Text
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = UiThemePalette.SurfaceMuted
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = UiThemePalette.Text
            grid.ColumnHeadersDefaultCellStyle.Font = UiThemePalette.HeaderFont
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft

            grid.DefaultCellStyle.BackColor = UiThemePalette.Surface
            grid.DefaultCellStyle.ForeColor = UiThemePalette.Text
            grid.DefaultCellStyle.Font = UiThemePalette.BodyFont
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.False
            grid.DefaultCellStyle.SelectionBackColor = UiThemePalette.SelectionTint
            grid.DefaultCellStyle.SelectionForeColor = UiThemePalette.Text

            grid.AlternatingRowsDefaultCellStyle.BackColor = UiThemePalette.SurfaceMuted
            grid.AlternatingRowsDefaultCellStyle.ForeColor = UiThemePalette.Text
        End Sub

        <Extension()>
        Public Sub ApplyVistaGridStyle(grid As DataGridView, profile As UiDensityProfile)
            ApplyVistaGridStyle(grid)
            Dim dpi As Integer = If(grid.DeviceDpi > 0, grid.DeviceDpi, 96)
            grid.RowTemplate.Height = VistaDpiHelper.ResolveGridRowHeight(profile, dpi, UiThemePalette.BodyFont.Height)
            grid.ColumnHeadersHeight = VistaDpiHelper.ResolveGridHeaderHeight(profile, dpi, UiThemePalette.HeaderFont.Height)
        End Sub

        <Extension()>
        Public Sub TagColumnKind(col As DataGridViewColumn, kind As VistaColumnKind)
            If col Is Nothing Then Throw New ArgumentNullException(NameOf(col))
            col.Tag = kind
        End Sub

        <Extension()>
        Public Function AddNotSortableColumn(
            grid As DataGridView,
            name As String,
            headerText As String,
            fillWeightOrWidth As Integer,
            Optional kind As VistaColumnKind = VistaColumnKind.CriticalData) As DataGridViewTextBoxColumn

            If grid Is Nothing Then Throw New ArgumentNullException(NameOf(grid))
            Dim col As New DataGridViewTextBoxColumn() With {
                .Name = name,
                .HeaderText = headerText,
                .SortMode = DataGridViewColumnSortMode.NotSortable,
                .Tag = kind
            }

            If grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill Then
                col.FillWeight = Math.Max(1.0F, CSng(fillWeightOrWidth))
            Else
                col.Width = Math.Max(20, fillWeightOrWidth)
            End If

            grid.Columns.Add(col)
            Return col
        End Function

        <Extension()>
        Public Sub AddNotSortableColumn(
            grid As DataGridView,
            col As DataGridViewColumn,
            Optional kind As VistaColumnKind = VistaColumnKind.CriticalData)

            If grid Is Nothing Then Throw New ArgumentNullException(NameOf(grid))
            If col Is Nothing Then Throw New ArgumentNullException(NameOf(col))
            col.SortMode = DataGridViewColumnSortMode.NotSortable
            col.Tag = kind
            grid.Columns.Add(col)
        End Sub

        <Extension()>
        Public Sub ApplyCurrencyColumn(col As DataGridViewColumn)
            If col Is Nothing Then Throw New ArgumentNullException(NameOf(col))
            col.Tag = VistaColumnKind.CriticalData
            col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
            col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight
            col.DefaultCellStyle.Format = "₱#,##0.00"
        End Sub

        <Extension()>
        Public Sub ApplyStatusCellStyle(cell As DataGridViewCell, tone As VistaStatusTone)
            If cell Is Nothing Then Throw New ArgumentNullException(NameOf(cell))

            Dim bg As Color
            Dim fg As Color
            Select Case tone
                Case VistaStatusTone.Success
                    bg = UiThemePalette.SuccessBg
                    fg = UiThemePalette.SuccessText
                Case VistaStatusTone.Warning
                    bg = UiThemePalette.WarningBg
                    fg = UiThemePalette.WarningText
                Case VistaStatusTone.Danger
                    bg = UiThemePalette.DangerBg
                    fg = UiThemePalette.DangerText
                Case Else
                    bg = UiThemePalette.InfoBg
                    fg = UiThemePalette.InfoText
            End Select

            cell.Style.BackColor = bg
            cell.Style.ForeColor = fg
            cell.Style.SelectionBackColor = bg
            cell.Style.SelectionForeColor = fg
            cell.Style.Font = UiThemePalette.HeaderFont
        End Sub
    End Module
End Namespace
