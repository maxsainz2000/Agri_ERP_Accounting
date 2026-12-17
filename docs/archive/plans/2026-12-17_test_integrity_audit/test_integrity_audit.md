# VISTA Adversarial Test Integrity Audit & Inline Test-Integrity Checklist

*   **Author:** Max
*   **Status:** Completed
*   **Date:** 2026-12-17

--------------------------------------------------------------------------------

## Overview

VISTA consists of four standalone `.NET 10` Visual Basic .NET Windows Forms solutions (`VISTA.Procurement`, `VISTA.Inventory`, `VISTA.PointOfSale`, `VISTA.Accounting`) coordinating exclusively through centralized MariaDB (`vista_central` in production/defense; `vista_test` for automated testing). Across the four test projects, there are ~439 offline unit tests and ~40 live MariaDB CUJ tests.

This execution plan governs a bounded, one-time adversarial audit of VISTA's non-UI test suites plus two lightweight permanent safeguards: an inline 8–10 line test-integrity checklist inside `GEMINI.md` §2.1 #3 (with `test:` added to allowed commit prefixes in `GEMINI.md` §2.2 and `AGENTS.md`), and a 4-way SHA-256 parity check for the 9 duplicated `Shared/` test files inside `scripts/verify_shared_primitives.ps1`. Target file upon finalization: `docs/plans/test_integrity_audit.md` (an active operational plan registered in `docs/README.md` §4 and archived to `docs/archive/plans/YYYY-MM-DD_test_integrity_audit/` upon completion per `GEMINI.md` §2.3).

## The Problem

A test that cannot fail when business logic breaks gives false confidence while adding maintenance cost. Right now, `scripts/test_all.ps1` enforces Cobertura thresholds (`>= 90%` branch on `Calculators/` and `VatCalculator`; `>= 85%` line on `Services/` and 14 `Shared/` classes), which verifies code execution but does not verify assertion strength.

Direct codebase inspection already uncovered concrete instances of unfalsifiable or shallow tests across VISTA's highest-risk financial, inventory, and database boundaries:

*   **Mock-mirroring and unverified GL side effects:** `AccountingServiceTests.vb` exercises `RecordOperatingExpenseAsync` for Cash, BankTransfer, and GCash but asserts only the fake store's hardcoded return value (`10`), never checking posted GL account codes (`1010`/`1020`/`1030`). `InventoryServiceTests.vb` (`ExpiryAndShrinkageServices_EnforceGuardsConcurrencyAndGlPosting`) never inspects `opsStore.JournalEntries`. `GeneralLedgerAndStatementsTests.vb` reads hardcoded constants (`100D`, `50D`, `500D`) returned by `FakeGeneralLedgerStore` regardless of input arguments.
*   **Account-blind live CUJ GL checks:** `PosCujTests.vb`, `InventoryCujTests.vb`, and `ProcurementCujTests.vb` only verify `SUM(Debit) = SUM(Credit)` and `TotalDr > 0D`. Swapping Cash (`1010`) with Bank (`1020`) or misposting COGS/Shrinkage passes every offline unit test and every live CUJ test.
*   **Self-referential VAT and SHA-256 assertions:** `PosCalculatorAndPayloadTests.vb` verifies that VAT totals equal the sum of calculated line VATs without asserting expected peso outputs, and verifies only `hash.Length = 64` and determinism for `CanonicalReceiptPayloadBuilder` without a known-answer SHA-256 vector shared with `VISTA.Accounting`. Because the canonical payload builder is duplicated across POS and Accounting (zero shared DLL), silent formatting drift in one app can leave both offline suites green while breaking live tamper audits.
*   **Fake-vs-SQL divergence and ungated layers:** `scripts/test_all.ps1` excludes `Repositories/`, `Domain/`, `Printing/`, `Exporting/`, `ActivityLogWriter`, and `PermissionCodes` from Cobertura, gates `Services/` on line coverage only (not branch coverage), and skips coverage collection during `-IncludeCuj`. In-memory fakes (`FakeCatalogAndSalesStore`, `FakeLedgerStore`, `FakeCatalogStore`) either re-implement SQL predicates (`RowVersion`, `RemainingGlCost`) in VB.NET or silently ignore `expectedRowVersion` unless a test flips a boolean flag, while `PosDbContractTests.vb`'s 8x25 concurrent checkout stress test runs inline raw SQL instead of calling `CheckoutService` and `CanonicalReceiptPayloadBuilder`.
*   **Unenforced `Shared/` test parity and trigger/grant error masking:** `scripts/verify_shared_primitives.ps1` enforces SHA-256 parity only for the 35 production files under `shared-primitives/`, leaving the 9 duplicated test files under `src/<Mod>/<Mod>.Tests/Shared/` unguarded against 4-way drift. On live MariaDB, generic `Assert.ThrowsAsync(Of MySqlException)` assertions can let a `1142` grant denial mask a dropped `1644` (`SQLSTATE '45000'`) immutability trigger, or vice versa.

## Goals

*   **Permanent inline test-integrity governance:** Add a concise 8–10 line checklist under `GEMINI.md` §2.1 #3 requiring a red-first regression test for bug fixes (failing on the exact assertion before fixing) and falsifiable invariant/side-effect assertions for new Tier-1 logic across `Calculators/`, `Services/`, `Shared/`, `Database/`, and root `Wave2*.vb` (WinForms UI layout/designer exempt), while preserving the 5-gate count, 10-doc living-spec registry, and `GEMINI.md`'s 24,000-byte cap. Add `test:` to the allowed semantic commit prefixes in `GEMINI.md` §2.2 and `AGENTS.md`.
*   **Automated 4-way `Shared/` test parity:** Extend `scripts/verify_shared_primitives.ps1` to enforce exact SHA-256 parity across all four `src/<Mod>/<Mod>.Tests/Shared/*.vb` directories without modifying the 35-file `shared-primitives/` production manifest.
*   **Phase 1 offline audit & targeted fault-injection proof:** Complete a static-first audit across all non-UI-layout offline tests in all four solutions (auditing `Shared/` once and mirroring 4x, plus root `Wave2*.vb` and cheap figure/error checks in `Exporting/`). Escalate mocked `Services/`, cross-app OR SHA-256 golden-vector parity, and every hardened weak test to disposable `git worktree` fault-injection probes confirming pass/escape before hardening and failure/kill after hardening.
*   **Phase 2 remote `vista_test` audit & SQL/DB proof:** Verify live remote client connectivity for `vista_test_pur`/`inv`/`pos`/`acc` on `LAPTOP-329J1C6D`, then audit and harden `Database/*CujTests.vb`, `Database/*DbContractTests.vb`, and root `Wave2*.vb` CUJ tests across real `Repositories/` SQL, exact GL `AccountCode` mappings, transaction rollbacks, and decoupled trigger (`1644`) vs. grant (`1142`) checks—reprovisioning `vista_test` cleanly around immutable-table and DDL probes.
*   **Clean commit separation & full gate pass:** Commit hardened passing tests in isolated `test:` commits without refactoring production code for testability. Log any real production, SQL, or DDL defects first and fix confirmed `GEMINI.md` §2.5 Tier-1 defects in separate atomic `fix:` commits (with living-spec and host sync where required). Conclude with all 5 verification gates passing, `Test-VistaRemoteCuj.ps1 -Mode Cuj` passing, and `docs/README.md` §3 test counts synchronized.

## Non-Goals

*   Creating a new `docs/designs/vista_*.md` living specification or editing `docs/designs/SITEMAP.md`.
*   Building a custom VB.NET mutation-testing engine, introducing new NuGet/external dependencies, or modifying `scripts/test_all.ps1` (including regex-based static parsing of VB.NET test files).
*   Running unconditional edit-build-test-revert probes on short pure suites (such as 53-line `VatCalculatorTests.vb`) when static inspection already proves falsifiability, or duplicating trigger checks already performed by `scripts/qa/qa_probe.ps1`.
*   Modifying production code purely to make unit tests easier to write (permanent production changes are strictly limited to confirmed Tier-1 real bugs fixed in separate `fix:` commits).
*   Auditing `Controls/*UiLayoutTests.vb` (covered by `scripts/preview_ui.ps1`), the `scripts/qa/` desktop UI harness, or deep visual PDF layout inside `Exporting/`.
*   Mutating `vista_central`, injecting temporary faults into the primary working tree, or running `Sync-VistaHost.ps1` / `verify_shared_primitives.ps1 -Sync` while any temporary fault is active.

