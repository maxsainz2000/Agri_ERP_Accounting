# VISTA 4-App Agricultural Retail ERP — Documentation Portal

Welcome to the master documentation portal for **VISTA**, a 4-executable Philippine agricultural retail and farm-input ERP system built on **.NET 10 Windows Forms (`net10.0-windows`)**, **Visual Basic .NET**, and centralized **XAMPP MariaDB (`vista_central`)** via `MySqlConnector 2.6.2`.

---

## 1. Active Specification Suite (`docs/designs/`)

| Document | Primary Scope | Audience / Usage |
| :--- | :--- | :--- |
| [**`GEMINI.md`**](../GEMINI.md) | **Workspace Rules & Standards**<br>Karpathy behavioral invariants, `5` verification gates (incl. `scripts/verify_docs_links.ps1`), drift triage & convergence protocol (§2.5), atomic commit protocol, compiler strictness (`Option Strict On`), `Decimal`/`Integer` invariants, and authority hierarchy. | All agents and contributors before making any modifications. |
| [**`docs/designs/vista_4app_architecture.md`**](designs/vista_4app_architecture.md) | **Document 1 of 7 — System Hub**<br>4-solution zero-DLL topology, `MySqlConnector 2.6.2`, MariaDB decoupling, locking/concurrency, 7-role RBAC & `4` DB accounts, VAT/P&L/Return/Void/GL invariants, and `35` `shared-primitives/`. | All modules, shared primitives, and cross-app contracts. |
| [**`docs/designs/vista_schema_ddl.md`**](designs/vista_schema_ddl.md) | **Document 2 of 7 — Schema & DDL**<br>`51`-table catalog, `22` `RowVersion` tables, `17` immutability triggers, `3` `SQL SECURITY INVOKER` views, `db/01_schema.sql`–`db/08_procurement_closed_loop.sql`, `provision_db.ps1`, and `seed_defense_demo.ps1`. | Database provisioning, migrations, and security grants. |
| [**`docs/designs/vista_procurement.md`**](designs/vista_procurement.md) | **Document 3 of 7 — `VISTA.Procurement`**<br>Suppliers, supplier catalogs, PO lifecycle, VAT-aware goods intake (`20%` ex-VAT auto-markup), Net-30 AP & GL postings, AP aging, reorder engine, `5`-tab composite UI, and `vista_pur`. | `src/VISTA.Procurement/` |
| [**`docs/designs/vista_inventory.md`**](designs/vista_inventory.md) | **Document 4 of 7 — `VISTA.Inventory`**<br>Product/category catalog, FIFO stock batches (`InitialGlCost`/`RemainingGlCost`), 30-day sales velocity, expiry/shrinkage & audit variance GL write-offs, `4`-tab composite UI, and `vista_inv`. | `src/VISTA.Inventory/` |
| [**`docs/designs/vista_pos.md`**](designs/vista_pos.md) | **Document 5 of 7 — `VISTA.PointOfSale`**<br>Counter checkout, `Pos_CashierShifts` (`X/Z-Reading`), Xendit `Pos_PaymentIntents`, *utang* credit controls, sales returns, manager void reversals, SHA-256 Official Receipts, `4`-tab UI, and `vista_pos`. | `src/VISTA.PointOfSale/` |
| [**`docs/designs/vista_accounting.md`**](designs/vista_accounting.md) | **Document 6 of 7 — `VISTA.Accounting`**<br>Double-entry GL, Trial Balances, Balance Sheet, Indirect Cash Flow, AR/AP Aging, Sub-Ledger Reconciliation, GL-backed P&L, Owner dashboard, BIR `2550M`/`2550Q`/`2551Q` & RELIEF, tamper audits, `SuperAdmin` RBAC, `6`-tab composite UI, and `vista_acc`. | `src/VISTA.Accounting/` |
| [**`docs/designs/vista_design_system.md`**](designs/vista_design_system.md) | **Document 7 of 7 — Design System & Visual QA**<br>Fluent Light tokens, `PosCounter`/`ErpOperational` density, `AutoScaleMode.Dpi`, `11` code-only `UI/` primitives, WinForms Taste Skill, and Layer-1/2 verification (`174` PNGs). | All 4 WinForms UIs and `shared-primitives/UI/`. |
| [**`docs/designs/vista_adversarial_desktop_qa.md`**](designs/vista_adversarial_desktop_qa.md) | **Adversarial Desktop QA Harness**<br>Zero-`src/`-edit `Release` binary QA against `vista_test`, `stage_qa.ps1`, `printer_ctl.ps1`, `qa_probe.ps1`, `150%` DPI gate, and portable `.agents/skills/` charters. | Live desktop QA across all 4 executables (`scripts/qa/`, `.agents/skills/vista-adversarial-qa/`). |
| [**`docs/designs/vista_capstone_upgrade.md`**](designs/vista_capstone_upgrade.md) | **Capstone Evaluation Readiness & 4-Phase Upgrade**<br>Double-entry GL (`db/06_gl_and_shifts.sql`), full accounting cycle, `Pos_CashierShifts` X/Z-Reading, sandbox `Pos_PaymentIntents` checkout, `34`-file `shared-primitives/`, and composite UX + shared `QuestPDF`. | Implemented 4-phase capstone upgrade for Jan 2027 defense. |
| [**`docs/designs/vista_proposal_reconciliation.md`**](designs/vista_proposal_reconciliation.md) | **Proposal Revision Reconciliation (Groups 5–8)**<br>Implemented `Sys_ActivityLogs` (`db/07_activity_logs.sql`), `SuperAdmin` DB backup, mirrored Accounting tax settings, Procurement/Inventory/POS UI & workflow reconciliation, and documented out-of-scope push-backs. | Implemented design spec for defense reconciliation. |
| [**`docs/designs/SITEMAP.md`**](designs/SITEMAP.md) | **Design Documents Sitemap**<br>Specification discovery registry. | Tooling and specification indexers. |

