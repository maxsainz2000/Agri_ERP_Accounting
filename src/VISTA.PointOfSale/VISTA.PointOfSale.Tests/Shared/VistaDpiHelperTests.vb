Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Drawing
Imports System.IO
Imports System.Text.Json
Imports System.Threading
Imports System.Windows.Forms
Imports VISTA.Shared.UI
Imports Xunit

Namespace SharedTests
    Public Class VistaDpiHelperTests
        <Fact>
        Public Sub ScalePx_HandlesZeroNegativeMinimumClampAndDpiFallback()
            Assert.Equal(0, VistaDpiHelper.ScalePx(0, 96))
            Assert.Equal(0, VistaDpiHelper.ScalePx(-10, 144))
            Assert.Equal(1, VistaDpiHelper.ScalePx(1, 48))
            Assert.Equal(24, VistaDpiHelper.ScalePx(24, 0))
            Assert.Equal(24, VistaDpiHelper.ScalePx(24, -120))
            Assert.Equal(24, VistaDpiHelper.ScalePx(24, 96))
            Assert.Equal(30, VistaDpiHelper.ScalePx(24, 120))
            Assert.Equal(36, VistaDpiHelper.ScalePx(24, 144))
        End Sub

        <Fact>
        Public Sub ScalePx_ControlOverload_HandlesNullAndLiveControl()
            Assert.Equal(16, VistaDpiHelper.ScalePx(16, CType(Nothing, Control)))
            RunOnSta(Sub()
                         Using pnl As New Panel()
                             Assert.True(VistaDpiHelper.ScalePx(16, pnl) >= 16)
                         End Using
                     End Sub)
        End Sub

        <Fact>
        Public Sub ResolveGridHeights_RespectDensityProfileAndFontFloor()
            Assert.Equal(34, VistaDpiHelper.ResolveGridRowHeight(UiDensityProfile.PosCounter, 96, 16))
            Assert.Equal(30, VistaDpiHelper.ResolveGridRowHeight(UiDensityProfile.ErpOperational, 96, 16))
            Assert.Equal(51, VistaDpiHelper.ResolveGridRowHeight(UiDensityProfile.PosCounter, 144, 20))
            Assert.Equal(45, VistaDpiHelper.ResolveGridRowHeight(UiDensityProfile.ErpOperational, 144, 20))
            Assert.Equal(48, VistaDpiHelper.ResolveGridRowHeight(UiDensityProfile.ErpOperational, 96, 40))

            Assert.Equal(34, VistaDpiHelper.ResolveGridHeaderHeight(UiDensityProfile.PosCounter, 96, 16))
            Assert.Equal(32, VistaDpiHelper.ResolveGridHeaderHeight(UiDensityProfile.ErpOperational, 96, 16))
            Assert.Equal(50, VistaDpiHelper.ResolveGridHeaderHeight(UiDensityProfile.ErpOperational, 96, 40))
        End Sub

        <Fact>
        Public Sub ContrastHelpers_ComputeExpectedRatiosAndVerifyPaletteTokens()
            Assert.Equal(21.0R, VistaDpiHelper.ComputeContrastRatio(Color.Black, Color.White), 2)
            Assert.Equal(1.0R, VistaDpiHelper.ComputeContrastRatio(UiThemePalette.Surface, UiThemePalette.Surface), 2)

            Assert.True(VistaDpiHelper.MeetsTextContrast(UiThemePalette.Text, UiThemePalette.Surface))
            Assert.True(VistaDpiHelper.MeetsTextContrast(UiThemePalette.Text, UiThemePalette.Bg))
            Assert.True(VistaDpiHelper.MeetsTextContrast(UiThemePalette.Muted, UiThemePalette.Surface))
            Assert.True(VistaDpiHelper.MeetsTextContrast(Color.White, UiThemePalette.Primary))
            Assert.True(VistaDpiHelper.MeetsTextContrast(Color.White, UiThemePalette.PrimaryHover))
            Assert.True(VistaDpiHelper.MeetsTextContrast(UiThemePalette.SuccessText, UiThemePalette.SuccessBg))
            Assert.True(VistaDpiHelper.MeetsTextContrast(UiThemePalette.WarningText, UiThemePalette.WarningBg))
            Assert.True(VistaDpiHelper.MeetsTextContrast(UiThemePalette.DangerText, UiThemePalette.DangerBg))
            Assert.True(VistaDpiHelper.MeetsTextContrast(UiThemePalette.InfoText, UiThemePalette.InfoBg))
            Assert.True(VistaDpiHelper.MeetsTextContrast(UiThemePalette.ReadOnlyBannerText, UiThemePalette.ReadOnlyBannerBg))

            Assert.True(VistaDpiHelper.MeetsUiContrast(UiThemePalette.Warning, UiThemePalette.Surface))
        End Sub

