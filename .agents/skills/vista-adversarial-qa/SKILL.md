---
name: vista-adversarial-qa
description: Portable, zero-src-edit adversarial desktop QA skill for compiled Release binaries of VISTA.Procurement, VISTA.Inventory, VISTA.PointOfSale, and VISTA.Accounting against isolated MariaDB vista_test. Use when running Phase 0 150% DPI smoke checks, standalone module break-testing, mid-dialog concurrency/lock probes, or 4-app cross-module synergy relays.
---

# VISTA Adversarial Desktop QA Skill

Authoritative harness specification: [`docs/designs/vista_adversarial_desktop_qa.md`](../../../docs/designs/vista_adversarial_desktop_qa.md)  
Workspace governance & drift triage: [`GEMINI.md`](../../../GEMINI.md)  
Blind visual severity rubric: [`visual_critic_rubric.md`](../vista-winforms-design/references/visual_critic_rubric.md)  
Defect & summary schema: [`references/defect_report_template.md`](references/defect_report_template.md)  
4-App UI-to-DB Feature Map: [`references/feature_map.md`](references/feature_map.md)

---

## 1. 3-Zone Privilege Matrix

| Zone | Scope | Allowed Operations |
| :--- | :--- | :--- |
| **Zone A — Immutable Repo** | `src/`, `db/`, `shared-primitives/`, `docs/`, `scripts/`, `.agents/`, `vista_central` | Strictly read-only during QA (`git status` must stay clean before and after every charter). |
| **Zone B — Disposable Sandbox** | `artifacts/qa-stage/` (staged `Release` EXEs + `vista_test` `appsettings.json`), MariaDB `vista_test`, temporary `VISTA-QA-Null` default printer | Stage/reset via [`stage_qa.ps1`](../../../scripts/qa/stage_qa.ps1), launch/kill 1 EXE at a time, drive UI, inject allowlisted SQL faults via [`qa_probe.ps1`](../../../scripts/qa/qa_probe.ps1). |
| **Zone C — Evidence Sink** | `artifacts/qa-reports/<YYYYMMDD-HHmmss>_<sha>/` | Write `run-manifest.json`, `SUMMARY.md`, per-phase `defect-report.md`, cropped failure PNGs, `sql-audits/`, `exports/`, `crash-events.log`. |

---

## 2. Non-Negotiable Execution Rules

1. **Strict Single-App Lifecycle & RAM Discipline:**
   - Run **only one** staged `VISTA.*.exe` at a time (`<= 450 MB` incremental RAM delta).
   - Always close or kill the active staged executable before launching the next module.
   - Staging via [`stage_qa.ps1`](../../../scripts/qa/stage_qa.ps1) automatically runs `dotnet build-server shutdown` and sets `MaximumPoolSize=5` on `vista_test`.
2. **Hands-Off Live Desktop & Foreground Verification:**
   - Before sending any mouse or keyboard input, verify the foreground window title and PID match the launched `artifacts\qa-stage\<Module>\VISTA.*.exe`.
   - Never interact with IDE windows, terminals, personal browsers, or system settings outside the target VISTA window (except dismissing the intentional `Microsoft Print to PDF` save dialog during Charter `04_pos` fallback testing).