## Open Questions

*   **Question 1 (Runtime Pre-Flight — Phase 2):** When Phase 2 begins, is `LAPTOP-329J1C6D` reachable at the IP in `scripts/remote/host_profile.local.json`, and do `vista_test_pur`, `vista_test_inv`, `vista_test_pos`, and `vista_test_acc` accept direct client TCP connections on port 3306 (as defined by `'%'` in `db/05_grants.sql`)? If the host is offline, Phase 1 completes and commits independently while Phase 2 remains open until host reachability is restored.
*   **Question 2 (Audit Outcome — Real Tier-1 Defects):** Will hardened assertions or contract-enforcing fakes expose any real production, SQL, or DDL bugs? Any confirmed Tier-1 defect is held out of `test:` commits, logged in the plan's defect register, and resolved in a separate `fix:` commit (checking defense demo baseline impact if near the `2027-01-15` freeze).

## Critical User Journeys (CUJs)

### CUJ 1: Ongoing Test-Integrity Enforcement & `Shared/` Test Parity

*   **Given**: A contributor or coding agent modifies an existing test, writes a bug fix, or adds new Tier-1 logic in `Calculators/`, `Services/`, `Shared/`, `Database/`, or root `Wave2*.vb`.
*   **When**: They follow `GEMINI.md` §2.1 #3 (writing a red-first regression test for bug fixes, verifying state/side-effect assertions instead of hardcoded fake returns) and run Gate 1 (`scripts/verify_shared_primitives.ps1`) and Gate 3 (`scripts/test_all.ps1`).
*   **Then**: Gate 1 confirms exact 4-way SHA-256 parity across all four `src/<Mod>/<Mod>.Tests/Shared/*.vb` directories alongside the 35 production primitives, Gate 3 passes with `0 failed, 0 skipped` and full Cobertura thresholds, and changes commit cleanly using `test:` or `fix:` prefixes permitted by `GEMINI.md` §2.2 and `AGENTS.md`.

### CUJ 2: Phase 1 Offline Static-First Audit & Disposable-Worktree Escalation

*   **Given**: A clean primary working tree on `c:\dev\Agri_ERP_Accounting` and a disposable detached `git worktree` created strictly for temporary fault probes.
*   **When**: The auditor performs static review across `Shared/` (once) and all four modules' non-UI offline tests, escalates suspected mock-mirroring, cross-app OR SHA-256 parity, and weak service assertions to fault-injection probes in the disposable worktree, hardens tests and fakes in the primary checkout, and re-verifies each injected fault now fails in the worktree before removing the worktree.
*   **Then**: Every identified offline assertion gap has documented escape -> kill proof, zero mutants ever touch the primary tree or `Sync-VistaHost.ps1`, strengthened `Shared/` tests mirror identically across all four solutions, and offline `test:` commits pass Gates 1, 2, 3, and 5.

### CUJ 3: Phase 2 Remote `vista_test` Pre-Flight, Live CUJ/SQL/Trigger Audit & Bug Separation

*   **Given**: `LAPTOP-329J1C6D` passes pre-flight SSH and port 3306 `vista_test_*` connectivity checks, and `vista_test` is provisioned cleanly (`vista_central` untouched).
*   **When**: The auditor runs static review and targeted client-side `dotnet test --filter "Category=CUJ&..."` probes from the disposable worktree against `vista_test` (reprovisioning `vista_test` before immutable-table probes and immediately after any DDL/grant probe), strengthens CUJ assertions for exact GL `AccountCode` lines, FIFO `RemainingGlCost`, real transaction rollback, and decoupled trigger (`1644`) vs. grant (`1142`) errors, and logs any real production/SQL/DDL defects separately.
*   **Then**: Passing live CUJ test hardenings commit in isolated `test:` commits, any confirmed Tier-1 production/SQL/DDL defects ship in separate `fix:` commits (synced to host before re-provisioning DDL), full `scripts/remote/Test-VistaRemoteCuj.ps1 -Mode Cuj` passes `0 failed, 0 skipped`, `docs/README.md` §3 test counts are updated, and the plan is ready to archive upon completion.

## Technical Plan (Architecture)

The execution plan is partitioned into three sequential workstreams: **Workstream A** (permanent inline governance + 4-way `Shared/` test parity), **Workstream B** (Phase 1 offline static-first audit + disposable `git worktree` escalation), and **Workstream C** (Phase 2 remote `vista_test` pre-flight + live CUJ/SQL/trigger/grant audit + isolated bug triage).

```text
+-------------------------------------------------------------------------+
| PRIMARY WORKING TREE (c:\dev\Agri_ERP_Accounting)                       |
|  - Never holds temporary faults                                         |
|  - Workstream A: GEMINI.md, AGENTS.md, verify_shared_primitives.ps1     |
|  - Workstream B/C: Static review -> harden tests/fakes -> test: commits |
|  - Confirmed Tier-1 real bugs -> Defect Register -> isolated fix:       |
|  - Gates 1/2/3/5 + Sync-VistaHost.ps1 (clean commits only)              |
+-------------------------------+-----------------------------------------+
                                |
          git worktree add --detach <temp_probe> HEAD (refresh after each commit)
          copy hardened test file(s) for kill verification
                                v
+-------------------------------------------------------------------------+
| DISPOSABLE DETACHED WORKTREE (%TEMP%\vista_test_probe)                  |
|  - Sole location for temporary production / SQL fault injection         |
|  - Phase 1: filtered offline `dotnet test --filter`                     |
|  - Phase 2: targeted client CUJ `dotnet test --filter Category=CUJ`     |
|             against LAPTOP-329J1C6D:3306 / vista_test (NEVER central)   |
|  - `git checkout -- .` between probes; `git worktree remove --force`    |
+-------------------------------+-----------------------------------------+
                                |
                    TCP 3306 (vista_test_* / qaAdminUser)
                    SSH (Invoke-VistaHostDb.ps1 -Database vista_test)
                                v
+-------------------------------------------------------------------------+
| REMOTE HOST (LAPTOP-329J1C6D) — vista_test ONLY (vista_central locked)  |
|  - Pre-flight: SSH health + port 3306 + vista_test_* remote login       |
|  - Self-cleaning CUJ probes reuse warm vista_test                       |
|  - Immutable-table & DDL/grant probes bracketed by -Recreate            |
+-------------------------------------------------------------------------+
```

### Workstream A: Inline Governance & 4-Way `Shared/` Test Parity

