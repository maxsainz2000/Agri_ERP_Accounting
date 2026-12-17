# VISTA Non-Blocking UX/Craft Advisory Rubric (Manual / Opt-In Only)

> [!IMPORTANT]
> **OPT-IN / MANUAL ONLY — DO NOT AUTO-RUN ON UI EDITS OR PHASE GATES.**
> This rubric is strictly separated from the mandatory Layer-2 blocking Visual Critic ([`visual_critic_rubric.md`](visual_critic_rubric.md)). Never run it automatically during routine UI edits, and never block commits on its output. Code edits happen **only** after explicit human approval.

---

## 1. Preconditions & Provenance

1. **Layer-1 `0` Violations:** Run `powershell -ExecutionPolicy Bypass -File scripts/preview_ui.ps1` (or scoped `-Module` / `-Screen`) and confirm `passed == true` for every target in `artifacts/ui-previews/audit-report.json`.
2. **Freshness Check:** Because `audit-report.json` freezes `generatedAtUtc` at `2026-12-02T06:00:00Z`, record `git rev-parse --short HEAD` and each PNG's `LastWriteTimeUtc` + `SHA-256` (`Get-FileHash`) before dispatching a batch.
3. **WIP Backpressure:** Read `` `docs/plans/ui_ux_advisory_log.md` `` (`## Queue / Next Batch` and `## Decisions`). Pause dispatching new batches while `Pending > 10`.

---

## 2. Two-Stage Execution & Isolation

1. **Step 1 — Vision-Only Evaluation (1 Subagent Call per `4–6` PNG Batch):**
   - Pass **only** PNG paths (`1280×720` primary; `1920×1080` only on dashboard reflow/stretch concern), each target's `ScreenKey`, `densityProfile`, `userJob`, `state`, and any host/role caveats (plus canonical-exemplar fan-out notes).
   - **Zero `.vb`/`.Designer.vb` reads** inside Step 1. Keep all states of a multi-state form (e.g., `LoginForm` `idle`/`error`/`rotation`) in the same batch.
   - **Do NOT** feed `Dismissed` rationales into Step 1.
2. **Orchestrator Post-Filter:** After Step 1 returns, filter out already-`Dismissed` items whose `PngSha256` still matches (and unrequested `Deferred` items) before presenting the report.
3. **Step 2 — Text-Only Verification (Deferred Until *After* Human Triage):**
   - Run targeted read-only `.vb`/`.Designer.vb` checks (blast radius, existing-behavior check, hidden-state safety) **only** on pitches marked `Approved` or `Investigate` (a transient in-session triage trigger that resolves to `Approved`, `Dismissed`, or `Deferred` before committing).
   - Never spend code-read effort on untriaged or `Dismissed` pitches.

---

## 3. Three Disjoint Axes

### A. Lenses (Evaluate in 1 Call as Structured Sections; Optional 1-Lens Mode)
1. **Visual Hierarchy & Spacing:** proportion, dead bands, typographic emphasis, alignment, copy clarity.
2. **Form Ergonomics & Affordances:** field clarity, input cues, password/error usability, button pairing, glare legibility.
   - *Password-Bearing Forms Check (7 forms: 4 `LoginForm`, 2 `ManagerOverrideDialog`, 1 `UserAccountEditorDialog`):* check whether a focus-scoped, event-driven `Caps Lock` cue (`Control.IsKeyLocked(Keys.CapsLock)` on `KeyDown`/`Enter`, never `Timer` polling) is appropriate.
3. **Workflow & Task Speed:** `PosCounter` checkout/scanning speed and shortcut hints; `ErpOperational` scanning density, filtering, and step reduction.

### B. Buckets
- **`Visual / Layout Craft`:** spacing, dead bands, hierarchy, alignment, density balance, copy clarity (no behavior/contract change).
- **`Micro-UX / Interaction`:** runtime behavior or control changes; **must** state security, `RBAC`, or `BIR` tradeoffs (e.g., shared POS shoulder-surfing risk).
- **`Out of Bounds`:** DB schema, `BIR` tax math, `RBAC` grants, cross-app coupling — emit a 1-line note only; **exclude** from the per-screen cap and decision log.

