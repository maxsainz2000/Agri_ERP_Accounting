# Workspace Rules: VISTA 4-App Agricultural Retail ERP

This workspace contains the source code, design specifications, and architecture for **VISTA**, a Philippine agricultural retail and farm-input ERP partitioned into four standalone `.NET 10` Visual Basic .NET Windows Forms executables (`VISTA.Procurement`, `VISTA.Inventory`, `VISTA.PointOfSale`, `VISTA.Accounting`) coordinating solely through centralized XAMPP MariaDB (`vista_central`).

All agents, swarm workers, and subagents operating within this repository must adhere strictly to these engineering invariants and workflows.

---

## 1. Core Engineering Workflow: Karpathy Behavioral Invariants

**Tradeoff:** These guidelines bias toward caution over speed. For trivial tasks, use judgment.

### 1.1 Think Before Coding
- **Don't assume. Don't hide confusion. Surface tradeoffs.**
- Before implementing, state assumptions explicitly. If requirements or domain specifications are ambiguous, pause and ask rather than guessing.
- If multiple valid interpretations exist, present them clearly — never pick silently.
- If a simpler or existing architecture exists, say so. Push back against unnecessary complexity.
- If something is unclear, stop immediately. Name what is confusing and resolve the uncertainty.

### 1.2 Simplicity First
- **Minimum code that solves the problem. Nothing speculative.**
- No features, configuration knobs, or premature abstractions beyond what was specifically requested.
- No single-use wrappers or abstractions for one-off tasks.
- Never write error handling for impossible scenarios made unreachable by database constraints or type safety.
- Don't refactor things that aren't broken.

### 1.3 Surgical Changes
- **Touch only what you must. Clean up only your own mess.**
- Do not "improve", restyle, reformat, or refactor adjacent, unrelated code. Match existing codebase conventions and style.
- If you notice unrelated dead code or bugs, document them — do not unilaterally delete or alter them.
- *The Golden Test:* Every changed line in the diff must trace directly to the user's specific request.

### 1.4 Goal-Driven Execution
- **Define success criteria. Loop until verified.**
- Convert every task into verifiable objectives before writing code (`Write tests -> make them pass -> verify full suite`).
- Loop independently until all verification criteria and hygiene invariants are satisfied.

---

## 2. Verification Gates & Workspace Governance

### 2.1 Mandatory Automated Verification Gates
Before signaling completion or ending any session, the following automated gates must be verified:
1. **Shared Primitives & Code-Invariant Audit (`scripts/verify_shared_primitives.ps1`, `scripts/verify_code_invariants.ps1`)**:
   - `verify_shared_primitives.ps1`: Confirms exact SHA-256 parity across `shared-primitives/` and all `4` `Shared/` trees, 4-way SHA-256 parity across all `4` `src/<Mod>/<Mod>.Tests/Shared/` test trees, zero stray files, strict VB flags, and zero cross-solution `<ProjectReference>` links.
   - `verify_code_invariants.ps1` (invoked as a sibling step in `build_all.ps1` and unified `scripts/check_all.ps1`): Enforces `0`-tolerance workaround comments (`TODO`/`HACK`/`WORKAROUND`), zero finance floats, `ManilaBusinessClock`, `DbConnectionFactory`, `UiThemePalette`, `AutoScaleMode.Dpi`, `MidpointRounding.ToEven`, zero `Application.DoEvents`, and parameterized SQL.
2. **All-Solution Release Build (`scripts/build_all.ps1`)**:
   - All `4` `.slnx` solutions compile cleanly in `Release` with **zero errors and zero warnings**.
