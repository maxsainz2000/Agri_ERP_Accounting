# VISTA 4-App Agricultural Retail ERP — Documentation Portal

Welcome to the master documentation portal for **VISTA**, a 4-executable Philippine agricultural retail and farm-input ERP system built on **.NET 10 Windows Forms (`net10.0-windows`)**, **Visual Basic .NET**, and centralized **XAMPP MariaDB (`vista_central`)** via `MySqlConnector 2.6.2`.

---

## 1. Active Specification Suite (`docs/designs/`)

| Document | Primary Scope | Audience / Usage |
| :--- | :--- | :--- |
| [**`GEMINI.md`**](../GEMINI.md) | **Workspace Rules & Standards**<br>Karpathy behavioral invariants, `5` verification gates (incl. [`scripts/verify_docs_links.ps1`](../scripts/verify_docs_links.ps1), [`scripts/verify_shared_primitives.ps1`](../scripts/verify_shared_primitives.ps1), [`scripts/verify_code_invariants.ps1`](../scripts/verify_code_invariants.ps1), and unified [`scripts/check_all.ps1`](../scripts/check_all.ps1)), drift triage & convergence protocol (§2.5), atomic commit protocol, compiler strictness (`Option Strict On`), `Decimal`/`Integer` invariants, and authority hierarchy. | All agents and contributors before making any modifications. |
| [**`docs/designs/vista_4app_architecture.md`**](designs/vista_4app_architecture.md) | **Document 1 of 7 — System Hub**<br>4-solution zero-DLL topology, `MySqlConnector 2.6.2`, MariaDB decoupling, locking/concurrency, 7-role RBAC & `4` DB accounts, VAT/P&L/Return/Void/GL invariants, and `35` `shared-primitives/`. | All modules, shared primitives, and cross-app contracts. |
| [**`docs/designs/vista_schema_ddl.md`**](designs/vista_schema_ddl.md) | **Document 2 of 7 — Schema & DDL**<br>`51`-table catalog, `22` `RowVersion` tables, `17` immutability triggers, `3` `SQL SECURITY INVOKER` views, `db/01_schema.sql`–`db/09_cross_module_hardening.sql`, `provision_db.ps1`, and `seed_defense_demo.ps1`. | Database provisioning, migrations, and security grants. |
| [**`docs/designs/vista_procurement.md`**](designs/vista_procurement.md) | **Document 3 of 7 — `VISTA.Procurement`**<br>Suppliers, supplier catalogs, PO lifecycle, VAT-aware goods intake (`20%` ex-VAT auto-markup), Net-30 AP & GL postings, AP aging, reorder engine, `5`-tab composite UI, and `vista_pur`. | `src/VISTA.Procurement/` |
| [**`docs/designs/vista_inventory.md`**](designs/vista_inventory.md) | **Document 4 of 7 — `VISTA.Inventory`**<br>Product/category catalog, FIFO stock batches (`InitialGlCost`/`RemainingGlCost`), 30-day sales velocity, expiry/shrinkage & audit variance GL write-offs, `4`-tab composite UI, and `vista_inv`. | `src/VISTA.Inventory/` |
| [**`docs/designs/vista_pos.md`**](designs/vista_pos.md) | **Document 5 of 7 — `VISTA.PointOfSale`**<br>Counter checkout, `Pos_CashierShifts` (`X/Z-Reading`), Xendit `Pos_PaymentIntents`, *utang* credit controls, sales returns, manager void reversals, SHA-256 Official Receipts, `4`-tab UI, and `vista_pos`. | `src/VISTA.PointOfSale/` |
| [**`docs/designs/vista_accounting.md`**](designs/vista_accounting.md) | **Document 6 of 7 — `VISTA.Accounting`**<br>Double-entry GL, Trial Balances, Balance Sheet, Indirect Cash Flow, AR/AP Aging, Sub-Ledger Reconciliation, GL-backed P&L, Owner dashboard, BIR `2550M`/`2550Q`/`2551Q` & RELIEF, tamper audits, `SuperAdmin` RBAC, `6`-tab composite UI, and `vista_acc`. | `src/VISTA.Accounting/` |
| [**`docs/designs/vista_design_system.md`**](designs/vista_design_system.md) | **Document 7 of 7 — Design System & Visual QA**<br>Fluent Light tokens, `PosCounter`/`ErpOperational` density, `AutoScaleMode.Dpi`, `11` code-only `UI/` primitives, WinForms Taste Skill, and Layer-1/2 verification (`175` PNGs). | All 4 WinForms UIs and `shared-primitives/UI/`. |
| [**`docs/designs/vista_adversarial_desktop_qa.md`**](designs/vista_adversarial_desktop_qa.md) | **Adversarial Desktop QA Harness**<br>Zero-`src/`-edit `Release` binary QA against `vista_test`, `stage_qa.ps1`, `printer_ctl.ps1`, `qa_probe.ps1`, [`tools/vista-uia-cli/`](../tools/vista-uia-cli/README.md), `150%` DPI gate, and portable `.agents/skills/` charters. | Live desktop QA across all 4 executables (`scripts/qa/`, `.agents/skills/vista-adversarial-qa/`). |
| [**`docs/designs/vista_capstone_upgrade.md`**](designs/vista_capstone_upgrade.md) | **Capstone Evaluation Readiness & 4-Phase Upgrade**<br>Double-entry GL (`db/06_gl_and_shifts.sql`), full accounting cycle, `Pos_CashierShifts` X/Z-Reading, sandbox `Pos_PaymentIntents` checkout, `34`-file `shared-primitives/`, and composite UX + shared `QuestPDF`. | Implemented 4-phase capstone upgrade for Jan 2027 defense. |
| [**`docs/designs/vista_proposal_reconciliation.md`**](designs/vista_proposal_reconciliation.md) | **Proposal Revision Reconciliation (Groups 5–8)**<br>Implemented `Sys_ActivityLogs` (`db/07_activity_logs.sql`), `SuperAdmin` DB backup, mirrored Accounting tax settings, Procurement/Inventory/POS UI & workflow reconciliation, and documented out-of-scope push-backs. | Implemented design spec for defense reconciliation. |
| [**`docs/designs/SITEMAP.md`**](designs/SITEMAP.md) | **Design Documents Sitemap**<br>Specification discovery registry. | Tooling and specification indexers. |

