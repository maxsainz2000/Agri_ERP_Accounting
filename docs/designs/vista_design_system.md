# VISTA WinForms Design System, WinForms Taste Skill & Two-Layer Visual Verification Pipeline

*   **Author:** Max Sainz
*   **Status:** Implemented
*   **Date:** 2026-12-09

--------------------------------------------------------------------------------

## Overview

This specification (**Document 7 of 7** in the core platform/module suite, alongside Documents 1–6 and the companion [`vista_adversarial_desktop_qa.md`](vista_adversarial_desktop_qa.md) / [`vista_capstone_upgrade.md`](vista_capstone_upgrade.md) indexed in [`docs/designs/SITEMAP.md`](SITEMAP.md)) defines the desktop visual design contract, DPI scaling architecture, project-local **WinForms Taste Skill**, and two-layer visual verification pipeline for all four standalone `.NET 10` Visual Basic .NET Windows Forms executables in **VISTA**: `VISTA.Procurement`, `VISTA.Inventory`, `VISTA.PointOfSale`, and `VISTA.Accounting` (anchored by [`docs/designs/vista_4app_architecture.md`](vista_4app_architecture.md)).

VISTA serves Philippine agricultural retail staff — cashiers, receiving and inventory clerks, accountants, store managers, and business owners — operating on budget Windows 10/11 monitors and 125%–150% scaled laptops under bright open-air store lighting. This specification standardizes a **Windows 11 Fluent Light** visual contract over stock `.NET 10` WinForms controls, bounds code-only shared UI primitives to `11` files (`35` canonical primitives total, adding `NotificationItemDto`, `NotificationBellControl`, and shared `ReportPreviewDialog`), standardizes `4–6` top-level composite sidebar tabs per app with `30px` segmented sub-view switchers and `"Export / Tools"` overflow menus, pairs a deterministic single-process batch layout auditor (Layer 1, `175` PNGs across `Strict` runs in [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1)) with an independent, fresh-context Visual Critic workflow (Layer 2), and sequences delivery cleanly across all four apps.

## The Problem

Before the Phase 1–5 Fluent Light overhaul, all four executables passed the legacy [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) check and earlier sessions approved captures in `artifacts/ui-previews/`, yet human UI/UX inspection across all four applications exposed two compounding root failures:

1.  **Objective Layout, DPI, and Rendering Defects Passing Legacy Checks:**
    *   **Unnormalized DPI scaling:** All four `Program.vb` entry points enabled `HighDpiMode.PerMonitorV2` with `9.5pt` point-scaled `Segoe UI` fonts, while `.Designer.vb` forms, controls, and dialogs omitted `AutoScaleMode` and `AutoScaleDimensions`. Consequently, `PerformAutoScale()` was a no-op while hardcoded 96-DPI pixel widths, button sizes, grid row/header heights (`26px`/`28px` in [`shared-primitives/UI/UiThemePalette.vb`](../../shared-primitives/UI/UiThemePalette.vb)), hardcoded `AutoScrollMinSize` hosts in all four `*ShellHelper.vb` modules, and custom GDI+ chart coordinates remained frozen. Preview capture also forced `1280×720` physical pixels under `PerMonitorV2`, collapsing a 150%-scaled host to `853×480` logical DIPs.
    *   **Blind, four-way drifted layout assertions:** `ValidateControlTree` was duplicated across all four `Program.vb` files and had drifted (Procurement and Inventory omitted `DataGridView` header-width clipping checks present in POS and Accounting). None of the four copies checked button/radio/checkbox text clipping (`Pay &`, `Submi`, `Delet`, `Refres`, `Monthl`, `Quarterl`, `Annua`), single-line label vertical descender clipping (`Cataloq`, `Pavment`, `Purchasinq`, `Summarv`), child-to-parent border overflow, or `DataGridView` cell truncation (`₱1,34...`, `PO-2026-00...`).
    *   **Header bleed and chart overlap:** [`shared-primitives/UI/DataGridViewAntiSlopExtensions.vb`](../../shared-primitives/UI/DataGridViewAntiSlopExtensions.vb) left `ColumnHeadersDefaultCellStyle.SelectionBackColor` unset, producing default Windows `#0078D7` blue active column headers. In [`AccountingTrendBarChartControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/AccountingTrendBarChartControl.vb), hardcoded `y = 28` legend coordinates collided with the chart title.
    *   **Modal, state, and harness gaps:** Thirty-four non-login modal dialogs and non-idle `LoginForm` states (password rotation and error) were uncaptured, while legacy [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) stretched every captured form to `1280×720`/`1920×1080` and launched `84` sequential cold processes (`42` targets × `2` resolutions). Three of four apps lacked preview `MessageBox.Show` suppression, multiple dialogs and nav helpers left child control `.Name` empty, and live `DateTime.UtcNow`/`Date.Today` preview data prevented deterministic captures.
2.  **Missing WinForms Authoring Guidelines, Domain Ergonomics, and Independent Critique:**
    *   Existing web design-engineering skills targeted HTML/CSS/React and did not transfer directly to `.NET 10` WinForms without risking GDI+ flicker, handle leaks, or Designer breakage.
    *   Same-context self-review by the authoring agent introduced confirmation bias, approving clipped screens styled with raw default `BorderStyle.FixedSingle` black boxes. Meanwhile, [`IncomeStatementControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/IncomeStatementControl.vb) pushed bottom-line `Net Income` below the fold at `1280×720` and exposed raw SQL table names (`Acc_ExpenseRecords`) to business users.

This design separates **verifiable UI contracts** (this document and deterministic Layer-1 code assertions) from **WinForms UI authoring guidelines** (the project-local WinForms Taste Skill and an independent Layer-2 Visual Critic workflow) while keeping stock `.NET 10` WinForms controls across all four apps.

## Goals

*   **Establish a Single Verifiable WinForms Design Contract (Document 7):** Define concrete Windows 11 Fluent Light surface, border, contrast (`>= 4.5:1` text, `>= 3.0:1` interactive CTA/status indicators), typography, spacing, and Philippine agri-retail ergonomics rules across two declarative density presets (`PosCounter` for `SalesCartControl` and checkout tender; `ErpOperational` for operational grids, dashboards, and back-office POS views).
*   **Deliver a Project-Local WinForms Taste Skill:** Version a three-file `.NET 10` VB.NET WinForms Taste Skill in Git (`.agents/skills/vista-winforms-design/SKILL.md`, `.agents/skills/vista-winforms-design/references/visual_critic_rubric.md`, and the opt-in `.agents/skills/vista-winforms-design/references/ux_advisory_rubric.md`) linking to this document and [`shared-primitives/UI/UiThemePalette.vb`](../../shared-primitives/UI/UiThemePalette.vb).
*   **Enforce DPI-Safe Layouts Across 100%, 125%, and 150% Windows Scaling:** Lock `1280×720` as the minimum logical (96-DPI DIP) workspace (`1280×720 @ 100%`, `1600×900 @ 125%`, `1920×1080 @ 150%`), require `AutoScaleMode.Dpi` + `AutoScaleDimensions = (96, 96)` with container-driven layouts (`TableLayoutPanel`/`FlowLayoutPanel`/`Dock`), remove hardcoded `AutoScrollMinSize` hosts across all four apps, and normalize 100%-DPI preview captures deterministically under `HighDpiMode.DpiUnaware`.
*   **Keep Stock WinForms Controls With `11` Code-Only Shared UI Files:** Bound `shared-primitives/UI/` to `11` zero-`.resx` VB.NET files under `Namespace Global.VISTA.Shared.UI` (`35` canonical primitives total, adding `NotificationItemDto`, `NotificationBellControl`, and `ReportPreviewDialog`), fixing `#0078D7` header bleed and synchronizing across all four solutions via [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1) with `>= 85%` unit-test coverage on pure `VistaDpiHelper` in [`scripts/test_all.ps1`](../../scripts/test_all.ps1).
*   **Ship a Fast, Bounded Layer-1 Deterministic Batch Auditor:** Consolidate all four `ValidateControlTree` copies into one `#If DEBUG` `VistaLayoutAuditor`, switch [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) to single-process batch capture (`4` executable launches total) with frozen [`ManilaBusinessClock`](../../shared-primitives/Data/ManilaBusinessClock.vb) time and `-Module`/`-Screen`/`-State`/`-SkipModals` filters, emit `audit-report.json`, capture `49` non-login main shells/controls, `48` non-login modals, `4` `LoginForm` state sets (`idle`/`rotation`/`error`), and `9` representative state captures (`175` PNGs total), and enforce a per-app `Baseline` -> `Strict` ratchet so Gate 4 remains green across every phase.
*   **Enforce Independent, Scoped Layer-2 Visual Critique:** Run the fresh-context Visual Critic agent step only after Layer 1 passes with `0` violations, scoped to the active phase's `-Module`/`-Screen` captures in batches of `4–6` PNGs under a blind binary rubric (`BLOCKER`/`MAJOR` only, max `2` fix-critique iterations, barred from overriding Tier-1 invariants in [`GEMINI.md`](../../GEMINI.md) §2.5), graduating recurring defect classes into Layer 1.
*   **Execute Five Sequential Phases With Full Governance Parity:** Deliver Phase 1 (Foundation) followed by four independent per-app migration phases (**Phase 2: `VISTA.PointOfSale` -> Phase 3: `VISTA.Accounting` -> Phase 4: `VISTA.Procurement` -> Phase 5: `VISTA.Inventory`**), keeping [`GEMINI.md`](../../GEMINI.md) (`<= 24,000` bytes), [`docs/designs/SITEMAP.md`](SITEMAP.md), [`docs/README.md`](../README.md), companion specs, and [`scripts/verify_docs_links.ps1`](../../scripts/verify_docs_links.ps1) synchronized at every commit.

## Non-Goals

*   **Third-Party WinForms UI NuGet Suites:** No `AntdUI`, `Krypton.Toolkit`, `DevExpress`, `Syncfusion`, `Bunifu`, or `Guna` packages.
*   **Full Custom GDI+ Widget Replacements or Custom Input Borders:** No custom-drawn replacements or `WM_NCPAINT`/wrapper-panel border hacks for native `DataGridView`, `TextBox`, `ComboBox`, `DateTimePicker`, or `NumericUpDown`.
*   **Full `49 × 3` Synthetic State Capture Matrix:** Do not multiply all `49` main screens across populated, empty, and error preview stubs (avoiding redundant fixture maintenance overhead).
*   **Web-Origin Visual Effects & Dark Mode:** No `Timer`-driven animations/springs, faux glassmorphism/blur/opacity overlays, drop shadows inside scrolling grids, Win32 DWM P/Invoke chrome overrides, or Dark Mode theming.
*   **Architectural or Domain Logic Changes:** No cross-solution `<ProjectReference>` links, shared UI DLLs, database DDL changes, Philippine Bureau of Internal Revenue (`BIR`) tax arithmetic edits, role-based access control (`RBAC`) grant changes, CSV/PDF report exporter copy changes, or service/repository rewrites outside injectable preview states and UI display labels.

## Open Questions

None — all architectural, DPI, modal/state, specification placement, and rollout sequencing decisions are resolved in this specification.

## Critical User Journeys (CUJs)

### CUJ 1: High-Speed Counter Checkout & Modal Flows at 100%–150% DPI (`PosCounter` Mode)

*   **Given:** A cashier opens `VISTA.PointOfSale.exe` on a brightly lit retail counter monitor (`1280×720 @ 100%` or `1920×1080 @ 150%` Windows scaling) using a USB barcode scanner and keyboard.
*   **When:** The cashier searches and scans mixed-VAT agricultural inputs (`F2`), adjusts cart quantities, applies a cart discount (`F4`), holds/recalls a cart (`F8`), selects an informal customer credit (*utang*) account or cash tender, and completes checkout (`Pay & Issue OR (F12)`), or opens a Manager-elevated return/void dialog.
*   **Then:**
    1.  `SalesCartControl` renders in `PosCounter` density with a `20.0pt Bold` `KpiValueFont` Grand Total focal display, a full-width primary CTA (`>= 44` logical px tall, zero text truncation), visible keyboard shortcut hints (`F2`, `F4`, `F8`, `F12`), managed `Enter`/`Leave` `SelectionTint` focus highlighting, and right-aligned tabular `₱` peso prices with zero ellipsis on currency, quantities, or totals.
    2.  Modal dialogs (`CartDiscountDialog`, `CreditCustomerPickerDialog`, `SalesReturnDialog`, `VoidTransactionDialog`, `ManagerOverrideDialog`, `ReceiptPreviewDialog`) open at their natural DPI-scaled dimensions (`ClientSize <= 960×640` logical DIPs) with zero clipped buttons, zero chopped descenders, and native Windows 11 Visual Styles inputs.
    3.  Back-office POS views (`TransactionHistoryControl`, `CreditManagementControl`, `DailySummaryControl`, `VatSettingsControl`) render in `ErpOperational` density under the same Fluent Light palette with zero `#0078D7` blue active grid headers.