3. **Full Test Suite & Coverage (`scripts/test_all.ps1`)**:
   - All `4` `.Tests` suites execute with **100% passing tests** (`0` failed, `0` skipped).
   - Pure calculators (`VatCalculator`, `Calculators/`) maintain `>= 90%` branch coverage; pure/mockable `Shared/` helpers and `Services/` maintain `>= 85%` statement/line coverage.
   - Live MariaDB CUJ verification (`scripts/test_all.ps1 -IncludeCuj`) runs against `vista_test` once Phase 2A/3 are active.
   - **Test-Integrity Checklist** (`Calculators/`, `Services/`, `Shared/`, `Database/`, and root `Wave2*.vb`; `Controls/*UiLayoutTests.vb` governed by Gate 4):
     - *Bug fixes (red-first):* Write or tighten a regression test failing on the exact broken assertion before applying the fix, then confirm it passes.
     - *Real outputs & written state:* Assert computed outputs or written state (GL `AccountCode` + `Debit`/`Credit` lines, `QuantityRemaining`/`RemainingGlCost`, `RowVersion` conflict throws, audit logs) rather than hardcoded fake return values.
     - *Negative & boundary paths:* Include at least one falsifiable guard, boundary, or `MidpointRounding.ToEven` assertion per new behavior; do not rely on line-coverage hits alone.
     - *DB error specificity:* Never assert generic `MySqlException` where trigger (`1644` / `SQLSTATE '45000'`) and grant (`1142`) denials could mask each other.
     - *Cross-module `Shared/` tests:* Mirror edits identically across all `4` `src/<Mod>/<Mod>.Tests/Shared/` trees and verify with Gate 1.
4. **Automated UI Previews (`scripts/preview_ui.ps1`)**:
   - Any modification or addition to UI controls, layouts, forms, or themes must execute `scripts/preview_ui.ps1` (`VistaLayoutAuditor` batch capture -> `artifacts/ui-previews/audit-report.json`, gitignored) and pass the scoped Layer-2 Visual Critic per Document 7.
5. **Documentation Links & Workspace Hygiene (`scripts/verify_docs_links.ps1`)**:
   - Verifies zero broken relative links or local `#anchor` targets across `GEMINI.md`, `AGENTS.md`, `docs/README.md`, `docs/designs/SITEMAP.md`, and `docs/designs/vista_*.md`.
   - Enforces clickable relative markdown links for every concrete repo file reference (`src/`, `db/`, `scripts/`, `shared-primitives/`, `docs/`, `GEMINI.md`) outside fenced code blocks in `docs/designs/vista_*.md`, zero links into `docs/archive/`, full `SITEMAP.md` registration, and only `GEMINI.md` and `AGENTS.md` as root markdown files (each `<= 24,000` bytes).

### 2.2 Mandatory Atomic Git Commit Protocol
1. **Zero Uncommitted Work Invariant**: Never conclude a turn or report a task complete while leaving uncommitted source code, tests, or documentation in the working tree.
2. **Automated Commit Trigger**: Upon satisfying all verification gates, immediately stage all modified and untracked files and create a clean semantic commit (`feat: ...`, `fix: ...`, `test: ...`, `docs: ...`, `chore: ...`, `refactor: ...`).
3. **Local Commit Safety**: Commits are created locally. Remote pushes (`git push`) require explicit user instruction.

### 2.3 Workspace Boundary Rules & File Hygiene
1. **Output Destination Rule**: Never write new markdown documents, reports, or drafts to the workspace root directory (`GEMINI.md` and `AGENTS.md` only). Direct temporary scratch files to conversation artifact directories, system specs to `docs/designs/`, and active execution plans to `docs/plans/`.
2. **Plan Archival Definition of Done**: Completed execution plans in `docs/plans/` must be moved to `docs/archive/plans/YYYY-MM-DD_<name>/`.
3. **Zero Archive Ingestion**: Never ingest or parse files inside `docs/archive/` during active development.

### 2.4 Living Technical Specification Definition of Done (DoD)
1. **Authoritative Living Specifications**: `docs/designs/vista_*.md` (Documents 1–7) evolve with the codebase.
2. **Mandatory Documentation Gate**: Every session modifying code must synchronize affected `docs/designs/vista_*.md` specs, `docs/README.md`, and verify a clean `git status`.