---

## 2. Per-App Context Navigation Matrix

| Module / Task Area | Required Reading | Prohibited / Out-of-Scope Reading |
| :--- | :--- | :--- |
| **Shared Primitives & Tooling** | [`GEMINI.md`](../GEMINI.md), [`vista_4app_architecture.md`](designs/vista_4app_architecture.md) §7, [`vista_design_system.md`](designs/vista_design_system.md), [`.agents/skills/vista-winforms-design/SKILL.md`](../.agents/skills/vista-winforms-design/SKILL.md) | `docs/archive/*` |
| **Database DDL & Provisioning** | [`vista_schema_ddl.md`](designs/vista_schema_ddl.md) | `docs/archive/*` |
| **`VISTA.Procurement`** | [`vista_4app_architecture.md`](designs/vista_4app_architecture.md), [`vista_design_system.md`](designs/vista_design_system.md), [`vista_procurement.md`](designs/vista_procurement.md) | Other module UI specs, `docs/archive/*` |
| **`VISTA.Inventory`** | [`vista_4app_architecture.md`](designs/vista_4app_architecture.md), [`vista_design_system.md`](designs/vista_design_system.md), [`vista_inventory.md`](designs/vista_inventory.md) | Other module UI specs, `docs/archive/*` |
| **`VISTA.PointOfSale`** | [`vista_4app_architecture.md`](designs/vista_4app_architecture.md), [`vista_design_system.md`](designs/vista_design_system.md), [`vista_pos.md`](designs/vista_pos.md) | Other module UI specs, `docs/archive/*` |
| **`VISTA.Accounting`** | [`vista_4app_architecture.md`](designs/vista_4app_architecture.md), [`vista_design_system.md`](designs/vista_design_system.md), [`vista_accounting.md`](designs/vista_accounting.md) | Other module UI specs, `docs/archive/*` |
| **Desktop Adversarial QA** | [`vista_adversarial_desktop_qa.md`](designs/vista_adversarial_desktop_qa.md), [`.agents/skills/vista-adversarial-qa/SKILL.md`](../.agents/skills/vista-adversarial-qa/SKILL.md) | `docs/archive/*`, `vista_central` |
| **Capstone 4-Phase Upgrade** | [`vista_capstone_upgrade.md`](designs/vista_capstone_upgrade.md), [`vista_4app_architecture.md`](designs/vista_4app_architecture.md) | `docs/archive/*` |

---

## 3. Four-Solution Verification Parity