### CUJ 2: Scannable ERP Grids, Above-the-Fold Executive P&L & Actionable States (`ErpOperational` Mode)

*   **Given:** An accountant, store owner (`Owner` read-only shell), procurement clerk, or inventory clerk opens `VISTA.Accounting.exe`, `VISTA.Procurement.exe`, or `VISTA.Inventory.exe` at `1280×720 @ 100%` or `1920×1080 @ 150%`.
*   **When:** The user navigates between dashboards (`OwnerDashboardControl`, `FinancialOverviewControl`, `PurchasingDashboardControl`, `StockDashboardControl`), financial statements (`IncomeStatementControl`), dense operational grids (`PurchaseOrderListControl`, `GoodsReceivingControl`), and triggers an empty filtered view or a transient database/validation error.
*   **Then:**
    1.  Every operational grid fits its logical viewport with zero horizontal scrollbars, zero `#0078D7` header bleed, zero ellipsis on non-truncatable columns (currency, dates, PO/OR identifiers, quantities, statuses), and tooltip-backed truncation only on long descriptive text columns.
    2.  `IncomeStatementControl` displays all 12 P&L rows including `Net Income` above the fold at `1280×720` (even inside `AccountingOwnerShellForm`'s `567px` vertical budget) with plain business English descriptions (zero raw SQL table or column names) and unclipped period radio buttons.
    3.  `FinancialOverviewControl` renders the 6-month trend chart with zero title/legend collision (verified via pure `ComputeChartLayout` unit tests), and KPI cards display two-level typographic hierarchy inside `1px` `#CBD5E1` `VistaCardPanel` surfaces with zero clipped borders or descenders.
    4.  Empty and error states render through the shared `VistaStateOverlay` with plain-English guidance and an explicit recovery action (clearing filters or retrying) rather than blank grids or raw exception dumps.

### CUJ 3: Agent UI Authoring & Layer-1 Deterministic Batch Audit (`preview_ui.ps1`)

*   **Given:** A developer or AI coding agent modifies a form, control, or modal dialog during a per-app migration phase using the project-local WinForms Taste Skill (`.agents/skills/vista-winforms-design/SKILL.md`).
*   **When:** The author runs [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) (either scoped via `-Module`/`-Screen`/`-State` during inner-loop editing or across all four apps before commit).
*   **Then:**
    1.  Each targeted executable boots once in single-process batch mode (`4` process launches for a full sweep), freezes [`ManilaBusinessClock`](../../shared-primitives/Data/ManilaBusinessClock.vb) to a fixed preview timestamp, runs deterministic 100%-DPI captures under `HighDpiMode.DpiUnaware`, and audits `49` main shells/controls, `48` natural-size modals, `4` `LoginForm` state sets, and representative empty/error states (`175` PNGs total).
    2.  The canonical `#If DEBUG` `VistaLayoutAuditor` enforces `Baseline` rules on un-migrated apps and all `Strict` rules (including `DPI_AUTOSCALE_MISSING`, descender/button/radio clipping, `GRID_HEADER_BLEED`, `GRID_CRITICAL_CELL_TRUNCATION`, `CONTROL_UNNAMED`, and `PREVIEW_MESSAGEBOX_TRAP`) on migrated apps, writing structured `artifacts/ui-previews/audit-report.json`.
    3.  `#If DEBUG` preprocessor guards exclude `VistaLayoutAuditor` and per-app `PreviewHarness` types from `Release` compilation.

### CUJ 4: Phase-Scoped Fresh-Context Visual Critic Review & Convergence

*   **Given:** Layer-1 deterministic auditing in `artifacts/ui-previews/audit-report.json` has passed with `0` violations for the modified module (`-Module` / `-Screen`).
*   **When:** The AI agent orchestrator selects the modified module's captured PNGs (main screens at `1280×720`/`1920×1080`, modals, and representative states) from `audit-report.json` and dispatches them in batches of `4–6` PNGs to a fresh-context Visual Critic subagent carrying only the images, each screen's `densityProfile` and `userJob` metadata from `audit-report.json`, and `.agents/skills/vista-winforms-design/references/visual_critic_rubric.md` (with zero author rationale or commit diff).
*   **Then:**
    1.  The main session remains free of raw screenshot payloads and receives only structured, region-cited findings tagged `BLOCKER`, `MAJOR`, or `NIT`.
    2.  Only `BLOCKER` and `MAJOR` findings block phase completion (capped at `2` fix-critique cycles before human tie-break), the critic is barred from overriding Tier-1 invariants (mandatory `BIR`, `RBAC`, and `1280×720` contracts in [`GEMINI.md`](../../GEMINI.md) §2.5), and any recurring structural defect class graduates into a permanent zero-token rule in `VistaLayoutAuditor`.

--------------------------------------------------------------------------------

## Technical Plan (Architecture)

### 1. System Architecture & Two-Layer Verification Pipeline

The architecture separates authoring contracts, shared WinForms primitives, deterministic Layer-1 layout verification, and agent-orchestrated Layer-2 visual critique across all four standalone solutions without cross-solution DLLs or external UI frameworks:

```mermaid
flowchart TD
    Spec["Document 7: vista_design_system.md (Verifiable Contract)"] --> Skill["WinForms Taste Skill (.agents/skills/vista-winforms-design/)"]
    Spec --> Primitives["shared-primitives/UI/ (11 Code-Only VB.NET Files)"]
    Primitives --> Sync["scripts/verify_shared_primitives.ps1 -Sync (SHA-256 Parity)"]
    Sync --> Apps["4 Standalone .NET 10 WinForms Apps (POS, Accounting, Procurement, Inventory)"]
    Skill --> Agent["Authoring Agent / Developer"]
    Agent --> Apps
    Apps --> Batch["scripts/preview_ui.ps1 (4 Single-Process --preview-batch Runs, Frozen Clock)"]
    Batch --> L1["Layer 1: #If DEBUG VistaLayoutAuditor (Baseline / Strict Ratchet)"]
    L1 --> Report["artifacts/ui-previews/audit-report.json + Deterministic PNG Captures"]
    L1 -- "Violations > 0 (Exit 1)" --> Agent
    Report -- "0 Violations (Module/Screen Scope)" --> Orch["Agent Orchestrator (Reads audit-report.json Metadata)"]
    Orch -- "4-6 PNGs per Batch" --> L2["Layer 2: Blind Fresh-Context Visual Critic Subagent"]
    L2 -- "BLOCKER / MAJOR (Max 2 Loops)" --> Agent
    L2 -- "Recurring Defect Class" --> L1
    L2 -- "0 Blocker / Major" --> Pass["Phase Gate Passed"]
    Report -. "Opt-In Manual Request Only" .-> Adv["Optional UX/Craft Advisory Pass (Non-Blocking)"]
```

### 2. Visual Design System Contract (Windows 11 Fluent Light)

All four applications share one visual identity built for glare-resilient readability on budget monitors under bright Philippine retail counter lighting (`>= 4.5:1` normal text contrast; `>= 3.0:1` interactive CTA and semantic status contrast).

#### 2.1 Color, Surface & Semantic Tokens

| Token Group | Token Name | Hex Value | Usage & Contrast Contract |
| :--- | :--- | :--- | :--- |
| **Surfaces** | `Bg` | `#F4F6F5` | Main workspace canvas (reduces pure-white counter glare; updated in Phase 1 with zero layout impact) |
| | `Surface` | `#FFFFFF` | Elevated cards, panels, grid data rows, modal backgrounds |
| | `SurfaceMuted` | `#F8FAFC` | Grid headers, alternating grid rows, secondary footer strips |
| **Borders** | `Border` | `#CBD5E1` | Decorative `1px` card outlines and horizontal grid row dividers (`1.48:1` on `#FFFFFF`; exempt from WCAG `3:1` active-control border rule; paired with `#F4F6F5`/`#FFFFFF` surface contrast) |
| **Brand** | `Primary` | `#1B4332` | App header bar, active nav indicator, single primary CTA per view (`> 11:1` with white text) |
| | `PrimaryHover` | `#2D6A4F` | Primary CTA hover state and secondary chart series |
| | `SelectionTint` | `#E2F0E8` | Grid row selection, active sidebar tint, and optional `PosCounter` managed input focus tint (`Enter`/`Leave`) |
| **Typography** | `Text` | `#0F172A` | Primary body, headers, and numeric values (`> 15:1` on `#FFFFFF`) |
| | `Muted` | `#475569` | Secondary labels, timestamps, metadata (`> 7:1` on `#FFFFFF`) |
| **Semantic Pills / Cells** | `SuccessBg` / `SuccessText` | `#DCFCE7` / `#166534` | Paid, Filed, In-Stock, Active statuses (`> 6:1`) |
| | `WarningBg` / `WarningText` | `#FEF3C7` / `#92400E` | Low Stock, Near-Expiry, Due `<= 7d` (`> 6:1`) |
| | `ReadOnlyBannerBg` / `ReadOnlyBannerText` | `#FEF3C7` / `#78350F` | Read-only `Owner` banner across all 4 apps (`> 7:1`) |
| | `DangerBg` / `DangerText` | `#FEE2E2` / `#991B1B` | Overdue *utang* (informal customer store credit), Expired, Out of Stock, Voided, Critical Alerts (`> 5.5:1`) |
| | `InfoBg` / `InfoText` | `#E2E8F0` / `#334155` | Draft, Pending, Neutral category tags (`> 7:1`) |

Active compatibility semantic fields (`Danger`, `Warning`, `Success`, `ReadOnlyBannerBg`, `GridRowHeight = 26`, `GridHeaderHeight = 28`) remain in [`shared-primitives/UI/UiThemePalette.vb`](../../shared-primitives/UI/UiThemePalette.vb) alongside the Fluent Light semantic pairs.

#### 2.2 Typography Scale (`Segoe UI`, `GraphicsUnit.Point`)

All fonts are cached as static read-only instances in [`shared-primitives/UI/UiThemePalette.vb`](../../shared-primitives/UI/UiThemePalette.vb) to prevent GDI handle churn:

| Token | Size & Weight | Usage |
| :--- | :--- | :--- |
| `TitleFont` | `14.0pt Bold` | Top-of-view page titles (preserved at `14.0pt` so Phase 1 causes zero label-widening regressions on un-migrated apps) |
| `KpiValueFont` | `20.0pt Bold` | Primary KPI values and POS Grand Total focal display |
| `SectionHeaderFont` | `10.5pt Bold` | Card titles and grouped section headings |
| `HeaderFont` | `9.5pt Bold` | `DataGridView` column headers and action button captions (narrower than legacy `10.0pt Bold`, safe for `Baseline`) |
| `BodyFont` | `9.5pt Regular` | Standard inputs, labels, and tabular data cells |
| `CaptionFont` | `8.5pt Regular` | Muted KPI subtitles, keyboard shortcut hints, status strip metadata (minimum size floor) |

#### 2.3 Two Declarative Density Presets (`UiDensityProfile`)

Both presets share the same color, font, and surface primitives; only vertical rhythm, hit-target size, and grid row spacing vary:

| Dimension (Logical 96-DPI px) | `UiDensityProfile.PosCounter` (Mode A) | `UiDensityProfile.ErpOperational` (Mode B) |
| :--- | :--- | :--- |
| **Target Screens** | `VISTA.PointOfSale` `SalesCartControl` & checkout tender workflow | All Procurement, Inventory, Accounting views + POS back-office views (`TransactionHistory`, `CreditManagement`, `DailySummary`, `VatSettings`) |
| **Primary CTA Height** | `>= 44px` (full-width in tender rail) | `32px` (horizontal padding `>= 14px` per side) |
| **Secondary / Danger Button Height** | `34px` | `30px` |
| **`DataGridView` Row / Header Height** | `34px` / `34px` | `30px` / `32px` (compact `26px` rows / `28px` headers permitted on `IncomeStatementControl.dgvStatement` to preserve above-the-fold `Net Income` inside `567px`) |
| **Card Padding / Gutter** | `14px` / `12px` | `14px` / `12px` |
| **Shell Chrome (Sidebar / Top Bar)** | `216px` / `52px` | `216px` / `52px` |
| **Ergonomic Requirements** | Visible shortcut hints (`F2`, `F4`, `F8`, `F12`), barcode-scanner focus flow, managed `SelectionTint` input focus highlight, Grand Total focal display | Right-aligned tabular `₱` columns, above-the-fold `Net Income` in P&L (`<= 567px` on `Owner` shell), plain business copy (zero SQL table names) |

Native WinForms input controls (`TextBox`, `ComboBox`, `DateTimePicker`, `NumericUpDown`) retain native Windows 11 Visual Styles borders (`BorderStyle.FixedSingle` / themed focus chrome) and font-driven single-line height (~`24px` at `96 DPI` under `Segoe UI 9.5pt`); custom `WM_NCPAINT` or wrapper-panel borders are prohibited.

### 3. DPI Scaling & Resolution Contract

#### 3.1 Resolution × DPI Support Matrix

`1280×720` is defined as the minimum **logical (96-DPI DIP)** workspace:

| Physical Resolution | Windows Display Scale | Logical Workspace (DIPs) | Mandatory Guarantee |
| :--- | :--- | :--- | :--- |
| `1280×720` | `100%` (`96 DPI`) | `1280×720` | Zero horizontal scroll, zero clipping, zero overlap (Hard Gate) |
| `1600×900` | `125%` (`120 DPI`) | `1280×720` | Zero horizontal scroll, zero clipping, zero overlap (Hard Gate) |
| `1920×1080` | `150%` (`144 DPI`) | `1280×720` | Zero horizontal scroll, zero clipping, zero overlap (Hard Gate) |
| `1920×1080` | `100%` (`96 DPI`) | `1920×1080` | Proportional reflow, zero empty half-screen whitespace or clipping (Hard Gate) |
| `< 1280×720` logical (e.g., `1280×720 @ 150%`) | `150%` | `853×480` | Graceful `AutoScroll` fallback (excluded from zero-scroll gate) |

#### 3.2 WinForms Scaling Rules

*   Every migrated `Form`, `UserControl`, and `Dialog` declares `Me.AutoScaleDimensions = New SizeF(96.0F, 96.0F)` and `Me.AutoScaleMode = AutoScaleMode.Dpi` (enforced deterministically by `DPI_AUTOSCALE_MISSING`).
*   Remove hardcoded `AutoScrollMinSize` assignments from all four `*ShellHelper.vb` content hosts (`PosShellHelper`, `AccountingShellHelper`, `ProcurementShellHelper`, `InventoryShellHelper`) and replace absolute intra-pane `Point`/`Size` positioning and `Anchor.Right` width-delta patterns inside `TableLayoutPanel` with percentage/AutoSize `TableLayoutPanel`, `FlowLayoutPanel`, and `Dock` layouts.
*   Scale programmatic heights, paddings, grid metrics, and custom `OnPaint` chart geometry (`SpendBarChartControl`, `AccountingTrendBarChartControl`) through pure, stateless `VistaDpiHelper.ScalePx(logicalPx, dpi)`.
*   Every custom `OnPaint` control enables `DoubleBuffered = True` and `ResizeRedraw = True`, wraps temporary GDI+ pens/brushes/paths in `Using`, and extracts chart geometry (`ComputeChartLayout`) into a pure helper unit-tested in its owning test project (`VISTA.Accounting.Tests`, `VISTA.Procurement.Tests`) to prevent title/legend collisions without cross-app interfaces.

### 4. Bounded Code-Only `shared-primitives/UI/` Architecture (`11` UI Files Total)

To preserve zero-DLL 4-app isolation and `Option Strict On` / `TreatWarningsAsErrors=true` safety on `.NET 10`, `shared-primitives/UI/` is bounded to **`11` pure `.vb` files** (zero `.resx` or `.Designer.vb` files; all declaring `Namespace Global.VISTA.Shared.UI`; all public custom-control properties annotated with `<DesignerSerializationVisibility(...)>` or `<DefaultValue(...)>` to prevent `.NET 10` analyzer warning `WFO1000`):

| # | File in `shared-primitives/UI/` | Status | Responsibility |
| :-: | :--- | :--- | :--- |
| 1 | [`ConnectionHealthMonitor.vb`](../../shared-primitives/UI/ConnectionHealthMonitor.vb) | Unchanged | Existing MariaDB health probe |
| 2 | [`WinFormsIdleMonitor.vb`](../../shared-primitives/UI/WinFormsIdleMonitor.vb) | Unchanged | Existing 20-minute idle timeout monitor |
| 3 | [`UiThemePalette.vb`](../../shared-primitives/UI/UiThemePalette.vb) | Upgraded | Fluent Light tokens (`Bg = #F4F6F5`, `SurfaceMuted`, `ReadOnlyBannerText`, semantic badge pairs), `UiDensityProfile` enum, cached static fonts (`TitleFont = 14.0pt`, `HeaderFont = 9.5pt`, `KpiValueFont = 20.0pt`, `SectionHeaderFont = 10.5pt`); preserves legacy constants until post-Phase-5 cleanup |
| 4 | [`DataGridViewAntiSlopExtensions.vb`](../../shared-primitives/UI/DataGridViewAntiSlopExtensions.vb) | Upgraded | Fixes `#0078D7` bleed by setting both `ColumnHeadersDefaultCellStyle.BackColor` and `SelectionBackColor` (plus `AlternatingRowsDefaultCellStyle.BackColor`) to `SurfaceMuted`; adds density- and DPI-aware `ApplyVistaGridStyle(grid, profile)`, `ShowCellToolTips = True`, `AddNotSortableColumn`, `ApplyCurrencyColumn`, `VistaColumnKind` (`CriticalData` vs. `EllipsizableText`), and `ApplyStatusCellStyle` (replaces custom status controls for grid cells) |
| 5 | [`VistaDpiHelper.vb`](../../shared-primitives/UI/VistaDpiHelper.vb) | New (Pure, `Public`) | Pure, stateless `ScalePx`, font-metric minimum row/header height resolvers, and WCAG luminance/contrast helpers (covered at `>= 85%` line coverage across all four `.Tests` projects via [`scripts/test_all.ps1`](../../scripts/test_all.ps1)) |
| 6 | [`VistaControlStyling.vb`](../../shared-primitives/UI/VistaControlStyling.vb) | New (Always Compiled) | Unified `StylePrimaryButton`, `StyleSecondaryButton`, `StyleDangerButton`, `StyleNavButton`, `CreateSidebarNavFlow`, `CreateMetricCard` factory, `StyleReadOnlyBanner`, `AttachPosFocusTint`, and promoted managed `UiPreviewContext` (`IsPreviewMode`, `ShowWarning`, `ConsumeSuppressedMessageBoxes`) replacing duplicated `*ShellHelper` button/warning code with zero Win32 P/Invoke |
| 7 | [`VistaSurfacePrimitives.vb`](../../shared-primitives/UI/VistaSurfacePrimitives.vb) | New | Two double-buffered, zero-`.resx` surface controls (`WFO1000`-annotated): `VistaCardPanel` (`1px` `Border` outline + optional `3px` semantic left accent stripe + DPI-scaled padding) and `VistaStateOverlay` (shared empty, inline error, and loading overlay with plain-English message + recovery action button) |
| 8 | [`VistaLayoutAuditor.vb`](../../shared-primitives/UI/VistaLayoutAuditor.vb) | New (`#If DEBUG`, `Public`) | Canonical Layer-1 deterministic auditor, batch runner (`RunBatch` with async load hook and frozen `ManilaBusinessClock`), and `audit-report.json` serializer (excluded from Release compilation by `#If DEBUG`) |
| 9 | [`NotificationItemDto.vb`](../../shared-primitives/UI/NotificationItemDto.vb) | Added (Capstone) | Pure notification DTO (`Title`, `Detail`, `Severity`, `TargetTabKey`, `TargetSubTabKey`) and `NotificationSeverity` enum |
| 10 | [`NotificationBellControl.vb`](../../shared-primitives/UI/NotificationBellControl.vb) | Added (Capstone) | Code-only `UserControl` header bell with severity contrast (`Danger` / `WarningText` `#92400E` / `Muted`) and tab/sub-tab deep-link menu |
| 11 | [`ReportPreviewDialog.vb`](../../shared-primitives/UI/ReportPreviewDialog.vb) | Added (Capstone) | Shared zero-`.resx` A4 PDF preview `Form` (`880×600`, page navigation, Print, Save PDF) replacing Accounting's local `.resx` dialog |

Total canonical primitives across `shared-primitives/` stand at `35` files (`11` in `shared-primitives/UI/`). [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1) reports manifest counts dynamically, while [`docs/designs/vista_4app_architecture.md`](vista_4app_architecture.md) §7 remains the sole prose enumeration of the manifest.

### 5. Layer-1 Deterministic Batch Auditor & Preview Pipeline

#### 5.1 Single-Process Batch Capture, Clock Freezing & Preview Normalization

*   Each executable keeps a thin `#If DEBUG` dispatch hook in `Program.vb` delegating to a dedicated `Preview/PreviewHarness.vb` (removing preview store doubles from production startup files and removing legacy `--preview-screen=`).
*   `Program.vb` checks `--preview-batch=<manifest.json>` **before** calling `Application.SetHighDpiMode` and `Application.SetDefaultFont`. For preview batch runs, it sets `Application.SetHighDpiMode(HighDpiMode.DpiUnaware)` prior to handle creation so all 100%-DPI captures render deterministically at `96 DPI` regardless of host laptop scaling.
*   Each executable boots **once** (`4` total process launches across the suite). Before instantiating forms, `VistaLayoutAuditor.RunBatch` freezes [`ManilaBusinessClock`](../../shared-primitives/Data/ManilaBusinessClock.vb) via `SetUtcNowProvider` to `2026-12-02T06:00:00Z` (resetting in `Finally`), enables `UiPreviewContext.IsPreviewMode = True`, clears `SessionContext` (active authenticated user/role state), invokes the optional `awaitLoad` callback (waiting on `InitialLoadTask` across all 4 modules' async shells and dialogs — including `ReceiptPreviewDialog`, `CreditAccountHistoryDialog`, `CreditCustomerPickerDialog`, `SalesReturnDialog`, `FinancialPeriodsDialog`, `PriceChangeAlertsDialog`, `PriceHistoryDialog`, `CategoryEditorDialog`, and `ProductEditorDialog`), captures PNG + audit telemetry, and disposes each `Form`.
*   High-DPI scaling at `125%` (`1600×900`) and `150%` (`1920×1080`) is verified through three complementary layers rather than a synthetic `DpiUnaware` scaling simulator: (1) `DPI_AUTOSCALE_MISSING` enforcing `AutoScaleMode.Dpi` + `(96, 96)` in Layer 1, (2) offline xUnit tests on `VistaDpiHelper` at `96`/`120`/`144` DPI, and (3) a per-phase manual live Windows `125%`/`150%` smoke-check.

#### 5.2 Anti-Bloat Capture Matrix & Scoped CLI

[`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) supports optional filters (`-Module`, `-Screen`, `-State`, `[switch]$SkipModals`) for fast inner-loop editing while capturing all four modules and all modals by default before commit (Gate 4 stays 100% offline with zero LLM calls):

| Target Kind | Coverage Scope | Capture Dimensions & Filename Pattern |
| :--- | :--- | :--- |
| `Screen` | All **`49`** non-login main shells (`13`) and hosted `UserControl`s (`36`) across the 4 apps | `1280×720` and `1920×1080` (`<prefix>_<Screen>_<W>x<H>.png`) |
| `Dialog` | All **`48`** non-login modal dialogs + **`4`** `LoginForm`s (`idle`, `rotation`, `error` states) | Natural `Form.ClientSize` at 100% DPI (`<= 960×640`, never stretched; `<prefix>_<Dialog>_natural.png`, `<prefix>_LoginForm_<state>_natural.png`) |
| `State` | `1–2` representative grid/dashboard screens per app in `empty` and `error` states via `VistaStateOverlay` | `1280×720` (`<prefix>_<Control>_<state>_1280x720.png`) |

#### 5.3 Per-App Strictness Ratchet & Named Audit Rules

Each module entry in [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) declares `AuditProfile = 'Baseline' | 'Strict'`. Phase 1 left all four apps on `Baseline` (logging strict findings into `strictTelemetryViolations` as non-failing telemetry); Phases 2–5 flipped each app atomically to `Strict` and registered its modals and states (all four modules now enforce `AuditProfile = 'Strict'`).

| Rule ID | Tier | Check & Exemption Contract |
| :--- | :--- | :--- |
| `PREVIEW_EXCEPTION` | `Baseline` | Fails if form/control instantiation, `awaitLoad`, or rendering throws an unhandled exception during batch capture. |
| `GRID_HSCROLL` | `Baseline` | Fails if any `DataGridView` displays a visible `HScrollBar`. |
| `GRID_COL_HIDDEN` | `Baseline` | Fails if `DisplayedColumnCount(False) < visibleColumnCount`. |
| `SIBLING_OVERLAP` | `Baseline` | Fails if non-docked visible siblings intersect inside the same parent. |
| `LABEL_WIDTH_CLIP` | `Baseline` | Fails if `AutoSize` `Label.Right > parent.ClientSize.Width`, single-line non-`AutoSize` `PreferredWidth > lbl.Width`, or multi-line non-`AutoSize` `GetPreferredSize(lbl.Width, 0).Height > lbl.Height`. |
| `DPI_AUTOSCALE_MISSING` | `Strict` | Fails if a migrated `Form` or `UserControl` omits `AutoScaleMode = AutoScaleMode.Dpi` or `AutoScaleDimensions = (96.0F, 96.0F)` (exempts framework-internal `ContainerControl`s such as `SplitContainer` / `ToolStrip` containers). |
| `BTN_TEXT_CLIP` | `Strict` | Fails if `Button` text measured with `TextRenderer.MeasureText(..., NoPrefix)` + horizontal chrome padding (`12px`) exceeds `ClientSize.Width` or height exceeds `ClientSize.Height`. |
| `RADIO_CHECK_CLIP` | `Strict` | Fails if `RadioButton`/`CheckBox` text + indicator glyph allowance (`20px`) exceeds `ClientSize.Width` or vertical height clips. |
| `TAB_HEADER_CLIP` | `Strict` | Fails if any `TabControl` tab caption exceeds `GetTabRect(i).Width - 8`. |
| `STATUS_STRIP_OVERFLOW` | `Strict` | Fails if any `StatusStrip` item overflows (`Placement = Overflow` or right bound exceeds strip width). |
| `LABEL_VERTICAL_CLIP` | `Strict` | Fails if `TextRenderer.MeasureText(lbl.Text, lbl.Font).Height > lbl.ClientSize.Height` on single-line labels (or `GetPreferredSize(lbl.Width, 0).Height > lbl.ClientSize.Height` on multi-line labels). |
| `CHILD_BOUNDS_OVERFLOW` | `Strict` | Fails if any visible child exceeds parent `ClientSize.Width`, or exceeds `ClientSize.Height` when `parent.AutoScroll = False`. |
| `CONTAINER_HSCROLL` | `Strict` | Fails if any `ScrollableControl` has `HorizontalScroll.Visible = True` or `DisplayRectangle.Width > ClientSize.Width`. |
| `GRID_HEADER_CLIP` | `Strict` | Fails if `DataGridView` header text + `8px` padding exceeds `col.Width`. |
| `GRID_HEADER_BLEED` | `Strict` | Audits `DataGridView.ColumnHeadersDefaultCellStyle` (never row styles): fails if `EnableHeadersVisualStyles = True` or `SelectionBackColor <> BackColor`. |
| `GRID_CRITICAL_CELL_TRUNCATION` | `Strict` | Untagged text columns default to `CriticalData` (hard-fail if formatted text + `8px` padding exceeds `col.Width`); skips `CheckBox`, `Button`, `ComboBox`, and empty cells; `EllipsizableText` columns permit ellipsis with `ShowCellToolTips = True`. |
| `DIALOG_SIZE_BUDGET` | `Strict` | Fails if a `Dialog` target exceeds `ClientSize` `960×640` at 100% DPI (supersedes `vista_inventory.md`'s legacy `<= 995px` cap in Phase 5). |
| `CONTROL_UNNAMED` | `Strict` | Fails if any visible control has empty `.Name`, skipping framework-owned internal children of composite controls (`DataGridView`, `NumericUpDown`, `DomainUpDown`, `DateTimePicker`, `TrackBar`, `ToolStrip`, `StatusStrip`, `MenuStrip`, `SplitContainer`). |
| `PREVIEW_MESSAGEBOX_TRAP` | `Strict` | Fails if `UiPreviewContext.ConsumeSuppressedMessageBoxes()` reports any suppressed warning/popup during capture (screens must render inline via `VistaStateOverlay`). |

Every run writes `artifacts/ui-previews/audit-report.json` (gitignored); scoped `-Module`/`-Screen` runs merge/replace only matching entries while preserving untouched records.

### 6. Layer-2 Project-Local WinForms Taste Skill & Visual Critic Workflow

*   **Git-Versioned Skill Layout (`.agents/skills/vista-winforms-design/`, `3` Files):**
    *   `SKILL.md` (`<= 250` lines): Authoring entry point linking to Document 7 and [`shared-primitives/UI/UiThemePalette.vb`](../../shared-primitives/UI/UiThemePalette.vb); encodes WinForms anti-slop bans, reusable VB.NET layout patterns (`AutoScaleMode.Dpi`, `TableLayoutPanel`, `VistaCardPanel`, `VistaStateOverlay`, `ApplyStatusCellStyle`, `VistaColumnKind`), Filipino agri-retail counter ergonomics, the mandatory Layer-1 -> Layer-2 workflow, and the separate opt-in manual advisory section.
    *   `references/visual_critic_rubric.md`: Blind subagent prompt template and closed binary pass/fail checklist.
    *   `references/ux_advisory_rubric.md`: Opt-in, non-blocking UX/craft advisory rubric (strictly outside the two-layer gate; never auto-runs or blocks commits).
*   **Phase-Scoped Visual Critic Execution (Agent-Orchestrated Workflow Step):**
    1.  **Hard Precondition:** `artifacts/ui-previews/audit-report.json` reports `0` violations for the active `-Module`/`-Screen` scope.
    2.  **Stateless Scope & Batch Cap:** Layer 2 maintains no stateful PNG hash cache (only the separate opt-in UX/craft advisory pass persists human triage decisions). For Layer 2, the AI agent orchestrator reads the active phase's captured PNG paths (main screens, modals, and representative states) directly from `audit-report.json` and dispatches them in batches of **`4–6` PNGs max** to a fresh-context Visual Critic subagent so raw screenshot payloads never enter the main session.
    3.  **Blind Isolation & Convergence Cap:** Pass zero author rationale or commit diff — only PNG paths, each target's `densityProfile` and `userJob` from `audit-report.json`, and `visual_critic_rubric.md`. Findings must cite `(Screen, Region, Severity, Defect, Fix)`. Only `BLOCKER` and `MAJOR` block phase completion; `NIT` is advisory; the critic cannot override Tier-1 `BIR`, `RBAC`, or `1280×720` contracts; cap at **`2` critique-fix iterations** per screen before human tie-break.
    4.  **Graduation Loop:** Any recurring structural defect class caught across `>= 2` screens graduates into a deterministic Layer-1 rule in `VistaLayoutAuditor.vb`.

### 7. Workspace Governance Integration

*   **[`GEMINI.md`](../../GEMINI.md):** Add concise pointer rows (`<= 500` bytes net addition, staying within the `24,000`-byte cap) referencing Document 7 and the WinForms Taste Skill; update §2.4 (`Documents 1–6` -> `Documents 1–7`), §4.1 (`26px`/`28px` -> density presets in Document 7), and remove hardcoded `21`-file counts.
*   **[`docs/designs/vista_4app_architecture.md`](vista_4app_architecture.md), [`docs/designs/SITEMAP.md`](SITEMAP.md), and [`docs/README.md`](../README.md):** Update Document 1 §7 manifest to `35` primitives, update `of 6` -> `of 7` across SITEMAP/Document 1, remove stale `"modal dialog preview harnesses omitted"` clauses, and summarize preview target counts (`175` PNGs) in [`docs/README.md`](../README.md) §3.
*   **[`scripts/verify_docs_links.ps1`](../../scripts/verify_docs_links.ps1):** Extend relative link and `#anchor` checks to `.agents/skills/**/*.md` without requiring SITEMAP registration.
*   **Phased Rollout Boundaries:** Phase 1 (Foundation) owns Document 7 finalization, the WinForms Taste Skill, `shared-primitives/UI/` updates, batch `VistaLayoutAuditor` (`Baseline`), and script/doc governance updates. Phases 2–5 (`VISTA.PointOfSale` -> `VISTA.Accounting` -> `VISTA.Procurement` -> `VISTA.Inventory`) modify only their own `src/VISTA.<App>/` directory, their module entry in [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1), and their module spec.

--------------------------------------------------------------------------------

## Alternatives Considered

Eight architectural alternatives were evaluated against `.NET 10` VB.NET strictness (`Option Strict On`, `TreatWarningsAsErrors=true`), four-app zero-DLL isolation, WinForms `DrawToBitmap` preview fidelity, and long-term maintainability:

### Alternative A: Adopt `AntdUI` (Apache-2.0 `.NET 10` WinForms NuGet UI Library)

*   **Pros:** Permissive Apache-2.0 license; pure GDI+ vector components with pre-built dashboard widgets.
*   **Cons:** `AntdUI.Table`, `Button`, `Input`, and `Select` inherit from `AntdUI.IControl` instead of native WinForms `DataGridView`/`Button`/`TextBox`, forcing a rewrite of `49` screens, `48` modal dialogs, `4` `LoginForm`s, event handlers, and grid bindings; breaks `DataGridView`-based layout inspection in `VistaLayoutAuditor`; layered shadow popovers risk blank or corrupted off-screen `DrawToBitmap` captures; implements Ant Design web styling rather than Windows 11 Fluent Light; relies on C#-first APIs with rapid minor-version churn and Chinese-primary documentation.
*   **Reason for Rejection:** High rewrite and debugging cost across four strict VB.NET executables, visual incompatibility with Windows 11 Fluent Light, and loss of native `DataGridView`/auditor compatibility.

### Alternative B: Adopt `Krypton.Toolkit` (BSD-3-Clause `.NET 10` WinForms NuGet UI Suite)

*   **Pros:** Permissive BSD-3-Clause license; supports `net10.0-windows`; `KryptonDataGridView` inherits from native `DataGridView`.
*   **Cons:** Built around Microsoft Office Ribbon themes rather than Windows 11 Fluent Light; swaps base types (`KryptonForm`, `KryptonButton`, `KryptonTextBox`, `KryptonComboBox`) and injects verbose `StateCommon`/`StateNormal` boilerplate into `.Designer.vb` files; adds multi-megabyte assemblies to all four standalone executables; custom non-client chrome conflicts with `FormBorderStyle.None` + `DrawToBitmap` captures.
*   **Reason for Rejection:** Heavy binary footprint and `.Designer.vb` serialization churn for styling achievable directly with `11` bounded stock-WinForms primitives.

### Alternative C: Build a Full Custom GDI+ Widget Library Inside `shared-primitives/UI/`

*   **Pros:** Zero external NuGet dependencies and total pixel-level visual control.
*   **Cons:** Re-implementing inputs, dropdowns, tabs, and data grids in custom GDI+ causes repaint flicker, breaks native keyboard/barcode accessibility and WinForms Designer round-tripping, risks Windows `10,000` GDI handle exhaustion during long POS shifts, and duplicates large widget code four ways across solutions.
*   **Reason for Rejection:** Stock `.NET 10` WinForms controls paired with `VistaCardPanel`, `VistaStateOverlay`, and shared stylers achieve Windows 11 Fluent Light hierarchy without widget-library maintenance debt.

### Alternative D: Rely Solely on a Web-Derived Design-Taste Skill + Same-Session Visual Inspection

*   **Pros:** Zero code changes to `shared-primitives/UI/` or [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1).
*   **Cons:** Web CSS/React skills do not map to WinForms GDI+ layouts; same-context self-review introduced confirmation bias and approved objectively clipped and `#0078D7`-bleeding screenshots.
*   **Reason for Rejection:** Cannot prevent DPI scaling defects, objective layout regressions, or confirmation bias in same-context self-review.

### Alternative E: Keep Per-Screen Cold Process Spawns & Send All Captures to One Visual Critic Subagent

*   **Pros:** Reuses [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1)'s existing per-screen CLI loop without batch refactoring.
*   **Cons:** Expanding coverage from `42` targets (`84` process launches) to `49` screens (`98` PNGs) + `48` modals + `4` `LoginForm` state sets (`12` PNGs) + `9` state targets (`8` controls × `2` `empty`/`error` + `DailySummaryControl` `references` = `17` PNGs; `175` PNGs total) multiplies cold `.NET 10` process launches past `150+` per run; sending an entire app's `35–59` PNGs into one Visual Critic subagent inflates vision token cost and degrades recall across middle images.
*   **Reason for Rejection:** Single-process batch capture (`4` launches total) paired with phase-scoped `4–6` PNG Visual Critic batches keeps both execution latency and vision token cost bounded.

### Alternative F: Tighten `ValidateControlTree` Globally Across All 4 Apps in Phase 1 (Foundation)

*   **Pros:** Eliminates temporary dual-profile branching (`Baseline` vs. `Strict`) in `VistaLayoutAuditor.vb`.
*   **Cons:** Immediately fails Gate 4 ([`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1)) on all un-migrated apps during Phase 1, blocking the mandatory atomic commit protocol in [`GEMINI.md`](../../GEMINI.md) §2.2 and forcing a simultaneous four-app migration.
*   **Reason for Rejection:** Per-app `Baseline` -> `Strict` ratcheting preserves green Gate 4 across all five phases while preventing regressions in every completed app.

### Alternative G: Capture All `49` Main Screens × `3` Synthetic States (`populated`/`empty`/`error`)

*   **Pros:** Visual snapshot of every screen in every empty and error permutation.
*   **Cons:** Adds `92` redundant synthetic preview-stub variants across four `PreviewHarness.vb` files to re-verify the same `VistaStateOverlay` component.
*   **Reason for Rejection:** Natural-size capture of all `48` modals, `4` `LoginForm` state sets, and `1–2` representative empty/error screens per app exercises `VistaStateOverlay` without redundant fixture overhead.

### Alternative H: Embed Verifiable UI Design System Tokens Inside `vista_4app_architecture.md`

*   **Pros:** Keeps the living specification suite at `6` documents instead of `7`.
*   **Cons:** Overloads [`docs/designs/vista_4app_architecture.md`](vista_4app_architecture.md) (already `506` lines covering topology, MariaDB concurrency, RBAC, and VAT/P&L math) with Fluent Light tokens, DPI matrices, and two-layer visual audit contracts.
*   **Reason for Rejection:** A dedicated Document 7 ([`docs/designs/vista_design_system.md`](vista_design_system.md), registered in [`docs/designs/SITEMAP.md`](SITEMAP.md)) isolates the UI contract referenced by the WinForms Taste Skill and all four module specs.

--------------------------------------------------------------------------------

## Non-Functional Requirements

*   **Runtime Stability & GDI+ Handle Discipline:** Windows caps GDI handles at `10,000` per process. All shared fonts in [`shared-primitives/UI/UiThemePalette.vb`](../../shared-primitives/UI/UiThemePalette.vb) are cached static read-only instances; every `OnPaint` override in `VistaSurfacePrimitives.vb`, `SpendBarChartControl`, and `AccountingTrendBarChartControl` uses `DoubleBuffered = True`, `ResizeRedraw = True`, and `Using`-scoped pens, brushes, and paths. Zero `Timer`-driven animations are permitted.
*   **Release Binary Hygiene:** `VistaLayoutAuditor.vb` and per-app `Preview/PreviewHarness.vb` compile inside `#If DEBUG` blocks, excluded from `Release` compilation ([`scripts/build_all.ps1`](../../scripts/build_all.ps1)). Only the thin managed `UiPreviewContext` (`IsPreviewMode`/`ShowWarning`) helper in `VistaControlStyling.vb` compiles into Release.
*   **Verification Latency & Token Budget:** Full 4-app Layer-1 batch capture completes in `4` process launches (target `< 20` seconds excluding `dotnet build`), while scoped `-Module`/`-Screen` runs target `< 5` seconds excluding build. Layer-2 Visual Critic invocations incur `0` tokens when Layer 1 fails, cap batches at `4–6` PNGs, and cap fix-critique loops at `2` iterations per screen.
*   **Rollout & Rollback Safety:** Phase 1 preserves legacy `TitleFont = 14.0pt`, `GridRowHeight = 26`, `GridHeaderHeight = 28`, and semantic fields while updating `Bg = #F4F6F5` (color-only) and `HeaderFont = 9.5pt` (narrower than `10.0pt`), keeping all four apps passing `Baseline`. Phases 2–5 (`VISTA.PointOfSale` -> `VISTA.Accounting` -> `VISTA.Procurement` -> `VISTA.Inventory`) modify only their own `src/VISTA.<App>/` tree, their module block in [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1), and their module spec, allowing any app phase to roll back via `git revert` without breaking Gate 1 SHA-256 parity across the remaining three solutions.
*   **Counter Accessibility & Keyboard Ergonomics:** Enforce `>= 4.5:1` text contrast and `>= 3.0:1` interactive CTA/status contrast, deterministic `TabIndex` order, `AcceptButton`/`CancelButton` dialog wiring, and visible shortcut hints (`F2`, `F4`, `F8`, `F12`) for USB barcode-scanner and keyboard-first operation.

--------------------------------------------------------------------------------

## Risks & Mitigations

| Risk / Constraint | Category | Failure Mode | Mitigation |
| :--- | :--- | :--- | :--- |
| **`DpiUnaware` capture vs. live Windows `PerMonitorV2` scaling** | Technical | Headless `96 DPI` preview captures cannot verify native Win32 scrollbar widths, `ComboBox` dropdown arrows, or OS font hinting at `125%`/`150%` scaling. | Enforce `DPI_AUTOSCALE_MISSING` (`AutoScaleMode.Dpi` + `(96, 96)`) in Layer 1, unit-test `VistaDpiHelper` at `96`/`120`/`144` DPI in xUnit, and execute a measurable live Windows `125%`/`150%` smoke-check at the end of Phases 2–5. |
| **Unguarded `MessageBox.Show` calls inside single-process batch runs** | Operational | A forgotten direct `MessageBox.Show` pops a blocking modal dialog and stalls an entire module batch. | Route all user-facing warnings through always-compiled `UiPreviewContext.ShowWarning` (triggering `PREVIEW_MESSAGEBOX_TRAP` in preview mode) and retain [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1)'s `60000`ms process timeout/kill guard. |
| **`.NET 10` `WFO1000` Designer warnings under `TreatWarningsAsErrors`** | Technical | Adding public properties to `VistaCardPanel` or `VistaStateOverlay` without serialization attributes fails Gate 2 ([`scripts/build_all.ps1`](../../scripts/build_all.ps1)). | Require explicit `<DesignerSerializationVisibility(...)>` or `<DefaultValue(...)>` on every public property in `VistaSurfacePrimitives.vb`, verified by Release build Gate 2. |
| **Phase-1 shared palette regressions on un-migrated apps** | Rollout | Changing font metrics or grid header colors in `shared-primitives/UI/` can widen labels or trip `GRID_HEADER_BLEED` on apps 2–4 before their migration phase. | Keep `TitleFont = 14.0pt`, shrink `HeaderFont` to `9.5pt`, set both `BackColor` and `SelectionBackColor` on `ColumnHeadersDefaultCellStyle` to `SurfaceMuted`, and gate Phase 1 on all four apps passing `Baseline`. |
| **Layer-2 Visual Critic non-determinism or cosmetic churn** | Scalability / Token Budget | Unbounded critique loops waste vision tokens or propose layout edits that conflict with Tier-1 `BIR`/`RBAC`/`1280×720` contracts. | Gate Layer 2 behind `0` Layer-1 violations, scope strictly to the active `-Module`/`-Screen` in `4–6` PNG batches, enforce `BLOCKER`/`MAJOR`-only blocking with a `2`-iteration cap, and graduate recurring catches to Layer 1. |

--------------------------------------------------------------------------------

## Additional Resources

*   [`GEMINI.md`](../../GEMINI.md) — Workspace governance, five verification gates, compiler invariants, and Tier-1/2/3 drift triage protocol.
*   [`docs/designs/vista_4app_architecture.md`](vista_4app_architecture.md) — Document 1 (System Hub), 4-app zero-DLL topology, and canonical `shared-primitives/` manifest.
*   [`docs/designs/SITEMAP.md`](SITEMAP.md) — Living specification discovery registry.
*   [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1), [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1), [`scripts/test_all.ps1`](../../scripts/test_all.ps1), [`scripts/build_all.ps1`](../../scripts/build_all.ps1), and [`scripts/verify_docs_links.ps1`](../../scripts/verify_docs_links.ps1) — Automated verification gates.
*   Non-normative design-engineering influences adapted into WinForms authoring rules (excluding web CSS/motion): `Impeccable`, `Taste Skill`, `Emil Design Engineering`, `Vercel Web Design Guidelines`, `Anthropic Frontend Design`, and `google-gemini/demolab` (`gemini-frontend-design`).

## Future Improvements

*   **Post-Phase-5 Legacy Token & Baseline Ratchet Cleanup:** Once all four apps pass under `AuditProfile = 'Strict'`, remove deprecated legacy `26px`/`28px` constants from [`shared-primitives/UI/UiThemePalette.vb`](../../shared-primitives/UI/UiThemePalette.vb) and delete the `Baseline` fallback branch from `VistaLayoutAuditor.vb`.
*   **True High-DPI CI Runner:** Add an optional self-hosted Windows virtual-display CI job running native `125%` and `150%` OS scaling to automate the manual per-phase live Windows DPI smoke-check.

--------------------------------------------------------------------------------

## Detailed Implementation Plan

Work executed in **five sequential phases** (Phase 1 Foundation followed by four independent per-app migration phases), with one atomic local commit per completed phase after all required verification gates passed. Every file in `shared-primitives/UI/` is pure VB.NET (`Option Strict On`, `Option Explicit On`, `Option Compare Binary`, zero `.resx`, `Namespace Global.VISTA.Shared.UI`) and mirrored to all four `src/VISTA.<App>/VISTA.<App>/Shared/UI/` trees via [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1) `-Sync`. All planned files have been created and linked relative to `docs/designs/`.

### Phase 1: Foundation — Shared UI Primitives, WinForms Taste Skill, Batch Auditor & Governance

#### 1. Shared UI Primitives (`shared-primitives/UI/`, Mirrored to All 4 `src/VISTA.<App>/VISTA.<App>/Shared/UI/` Trees)

1.  **[`shared-primitives/UI/UiThemePalette.vb`](../../shared-primitives/UI/UiThemePalette.vb) (Modify):**
    *   **Scope:** Shared Fluent Light color, semantic badge, font, and density tokens.
    *   **Proposed Changes:** Update `Bg = #F4F6F5` and `HeaderFont = 9.5F Bold`; keep `TitleFont = 14.0F Bold`, `Surface`, `Border`, `Text`, `Muted`, `Danger`, `Warning`, `Success`, `ReadOnlyBannerBg`, `GridRowHeight = 26`, and `GridHeaderHeight = 28` intact. Add `Public Enum UiDensityProfile` (`PosCounter`, `ErpOperational`), new tokens (`SurfaceMuted = #F8FAFC`, `SelectionTint = #E2F0E8`, `SuccessBg`/`SuccessText`, `WarningBg`/`WarningText`, `DangerBg`/`DangerText`, `InfoBg`/`InfoText`, `ReadOnlyBannerText = #78350F`), and cached static fonts (`KpiValueFont = 20.0F Bold`, `SectionHeaderFont = 10.5F Bold`).
2.  **[`shared-primitives/UI/DataGridViewAntiSlopExtensions.vb`](../../shared-primitives/UI/DataGridViewAntiSlopExtensions.vb) (Modify):**
    *   **Scope:** Shared `DataGridView` theme, status cell styling, and column semantics.
    *   **Proposed Changes:** Fix `#0078D7` header bleed by setting both `ColumnHeadersDefaultCellStyle.BackColor = UiThemePalette.SurfaceMuted` and `ColumnHeadersDefaultCellStyle.SelectionBackColor = UiThemePalette.SurfaceMuted`, `SelectionForeColor = UiThemePalette.Text`, and `AlternatingRowsDefaultCellStyle.BackColor = UiThemePalette.SurfaceMuted`. Add `Public Enum VistaColumnKind` (`CriticalData`, `EllipsizableText`), `Public Enum VistaStatusTone` (`Success`, `Warning`, `Danger`, `Info`), density- and DPI-aware overload `ApplyVistaGridStyle(grid As DataGridView, profile As UiDensityProfile)`, `ShowCellToolTips = True`, `AddNotSortableColumn(grid, name, headerText, fillWeightOrWidth, Optional kind = VistaColumnKind.CriticalData)` + `AddNotSortableColumn(grid, col, Optional kind = VistaColumnKind.CriticalData)`, `TagColumnKind(col, kind)` (storing `VistaColumnKind` in `col.Tag`), `ApplyCurrencyColumn(col)` (tags `CriticalData`, right-aligns both `DefaultCellStyle.Alignment` and `HeaderCell.Style.Alignment`, sets `Format = "₱#,##0.00"` without breaking pre-formatted string cells), and `ApplyStatusCellStyle(cell As DataGridViewCell, tone As VistaStatusTone)`.
3.  **[`VistaDpiHelper.vb`](../../shared-primitives/UI/VistaDpiHelper.vb) (Create — Pure `Public` Static Helper):**
    *   **Scope:** Pure, stateless DPI scaling math and WCAG 2.1 contrast helpers (`Public` accessibility so all four `.Tests` projects can invoke it without `<InternalsVisibleTo>`).
    *   **Proposed Changes:** Implement `Public NotInheritable Class VistaDpiHelper` with `ScalePx(logicalPx As Integer, dpi As Integer) As Integer` (`dpi <= 0 -> 96`, `logicalPx <= 0 -> 0`, positive values clamped `>= 1`, `MidpointRounding.AwayFromZero`), `ScalePx(logicalPx As Integer, ctrl As Control) As Integer`, `ResolveGridRowHeight(profile As UiDensityProfile, dpi As Integer, fontHeightPx As Integer) As Integer` (`Math.Max(ScalePx(baseRow, dpi), fontHeightPx + ScalePx(8, dpi))`), `ResolveGridHeaderHeight(profile As UiDensityProfile, dpi As Integer, fontHeightPx As Integer) As Integer`, `ComputeContrastRatio(foreground As Color, background As Color) As Double` (WCAG 2.1 sRGB linearization threshold `0.04045`), `MeetsTextContrast(fg, bg) As Boolean` (`>= 4.5`), and `MeetsUiContrast(fg, bg) As Boolean` (`>= 3.0`). Zero mutable static state.
4.  **[`VistaControlStyling.vb`](../../shared-primitives/UI/VistaControlStyling.vb) (Create — Always Compiled `Public` Module):**
    *   **Scope:** Unified WinForms control stylers, KPI card factory, and always-compiled preview `MessageBox` suppression.
    *   **Proposed Changes:** Implement `StylePrimaryButton(btn, Optional profile = ErpOperational)`, `StyleSecondaryButton(btn, Optional profile = ErpOperational)`, `StyleDangerButton(btn, Optional profile = ErpOperational)` (setting `FlatStyle = FlatStyle.Flat`, `FlatAppearance.BorderSize`, `MouseOverBackColor`, `Padding`, `Height`, `UseMnemonic = False`, `AutoEllipsis = False`, `Cursor = Cursors.Hand`), `StyleNavButton(btn, isActive)`, `CreateSidebarNavFlow(hostPanel) As FlowLayoutPanel`, `CreateMetricCard(namePrefix, title, valueText, Optional subtitle = "", Optional accentColor = Nothing) As VistaCardPanel`, `StyleReadOnlyBanner(pnl, lbl)`, `AttachPosFocusTint(ctrl As Control)` (managed `Enter`/`Leave` `SelectionTint` background highlight for `PosCounter`), and `UiPreviewContext` (`Public Property IsPreviewMode As Boolean`, `Public Sub ShowWarning(owner As IWin32Window, message As String, caption As String)` routing to `MessageBox.Show` in normal execution or recording a suppressed-warning entry when `IsPreviewMode = True`, and `Public Function ConsumeSuppressedMessageBoxes() As IReadOnlyList(Of String)`).
5.  **[`VistaSurfacePrimitives.vb`](../../shared-primitives/UI/VistaSurfacePrimitives.vb) (Create — Zero-`.resx` Controls):**
    *   **Scope:** Two double-buffered, `WFO1000`-safe surface controls (every public property annotated with `<DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>` or `<DefaultValue(...)>`).
    *   **Proposed Changes:**
        *   `VistaCardPanel` (`Inherits Panel`): `DoubleBuffered = True`, `ResizeRedraw = True`, paints `1px` `UiThemePalette.Border` outline, optional `3px` left accent stripe (`AccentColor As Color?`), and DPI-scaled internal padding (`CardPaddingLogical As Integer`).
        *   `VistaStateOverlay` (`Inherits Panel`): `Public Enum VistaOverlayKind` (`Hidden`, `Empty`, `Error`, `Loading`); `CurrentKind As VistaOverlayKind`; `ShowEmpty(title, detail, Optional actionText, Optional onAction)`, `ShowError(title, detail, Optional actionText, Optional onAction)`, `ShowLoading(message)`, `HideOverlay()`; centered `TableLayoutPanel` hosting plain-English heading, description, and optional recovery button.
6.  **[`VistaLayoutAuditor.vb`](../../shared-primitives/UI/VistaLayoutAuditor.vb) (Create — `#If DEBUG`, `Public`):**
    *   **Scope:** Canonical Layer-1 deterministic auditor (`Public` types compiled inside `#If DEBUG`).
    *   **Proposed Changes:** Implement `Public Enum AuditProfile` (`Baseline`, `Strict`), `Public Enum PreviewKind` (`Screen`, `Dialog`, `State`), JSON DTOs (`PreviewBatchManifest`: `{ moduleName, auditProfile, reportOutputPath, entries: [{ key, kind, state, width, height, outputPath, densityProfile, userJob }] }`; `AuditReportDto`: `{ generatedAtUtc, results: [{ module, screen, kind, state, resolution, densityProfile, userJob, passed, outputPath, violations: [{ ruleId, severity, controlPath, controlType, text, measured, limit, bounds }], strictTelemetryViolations: [...] }] }`, camelCase JSON, string enums), `RunBatch(manifestPath As String, factory As Func(Of PreviewBatchEntry, Form), Optional awaitLoad As Action(Of Form) = Nothing) As Integer` (freezes [`ManilaBusinessClock`](../../shared-primitives/Data/ManilaBusinessClock.vb) to `2026-12-02T06:00:00Z` with `Finally` reset, sets `UiPreviewContext.IsPreviewMode = True`, resets `SessionContext`, awaits `awaitLoad`, runs `ValidateFormLayout`, captures `DrawToBitmap`, disposes each `Form`), and `ValidateFormLayout(root As Control, profile As AuditProfile, kind As PreviewKind) As List(Of AuditViolation)` implementing all `Baseline` (`PREVIEW_EXCEPTION` + `4` layout rules) and `14` `Strict` rules in §5.3 (with composite-control recursion exemptions).

#### 2. Preview Harnesses & Verification Scripts

7.  **Per-App Entry Points & Preview Harnesses (Modify 4 `Program.vb` + Create 4 `PreviewHarness.vb`):**
    *   Modify [`src/VISTA.PointOfSale/VISTA.PointOfSale/Program.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Program.vb), [`src/VISTA.Accounting/VISTA.Accounting/Program.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Program.vb), [`src/VISTA.Procurement/VISTA.Procurement/Program.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Program.vb), and [`src/VISTA.Inventory/VISTA.Inventory/Program.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Program.vb): parse `--preview-batch=` **before** `Application.SetHighDpiMode` and `Application.SetDefaultFont`; invoke `Application.SetHighDpiMode(HighDpiMode.DpiUnaware)` for batch preview mode; remove legacy `--preview-screen=` and the four duplicated `ValidateControlTree` copies; delegate to `PreviewHarness.RunBatch`.
    *   Created [`VISTA.PointOfSale/Preview/PreviewHarness.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Preview/PreviewHarness.vb), [`VISTA.Accounting/Preview/PreviewHarness.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Preview/PreviewHarness.vb), [`VISTA.Procurement/Preview/PreviewHarness.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Preview/PreviewHarness.vb), and [`VISTA.Inventory/Preview/PreviewHarness.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Preview/PreviewHarness.vb) (`#If DEBUG` only): host declarative screen/modal/state registries, deterministic in-memory sample DTOs/stores derived exclusively from [`ManilaBusinessClock`](../../shared-primitives/Data/ManilaBusinessClock.vb) (zero `DateTime.UtcNow`/`Date.Today`), pass `AwaitPreviewInitialLoad` to `VistaLayoutAuditor.RunBatch` for POS/Accounting shells and async dialogs, and route preview warning suppression through `UiPreviewContext` across all four apps.
8.  **[`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) (Modify):**
    *   **Scope:** Single-process batch orchestrator + scoped CLI + `audit-report.json` merger.
    *   **Proposed Changes:** Added optional parameters `-Module`, `-Screen`, `-State`, `[switch]$SkipModals` (all `48` modals and `4` `LoginForm` state sets included by default); all four modules now enforce `AuditProfile = 'Strict'`; writes one batch manifest JSON per module and launches each Debug `.exe` once (`4` process launches total, retaining `60000`ms timeout); verifies PNG dimensions (`1280×720`/`1920×1080` for `49` `Screen`s; `<= 960×640` natural size for `48` `Dialog`s + `4` `LoginForm`s); merges module results into `artifacts/ui-previews/audit-report.json` (scoped runs replace only matching module/screen entries).
9.  **[`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1) (Modify):**
    *   **Scope:** Expand manifest (`21` -> `35`, including `11` `shared-primitives/UI/` files) and emit dynamic counts.
    *   **Proposed Changes:** Add the `4` new `UI\*.vb` Design System paths (`UiDensityProfile`, `VistaControlStyling`, `VistaDpiHelper`, `VistaLayoutAuditor`) alongside the `3` Capstone UI primitives ([`NotificationItemDto.vb`](../../shared-primitives/UI/NotificationItemDto.vb), [`NotificationBellControl.vb`](../../shared-primitives/UI/NotificationBellControl.vb), [`ReportPreviewDialog.vb`](../../shared-primitives/UI/ReportPreviewDialog.vb)) and `4` base UI primitives (`11` `UI/` files total, `35` manifest total) to `$canonicalRelativePaths`, replace hardcoded `"21/21"` output string with dynamic `$($canonicalRelativePaths.Count)/$($canonicalRelativePaths.Count)`, and run `-Sync` to mirror into all four `src/VISTA.<App>/VISTA.<App>/Shared/UI/` trees.
10. **[`scripts/test_all.ps1`](../../scripts/test_all.ps1) (Modify) + 4 Unit Test Files (Create):**
    *   **Scope:** `>= 85%` offline xUnit coverage on `VistaDpiHelper` + deterministic auditor & contrast tests.
    *   **Proposed Changes:** Add `'VistaDpiHelper'` to `$pureSharedCoveredClasses` in [`scripts/test_all.ps1`](../../scripts/test_all.ps1). Create [`VISTA.PointOfSale.Tests/Shared/VistaDpiHelperTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Shared/VistaDpiHelperTests.vb), [`VISTA.Accounting.Tests/Shared/VistaDpiHelperTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Shared/VistaDpiHelperTests.vb), [`VISTA.Procurement.Tests/Shared/VistaDpiHelperTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Shared/VistaDpiHelperTests.vb), and [`VISTA.Inventory.Tests/Shared/VistaDpiHelperTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Shared/VistaDpiHelperTests.vb) testing:
        *   `ScalePx` (`0`, negative, `1px` clamp, `dpi <= 0` fallback to `96`, `96`/`120`/`144` DPI); `ResolveGridRowHeight`/`ResolveGridHeaderHeight` (`PosCounter` vs. `ErpOperational`, oversized `fontHeightPx` exceeding base floor).
        *   `ComputeContrastRatio` (`#000000` on `#FFFFFF` = `21.0`, identical colors = `1.0`) plus verification that every static `UiThemePalette` text and semantic pill/CTA pair meets `>= 4.5:1` / `>= 3.0:1`.
        *   `#If DEBUG` `VistaLayoutAuditor` tests verifying all `4` `Baseline` and `14` `Strict` rules (`DPI_AUTOSCALE_MISSING`, `BTN_TEXT_CLIP`, `RADIO_CHECK_CLIP`, `TAB_HEADER_CLIP`, `STATUS_STRIP_OVERFLOW`, `LABEL_VERTICAL_CLIP`, `CHILD_BOUNDS_OVERFLOW` with `AutoScroll` exemption, `CONTAINER_HSCROLL`, `GRID_HEADER_CLIP`, `GRID_HEADER_BLEED`, `GRID_CRITICAL_CELL_TRUNCATION` on `CriticalData` vs. `EllipsizableText`, `DIALOG_SIZE_BUDGET`, `CONTROL_UNNAMED` with composite-control exemptions, `PREVIEW_MESSAGEBOX_TRAP`, and `Baseline` telemetry vs. `Strict` failure gating).

#### 3. Project-Local WinForms Taste Skill & Governance Docs

11. **Project-Local WinForms Taste Skill (Create 3 Files):**
    *   `.agents/skills/vista-winforms-design/SKILL.md` (`<= 250` lines): Authoring entry point referencing Document 7 and [`shared-primitives/UI/UiThemePalette.vb`](../../shared-primitives/UI/UiThemePalette.vb), documenting WinForms anti-slop bans, reusable VB.NET layout patterns (`AutoScaleMode.Dpi`, `TableLayoutPanel`, `VistaCardPanel`, `VistaStateOverlay`, `ApplyStatusCellStyle`, `VistaColumnKind`), Filipino agri-retail counter ergonomics, and the Layer-1 -> Layer-2 workflow.
    *   `.agents/skills/vista-winforms-design/references/visual_critic_rubric.md`: Blind subagent prompt template, binary `BLOCKER`/`MAJOR`/`NIT` checklist, `4–6` PNG batch limit, max-`2`-iteration cap, and Tier-1 contract protection clause.
    *   [`ux_advisory_rubric.md`](../../.agents/skills/vista-winforms-design/references/ux_advisory_rubric.md): Opt-in, non-blocking UX/craft advisory rubric (`ADV-*` pitch schema, `Quick Wins` / `Worth Discussing` / `Post-Defense Backlog` prioritization).
12. **Governance & Documentation Updates (Modify 6 Existing Files):**
    *   Finalize [`docs/designs/vista_design_system.md`](vista_design_system.md) (`Status: Proposed -> Implemented`, convert the `8` newly created `shared-primitives/UI/Vista*.vb` and `PreviewHarness.vb` backticked paths into clickable relative markdown links before Gate 5) and update [`docs/designs/SITEMAP.md`](SITEMAP.md) (`of 6` -> `of 7` across rows 1–6).
    *   Modify [`GEMINI.md`](../../GEMINI.md) (`<= 500` bytes net addition, staying within the `<= 24,000`-byte limit): add Document 7 to §4 Authority Table, update §2.4 (`Documents 1–7`), update §2.1 Gate 4 and §4.1 (density presets + WinForms Taste Skill), and replace hardcoded `21`-file counts with "`shared-primitives/` manifest".
    *   Modify [`docs/designs/vista_4app_architecture.md`](vista_4app_architecture.md) (`Document 1 of 7`, §7 `35`-primitive manifest, link Document 7, remove stale `"modal dialog preview harnesses omitted"` clauses) and [`docs/README.md`](../README.md) (summarize preview target counts in §3).
    *   Modify [`scripts/verify_docs_links.ps1`](../../scripts/verify_docs_links.ps1): extend relative link and `#anchor` validation to `.agents/skills/**/*.md` without requiring SITEMAP registration.

---

### Phase 2: `VISTA.PointOfSale` Overhaul (`PosCounter` + `ErpOperational` Validation)

*   **Shells & Forms (Modify `.vb` + paired `.Designer.vb`):** [`PosMainForm.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/PosMainForm.vb), [`PosManagerShellForm.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/PosManagerShellForm.vb), [`PosOwnerShellForm.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/PosOwnerShellForm.vb), [`LoginForm.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/LoginForm.vb) — apply `AutoScaleMode.Dpi` + `(96, 96)`, Fluent Light shell chrome, human-readable window title (`VISTA Point of Sale`), and `#If DEBUG Friend Sub ApplyPreviewState(state As String)` on `LoginForm` (`idle`, `rotation`, `error` with zero clipped controls).
*   **Shell Helper (Modify `.vb` module):** [`PosShellHelper.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/PosShellHelper.vb) — remove hardcoded `AutoScrollMinSize = (1012, 520)`, adopt `VistaControlStyling` (`CreateSidebarNavFlow` with explicit `.Name` on nav buttons; POS controls/dialogs call `UiPreviewContext.ShowWarning` directly), and remove duplicated `AddNotSortableColumn`.
*   **Controls (Modify `.vb` + paired `.Designer.vb`):**
    *   [`SalesCartControl.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/SalesCartControl.vb) (`PosCounter` Mode A): eliminate `Anchor.Right` width corruption, retain full-width `>= 44px` `"Pay & Issue OR (F12)"` primary CTA, render `KpiValueFont` Grand Total card, `34px` cart rows, zero truncated peso columns (`CriticalData`), wire `F4` (Cart Discount -> `CartDiscountDialog`) and `F8` (Hold/Recall Cart) alongside existing `F2`/`F12` in `ProcessCmdKey`, attach `AttachPosFocusTint`, and use `VistaCardPanel` containers with zero clipped borders.
    *   [`TransactionHistoryControl.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/TransactionHistoryControl.vb), [`CreditManagementControl.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/CreditManagementControl.vb), [`DailySummaryControl.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/DailySummaryControl.vb), [`VatSettingsControl.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/VatSettingsControl.vb) (`ErpOperational` Mode B): apply `AutoScaleMode.Dpi`, `VistaCardPanel`, `CreateMetricCard`, `ApplyStatusCellStyle`, `CriticalData` vs. `EllipsizableText` column tags, and `VistaStateOverlay` on the representative preview-state controls (`TransactionHistoryControl` and `CreditManagementControl` with `#If DEBUG Friend Sub ApplyPreviewState`).
*   **Modal Dialogs (`14` total — Modify/Create `.vb` + paired `.Designer.vb`):** [`CartDiscountDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CartDiscountDialog.vb), [`CartQuantityPromptDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CartQuantityPromptDialog.vb), [`CreditAccountEditorDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CreditAccountEditorDialog.vb), [`CreditAccountHistoryDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CreditAccountHistoryDialog.vb), [`CreditCustomerPickerDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CreditCustomerPickerDialog.vb), [`EWalletPaymentDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/EWalletPaymentDialog.vb), [`ReceiptPreviewDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/ReceiptPreviewDialog.vb), [`RecordCreditPaymentDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/RecordCreditPaymentDialog.vb), [`SalesReturnDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/SalesReturnDialog.vb), [`ShiftCloseDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/ShiftCloseDialog.vb), [`VoidTransactionDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/VoidTransactionDialog.vb), [`ManagerOverrideDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/ManagerOverrideDialog.vb), [`ConcurrencyConflictForm.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/ConcurrencyConflictForm.vb), [`SessionTimeoutWarningForm.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/SessionTimeoutWarningForm.vb) — apply `AutoScaleMode.Dpi`, explicit `.Name` on all child controls, Fluent styling, and `ClientSize <= 960×640` fit.
*   **Harness, Ratchet & Spec:** Register all `14` modals (with deterministic sample DTOs and `ReceiptPreviewDialog` async load wait), `LoginForm` states, and `TransactionHistoryControl`/`CreditManagementControl` empty/error states in `VISTA.PointOfSale/Preview/PreviewHarness.vb`; flip `VISTA.PointOfSale` to `AuditProfile = 'Strict'` in [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1); pass Layer-2 Visual Critic; update [`docs/designs/vista_pos.md`](vista_pos.md).

---

### Phase 3: `VISTA.Accounting` Overhaul (`ErpOperational` Executive & BIR Views)

*   **Shells & Forms (Modify `.vb` + paired `.Designer.vb`):** [`AccountingMainForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/AccountingMainForm.vb), [`AccountingManagerShellForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/AccountingManagerShellForm.vb), [`AccountingOwnerShellForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/AccountingOwnerShellForm.vb), [`AccountingSuperAdminShellForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/AccountingSuperAdminShellForm.vb), [`LoginForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/LoginForm.vb) — apply `AutoScaleMode.Dpi` + `(96, 96)`, Fluent Light shell chrome, human-readable window title (`VISTA Accounting`), and `#If DEBUG Friend Sub ApplyPreviewState` on `LoginForm`.
*   **Shell Helper (Modify `.vb` module):** [`AccountingShellHelper.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/AccountingShellHelper.vb) — remove hardcoded `AutoScrollMinSize = (1012, 520)`, delegate `ShowWarning`/`IsPreviewMode` to `UiPreviewContext`, adopt `CreateSidebarNavFlow` (explicit `.Name`), and remove duplicated `AddNotSortableColumn`.
*   **Controls (Modify `.vb` + paired `.Designer.vb`):**
    *   [`OwnerDashboardControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/OwnerDashboardControl.vb) & [`FinancialOverviewControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/FinancialOverviewControl.vb): convert fixed `Point`/`Size` card layouts to responsive `TableLayoutPanel` + `VistaCardPanel`/`CreateMetricCard`, eliminating `1920×1080` empty half-screen space and descender clipping.
    *   [`AccountingTrendBarChartControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/AccountingTrendBarChartControl.vb): add `ResizeRedraw = True`, scale chart geometry via `VistaDpiHelper.ScalePx`, extract pure `ComputeChartLayout` separating title/legend/plot rects to eliminate overlap (unit-tested in `VISTA.Accounting.Tests`), and replace raw RGB literals with `UiThemePalette` tokens.
    *   [`InsightBannerControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/InsightBannerControl.vb): refactored onto `VistaCardPanel` with `Primary` accent stripe, `SelectionTint` background, and `AutoScaleMode.Dpi`.
    *   [`IncomeStatementControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/IncomeStatementControl.vb): fix truncated period radio buttons (`Monthly`/`Quarterly`/`Annual`), consolidate filter/toolbar chrome with `26px` data rows / `28px` headers on `dgvStatement` so all `12` P&L rows (`Gross Sales` through `Net Income`) fit above the fold within `AccountingOwnerShellForm`'s `567px` vertical budget at `1280×720`, and replace raw SQL table/formula identifiers (`Acc_ExpenseRecords`, `Sum(...)`) in UI display strings only (`CsvReportExporter` and `QuestPdfReportExporter` out of scope).
    *   [`SalesSummaryControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/SalesSummaryControl.vb), [`VatReturnControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/VatReturnControl.vb), [`VatReliefControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/VatReliefControl.vb), [`TamperAuditControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/TamperAuditControl.vb), [`UserPermissionManagementControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/UserPermissionManagementControl.vb): apply `AutoScaleMode.Dpi`, `ApplyStatusCellStyle`, `CriticalData` column tagging, and `VistaStateOverlay` on the representative preview-state controls (`SalesSummaryControl` and `VatReturnControl` with `ApplyPreviewState`); `UserPermissionManagementControl` uses direct `TableLayoutPanel`/grid layout without `VistaCardPanel`.
*   **Modal Dialogs (`12` total — Modify/Create `.vb` + paired `.Designer.vb`):** [`AdjustingEntryDialog.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Dialogs/AdjustingEntryDialog.vb), [`ChartOfAccountsDialog.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Dialogs/ChartOfAccountsDialog.vb), [`FinancialPeriodsDialog.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Dialogs/FinancialPeriodsDialog.vb), [`OpeningBalancesDialog.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Dialogs/OpeningBalancesDialog.vb), [`OperatingExpenseDialog.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Dialogs/OperatingExpenseDialog.vb), [`SubLedgerReconciliationDialog.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Dialogs/SubLedgerReconciliationDialog.vb), [`TaxRemittanceDialog.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Dialogs/TaxRemittanceDialog.vb), [`ReportPreviewDialog.vb`](../../shared-primitives/UI/ReportPreviewDialog.vb), [`TamperDetailDialog.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Dialogs/TamperDetailDialog.vb), [`UserAccountEditorDialog.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Dialogs/UserAccountEditorDialog.vb), [`ConcurrencyConflictForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/ConcurrencyConflictForm.vb), [`SessionTimeoutWarningForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/SessionTimeoutWarningForm.vb) — apply `AutoScaleMode.Dpi`, explicit `.Name` on all child controls, Fluent styling, and `ClientSize <= 960×640` fit.
*   **Harness, Ratchet & Spec:** Register all `12` modals, `LoginForm` states, and `SalesSummaryControl`/`VatReturnControl` empty/error states in `VISTA.Accounting/Preview/PreviewHarness.vb`; flip `VISTA.Accounting` to `AuditProfile = 'Strict'` in [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1); pass Layer-2 Visual Critic; update [`docs/designs/vista_accounting.md`](vista_accounting.md).

---

### Phase 4: `VISTA.Procurement` Overhaul (`ErpOperational` Purchasing & AP Views)

*   **Shells & Forms (Modify `.vb` + paired `.Designer.vb`):** [`ProcurementMainForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementMainForm.vb), [`ProcurementManagerShellForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementManagerShellForm.vb), [`ProcurementOwnerShellForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementOwnerShellForm.vb), [`LoginForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/LoginForm.vb) — apply `AutoScaleMode.Dpi` + `(96, 96)`, Fluent Light shell chrome, human-readable window title (`VISTA Procurement`), and `#If DEBUG Friend Sub ApplyPreviewState` on `LoginForm`.
*   **Shell Helper (Modify `.vb` module):** [`ProcurementShellHelper.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementShellHelper.vb) — remove hardcoded `AutoScrollMinSize = (990, 520)`, adopt `CreateSidebarNavFlow` (explicit `.Name` on nav buttons) and `UiPreviewContext.ShowWarning`.
*   **Controls (Modify `.vb` + paired `.Designer.vb`):** [`PurchasingDashboardControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/PurchasingDashboardControl.vb), [`SpendBarChartControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/SpendBarChartControl.vb) (already sets `ResizeRedraw = True`; scale coordinates via `VistaDpiHelper.ScalePx` and extract pure `ComputeChartLayout` unit-tested in `VISTA.Procurement.Tests`), [`PurchaseOrderListControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/PurchaseOrderListControl.vb) (backfill `.Name` on all `11` child controls, eliminate clipped toolbar buttons and `PO-2026-00...` truncation), [`GoodsReceivingControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/GoodsReceivingControl.vb), [`VendorDirectoryControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/VendorDirectoryControl.vb), [`VendorCatalogControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/VendorCatalogControl.vb), [`AccountsPayableControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/AccountsPayableControl.vb), [`ReorderSuggestionsControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/ReorderSuggestionsControl.vb) — apply `AutoScaleMode.Dpi`, `VistaCardPanel`, `ApplyStatusCellStyle`, and `VistaStateOverlay` on `PurchaseOrderListControl`, `AccountsPayableControl` (`ApplyPreviewState`), and `VendorDirectoryControl`.
*   **Modal Dialogs (`12` total — Modify/Create `.vb` + paired `.Designer.vb`):** [`PurchaseOrderEditorDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/PurchaseOrderEditorDialog.vb) (`19` unnamed controls), [`VendorEditorDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/VendorEditorDialog.vb) (`18` unnamed controls), [`AddCatalogProductDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/AddCatalogProductDialog.vb) (`11` unnamed controls), [`RecordPaymentDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/RecordPaymentDialog.vb) (`11` unnamed controls), [`ReorderConfigEditDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/ReorderConfigEditDialog.vb) (`18` unnamed controls), [`ReorderToPoDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/ReorderToPoDialog.vb), [`CancelPurchaseOrderDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/CancelPurchaseOrderDialog.vb), [`VendorReturnDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/VendorReturnDialog.vb), [`VendorReturnHistoryDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/VendorReturnHistoryDialog.vb), [`PriceChangeAlertsDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/PriceChangeAlertsDialog.vb) (`4` unnamed controls), [`ConcurrencyConflictForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ConcurrencyConflictForm.vb), [`SessionTimeoutWarningForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/SessionTimeoutWarningForm.vb) — backfill `.Name` on every child control, apply `AutoScaleMode.Dpi`, container layouts, Fluent styling, and `ClientSize <= 960×640` fit.
*   **Harness, Ratchet & Spec:** Register all `12` modals, `LoginForm` states, and `PurchaseOrderListControl`/`AccountsPayableControl` empty/error states in `VISTA.Procurement/Preview/PreviewHarness.vb`; flip `VISTA.Procurement` to `AuditProfile = 'Strict'` in [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1); pass Layer-2 Visual Critic; update [`docs/designs/vista_procurement.md`](vista_procurement.md).

---

### Phase 5: `VISTA.Inventory` Overhaul (`ErpOperational` Stock, FIFO & Expiry Views)

*   **Shells & Forms (Modify `.vb` + paired `.Designer.vb`):** [`InventoryMainForm.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Forms/InventoryMainForm.vb), [`InventoryManagerShellForm.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Forms/InventoryManagerShellForm.vb), [`InventoryOwnerShellForm.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Forms/InventoryOwnerShellForm.vb), [`LoginForm.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Forms/LoginForm.vb) — apply `AutoScaleMode.Dpi` + `(96, 96)`, Fluent Light shell chrome, human-readable window title (`VISTA Inventory`), and `#If DEBUG Friend Sub ApplyPreviewState` on `LoginForm`.
*   **Shell Helper (Modify `.vb` module):** [`InventoryShellHelper.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Forms/InventoryShellHelper.vb) — remove hardcoded `AutoScrollMinSize = (990, 520)`, adopt `CreateSidebarNavFlow` (explicit `.Name` on nav buttons), `UiPreviewContext.ShowWarning`, and remove duplicated `AddNotSortableColumn`.
*   **Controls (Modify `.vb` + paired `.Designer.vb`):** [`StockDashboardControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/StockDashboardControl.vb) (replace clipped KPI tile strip with `CreateMetricCard` / `VistaCardPanel`, eliminate `FIFO ...`/`Veloc...`/`Runw...`/`₱1,250....` truncation, apply `ApplyStatusCellStyle` for stock/expiry cells), [`ProductManagementControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/ProductManagementControl.vb), [`StockAuditControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/StockAuditControl.vb), [`ExpiryMonitorControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/ExpiryMonitorControl.vb), [`ShrinkageControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/ShrinkageControl.vb) — apply `AutoScaleMode.Dpi`, `VistaStateOverlay` (`ApplyPreviewState` on `StockDashboardControl` and `ExpiryMonitorControl`), and `CriticalData` column tagging.
*   **Modal Dialogs (`10` total — Modify/Create `.vb` + paired `.Designer.vb`):** [`ProductDetailDialog.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Dialogs/ProductDetailDialog.vb), [`PriceHistoryDialog.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Dialogs/PriceHistoryDialog.vb), [`ProductEditorDialog.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Dialogs/ProductEditorDialog.vb), [`CategoryEditorDialog.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Dialogs/CategoryEditorDialog.vb), [`AlertConfigDialog.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Dialogs/AlertConfigDialog.vb), [`AuditPriorityDialog.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Dialogs/AuditPriorityDialog.vb), [`RequestRestockDialog.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Dialogs/RequestRestockDialog.vb), [`ManagerOverrideDialog.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Forms/ManagerOverrideDialog.vb), [`ConcurrencyConflictForm.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Forms/ConcurrencyConflictForm.vb), [`SessionTimeoutWarningForm.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Forms/SessionTimeoutWarningForm.vb) — backfill missing `.Name` properties, apply `AutoScaleMode.Dpi`, Fluent styling, and `ClientSize <= 960×640` fit (superseding `vista_inventory.md`'s legacy `<= 995px` cap).
*   **Harness, Ratchet & Spec:** Register all `10` modals, `LoginForm` states, and `StockDashboardControl`/`ExpiryMonitorControl` empty/error states in `VISTA.Inventory/Preview/PreviewHarness.vb`; flip `VISTA.Inventory` to `AuditProfile = 'Strict'` in [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1); pass Layer-2 Visual Critic; update [`docs/designs/vista_inventory.md`](vista_inventory.md).

---

### Verification Plan

Phases 1–5 must pass all five automated workspace gates before creating an atomic local commit; Phases 2–5 must additionally pass the Layer-2 Visual Critic and manual live High-DPI smoke-check:

*   **Gate 1 — Shared Primitives & Project Audit:** `pwsh -File scripts/verify_shared_primitives.ps1` confirms `35/35` SHA-256 parity across `shared-primitives/` and all four `Shared/` trees, zero stray files, strict VB flags (`OptionStrict=On`, `OptionExplicit=On`, `OptionCompare=Binary`, `TreatWarningsAsErrors=true`), and zero cross-solution `<ProjectReference>` links.
*   **Gate 2 — All-Solution Release Build:** `pwsh -File scripts/build_all.ps1` compiles all four `.slnx` solutions in `Release` with `0` errors and `0` warnings (including zero `.NET 10` `WFO1000` warnings). `#If DEBUG` preprocessor guards exclude `VistaLayoutAuditor` and per-app `PreviewHarness` types from Release compilation.
*   **Gate 3 — Full Test Suite & Coverage:** `pwsh -File scripts/test_all.ps1` passes `100%` of offline xUnit tests (`0` failed, `0` skipped) with `>= 90%` branch coverage on `VatCalculator` / `Calculators/` and `>= 85%` line coverage on `$pureSharedCoveredClasses` (including `VistaDpiHelper`), `ComputeChartLayout` unit tests in Accounting/Procurement, and `Services/`.
*   **Gate 4 — Layer-1 Batch UI Preview & Deterministic Audit:** `pwsh -File scripts/preview_ui.ps1` boots each app once (`4` launches total, frozen `ManilaBusinessClock`), passes `Baseline` on un-migrated apps and all `14` `Strict` rules (`DPI_AUTOSCALE_MISSING`, natural-size modal bounds `<= 960×640`, `0` `#0078D7` bleeds, `0` `PREVIEW_MESSAGEBOX_TRAP` violations) on migrated apps, writing `0` violations to `artifacts/ui-previews/audit-report.json`.
*   **Gate 5 — Documentation & Skill Link Integrity:** `pwsh -File scripts/verify_docs_links.ps1` verifies `0` broken relative links or `#anchor` targets across [`GEMINI.md`](../../GEMINI.md) (`<= 24,000` bytes), [`docs/README.md`](../README.md), [`docs/designs/SITEMAP.md`](SITEMAP.md), all `10` `docs/designs/vista_*.md` documents, and `.agents/skills/**/*.md`.
*   **Layer-2 Scoped Visual Critic (Phases 2–5):** After Gate 4 exits `0`, the orchestrator dispatches the active phase's PNGs listed in `audit-report.json` in `4–6` PNG batches to a blind fresh-context Visual Critic subagent using `visual_critic_rubric.md`; require `0` `BLOCKER` and `0` `MAJOR` findings within at most `2` fix-critique cycles.
*   **Manual Live High-DPI Smoke-Check (Phases 2–5):** Launch the overhauled phase executable on Windows Display Scale `125%` (`1600×900`+) and `150%` (`1920×1080`) and confirm zero clipped text, zero overlapping controls, zero horizontal grid scrollbars, and legible header/row heights on the primary workspace, one dense grid, and one modal dialog.

## Wave 2 Visual Verification Addendum (2026-12-15)

*   **Expanded Strict Capture Baseline (`175` PNGs):** [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) now captures `175` `Strict` PNGs across `4` single-process launches (`41` Procurement, `35` Inventory including [`AuditPriorityDialog.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Dialogs/AuditPriorityDialog.vb), `40` POS, and `59` Accounting), passing Layer-1 `VistaLayoutAuditor` (`0` violations) and blind Layer-2 Visual Critic review (`0 BLOCKER, 0 MAJOR`).

--------------------------------------------------------------------------------

*Drafted with EGM*
