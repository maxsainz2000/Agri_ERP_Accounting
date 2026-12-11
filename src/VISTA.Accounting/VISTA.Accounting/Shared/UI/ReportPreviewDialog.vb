Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.Drawing.Printing
Imports System.IO
Imports System.Windows.Forms
Imports VISTA.Shared.Exporting

Namespace Global.VISTA.Shared.UI
    ''' <summary>
    ''' Code-only A4 PDF preview, print, and save dialog shared across all VISTA executables.
    ''' </summary>
    Public Class ReportPreviewDialog
        Inherits Form

        Private ReadOnly pnlToolbar As Panel
        Private ReadOnly tlpToolbar As TableLayoutPanel
        Private ReadOnly lblTitle As Label
        Private ReadOnly flpNav As FlowLayoutPanel
        Private ReadOnly btnPrev As Button
        Private ReadOnly lblPageInfo As Label
        Private ReadOnly btnNext As Button
        Private ReadOnly flpActions As FlowLayoutPanel
        Private ReadOnly btnPrint As Button
        Private ReadOnly btnSavePdf As Button
        Private ReadOnly btnClose As Button
        Private ReadOnly pnlScroll As Panel
        Private ReadOnly picPage As PictureBox

        Private ReadOnly _result As ReportPdfResult
        Private ReadOnly _pages As New List(Of Bitmap)()
        Private _currentIndex As Integer = 0
        Private _printIndex As Integer = 0

        Public Sub New(result As ReportPdfResult)
            pnlToolbar = New Panel()
            tlpToolbar = New TableLayoutPanel()
            lblTitle = New Label()
            flpNav = New FlowLayoutPanel()
            btnPrev = New Button()
            lblPageInfo = New Label()
            btnNext = New Button()
            flpActions = New FlowLayoutPanel()
            btnPrint = New Button()
            btnSavePdf = New Button()
            btnClose = New Button()
            pnlScroll = New Panel()
            picPage = New PictureBox()

            InitializeLayout()

            _result = If(result, New ReportPdfResult())
            ApplyTheme()
            LoadPages()
            RenderCurrentPage()
        End Sub

        Private Sub InitializeLayout()
            pnlToolbar.SuspendLayout()
            tlpToolbar.SuspendLayout()
            flpNav.SuspendLayout()
            flpActions.SuspendLayout()
            pnlScroll.SuspendLayout()
            CType(picPage, System.ComponentModel.ISupportInitialize).BeginInit()
            SuspendLayout()

            pnlToolbar.Dock = DockStyle.Top
            pnlToolbar.Name = "pnlToolbar"
            pnlToolbar.Size = New Size(880, 52)
            pnlToolbar.Controls.Add(tlpToolbar)

            tlpToolbar.ColumnCount = 3
            tlpToolbar.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            tlpToolbar.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
            tlpToolbar.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
            tlpToolbar.Dock = DockStyle.Fill
            tlpToolbar.Name = "tlpToolbar"
            tlpToolbar.Padding = New Padding(14, 8, 14, 8)
            tlpToolbar.RowCount = 1
            tlpToolbar.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
            tlpToolbar.Controls.Add(lblTitle, 0, 0)
            tlpToolbar.Controls.Add(flpNav, 1, 0)
            tlpToolbar.Controls.Add(flpActions, 2, 0)

            lblTitle.Anchor = AnchorStyles.Left
            lblTitle.AutoSize = True
            lblTitle.Name = "lblTitle"
            lblTitle.Text = "Report PDF Preview"

            flpNav.Anchor = AnchorStyles.None
            flpNav.AutoSize = True
            flpNav.AutoSizeMode = AutoSizeMode.GrowAndShrink
            flpNav.FlowDirection = FlowDirection.LeftToRight
            flpNav.Margin = New Padding(8, 0, 16, 0)
            flpNav.Name = "flpNav"
            flpNav.WrapContents = False
            flpNav.Controls.Add(btnPrev)
            flpNav.Controls.Add(lblPageInfo)
            flpNav.Controls.Add(btnNext)

            btnPrev.AutoSize = True
            btnPrev.Margin = New Padding(0, 0, 6, 0)
            btnPrev.Name = "btnPrev"
            btnPrev.Text = "< Prev"
            AddHandler btnPrev.Click, AddressOf OnPrevClick

            lblPageInfo.Anchor = AnchorStyles.Left
            lblPageInfo.AutoSize = True
            lblPageInfo.Margin = New Padding(4, 6, 10, 6)
            lblPageInfo.Name = "lblPageInfo"
            lblPageInfo.Text = "Page 1 of 1"

            btnNext.AutoSize = True
            btnNext.Margin = New Padding(0)
            btnNext.Name = "btnNext"
            btnNext.Text = "Next >"
            AddHandler btnNext.Click, AddressOf OnNextClick

            flpActions.Anchor = AnchorStyles.Right
            flpActions.AutoSize = True
            flpActions.AutoSizeMode = AutoSizeMode.GrowAndShrink
            flpActions.FlowDirection = FlowDirection.LeftToRight
            flpActions.Margin = New Padding(0)
            flpActions.Name = "flpActions"
            flpActions.WrapContents = False
            flpActions.Controls.Add(btnPrint)
            flpActions.Controls.Add(btnSavePdf)
            flpActions.Controls.Add(btnClose)

            btnPrint.AutoSize = True
            btnPrint.Margin = New Padding(0, 0, 6, 0)
            btnPrint.Name = "btnPrint"
            btnPrint.Text = "Print..."
            AddHandler btnPrint.Click, AddressOf OnPrintClick

            btnSavePdf.AutoSize = True
            btnSavePdf.Margin = New Padding(0, 0, 6, 0)
            btnSavePdf.Name = "btnSavePdf"
            btnSavePdf.Text = "Save PDF..."
            AddHandler btnSavePdf.Click, AddressOf OnSavePdfClick

            btnClose.AutoSize = True
            btnClose.Margin = New Padding(0)
            btnClose.Name = "btnClose"
            btnClose.Text = "Close"
            AddHandler btnClose.Click, AddressOf OnCloseClick

            pnlScroll.AutoScroll = True
            pnlScroll.Dock = DockStyle.Fill
            pnlScroll.Name = "pnlScroll"
            pnlScroll.Padding = New Padding(16)
            pnlScroll.Controls.Add(picPage)

            picPage.Location = New Point(16, 16)
            picPage.Name = "picPage"
            picPage.Size = New Size(780, 500)
            picPage.SizeMode = PictureBoxSizeMode.Zoom

            AutoScaleDimensions = New SizeF(96.0F, 96.0F)
            AutoScaleMode = AutoScaleMode.Dpi
            CancelButton = btnClose
            ClientSize = New Size(880, 600)
            Controls.Add(pnlScroll)
            Controls.Add(pnlToolbar)
            FormBorderStyle = FormBorderStyle.FixedDialog
            MaximizeBox = False
            MinimizeBox = False
            Name = "ReportPreviewDialog"
            StartPosition = FormStartPosition.CenterParent
            Text = "Report Preview"

            pnlToolbar.ResumeLayout(False)
            tlpToolbar.ResumeLayout(False)
            tlpToolbar.PerformLayout()
            flpNav.ResumeLayout(False)
            flpNav.PerformLayout()
            flpActions.ResumeLayout(False)
            flpActions.PerformLayout()
            pnlScroll.ResumeLayout(False)
            CType(picPage, System.ComponentModel.ISupportInitialize).EndInit()
            ResumeLayout(False)
        End Sub

        Private Sub ApplyTheme()
            BackColor = UiThemePalette.Bg
            pnlToolbar.BackColor = UiThemePalette.Surface
            tlpToolbar.BackColor = UiThemePalette.Surface
            pnlScroll.BackColor = UiThemePalette.Bg
            lblTitle.Font = UiThemePalette.SectionHeaderFont
            lblTitle.ForeColor = UiThemePalette.Primary
            lblPageInfo.Font = UiThemePalette.BodyFont
            lblPageInfo.ForeColor = UiThemePalette.Muted
            VistaControlStyling.StyleSecondaryButton(btnPrev, UiDensityProfile.ErpOperational)
            VistaControlStyling.StyleSecondaryButton(btnNext, UiDensityProfile.ErpOperational)
            VistaControlStyling.StyleSecondaryButton(btnPrint, UiDensityProfile.ErpOperational)
            VistaControlStyling.StylePrimaryButton(btnSavePdf, UiDensityProfile.ErpOperational)
            VistaControlStyling.StyleSecondaryButton(btnClose, UiDensityProfile.ErpOperational)
        End Sub

        Private Sub LoadPages()
            If _result.PageImages Is Nothing Then Return
            For Each bytes As Byte() In _result.PageImages
                If bytes Is Nothing OrElse bytes.Length = 0 Then Continue For
                Using ms As New MemoryStream(bytes)
                    Using tmp As New Bitmap(ms)
                        _pages.Add(New Bitmap(tmp))
                    End Using
                End Using
            Next
        End Sub

        Private Sub RenderCurrentPage()
            If _pages.Count = 0 Then
                picPage.Image = Nothing
                lblPageInfo.Text = "Page 0 of 0"
                btnPrev.Enabled = False
                btnNext.Enabled = False
                btnPrint.Enabled = False
                Return
            End If

            _currentIndex = Math.Max(0, Math.Min(_currentIndex, _pages.Count - 1))
            Dim bmp As Bitmap = _pages(_currentIndex)
            Dim maxRenderW As Integer = VistaDpiHelper.ScalePx(780, Me)
            Dim targetW As Integer = Math.Min(maxRenderW, bmp.Width)
            Dim targetH As Integer = CInt(targetW * (bmp.Height / CDbl(Math.Max(1, bmp.Width))))
            picPage.Size = New Size(targetW, targetH)
            picPage.Image = bmp
            lblPageInfo.Text = $"Page {_currentIndex + 1} of {_pages.Count}"
            btnPrev.Enabled = _currentIndex > 0
            btnNext.Enabled = _currentIndex < (_pages.Count - 1)
            btnPrint.Enabled = True
        End Sub

        Private Sub OnPrevClick(sender As Object, e As EventArgs)
            If _currentIndex > 0 Then
                _currentIndex -= 1
                RenderCurrentPage()
            End If
        End Sub

        Private Sub OnNextClick(sender As Object, e As EventArgs)
            If _currentIndex < _pages.Count - 1 Then
                _currentIndex += 1
                RenderCurrentPage()
            End If
        End Sub

        Private Sub OnSavePdfClick(sender As Object, e As EventArgs)
            If _result.PdfBytes Is Nothing OrElse _result.PdfBytes.Length = 0 Then Return
            Using sfd As New SaveFileDialog()
                sfd.Filter = "PDF Documents (*.pdf)|*.pdf"
                sfd.FileName = If(String.IsNullOrWhiteSpace(_result.SuggestedFileName), "VISTA_Report.pdf", _result.SuggestedFileName)
                If sfd.ShowDialog(Me) = DialogResult.OK Then
                    File.WriteAllBytes(sfd.FileName, _result.PdfBytes)
                    MessageBox.Show(Me, $"Saved PDF to {sfd.FileName}.", "Export PDF", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End Using
        End Sub

        Private Sub OnPrintClick(sender As Object, e As EventArgs)
            If _pages.Count = 0 Then Return
            _printIndex = 0
            Using pd As New PrintDocument()
                pd.DocumentName = If(String.IsNullOrWhiteSpace(_result.SuggestedFileName), "VISTA Report", _result.SuggestedFileName)
                AddHandler pd.PrintPage,
                    Sub(s, ev)
                        If _printIndex < _pages.Count Then
                            Dim img As Bitmap = _pages(_printIndex)
                            ev.Graphics.DrawImage(img, ev.MarginBounds)
                            _printIndex += 1
                            ev.HasMorePages = (_printIndex < _pages.Count)
                        Else
                            ev.HasMorePages = False
                        End If
                    End Sub
                Using dlg As New PrintDialog()
                    dlg.Document = pd
                    If dlg.ShowDialog(Me) = DialogResult.OK Then
                        pd.Print()
                    End If
                End Using
            End Using
        End Sub

        Private Sub OnCloseClick(sender As Object, e As EventArgs)
            Close()
        End Sub

        Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
            picPage.Image = Nothing
            For Each bmp As Bitmap In _pages
                bmp.Dispose()
            Next
            _pages.Clear()
            MyBase.OnFormClosed(e)
        End Sub
    End Class
End Namespace