| Solution | App Build (`build_all.ps1`) | Offline Unit & Coverage (`test_all.ps1`) | UI Preview Targets (`preview_ui.ps1`) |
| :--- | :--- | :--- | :--- |
| `src/VISTA.Procurement/VISTA.Procurement.slnx` | `VISTA.Procurement.vbproj` (`Release`, 0 warnings) | `604/604` unit + `9/9` CUJ passed (`0` skipped), `>= 90%` / `>= 85%` | `11` screens (`1280x720`, `1920x1080`) + `LoginForm` (`idle`/`rotation`/`error`) + `12` modals + `4` `empty`/`error` states = `41` PNGs (`Strict`, Wave 1 + Wave 2 lot tracking complete) |
| `src/VISTA.Inventory/VISTA.Inventory.slnx` | `VISTA.Inventory.vbproj` (`Release`, 0 warnings) | `570/570` unit + `9/9` CUJ passed (`0` skipped), `>= 90%` / `>= 85%` | `9` screens (`1280x720`, `1920x1080`) + `LoginForm` (`idle`/`rotation`/`error`) + `10` modals + `4` `empty`/`error` states = `35` PNGs (`Strict`, Wave 1 + Wave 2 hardening complete) |
| `src/VISTA.PointOfSale/VISTA.PointOfSale.slnx` | `VISTA.PointOfSale.vbproj` (`Release`, 0 warnings) | `814/814` unit + `10/10` CUJ passed (`0` skipped), `>= 90%` / `>= 85%` | `9` screens (`1280x720`, `1920x1080`) + `LoginForm` (`idle`/`rotation`/`error`) + `14` modals + `5` state captures = `40` PNGs (`Strict`, Wave 2 hardening complete) |
| `src/VISTA.Accounting/VISTA.Accounting.slnx` | `VISTA.Accounting.vbproj` (`Release`, 0 warnings) | `472/472` unit + `14/14` CUJ passed (`0` skipped), `>= 90%` / `>= 85%` | `20` screens (`1280x720`, `1920x1080`) + `LoginForm` (`idle`/`rotation`/`error`) + `12` modals + `4` `empty`/`error` states = `59` PNGs (`Strict`, Wave 2 hardening complete) |

---

## 4. Active Operational Plans (`docs/plans/`)

| Document | Primary Scope | Audience / Usage |
| :--- | :--- | :--- |
| [**`remote_host_workflow.md`**](plans/remote_host_workflow.md) | **Two-Machine Host/Client Dev & Defense F5 Workflow**<br>OpenSSH + `VISTA_GuiBridge` remote control of `LAPTOP-329J1C6D`, `scripts/remote/` toolkit ([`.agents/skills/vista-remote-host/SKILL.md`](../.agents/skills/vista-remote-host/SKILL.md)), scoped `vista_qa_admin`, client XAMPP disablement, and Visual Studio 2026 F5 sync. | Daily two-laptop development, remote CUJ/QA, and standalone school defense. |
| [**`defense_demo_playbook.md`**](plans/defense_demo_playbook.md) | **Timed 20-Minute 3-Evaluator Capstone Defense Playbook**<br>T-15 min pre-flight checklist, exact `seed_defense_demo.ps1` baseline numbers, Store Operator / Professor-IT / Accountant / Owner cues, fallback cards, Groups 5–8 Q&A push-backs, and `scripts/demo/` kit ([`prepare_demo_kit.ps1`](../scripts/demo/prepare_demo_kit.ps1), [`setup_host.ps1`](../scripts/demo/setup_host.ps1), [`setup_client.ps1`](../scripts/demo/setup_client.ps1)). | Jan 25–29, 2027 capstone defense rehearsal & live presentation. |
| [**`ui_ux_advisory_log.md`**](plans/ui_ux_advisory_log.md) | **Opt-In WinForms UI/UX Craft Advisory Queue & Decision Log**<br>`Tier A` + `Tier B` completed across `27` unique PNGs (`31` implemented, `4` deferred, `1` dismissed; pre-defense freeze `2027-01-15`). | Opt-in post-audit UI craft improvements and backlog governance. |
| [**`poteto_pyramid_hardening_plan.md`**](plans/poteto_pyramid_hardening_plan.md) | **3-Phase Poteto Pyramid Hardening Roadmap**<br>Phase 1 static-invariant guardrails + `check_all.ps1`, Phase 2 red-first POS discount fixes + seeded property-based VAT/GL/FIFO tests, Phase 3 QA Feature Map + minimal `vista-statechart` skill (pending final approval). | Incremental engineering quality & verification hardening across all 4 modules. |

---

### Strict Boundary Invariants
1. **Output Destination Rule:** Never write new markdown documents, reports, or drafts to the workspace root directory. `GEMINI.md` and `AGENTS.md` are the only authorized markdown files in the root. Direct system architecture specifications to `docs/designs/` and active execution plans to `docs/plans/`.
2. **Plan Archival Definition of Done:** Completed execution plans in `docs/plans/` must be archived to `docs/archive/plans/YYYY-MM-DD_<name>/`.
3. **Automated Documentation Gate (`scripts/verify_docs_links.ps1`):** Enforces zero broken relative links/anchors, clickable relative markdown links for all concrete repo file paths in `docs/designs/vista_*.md`, full `SITEMAP.md` registration, and `GEMINI.md`/`AGENTS.md` root hygiene.