### 2.5 Drift Triage, Spec-Contract Boundary & Convergence Protocol
`/egm-drift-report` compares docs and code bidirectionally without judging intent. Every reported divergence must be triaged into one of three tiers before taking action:

1. **Tier 1 — Negative Drift (Code Defect -> Fix Code + Tests):**
   - Implementation violates a business, financial, security, DDL, concurrency, or layout invariant (e.g., VAT/P&L/rounding math, BIR immutability, RBAC/DB grant leaks, `RowVersion`/lock-order safety, `Option Strict`, `Decimal`/`Integer` discipline, `1280×720` zero-horizontal-scroll fit, `UiThemePalette` compliance).
   - **Action:** Fix the code surgically, add/update automated tests, and run all 5 verification gates.
2. **Tier 2 — Positive Drift or Spec Inaccuracy (Healthy Evolution / Doc Bug -> Update Spec Only):**
   - Implementation improves safety, fail-fast validation, concurrency recovery, or read-only clarity without breaking any Tier-1 invariant—or the spec contains an internal contradiction, stale path, or factual mismatch with verified code.
   - **Action:** Promote the verified behavior into `docs/designs/vista_*.md` (keeping code intact). When resolving numeric/layout contradictions, update **both** code and spec constraints atomically to prevent ping-pong oscillations.
3. **Tier 3 — Non-Contract Implementation Detail (Noise -> Ignore / Do Not Chase):**
   - Living specs govern **contracts**, not 1:1 source mirrors. The following are explicitly **out of spec** unless they break a Tier-1 invariant:
     - Internal/`Friend` helper enums, modules, SQL/transaction wrapper classes, and `#If DEBUG` preview/test doubles (`*ShellHelper.vb` internal enums, `MySql*Transaction`, `*SqlHelper`, `InitialLoadTask`, `LoadPreviewSampleData`).
     - Minor UI display copy, button captions, or secondary convenience buttons (`btnRefresh`, `"Credit (Utang)"`, `"Overdue (>= 30d)"`) that preserve layout budgets.
     - Private/internal WinForms constructor DI parameter lists, defensive fallback defaults, and test-harness cleanup/seed internals.
   - **Action:** Do **not** alter code or bloat living specs for Tier-3 findings.
4. **Convergence Stop Condition (Anti-Loop Rule):**
   - A drift remediation cycle is **complete** once **(a)** `0` Tier-1 Negative Drifts remain, **(b)** `0` Tier-2 Spec Contradictions/Inaccuracies remain, and **(c)** all `5` verification gates (including `scripts/verify_docs_links.ps1`) pass. Do **not** re-run `/egm-drift-report` to chase Tier-3 items.

---

## 3. Technology Stack & Compiler Safety Invariants

### 3.1 Technology Stack & Topology
- **Target Framework:** `.NET 10.0` Windows Forms (`net10.0-windows`).
- **Language & Runtime:** Visual Basic .NET (`MyType: WindowsForms`).
- **Solution Model:** Four independent XML solutions under `src/` (`VISTA.Procurement.slnx`, `VISTA.Inventory.slnx`, `VISTA.PointOfSale.slnx`, `VISTA.Accounting.slnx`) with zero cross-solution `<ProjectReference>` links, zero shared custom DLLs, and zero IPC.
- **Database & Driver:** Centralized XAMPP MariaDB (`vista_central`) accessed exclusively via parameterized `MySqlConnector 2.6.2` ACID transactions (`IsolationLevel.ReadCommitted`). Zero Entity Framework Core, zero MediatR, zero SQLite.

### 3.2 Mandatory Compiler & Type Safety Invariants
- **Compiler Flags (All 8 `.vbproj` Files):**
  - `<OptionStrict>On</OptionStrict>`
  - `<OptionExplicit>On</OptionExplicit>`
  - `<OptionCompare>Binary</OptionCompare>`
  - `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`
- **Numeric & Rounding Discipline (enforced deterministically by `scripts/verify_code_invariants.ps1`):**
  - `Decimal` (`MidpointRounding.ToEven`) for all monetary figures, unit costs, prices, taxes, and ledger balances (`Double`/`Single` prohibited).
  - `Integer` for all discrete retail unit counts, batch quantities, and movement quantities.

