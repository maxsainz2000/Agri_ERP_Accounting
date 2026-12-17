---
name: vista-winforms-design
description: Project-local .NET 10 VB.NET Windows Forms design system, DPI scaling, anti-slop bans, and two-layer visual verification workflow for VISTA. Use when creating or modifying any Form, UserControl, Dialog, or shared UI primitive across VISTA.PointOfSale, VISTA.Accounting, VISTA.Procurement, or VISTA.Inventory.
---

# VISTA WinForms Design System & Authoring Skill

Authoritative design contract: [`docs/designs/vista_design_system.md`](../../../docs/designs/vista_design_system.md)
Canonical tokens & fonts: [`shared-primitives/UI/UiThemePalette.vb`](../../../shared-primitives/UI/UiThemePalette.vb)
Blind Layer-2 rubric: [`references/visual_critic_rubric.md`](references/visual_critic_rubric.md)
Optional UX/Craft advisory rubric (manual only): [`references/ux_advisory_rubric.md`](references/ux_advisory_rubric.md)

## 1. Core Visual Contract (Windows 11 Fluent Light)

- **Glare-Resilient Retail Contrast:** Minimum `4.5:1` for text (`#0F172A` / `#475569` on `#FFFFFF` / `#F4F6F5`) and `3.0:1` for interactive CTAs and semantic indicators.
- **Two Density Presets (`UiDensityProfile`):**
  - `PosCounter` (Mode A): `SalesCartControl` and counter checkout only — `>= 44px` primary CTA, `34px` grid rows/headers, `KpiValueFont` (`20.0pt Bold`) Grand Total focal display, visible shortcut hints (`F2`, `F4`, `F8`, `F12`), managed `AttachPosFocusTint`.
  - `ErpOperational` (Mode B): All Procurement, Inventory, Accounting views + POS back-office views — `32px` primary CTA, `30px`/`32px` grid rows/headers (`26px` rows / `28px` headers compact override permitted on `IncomeStatementControl.dgvStatement` to keep `Net Income` above the fold within `567px`).
- **Stock `.NET 10` WinForms Only:** Zero third-party UI NuGet suites (`AntdUI`, `Krypton`, etc.), zero `Timer` animations, zero `WM_NCPAINT` or wrapper-panel borders around native `TextBox`/`ComboBox`/`DateTimePicker`/`NumericUpDown`.

## 2. Hard Anti-Slop Bans

Never ship any of these defects:
1. **Missing DPI AutoScale:** Every `Form`, `UserControl`, and `Dialog` must declare `Me.AutoScaleDimensions = New SizeF(96.0F, 96.0F)` and `Me.AutoScaleMode = AutoScaleMode.Dpi`.
2. **Hardcoded `AutoScrollMinSize` or `Anchor.Right` Width Math:** Remove `AutoScrollMinSize` from shell hosts; use `TableLayoutPanel`, `FlowLayoutPanel`, and `Dock` instead of fixed `Point`/`Size` positioning.
3. **Raw `BorderStyle.FixedSingle` Card Boxes:** Use `VistaCardPanel` or `VistaControlStyling.CreateMetricCard`.
4. **`#0078D7` Active Grid Header Bleed:** Always call `grid.ApplyVistaGridStyle(profile)`.
5. **Truncated Critical Grid Cells or Clipped Chrome:** Tag non-truncatable columns (`₱` currency, dates, PO/OR numbers, quantities, statuses) with `VistaColumnKind.CriticalData` + `ApplyCurrencyColumn`; use `VistaColumnKind.EllipsizableText` only on long descriptions (`ShowCellToolTips = True`). Ensure `Button`, `RadioButton`, `CheckBox`, `TabPage`, and `Label` controls never clip text or descenders.
6. **Unnamed Controls or Popup Traps:** Give every visible child control an explicit `.Name`. Route all user-facing warnings through `UiPreviewContext.ShowWarning` (never raw `MessageBox.Show` inside UI refresh paths).
7. **Raw SQL Identifiers in UI Copy:** Never expose table/column names (`Acc_ExpenseRecords`, `Sum(...)`) in user-facing labels or rows.

## 3. Canonical VB.NET Patterns

```vb
' 1. Grid + Currency + Status Cell
dgvOrders.ApplyVistaGridStyle(UiDensityProfile.ErpOperational)
dgvOrders.AddNotSortableColumn("colPo", "PO #", 130, VistaColumnKind.CriticalData)
dgvOrders.AddNotSortableColumn("colNotes", "Notes", 240, VistaColumnKind.EllipsizableText)
Dim colTotal = dgvOrders.AddNotSortableColumn("colTotal", "Total", 120, VistaColumnKind.CriticalData)
colTotal.ApplyCurrencyColumn()
row.Cells("colStatus").ApplyStatusCellStyle(VistaStatusTone.Success)

' 2. Cards, Overlays & Buttons
Dim card = VistaControlStyling.CreateMetricCard("kpiSales", "Today Gross Sales", "₱14,200.00", "Manila (UTC+8)", UiThemePalette.Primary)
VistaControlStyling.StylePrimaryButton(btnSave, UiDensityProfile.ErpOperational)
_overlay.ShowEmpty("No purchase orders match these filters.", "Clear the search box or status filter to view all orders.", "Clear Filters", AddressOf ClearFilters)
```

## 4. Two-Layer Verification Workflow (Mandatory Per Phase)

1. **Layer 1 (Deterministic Batch Audit — Zero LLM Tokens):**
   Run `powershell -ExecutionPolicy Bypass -File scripts/preview_ui.ps1 -Module VISTA.<App> [-Screen <Name>]`.
   Proceed to Layer 2 **only** when `artifacts/ui-previews/audit-report.json` reports `0` violations for the active scope.
2. **Layer 2 (Blind Fresh-Context Visual Critic):**
   Dispatch `4–6` PNGs per batch from `audit-report.json` to a fresh-context subagent with **only** the PNG paths, `densityProfile` + `userJob` metadata, and [`references/visual_critic_rubric.md`](references/visual_critic_rubric.md) (no author rationale or git diff).
   - Fix all `BLOCKER` and `MAJOR` findings (`NIT` is advisory).
   - Cap at **2** fix-critique iterations per screen before human tie-break.
   - Critic cannot override Tier-1 `BIR`, `RBAC`, or `1280×720` contracts in [`GEMINI.md`](../../../GEMINI.md) §2.5.
   - Graduate any recurring structural defect class (`>= 2` screens) into `VistaLayoutAuditor.vb`.
3. **Final Phase Gates:** Run `verify_shared_primitives.ps1`, `build_all.ps1`, `test_all.ps1`, `preview_ui.ps1`, `verify_docs_links.ps1`, plus the manual Windows `125%`/`150%` High-DPI smoke-check before committing.

## 5. Optional UX/Craft Advisory Pass (Manual Only — Never Blocks Commits)

- **Explicit Opt-In Only:** Never run during routine UI edits or mandatory Phase Gates (`§4`). Triggered **only** when the user explicitly requests a UX/craft advisory review.
- **Workflow & Rubric:** Follow [`references/ux_advisory_rubric.md`](references/ux_advisory_rubric.md) — vision-only Step 1 across 3 lenses (`<= 2` pitches/logical screen, `NONE` allowed), orchestrator post-filtering of already-`Dismissed` items, and text-only Step 2 deferred until *after* human triage (`Approved` or `Investigate`).
- **Decision Ledger:** Persist decided rows (`Approved`, `Dismissed`, `Deferred`, `Implemented`) and the batch queue in `` `docs/plans/ui_ux_advisory_log.md` `` (keep raw `Pending` drafts in the conversation artifact directory).
