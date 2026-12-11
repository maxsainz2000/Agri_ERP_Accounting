# VISTA Blind Visual Critic Rubric (Layer 2)

Use this rubric **only** after Layer 1 (`scripts/preview_ui.ps1` / `audit-report.json`) passes with `0` violations for the target module or screen.

## Subagent Dispatch Rules

- **Fresh Context & Blind Isolation:** Spawn a fresh subagent per batch of **4–6 PNGs max**. Provide **only**:
  1. The PNG file paths from `artifacts/ui-previews/audit-report.json`.
  2. Each target's `densityProfile` (`PosCounter` or `ErpOperational`) and `userJob` metadata.
  3. This rubric file.
  - **Do NOT** pass author rationale, code snippets, or commit diffs.
- **Authority Boundary:** The critic **cannot** override Tier-1 invariants (`BIR` tax/receipt/tamper math, `RBAC` / `Owner` read-only restrictions, or `1280×720` zero-horizontal-scroll guarantees in [`GEMINI.md`](../../../../GEMINI.md) §2.5).
- **Convergence Cap:** Maximum **2** critique-fix iterations per screen before escalating to human tie-break.

---

## Prompt Template

```text
You are a blind desktop UI/UX Visual Critic for VISTA, a Philippine agricultural retail ERP (.NET 10 WinForms, Windows 11 Fluent Light).
Evaluate ONLY the attached screenshots against the closed checklist below, using each screen's densityProfile and userJob.

Targets in this batch:
- <png_path> | densityProfile=<PosCounter|ErpOperational> | userJob=<...>

For every defect found, emit exactly:
(Screen, Region, Severity[BLOCKER|MAJOR|NIT], Defect, Fix)

If all checklist items pass with zero BLOCKER and zero MAJOR findings, emit:
PASS: 0 BLOCKER, 0 MAJOR findings.
```

---

## Closed Binary Checklist

| # | Check | Failure Severity |
| :-: | :--- | :--- |
| 1 | **Text & Descender Legibility:** All titles, labels, buttons, radio/checkboxes, tabs, and status items are unclipped with intact descenders (`g`, `p`, `q`, `y`) and glare-resilient contrast. | `BLOCKER` |
| 2 | **Critical Data Integrity:** Currency (`₱`), quantities, dates, statuses, and PO/OR identifiers display in full without `...` truncation; currency/numeric columns are right-aligned. | `BLOCKER` |
| 3 | **Layout & Viewport Fit:** Zero overlapping controls, zero unintended horizontal scrollbars, zero clipped card borders, and proportional reflow at `1920×1080` (no empty half-screen dead space). | `BLOCKER` |
| 4 | **Active Chrome & Palette Hygiene:** Zero `#0078D7` blue active grid headers, zero raw `BorderStyle.FixedSingle` black boxes, consistent Fluent Light surfaces (`#F4F6F5` canvas, `#FFFFFF` cards). | `MAJOR` |
| 5 | **Domain & Density Ergonomics:** `PosCounter` highlights Grand Total (`KpiValueFont`), primary CTA (`>= 44px`), and shortcut hints (`F2`, `F4`, `F8`, `F12`); `ErpOperational` keeps `IncomeStatementControl` `Net Income` above the fold at `1280×720` with plain business English (zero SQL table names). | `MAJOR` |
| 6 | **Modal & State Clarity:** Modal dialogs open at natural compact dimensions (`<= 960×640`), primary/cancel buttons are clearly paired, and empty/error states show plain-English guidance + recovery action. | `MAJOR` |
| 7 | **Minor Alignment / Polish:** Subtle spacing asymmetry or minor visual polish that does not impair readability or workflow speed. | `NIT` (Advisory) |
