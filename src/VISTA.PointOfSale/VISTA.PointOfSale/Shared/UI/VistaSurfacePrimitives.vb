Option Strict On
Option Explicit On
Option Compare Binary

Imports System.ComponentModel
Imports System.Drawing
Imports System.Windows.Forms

Namespace Global.VISTA.Shared.UI
    ''' <summary>
    ''' Elevated surface card with 1px Fluent border, optional 3px semantic left stripe, and DPI-scaled padding.
    ''' </summary>
    Public Class VistaCardPanel
        Inherits Panel

        Private _accentColor As Color?
        Private _cardPaddingLogical As Integer = 14

        Public Sub New()
            DoubleBuffered = True
            ResizeRedraw = True
            BackColor = UiThemePalette.Surface
            BorderStyle = BorderStyle.None
            ApplyScaledPadding()
        End Sub

        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property AccentColor As Color?
            Get
                Return _accentColor
            End Get
            Set(value As Color?)
                _accentColor = value
                ApplyScaledPadding()
                Invalidate()
            End Set
        End Property

        <DefaultValue(14)>
        Public Property CardPaddingLogical As Integer
            Get
                Return _cardPaddingLogical
            End Get
            Set(value As Integer)
                _cardPaddingLogical = Math.Max(0, value)
                ApplyScaledPadding()
            End Set
        End Property

        Protected Overrides Sub OnDpiChangedAfterParent(e As EventArgs)
            MyBase.OnDpiChangedAfterParent(e)
            ApplyScaledPadding()
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            If Width <= 1 OrElse Height <= 1 Then Return

            Dim g As Graphics = e.Graphics
            Using borderPen As New Pen(UiThemePalette.Border, 1.0F)
                g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1)
            End Using

            If _accentColor.HasValue Then
                Dim stripeW As Integer = VistaDpiHelper.ScalePx(3, Me)
                Using stripeBrush As New SolidBrush(_accentColor.Value)
                    g.FillRectangle(stripeBrush, 1, 1, stripeW, Math.Max(1, Height - 2))
                End Using
            End If
        End Sub

        Private Sub ApplyScaledPadding()
            Dim pad As Integer = VistaDpiHelper.ScalePx(_cardPaddingLogical, Me)
            Dim leftPad As Integer = If(_accentColor.HasValue, pad + VistaDpiHelper.ScalePx(3, Me), pad)
            Padding = New Padding(leftPad, pad, pad, pad)
        End Sub
    End Class

    ''' <summary>
    ''' Visual state rendered by <see cref="VistaStateOverlay"/>.
    ''' </summary>
    Public Enum VistaOverlayKind
        Hidden = 0
        Empty = 1
        [Error] = 2
        Loading = 3
    End Enum

    ''' <summary>
    ''' Shared inline overlay for empty, error, and loading states with plain-English guidance and recovery action.
    ''' </summary>
    Public Class VistaStateOverlay
        Inherits Panel

        Private ReadOnly _layout As TableLayoutPanel
        Private ReadOnly _lblTitle As Label
        Private ReadOnly _lblDetail As Label
        Private ReadOnly _btnAction As Button
        Private _currentKind As VistaOverlayKind = VistaOverlayKind.Hidden
        Private _onAction As Action

        Public Sub New()
            DoubleBuffered = True
            ResizeRedraw = True
            Dock = DockStyle.Fill
            BackColor = UiThemePalette.Surface
            Visible = False

            _layout = New TableLayoutPanel() With {
                .Name = "tlpStateOverlay",
                .Dock = DockStyle.Fill,
                .ColumnCount = 1,
                .RowCount = 5,
                .BackColor = UiThemePalette.Surface
            }
            _layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            _layout.RowStyles.Add(New RowStyle(SizeType.Percent, 50.0F))
            _layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
            _layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
            _layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
            _layout.RowStyles.Add(New RowStyle(SizeType.Percent, 50.0F))

            _lblTitle = New Label() With {
                .Name = "lblOverlayTitle",
                .AutoSize = True,
                .Font = UiThemePalette.SectionHeaderFont,
                .ForeColor = UiThemePalette.Text,
                .TextAlign = ContentAlignment.MiddleCenter,
                .Anchor = AnchorStyles.None,
                .Margin = New Padding(12, 4, 12, 4)
            }

            _lblDetail = New Label() With {
                .Name = "lblOverlayDetail",
                .AutoSize = True,
                .MaximumSize = New Size(460, 0),
                .Font = UiThemePalette.BodyFont,
                .ForeColor = UiThemePalette.Muted,
                .TextAlign = ContentAlignment.MiddleCenter,
                .Anchor = AnchorStyles.None,
                .Margin = New Padding(12, 2, 12, 10)
            }

            _btnAction = New Button() With {
                .Name = "btnOverlayAction",
                .AutoSize = True,
                .Anchor = AnchorStyles.None,
                .Visible = False,
                .Margin = New Padding(12, 4, 12, 4)
            }
            VistaControlStyling.StyleSecondaryButton(_btnAction, UiDensityProfile.ErpOperational)
            AddHandler _btnAction.Click, Sub() _onAction?.Invoke()

            _layout.Controls.Add(_lblTitle, 0, 1)
            _layout.Controls.Add(_lblDetail, 0, 2)
            _layout.Controls.Add(_btnAction, 0, 3)
            Controls.Add(_layout)
        End Sub

        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public ReadOnly Property CurrentKind As VistaOverlayKind
            Get
                Return _currentKind
            End Get
        End Property

        Public Sub ShowEmpty(title As String, detail As String, Optional actionText As String = Nothing, Optional onAction As Action = Nothing)
            ConfigureState(VistaOverlayKind.Empty, UiThemePalette.Text, title, detail, actionText, onAction, False)
        End Sub

        Public Sub ShowError(title As String, detail As String, Optional actionText As String = Nothing, Optional onAction As Action = Nothing)
            ConfigureState(VistaOverlayKind.Error, UiThemePalette.DangerText, title, detail, actionText, onAction, True)
        End Sub

        Public Sub ShowLoading(message As String)
            ConfigureState(VistaOverlayKind.Loading, UiThemePalette.Muted, If(String.IsNullOrWhiteSpace(message), "Loading...", message), String.Empty, Nothing, Nothing, False)
        End Sub

        Public Sub HideOverlay()
            _currentKind = VistaOverlayKind.Hidden
            _onAction = Nothing
            Visible = False
        End Sub

        Private Sub ConfigureState(
            kind As VistaOverlayKind,
            titleColor As Color,
            title As String,
            detail As String,
            actionText As String,
            onAction As Action,
            primaryAction As Boolean)

            _currentKind = kind
            _lblTitle.ForeColor = titleColor
            _lblTitle.Text = If(title, String.Empty)
            _lblDetail.Text = If(detail, String.Empty)
            _lblDetail.Visible = Not String.IsNullOrWhiteSpace(detail)
            _onAction = onAction

            If Not String.IsNullOrWhiteSpace(actionText) AndAlso onAction IsNot Nothing Then
                _btnAction.Text = actionText
                If primaryAction Then
                    VistaControlStyling.StylePrimaryButton(_btnAction, UiDensityProfile.ErpOperational)
                Else
                    VistaControlStyling.StyleSecondaryButton(_btnAction, UiDensityProfile.ErpOperational)
                End If
                _btnAction.Visible = True
            Else
                _btnAction.Visible = False
            End If

            Visible = True
            BringToFront()
        End Sub
    End Class
End Namespace