---

## 4. Authoritative Architecture & Living Specification Topology

| Task / Domain Area | Authoritative Source | Key Rules & Enforcements | Prohibited Reading |
| :--- | :--- | :--- | :--- |
| **Workspace Workflow & Standards** | `GEMINI.md` | Karpathy invariants (§1), 5 verification gates, commit protocol & drift triage (§2), compiler & numeric invariants (§3). | `docs/archive/*` |
| **System Hub & Shared Primitives** | [`docs/designs/vista_4app_architecture.md`](docs/designs/vista_4app_architecture.md) | 4-app zero-DLL topology, `MySqlConnector 2.6.2`, `RowVersion` concurrency, `ManilaBusinessClock` (`UTC+8`), 7-role RBAC, `35`-file `shared-primitives/` manifest. | `docs/archive/*` |
| **MariaDB Schema, Views, Triggers & Grants** | [`docs/designs/vista_schema_ddl.md`](docs/designs/vista_schema_ddl.md) | `51` tables, `22` `RowVersion` tables, `17` immutability triggers, `3` `SQL SECURITY INVOKER` views, `4` DB accounts, `db/01_schema.sql`–`db/09_cross_module_hardening.sql`. | `docs/archive/*` |
| **`VISTA.Procurement`** | [`docs/designs/vista_procurement.md`](docs/designs/vista_procurement.md) | PO lifecycle, VAT-aware intake (`20%` ex-VAT markup), Net-30 AP & GL postings, reorder engine, `vista_pur`. | `docs/archive/*` |
| **`VISTA.Inventory`** | [`docs/designs/vista_inventory.md`](docs/designs/vista_inventory.md) | FIFO batches, 30-day sales velocity, expiry shrinkage & audit variance GL write-offs, `vista_inv`. | `docs/archive/*` |
| **`VISTA.PointOfSale`** | [`docs/designs/vista_pos.md`](docs/designs/vista_pos.md) | Checkout, cashier shifts (`X/Z-Reading`), Xendit `Pos_PaymentIntents`, *utang*, returns, voids, SHA-256 Official Receipts, `vista_pos`. | `docs/archive/*` |
| **`VISTA.Accounting`** | [`docs/designs/vista_accounting.md`](docs/designs/vista_accounting.md) | Double-entry GL, Trial Balances, Balance Sheet, Cash Flow, P&L reconciliation, Owner dashboard, BIR `2550M`/`2550Q`/`2551Q` & RELIEF, tamper audits, `SuperAdmin` RBAC, `vista_acc`. | `docs/archive/*` |
| **WinForms Design System & Visual QA** | [`docs/designs/vista_design_system.md`](docs/designs/vista_design_system.md) | Fluent Light tokens, `PosCounter`/`ErpOperational` density, `AutoScaleMode.Dpi`, `11` `UI/` primitives, `.agents/skills/vista-winforms-design/`, Layer-1/2 QA (`175` PNGs). | `docs/archive/*` |
| **Master Documentation Portal** | [`docs/README.md`](docs/README.md) | Documentation index, per-app context navigation matrix, and 4-solution verification parity. | `docs/archive/*` |

### 4.1 Architectural Layering & UI Standards
1. **Four-Layer Architecture:** Within each standalone executable, code is partitioned into `[Forms / Controls / Dialogs]`, `[Services]`, `[Domain / Calculators]`, and `[Repositories]`.
2. **Windows Forms File Discipline:** Every Form and UserControl maintains `.vb`, `.Designer.vb`, and `.resx` without double-nested `Namespace` wrappers.
3. **Desktop Anti-Slop Standards:** Render at `1280×720` logical DIPs (`AutoScaleMode.Dpi`) with zero horizontal scrollbars under `UiThemePalette` Fluent Light density presets (`docs/designs/vista_design_system.md`).