#If DEBUG Then
        <Fact>
        Public Sub Auditor_BaselineRules_DetectScrollHiddenColumnsOverlapAndLabelClip()
            RunOnSta(Sub()
                         Using frm As New Form() With {.Name = "frmTest", .ClientSize = New Size(320, 240)}
                             Dim lbl1 As New Label() With {.Name = "lblClipped", .AutoSize = False, .Location = New Point(10, 10), .Size = New Size(40, 20), .Text = "Long unclipped text expected"}
                             Dim lbl2 As New Label() With {.Name = "lblOverlap", .AutoSize = False, .Location = New Point(20, 15), .Size = New Size(100, 20), .Text = "Overlap"}
                             Dim grid As New DataGridView() With {.Name = "dgvTest", .Location = New Point(10, 50), .Size = New Size(120, 100)}
                             grid.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "c1", .HeaderText = "Col 1", .Width = 100})
                             grid.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "c2", .HeaderText = "Col 2", .Width = 100})

                             frm.Controls.AddRange(New Control() {lbl1, lbl2, grid})
                             frm.Show()
                             Application.DoEvents()

                             Dim baseViolations = VistaLayoutAuditor.ValidateFormLayout(frm, AuditProfile.Baseline, PreviewKind.Screen)
                             Assert.Contains(baseViolations, Function(v) v.RuleId = "LABEL_WIDTH_CLIP")
                             Assert.Contains(baseViolations, Function(v) v.RuleId = "SIBLING_OVERLAP")
                             Assert.Contains(baseViolations, Function(v) v.RuleId = "GRID_HSCROLL" OrElse v.RuleId = "GRID_COL_HIDDEN")
                         End Using
                     End Sub)
        End Sub

        <Fact>
        Public Sub Auditor_StrictRules_EnforceDpiButtonsRadiosTabsStatusOverflowGridAndModalBudget()
            RunOnSta(Sub()
                         Using frm As New Form() With {.Name = "frmStrict", .ClientSize = New Size(980, 660)}
                             Dim btn As New Button() With {.Name = "btnTiny", .Location = New Point(10, 10), .Size = New Size(30, 14), .Text = "Pay & Issue OR"}
                             Dim rdo As New RadioButton() With {.Name = "rdoTiny", .Location = New Point(10, 30), .Size = New Size(35, 14), .Text = "Quarterly"}
                             Dim lblV As New Label() With {.Name = "lblV", .AutoSize = False, .Location = New Point(10, 50), .Size = New Size(200, 8), .Text = "Descender gypq"}
                             Dim unnamed As New Panel() With {.Location = New Point(10, 70), .Size = New Size(40, 20)}
                             Dim overflowChild As New Panel() With {.Name = "pnlOut", .Location = New Point(950, 70), .Size = New Size(80, 20)}

                             Dim tabs As New TabControl() With {.Name = "tabMain", .Location = New Point(10, 100), .Size = New Size(200, 80), .SizeMode = TabSizeMode.Fixed, .ItemSize = New Size(32, 20)}
                             tabs.TabPages.Add(New TabPage("Very Long Tab Header") With {.Name = "tp1"})

                             Dim strip As New StatusStrip() With {.Name = "stsMain"}
                             strip.Items.Add(New ToolStripStatusLabel(New String("X"c, 220)) With {.Name = "stsLong"})

                             Dim scrollHost As New Panel() With {.Name = "pnlScroll", .Location = New Point(10, 190), .Size = New Size(100, 60), .AutoScroll = True}
                             scrollHost.Controls.Add(New Panel() With {.Name = "pnlWide", .Location = New Point(0, 0), .Size = New Size(250, 20)})

                             Dim grid As New DataGridView() With {.Name = "dgvStrict", .Location = New Point(10, 260), .Size = New Size(260, 120)}
                             grid.EnableHeadersVisualStyles = True
                             grid.ShowCellToolTips = True
                             Dim colCrit = grid.AddNotSortableColumn("colCrit", "Very Long Header", 40, VistaColumnKind.CriticalData)
                             Dim colEllip = grid.AddNotSortableColumn("colEllip", "Note", 40, VistaColumnKind.EllipsizableText)
                             grid.Rows.Add("₱12,345.67", "Long ellipsizable description")

                             frm.Controls.AddRange(New Control() {btn, rdo, lblV, unnamed, overflowChild, tabs, strip, scrollHost, grid})
                             frm.Show()
                             Application.DoEvents()

                             UiPreviewContext.IsPreviewMode = True
                             Try
                                 UiPreviewContext.ShowWarning(frm, "Blocked modal", "Test")
                                 Dim strictViolations = VistaLayoutAuditor.ValidateFormLayout(frm, AuditProfile.Strict, PreviewKind.Dialog)

                                 Assert.Contains(strictViolations, Function(v) v.RuleId = "DIALOG_SIZE_BUDGET")
                                 Assert.Contains(strictViolations, Function(v) v.RuleId = "DPI_AUTOSCALE_MISSING")
                                 Assert.Contains(strictViolations, Function(v) v.RuleId = "BTN_TEXT_CLIP")
                                 Assert.Contains(strictViolations, Function(v) v.RuleId = "RADIO_CHECK_CLIP")
                                 Assert.Contains(strictViolations, Function(v) v.RuleId = "LABEL_VERTICAL_CLIP")
                                 Assert.Contains(strictViolations, Function(v) v.RuleId = "CONTROL_UNNAMED")
                                 Assert.Contains(strictViolations, Function(v) v.RuleId = "CHILD_BOUNDS_OVERFLOW")
                                 Assert.Contains(strictViolations, Function(v) v.RuleId = "TAB_HEADER_CLIP")
                                 Assert.Contains(strictViolations, Function(v) v.RuleId = "STATUS_STRIP_OVERFLOW")
                                 Assert.Contains(strictViolations, Function(v) v.RuleId = "CONTAINER_HSCROLL")
                                 Assert.Contains(strictViolations, Function(v) v.RuleId = "GRID_HEADER_CLIP")
                                 Assert.Contains(strictViolations, Function(v) v.RuleId = "GRID_HEADER_BLEED")
                                 Assert.Contains(strictViolations, Function(v) v.RuleId = "GRID_CRITICAL_CELL_TRUNCATION" AndAlso v.ControlPath.Contains("colCrit"))
                                 Assert.DoesNotContain(strictViolations, Function(v) v.RuleId = "GRID_CRITICAL_CELL_TRUNCATION" AndAlso v.ControlPath.Contains("colEllip"))
                                 Assert.Contains(strictViolations, Function(v) v.RuleId = "PREVIEW_MESSAGEBOX_TRAP")
                             Finally
                                 UiPreviewContext.IsPreviewMode = False
                                 UiPreviewContext.ConsumeSuppressedMessageBoxes()
                             End Try
                         End Using
                     End Sub)
        End Sub

        <Fact>
        Public Sub Auditor_StrictRules_CheckRootFormHScrollAndExemptVerticalAutoScroll()
            RunOnSta(Sub()
                         Using frmRoot As New Form() With {
                             .Name = "frmRootHScroll",
                             .AutoScroll = True,
                             .AutoScaleMode = AutoScaleMode.Dpi,
                             .AutoScaleDimensions = New SizeF(96.0F, 96.0F),
                             .ClientSize = New Size(200, 120)
                         }
                             frmRoot.Controls.Add(New Panel() With {.Name = "pnlWideRootChild", .Location = New Point(0, 0), .Size = New Size(320, 20)})
                             frmRoot.Show()
                             Application.DoEvents()

                             Dim rootViolations = VistaLayoutAuditor.ValidateFormLayout(frmRoot, AuditProfile.Strict, PreviewKind.Dialog)
                             Assert.Contains(rootViolations, Function(v) v.RuleId = "CONTAINER_HSCROLL" AndAlso v.ControlPath = "frmRootHScroll")
                         End Using

                         Using frmVert As New Form() With {
                             .Name = "frmVertAutoScroll",
                             .AutoScaleMode = AutoScaleMode.Dpi,
                             .AutoScaleDimensions = New SizeF(96.0F, 96.0F),
                             .ClientSize = New Size(320, 200)
                         }
                             Dim pnlScroll As New Panel() With {.Name = "pnlScrollVert", .Location = New Point(10, 10), .Size = New Size(140, 60), .AutoScroll = True}
                             pnlScroll.Controls.Add(New Panel() With {.Name = "pnlTallChild", .Location = New Point(0, 0), .Size = New Size(80, 140)})
                             frmVert.Controls.Add(pnlScroll)
                             frmVert.Show()
                             Application.DoEvents()

                             Dim vertViolations = VistaLayoutAuditor.ValidateFormLayout(frmVert, AuditProfile.Strict, PreviewKind.Dialog)
                             Assert.DoesNotContain(vertViolations, Function(v) v.RuleId = "CHILD_BOUNDS_OVERFLOW")
                             Assert.DoesNotContain(vertViolations, Function(v) v.RuleId = "CONTAINER_HSCROLL")
                         End Using
                     End Sub)
        End Sub

        <Fact>
        Public Sub Auditor_BaselineProfile_FiltersStrictRulesWhilePreservingCompositeExemptions()
            RunOnSta(Sub()
                         Using frm As New Form() With {.Name = "frmClean", .ClientSize = New Size(420, 260), .AutoScaleMode = AutoScaleMode.Dpi, .AutoScaleDimensions = New SizeF(96.0F, 96.0F)}
                             Dim nud As New NumericUpDown() With {.Name = "nudQty", .Location = New Point(10, 10), .Size = New Size(80, 24)}
                             Dim grid As New DataGridView() With {.Name = "dgvClean", .Location = New Point(10, 44), .Size = New Size(380, 140)}
                             grid.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
                             grid.AddNotSortableColumn("colCode", "Code", 120, VistaColumnKind.CriticalData)
                             grid.Rows.Add("FERT-001")
                             Dim strip As New StatusStrip() With {.Name = "stsClean"}
                             Dim menu As New MenuStrip() With {.Name = "mnuClean"}

                             frm.Controls.AddRange(New Control() {nud, grid, strip, menu})
                             frm.Show()
                             Application.DoEvents()

                             Dim strictViolations = VistaLayoutAuditor.ValidateFormLayout(frm, AuditProfile.Strict, PreviewKind.Dialog)
                             Assert.Empty(strictViolations)
                         End Using

                         Using frmStrictOnly As New Form() With {
                             .Name = "frmStrictOnly",
                             .AutoScaleMode = AutoScaleMode.Font,
                             .ClientSize = New Size(980, 660)
                         }
                             Dim btn As New Button() With {.Name = "btnTiny", .Location = New Point(10, 10), .Size = New Size(30, 14), .Text = "Pay & Issue OR"}
                             frmStrictOnly.Controls.Add(btn)
                             frmStrictOnly.Show()
                             Application.DoEvents()

                             Dim baseViolations = VistaLayoutAuditor.ValidateFormLayout(frmStrictOnly, AuditProfile.Baseline, PreviewKind.Dialog)
                             Assert.Empty(baseViolations)

                             Dim strictViolations = VistaLayoutAuditor.ValidateFormLayout(frmStrictOnly, AuditProfile.Strict, PreviewKind.Dialog)
                             Assert.Contains(strictViolations, Function(v) v.RuleId = "DIALOG_SIZE_BUDGET")
                             Assert.Contains(strictViolations, Function(v) v.RuleId = "DPI_AUTOSCALE_MISSING")
                             Assert.Contains(strictViolations, Function(v) v.RuleId = "BTN_TEXT_CLIP")
                         End Using

                         Dim tempDir As String = Path.Combine(Path.GetTempPath(), "vista_auditor_test_" & Guid.NewGuid().ToString("N"))
                         Directory.CreateDirectory(tempDir)
                         Try
                             Dim reportPath As String = Path.Combine(tempDir, "audit-report.json")
                             Dim pngPath As String = Path.Combine(tempDir, "strict_only.png")
                             Dim manifest As New PreviewBatchManifest() With {
                                 .ModuleName = "VISTA.Test",
                                 .AuditProfile = AuditProfile.Baseline,
                                 .ReportOutputPath = reportPath,
                                 .Entries = New List(Of PreviewBatchEntry) From {
                                     New PreviewBatchEntry() With {
                                         .Key = "StrictOnlyProbe",
                                         .Kind = PreviewKind.Dialog,
                                         .OutputPath = pngPath
                                     }
                                 }
                             }

                             Dim manifestPath As String = Path.Combine(tempDir, "manifest.json")
                             File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest))

                             Dim exitCode As Integer = VistaLayoutAuditor.RunBatch(
                                 manifestPath,
                                 Function(entry)
                                     Dim f As New Form() With {
                                         .Name = "frmBatchStrictOnly",
                                         .AutoScaleMode = AutoScaleMode.Font,
                                         .ClientSize = New Size(420, 260)
                                     }
                                     f.Controls.Add(New Button() With {.Name = "btnTiny", .Location = New Point(10, 10), .Size = New Size(30, 14), .Text = "Pay & Issue OR"})
                                     Return f
                                 End Function)

                             Assert.Equal(0, exitCode)
                             Assert.True(File.Exists(reportPath))

                             Using doc As JsonDocument = JsonDocument.Parse(File.ReadAllText(reportPath))
                                 Dim firstResult As JsonElement = doc.RootElement.GetProperty("results")(0)
                                 Assert.True(firstResult.GetProperty("passed").GetBoolean())
                                 Assert.Equal(0, firstResult.GetProperty("violations").GetArrayLength())

                                 Dim telemetryRules As New List(Of String)()
                                 For Each item As JsonElement In firstResult.GetProperty("strictTelemetryViolations").EnumerateArray()
                                     telemetryRules.Add(item.GetProperty("ruleId").GetString())
                                 Next
                                 Assert.Contains("DPI_AUTOSCALE_MISSING", telemetryRules)
                                 Assert.Contains("BTN_TEXT_CLIP", telemetryRules)
                             End Using
                         Finally
                             If Directory.Exists(tempDir) Then
                                 Directory.Delete(tempDir, True)
                             End If
                         End Try
                     End Sub)
        End Sub
#End If

        Private Shared Sub RunOnSta(action As Action)
            Dim captured As Exception = Nothing
            Dim t As New Thread(Sub()
                                    Try
                                        action.Invoke()
                                    Catch ex As Exception
                                        captured = ex
                                    End Try
                                End Sub)
            t.SetApartmentState(ApartmentState.STA)
            t.Start()
            t.Join()
            If captured IsNot Nothing Then
                Throw New InvalidOperationException("STA test thread failed.", captured)
            End If
        End Sub
    End Class
End Namespace
