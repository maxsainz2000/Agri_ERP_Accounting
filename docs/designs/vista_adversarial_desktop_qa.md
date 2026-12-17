# VISTA Adversarial Desktop QA Harness

*   **Author:** Max Sainz
*   **Status:** Implemented
*   **Date:** 2026-12-09

--------------------------------------------------------------------------------

## Overview

VISTA consists of four standalone `.NET 10` Visual Basic .NET Windows Forms executables (`VISTA.Procurement`, `VISTA.Inventory`, `VISTA.PointOfSale`, `VISTA.Accounting`) that coordinate solely through a centralized MariaDB database (`vista_central`). While the repository already enforces five automated verification gates—including `Release` compilation, xUnit calculator/service suites, live MariaDB CUJ tests ([scripts/test_all.ps1](../../scripts/test_all.ps1) `-IncludeCuj`), and `175` static layout renders ([scripts/preview_ui.ps1](../../scripts/preview_ui.ps1))—none of those gates drive the compiled `Release` desktop executables with real mouse, keyboard, and modal dialog interactions like a skeptical human evaluator. All standalone SQL fixtures (`inv_ready.sql`, `pos_ready_vat.sql`, `pos_ready_nonvat.sql`, `acc_ready.sql`), [qa_probe.ps1](../../scripts/qa/qa_probe.ps1) (`GlJournalImbalance`, `GlSubLedgerParity`, and `17` schema immutability trigger probes: `14` base + `3` conditional RTV), and the `06_synergy_relay` composite-UI charter align with [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql)–[`db/09_cross_module_hardening.sql`](../../db/09_cross_module_hardening.sql) and Phase 3 composite navigation.

This document specifies a minimal, repeatable **Adversarial Desktop QA Harness** designed to give high operational confidence before external IT evaluators attempt to break VISTA end-to-end from frontend controls down to MariaDB ledgers. The harness stages unmodified `Release` binaries against an isolated `vista_test` database, runs single-app-at-a-time adversarial desktop charters via `cua-driver` (MCP) inside Antigravity using fresh read-only QA subagents within a `5.9 GB` usable RAM (`1.1 GB` free) Windows 10 Home laptop budget, pairs UI actions with deterministic read-only SQL parity audits and out-of-band SQL concurrency perturbations, and keeps scripts and `.agents/skills/` charters portable for optional standalone ZCode second-model passes.

## The Problem

External IT evaluators will operate the four compiled VISTA desktop applications directly and actively attempt to break them—probing bad inputs, double-submits, role-permission loopholes, cross-module math discrepancies, and concurrent edits. VISTA's current automated gates leave four concrete blind spots that human break-testers routinely expose:

1. **Untested Live UI-to-Service Wiring & Re-Entrancy:** [scripts/test_all.ps1](../../scripts/test_all.ps1) `-IncludeCuj` invokes VB.NET services directly without launching WinForms controls, event handlers, or modal dialogs. [scripts/preview_ui.ps1](../../scripts/preview_ui.ps1) renders static `#If DEBUG` forms under `HighDpiMode.DpiUnaware` without clicking buttons or committing transactions. Bugs in `Async Sub` event handlers, debounced rapid-typing search boxes (e.g., `ProductManagementControl.vb` `txtSearch_TextChanged`, `150ms`), keyboard shortcuts (`F2`/`F4`/`F8`/`F12`), modal cancel/reopen state leaks, and unhandled WinForms `ThreadExceptionDialog` crashes remain invisible until a user clicks through the live `Release` binary under `HighDpiMode.PerMonitorV2`.
2. **Live Shell RBAC & Auth-Flow Gaps:** Service-level tests verify backend permission checks, but do not verify that live role shells (`Owner` read-only chrome, clerk navigation restrictions, `SwitchUser`/`SignOut` loops in `Program.vb`), forced first-login password rotation (`LastPasswordChangeAt IS NULL`), 5-strike lockouts, and `ManagerOverrideDialog` denials behave cleanly across all 7 roles without UI bypasses or stuck dialogs.
3. **UI-Displayed Figures vs. MariaDB Ground Truth:** A screen can display stale cached grids, inverted signs, truncated `DataGridView` cells, or wrong Non-VAT vs. 12% VAT formatting even when backend service math passes unit tests. Evaluators compare what they see on screen across Procurement, Inventory, POS, and Accounting directly against MariaDB rows and BIR SHA-256 receipt integrity checks.
4. **Hardware, Live-DB & Native-Dialog Operational Hazards:** Running naive desktop automation against this repository fails immediately on four practical constraints:
   * **Live Database Safety:** All four apps hardcode `appsettings.json` in `AppContext.BaseDirectory`, and [scripts/provision_db.ps1](../../scripts/provision_db.ps1) defaults to `vista_central`. Launching apps as-is mutates live/dev data and fiscal sequences.
   * **Host RAM Ceiling:** The target Windows 10 Home laptop has `5.9 GB` usable RAM (`1.1 GB` free while Antigravity runs). Running a second Electron IDE (ZCode) simultaneously, leaving `VBCSCompiler.exe` build servers resident, or opening multiple VISTA executables concurrently causes pagefile thrashing and false timeouts.
   * **Unconditional POS Auto-Print:** Every completed POS checkout calls `PrintDocument.Print()` against the Windows default printer, popping a blocking native **Microsoft Print to PDF** save dialog or an `InvalidPrinterException` modal on machines without a thermal receipt printer.
   * **Read-Only Code Protection:** Automated QA agents must test and report defects for Antigravity to fix without ever editing `src/`, `db/`, `shared-primitives/`, or polluting `git status`.

## Goals