1. **Inline Test-Integrity Checklist (`GEMINI.md` §2.1 #3):**
   * Nest an 8–10 line checklist as a sub-bullet directly under Gate 3 (`Full Test Suite & Coverage (scripts/test_all.ps1)`), preserving the hardcoded 5-gate topology and staying well below the 24,000-byte file cap (currently ~13.3 KB).
   * Scope covers all non-UI-layout tests across `Calculators/`, `Services/`, `Shared/`, `Database/`, and root `Wave2*.vb` (WinForms UI layout/designer tests under `Controls/` remain governed by Gate 4 `preview_ui.ps1`).
   * Checklist rules:
     * **Bug fixes (red-first rule):** Write or tighten a regression test that fails on the exact broken assertion before applying the fix, then confirm it passes after the fix.
     * **New or modified Tier-1 logic:** Verify assertions check real outputs or written state (`JournalPostingBuilder` lines and `AccountCode`s, `QuantityRemaining`/`RemainingGlCost`, `RowVersion` conflict throws, audit logs) rather than hardcoded fake return values.
     * **Negative & boundary paths:** Include at least one falsifiable guard, boundary, or rounding (`MidpointRounding.ToEven`) assertion per new behavior; do not rely on line-coverage hits alone.
     * **Database error specificity:** Never assert generic `MySqlException` where trigger (`1644` / `SQLSTATE '45000'`) and least-privilege grant (`1142`) denials could mask each other.
     * **Cross-module `Shared/` tests:** Mirror edits identically across all four `src/<Mod>/<Mod>.Tests/Shared/` trees and verify with Gate 1.
2. **Semantic Commit Prefix Alignment (`GEMINI.md` §2.2 & `AGENTS.md`):**
   * Add `test:` to the permitted semantic commit prefix list (`feat:`, `fix:`, `test:`, `docs:`, `chore:`, `refactor:`) in both files so test-hardening commits follow workspace rules without ambiguity.
3. **4-Way `Shared/` Test Parity Check (`scripts/verify_shared_primitives.ps1`):**
   * Leave the 35-file `$canonicalRelativePaths` production manifest and `-Sync` flow for `shared-primitives/` untouched.
   * Add a read-only parity block (Step 3b, immediately after Step 3 production `Shared/` verification) that enumerates `src\VISTA.Procurement\VISTA.Procurement.Tests\Shared\*.vb` as the canonical reference set (currently 9 files, already verified byte-for-byte SHA-256 identical across all four solutions), fails closed if that reference set is empty (`Count -eq 0`), and verifies that `VISTA.Inventory.Tests`, `VISTA.PointOfSale.Tests`, and `VISTA.Accounting.Tests` each contain the exact same filename set (zero missing or unexpected extra files) with identical SHA-256 hashes.
   * Any module-specific test touching a shared primitive must live outside `*.Tests/Shared/` so the mirrored directory stays byte-identical.

### Workstream B: Phase 1 Offline Static-First Audit & Disposable-Worktree Escalation

1. **Test Inventory & Batch Partitioning (43 Unique In-Scope Test Files):**
   * Excluding 4 `AssemblyInfo.vb` files and 4 out-of-scope `Controls/*UiLayoutTests.vb` files, the repo contains 43 unique in-scope test files across five commit-checkpointed batches:
     * **Batch 1 — `Shared/` (9 unique files, audited once, mirrored 4x):** `Argon2PasswordHasherTests.vb`, `DatabaseConstraintHelperTests.vb`, `DeadlockRetryHelperTests.vb`, `GlAndExportPrimitivesTests.vb`, `ManilaBusinessClockTests.vb`, `MySqlReaderExtensionsTests.vb`, `SessionWriteGuardTests.vb`, `VatCalculatorTests.vb`, `VistaDpiHelperTests.vb`.
     * **Batch 2 — `VISTA.Procurement` (8 offline + 2 Phase 2 DB):** `PurchasePriceCalculatorTests.vb`, `ReorderCalculatorTests.vb`, `VendorReturnCalculatorTests.vb`, `ProcurementServiceTests.vb`, `VendorReturnServiceTests.vb`, `ProcurementNotificationQueryServiceTests.vb`, `ProcurementPdfReportExporterTests.vb`, `Wave2ProcurementLotTests.vb` (offline sections).
     * **Batch 3 — `VISTA.Inventory` (6 offline + 2 Phase 2 DB):** `InventoryCalculatorTests.vb`, `InventoryServiceTests.vb`, `RestockRequestServiceTests.vb`, `InventoryNotificationQueryServiceTests.vb`, `InventoryPdfReportExporterTests.vb`, `Wave2InventoryHardeningTests.vb` (offline sections).
     * **Batch 4 — `VISTA.PointOfSale` (6 offline + 2 Phase 2 DB):** `PosCalculatorAndPayloadTests.vb`, `PosServiceTests.vb`, `PaymentGatewayAndShiftTests.vb`, `PosNotificationQueryServiceTests.vb`, `PosPdfReportExporterTests.vb`, `Wave2PosHardeningTests.vb` (offline sections).
     * **Batch 5 — `VISTA.Accounting` (6 offline + 2 Phase 2 DB):** `AccountingCalculatorAndExportTests.vb`, `AccountingServiceTests.vb`, `GeneralLedgerAndStatementsTests.vb`, `AccountingNotificationQueryServiceTests.vb`, `AccountingPdfExporterTests.vb`, `Wave2AccountingHardeningTests.vb` (offline sections).
2. **Depth 2 (Static Assertion Review) Weakness Taxonomy:**
   * Inspect each batch first against five concrete anti-patterns, tagging findings with `BLOCKER / MAJOR / MINOR / NIT` severity:
     1. *Mock-Mirroring:* Test asserts a hardcoded scalar/DTO returned by a fake store without checking arguments passed or state mutated.
     2. *Missing Side-Effect Verification:* Service test executes a GL posting, stock batch deduction/restoration, or audit log call without asserting the resulting `JournalPostingDraft` account codes, batch `QuantityRemaining`/`RemainingGlCost`, or log entries.
     3. *Self-Referential Math / Missing Golden Vector:* Calculator or hash test compares two outputs computed by the same code under test instead of asserting expected peso totals, `MidpointRounding.ToEven` midpoints, or a known-answer SHA-256 vector.
     4. *Permissive Fake Masking Concurrency/State:* In-memory fake ignores `expectedRowVersion` or skips precondition checks unless a boolean flag is toggled.
     5. *Happy-Path-Only Coverage Padding:* Test lights up lines for Cobertura without asserting negative guards (closed period, filed VAT, `UserRole.Owner` read-only block, expired batch, over-return).
   * For `Exporting/*Pdf*ExporterTests.vb`, limit review to cheap checks confirming key numeric totals or empty/error paths are not silently dropped (no deep visual layout audit).
3. **Depth 1 (Disposable-Worktree Fault-Injection Escalation Matrix):**
   * Skip ceremony probes on short pure test files (such as 53-line `VatCalculatorTests.vb`) when static review already proves falsifiability.
   * Escalate to the disposable detached `git worktree` (`git worktree add --detach "$env:TEMP\vista_test_probe" HEAD`; refresh the detached worktree to the latest primary commit via `git -C "$env:TEMP\vista_test_probe" checkout --detach <primary_sha>` after each batch `test:` commit) for every suspected gap, mocked service contract, and cross-app parity risk:
     * **Invariant #1 (VAT / Non-VAT & Banker's Rounding):** Probe `PosCalculatorAndPayloadTests.vb` and `PurchasePriceCalculatorTests.vb` / `AccountingCalculatorAndExportTests.vb` where internal-consistency assertions hide wrong peso totals or `AwayFromZero` rounding swaps.
     * **Invariant #2 (Double-Entry GL Balance & Exact Account Mapping):** Probe Cash (`1010`) vs. Bank (`1020`) vs. GCash (`1030`) swaps and COGS/Shrinkage/AP/AR account swaps in `AccountingServiceTests.vb`, `InventoryServiceTests.vb`, `PosServiceTests.vb`, and `ProcurementServiceTests.vb`.
     * **Invariant #3 (FIFO Deduction & Return/Void Restoration):** Probe omitted `RemainingGlCost` updates or wrong FIFO batch selection in `PosServiceTests.vb`, `InventoryServiceTests.vb`, and `VendorReturnServiceTests.vb`.
     * **Invariant #4 (`RowVersion` Optimistic Concurrency):** Probe dropped `expectedRowVersion` checks in `AccountingServiceTests.vb`, `InventoryServiceTests.vb`, `PosServiceTests.vb`, and `ProcurementServiceTests.vb`, upgrading permissive fakes to reject stale `RowVersion` tokens.
     * **Invariant #5 (RBAC / `SessionWriteGuard` / Owner Read-Only):** Probe bypassed `SessionWriteGuard` or `UserRole.Owner` write checks across write services (targeting the compiled `src/<Mod>/<Mod>/Shared/SessionWriteGuard.vb` inside the worktree only—never running `verify_shared_primitives.ps1 -Sync` mid-fault).
     * **Invariant #6 (Official Receipt SHA-256 Chain & Cross-App Parity):** Probe canonical payload formatting changes in `VISTA.PointOfSale` and `VISTA.Accounting` independently; harden both suites with one identical hardcoded golden SHA-256 test vector so formatting drift in either module breaks offline tests immediately.
   * **Per-Probe Proof Loop:** Inject 1 fault in the worktree -> run `dotnet test src/<Mod>/<Mod>.slnx --filter "FullyQualifiedName~<Target>"` -> log pre-hardening outcome (`ESCAPE` or `CAUGHT`) -> harden test in primary tree -> copy hardened test into worktree -> re-run filtered `dotnet test` to confirm `KILL` -> `git checkout -- .` in worktree -> record in the Probe Ledger.

### Workstream C: Phase 2 Remote `vista_test` Pre-Flight & Live CUJ / SQL / Trigger Audit

1. **Mandatory Remote Pre-Flight Gate (`LAPTOP-329J1C6D`):**
   * Local XAMPP MariaDB on the client laptop is intentionally disabled (`docs/plans/remote_host_workflow.md`). Before any live CUJ probe:
     1. Run `scripts/remote/Invoke-VistaHost.ps1 -HealthCheck` to verify SSH reachability, current `hostIp`/`dbPort` in `scripts/remote/host_profile.local.json`, MariaDB service status on port 3306, and `VISTA *` firewall rules.
     2. Run `scripts/remote/Invoke-VistaHostDb.ps1 -Action Provision -Database vista_test -Recreate` to guarantee clean baseline schema, triggers, and `qaAdminUser` grants.
     3. Query `SELECT User, Host FROM mysql.user WHERE User LIKE 'vista_test_%'` via `Invoke-VistaHostDb.ps1 -Action Query -Database vista_test` **and** run a direct client-side TCP login smoke test (non-destructive `SELECT DATABASE(), CURRENT_USER()`) for all four accounts (`vista_test_pur`, `vista_test_inv`, `vista_test_pos`, `vista_test_acc`) plus `qaAdminUser` against `hostIp:dbPort/vista_test`.
   * If `LAPTOP-329J1C6D` is offline or any `vista_test_*` remote client login fails, halt Phase 2 (leaving Phase 1 offline `test:` commits intact) and document the blocker in the plan rather than improvising against `vista_central` or stale state.
2. **Targeted Client-Side CUJ Execution & State-Hygiene Split:**
   * Do not invoke `Test-VistaRemoteCuj.ps1` per individual fault probe (it unconditionally reprovisions and runs all 8 suites). Instead, run targeted filtered CUJ probes from the disposable worktree by setting process-scoped `VISTA_TEST_CONN_PUR/INV/POS/ACC/ADMIN` env vars pinned strictly to `Database=vista_test` on `hostIp:dbPort` (matching `scripts/test_all.ps1` L137–146), invoking `dotnet test src/<Mod>/<Mod>.slnx --filter "Category=CUJ&FullyQualifiedName~<Target>"`, and clearing env vars in `finally`.
   * Classify every live CUJ probe by database idempotency:
     * *Warm-reusable probes:* `ProcurementCujTests`, `ProcurementDbContractTests`, `InventoryCujTests`, `InventoryDbContractTests`, and rolled-back `PosDbContractTests` grant/trigger tests.
     * *Fresh-reprovision-required probes:* `PosCujTests`, `PosDbContractTests` (8x25 OR stress), `AccountingCujTests.Cuj3`, `AccountingDbContractTests` (genesis check), and `Wave2ProcurementLotTests` (truncates GL without resetting sequences). Always execute `Invoke-VistaHostDb.ps1 -Action Provision -Database vista_test -Recreate` beforehand so sequence/hash residue never causes a false-positive kill.
     * *Destructive DDL/trigger/grant probes:* Batch last and always execute `Invoke-VistaHostDb.ps1 -Action Provision -Database vista_test -Recreate` immediately afterward.
3. **Live SQL, Rollback & Error-Code Decoupling Targets (Invariant #7 + Repository SQL):**
   * **Exact GL Account Verification in Live CUJs:** Upgrade `PosCujTests.vb`, `InventoryCujTests.vb`, and `ProcurementCujTests.vb` from `SUM(Debit) = SUM(Credit) > 0` to assert exact `AccountCode` + `Debit`/`Credit` rows in `Acc_JournalEntryLines`, escalated with worktree SQL/service account-swap probes.
   * **Repository SQL Predicates (`RowVersion`, FIFO `RemainingGlCost`, OR Hash Chain):** Escalate `Repositories/*.vb` SQL faults (dropped `AND RowVersion = @expectedRowVersion`, omitted `RemainingGlCost` deduction/restoration, broken OR hash-chain update) against live CUJs in the disposable worktree so Fake-vs-SQL gaps are proven closed. Evaluate replacing or pairing `PosDbContractTests.vb`'s raw-SQL 8x25 checkout stress test with production `CheckoutService` + `CanonicalReceiptPayloadBuilder` coverage.
   * **Mask-Free Trigger (`1644`) vs. Grant (`1142`) Decoupling:** Audit all four `*DbContractTests.vb` suites so immutability trigger assertions execute via `VISTA_TEST_CONN_ADMIN` checking exact MariaDB error `1644` (`SQLSTATE '45000'`), while least-privilege grant assertions execute via `vista_test_*` checking exact error `1142` (`ER_TABLEACCESS_DENIED_ERROR`). Reuse `scripts/qa/qa_probe.ps1 -Mode inject -Verb probe-bir-triggers` against `vista_test` by explicitly passing `-DbHost`, `-Port`, `-AdminUser`, and `-AdminPwd` from `scripts/remote/host_profile.local.json` (or executing it on `LAPTOP-329J1C6D` via SSH), since `qa_probe.ps1` defaults to `127.0.0.1` and `root`, instead of manually re-probing all 17 triggers.
   * **Real Transaction Rollback Proof:** Verify or add CUJ assertions proving that a mid-transaction failure inside `MySql*TransactionRunner.RunInTransactionAsync` (and a service-level step-2 failure such as stale `RowVersion`) leaves zero partial rows across stock batches, movements, revenue/AP, GL journals, and sequences.
4. **Real Defect Triage, Commit Ordering & Host Sync Protocol:**
   * Because `scripts/test_all.ps1` fails on any failed or skipped test (`failed != 0` or `skipped != 0`), passing test hardenings ship immediately in per-batch `test:` commits (`test(shared):`, `test(procurement):`, `test(inventory):`, `test(pos):`, `test(accounting):`).
   * Any strengthened test that fails against current production code due to a real bug is held out of `test:` commits and recorded in the plan's **Defect Register** (`Severity`, `GEMINI.md §2.5 Tier`, `File:Line`, `Failing Repro`).
   * After completing the audit pass, fix confirmed Tier-1 real defects in isolated atomic `fix:` commits bundling the minimal production/SQL/DDL fix + its red-first regression test + any required living-spec sync. If a `fix:` commit modifies `db/*.sql`, commit cleanly first -> run `scripts/remote/Sync-VistaHost.ps1` -> reprovision `vista_test` -> run `scripts/remote/Test-VistaRemoteCuj.ps1 -Mode Cuj`.

## Alternatives Considered

### Alternative A: Automated Mutation Testing (`Stryker.NET` or Custom Roslyn VB Mutator)

*   **Pros**: Systematically tests every operator and branch across all four solutions with an automated mutation score.
*   **Cons**: Stryker.NET targets C# (with partial F# support) and does not mutate VB.NET syntax trees; building and maintaining a custom Roslyn-VB mutator adds significant tooling complexity, external dependencies, and multi-minute CI runtime overhead.
*   **Reason for Rejection**: Rejected by author: no custom VB.NET mutation-testing engine, no new external dependencies, and no slow CI step in `scripts/test_all.ps1`.

### Alternative B: Static Assertion Review Only (Zero Fault Injection)

*   **Pros**: Fastest turnaround with zero build-test-revert loops and zero temporary production edits.
*   **Cons**: Static reading misses subtle fake-store collusion (such as fakes that accept `expectedRowVersion` and overwrite it unconditionally) and repository SQL bypasses that look valid on paper while passing vacuously.
*   **Reason for Rejection**: Rejected by author: high-risk mocked services, live SQL repositories, cross-app hash parity, and hardened weak tests require empirical escape-to-kill proof.

### Alternative C: Unconditional Fault Injection Across Every Invariant or All ~439 Tests

*   **Pros**: Uniform empirical mutant-kill evidence across every file and invariant.
*   **Cons**: High edit-build-test overhead on short pure helpers (such as 53-line `VatCalculatorTests.vb`) and duplicates trigger checks already implemented by `scripts/qa/qa_probe.ps1`, yielding diminishing returns near the defense freeze.
*   **Reason for Rejection**: Rejected by author: static-first review with targeted worktree fault-injection escalation concentrates effort on mocked services, SQL repositories, cross-app parity, and discovered weak tests.

### Alternative D: Single Working-Tree Fault Injection (In-Place Revert)

*   **Pros**: Avoids creating a temporary worktree and its one-time ~15–30s cold restore/build.
*   **Cons**: Leaves a live window where an injected fault in production code, a `Shared/` file, or `db/*.sql` could be accidentally staged into a `test:` commit, propagated via `verify_shared_primitives.ps1 -Sync`, or synced to `LAPTOP-329J1C6D` via `Sync-VistaHost.ps1`.
*   **Reason for Rejection**: Rejected by author: a disposable detached `git worktree` isolates all temporary faults structurally from primary commits and remote host syncs.

### Alternative E: Standalone Living Spec at `docs/designs/vista_test_integrity.md`

*   **Pros**: Provides space for long VB.NET Bad-vs-Good examples and detailed Cobertura blind-spot tables without expanding `GEMINI.md`.
*   **Cons**: Adds an 11th living spec under `scripts/verify_docs_links.ps1`, requires updating `docs/designs/SITEMAP.md`, `docs/README.md` §1–§2, and the hardcoded 10-doc count in `docs/designs/vista_4app_architecture.md`, and requires an extra file read that agents can skip.
*   **Reason for Rejection**: Rejected by author: an inline 8–10 line checklist under `GEMINI.md` §2.1 #3 keeps the 10-doc registry and 5-gate count untouched and loads automatically into every session.

### Alternative F: Regex-Based Mechanical Smell Check Inside `scripts/test_all.ps1`

*   **Pros**: Automatically blocks zero-`Assert` `<Fact>`/`<Theory>` methods or empty `Catch` blocks in under 200ms on every test run.
*   **Cons**: Modifies `scripts/test_all.ps1` and introduces fragile regex parsing of VB.NET test files that can trigger false positives on private assertion helpers.
*   **Reason for Rejection**: Rejected by author: keep `scripts/test_all.ps1` untouched and avoid regex-parsing VB.NET test files.

### Alternative G: Consolidating `Shared/` Tests into a 5th Shared Test Project

*   **Pros**: Eliminates 4-way duplication of the 9 `Shared/` test files at compile time.
*   **Cons**: Introduces a cross-solution `<ProjectReference>` topology violating `AGENTS.md` and `GEMINI.md` §3.1, and fails `scripts/verify_shared_primitives.ps1` (which enforces exactly 2 projects per `.slnx`).
*   **Reason for Rejection**: Rejected by Goldfish architecture analysis (`egm-design`, `egm-structural`): breaks VISTA's four-independent-`.slnx`, zero-shared-DLL architectural boundary; 4-way SHA-256 parity in `scripts/verify_shared_primitives.ps1` preserves isolation with zero drift.

--------------------------------------------------------------------------------

## Non-Functional Requirements

*   **Security & Credential Hygiene**: Never commit or echo plaintext credentials from `scripts/remote/host_profile.local.json` into logs, commits, or markdown files. Process-scoped `VISTA_TEST_CONN_*` environment variables used during Phase 2 targeted CUJ probes must target `Database=vista_test` strictly and be cleared in a `finally` block. `vista_central` is strictly off-limits for all audit operations.
*   **Performance & Runtime Budget**: Keep `scripts/test_all.ps1` execution time unchanged during normal runs (zero mutation step added). Step 3b in `scripts/verify_shared_primitives.ps1` hashes 36 small `.vb` files (~50ms total). Individual Phase 1 and Phase 2 probes use filtered `dotnet test --filter` runs (~2–5s per probe) rather than full 4-solution builds.
*   **Rollout & Rollback Safety**:
    *   Primary working tree remains clean of temporary faults at all times; disposable detached worktree (`%TEMP%\vista_test_probe`) is reset via `git checkout -- .` between probes, refreshed via `git checkout --detach <primary_sha>` after each batch commit, and removed via `git worktree remove --force` at the end of the session.
    *   Every commit in git history (`docs:`/`chore:`, `test:`, `fix:`) must pass all applicable verification gates (`0 failed, 0 skipped`) so `git bisect` and rollback remain clean.
    *   Any Phase 2 immutable-table probe is preceded by, and any destructive DDL/trigger/grant probe is immediately followed by, `scripts/remote/Invoke-VistaHostDb.ps1 -Action Provision -Database vista_test -Recreate`, leaving `vista_test` in a clean, deterministic state.

--------------------------------------------------------------------------------

### Additional Resources

*   Workspace governance and gates: [`GEMINI.md`](../../GEMINI.md), [`AGENTS.md`](../../AGENTS.md), [`docs/README.md`](../README.md)
*   Remote host and CUJ workflow: [`remote_host_workflow.md`](./remote_host_workflow.md)
*   Existing trigger/GL probe harness: [`scripts/qa/qa_probe.ps1`](../../scripts/qa/qa_probe.ps1), [`vista_adversarial_desktop_qa.md`](../designs/vista_adversarial_desktop_qa.md)

--------------------------------------------------------------------------------

## Detailed Implementation Plan

All paths below are relative to the finalized plan location at `docs/plans/test_integrity_audit.md`. Execute the unified sequence in strict commit order: **Workstream A** (governance + parity automation) -> **Workstream B** (Phase 1 offline audit in 5 commit-checkpointed batches) -> **Workstream C** (Phase 2 remote `vista_test` audit + isolated Tier-1 `fix:` commits if any real defects surface + final `docs/README.md` sync).

### Target Files to Create/Modify

#### Workstream A: Governance & 4-Way `Shared/` Test Parity (`chore:` / `docs:`)

1. **[`GEMINI.md`](../../GEMINI.md) (Modify)**
   * **Type / Scope:** Workspace Rules & Verification Gates
   * **Proposed Changes:**
     * Under §2.1 item 1 (`verify_shared_primitives.ps1`), add that the script also verifies 4-way SHA-256 parity across all four `src/<Mod>/<Mod>.Tests/Shared/` test trees.
     * Under §2.1 item 3 (`Full Test Suite & Coverage (scripts/test_all.ps1)`), nest an 8–10 line **Test-Integrity Checklist** sub-bullet covering all non-UI-layout tests (`Calculators/`, `Services/`, `Shared/`, `Database/`, and root `Wave2*.vb`; WinForms UI layout/designer tests under `Controls/` remain governed by Gate 4): (a) bug fixes require a red-first regression test failing on the exact broken assertion before applying the fix; (b) new or modified Tier-1 logic must assert real outputs or written state (GL `AccountCode` + `Debit`/`Credit` lines, `QuantityRemaining`/`RemainingGlCost`, `RowVersion` conflict throws, audit logs) rather than hardcoded fake returns; (c) every new behavior requires at least one falsifiable negative, boundary, or `MidpointRounding.ToEven` assertion; (d) DB tests must never catch generic `MySqlException` where trigger (`1644` / `SQLSTATE '45000'`) and grant (`1142`) denials could mask each other; (e) edits in `*.Tests/Shared/` must be mirrored identically across all four solutions.
     * Under §2.2 item 2 (Automated Commit Trigger), add `test:` to the permitted semantic commit prefixes (`feat:`, `fix:`, `test:`, `docs:`, `chore:`, `refactor:`).
   * **Rationale:** Embeds test-integrity rules directly in the file loaded by every session while preserving the 5-gate count, 10-doc living-spec registry, and `<= 24,000`-byte root markdown limit.

2. **[`AGENTS.md`](../../AGENTS.md) (Modify)**
   * **Type / Scope:** Workspace Agent Instructions
   * **Proposed Changes:** Add `test:` to the Atomic Git Commits semantic prefix list (L12) and mention 4-way `*.Tests/Shared/` parity in Gate 1's summary line (L20).
   * **Rationale:** Keeps `AGENTS.md` and `GEMINI.md` aligned on permitted commit prefixes and Gate 1 responsibilities.

3. **[`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1) (Modify)**
   * **Type / Scope:** PowerShell Gate 1 Verification Script
   * **Proposed Changes:** Leave the 35-file `$canonicalRelativePaths` manifest and `-Sync` flow for `shared-primitives/` completely untouched. Insert a read-only **Step 3b** right after Step 3 (production `Shared/` parity) and before Step 4 (XML audit):
     * Enumerate `*.vb` files under `src\VISTA.Procurement\VISTA.Procurement.Tests\Shared\` as the canonical reference set.
     * Fail closed by recording a failure if the reference directory is missing or contains `0` `.vb` files.
     * Compute SHA-256 hashes for every file in the reference set, then inspect `VISTA.Inventory.Tests\Shared\`, `VISTA.PointOfSale.Tests\Shared\`, and `VISTA.Accounting.Tests\Shared\` for missing files, unexpected extra files, or SHA-256 drift.
     * Update the final `PASS:` output line to include the verified shared-test file count alongside the 35 production primitives.
   * **Rationale:** Guarantees that auditing and hardening `Shared/` tests once cannot silently drift across the four independent `.slnx` solutions, with zero changes to `shared-primitives/` and `< 50ms` runtime overhead.

4. **[`docs/plans/test_integrity_audit.md`](./test_integrity_audit.md) (Create) & [`docs/README.md`](../README.md) (Modify)**
   * **Type / Scope:** Active Operational Plan & Documentation Portal
   * **Proposed Changes:** Save this finalized plan at `docs/plans/test_integrity_audit.md` and register it as a row in `docs/README.md` §4 (`Active Operational Plans`). Do not create any `docs/designs/vista_*.md` file and do not edit `docs/designs/SITEMAP.md`. At the end of the audit (after Phase 2 passes), update `docs/README.md` §3 (`Four-Solution Verification Parity`) with the new exact unit/method/CUJ test counts, archive this plan to `docs/archive/plans/YYYY-MM-DD_test_integrity_audit/`, and remove the archived row from `docs/README.md` §4.
   * **Rationale:** Complies with `GEMINI.md` §2.3 (Output Destination & Plan Archival) and §2.4 (Living Spec DoD) without polluting the 10-doc living-spec registry.

#### Workstream B: Phase 1 Offline Static-First Audit & Disposable-Worktree Escalation (`test:` Commits)

Initialize one disposable detached worktree before Batch 1 via `git worktree add --detach "$env:TEMP\vista_test_probe" HEAD`. After every batch `test:` commit in the primary tree, refresh the detached worktree to the new primary `HEAD` via `git -C "$env:TEMP\vista_test_probe" checkout --detach <primary_sha>`. Remove it with `git worktree remove --force "$env:TEMP\vista_test_probe"` when probing concludes.

5. **Batch 1 — `Shared/` Unit Tests (9 unique files, audited once, mirrored identically across all 4 `*.Tests/Shared/` trees -> `test(shared):`)**
   * Reference directory: [`src/VISTA.Procurement/VISTA.Procurement.Tests/Shared/`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Shared/) (mirrored byte-for-byte to [`VISTA.Inventory.Tests/Shared/`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Shared/), [`VISTA.PointOfSale.Tests/Shared/`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Shared/), and [`VISTA.Accounting.Tests/Shared/`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Shared/)):
     * `Argon2PasswordHasherTests.vb`, `DatabaseConstraintHelperTests.vb`, `DeadlockRetryHelperTests.vb`, `GlAndExportPrimitivesTests.vb`, `ManilaBusinessClockTests.vb`, `MySqlReaderExtensionsTests.vb`, `SessionWriteGuardTests.vb`, `VatCalculatorTests.vb`, `VistaDpiHelperTests.vb`.
   * **Proposed Changes:** Static-first review across all 9 files. Skip fault-injection ceremony on short pure suites (such as `VatCalculatorTests.vb`) if static inspection confirms boundary, midpoint (`MidpointRounding.ToEven`), negative-input, and error assertions are already falsifiable. Escalate `SessionWriteGuardTests.vb` (Owner read-only and missing permission blocks), `GlAndExportPrimitivesTests.vb` (unbalanced GL draft rejection and exact `AccountCode` constants), and `DatabaseConstraintHelperTests.vb` (error `1062`/`1451`/`1644` classification) to single-module compiled `src/VISTA.Procurement/VISTA.Procurement/Shared/` worktree probes only where static review flags an uncertainty or gap. Mirror every edit identically to all four `.Tests/Shared/` folders and verify with Gate 1.
   * **Rationale:** Secures shared financial, concurrency, and write-guard primitives once and guarantees identical test strength across all four solutions.

6. **Batch 2 — `VISTA.Procurement` Offline Tests (`test(procurement):`)**
   * **Files:**
     * [`PurchasePriceCalculatorTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Calculators/PurchasePriceCalculatorTests.vb), [`ReorderCalculatorTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Calculators/ReorderCalculatorTests.vb), [`VendorReturnCalculatorTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Calculators/VendorReturnCalculatorTests.vb)
     * [`ProcurementServiceTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Services/ProcurementServiceTests.vb), [`VendorReturnServiceTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Services/VendorReturnServiceTests.vb), [`ProcurementNotificationQueryServiceTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Services/ProcurementNotificationQueryServiceTests.vb)
     * [`ProcurementPdfReportExporterTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Exporting/ProcurementPdfReportExporterTests.vb) (cheap figure/error check only)
     * [`Wave2ProcurementLotTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Wave2ProcurementLotTests.vb) (offline tests)
   * **Proposed Changes:** Static review against the 5-point weakness taxonomy; escalate mocked services (`ProcurementServiceTests.vb`, `VendorReturnServiceTests.vb`) to worktree fault probes verifying VAT-aware goods intake (`20%` ex-VAT markup), Net-30 AP + exact GL `AccountCode` lines (`1200`/`2010`/`1150`/`1010`/`1020`), `RowVersion` rejection in fakes, and `SessionWriteGuard` enforcement. Tighten any permissive fakes and shallow assertions; prove escape -> kill in the worktree.
   * **Rationale:** Eliminates mock-mirroring and unverified GL/AP/intake-cost assertions in procurement workflows.

7. **Batch 3 — `VISTA.Inventory` Offline Tests (`test(inventory):`)**
   * **Files:**
     * [`InventoryCalculatorTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Calculators/InventoryCalculatorTests.vb)
     * [`InventoryServiceTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Services/InventoryServiceTests.vb), [`RestockRequestServiceTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Services/RestockRequestServiceTests.vb), [`InventoryNotificationQueryServiceTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Services/InventoryNotificationQueryServiceTests.vb)
     * [`InventoryPdfReportExporterTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Exporting/InventoryPdfReportExporterTests.vb) (cheap figure/error check only)
     * [`Wave2InventoryHardeningTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Wave2InventoryHardeningTests.vb) (offline tests)
   * **Proposed Changes:** Close pre-identified gaps—specifically asserting `opsStore.JournalEntries` (exact Shrinkage/Variance expense vs. Inventory `1200` credit amounts and codes) in `InventoryServiceTests.vb` (`ExpiryAndShrinkageServices_EnforceGuardsConcurrencyAndGlPosting`), upgrading `FakeCatalogStore` update/delete/restore methods to reject stale `expectedRowVersion` instead of unconditionally bumping `RowVersion`, and probing FIFO `QuantityRemaining`/`RemainingGlCost` write-off accuracy in the worktree.
   * **Rationale:** Closes verified unasserted GL side effects and permissive `RowVersion` fake behavior in inventory services.

8. **Batch 4 — `VISTA.PointOfSale` Offline Tests (`test(pos):`)**
   * **Files:**
     * [`PosCalculatorAndPayloadTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Calculators/PosCalculatorAndPayloadTests.vb)
     * [`PosServiceTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Services/PosServiceTests.vb), [`PaymentGatewayAndShiftTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Services/PaymentGatewayAndShiftTests.vb), [`PosNotificationQueryServiceTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Services/PosNotificationQueryServiceTests.vb)
     * [`PosPdfReportExporterTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Exporting/PosPdfReportExporterTests.vb) (cheap figure/error check only)
     * [`Wave2PosHardeningTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Wave2PosHardeningTests.vb) (offline tests)
   * **Proposed Changes:** Replace self-referential VAT/proration checks in `PosCalculatorAndPayloadTests.vb` with expected peso/VAT totals (`MidpointRounding.ToEven` midpoints) and add a hardcoded golden SHA-256 vector for `CanonicalReceiptPayloadBuilder` matching Batch 5 (`VISTA.Accounting`). In `PosServiceTests.vb` and `PaymentGatewayAndShiftTests.vb`, verify exact GL `AccountCode` mappings (Cash `1010`, Bank `1020`, GCash `1030`, AR, Sales Revenue, Output VAT, COGS, Inventory `1200`), FIFO batch deduction/return/void restoration (`QuantityRemaining` + `RemainingGlCost`), shift variance math, and stale `RowVersion` rejection; prove escape -> kill via worktree probes.
   * **Rationale:** Closes verified VAT internal-consistency, cross-app hash-vector, and mocked service gaps across checkout, returns, voids, and shifts.

9. **Batch 5 — `VISTA.Accounting` Offline Tests (`test(accounting):`)**
   * **Files:**
     * [`AccountingCalculatorAndExportTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Calculators/AccountingCalculatorAndExportTests.vb)
     * [`AccountingServiceTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Services/AccountingServiceTests.vb), [`GeneralLedgerAndStatementsTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Services/GeneralLedgerAndStatementsTests.vb), [`AccountingNotificationQueryServiceTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Services/AccountingNotificationQueryServiceTests.vb)
     * [`AccountingPdfExporterTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Exporting/AccountingPdfExporterTests.vb) (cheap figure/error check only)
     * [`Wave2AccountingHardeningTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Wave2AccountingHardeningTests.vb) (offline tests)
   * **Proposed Changes:** Close pre-identified gaps—specifically asserting `glStore.PostedDrafts` account codes (`1010`/`1020`/`1030`) on `RecordOperatingExpenseAsync` in `AccountingServiceTests.vb` (replacing the fake-return-only `Assert.Equal(10, ...)` check), upgrading `FakeLedgerStore.CloseFinancialPeriodAsync` to reject stale `expectedRowVersion`, replacing parameter-blind constant returns (`100D`/`50D`/`500D`) in `FakeGeneralLedgerStore` (`GeneralLedgerAndStatementsTests.vb`) so Trial Balance / Balance Sheet / P&L / Cash Flow assertions verify actual input-to-output aggregation, and embedding the identical golden OR SHA-256 test vector from Batch 4 in `AccountingCalculatorAndExportTests.vb`. Prove escape -> kill via worktree probes.
   * **Rationale:** Eliminates verified mock-mirroring in expense GL posting and financial statements, and locks cross-app OR tamper-audit parity between POS and Accounting.

#### Workstream C: Phase 2 Remote `vista_test` Pre-Flight & Live CUJ / SQL / Trigger Audit (`test(cuj):` + Isolated `fix:` if Needed)

Before touching any Phase 2 file, run the mandatory remote pre-flight sequence against `LAPTOP-329J1C6D`:
1. Run `scripts/remote/Invoke-VistaHost.ps1 -HealthCheck` (verify SSH, `host_profile.local.json` IP/port 3306, MariaDB service, and `VISTA *` firewall rules).
2. Run `scripts/remote/Invoke-VistaHostDb.ps1 -Action Provision -Database vista_test -Recreate`.
3. Query `mysql.user` via `Invoke-VistaHostDb.ps1 -Action Query -Database vista_test` confirming `'%'` host grants for `vista_test_pur`/`inv`/`pos`/`acc`, **and** execute a direct client-side TCP login smoke test (`SELECT DATABASE(), CURRENT_USER()`) for all four module accounts plus `qaAdminUser` against `hostIp:dbPort/vista_test`. If `LAPTOP-329J1C6D` is offline or any remote client login fails, pause Phase 2 and keep Phase 1 commits intact.

10. **Live CUJ & DB Contract Test Suites (8 `Database/` files + 4 root `Wave2*.vb` CUJ sections -> `test(cuj):`)**
    * **Files:**
      * [`ProcurementDbContractTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Database/ProcurementDbContractTests.vb), [`ProcurementCujTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Database/ProcurementCujTests.vb), [`Wave2ProcurementLotTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Wave2ProcurementLotTests.vb) (CUJ)
      * [`InventoryDbContractTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Database/InventoryDbContractTests.vb), [`InventoryCujTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Database/InventoryCujTests.vb), [`Wave2InventoryHardeningTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Wave2InventoryHardeningTests.vb) (CUJ)
      * [`PosDbContractTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Database/PosDbContractTests.vb), [`PosCujTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Database/PosCujTests.vb), [`Wave2PosHardeningTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Wave2PosHardeningTests.vb) (CUJ)
      * [`AccountingDbContractTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Database/AccountingDbContractTests.vb), [`AccountingCujTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Database/AccountingCujTests.vb), [`Wave2AccountingHardeningTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Wave2AccountingHardeningTests.vb) (CUJ)
    * **Proposed Changes:**
      * **Exact GL Account Assertions:** Upgrade `ProcurementCujTests.vb`, `InventoryCujTests.vb`, and `PosCujTests.vb` from `SUM(Debit) = SUM(Credit) > 0` to assert exact `AccountCode`, `Debit`, and `Credit` rows in `Acc_JournalEntryLines`.
      * **Repository SQL Probes (Fake-vs-SQL Closure):** From the disposable worktree, inject targeted SQL faults in `Repositories/*.vb` (dropped `AND RowVersion = @expectedRowVersion`, omitted `RemainingGlCost` update, swapped GL account code, broken OR hash-chain update) and run filtered client-side `dotnet test --filter "Category=CUJ&FullyQualifiedName~<Target>"` against `vista_test` (with process-scoped `VISTA_TEST_CONN_*` cleared in `finally`). Reprovision `vista_test` (`-Recreate`) before any immutable-table test (`PosCujTests`, `PosDbContractTests` 8x25 OR stress, `AccountingCujTests.Cuj3`, `AccountingDbContractTests` genesis, `Wave2ProcurementLotTests`). Pair or harden `PosDbContractTests.vb`'s raw-SQL checkout stress test with production `CheckoutService` + `CanonicalReceiptPayloadBuilder` assertions.
      * **Trigger (`1644`) vs. Grant (`1142`) Decoupling:** Audit all four `*DbContractTests.vb` files so immutability trigger tests run via `VISTA_TEST_CONN_ADMIN` asserting MariaDB error `1644` (`SQLSTATE '45000'`) and least-privilege grant tests run via `vista_test_*` asserting exact error `1142`. Run `scripts/qa/qa_probe.ps1 -Mode inject -Verb probe-bir-triggers` against `vista_test` passing `-DbHost`, `-Port`, `-AdminUser`, and `-AdminPwd` from `scripts/remote/host_profile.local.json` (or over SSH on `LAPTOP-329J1C6D`) to verify all 17 triggers without manual duplication. Batch any destructive DDL/grant probe last and immediately run `Invoke-VistaHostDb.ps1 -Action Provision -Database vista_test -Recreate`.
      * **Real Transaction Rollback Coverage:** Verify or add CUJ assertions proving mid-transaction failures in `MySql*TransactionRunner.RunInTransactionAsync` and service step-2 failures leave zero partial rows across batches, movements, GL journals, revenue/AP, and sequences.
    * **Rationale:** Closes the zero-Cobertura SQL repository blind spot, prevents trigger/grant error masking, and proves live MariaDB atomicity.

11. **Conditional — Confirmed Tier-1 Real Defects (Isolated `fix:` Commits + Living-Spec Sync)**
    * **Files:** Only production `src/` or `db/*.sql` files plus affected `docs/designs/vista_*.md` specs identified in the Defect Register during Workstreams B–C (none pre-planned).
    * **Proposed Changes:** Hold any failing regression test out of `test:` commits. After the audit pass completes, fix each confirmed `GEMINI.md` §2.5 Tier-1 defect in its own atomic `fix:` commit bundling the minimal fix, its red-first regression test, and living-spec sync. If `db/*.sql` changes, commit locally -> run `scripts/remote/Sync-VistaHost.ps1` (clean tree only) -> run `Invoke-VistaHostDb.ps1 -Action Provision -Database vista_test -Recreate` -> verify CUJ.
    * **Rationale:** Keeps every commit green against `scripts/test_all.ps1` (`0 failed, 0 skipped`) and keeps bug fixes cleanly separable from test hardening.

### Audit Ledgers (Schemas to Populate During Execution)

#### Probe Ledger (Disposable-Worktree Escalation Evidence)

| Probe ID | Invariant # | Target File & Symbol (Worktree) | Injected Fault | Pre-Hardening Result (`ESCAPE` / `CAUGHT`) | Hardened Test File & Method | Post-Hardening Result (`KILL`) | Worktree Revert & DB Reset Verified |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `P01` | `#5` | `src/VISTA.Procurement/VISTA.Procurement/Shared/Security/SessionWriteGuard.vb` (`AssertCanWrite`) | `CurrentRole = UserRole.Owner` -> `False` | `CAUGHT` (exit `1`, `SessionWriteGuardTests`) | `Shared/SessionWriteGuardTests.vb` (`AssertCanWrite_OwnerRole_AlwaysThrowsEvenIfListed`) — no edit needed | `CAUGHT` (exit `1`) | Reverted (`git checkout -- .`); offline |
| `P02` | `#2` | `src/VISTA.Procurement/VISTA.Procurement/Services/GoodsReceivingService.vb` (`ReceiveGoodsAsync`) | `GlAccountCodes.AccountsPayable` -> `CashOnHand` | `ESCAPE` (exit `0`) | `ProcurementServiceTests.vb` (`GoodsReceivingService_EnforcesGuardsAndComputesVatMarkupAndAlerts`) | `KILL` (exit `1`) | Reverted (`git checkout -- .`); offline |
| `P03` | `#2` | `src/VISTA.Procurement/VISTA.Procurement/Services/AccountsPayableService.vb` (`RecordPaymentAsync`) | `GlAccountCodes.CashOnHand` -> `CashInBank` | `ESCAPE` (exit `0`) | `ProcurementServiceTests.vb` (`AccountsPayableService_FiltersAndSettlement_Work`) | `KILL` (exit `1`) | Reverted (`git checkout -- .`); offline |
| `P04` | `#2` | `src/VISTA.Inventory/VISTA.Inventory/Services/ShrinkageService.vb` (`RecordShrinkageAsync`) | `GlAccountCodes.ShrinkageExpense` -> `AuditVariance` | `ESCAPE` (exit `0`) | `InventoryServiceTests.vb` (`ExpiryAndShrinkageServices_EnforceGuardsConcurrencyAndGlPosting`) | `KILL` (exit `1`) | Reverted (`git checkout -- .`); offline |
| `P05` | `#6` | `src/VISTA.PointOfSale/VISTA.PointOfSale/Calculators/CanonicalReceiptPayloadBuilder.vb` (`ComputeIntegrityHash`) | `canonicalPayload & previousHash` -> `previousHash & canonicalPayload` | `ESCAPE` (exit `0`) | `PosCalculatorAndPayloadTests.vb` (`CanonicalPayloadAndHash_NormalizesMicrosecondTinScaleAndOrder` golden SHA-256) | `KILL` (exit `1`) | Reverted (`git checkout -- .`); offline |
| `P06` | `#1` | `src/VISTA.PointOfSale/VISTA.PointOfSale/Calculators/PosVatAndDiscountCalculator.vb` (`ComputeCheckoutLines`) | `MidpointRounding.ToEven` -> `AwayFromZero` | `ESCAPE` (exit `0`) | `PosCalculatorAndPayloadTests.vb` (`ComputeCheckoutLines_MixedVatProrationAndNonVatEffectiveTreatment` exact VAT + 2-dp `ToEven` proration; initial `VatCalculator` probe also killed at L84) | `KILL` (via `VatCalculator` L84; 2-dp proration verified passing) | Reverted (`git checkout -- .`); offline |
| `P07` | `#2` | `src/VISTA.Accounting/VISTA.Accounting/Services/IncomeStatementService.vb` (`RecordOperatingExpenseAsync`) | `GlAccountCodes.CashOnHand` -> `CashInBank` | `ESCAPE` (exit `0`) | `AccountingServiceTests.vb` (`IncomeStatementService_HandlesScopesValidationsAndPeriodConcurrency`) | `KILL` (exit `1`) | Reverted (`git checkout -- .`); offline |
| `P08` | `#6` | `src/VISTA.Accounting/VISTA.Accounting/Calculators/CanonicalReceiptPayloadBuilder.vb` (`ComputeIntegrityHash`) | `canonicalPayload & previousHash` -> `previousHash & canonicalPayload` | `ESCAPE` (exit `0`) | `AccountingCalculatorAndExportTests.vb` (`CanonicalReceiptPayloadBuilder_AndDateNormalization_ProduceExactHashesAndBounds` golden SHA-256) | `KILL` (exit `1`) | Reverted (`git checkout -- .`); offline |
| `P09` | `#3` | `src/VISTA.Inventory/VISTA.Inventory/Repositories/StockOperationsStore.vb` (`DeductBatchQuantityAsync` SQL) | `RemainingGlCost = CASE ... END` -> `RemainingGlCost = RemainingGlCost` | `ESCAPE` (exit `0`, `InventoryCujTests`) | `InventoryCujTests.vb` (`Cuj1To4_EndToEndInventoryFlowsAgainstVistaTest_PassAndRestoreBaseline` `RemainingGlCost` SQL check) | `KILL` (exit `1`) | Reverted (`git checkout -- .`); warm `vista_test` |
| `P10` | `#4` | `src/VISTA.Inventory/VISTA.Inventory/Repositories/StockOperationsStore.vb` (`DeductBatchQuantityAsync` SQL) | Stripped `AND RowVersion = @expectedRowVersion` | `ESCAPE` (exit `0`, `Inventory` CUJ) | `InventoryDbContractTests.vb` (`StockOperationsStore_DeductBatchQuantityAsync_RejectsStaleRowVersionInSql`) | `KILL` (exit `1`) | Reverted (`git checkout -- .`); warm `vista_test` |
| `P11` | `#2` | `src/VISTA.Procurement/VISTA.Procurement/Services/AccountsPayableService.vb` (`RecordPaymentAsync`) | `GlAccountCodes.CashOnHand` -> `CashInBank` | `ESCAPE` (exit `0`, `ProcurementCujTests`) | `ProcurementCujTests.vb` (`Cuj1To4_EndToEndPurchasingFlowsAgainstVistaTest_PassAndRestoreBaseline` exact GL lines) | `KILL` (exit `1`) | Reverted (`git checkout -- .`); warm `vista_test` |
| `P12` | `#6` | `src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosReceiptAndVatStore.vb` (`UpdateReceiptSequenceHeadAsync` SQL) | `LastIntegrityHash = @hash` -> `LastIntegrityHash = ''` | `CAUGHT` (exit `1`, `UX_Pos_ReceiptIntegrity_PreviousHash` in `PosCujTests`) | `PosCujTests.vb` (`Cuj1To4_LiveVistaTestFlows_PassEndToEnd`) — already caught | `CAUGHT` (exit `1`) | Reverted (`git checkout -- .`); `vista_test -Recreate` |
| `P13` | `#7` | Remote `vista_test` DDL (`tr_pos_receipts_no_update`) | `DROP TRIGGER IF EXISTS tr_pos_receipts_no_update;` | — (destructive DDL probe) | `AccountingDbContractTests.vb` (`SixBirImmutabilityTriggers_RaiseSqlState45000OnUpdateAndDelete`) | `KILL` (exit `1`, L459) | `vista_test -Recreate` verified |

#### Deferred Real-Defect Register (Log First, Fix Separately)

| Defect ID | Severity (`BLOCKER`–`NIT`) | `GEMINI.md` §2.5 Tier | File & Line | Minimal Repro & Failing Assertion | Disposition (`fix:` SHA / Deferred) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `None` | — | — | — | `0` confirmed production/SQL/DDL defects exposed across Phase 1 (offline) and Phase 2 (`vista_test`). | Audit complete |

### Verification Plan

Run from `c:\dev\Agri_ERP_Accounting` before final sign-off and plan archival:

*   **Gate 1 — Shared Primitives, `Shared/` Test Parity & Project Audit:** `powershell -File scripts/verify_shared_primitives.ps1` -> must exit `0` confirming `35/35` production primitives, `9/9` `*.Tests/Shared/*.vb` 4-way SHA-256 parity (fail-closed on empty set), strict VB flags, and zero cross-solution references.
*   **Gate 2 — All-Solution Release Build:** `powershell -File scripts/build_all.ps1` -> all 4 `.slnx` solutions compile in `Release` with `0` errors and `0` warnings.
*   **Gate 3 — Full Offline Unit Suite & Cobertura Coverage:** `powershell -File scripts/test_all.ps1` -> `0` failed, `0` skipped across all 4 solutions; `>= 90%` branch on `Calculators/` and `VatCalculator`; `>= 85%` line on `Services/` and all 14 `pureSharedCoveredClasses`.
*   **Gate 3 (Live Remote CUJ on `LAPTOP-329J1C6D`):** `powershell -File scripts/remote/Test-VistaRemoteCuj.ps1 -Mode Cuj` -> clean `vista_test` `-Recreate` + `0` failed, `0` skipped across all 4 offline and all 4 live CUJ suites (`vista_central` untouched).
*   **Gate 4 — UI Previews (`scripts/preview_ui.ps1`):** Not required unless a UI/form/layout file is touched (exempt under Non-Goals).
*   **Gate 5 — Documentation Links & Root Hygiene:** `powershell -File scripts/verify_docs_links.ps1` -> `0` broken relative links/anchors, `GEMINI.md` and `AGENTS.md` each `<= 24,000` bytes, `docs/designs/SITEMAP.md` unchanged and valid, `docs/README.md` §3 test counts synchronized.
*   **Hygiene & Cleanup Checks:** Confirm `git worktree list` shows only the primary checkout (disposable probe worktree removed), `git status` is clean with all commits properly prefixed (`chore:`/`docs:`, `test:`, optional `fix:`), and `vista_test` was cleanly reprovisioned after any DDL/trigger/grant probe.

--------------------------------------------------------------------------------

*Drafted with EGM*
