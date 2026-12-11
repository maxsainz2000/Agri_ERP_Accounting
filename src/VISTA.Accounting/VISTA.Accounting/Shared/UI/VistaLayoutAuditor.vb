Option Strict On
Option Explicit On
Option Compare Binary

#If DEBUG Then
Imports System.Drawing
Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Text.Json
Imports System.Text.Json.Serialization
Imports System.Windows.Forms
Imports VISTA.Shared.Data
Imports VISTA.Shared.Security

Namespace Global.VISTA.Shared.UI
    ''' <summary>
    ''' Layer-1 layout audit strictness profile.
    ''' </summary>
    Public Enum AuditProfile
        Baseline = 0
        [Strict] = 1
    End Enum

    ''' <summary>
    ''' Target classification for Layer-1 batch preview capture and auditing.
    ''' </summary>
    Public Enum PreviewKind
        Screen = 0
        Dialog = 1
        State = 2
    End Enum

    Public NotInheritable Class PreviewBatchManifest
        Public Property ModuleName As String = String.Empty
        Public Property AuditProfile As AuditProfile = AuditProfile.Baseline
        Public Property ReportOutputPath As String = String.Empty
        Public Property Entries As List(Of PreviewBatchEntry) = New List(Of PreviewBatchEntry)()
    End Class

    Public NotInheritable Class PreviewBatchEntry
        Public Property Key As String = String.Empty
        Public Property Kind As PreviewKind = PreviewKind.Screen
        Public Property State As String = "populated"
        Public Property Width As Integer = 1280
        Public Property Height As Integer = 720
        Public Property OutputPath As String = String.Empty
        Public Property DensityProfile As String = "ErpOperational"
        Public Property UserJob As String = String.Empty
    End Class

    Public NotInheritable Class AuditReportDto
        Public Property GeneratedAtUtc As DateTime
        Public Property Results As List(Of AuditTargetResult) = New List(Of AuditTargetResult)()
    End Class

    Public NotInheritable Class AuditTargetResult
        Public Property [Module] As String = String.Empty
        Public Property Screen As String = String.Empty
        Public Property Kind As PreviewKind = PreviewKind.Screen
        Public Property State As String = "populated"
        Public Property Resolution As String = String.Empty
        Public Property DensityProfile As String = String.Empty
        Public Property UserJob As String = String.Empty
        Public Property Passed As Boolean
        Public Property OutputPath As String = String.Empty
        Public Property Violations As List(Of AuditViolation) = New List(Of AuditViolation)()
        Public Property StrictTelemetryViolations As List(Of AuditViolation) = New List(Of AuditViolation)()
    End Class

    Public NotInheritable Class AuditViolation
        Public Property RuleId As String = String.Empty
        Public Property Severity As String = String.Empty
        Public Property ControlPath As String = String.Empty
        Public Property ControlType As String = String.Empty
        Public Property Text As String = String.Empty
        Public Property Measured As String = String.Empty
        Public Property Limit As String = String.Empty
        Public Property Bounds As String = String.Empty
    End Class

    ''' <summary>
    ''' Canonical Layer-1 deterministic WinForms layout auditor and single-process batch preview runner.
    ''' </summary>
    Public NotInheritable Class VistaLayoutAuditor
        Private Shared ReadOnly BaselineRuleIds As HashSet(Of String) = New HashSet(Of String)(StringComparer.Ordinal) From {
            "GRID_HSCROLL",
            "GRID_COL_HIDDEN",
            "SIBLING_OVERLAP",
            "LABEL_WIDTH_CLIP"
        }

        Private Shared ReadOnly CompositeLeafControlTypes As HashSet(Of String) = New HashSet(Of String)(StringComparer.Ordinal) From {
            "DataGridView",
            "NumericUpDown",
            "DomainUpDown",
            "DateTimePicker",
            "TrackBar",
            "ToolStrip",
            "StatusStrip",
            "MenuStrip"
        }

        Private Shared ReadOnly JsonOptions As JsonSerializerOptions = CreateJsonOptions()

        Private Sub New()
        End Sub

        Private Shared Function CreateJsonOptions() As JsonSerializerOptions
            Dim opts As New JsonSerializerOptions() With {
                .PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                .PropertyNameCaseInsensitive = True,
                .WriteIndented = True
            }
            opts.Converters.Add(New JsonStringEnumConverter())
            Return opts
        End Function

        Public Shared Function RunBatch(
            manifestPath As String,
            factory As Func(Of PreviewBatchEntry, Form),
            Optional awaitLoad As Action(Of Form) = Nothing) As Integer

            If String.IsNullOrWhiteSpace(manifestPath) Then Throw New ArgumentException("Manifest path is required.", NameOf(manifestPath))
            If factory Is Nothing Then Throw New ArgumentNullException(NameOf(factory))

            Dim manifestJson As String = File.ReadAllText(manifestPath)
            Dim manifest As PreviewBatchManifest = JsonSerializer.Deserialize(Of PreviewBatchManifest)(manifestJson, JsonOptions)
            If manifest Is Nothing Then Throw New InvalidOperationException("Failed to deserialize preview batch manifest.")

            Dim report As New AuditReportDto() With {
                .GeneratedAtUtc = New DateTime(2026, 12, 2, 6, 0, 0, DateTimeKind.Utc)
            }
            Dim allPassed As Boolean = True

            Try
                ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 12, 2, 6, 0, 0, DateTimeKind.Utc))
                UiPreviewContext.IsPreviewMode = True

                For Each entry As PreviewBatchEntry In manifest.Entries
                    SessionContext.ClearSession()
                    UiPreviewContext.ConsumeSuppressedMessageBoxes()

                    Dim targetResult As New AuditTargetResult() With {
                        .[Module] = manifest.ModuleName,
                        .Screen = entry.Key,
                        .Kind = entry.Kind,
                        .State = entry.State,
                        .DensityProfile = entry.DensityProfile,
                        .UserJob = entry.UserJob,
                        .OutputPath = entry.OutputPath
                    }

                    Try
                        Using form As Form = factory.Invoke(entry)
                            Dim isDialog As Boolean = (entry.Kind = PreviewKind.Dialog) OrElse (entry.Width <= 0 OrElse entry.Height <= 0)
                            Dim targetClientSize As Size = If(isDialog, form.ClientSize, New Size(entry.Width, entry.Height))

                            form.FormBorderStyle = FormBorderStyle.None
                            form.StartPosition = FormStartPosition.Manual
                            form.ShowInTaskbar = False
                            form.MinimumSize = Size.Empty
                            form.MaximumSize = Size.Empty
                            form.Location = New Point(-10000, -10000)
                            form.CreateControl()

                            Using unclamper As New PreviewTrackSizeUnclamper(form, targetClientSize.Width, targetClientSize.Height)
                                If isDialog Then
                                    form.ClientSize = targetClientSize
                                Else
                                    form.Size = targetClientSize
                                End If

                                form.Show()

                                If isDialog Then
                                    form.ClientSize = targetClientSize
                                Else
                                    form.Size = targetClientSize
                                End If

                                awaitLoad?.Invoke(form)
                                ApplyLayoutRecursive(form)
                                Application.DoEvents()

                                Dim captureSize As Size = form.ClientSize
                                targetResult.Resolution = If(entry.Kind = PreviewKind.Dialog, $"natural({captureSize.Width}x{captureSize.Height})", $"{captureSize.Width}x{captureSize.Height}")

                                Dim allFindings As List(Of AuditViolation) = ValidateFormLayout(form, AuditProfile.Strict, entry.Kind)
                                For Each v As AuditViolation In allFindings
                                    If manifest.AuditProfile = AuditProfile.Strict OrElse BaselineRuleIds.Contains(v.RuleId) Then
                                        targetResult.Violations.Add(v)
                                    Else
                                        targetResult.StrictTelemetryViolations.Add(v)
                                    End If
                                Next

                                targetResult.Passed = (targetResult.Violations.Count = 0)
                                If Not targetResult.Passed Then
                                    allPassed = False
                                    For Each err As AuditViolation In targetResult.Violations
                                        Console.Error.WriteLine($"PREVIEW ASSERTION FAILED ({manifest.ModuleName} {entry.Key} {targetResult.Resolution}): [{err.RuleId}] {err.ControlPath} ({err.Measured} vs {err.Limit})")
                                    Next
                                End If

                                Dim outDir As String = Path.GetDirectoryName(entry.OutputPath)
                                If Not String.IsNullOrWhiteSpace(outDir) AndAlso Not Directory.Exists(outDir) Then
                                    Directory.CreateDirectory(outDir)
                                End If

                                Using bmp As New Bitmap(Math.Max(1, captureSize.Width), Math.Max(1, captureSize.Height))
                                    form.DrawToBitmap(bmp, New Rectangle(0, 0, bmp.Width, bmp.Height))
                                    bmp.Save(entry.OutputPath, System.Drawing.Imaging.ImageFormat.Png)
                                End Using
                            End Using
                        End Using
                    Catch ex As Exception
                        allPassed = False
                        targetResult.Passed = False
                        targetResult.Violations.Add(New AuditViolation() With {
                            .RuleId = "PREVIEW_EXCEPTION",
                            .Severity = "Baseline",
                            .ControlPath = entry.Key,
                            .ControlType = "Form",
                            .Text = ex.Message
                        })
                        Console.Error.WriteLine($"PREVIEW ERROR ({manifest.ModuleName} {entry.Key}): {ex}")
                    End Try

                    report.Results.Add(targetResult)
                Next
            Finally
                ManilaBusinessClock.ResetClock()
                UiPreviewContext.IsPreviewMode = False
                UiPreviewContext.ConsumeSuppressedMessageBoxes()
                SessionContext.ClearSession()
            End Try

            If Not String.IsNullOrWhiteSpace(manifest.ReportOutputPath) Then
                Dim reportDir As String = Path.GetDirectoryName(manifest.ReportOutputPath)
                If Not String.IsNullOrWhiteSpace(reportDir) AndAlso Not Directory.Exists(reportDir) Then
                    Directory.CreateDirectory(reportDir)
                End If
                File.WriteAllText(manifest.ReportOutputPath, JsonSerializer.Serialize(report, JsonOptions))
            End If

            Return If(allPassed, 0, 1)
        End Function

        Public Shared Function ValidateFormLayout(root As Control, profile As AuditProfile, kind As PreviewKind) As List(Of AuditViolation)
            If root Is Nothing Then Throw New ArgumentNullException(NameOf(root))
            Dim violations As New List(Of AuditViolation)()

            If profile = AuditProfile.Strict Then
                If kind = PreviewKind.Dialog Then
                    If root.ClientSize.Width > 960 OrElse root.ClientSize.Height > 640 Then
                        violations.Add(CreateViolation(
                            "DIALOG_SIZE_BUDGET",
                            "Strict",
                            GetControlPath(root),
                            root,
                            $"{root.ClientSize.Width}x{root.ClientSize.Height}",
                            "<= 960x640"))
                    End If
                End If

                CheckDpiAutoScale(root, violations)

                Dim rootScroll As ScrollableControl = TryCast(root, ScrollableControl)
                If rootScroll IsNot Nothing AndAlso Not (TypeOf root Is DataGridView) Then
                    If rootScroll.HorizontalScroll.Visible OrElse rootScroll.DisplayRectangle.Width > rootScroll.ClientSize.Width Then
                        violations.Add(CreateViolation(
                            "CONTAINER_HSCROLL",
                            "Strict",
                            GetControlPath(root),
                            root,
                            $"{rootScroll.DisplayRectangle.Width}",
                            $"<= {rootScroll.ClientSize.Width}"))
                    End If
                End If

                Dim suppressed As IReadOnlyList(Of String) = UiPreviewContext.ConsumeSuppressedMessageBoxes()
                For Each msg As String In suppressed
                    violations.Add(New AuditViolation() With {
                        .RuleId = "PREVIEW_MESSAGEBOX_TRAP",
                        .Severity = "Strict",
                        .ControlPath = GetControlPath(root),
                        .ControlType = root.GetType().Name,
                        .Text = msg,
                        .Measured = "PopupSuppressed",
                        .Limit = "0 popups"
                    })
                Next
            End If

            ValidateControlTree(root, profile, violations)
            Return violations
        End Function

        Private Shared Sub ValidateControlTree(parent As Control, profile As AuditProfile, violations As List(Of AuditViolation))
            Dim nonFillSiblings As New List(Of Control)()

            For Each child As Control In parent.Controls
                If Not child.Visible Then Continue For
                If TypeOf child Is ScrollBar Then Continue For

                Dim path As String = GetControlPath(child)

                If profile = AuditProfile.Strict Then
                    If String.IsNullOrWhiteSpace(child.Name) AndAlso Not IsFrameworkOwnedChild(parent, child) Then
                        violations.Add(CreateViolation("CONTROL_UNNAMED", "Strict", path, child, "(empty)", "non-empty .Name"))
                    End If

                    If TypeOf child Is UserControl Then
                        CheckDpiAutoScale(child, violations)
                    End If

                    Dim parentScroll As ScrollableControl = TryCast(parent, ScrollableControl)
                    Dim allowVerticalOverflow As Boolean = (parentScroll IsNot Nothing AndAlso parentScroll.AutoScroll)
                    If child.Bounds.Right > parent.ClientSize.Width OrElse (Not allowVerticalOverflow AndAlso child.Bounds.Bottom > parent.ClientSize.Height) Then
                        violations.Add(CreateViolation(
                            "CHILD_BOUNDS_OVERFLOW",
                            "Strict",
                            path,
                            child,
                            $"{child.Bounds.Right}x{child.Bounds.Bottom}",
                            $"<= {parent.ClientSize.Width}x{If(allowVerticalOverflow, Integer.MaxValue, parent.ClientSize.Height)}"))
                    End If

                    Dim scrollCtrl As ScrollableControl = TryCast(child, ScrollableControl)
                    If scrollCtrl IsNot Nothing AndAlso Not (TypeOf child Is DataGridView) Then
                        If scrollCtrl.HorizontalScroll.Visible OrElse scrollCtrl.DisplayRectangle.Width > scrollCtrl.ClientSize.Width Then
                            violations.Add(CreateViolation(
                                "CONTAINER_HSCROLL",
                                "Strict",
                                path,
                                child,
                                $"{scrollCtrl.DisplayRectangle.Width}",
                                $"<= {scrollCtrl.ClientSize.Width}"))
                        End If
                    End If
                End If

                Dim grid As DataGridView = TryCast(child, DataGridView)
                If grid IsNot Nothing Then
                    ValidateGrid(grid, path, profile, violations)
                End If

                Dim lbl As Label = TryCast(child, Label)
                If lbl IsNot Nothing Then
                    ValidateLabel(lbl, parent, path, profile, violations)
                End If

                If profile = AuditProfile.Strict Then
                    Dim btn As Button = TryCast(child, Button)
                    If btn IsNot Nothing AndAlso Not String.IsNullOrEmpty(btn.Text) Then
                        Dim sz As Size = TextRenderer.MeasureText(btn.Text, btn.Font, Size.Empty, TextFormatFlags.NoPrefix)
                        If (sz.Width + 12) > btn.ClientSize.Width OrElse sz.Height > btn.ClientSize.Height Then
                            violations.Add(CreateViolation(
                                "BTN_TEXT_CLIP",
                                "Strict",
                                path,
                                btn,
                                $"{sz.Width + 12}x{sz.Height}",
                                $"<= {btn.ClientSize.Width}x{btn.ClientSize.Height}"))
                        End If
                    End If

                    If TypeOf child Is RadioButton OrElse TypeOf child Is CheckBox Then
                        If Not String.IsNullOrEmpty(child.Text) Then
                            Dim sz As Size = TextRenderer.MeasureText(child.Text, child.Font, Size.Empty, TextFormatFlags.NoPrefix)
                            If (sz.Width + 20) > child.ClientSize.Width OrElse sz.Height > child.ClientSize.Height Then
                                violations.Add(CreateViolation(
                                    "RADIO_CHECK_CLIP",
                                    "Strict",
                                    path,
                                    child,
                                    $"{sz.Width + 20}x{sz.Height}",
                                    $"<= {child.ClientSize.Width}x{child.ClientSize.Height}"))
                            End If
                        End If
                    End If

                    Dim tabCtrl As TabControl = TryCast(child, TabControl)
                    If tabCtrl IsNot Nothing Then
                        For i As Integer = 0 To tabCtrl.TabPages.Count - 1
                            Dim tp As TabPage = tabCtrl.TabPages(i)
                            Dim tabRect As Rectangle = tabCtrl.GetTabRect(i)
                            Dim sz As Size = TextRenderer.MeasureText(tp.Text, tabCtrl.Font, Size.Empty, TextFormatFlags.NoPrefix)
                            If sz.Width > Math.Max(0, tabRect.Width - 8) Then
                                violations.Add(CreateViolation(
                                    "TAB_HEADER_CLIP",
                                    "Strict",
                                    $"{path}/{tp.Name}",
                                    tp,
                                    $"{sz.Width}",
                                    $"<= {Math.Max(0, tabRect.Width - 8)}"))
                            End If
                        Next
                    End If

                    Dim strip As StatusStrip = TryCast(child, StatusStrip)
                    If strip IsNot Nothing Then
                        For Each item As ToolStripItem In strip.Items
                            If Not item.Visible Then Continue For
                            If item.Placement = ToolStripItemPlacement.Overflow OrElse item.Bounds.Right > strip.ClientSize.Width Then
                                violations.Add(CreateViolation(
                                    "STATUS_STRIP_OVERFLOW",
                                    "Strict",
                                    $"{path}/{item.Name}",
                                    strip,
                                    $"{item.Bounds.Right} ({item.Placement})",
                                    $"<= {strip.ClientSize.Width}"))
                            End If
                        Next
                    End If
                End If

                If child.Dock = DockStyle.None Then
                    For Each existing As Control In nonFillSiblings
                        If existing.Bounds.IntersectsWith(child.Bounds) Then
                            violations.Add(CreateViolation(
                                "SIBLING_OVERLAP",
                                "Baseline",
                                path,
                                child,
                                $"{existing.Name} overlaps {child.Name}",
                                "non-intersecting"))
                        End If
                    Next
                    nonFillSiblings.Add(child)
                End If

                If Not CompositeLeafControlTypes.Contains(child.GetType().Name) Then
                    ValidateControlTree(child, profile, violations)
                End If
            Next
        End Sub

        Private Shared Sub ValidateGrid(grid As DataGridView, path As String, profile As AuditProfile, violations As List(Of AuditViolation))
            Dim visibleCols As Integer = 0
            Dim headerFont As Font = If(grid.ColumnHeadersDefaultCellStyle.Font, grid.Font)

            For Each col As DataGridViewColumn In grid.Columns
                If Not col.Visible Then Continue For
                visibleCols += 1

                If profile = AuditProfile.Strict Then
                    Dim colFont As Font = If(col.HeaderCell.Style.Font, headerFont)
                    Dim measuredWidth As Integer = TextRenderer.MeasureText(col.HeaderText, colFont, Size.Empty, TextFormatFlags.NoPrefix).Width + 8
                    If measuredWidth > col.Width Then
                        violations.Add(CreateViolation(
                            "GRID_HEADER_CLIP",
                            "Strict",
                            $"{path}[{col.Name}]",
                            grid,
                            $"{measuredWidth}",
                            $"<= {col.Width}",
                            col.HeaderText))
                    End If
                End If
            Next

            For Each sb As Control In grid.Controls
                Dim hsb As HScrollBar = TryCast(sb, HScrollBar)
                If hsb IsNot Nothing AndAlso hsb.Visible Then
                    violations.Add(CreateViolation("GRID_HSCROLL", "Baseline", path, grid, "Visible=True", "Visible=False"))
                End If
            Next

            If visibleCols > 0 AndAlso grid.DisplayedColumnCount(False) < visibleCols Then
                violations.Add(CreateViolation(
                    "GRID_COL_HIDDEN",
                    "Baseline",
                    path,
                    grid,
                    $"{grid.DisplayedColumnCount(False)}/{visibleCols}",
                    $"{visibleCols}/{visibleCols}"))
            End If

            If profile = AuditProfile.Strict Then
                If grid.EnableHeadersVisualStyles OrElse grid.ColumnHeadersDefaultCellStyle.SelectionBackColor <> grid.ColumnHeadersDefaultCellStyle.BackColor Then
                    violations.Add(CreateViolation(
                        "GRID_HEADER_BLEED",
                        "Strict",
                        path,
                        grid,
                        $"VisualStyles={grid.EnableHeadersVisualStyles}, SelBg={grid.ColumnHeadersDefaultCellStyle.SelectionBackColor.ToArgb():X8}",
                        $"VisualStyles=False, SelBg={grid.ColumnHeadersDefaultCellStyle.BackColor.ToArgb():X8}"))
                End If

                Dim defaultCellFont As Font = If(grid.DefaultCellStyle.Font, grid.Font)
                For Each row As DataGridViewRow In grid.Rows
                    If row.IsNewRow OrElse Not row.Visible Then Continue For
                    For Each col As DataGridViewColumn In grid.Columns
                        If Not col.Visible Then Continue For
                        If TypeOf col Is DataGridViewCheckBoxColumn OrElse TypeOf col Is DataGridViewButtonColumn OrElse TypeOf col Is DataGridViewComboBoxColumn Then
                            Continue For
                        End If

                        Dim kind As VistaColumnKind = VistaColumnKind.CriticalData
                        If TypeOf col.Tag Is VistaColumnKind Then
                            kind = DirectCast(col.Tag, VistaColumnKind)
                        End If

                        If kind = VistaColumnKind.EllipsizableText Then
                            If Not grid.ShowCellToolTips Then
                                violations.Add(CreateViolation(
                                    "GRID_CRITICAL_CELL_TRUNCATION",
                                    "Strict",
                                    $"{path}[{col.Name}]",
                                    grid,
                                    "ShowCellToolTips=False",
                                    "ShowCellToolTips=True for EllipsizableText"))
                            End If
                            Continue For
                        End If

                        Dim cell As DataGridViewCell = row.Cells(col.Index)
                        Dim textVal As String = If(cell.FormattedValue?.ToString(), String.Empty)
                        If String.IsNullOrEmpty(textVal) Then Continue For

                        Dim cellFont As Font = If(cell.Style.Font, If(col.DefaultCellStyle.Font, defaultCellFont))
                        Dim cellWidth As Integer = TextRenderer.MeasureText(textVal, cellFont, Size.Empty, TextFormatFlags.NoPrefix).Width + 8
                        If cellWidth > col.Width Then
                            violations.Add(CreateViolation(
                                "GRID_CRITICAL_CELL_TRUNCATION",
                                "Strict",
                                $"{path}[{col.Name},row={row.Index}]",
                                grid,
                                $"{cellWidth}",
                                $"<= {col.Width}",
                                textVal))
                        End If
                    Next
                Next
            End If
        End Sub

        Private Shared Sub ValidateLabel(lbl As Label, parent As Control, path As String, profile As AuditProfile, violations As List(Of AuditViolation))
            If lbl.AutoSize Then
                If lbl.Right > parent.ClientSize.Width Then
                    violations.Add(CreateViolation("LABEL_WIDTH_CLIP", "Baseline", path, lbl, $"{lbl.Right}", $"<= {parent.ClientSize.Width}"))
                End If
            ElseIf lbl.Height < (lbl.Font.Height * 2) Then
                If lbl.PreferredWidth > lbl.Width Then
                    violations.Add(CreateViolation("LABEL_WIDTH_CLIP", "Baseline", path, lbl, $"{lbl.PreferredWidth}", $"<= {lbl.Width}"))
                End If
            Else
                Dim neededHeight As Integer = lbl.GetPreferredSize(New Size(lbl.Width, 0)).Height
                If neededHeight > lbl.Height Then
                    violations.Add(CreateViolation("LABEL_WIDTH_CLIP", "Baseline", path, lbl, $"{neededHeight}", $"<= {lbl.Height}"))
                End If
            End If

            If profile = AuditProfile.Strict AndAlso Not String.IsNullOrEmpty(lbl.Text) Then
                If lbl.Height < (lbl.Font.Height * 2) Then
                    Dim measuredH As Integer = TextRenderer.MeasureText(lbl.Text, lbl.Font).Height
                    If measuredH > lbl.ClientSize.Height Then
                        violations.Add(CreateViolation("LABEL_VERTICAL_CLIP", "Strict", path, lbl, $"{measuredH}", $"<= {lbl.ClientSize.Height}"))
                    End If
                Else
                    Dim neededH As Integer = lbl.GetPreferredSize(New Size(lbl.Width, 0)).Height
                    If neededH > lbl.ClientSize.Height Then
                        violations.Add(CreateViolation("LABEL_VERTICAL_CLIP", "Strict", path, lbl, $"{neededH}", $"<= {lbl.ClientSize.Height}"))
                    End If
                End If
            End If
        End Sub

        Private Shared Sub CheckDpiAutoScale(ctrl As Control, violations As List(Of AuditViolation))
            Dim container As ContainerControl = TryCast(ctrl, ContainerControl)
            If container Is Nothing Then Return
            If Not (TypeOf ctrl Is Form OrElse TypeOf ctrl Is UserControl) Then Return

            Dim dims As SizeF = container.AutoScaleDimensions
            Dim validDims As Boolean = Math.Abs(dims.Width - 96.0F) <= 0.01F AndAlso Math.Abs(dims.Height - 96.0F) <= 0.01F
            If container.AutoScaleMode <> AutoScaleMode.Dpi OrElse Not validDims Then
                violations.Add(CreateViolation(
                    "DPI_AUTOSCALE_MISSING",
                    "Strict",
                    GetControlPath(ctrl),
                    ctrl,
                    $"{container.AutoScaleMode} ({dims.Width}x{dims.Height})",
                    "Dpi (96x96)"))
            End If
        End Sub

        Private Shared Function IsFrameworkOwnedChild(parent As Control, child As Control) As Boolean
            If TypeOf parent Is SplitContainer AndAlso TypeOf child Is SplitterPanel Then Return True
            Return False
        End Function

        Private Shared Sub ApplyLayoutRecursive(ctrl As Control)
            ctrl.CreateControl()
            ctrl.PerformLayout()
            For Each child As Control In ctrl.Controls
                ApplyLayoutRecursive(child)
            Next
        End Sub

        Private Shared Function GetControlPath(ctrl As Control) As String
            Dim parts As New Stack(Of String)()
            Dim current As Control = ctrl
            While current IsNot Nothing
                parts.Push(If(String.IsNullOrWhiteSpace(current.Name), $"<{current.GetType().Name}>", current.Name))
                current = current.Parent
            End While
            Return String.Join("/", parts)
        End Function

        Private Shared Function CreateViolation(
            ruleId As String,
            severity As String,
            controlPath As String,
            ctrl As Control,
            measured As String,
            limit As String,
            Optional overrideText As String = Nothing) As AuditViolation

            Return New AuditViolation() With {
                .RuleId = ruleId,
                .Severity = severity,
                .ControlPath = controlPath,
                .ControlType = ctrl.GetType().Name,
                .Text = If(overrideText, If(ctrl.Text, String.Empty)),
                .Measured = measured,
                .Limit = limit,
                .Bounds = $"{ctrl.Bounds.X},{ctrl.Bounds.Y},{ctrl.Bounds.Width},{ctrl.Bounds.Height}"
            }
        End Function

        Private NotInheritable Class PreviewTrackSizeUnclamper
            Inherits NativeWindow
            Implements IDisposable

            Private Const WmGetMinMaxInfo As Integer = &H24
            Private Const WmWindowPosChanging As Integer = &H46
            Private Const SwpNoSize As Integer = &H1
            Private ReadOnly _form As Form
            Private ReadOnly _targetW As Integer
            Private ReadOnly _targetH As Integer
            Private ReadOnly _maxW As Integer
            Private ReadOnly _maxH As Integer

            Public Sub New(form As Form, targetWidth As Integer, targetHeight As Integer)
                _form = form
                _targetW = targetWidth
                _targetH = targetHeight
                _maxW = Math.Max(4096, targetWidth)
                _maxH = Math.Max(4096, targetHeight)
                AddHandler _form.HandleCreated, AddressOf OnHandleCreated
                AddHandler _form.HandleDestroyed, AddressOf OnHandleDestroyed
                Dim h As IntPtr = _form.Handle
                If h <> IntPtr.Zero AndAlso Handle = IntPtr.Zero Then
                    AssignHandle(h)
                End If
            End Sub

            Protected Overrides Sub WndProc(ByRef m As Message)
                If m.Msg = WmWindowPosChanging AndAlso m.LParam <> IntPtr.Zero Then
                    Dim baseOffset As Integer = IntPtr.Size * 2
                    Dim flags As Integer = Marshal.ReadInt32(m.LParam, baseOffset + 16)
                    Dim cx As Integer = Marshal.ReadInt32(m.LParam, baseOffset + 8)
                    Dim cy As Integer = Marshal.ReadInt32(m.LParam, baseOffset + 12)
                    If (flags And SwpNoSize) = 0 AndAlso (cx > 0 OrElse cy > 0) Then
                        Marshal.WriteInt32(m.LParam, baseOffset + 8, _targetW)
                        Marshal.WriteInt32(m.LParam, baseOffset + 12, _targetH)
                    End If
                End If
                MyBase.WndProc(m)
                If m.Msg = WmGetMinMaxInfo AndAlso m.LParam <> IntPtr.Zero Then
                    Marshal.WriteInt32(m.LParam, 8, _maxW)
                    Marshal.WriteInt32(m.LParam, 12, _maxH)
                    Marshal.WriteInt32(m.LParam, 32, _maxW)
                    Marshal.WriteInt32(m.LParam, 36, _maxH)
                End If
            End Sub

            Public Sub Dispose() Implements IDisposable.Dispose
                RemoveHandler _form.HandleCreated, AddressOf OnHandleCreated
                RemoveHandler _form.HandleDestroyed, AddressOf OnHandleDestroyed
                ReleaseHandle()
            End Sub

            Private Sub OnHandleCreated(sender As Object, e As EventArgs)
                If Handle = IntPtr.Zero Then
                    AssignHandle(_form.Handle)
                End If
            End Sub

            Private Sub OnHandleDestroyed(sender As Object, e As EventArgs)
                ReleaseHandle()
            End Sub
        End Class
    End Class
End Namespace
#End If