---

## 2. Per-App Context Navigation Matrix

| Module / Task Area | Required Reading | Prohibited / Out-of-Scope Reading |
| :--- | :--- | :--- |
| **Shared Primitives & Tooling** | [`GEMINI.md`](../GEMINI.md), [`vista_4app_architecture.md`](designs/vista_4app_architecture.md) §7, [`vista_design_system.md`](designs/vista_design_system.md) | `docs/archive/*` |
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
| `src/VISTA.Procurement/VISTA.Procurement.slnx` | `VISTA.Procurement.vbproj` (`Release`, 0 warnings) | `121/121` unit + `8/8` CUJ passed (`0` skipped), `>= 90%` / `>= 85%` | `11` screens (`1280x720`, `1920x1080`) + `LoginForm` (`idle`/`rotation`/`error`) + `12` modals + `4` `empty`/`error` states = `41` PNGs (`Strict`, Wave 1 closed-loop + RTV complete) |
| `src/VISTA.Inventory/VISTA.Inventory.slnx` | `VISTA.Inventory.vbproj` (`Release`, 0 warnings) | `89/89` unit + `6/6` CUJ passed (`0` skipped), `>= 90%` / `>= 85%` | `9` screens (`1280x720`, `1920x1080`) + `LoginForm` (`idle`/`rotation`/`error`) + `9` modals + `4` `empty`/`error` states = `34` PNGs (`Strict`, Wave 1 restock signal complete) |
| `src/VISTA.PointOfSale/VISTA.PointOfSale.slnx` | `VISTA.PointOfSale.vbproj` (`Release`, 0 warnings) | `110/110` unit + `9/9` CUJ passed (`0` skipped), `>= 90%` / `>= 85%` | `9` screens (`1280x720`, `1920x1080`) + `LoginForm` (`idle`/`rotation`/`error`) + `14` modals + `5` state captures = `40` PNGs (`Strict`) |
| `src/VISTA.Accounting/VISTA.Accounting.slnx` | `VISTA.Accounting.vbproj` (`Release`, 0 warnings) | `92/92` unit + `13/13` CUJ passed (`0` skipped), `>= 90%` / `>= 85%` | `20` screens (`1280x720`, `1920x1080`) + `LoginForm` (`idle`/`rotation`/`error`) + `12` modals + `4` `empty`/`error` states = `59` PNGs (`Strict`) |

---

## 4. Active Operational Plans (`docs/plans/`)

| Document | Primary Scope | Audience / Usage |
| :--- | :--- | :--- |
| [**`demo_deployment.md`**](plans/demo_deployment.md) | **Two-Laptop Defense Demo Deployment**<br>Host/client topology, `scripts/demo/prepare_demo_kit.ps1` kit build, self-contained publishes, `vista_central` dump/restore, `Host='%'` grants, Mobile Hotspot networking, TCP 3306 firewall rule, cross-machine smoke test, and contingency ladder. | Professor's 2026-12-15 system check; archive after the defense. |
| [**`wave2_cross_module_hardening.md`**](plans/wave2_cross_module_hardening.md) | **Wave 2: Cross-Module Hardening (`VISTA.Accounting`, `VISTA.Inventory`, `VISTA.PointOfSale`)**<br>`db/09_cross_module_hardening.sql`, pre-close readiness checks, `ReverseJournalEntryAsync`, BIR `ExternalFilingReference`, custom-expense reconciliation fix, smart cycle-count queue, bell expiry parity, `SupplierLotNumber` + Disposal PDF, POS Customer SOA return fix + Return/Payment PDFs, FIFO overdue unification, and `> 20%` discount override. | Fresh implementation session (next phase). |

---

### Strict Boundary Invariants
1. **Output Destination Rule:** Never write new markdown documents, reports, or drafts to the workspace root directory. `GEMINI.md` and `AGENTS.md` are the only authorized markdown files in the root. Direct system architecture specifications to `docs/designs/` and active execution plans to `docs/plans/`.
2. **Plan Archival Definition of Done:** Completed execution plans in `docs/plans/` must be archived to `docs/archive/plans/YYYY-MM-DD_<name>/`.
3. **Automated Documentation Gate (`scripts/verify_docs_links.ps1`):** Enforces zero broken relative links/anchors, clickable relative markdown links for all concrete repo file paths in `docs/designs/vista_*.md`, full `SITEMAP.md` registration, and `GEMINI.md`/`AGENTS.md` root hygiene.