3. **Charter Action & Runtime Caps:**
   - Keep each charter execution under **`<= 30` GUI actions** and **`< 10` minutes** (well below `WinFormsIdleMonitor`'s 19-minute timeout dialog).
   - Prefer WinForms `.Name` (`AutomationId`) UIA targeting and documented keyboard shortcuts (`F2`, `F4`, `F8`, `F12`, `Enter`, `Esc`) over raw coordinates.
   - Capture window-cropped PNGs only on screen transitions, assertions, and failures.
4. **POS Printer Safety:**
   - Routine POS runs must switch the default printer to `VISTA-QA-Null` via [`printer_ctl.ps1`](../../../scripts/qa/printer_ctl.ps1) `-Action use-null`.
   - Always run [`qa_probe.ps1`](../../../scripts/qa/qa_probe.ps1) `-Mode teardown` in a `finally` block so `EPSON L3110 Series` is restored and Windows Event Viewer `.NET Runtime` (`1026`) / `Application Error` (`1000`) crashes are harvested.
5. **Privacy & Secret Redaction:**
   - Test strictly against dummy `vista_test` data (`Vista2026!`). Never expose personal passwords, tokens, or `vista_test_*` DB credentials in screenshots, `defect-report.md`, `sql-audits/`, or `run-manifest.json`.
6. **Defect Triage Routing:**
   - Classify every finding using [`defect_report_template.md`](references/defect_report_template.md): `BLOCKER|MAJOR|MINOR|NIT` mapped to `Tier-1 Code Defect | Tier-2 Spec Inaccuracy | Tier-3 Non-Contract Noise` per [`GEMINI.md`](../../../GEMINI.md).
7. **Per-Charter Fresh Subagent Isolation (Context-Window Hygiene):**
   - Multi-charter runs (`00`–`06`) must use a thin parent orchestrator that dispatches **one fresh subagent per charter sequentially** (one staged EXE at a time).
   - Each subagent returns only a concise `<= 15`-line verdict and writes its phase `defect-report.md`, keeping UIA outputs and screenshots isolated from subsequent charters.

---

## 3. Runner Adapters

- **Antigravity (`cua-driver` MCP + Fresh Read-Only Subagent):** [`references/adapters/antigravity_cua.md`](references/adapters/antigravity_cua.md)
- **ZCode Primary (`FlaUI.UIA3` CLI + Fresh Subagent Per Charter, Computer Use OFF):** [`references/adapters/flaui_cli.md`](references/adapters/flaui_cli.md) — default ZCode adapter; avoids modal post-click settle deadlocks and context bloat.
- **Two-Machine Remote-Host Relay (`LAPTOP-329J1C6D` + Client):** [`vista-remote-host`](../vista-remote-host/SKILL.md) via [`Invoke-VistaHostGui.ps1`](../../../scripts/remote/Invoke-VistaHostGui.ps1) and [`Test-VistaRemoteCuj.ps1`](../../../scripts/remote/Test-VistaRemoteCuj.ps1).
- **ZCode Legacy (Computer Use — Superseded on Windows WinForms):** [`references/adapters/zcode_standalone.md`](references/adapters/zcode_standalone.md) — superseded due to synchronous `ShowDialog()`/`MessageBox` broker hangs and main-agent-only restriction.

---

## 4. Adversarial Domain Charters

| Phase | Charter | Target Binary / Fixture | Focus |
| :---: | :--- | :--- | :--- |
| `00` | [`00_smoke_dpi.md`](references/charters/00_smoke_dpi.md) | `VISTA.PointOfSale.exe` (`pos_ready_nonvat`) | Phase 0 `150%` DPI Go/No-Go gate & `<= 450 MB` RAM check |
| `01` | [`01_auth_rbac.md`](references/charters/01_auth_rbac.md) | All 4 EXEs (`clean`, unrotated) | Forced rotation, 5-strike lockout, Manager override, `Owner` chrome |
| `02` | [`02_procurement.md`](references/charters/02_procurement.md) | `VISTA.Procurement.exe` (`clean` + skip rotation) | Vendors, POs, 20% ex-VAT goods intake, AP, reorder, `RowVersion` conflict |
| `03` | [`03_inventory.md`](references/charters/03_inventory.md) | `VISTA.Inventory.exe` (`inv_ready` + skip rotation) | Velocity, search race, cycle audit, expiry shrinkage + override, `RowVersion` |
| `04` | [`04_pos.md`](references/charters/04_pos.md) | `VISTA.PointOfSale.exe` (`pos_ready_nonvat` & `pos_ready_vat`) | Non-VAT/VAT, *utang*, returns/voids, PDF fallback, `lblNoticeBanner`, `FOR UPDATE` |
| `05` | [`05_accounting.md`](references/charters/05_accounting.md) | `VISTA.Accounting.exe` (`acc_ready` + skip rotation) | `Owner` dashboard, P&L, `2550M`/`2551Q`, `SLS`/`SLP`, RBAC, BIR triggers & tamper |
| `06` | [`06_synergy_relay.md`](references/charters/06_synergy_relay.md) | All 4 EXEs sequentially (`clean` + skip rotation) | End-to-end `Procurement -> Inventory -> POS -> Accounting` MariaDB parity |