### C. Priority Tiers & Effort Scale
- **`Quick Wins`:** `Effort: S`, `Visual / Layout Craft` (or zero-risk `Micro-UX`), `1` screen/dialog.
- **`Worth Discussing`:** `Effort: M`/`L`, security/behavior tradeoff, `2–4` app fan-out, or stateful dialog needing code check.
- **`Post-Defense Backlog`:** lower-value polish or non-critical tweaks.
- **Effort (`S` / `M` / `L` scaled by total files/apps touched):**
  - `S` = `1` screen/dialog, no behavior/test change.
  - `M` = `1` screen/dialog with behavior/test change, OR `2–4` app visual-only sync.
  - `L` = `2–4` app behavior/test change, OR `shared-primitives/UI/` change.

---

## 4. Anti-Busywork, Escalation & Exclusion Rules

- **Hard Cap:** `<= 2` pitches per **logical screen** (multi-state captures share 1 cap).
- **Zero-Finding Sentinel:** If a logical screen has no high-value improvement, emit `NONE: No high-value improvements found.`
- **Mandatory Defect Escalation (`## DEFECT_ESCALATION`):** Any real Layer-2 `BLOCKER`/`MAJOR` defect must be reported here and routed to Layer 2 — never logged as a `Quick Win`.
- **Intentional Contracts & `DrawToBitmap` Exclusions (Do Not Pitch):**
  - Locked WinForms invariants: stock `.NET 10` WinForms only, no third-party UI suites, no `Timer` animations, no dark mode, no wrapper-panel borders around native `TextBox`/`ComboBox`, zero cross-solution DLLs, `1280×720` zero-hscroll / `AutoScaleMode.Dpi`.
  - Intentional app contracts: zero manual `Refresh` button on `PurchaseOrderListControl` (`F5`), `UseMnemonic = False` on styled buttons, compact `26px`/`28px` `IncomeStatementControl.dgvStatement` override, zero write CTAs on read-only `Owner` shells.
  - Non-visual properties (`TabIndex`, `AcceptButton`/`CancelButton`, `PasswordChar` when empty) — out of scope for PNG inspection.
  - `DrawToBitmap` harness artifacts: `FormBorderStyle.None` (no title bar/close `X`), `96 DPI` `DpiUnaware`, frozen `2026-12-02` clock, no hover/focus cues, `EM_SETCUEBANNER` caveats, `5000ms` silent `AwaitPreviewInitialLoad`, synthetic preview data.
- **Canonical Exemplar Fan-Out (Review 1 Exemplar; Log Combined Blast Radius):**
  - `LoginForm`: `4` apps (`unshared`: `pos, pur, inv, acc`)
  - `ConcurrencyConflictForm`: `4` apps (`unshared`)
  - `SessionTimeoutWarningForm`: `4` apps (`unshared`)
  - `ManagerOverrideDialog`: `2` apps (`unshared`: `inv, pos` — **not** 4)
  - `ReportPreviewDialog.vb`: `4` apps (`shared-primitives/UI/`, requires `verify_shared_primitives.ps1 -Sync`)

---

## 5. Output, Ledger & Gate Rules

- **Artifact Report:** Write full `Pending` batch pitches to the conversation artifact directory (`Quick Wins`, `Worth Discussing`, `Post-Defense Backlog`, table: `ID | Screen | Lens | Bucket | Opportunity | User Impact | Tradeoff / Risk | Effort | Blast Radius | Status`) and print outcome counters (`pitches_emitted`, `approved`, `dismissed`, `no_findings_screens`, `false_positive_harness`, `defect_escalations`).
- **Git-Tracked Ledger (`` `docs/plans/ui_ux_advisory_log.md` ``):** Commit **only decided rows** (`Approved`, `Dismissed`, `Deferred`, `Implemented`) plus `## Queue / Next Batch` (keeping raw `Pending` in the artifact report unless explicitly pausing mid-triage). Never link to `docs/plans/ui_ux_advisory_log.md` via Markdown link inside `.agents/skills/` so post-defense archival cannot break Gate 5.
- **Verification Gates:**
  - Advisory/docs-only commits (no `.vb` edits): run **Gate 5** (`powershell -ExecutionPolicy Bypass -File scripts/verify_docs_links.ps1`) only.
  - Approved code edits: run **all 5 mandatory gates** + blind Layer-2 Visual Critic + manual live Windows `125%`/`150%` DPI smoke-check.