*   **G1 — Validate `cua-driver` Viability on Day 0 (150% DPI Gate):** Execute a mandatory Phase 0 smoke test proving `cua-driver` MCP accurately targets and drives staged `Release` WinForms controls (`LoginForm` inline validation, `DataGridView`, `NumericUpDown`, modal `CartDiscountDialog` `F4` -> `Esc`) on Windows 10 Home at `150%` display scaling (`144 DPI`, `1920×1080` physical = `1280×720` logical) under `HighDpiMode.PerMonitorV2` within a `<= 450 MB` incremental RAM ceiling—with an explicit fallback specification to a standalone `FlaUI.UIA3` CLI bridge (`tools/vista-uia-cli/`) if Phase 0 fails.
*   **G2 — Zero Production-Code Coupling & Strict Isolation:** Stage unmodified `Release` binaries into gitignored `artifacts/qa-stage/` wired exclusively to `vista_test` (`vista_test_*` DB accounts, `MaximumPoolSize=5`), making zero changes to `src/`, `.vbproj`, `.slnx`, or `shared-primitives/`, and guaranteeing `vista_central` and local `appsettings.json` files are never read or mutated.
*   **G3 — Module-by-Module Then Cross-Module Adversarial Coverage:** Test all 4 modules individually first (`Auth/RBAC`, `VISTA.Procurement`, `VISTA.Inventory`, `VISTA.PointOfSale`, `VISTA.Accounting`) using minimal audited SQL fixtures (`scripts/qa/fixtures/`) for independent post-fix re-runs, then run a clean-seed ([db/04_seed.sql](../../db/04_seed.sql)) sequential 4-app cross-module synergy relay (`Procurement -> Inventory -> POS -> Accounting`).
*   **G4 — Cover All Four Evaluator Attack Categories:** Verify (1) UI crashes, invalid/boundary inputs, re-entrancy, and modal cancel/reopen behavior; (2) RBAC, `Owner` read-only shells, forced password rotation, 5-strike lockout, and unrotated Manager override denial; (3) bit-exact UI-displayed vs. MariaDB financial/FIFO/VAT/BIR SHA-256 chain parity via deterministic read-only SQL audits (`vista_test_acc`); and (4) out-of-band SQL optimistic `RowVersion` conflicts (both modal `ConcurrencyConflictForm` and POS inline `lblNoticeBanner`) plus pessimistic `SELECT ... FOR UPDATE` lock contention.
*   **G5 — Safe Desktop, Printer & Memory Discipline:** Enforce a strict 1-VISTA-executable-at-a-time sequential lifecycle, `dotnet build-server shutdown` after staging, PID/HWND foreground verification, Windows Event Viewer crash log capture (`.NET Runtime` Event ID 1026 / `Application Error` Event ID 1000), and a hybrid POS printer workflow (`VISTA-QA-Null` on `NUL:` for general runs + 1 explicit `Microsoft Print to PDF` Cancel -> `ReceiptPreviewDialog` fallback check, always restoring `EPSON L3110 Series` on teardown).
*   **G6 — Actionable Triage Artifacts & Portable Runner Design:** Emit structured defect reports, failure screenshots, SQL audit dumps, and crash logs into gitignored `artifacts/qa-reports/<run-id>/` mapped directly to [GEMINI.md](../../GEMINI.md) §2.5 tiers (`Tier-1`/`Tier-2`/`Tier-3`) and QA severities (`BLOCKER`/`MAJOR`/`MINOR`/`NIT`, extending [visual_critic_rubric.md](../../.agents/skills/vista-winforms-design/references/visual_critic_rubric.md)'s `BLOCKER`/`MAJOR`/`NIT` with `MINOR` for functional QA). Keep PowerShell scripts (`scripts/qa/`) and `.agents/skills/vista-adversarial-qa/` charters runner-agnostic (supported by root [AGENTS.md](../../AGENTS.md) auto-discovery) so the user can optionally close Antigravity and run standalone ZCode second-model passes.

## Non-Goals

*   **NG1 — Simultaneous Dual-IDE or Dual-Driver Execution:** Running Antigravity and ZCode at the same time on this `5.9 GB` RAM laptop, or combining `cua-driver` and ZCode Computer Use in the same run.
*   **NG2 — Separate ZCode Clone or GitHub PR Automation:** Creating a duplicate repository checkout or allowing QA sessions to edit source code, commit, or open GitHub PRs. QA runs remain strictly non-mutating on tracked repository files; Antigravity owns code fixes and local commits.
*   **NG3 — Duplicating Deterministic Unit, CUJ, Static Layout, or Idle-Timer Gates:** Exhaustive VAT/rounding/proration arithmetic permutations ([scripts/test_all.ps1](../../scripts/test_all.ps1) `-IncludeCuj`), static 175-target visual layout audits ([scripts/preview_ui.ps1](../../scripts/preview_ui.ps1)), and waiting 20 real minutes for `WinFormsIdleMonitor` countdowns stay in existing automated suites.
*   **NG4 — Multi-Window Concurrent GUI Launches:** Running 2–4 VISTA executables simultaneously to simulate concurrency or synergy. VISTA has zero IPC; synergy runs sequentially and concurrency uses out-of-band headless SQL perturbations against a single open GUI.
*   **NG5 — Production Source Instrumentation:** Adding test flags, conditional QA hooks, or extra NuGet packages to `src/` or `shared-primitives/` (which would violate [scripts/verify_shared_primitives.ps1](../../scripts/verify_shared_primitives.ps1) parity and alter production binaries).
*   **NG6 — Primary ZCode Adapter (`FlaUI.UIA3` CLI, Computer Use OFF):** [`flaui_cli.md`](../../.agents/skills/vista-adversarial-qa/references/adapters/flaui_cli.md) (`tools/vista-uia-cli/`) is the primary ZCode adapter with native Computer Use turned **OFF** (because ZCode Computer Use deadlocked on synchronous modals); [`zcode_standalone.md`](../../.agents/skills/vista-adversarial-qa/references/adapters/zcode_standalone.md) is superseded. It stays outside `src/` and coexists with the Antigravity `cua-driver` and Two-Machine Remote-Host Relay ([`remote_host_workflow.md`](../plans/remote_host_workflow.md)) paths.

## Open Questions

None currently open. All upstream architectural questions from `concepts_brief.md` were resolved before drafting; any new ambiguities discovered during review or implementation will be recorded here before proceeding.

## Critical User Journeys (CUJs)

### CUJ 1: Phase 0 Desktop Driver Smoke Test & 150% DPI Verification

*   **Given**: XAMPP MariaDB is running (`innodb_lock_wait_timeout <= 5`, `STRICT_TRANS_TABLES`), `cua-driver` MCP is registered in Antigravity, the laptop display is at `150%` scaling (`144 DPI`, `1920×1080` physical = `1280×720` logical), and [scripts/qa/stage_qa.ps1](../../scripts/qa/stage_qa.ps1) has staged `Release` binaries into `artifacts/qa-stage/` wired to `vista_test`.
*   **When**: The operator launches the Phase 0 smoke charter against staged `VISTA.PointOfSale.exe` via a fresh read-only QA subagent.
*   **Then**: The subagent accurately targets `LoginForm` (inline `lblError` validation), reads and clicks a `DataGridView` row, enters a value into `NumericUpDown`, opens and dismisses a modal dialog (`CartDiscountDialog` `F4` -> `Esc`), stays within `<= 450 MB` incremental RAM with zero `1.5x` DPI click drift, and exits cleanly with zero leaked `VISTA.*.exe` processes. If any check fails, the operator records the failure and invokes the `FlaUI.UIA3` fallback path instead of authoring full charters against a broken driver.

### CUJ 2: Standalone Module Adversarial Audit (Auth, Procurement, Inventory, POS, or Accounting)

*   **Given**: [scripts/qa/stage_qa.ps1](../../scripts/qa/stage_qa.ps1) has reset `vista_test`, applied the module's deterministic fixture (or clean unrotated seed for Charter 1 Auth), switched the default printer to `VISTA-QA-Null` for general POS runs (after saving `EPSON L3110 Series`), and shut down `.NET` build servers.
*   **When**: The parent orchestrator launches one staged `Release` module executable and spawns a fresh read-only QA subagent (`EnableWriteTools: false`, `EnableMCPTools: true`) executing that module's charter under `.agents/skills/vista-adversarial-qa/`.
*   **Then**: The subagent probes invalid/boundary inputs, modal cancel/reopen paths, live RBAC/Manager-override boundaries, and (for POS) 1 explicit `Microsoft Print to PDF` Cancel -> `ReceiptPreviewDialog` fallback check; the parent runs post-action read-only SQL parity audits (`vista_test_acc`), harvests Windows Event Viewer crash logs, kills the staged process, restores `EPSON L3110 Series`, and writes a structured Tier-1/2/3 defect report + failure screenshots into `artifacts/qa-reports/<run-id>/<phase>/` while `git status` remains clean.

### CUJ 3: Mid-Dialog Out-of-Band Concurrency Verification (`RowVersion` & `FOR UPDATE`)

*   **Given**: A single staged VISTA executable is open on an edit dialog (e.g., `PurchaseOrderEditorDialog`, `ProductEditorDialog`, `VatSettingsControl`, or `SalesCartControl` checkout cart) against `vista_test`.
*   **When**: The QA subagent pauses at the save/pay boundary and messages the parent orchestrator (`READY_FOR_CONFLICT`); the parent runs a whitelisted [scripts/qa/qa_probe.ps1](../../scripts/qa/qa_probe.ps1) verb against `vista_test` (bumping `RowVersion` for optimistic tests or holding a `SELECT ... FOR UPDATE` lock for 2s / >6s for pessimistic tests) and replies (`INJECTED`); the subagent clicks Save or Pay.
*   **Then**: Edit dialogs display modal `ConcurrencyConflictForm` and reload cleanly on Retry, `SalesCartControl` displays its inline red `lblNoticeBanner` with refreshed totals without crashing, pessimistic 2s locks succeed transparently via `DeadlockRetryHelper`, and 34s locks (`> 26–28s` bounded retry exhaustion) surface clean error feedback with zero partial MariaDB commits.

### CUJ 4: End-to-End 4-App Cross-Module Synergy & MariaDB Parity Relay

*   **Given**: `vista_test` is freshly provisioned from clean [db/04_seed.sql](../../db/04_seed.sql) (with `LastPasswordChangeAt` stamped on all 7 accounts and zero synthetic transactional fixtures).
*   **When**: The orchestrator executes a strict 1-app-at-a-time sequential Non-VAT business-day relay—launching and closing `VISTA.Procurement` (vendor catalog + PO + goods receipt + partial AP payment) -> `VISTA.Inventory` (verify FIFO batch + cycle audit or shrinkage write-off with Manager override) -> `VISTA.PointOfSale` (Cash + *utang* checkout + partial return) -> `VISTA.Accounting` (`'Operating'` expense, P&L reconciliation, BIR `2551Q`, clean `2/2` `TamperAuditControl` verification, and `OwnerDashboardControl`)—running `qa_probe.ps1 audit` after each hop (`12%` VAT `2550M`, `SLS`/`SLP` RELIEF, `probe-bir-triggers`, and `tamper-sale-line` are verified in standalone Charter `05_accounting.md`).
*   **Then**: Displayed figures across all four UIs reconcile to the exact centavo against MariaDB ground truth, `TamperAuditControl` reports `2/2` valid receipts, and all consolidated evidence is saved under `artifacts/qa-reports/<run-id>/06-synergy/`.

### CUJ 5: Optional Standalone ZCode Second-Model Adversarial Pass

*   **Given**: Antigravity is closed to free host RAM, and the developer opens this workspace in ZCode using the primary `FlaUI.UIA3` CLI adapter (`tools/vista-uia-cli/`, Computer Use **OFF**).
*   **When**: The developer invokes the portable `.agents/skills/vista-adversarial-qa/` skill using the ZCode runner adapter and runs the same [scripts/qa/stage_qa.ps1](../../scripts/qa/stage_qa.ps1) and [scripts/qa/qa_probe.ps1](../../scripts/qa/qa_probe.ps1) commands.
*   **Then**: ZCode executes the same domain charters against `vista_test` using an independent model family (GLM), writes defect findings into `artifacts/qa-reports/<run-id>/` with zero edits to tracked repository files (verified by `git status`), and hands the report back for Antigravity to triage and fix.

## Technical Plan (Architecture)

### 1. System Topology & 3-Zone Privilege Matrix

To isolate production code and `vista_central` while supporting stateful UI testing, out-of-band SQL concurrency checks, and structured reporting within `1.1 GB` free RAM, the harness partitions all assets into three privilege zones controlled by a **Split-Plane Orchestrator**:

| Zone | Scope | Allowed Operations | Owner |
| :--- | :--- | :--- | :--- |
| **Zone A — Immutable Repo** | `src/`, `db/`, `shared-primitives/`, `docs/`, `scripts/`, `.agents/`, `vista_central` | Strictly read-only during QA runs (`git status` must stay clean before and after every charter) | Protected by `EnableWriteTools: false` + post-run `git status` check |
| **Zone B — Disposable Sandbox** | `artifacts/qa-stage/` (`Release` binaries + generated `vista_test` configs), MariaDB `vista_test`, temporary `VISTA-QA-Null` default printer | Build/stage, reset DB, launch/kill 1 EXE at a time, drive UI via `cua-driver`, inject whitelisted SQL faults | Parent Orchestrator (scripts/SQL/lifecycle) + QA Subagent (GUI only) |
| **Zone C — Evidence Sink** | `artifacts/qa-reports/<YYYYMMDD-HHmmss>_<sha>/` | Write `run-manifest.json`, `SUMMARY.md`, per-phase `defect-report.md`, cropped failure PNGs, `sql-audits/`, `exports/`, `crash-events.log` | Parent Orchestrator (plus `SaveFileDialog` exports directed into `exports/`) |

```text
+-------------------------------------------------------------------------+
| Antigravity Parent Orchestrator (Zone B control + Zone C writer)        |
|  - scripts/qa/stage_qa.ps1   (Release copy, purge appsettings*, DB seed)|
|  - scripts/qa/printer_ctl.ps1 (VISTA-QA-Null / PDF / restore EPSON)     |
|  - scripts/qa/qa_probe.ps1   (vista_test_acc audits, SQL fault inject,  |
|                               teardown, Windows Event Log crash harvest)|
+-------------------+-----------------------------------+-----------------+
                    | 1. Launch 1 staged EXE (PID)      | 3. send_message
                    | 2. Spawn fresh QA Subagent        |    READY_FOR_CONFLICT
                    |    (EnableWriteTools: false,      |    <-> INJECTED
                    |     EnableMCPTools: true)         | 4. Return findings
                    v                                   v
+---------------------------------------+   +-----------------------------+
| Fresh Read-Only QA Subagent           |   | MariaDB (vista_test ONLY)   |
|  - Reads .agents/skills/ charter      |   |  - vista_test_{pur,inv,     |
|  - Drives ONLY staged VISTA.*.exe     |   |    pos,acc} (MaxPoolSize=5) |
|    via cua-driver MCP (UIA-first)     |   |  - Fail-closed DB=vista_test|
+-------------------+-------------------+   +--------------+--------------+
                    | Win32 / UIA + cropped PNGs           ^
                    v                                      | MySqlConnector
+----------------------------------------------------------+--------------+
| Single Staged Release Binary (artifacts/qa-stage/<Module>/VISTA.*.exe)  |
|  - HighDpiMode.PerMonitorV2 @ 150% (144 DPI = 1280x720 logical DIPs)    |
|  - Generated appsettings.json (vista_test only; zero src/ changes)      |
+-------------------------------------------------------------------------+
```

### 2. Staging, Database Reset & Fixture Layer ([scripts/qa/stage_qa.ps1](../../scripts/qa/stage_qa.ps1))

[scripts/qa/stage_qa.ps1](../../scripts/qa/stage_qa.ps1) is the sole entry point for preparing Zone B. Agents never invoke [scripts/provision_db.ps1](../../scripts/provision_db.ps1) directly because its `$Database` parameter defaults to `vista_central`.

1. **Hardcoded Target Safety:** `stage_qa.ps1` hardcodes `$Database = 'vista_test'` with no override parameter.
2. **Pre-Flight Checks:**
   * Terminates any lingering processes whose executable path starts with `artifacts\qa-stage\`.
   * Checks free physical RAM via `Win32_OperatingSystem` and logs host display DPI/resolution (`150%`, `144 DPI`, `1920×1080` physical = `1280×720` logical).
   * Verifies XAMPP MariaDB is reachable and delegates `vista_test` recreation to [scripts/provision_db.ps1](../../scripts/provision_db.ps1) `-Database vista_test -Recreate` (which enforces `innodb_lock_wait_timeout <= 5` and `STRICT_TRANS_TABLES`).
3. **Clean `Release` Staging & Memory Reclamation:**
   * Builds `Release` via [scripts/build_all.ps1](../../scripts/build_all.ps1) when `-Build` is passed or `Release` binaries are missing, then immediately executes `dotnet build-server shutdown` to release `400–800 MB` held by resident `VBCSCompiler.exe` and MSBuild worker nodes.
   * Wipes `artifacts/qa-stage/<Module>/`, copies `src/<Module>/<Module>/bin/Release/net10.0-windows/*`, and **deletes every inherited `appsettings*.json` file** (`appsettings.json`, `appsettings.Local.json`, `appsettings.Production.json`, `appsettings.Example.json`) copied from build outputs.
   * Generates a fresh `artifacts/qa-stage/<Module>/appsettings.json` matching each module's `vista_test_*` account (`VistaTestPur!2026`, `VistaTestInv!2026`, `VistaTestPos!2026`, `VistaTestAcc!2026`), verified connection tail (`AllowZeroDateTime=True;ConvertZeroDateTime=True;UseAffectedRows=True;DefaultCommandTimeout=10;SslMode=Preferred;MaximumPoolSize=5;`), and `"TerminalId": "POS-01"` for `VISTA.PointOfSale`.
   * Runs a fail-closed validation parsing all 4 generated `appsettings.json` files and aborting with exit code `1` if any string references `vista_central`, `CHANGE_ME`, or a database other than `vista_test`.
4. **Auth Preparation & Deterministic SQL Fixtures:**
   * `-SkipPasswordRotation` stamps `LastPasswordChangeAt = UTC_TIMESTAMP(6)`, `FailedLoginAttempts = 0`, `LockedUntil = NULL` across **all 7** `Sys_UserAccounts` (`manager`, `owner`, `superadmin`, `p_clerk`, `inv_clerk`, `cashier`, `accountant`) so non-auth charters bypass forced first-login rotation and `VerifyManagerOverrideAsync` succeeds for `manager`/`superadmin`. Charter 1 (`01_auth_rbac`) omits this flag so forced rotation, unrotated Manager override denial, and 5-strike lockout are tested against raw [db/04_seed.sql](../../db/04_seed.sql).
   * `-Fixture <clean|inv_ready|pos_ready_nonvat|pos_ready_vat|acc_ready>` loads a minimal audited SQL file from `scripts/qa/fixtures/` (each file begins with a guard verifying `DATABASE() = 'vista_test'`):
     * `clean`: raw [db/04_seed.sql](../../db/04_seed.sql) (used by Charter 1 Auth, Charter 2 Procurement, and Charter 6 Synergy Relay).
     * `inv_ready`: adds minimal `Pur_VendorProducts` and `Inv_StockBatches` (unexpired, near-expiry, and expired FIFO lots) so standalone `VISTA.Inventory` tests FIFO valuation, cycle audit, and expiry shrinkage write-offs without running Procurement first.
     * `pos_ready_nonvat` / `pos_ready_vat`: adds sellable mixed Vatable + VAT-Exempt `Inv_StockBatches`, one active and one blocked `Pos_CreditAccounts` balance, a pre-opened `Pos_CashierShifts` row on `POS-01` for `cashier`, and sets `Pos_VatConfiguration` (`IsVatRegistered = 0` for Non-VAT `2551Q` vs. `IsVatRegistered = 1` with valid BIR TIN `123-456-789-000` for 12% VAT `2550M`/`2550Q`).
     * `acc_ready`: adds minimal posted PO/GR/AP, sales/receipts with valid SHA-256 chain entries, and operating expenses so standalone `VISTA.Accounting` can verify P&L, `2550M`/`2551Q`, `SLS`/`SLP`, and `TamperAuditControl` independently.
5. **Stage Manifest:** Writes `artifacts/qa-stage/stage-manifest.json` recording Git short SHA, timestamp, active fixture, rotation flag, and staged module paths.

### 3. Hybrid POS Printer Control ([scripts/qa/printer_ctl.ps1](../../scripts/qa/printer_ctl.ps1))

Because `SalesCartControl.ExecuteCheckoutAsync()` and `ReceiptPreviewDialog` unconditionally invoke `PrintDocument.Print()` against the Windows default printer, [scripts/qa/printer_ctl.ps1](../../scripts/qa/printer_ctl.ps1) manages printer state without touching `src/`:

*   `setup-null-printer` *(one-time elevated UAC setup)*: Installs a local printer named `VISTA-QA-Null` using the built-in Windows `Generic / Text Only` driver bound to port `NUL:`.
*   `use-null`: Queries `Win32_Printer` for the current default printer, saves it to `artifacts/qa-stage/printer-state.json` (default fallback: `EPSON L3110 Series`), and sets `VISTA-QA-Null` as default so routine POS checkouts complete silently in `<50 ms` with zero modal dialogs.
*   `use-pdf`: Temporarily switches default printer to `Microsoft Print to PDF` exclusively for the single Charter 4 fallback test (`Checkout -> Cancel Save Print Output As dialog via Esc -> Click Yes on Printer Warning -> Verify ReceiptPreviewDialog green SHA-256 Verified banner`).
*   `restore`: Always runs in teardown (`try/finally` and `qa_probe.ps1 teardown`), restores `EPSON L3110 Series` (or the recorded prior default), and asserts the restored default printer via `Win32_Printer`.

### 4. SQL Parity Auditor, Fault Injector & Crash Harvester ([scripts/qa/qa_probe.ps1](../../scripts/qa/qa_probe.ps1))

[scripts/qa/qa_probe.ps1](../../scripts/qa/qa_probe.ps1) implements all Zone B database probes and Zone C diagnostics. Every SQL invocation hardcodes `vista_test` and fails closed if `SELECT DATABASE() != 'vista_test'`.

1. **Read-Only Parity Audits (`audit -Scope <procurement|inventory|pos|accounting|synergy> -OutDir <dir>`):**
   * Connects exclusively with least-privilege `vista_test_acc` (which holds `SELECT` on all 51 tables and 3 views across [db/05_grants.sql](../../db/05_grants.sql), [db/06_gl_and_shifts.sql](../../db/06_gl_and_shifts.sql), [db/07_activity_logs.sql](../../db/07_activity_logs.sql), and [db/08_procurement_closed_loop.sql](../../db/08_procurement_closed_loop.sql)).
   * Exports deterministic JSON + Markdown snapshots verifying:
     * **Procurement:** PO header/line totals vs. `Pur_GoodsReceipts` received quantities, `Pur_AccountsPayable` balances, and 20% ex-VAT intake retail markup rules.
     * **Inventory:** `SUM(Inv_StockBatches.QuantityRemaining)` vs. `v_CurrentStock`, net `Inv_StockMovements` ledger sum, FIFO lot consumption order, and `Inv_ShrinkageRecords` write-off accuracy.
     * **Point of Sale:** `Pos_SalesTransactions` totals vs. `Pos_SalesTransactionLines`, VAT/Non-VAT split, `Pos_SalesReturns` remainder caps, `Pos_CreditAccounts.CurrentBalance` vs. credit sales minus `Pos_CreditPayments`, and `Pos_OfficialReceipts` / `Pos_ReceiptIntegrity` SHA-256 hash-chain continuity from genesis `REPEAT('0', 64)`.
     * **Accounting & Synergy:** Cross-module centavo reconciliation across `Acc_RevenueRecords`, `Inv_SaleCogs`, `Acc_ExpenseRecords`, `Inv_ShrinkageRecords`, `Acc_VatReturns`, and `Acc_FinancialPeriods`.
2. **Out-of-Band Concurrency & Integrity Perturbations (`inject -Verb <verb> ...`):**
   * Invoked **only** by the Parent Orchestrator during a subagent `send_message` handshake (`READY_FOR_CONFLICT` -> parent runs verb -> replies `INJECTED`):
     * `bump-rowversion -Table <table> -Id <id>`: Validates `<table>` against the closed allowlist of VISTA's 22 `RowVersion` tables and increments `RowVersion = RowVersion + 1` in `vista_test` (testing modal `ConcurrencyConflictForm` on edit dialogs).
     * `bump-product-price -Id <id> -Delta <decimal>`: Updates `Inv_Products.RetailPrice` and increments `RowVersion` in `vista_test` (testing `CheckoutService` semantic quote parity and inline red `lblNoticeBanner` quote refresh on `SalesCartControl`).
     * `hold-lock -Table <table> -Id <id> -Seconds <2|34>`: Runs an uncommitted `BEGIN; SELECT * FROM <table> WHERE Id = <id> FOR UPDATE; SELECT SLEEP(<Seconds>); ROLLBACK;` transaction (`2s` to verify transparent `DeadlockRetryHelper` retry; `34s` to exceed the `5 × ~5.2s + 0.75s` bounded retry budget and verify clean `1205` exhaustion error handling with zero partial commit).
     * `tamper-sale-line -LineId <id>`: Mutates one `Pos_SalesTransactionLines` row in `vista_test` to trigger a genuine canonical SHA-256 mismatch in `ReceiptPreviewDialog` and `TamperAuditControl` without altering or dropping [db/03_triggers.sql](../../db/03_triggers.sql).
     * `probe-bir-triggers`: Attempts direct `UPDATE` and `DELETE` on `Pos_OfficialReceipts`, `Pos_ReceiptIntegrity`, `Acc_TamperAuditLog`, `Acc_JournalEntries`, `Acc_JournalEntryLines`, `Acc_ChartOfAccounts`, and `Sys_ActivityLogs` (`14` base triggers), plus `Pur_VendorReturns` and `Pur_VendorReturnLines` (`3` conditional RTV triggers when rows exist, `17` total), and asserts all reject with `SQLSTATE '45000'`.
     * `unlock-user -Username <name>`: Resets `FailedLoginAttempts = 0, LockedUntil = NULL` after Charter 1 lockout verification.
3. **Process Teardown & Crash Harvesting (`teardown -Since <iso-timestamp> -OutDir <dir>`):**
   * Kills any remaining `artifacts\qa-stage\**\VISTA.*.exe` processes and checks MariaDB `SHOW PROCESSLIST` for leaked `vista_test_*` sessions.
   * Invokes `scripts/qa/printer_ctl.ps1 restore` to guarantee `EPSON L3110 Series` is restored.
   * Queries Windows Event Viewer `Application` log since `-Since` for `.NET Runtime` (Event ID `1026`) and `Application Error` (Event ID `1000`) entries matching `VISTA.*.exe`, writing full CLR stack traces to `crash-events.log` so silent `WinExe` crashes never go unrecorded.

### 5. Execution Protocol, Phase 0 `150%` DPI Gate & `FlaUI.UIA3` Escape Hatch

1. **Strict Single-App Relay & Subagent Discipline:**
   * Only **one** staged `VISTA.*.exe` runs at a time across both standalone charters and the Charter 6 synergy relay (`Procurement -> close -> Inventory -> close -> POS -> close -> Accounting -> close`), keeping peak incremental RAM around `~250–350 MB` inside the `1.1 GB` free ceiling.
   * Every QA subagent starts in a fresh context (`EnableWriteTools: false`, `EnableMCPTools: true`), verifies the foreground window PID/title matches the launched staged `VISTA.*.exe` before sending input, targets controls via WinForms `.Name` (`AutomationId`) first, uses keyboard shortcuts (`F2`/`F4`/`F8`/`F12`, `Enter`) where reliable, keeps each charter under `<= 30` GUI actions and `< 10` minutes (avoiding `WinFormsIdleMonitor`'s 19-minute idle modal), and saves window-cropped PNGs only on screen transitions, assertions, and failures.
   * All Accounting CSV/PDF `SaveFileDialog` exports are directed into `artifacts/qa-reports/<run-id>/<phase>/exports/` so the parent can verify valid UTF-8 BOM CSV or PDF header bytes.
2. **Phase 0 Go/No-Go Smoke Gate (`00_smoke_dpi`):**
   * Executed before authoring or running Charters 1–6, against staged `Release` `VISTA.PointOfSale.exe` at confirmed `150%` scaling (`144 DPI`, `1920×1080` physical = `1280×720` logical):
     * Click accuracy on `LoginForm` under `HighDpiMode.PerMonitorV2` (zero `1.5x` coordinate offset).
     * Reading and double-clicking a `DataGridView` row (plus SKU `Enter` add path).
     * Entering a numeric value into composite `NumericUpDown` (`nudTendered`).
     * Opening and dismissing a modal dialog (`CartDiscountDialog` `F4` -> `Esc`).
     * Peak incremental host RAM delta `<= 450 MB` and clean teardown.
3. **FlaUI.UIA3 Bridge (`tools/vista-uia-cli/` — Primary ZCode Adapter, Modal-Safe QA):**
   * Activated on 2026-12-12 after ZCode Computer Use's post-click settle deadlocked on synchronous modals (Win32 `MessageBox` and WinForms `ManagerOverrideDialog`) even though Phase 0 passed. The bridge is a standalone `.NET 10` `FlaUI.UIA3` console app under `tools/vista-uia-cli/` (outside `src/`, invisible to [scripts/verify_shared_primitives.ps1](../../scripts/verify_shared_primitives.ps1) and [scripts/build_all.ps1](../../scripts/build_all.ps1)) exposing deterministic UIA commands (`launch`, `controls`, `tree`, `click-id`, `set-text`, `dblclick-grid-row`, `screenshot`, `close`) plus `windows`, `select-item`, `send-keys`, and `wait-window`. Clicks use `SendInput` without `WaitForInputIdle`; modals are discovered by PID/HWND, `controls` emits compact low-token control lines, and screenshots use `PrintWindow`. With ZCode's Computer Use plugin disabled, [`flaui_cli.md`](../../.agents/skills/vista-adversarial-qa/references/adapters/flaui_cli.md) serves as the primary ZCode adapter using a thin orchestrator + 1 fresh subagent per charter (build/usage: [`README.md`](../../tools/vista-uia-cli/README.md)).

### 6. Portable Skill Layout, Evidence Schema & Governance Integration

To ensure both Antigravity (`cua-driver`) and standalone ZCode (with Antigravity closed) share one source of truth without violating [GEMINI.md](../../GEMINI.md) root hygiene:

*   **`.agents/skills/vista-adversarial-qa/` Layout:**
    *   `SKILL.md`: Shared 3-Zone Privilege Matrix, RAM/single-app rules, hands-off desktop warning, and severity/tier routing.
    *   `references/charters/`: 7 driver-agnostic charters (`00_smoke_dpi.md`, `01_auth_rbac.md`, `02_procurement.md`, `03_inventory.md`, `04_pos.md`, `05_accounting.md`, `06_synergy_relay.md`) linking directly to authoritative `docs/designs/vista_*.md` anchors rather than duplicating VAT/FIFO/RBAC math.
    *   `references/adapters/`: Thin runner binding sheets (`antigravity_cua.md`, `zcode_standalone.md`, `flaui_cli.md`) mapping abstract charter verbs to host-specific invocations.
    *   `references/defect_report_template.md`: Closed triage schema mapping each finding to `Finding ID` (`<MOD>-<VEC>-<NNN>`), `Severity` (`BLOCKER|MAJOR|MINOR|NIT`, extending [visual_critic_rubric.md](../../.agents/skills/vista-winforms-design/references/visual_critic_rubric.md) with `MINOR` for functional QA), `Governance Tier` (`Tier-1 Code Defect | Tier-2 Spec Inaccuracy | Tier-3 Non-Contract Noise` per [GEMINI.md](../../GEMINI.md) §2.5), `Classification` (`Product Defect | Harness/Env Failure`), `Repro Steps`, `Expected Contract` link, `Actual`, `Screenshot`, and `SQL Audit Excerpt`.
*   **Run-Scoped Evidence Tree (Gitignored):**
    ```text
    artifacts/qa-reports/<YYYYMMDD-HHmmss>_<git-short-sha>/
      run-manifest.json
      SUMMARY.md
      00-smoke/ ... 06-synergy/
        defect-report.md
        crash-events.log
        screenshots/<finding-id>_<step>.png
        sql-audits/<scope>[_<label>]_audit.json
        exports/<exported-csv-or-pdf>
    ```
*   **Repository Gate Parity:** Update `.gitignore` to ignore `artifacts/qa-stage/` and `artifacts/qa-reports/`, generalize [scripts/verify_docs_links.ps1](../../scripts/verify_docs_links.ps1) to scan `.agents/skills/` recursively (instead of only `vista-winforms-design`), and add one discovery pointer in [docs/README.md](../README.md) (paired with root [AGENTS.md](../../AGENTS.md) and `.zcode/` in `.gitignore`, permitting only [GEMINI.md](../../GEMINI.md) and [AGENTS.md](../../AGENTS.md) as root markdown files).

## Alternatives Considered

### Alternative A: ZCode Native Computer Use as Primary Runner (Alongside Antigravity)

*   **Pros**: Uses an independent model family (GLM) with zero shared build memory from Antigravity sessions and includes built-in Windows screenshot-to-mouse/keyboard Computer Use without installing `cua-driver`.
*   **Cons**: ZCode is a second Electron desktop IDE (`~600 MB–1.2 GB` RAM). Running it simultaneously with Antigravity (`1.1 GB` free RAM on a `5.9 GB` usable Windows 10 Home laptop), XAMPP MariaDB, and `.NET 10` WinForms apps triggers heavy disk paging and false UI/database timeouts. ZCode Computer Use also takes over the live foreground desktop exclusively and lacks a tool-level read-only filesystem lock on `src/`.
*   **Reason for Rejection**: Rejected by author: host hardware cannot run two Electron IDEs concurrently without memory thrashing. Retained only as an optional standalone second-model QA pass (with Antigravity closed) reusing the same `scripts/qa/` scripts and `.agents/skills/vista-adversarial-qa/` charters.

### Alternative B: Combining ZCode Computer Use and `cua-driver` Simultaneously

*   **Pros**: None in practice beyond theoretical cross-checking within one session.
*   **Cons**: Two desktop automation engines fighting over the same Windows window handles, focus, and cursor input create non-deterministic click collisions while doubling memory and token cost.
*   **Reason for Rejection**: Rejected by author: redundant desktop drivers introduce focus races and resource waste without improving defect detection.

### Alternative C: Separate ZCode Workspace Clone Issuing GitHub Pull Requests

*   **Pros**: Physically separates QA runs into a second directory checkout so edits inside ZCode cannot directly touch the primary working copy.
*   **Cons**: Contradicts the strict read-only QA boundary (allowing the QA agent to edit code and open PRs), duplicates build artifacts on `39.1 GB` free disk, adds GitHub remote/auth/branch-sync overhead for a local-only repository with no configured remote, and bypasses local [GEMINI.md](../../GEMINI.md) five-gate verification and atomic commit rules.
*   **Reason for Rejection**: Rejected by author: adds remote Git and workspace-duplication overhead while violating the rule that QA strictly reports defects for Antigravity to fix locally.

### Alternative D: Root `AGENTS.md` File for ZCode Workspace Discovery

*   **Pros**: Matches ZCode's default root instruction file convention without extra navigation.
*   **Cons**: Initially failed [scripts/verify_docs_links.ps1](../../scripts/verify_docs_links.ps1) when Gate 5 enforced [GEMINI.md](../../GEMINI.md) as the sole root markdown file (`<= 24,000` bytes).
*   **Reason for Rejection**: Initially rejected to preserve the single-root-markdown Gate 5 rule, and replaced by `.agents/skills/vista-adversarial-qa/` plus a discovery link in [docs/README.md](../README.md). Later adopted via commit `7f27282` by adding a concise root [AGENTS.md](../../AGENTS.md) forwarding to [GEMINI.md](../../GEMINI.md) and updating [scripts/verify_docs_links.ps1](../../scripts/verify_docs_links.ps1) to permit only [GEMINI.md](../../GEMINI.md) and [AGENTS.md](../../AGENTS.md) in the root (each `<= 24,000` bytes).

### Alternative E: Custom Second Local MCP Server for `vista_test` SQL Audits & Perturbations

*   **Pros**: Allows a read-only QA subagent (`EnableWriteTools: false`) to invoke allowlisted `vista_test` SQL audit and concurrency-perturbation verbs inline without messaging the parent orchestrator.
*   **Cons**: Introduces a custom MCP server to build, register, debug, and maintain alongside `cua-driver`, and couples mid-dialog perturbation workflows to MCP instead of plain scripts portable to standalone ZCode.
*   **Reason for Rejection**: Rejected by author: a Parent Orchestrator `send_message` handshake over plain `scripts/qa/` PowerShell verbs (`stage_qa.ps1`, `printer_ctl.ps1`, `qa_probe.ps1`) achieves the same Zone A isolation with zero additional MCP server maintenance.

### Alternative F: Cancelling `Microsoft Print to PDF` on Every POS Checkout (Without `VISTA-QA-Null`)

*   **Pros**: Requires zero one-time UAC printer setup on Windows 10 Home.
*   **Cons**: Every POS checkout and receipt reprint opens a blocking native Win32 **"Save Print Output As"** dialog followed by a `"Printer Warning"` `MessageBox`, adding slow modal-dismissal overhead and flake risk to every POS test step.
*   **Reason for Rejection**: Rejected by author: replaced by the hybrid printer strategy—one-time UAC setup of `VISTA-QA-Null` (`Generic / Text Only` on `NUL:`) for silent general POS runs, plus one explicit `Microsoft Print to PDF` Cancel -> `ReceiptPreviewDialog` fallback test, always restoring `EPSON L3110 Series` on teardown.

### Alternative G: Coded `FlaUI.UIA3` UI Automation First Instead of `cua-driver`

*   **Pros**: Deterministic WinForms `AutomationId` targeting, `~40 MB` RAM footprint, zero `150%` DPI coordinate drift, and zero external MCP dependency.
*   **Cons**: Pre-scripted UIA tests only check paths anticipated by the script author, missing improvised human break-testing and visual glitches, and require building and maintaining a separate `.NET 10` UI automation project up front.
*   **Reason for Rejection**: Deferred by author as a conditional Day-0 Escape Hatch; activated on 2026-12-12 for ZCode after Computer Use deadlocked on synchronous modals. `cua-driver` remains the primary Antigravity runner; `tools/vista-uia-cli/` (`FlaUI.UIA3`) is the modal-safe fallback.

### Alternative H: Running Multiple VISTA Executables Concurrently for Synergy & Concurrency

*   **Pros**: Visually resembles four operators running four apps side-by-side.
*   **Cons**: Four concurrent `.NET 10` WinForms processes (`~450–600 MB`) plus MariaDB, Antigravity, and `cua-driver` exhaust the `1.1 GB` free RAM budget, causing paging stalls and false MariaDB lock/command timeouts. It is also architecturally unnecessary because VISTA has zero IPC and coordinates solely via MariaDB.
*   **Reason for Rejection**: Rejected by author: violates host RAM limits and offers no coverage gain over a sequential 1-app-at-a-time relay paired with out-of-band headless `mysql.exe` concurrency perturbations.

--------------------------------------------------------------------------------

## Non-Functional Requirements

*   **Security, Database Isolation & Privacy:**
    *   Every QA script (`stage_qa.ps1`, `qa_probe.ps1`) and SQL fixture under `scripts/qa/fixtures/` must hardcode `vista_test` and abort immediately (`exit 1`) if `SELECT DATABASE()` is not `vista_test` or if any generated `appsettings.json` references `vista_central` or `CHANGE_ME`.
    *   All inherited `appsettings*.json` files copied from build outputs into `artifacts/qa-stage/` must be purged before writing generated `vista_test` configs.
    *   Read-only SQL audits must connect exclusively as `vista_test_acc` (never `root`); admin credentials are used only for [provision_db.ps1](../../scripts/provision_db.ps1) `-Recreate`, fixture loading, and allowlisted `qa_probe.ps1 inject` verbs on `vista_test`.
    *   Because `cua-driver` (and optional standalone ZCode) transmits desktop screenshots to an external model provider, QA sessions must run strictly against dummy `vista_test` data with zero personal passwords, tokens, or sensitive windows open on screen or in the clipboard.
    *   Defect reports, SQL audit dumps, and `run-manifest.json` must never log database passwords or user secrets.
    *   QA subagents must verify the foreground window belongs to the launched staged `VISTA.*.exe` PID/title before sending keyboard or mouse events.
*   **Performance, RAM & Token Budget:**
    *   Peak incremental memory during any QA phase must remain `<= 450 MB` (`~250–350 MB` target) via strict 1-app-at-a-time execution, `MaximumPoolSize=5` in staged configs, and `dotnet build-server shutdown` immediately after staging `Release` builds.
    *   Each fresh QA subagent charter is bounded to `<= 30` GUI actions and `< 10` minutes runtime (staying safely below `WinFormsIdleMonitor`'s 19-minute warning dialog).
    *   Control inspection defaults to UIA `AutomationId` lookups; screenshots are cropped to the active `1280×720` logical VISTA window and captured only on screen transitions, visual checks, and failures.
*   **Rollback & Teardown Safety:**
    *   Every QA run wraps execution in deterministic teardown (`qa_probe.ps1 teardown` + `printer_ctl.ps1 restore`) that terminates lingering `artifacts\qa-stage\**\VISTA.*.exe` processes, verifies zero stray `vista_test_*` MariaDB sessions, restores `EPSON L3110 Series` as the Windows default printer (asserted via `Win32_Printer`), and harvests Windows Event Viewer `.NET Runtime` (`1026`) / `Application Error` (`1000`) crash logs.
    *   Deleting `artifacts/qa-stage/` and `artifacts/qa-reports/` leaves the repository and `vista_central` completely unchanged (`git status` clean).

--------------------------------------------------------------------------------

### Additional Resources

*   Workspace governance and 5 verification gates: [GEMINI.md](../../GEMINI.md)
*   System topology, RBAC, and `RowVersion` / `FOR UPDATE` rules: [vista_4app_architecture.md](vista_4app_architecture.md)
*   Schema DDL, 51 tables, 17 immutability triggers, and 4 DB accounts: [vista_schema_ddl.md](vista_schema_ddl.md)
*   Per-module specifications: [vista_procurement.md](vista_procurement.md), [vista_inventory.md](vista_inventory.md), [vista_pos.md](vista_pos.md), [vista_accounting.md](vista_accounting.md)
*   WinForms DPI scaling and Layer-1/2 visual QA standards: [vista_design_system.md](vista_design_system.md) and [.agents/skills/vista-winforms-design/SKILL.md](../../.agents/skills/vista-winforms-design/SKILL.md)
*   Existing automation scripts reused by this harness: [scripts/build_all.ps1](../../scripts/build_all.ps1), [scripts/provision_db.ps1](../../scripts/provision_db.ps1), [scripts/test_all.ps1](../../scripts/test_all.ps1), [scripts/preview_ui.ps1](../../scripts/preview_ui.ps1), [scripts/verify_docs_links.ps1](../../scripts/verify_docs_links.ps1)

### Future Improvements

*   **Optional Production Config Flag for Receipt Auto-Print:** Post-QA (as a separate Tier-2 enhancement outside this zero-`src/`-edit harness), adding an optional `VistaApp:AutoPrintReceipt` or `VistaApp:PrinterName` setting in `VISTA.PointOfSale` `appsettings.json` would prevent real retail deployments without a default thermal printer from encountering unexpected OS print dialogs.
*   **Optional `Application.ThreadException` File Logging:** Adding structured unhandled-exception logging to `Program.vb` across all four apps in a future release would supplement Windows Event Viewer `1026`/`1000` logs during field troubleshooting.

--------------------------------------------------------------------------------

## Detailed Implementation Plan

All changes stay strictly outside production application code (`src/` and `shared-primitives/` remain untouched). Every file to create or modify is enumerated below in execution order.

### Target Files to Create/Modify

#### 1. `.gitignore` (Modify)

*   **Type / Scope**: Repository Hygiene Configuration
*   **Rationale & Proposed Changes**: Add `artifacts/qa-stage/` and `artifacts/qa-reports/` directly beneath `artifacts/ui-previews/` so staged `Release` executables, generated `vista_test` `appsettings.json` files, PNG screenshots, SQL audit dumps, exported CSV/PDF files, and crash logs never dirty `git status` or violate [GEMINI.md](../../GEMINI.md) §2.2.

#### 2. [scripts/verify_docs_links.ps1](../../scripts/verify_docs_links.ps1) (Modify)

*   **Type / Scope**: Governance Gate Script (Gate 5)
*   **Rationale & Proposed Changes**: Generalize the skill directory scan (currently hardcoded to `.agents\skills\vista-winforms-design`) to scan `.agents\skills` recursively for all `*.md` files. This ensures every portable QA skill file, charter, and runner adapter added under `.agents/skills/vista-adversarial-qa/` is automatically verified for broken relative links, invalid `#anchor` targets, and prohibited `docs/archive/` links.

#### 3. [docs/README.md](../README.md) (Modify)

*   **Type / Scope**: Master Documentation Portal
*   **Rationale & Proposed Changes**: Register the finalized QA harness design document ([vista_adversarial_desktop_qa.md](vista_adversarial_desktop_qa.md)) in the active specification table and add one discovery link to `.agents/skills/vista-adversarial-qa/SKILL.md` so both Antigravity and standalone ZCode sessions can locate the QA harness alongside root [AGENTS.md](../../AGENTS.md) auto-discovery.

#### 4. [SITEMAP.md](SITEMAP.md) (Modify)

*   **Type / Scope**: Design Specification Registry
*   **Rationale & Proposed Changes**: Register [vista_adversarial_desktop_qa.md](vista_adversarial_desktop_qa.md) with Date, Author (`Max Sainz`), Target Components (`scripts/qa/`, `.agents/skills/vista-adversarial-qa/`, `artifacts/qa-stage/`, `artifacts/qa-reports/`), and Description to keep [scripts/verify_docs_links.ps1](../../scripts/verify_docs_links.ps1) green.

#### 5. [scripts/qa/printer_ctl.ps1](../../scripts/qa/printer_ctl.ps1) (Create)

*   **Type / Scope**: PowerShell Host Printer Control Utility
*   **Rationale & Proposed Changes**: Neutralizes `VISTA.PointOfSale`'s unconditional `PrintDocument.Print()` default-printer trap without modifying `src/`. Exposes `-Action <setup-null-printer|use-null|use-pdf|restore|status>`, `-FallbackPrinter 'EPSON L3110 Series'`, `-NullPrinterName 'VISTA-QA-Null'`, `-PdfPrinterName 'Microsoft Print to PDF'`, and `-StatePath 'artifacts/qa-stage/printer-state.json'`:
    *   `setup-null-printer`: Requires elevated UAC once; installs local printer `VISTA-QA-Null` using Windows built-in `Generic / Text Only` driver bound to port `NUL:` and confirms registration via `Get-Printer`.
    *   `use-null`: Queries `Win32_Printer` for the current default printer, persists it to `printer-state.json` (fallback `EPSON L3110 Series`), and switches default printer to `VISTA-QA-Null`.
    *   `use-pdf`: Switches default printer temporarily to `Microsoft Print to PDF` exclusively for the single Charter 4 Cancel -> `ReceiptPreviewDialog` fallback test.
    *   `restore`: Restores the recorded default printer (defaulting to `EPSON L3110 Series`), asserts `Default = True` via `Win32_Printer`, and exits non-zero if restoration fails.

#### 6. [scripts/qa/stage_qa.ps1](../../scripts/qa/stage_qa.ps1) (Create)

*   **Type / Scope**: PowerShell Zone B Staging & `vista_test` Provisioning Script
*   **Rationale & Proposed Changes**: Replaces direct calls to [scripts/provision_db.ps1](../../scripts/provision_db.ps1) (which defaults to `vista_central`) with a fail-closed, `vista_test`-only staging entry point. Parameters: `-Build`, `-Fixture <clean|inv_ready|pos_ready_nonvat|pos_ready_vat|acc_ready>`, `-SkipPasswordRotation`, `-SkipProvision` (for remote-provisioned `vista_test` runs), `-DbHost '127.0.0.1'`, `-Port 3306`, `-AdminUser 'root'`, `-AdminPwd ''`, `-ClientExe ''` (no `-Database` parameter). See also Two-Machine Remote-Host Relay ([`remote_host_workflow.md`](../plans/remote_host_workflow.md)) via [`Invoke-VistaHostGui.ps1`](../../scripts/remote/Invoke-VistaHostGui.ps1) and [`Test-VistaRemoteCuj.ps1`](../../scripts/remote/Test-VistaRemoteCuj.ps1).
    *   Kills lingering processes whose executable path starts with `artifacts\qa-stage\`.
    *   Logs free physical RAM (`Win32_OperatingSystem`) and host display scaling (`150%` / `144 DPI`).
    *   Runs [scripts/build_all.ps1](../../scripts/build_all.ps1) if `-Build` is specified or any `Release` `.exe` is absent, then immediately runs `dotnet build-server shutdown` to reclaim resident compiler RAM.
    *   Wipes `artifacts/qa-stage/<Module>/`, copies `bin\Release\net10.0-windows\*` for all 4 modules, **purges every inherited `appsettings*.json` file**, writes fresh `vista_test`-only `appsettings.json` (`vista_test_{pur,inv,pos,acc}`, `MaximumPoolSize=5`, `"TerminalId": "POS-01"` for POS), and aborts (`exit 1`) if JSON/regex validation detects `vista_central`, `CHANGE_ME`, or any database other than `vista_test`.
    *   Calls [scripts/provision_db.ps1](../../scripts/provision_db.ps1) `-Database vista_test -Recreate`, optionally stamps `LastPasswordChangeAt = UTC_TIMESTAMP(6)` and clears lockouts across all 7 `Sys_UserAccounts` when `-SkipPasswordRotation` is set, loads the chosen SQL fixture from `scripts/qa/fixtures/`, and emits password-free `artifacts/qa-stage/stage-manifest.json`.

#### 7. [scripts/qa/qa_probe.ps1](../../scripts/qa/qa_probe.ps1) (Create)

*   **Type / Scope**: PowerShell SQL Parity Auditor, Fault Injector & Crash Harvester
*   **Rationale & Proposed Changes**: Provides all parent-orchestrated Zone B/C database and process verbs with zero extra MCP servers. Hardcodes `Database=vista_test` and aborts (`exit 1`) if `SELECT DATABASE() <> 'vista_test'`. Parameters: `-Mode <audit|inject|teardown>`, plus mode-specific options:
    *   `audit -Scope <procurement|inventory|pos|accounting|synergy> [-Label <label>] -OutDir <dir>`: Connects strictly as least-privilege `vista_test_acc` (read-only across all 51 tables + 3 views), checks stock/FIFO/AP/AR/VAT/P&L/GL/BIR SHA-256 chain invariants, writes `<scope>[_<label>]_audit.json` and `<scope>[_<label>]_audit.md` without credentials, and exits `0` on pass or `2` when audit violations are detected.
    *   `inject -Verb <bump-rowversion|bump-product-price|hold-lock|tamper-sale-line|probe-bir-triggers|unlock-user> [-Table <name>] [-Id <int>] [-Delta <decimal>] [-SeqKey <key>] [-TerminalId <id>] [-FiscalYear <year>] [-Seconds <1..40>] [-LineId <int>] [-Username <name>]`: Enforces a closed allowlist of the 22 `RowVersion` tables (and `FOR UPDATE` targets), runs the exact SQL perturbation on `vista_test`, and prints a machine-readable status marker (`INJECTED`, `LOCK_ACQUIRED`, `LOCK_RELEASED`, `TRIGGER_REJECTED_45000`, `USER_UNLOCKED`).
    *   `teardown -Since <iso-timestamp> -OutDir <dir>`: Terminates lingering staged `VISTA.*.exe` processes, verifies zero stray `vista_test_*` MariaDB sessions via `SHOW PROCESSLIST`, calls `scripts/qa/printer_ctl.ps1 -Action restore`, harvests Windows Event Viewer `Application` logs (`.NET Runtime` Event ID `1026`, `Application Error` Event ID `1000` since `-Since`) into `crash-events.log`, and checks `git status --porcelain`.

#### 8. [scripts/qa/fixtures/inv_ready.sql](../../scripts/qa/fixtures/inv_ready.sql), [pos_ready_nonvat.sql](../../scripts/qa/fixtures/pos_ready_nonvat.sql), [pos_ready_vat.sql](../../scripts/qa/fixtures/pos_ready_vat.sql), [acc_ready.sql](../../scripts/qa/fixtures/acc_ready.sql) (Create — 4 Files)

*   **Type / Scope**: Audited Standalone SQL Fixture Scripts (`vista_test` Only)
*   **Rationale & Proposed Changes**: Populates minimal deterministic records on top of [db/04_seed.sql](../../db/04_seed.sql) so standalone module charters can be re-run independently after fixes without empty-grid blockers. Each file begins with a fail-closed SQL guard (`SIGNAL SQLSTATE '45000'` if `DATABASE() <> 'vista_test'`):
    *   `inv_ready.sql`: Active `Pur_VendorProducts` links plus unexpired, near-expiry, and expired `Inv_StockBatches` for FIFO valuation, cycle audit, and expiry shrinkage write-offs.
    *   `pos_ready_nonvat.sql`: Sellable mixed Vatable + VAT-Exempt `Inv_StockBatches`, one active and one blocked `Pos_CreditAccounts` customer balance, a pre-opened `Pos_CashierShifts` row on `POS-01` for `cashier`, with `Pos_VatConfiguration.IsVatRegistered = 0`.
    *   `pos_ready_vat.sql`: Same sellable stock, *utang* accounts, and pre-opened `Pos_CashierShifts` row, with `Pos_VatConfiguration.IsVatRegistered = 1` and valid BIR TIN `123-456-789-000` for 12% VAT receipt/return verification.
    *   `acc_ready.sql`: Minimal posted PO/GR/AP, `Pur_AccountsPayablePayments`, `Inv_ShrinkageRecords`, `7` balanced `Acc_JournalEntries`/`Acc_JournalEntryLines`, sales + Official Receipts with valid genesis-chained SHA-256 `Pos_ReceiptIntegrity` rows, and one open-period `'Operating'` expense so `VISTA.Accounting` screens (`OwnerDashboardControl`, `IncomeStatementControl`, `VatReturnControl`, `VatReliefControl`, `TamperAuditControl`) can be audited standalone.

#### 9. `.agents/skills/vista-adversarial-qa/SKILL.md` (Create)

*   **Type / Scope**: Portable QA Skill Entry Point (Antigravity + Standalone ZCode)
*   **Rationale & Proposed Changes**: Mirrors [.agents/skills/vista-winforms-design/SKILL.md](../../.agents/skills/vista-winforms-design/SKILL.md) structure. Defines YAML frontmatter (`name: vista-adversarial-qa`, `description`), the 3-Zone Privilege Matrix, strict 1-app-at-a-time RAM discipline, hands-off desktop protocol, `<= 30` GUI actions / `< 10` minute charter caps, UIA-first `AutomationId` targeting, privacy/redaction rules, and defect triage routing to [GEMINI.md](../../GEMINI.md) §2.5 tiers.

#### 10. `.agents/skills/vista-adversarial-qa/references/charters/00_smoke_dpi.md` through `06_synergy_relay.md` (Create — 7 Files)

*   **Type / Scope**: Driver-Agnostic Adversarial Domain Charters
*   **Rationale & Proposed Changes**: Encodes business-level break-testing steps, expected UI states, `READY_FOR_CONFLICT` checkpoints, and SQL audit scopes with zero runner-specific tool names, linking directly to `docs/designs/vista_*.md` anchors:
    *   `00_smoke_dpi.md`: Phase 0 Go/No-Go gate at `150%` (`144 DPI`, `1280×720` logical) on staged `VISTA.PointOfSale.exe` (`LoginForm` inline validation, `DataGridView`, `NumericUpDown`, `CartDiscountDialog` `F4` -> `Esc`, `<= 450 MB` RAM delta).
    *   `01_auth_rbac.md`: Clean unrotated seed; forced first-login password rotation, weak/mismatched password checks, 5-strike 15-minute lockout + `unlock-user` recovery, unrotated Manager override denial, cross-app role rejection, `SwitchUser`/`SignOut` shell swap, and `Owner` read-only chrome verification.
    *   `02_procurement.md`: Clean seed + `-SkipPasswordRotation`; Vendor CRUD, catalog linking, PO `Draft -> Submitted -> Received -> Verified/Closed` (`PUR_PO_APPROVE`), goods receiving (20% ex-VAT intake markup & `Inv_StockBatches` creation), partial/full AP payment, reorder threshold config, invalid-input fuzzing, and mid-dialog `bump-rowversion` (`ConcurrencyConflictForm`).
    *   `03_inventory.md`: `inv_ready` fixture; stock dashboard/velocity, SKU/category CRUD, rapid typing race probe on debounced (`150ms`) `txtSearch_TextChanged` (`ProductManagementControl`), cycle audit variance, expiry shrinkage write-off in `ExpiryMonitorControl` (`btnWriteOff`) with `InventoryClerk` -> `ManagerOverrideDialog`, and mid-dialog `bump-rowversion`.
    *   `04_pos.md`: `pos_ready_nonvat` then `pos_ready_vat` fixtures; exact SKU `Enter` + catalog double-click, `F2`/`F4`/`F8`/`F12` shortcuts, Hold/Recall price resync, tender-disabled `btnPay` guard (`nudTendered < lblGrandTotalVal`), Cash + GCash + Credit (*utang* block/auto-unblock settlement), partial/full Sales Return with `ManagerOverrideDialog`, `manager` Void reversal, silent `VISTA-QA-Null` checkouts + 1 explicit `use-pdf` Cancel -> `ReceiptPreviewDialog` fallback test, inline red `lblNoticeBanner` conflict (`bump-product-price`) on `SalesCartControl`, and pessimistic `hold-lock` (`2s` retry success + `34s` `1205` clean exhaustion).
    *   `05_accounting.md`: `acc_ready` fixture; `OwnerDashboardControl`, `IncomeStatementControl` P&L reconciliation & operating expense posting, `Acc_FinancialPeriods` close lock, BIR `2550M`/`2551Q` and `SLS`/`SLP` RELIEF CSV/PDF exports into `exports/`, `UserPermissionManagementControl` `SuperAdmin` RBAC edits, `probe-bir-triggers` (`SQLSTATE '45000'`), and `tamper-sale-line` detection in `TamperAuditControl`.
    *   `06_synergy_relay.md`: Clean [db/04_seed.sql](../../db/04_seed.sql) + `-SkipPasswordRotation`; sequential 1-app-at-a-time full business-day relay (`VISTA.Procurement` -> close -> `VISTA.Inventory` -> close -> `VISTA.PointOfSale` -> close -> `VISTA.Accounting` -> close) with `qa_probe.ps1 audit` reconciliation after each hop.

#### 11. `.agents/skills/vista-adversarial-qa/references/adapters/antigravity_cua.md` and `zcode_standalone.md` (Create — 2 Files)

*   **Type / Scope**: Thin Runner-Specific Execution Adapters
*   **Rationale & Proposed Changes**: Keeps domain charters tool-agnostic by isolating host mechanics:
    *   `antigravity_cua.md`: Documents `cua-driver` MCP installation/registration (`cua-driver mcp` in `~/.gemini/antigravity/mcp_config.json` and `~/.gemini/config/mcp_config.json`), Parent Orchestrator script invocations (`stage_qa.ps1`, `printer_ctl.ps1`, `qa_probe.ps1`), fresh read-only QA subagent settings (`EnableWriteTools: false`, `EnableMCPTools: true`), PID/HWND foreground assertion, and the `READY_FOR_CONFLICT` / `INJECTED` `send_message` handshake.
    *   `zcode_standalone.md`: Superseded on Windows WinForms (ZCode Computer Use deadlocked on synchronous modals); points to [`flaui_cli.md`](../../.agents/skills/vista-adversarial-qa/references/adapters/flaui_cli.md) with Computer Use **OFF**, invoking the same `scripts/qa/` scripts from ZCode's integrated terminal, enforcing Zone A immutability via pre/post `git status`, and writing reports into `artifacts/qa-reports/<run-id>/`.

#### 12. `.agents/skills/vista-adversarial-qa/references/defect_report_template.md` (Create)

*   **Type / Scope**: Standardized Triage & Evidence Schema
*   **Rationale & Proposed Changes**: Defines the closed markdown schema for per-phase `defect-report.md` and run-level `SUMMARY.md`: `Finding ID` (`<MOD>-<VEC>-<NNN>`), `Severity` (`BLOCKER|MAJOR|MINOR|NIT`), `Governance Tier` (`Tier-1 Code Defect | Tier-2 Spec Inaccuracy | Tier-3 Non-Contract Noise`), `Attack Vector`, `Classification` (`Product Defect | Harness/Env Failure`), `Context` (Module, Form/Dialog, VISTA Role, `vista_test_*` account), replayable `Repro Steps`, `Expected Contract` relative link, `Actual Observed`, and relative paths to `screenshots/`, `sql-audits/`, `exports/`, and `crash-events.log`.

#### 13. `tools/vista-uia-cli/` and `.agents/skills/vista-adversarial-qa/references/adapters/flaui_cli.md` (Active ZCode Modal-Safe Fallback)

*   **Type / Scope**: Standalone `.NET 10` `FlaUI.UIA3` CLI Bridge (Active for ZCode)
*   **Rationale & Proposed Changes**: Activated on 2026-12-12 when ZCode Computer Use's post-click settle deadlocked on synchronous modals (Win32 `MessageBox` and WinForms `ManagerOverrideDialog`). Lives under `tools/vista-uia-cli/` (outside `src/`, invisible to [scripts/verify_shared_primitives.ps1](../../scripts/verify_shared_primitives.ps1) and [scripts/build_all.ps1](../../scripts/build_all.ps1)), exposing UIA `AutomationId` commands (`launch`, `controls`, `tree`, `click-id`, `set-text`, `dblclick-grid-row`, `screenshot`, `close`) plus `windows`, `select-item`, `send-keys`, and `wait-window`. Clicks use `SendInput` without `WaitForInputIdle`; modals are discovered by PID/HWND; `controls` emits compact low-token control lines; screenshots use `PrintWindow`. Bound via [`flaui_cli.md`](../../.agents/skills/vista-adversarial-qa/references/adapters/flaui_cli.md) as the primary ZCode adapter (with ZCode Computer Use disabled and thin-orchestrator per-charter fresh subagent dispatch) so Charters `00`–`06` remain unchanged.

### Verification Plan

*   **Repository Governance & Zero-Regression Gates (All 5 Mandatory Gates):**
    *   `powershell -File scripts/verify_shared_primitives.ps1` — must pass with `0` drift across `shared-primitives/`, `.slnx`, `.vbproj`, and `src/`.
    *   `powershell -File scripts/build_all.ps1` — all 4 solutions compile cleanly in `Release` with `0` errors and `0` warnings.
    *   `powershell -File scripts/test_all.ps1` (and `-IncludeCuj` against `vista_test`) — `100%` passing tests, `0` failed, `0` skipped, coverage thresholds intact.
    *   `powershell -File scripts/verify_docs_links.ps1` — generalized recursive `.agents/skills/` scan passes with `0` broken links/anchors, `0` bare existing repo paths in `docs/designs/vista_*.md`, complete [SITEMAP.md](SITEMAP.md), and only [GEMINI.md](../../GEMINI.md) and [AGENTS.md](../../AGENTS.md) as root markdown files (each `<= 24,000` bytes).
*   **Harness Unit / Dry-Run Safety Checks:**
    *   Run `scripts/qa/stage_qa.ps1 -Build -Fixture clean -SkipPasswordRotation` and verify: `artifacts/qa-stage/` contains all 4 `Release` apps, zero inherited `appsettings*.json` files remain, every generated `appsettings.json` points exclusively to `vista_test` (`MaximumPoolSize=5`, POS has `TerminalId: "POS-01"`), `VBCSCompiler.exe` is shut down, and `git status --porcelain` is clean.
    *   Run [scripts/qa/stage_qa.ps1](../../scripts/qa/stage_qa.ps1) across every fixture (`inv_ready`, `pos_ready_nonvat`, `pos_ready_vat`, `acc_ready`) followed by `scripts/qa/qa_probe.ps1 -Mode audit`, confirming `vista_test_acc` produces valid JSON/Markdown parity reports with zero errors and zero leaked passwords.
    *   Verify fail-closed guard: confirm `qa_probe.ps1` and SQL fixtures abort with non-zero exit if pointed at any database other than `vista_test`.
    *   Verify [scripts/qa/printer_ctl.ps1](../../scripts/qa/printer_ctl.ps1): one-time UAC `setup-null-printer` creates `VISTA-QA-Null`; `use-null` -> `use-pdf` -> `restore` asserts `EPSON L3110 Series` is restored as default.
    *   Verify `scripts/qa/qa_probe.ps1 -Mode inject -Verb probe-bir-triggers` confirms all 14 base BIR/GL/CoA/`Sys_ActivityLogs` triggers (and 3 conditional RTV triggers when `Pur_VendorReturns` rows exist) reject direct edits with `SQLSTATE '45000'`.
*   **Phase 0 Live Go/No-Go Verification (`00_smoke_dpi`):**
    *   Register `cua-driver` MCP in `~/.gemini/antigravity/mcp_config.json`, run `00_smoke_dpi.md` at `150%` scaling (`144 DPI`, `1920×1080` physical = `1280×720` logical) against staged `Release` `VISTA.PointOfSale.exe`. Pass criteria: accurate `LoginForm` targeting, `DataGridView` read/double-click, `NumericUpDown` entry, `CartDiscountDialog` (`F4` -> `Esc`) dismissal, peak incremental RAM `<= 450 MB`, zero `VISTA.*.exe` processes after teardown, `EPSON L3110 Series` restored, `0` unexpected `.NET Runtime` (`1026`) / `Application Error` (`1000`) events, clean `git status`.
*   **End-to-End Adversarial QA Verification:**
    *   Execute Charters `01`–`05` sequentially (1 module at a time, resetting `vista_test` between phases), followed by Charter `06` clean-seed 4-app synergy relay, verifying `SUMMARY.md`, per-phase `defect-report.md`, `screenshots/`, `sql-audits/`, `exports/`, and `crash-events.log` materialize under `artifacts/qa-reports/<run-id>/` with zero tracked file edits.

--------------------------------------------------------------------------------

<!-- Provenance: Indicates initial structural drafting via EGM. -->

*Drafted with EGM*
