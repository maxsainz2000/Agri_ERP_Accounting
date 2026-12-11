Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Windows.Forms

Namespace Global.VISTA.Shared.UI
    ''' <summary>
    ''' Shared Fluent Light WinForms control stylers, card factories, and managed POS focus tinting.
    ''' </summary>
    Public Module VistaControlStyling
        Public Sub StylePrimaryButton(btn As Button, Optional profile As UiDensityProfile = UiDensityProfile.ErpOperational)
            If btn Is Nothing Then Throw New ArgumentNullException(NameOf(btn))
            btn.FlatStyle = FlatStyle.Flat
            btn.FlatAppearance.BorderSize = 0
            btn.FlatAppearance.MouseOverBackColor = UiThemePalette.PrimaryHover
            btn.FlatAppearance.MouseDownBackColor = UiThemePalette.PrimaryHover
            btn.Font = UiThemePalette.HeaderFont
            btn.UseMnemonic = False
            btn.AutoEllipsis = False
            btn.Cursor = Cursors.Hand
            Dim padX As Integer = VistaDpiHelper.ScalePx(14, btn)
            btn.Padding = New Padding(padX, 0, padX, 0)
            Dim targetHeight As Integer = If(profile = UiDensityProfile.PosCounter, 44, 32)
            btn.Height = Math.Max(btn.Height, VistaDpiHelper.ScalePx(targetHeight, btn))
            ApplyPrimaryEnabledColors(btn)
            RemoveHandler btn.EnabledChanged, AddressOf OnPrimaryButtonEnabledChanged
            AddHandler btn.EnabledChanged, AddressOf OnPrimaryButtonEnabledChanged
        End Sub

        Private Sub OnPrimaryButtonEnabledChanged(sender As Object, e As EventArgs)
            Dim btn As Button = TryCast(sender, Button)
            If btn IsNot Nothing AndAlso Not btn.IsDisposed Then
                ApplyPrimaryEnabledColors(btn)
            End If
        End Sub

        Private Sub ApplyPrimaryEnabledColors(btn As Button)
            If btn.Enabled Then
                btn.BackColor = UiThemePalette.Primary
                btn.ForeColor = Color.White
            Else
                btn.BackColor = UiThemePalette.InfoBg
                btn.ForeColor = UiThemePalette.Muted
            End If
        End Sub

        Public Sub StyleSecondaryButton(btn As Button, Optional profile As UiDensityProfile = UiDensityProfile.ErpOperational)
            If btn Is Nothing Then Throw New ArgumentNullException(NameOf(btn))
            btn.BackColor = UiThemePalette.Surface
            btn.ForeColor = UiThemePalette.Text
            btn.FlatStyle = FlatStyle.Flat
            btn.FlatAppearance.BorderSize = 1
            btn.FlatAppearance.BorderColor = UiThemePalette.Border
            btn.FlatAppearance.MouseOverBackColor = UiThemePalette.SurfaceMuted
            btn.FlatAppearance.MouseDownBackColor = UiThemePalette.SelectionTint
            btn.Font = UiThemePalette.HeaderFont
            btn.UseMnemonic = False
            btn.AutoEllipsis = False
            btn.Cursor = Cursors.Hand
            Dim padX As Integer = VistaDpiHelper.ScalePx(14, btn)
            btn.Padding = New Padding(padX, 0, padX, 0)
            Dim targetHeight As Integer = If(profile = UiDensityProfile.PosCounter, 34, 30)
            btn.Height = Math.Max(btn.Height, VistaDpiHelper.ScalePx(targetHeight, btn))
        End Sub

        Public Sub StyleDangerButton(btn As Button, Optional profile As UiDensityProfile = UiDensityProfile.ErpOperational)
            If btn Is Nothing Then Throw New ArgumentNullException(NameOf(btn))
            btn.FlatStyle = FlatStyle.Flat
            btn.FlatAppearance.BorderSize = 1
            btn.FlatAppearance.MouseOverBackColor = UiThemePalette.DangerBg
            btn.Font = UiThemePalette.HeaderFont
            btn.UseMnemonic = False
            btn.AutoEllipsis = False
            btn.Cursor = Cursors.Hand
            Dim padX As Integer = VistaDpiHelper.ScalePx(14, btn)
            btn.Padding = New Padding(padX, 0, padX, 0)
            Dim targetHeight As Integer = If(profile = UiDensityProfile.PosCounter, 34, 30)
            btn.Height = Math.Max(btn.Height, VistaDpiHelper.ScalePx(targetHeight, btn))
            ApplyDangerEnabledColors(btn)
            RemoveHandler btn.EnabledChanged, AddressOf OnDangerButtonEnabledChanged
            AddHandler btn.EnabledChanged, AddressOf OnDangerButtonEnabledChanged
        End Sub

        Private Sub OnDangerButtonEnabledChanged(sender As Object, e As EventArgs)
            Dim btn As Button = TryCast(sender, Button)
            If btn IsNot Nothing AndAlso Not btn.IsDisposed Then
                ApplyDangerEnabledColors(btn)
            End If
        End Sub

        Private Sub ApplyDangerEnabledColors(btn As Button)
            If btn.Enabled Then
                btn.BackColor = UiThemePalette.DangerBg
                btn.ForeColor = UiThemePalette.DangerText
                btn.FlatAppearance.BorderColor = UiThemePalette.Danger
            Else
                btn.BackColor = UiThemePalette.InfoBg
                btn.ForeColor = UiThemePalette.Muted
                btn.FlatAppearance.BorderColor = UiThemePalette.Border
            End If
        End Sub

        Public Sub StyleNavButton(btn As Button, isActive As Boolean)
            If btn Is Nothing Then Throw New ArgumentNullException(NameOf(btn))
            btn.FlatStyle = FlatStyle.Flat
            btn.FlatAppearance.BorderSize = 0
            btn.FlatAppearance.MouseOverBackColor = If(isActive, UiThemePalette.PrimaryHover, UiThemePalette.SelectionTint)
            btn.UseMnemonic = False
            btn.AutoEllipsis = False
            btn.TextAlign = ContentAlignment.MiddleLeft
            btn.Cursor = Cursors.Hand
            If isActive Then
                btn.BackColor = UiThemePalette.Primary
                btn.ForeColor = Color.White
                btn.Font = UiThemePalette.HeaderFont
            Else
                btn.BackColor = UiThemePalette.Surface
                btn.ForeColor = UiThemePalette.Text
                btn.Font = UiThemePalette.BodyFont
            End If
        End Sub

        Public Function CreateSidebarNavFlow(hostPanel As Panel) As FlowLayoutPanel
            If hostPanel Is Nothing Then Throw New ArgumentNullException(NameOf(hostPanel))
            Dim flow As New FlowLayoutPanel() With {
                .Name = "flpSidebarNav",
                .FlowDirection = FlowDirection.TopDown,
                .WrapContents = False,
                .Dock = DockStyle.Fill,
                .AutoScroll = True,
                .BackColor = UiThemePalette.Surface,
                .Padding = New Padding(VistaDpiHelper.ScalePx(6, hostPanel))
            }
            hostPanel.Controls.Add(flow)
            Return flow
        End Function

        Public Function CreateMetricCard(
            namePrefix As String,
            title As String,
            valueText As String,
            Optional subtitle As String = "",
            Optional accentColor As Color? = Nothing) As VistaCardPanel

            Dim prefix As String = If(String.IsNullOrWhiteSpace(namePrefix), "metric", namePrefix.Trim())
            Dim card As New VistaCardPanel() With {
                .Name = $"{prefix}Card",
                .AccentColor = accentColor,
                .Dock = DockStyle.Fill
            }

            Dim hasSub As Boolean = Not String.IsNullOrWhiteSpace(subtitle)
            Dim layout As New TableLayoutPanel() With {
                .Name = $"{prefix}Layout",
                .Dock = DockStyle.Fill,
                .ColumnCount = 1,
                .RowCount = If(hasSub, 3, 2),
                .BackColor = UiThemePalette.Surface
            }
            layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
            layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
            If hasSub Then
                layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
            End If

            Dim lblTitle As New Label() With {
                .Name = $"{prefix}Title",
                .Text = If(title, String.Empty),
                .AutoSize = True,
                .Font = UiThemePalette.CaptionFont,
                .ForeColor = UiThemePalette.Muted,
                .Margin = New Padding(0, 0, 0, 2)
            }

            Dim lblValue As New Label() With {
                .Name = $"{prefix}Value",
                .Text = If(valueText, String.Empty),
                .AutoSize = True,
                .Font = UiThemePalette.KpiValueFont,
                .ForeColor = UiThemePalette.Text,
                .Margin = New Padding(0, 0, 0, 2)
            }

            layout.Controls.Add(lblTitle, 0, 0)
            layout.Controls.Add(lblValue, 0, 1)

            If hasSub Then
                Dim lblSub As New Label() With {
                    .Name = $"{prefix}Subtitle",
                    .Text = subtitle,
                    .AutoSize = True,
                    .Font = UiThemePalette.CaptionFont,
                    .ForeColor = UiThemePalette.Muted,
                    .Margin = New Padding(0)
                }
                layout.Controls.Add(lblSub, 0, 2)
            End If

            card.Controls.Add(layout)
            Return card
        End Function

        Public Sub StyleReadOnlyBanner(pnl As Panel, lbl As Label)
            If pnl Is Nothing Then Throw New ArgumentNullException(NameOf(pnl))
            If lbl Is Nothing Then Throw New ArgumentNullException(NameOf(lbl))
            pnl.BackColor = UiThemePalette.ReadOnlyBannerBg
            lbl.ForeColor = UiThemePalette.ReadOnlyBannerText
            lbl.Font = UiThemePalette.HeaderFont
        End Sub

        Public Sub AttachPosFocusTint(ctrl As Control)
            If ctrl Is Nothing Then Throw New ArgumentNullException(NameOf(ctrl))
            AddHandler ctrl.Enter, Sub()
                                       If Not ctrl.IsDisposed AndAlso ctrl.Enabled Then
                                           ctrl.BackColor = UiThemePalette.SelectionTint
                                       End If
                                   End Sub
            AddHandler ctrl.Leave, Sub()
                                       If Not ctrl.IsDisposed Then
                                           ctrl.BackColor = UiThemePalette.Surface
                                       End If
                                   End Sub
        End Sub
    End Module

    ''' <summary>
    ''' Always-compiled preview context suppressing blocking MessageBox popups during automated preview runs.
    ''' </summary>
    Public NotInheritable Class UiPreviewContext
        Private Shared ReadOnly SyncRoot As New Object()
        Private Shared ReadOnly SuppressedMessages As New List(Of String)()
        Private Shared _isPreviewMode As Boolean

        Private Sub New()
        End Sub

        Public Shared Property IsPreviewMode As Boolean
            Get
                SyncLock SyncRoot
                    Return _isPreviewMode
                End SyncLock
            End Get
            Set(value As Boolean)
                SyncLock SyncRoot
                    _isPreviewMode = value
                End SyncLock
            End Set
        End Property

        Public Shared Sub ShowWarning(owner As IWin32Window, message As String, caption As String)
            If IsPreviewMode Then
                SyncLock SyncRoot
                    SuppressedMessages.Add($"{caption}: {message}")
                End SyncLock
                Console.Error.WriteLine($"PREVIEW WARNING ({caption}): {message}")
                Return
            End If

            MessageBox.Show(owner, message, caption, MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Sub

        Public Shared Function ConsumeSuppressedMessageBoxes() As IReadOnlyList(Of String)
            SyncLock SyncRoot
                If SuppressedMessages.Count = 0 Then
                    Return Array.Empty(Of String)()
                End If
                Dim copy As String() = SuppressedMessages.ToArray()
                SuppressedMessages.Clear()
                Return copy
            End SyncLock
        End Function
    End Class
End Namespace
