# VISTA Centralized MariaDB Schema, Views, Triggers & Hardening (`vista_central`)

*   **Author:** Max Sainz
*   **Status:** Implemented (Phase 2A, 2B, Capstone GL/Shifts, Proposal Reconciliation, Wave 1 Closed-Loop Procurement & Wave 2 Cross-Module Hardening)
*   **Date:** 2026-12-15

--------------------------------------------------------------------------------

## Overview

This specification (**Document 2 of 7**) defines the MariaDB Data Definition Language (DDL), view, trigger, seed, privilege grant, server-tuning, and provisioning layer for the centralized database specified in [`vista_4app_architecture.md`](vista_4app_architecture.md). Because the four `.NET 10` Visual Basic .NET Windows Forms executables (`VISTA.Procurement`, `VISTA.Inventory`, `VISTA.PointOfSale`, `VISTA.Accounting`) compile with zero `<ProjectReference>` links, zero shared custom DLLs, and zero inter-process communication, **`vista_central`** (XAMPP MariaDB `10.4.32` / `11.4.x`, `InnoDB`, `utf8mb4`) is the sole integration boundary across all operational modules.

This document specifies the database artifacts under `db/` and `scripts/` (extended by [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql), [`db/07_activity_logs.sql`](../../db/07_activity_logs.sql), [`db/08_procurement_closed_loop.sql`](../../db/08_procurement_closed_loop.sql), [`db/09_cross_module_hardening.sql`](../../db/09_cross_module_hardening.sql), and [`scripts/seed_defense_demo.ps1`](../../scripts/seed_defense_demo.ps1) for `51` tables, `22` `RowVersion` tables, `45` `ON DELETE RESTRICT` foreign keys, and `17` immutability triggers total):

1.  **[`db/01_schema.sql`](../../db/01_schema.sql) (`40` Tables):** Idempotent table definitions across `Pur_*` (`11`), `Inv_*` (`9`), `Pos_*` (`10`), `Acc_*` (`6`), `Sys_*` (`3`: `Sys_UserAccounts`, `Sys_Permissions`, `Sys_RolePermissions`), and `__SchemaMigrations` (`1`), omitting `USE <db>;` directives so administrators can deploy identically into `vista_central` or `vista_test`.
2.  **[`db/02_views.sql`](../../db/02_views.sql) (`3` Standard Views):** `v_CurrentStock`, `v_ProductCatalog`, and `v_InventoryValuation` declared with `SQL SECURITY INVOKER`, fixed SARGable `+08:00` (`Asia/Manila`) day-start expiry bounds, and explicit `SIGNED` (`BIGINT` / `Int64`) quantity casts.
3.  **[`db/03_triggers.sql`](../../db/03_triggers.sql) (`6` BIR Immutability Triggers):** Six unconditional `BEFORE UPDATE` and `BEFORE DELETE` triggers protecting `Acc_TamperAuditLog`, `Pos_OfficialReceipts`, and `Pos_ReceiptIntegrity` (`SIGNAL SQLSTATE '45000'`) per Philippine Bureau of Internal Revenue (BIR) record-immutability rules.
4.  **[`db/04_seed.sql`](../../db/04_seed.sql) (Idempotent Reference, Fiscal Sequence & Credential Seeds):** Agricultural reference catalog (`4` categories, `3` vendors, `20` products), `3` credit accounts (`0.0000` opening balances), `Pos_VatConfiguration (Id = 1)`, pre-seeded sequence and period anchors (`Pos_ReceiptSequence` singleton `Id = 1` at `FiscalYear = 2026` with `REPEAT('0', 64)` genesis hash, `Pos_TransactionSequences` for `POS-01`..`POS-04`, `Pur_OrderSequences`, `60` monthly `Acc_FinancialPeriods` for `2026–2030`), `7` `Sys_UserAccounts` rows with distinct-salt Argon2id hashes (`superadmin` active with `LastPasswordChangeAt = NULL` for mandatory first-login rotation), `28` `Sys_Permissions` rows + `7`-role `Sys_RolePermissions` matrix, and self-registered `__SchemaMigrations` entry.
5.  **[`db/05_grants.sql`](../../db/05_grants.sql) (`4` Least-Privilege DB Accounts):** Top-of-script unreplaced-token guard (`SIGNAL SQLSTATE '45000'`), parameterized `__VISTA_*_USER__` / `__VISTA_*_PWD__` tokens (so `vista_central` uses `vista_*` and `vista_test` uses `vista_test_*` without server-global collisions), `CREATE USER IF NOT EXISTS` paired with `ALTER USER ... IDENTIFIED BY`, unqualified table/column `GRANT` policies (`ON <TableName>`) for `vista_pur`, `vista_inv`, `vista_pos`, and `vista_acc` (including `UPDATE` on `Pos_VatConfiguration` and `SHOW VIEW` on the `3` inventory views for `vista_acc`), and terminal `'05_grants.sql'` registration in `__SchemaMigrations`.
6.  **[`db/my.vista.cnf`](../../db/my.vista.cnf) (XAMPP MariaDB Tuning & Hardening Baseline):** Production and LAN tuning (`bind-address = 0.0.0.0`, `innodb_buffer_pool_size = 512M`, `max_connections = 300`, `max_allowed_packet = 16M`, `innodb_lock_wait_timeout = 5`, `default_time_zone = '+00:00'`, strict `sql_mode`, TLS certificate placeholders for `SslMode=Required`, and optional commented-out `server-id`/`log_bin` PITR directives).
7.  **[`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) (Parameterized Provisioning Script):** Windows XAMPP client discovery (`mariadb`/`mysql` via `powershell.exe` or `pwsh`), UTF-8 no-BOM `$OutputEncoding`, `-Recreate` support, `-PostRestore` and `-ViewsAndTriggersOnly` modes for bare-DB restore runbooks, coexisting `vista_test_*` accounts (safe alongside `vista_central`), `-CredentialMap` `.Replace()` token substitution for `05_grants.sql`, `06_gl_and_shifts.sql`, `07_activity_logs.sql`, and `08_procurement_closed_loop.sql`, and post-apply server variable verification.
8.  **[`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql) (`7` GL, Shift, Payment Intent & AP Payment Tables + `6` GL/CoA Triggers):** Adds `Acc_ChartOfAccounts` (`25` seeded system accounts `1010`–`6080`), `Acc_JournalSequences` (`2026–2030` per `SourceApp`), `Acc_JournalEntries`, `Acc_JournalEntryLines`, `Pos_CashierShifts` (`RowVersion`, `ActiveTerminalId` virtual unique), `Pos_PaymentIntents` (`RowVersion`), and `Pur_AccountsPayablePayments`; adds `InitialGlCost`/`RemainingGlCost` (`Inv_StockBatches`), `GlCostDeducted` (`Inv_SaleCogs`), `ShiftId`/`PaymentIntentId` (`Pos_SalesTransactions`), `ShiftId` (`Pos_CreditPayments`), and `ShiftId`/`RefundPaymentMethod`/`GlCostRestored` (`Pos_SalesReturns`); installs `6` GL/CoA immutability triggers (`trg_Acc_JournalEntries_NoUpdate/NoDelete`, `trg_Acc_JournalEntryLines_NoUpdate/NoDelete`, `trg_Acc_ChartOfAccounts_ProtectSystem/NoDelete`); seeds `Sys_Permissions` `29..34`; and applies `__VISTA_*__` grants strictly after `05_grants.sql`.
9.  **[`db/07_activity_logs.sql`](../../db/07_activity_logs.sql) (`Sys_ActivityLogs` + `2` Immutability Triggers + Accountant `POS_VAT_CONFIG` Grant):** Creates append-only `Sys_ActivityLogs` with `trg_Sys_ActivityLogs_NoUpdate` / `trg_Sys_ActivityLogs_NoDelete`, grants `INSERT` to all `4` accounts and `SELECT` + `Pos_VatConfiguration` `UPDATE` + `SHOW VIEW` to `vista_acc`, seeds `POS_VAT_CONFIG` for `Accountant`, and registers `'07_activity_logs.sql'` in `__SchemaMigrations`.
10. **[`scripts/seed_defense_demo.ps1`](../../scripts/seed_defense_demo.ps1) (Defense Demo Seeder):** Gates on `09_cross_module_hardening.sql`, populates deterministic `2026-12` and `2027-01` demo data including Wave 1–2 records (`Sys_ActivityLogs`, `Pur_RestockRequests`, `Pur_VendorReturns`, supplier TIN/terms, DR/invoice numbers, lot numbers, reversing JE, and historical `ExternalFilingReference`, in VAT default or `-NonVat` `2551Q` mode, opt-in `-SkipPasswordRotation`), executes a rolled-back `2026 -> 2027` `Pos_ReceiptSequence` rollover probe, and asserts all `11` exact-centavo GL/sub-ledger/OR-chain/Wave 1–2 checks while keeping [`db/04_seed.sql`](../../db/04_seed.sql) zero-balance for baseline CUJ tests.
11. **[`db/08_procurement_closed_loop.sql`](../../db/08_procurement_closed_loop.sql) (`3` Tables + `2` `RowVersion` Columns + `3` RTV Triggers + `6` `ON DELETE RESTRICT` FKs):** Adds `Pur_RestockRequests` (`RowVersion`), `Pur_VendorReturns` (`RowVersion`), and `Pur_VendorReturnLines`; adds `Pur_Vendors` (`TaxIdNumber`, `PaymentTermsDays`), `Pur_PurchaseOrders` (`CancelledBy`, `CancelledAt`, `CancellationReason`), `Pur_GoodsReceipts` (`SupplierInvoiceNumber`, `SupplierDeliveryReceiptNumber`), and `Pur_AccountsPayable` (`CreditApplied`); installs `3` immutability triggers (`trg_Pur_VendorReturns_NoDelete`, `trg_Pur_VendorReturnLines_NoUpdate`, `trg_Pur_VendorReturnLines_NoDelete`); grants scoped least-privilege access (`Inv_StockAlertConfigs` `SELECT, UPDATE` and `Pos_Sales*` `SELECT` + `Inv_StockBatches` `UPDATE` for `vista_pur`, `Pur_RestockRequests` for `PUR`/`INV`/`ACC`, `Pur_VendorReturns`/`Lines` for `PUR`/`ACC`); and registers `'08_procurement_closed_loop.sql'` in `__SchemaMigrations`.
12. **[`db/09_cross_module_hardening.sql`](../../db/09_cross_module_hardening.sql) (`4` Nullable Hardening Columns + `1` Index):** Expand-only hardening migration adding `Acc_VatReturns.ExternalFilingReference VARCHAR(128) NULL`, `Pur_GoodsReceiptLines.SupplierLotNumber VARCHAR(64) NULL`, `Inv_StockBatches.SupplierLotNumber VARCHAR(64) NULL`, and `Acc_JournalEntries.ReversedJournalEntryId INT NULL` (with `IX_Acc_JournalEntries_ReversedJournalEntryId`), and registering `'09_cross_module_hardening.sql'` in `__SchemaMigrations` (applied by [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) step `3e`). Zero new tables, triggers, or DB grants.

---

## The Problem

The legacy database schema and deployment lifecycle evolved through incremental migration files that left concurrency, security, portability, and data-integrity defects:

1.  **Fragmented Migration Scripts & Hardcoded Catalogs:** Legacy deployment mixed `0001_initial_schema.sql`, unsequenced `0007`–`0009` migrations, and letter-prefixed hotfixes (`AddAccVatLedgerColumns.sql`, `AddInvSaleCogs.sql`, `AlignReceiptSyncColumns.sql`) containing hardcoded `USE merchsys_central;` directives (`Error 1049` on alternate catalogs such as `vista_test`). Running startup DDL from client executables also crashed restricted DB accounts with `Error 1142` before login.
2.  **EF Core `TIMESTAMP(6)` `RowVersion` Fragility & Lockout Gaps:** Legacy mutable tables used `TIMESTAMP(6)` auto-updating concurrency tokens paired with EF Core conventions. Under raw `MySqlConnector` with `UseAffectedRows=True`, rapid updates within the same clock microsecond can leave `TIMESTAMP(6)` unchanged (`RowsAffected = 0`), causing spurious `ConcurrencyConflictException` rollbacks and running into MariaDB `10.4` `TIMESTAMP` `2038` range limits.
3.  **Hash-Chain Contention, Sequence Gaps & Missing Pre-Seeding:** Legacy `Pos_ReceiptSequence` (`Id` PK, no `LastIntegrityHash`) and `Pos_TransactionSequences` (`Year` PK) lacked continuous chain state, terminal scoping, and fiscal-year pre-seeding—forcing `Pos_ReceiptIntegrity` tail scans under `ReadCommitted` (forking concurrent SHA-256 chains), cross-register lock serialization on internal transaction numbers, and primary-key collisions on unseeded rollovers.
4.  **Legacy Scope Drift, Unconstrained Expense Rows & Privilege Gaps:**
    *   Legacy schemas retained `4` archival/snapshot tables (`Pos_ArchivalSession`, `Pos_OfficialReceiptArchive`, `Pos_ReceiptIntegrityArchive`, `Acc_FinancialSnapshots`), a conditional 7th delete trigger (`tr_pos_receipts_no_delete`) exposing a raw-SQL delete bypass, unmaintained P&L summary totals, unused VAT/status/soft-delete columns, and lacked a `CHECK` constraint on `Acc_ExpenseRecords.Category` (allowing `'Purchase'`, `'COGS'`, `'Return'`, and `'AR Reduction'` pollution).
    *   Missing columns and privileges left gaps across modules: `Inv_Products.DefaultVatTreatment`, `Pos_SalesTransactions.TerminalId`, `SourceApp` provenance, `AuthorizedBy` override columns, `Acc_VatReturns.AmendmentNumber`, `v_CurrentStock` access (`vista_pur`), parent-first return locking (`vista_pos`), draft VAT recalculation (`vista_acc`), and closed-period checks (`vista_inv`, `vista_pur`).
5.  **Timezone Drift in Parameterless Views & Default XAMPP Config:** Windows XAMPP ships without `mysql.time_zone_name` tables (causing `CONVERT_TZ(..., 'Asia/Manila')` to return `NULL`), while default `my.ini` (`16M` InnoDB pool, `1M` max packet, `50s` lock timeout, permissive `sql_mode`, commented `# bind-address`) causes `DefaultCommandTimeout=10` client timeouts before MariaDB surfaces `Error 1205` and risks data truncation.

---

## Goals

*   **Normalized `51`-Table Catalog (`01_schema.sql` + `06_gl_and_shifts.sql` + `07_activity_logs.sql` + `08_procurement_closed_loop.sql` + `09_cross_module_hardening.sql`):**
    *   Define all `22` mutable tables with `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1` and all `29` append-only/system tables (including `Sys_ActivityLogs` and `Pur_VendorReturnLines`) without `RowVersion`.
    *   Omit the `4` deferred archival/snapshot tables and dead legacy columns (`Acc_FinancialPeriods` P&L totals, `Acc_ExpenseRecords` VAT columns, `Pos_SalesTransactions` soft-delete fields and orphaned `CustomerId`, redundant `Pos_OfficialReceipts.Items`, and unreachable `Modified*` columns on append-only tables).
    *   Use `DECIMAL(18,4)` for unit/rate columns (including `Pur_VendorReturnLines.GlInventoryCostReversal` per [`db/08_procurement_closed_loop.sql`](../../db/08_procurement_closed_loop.sql)), `DECIMAL(18,2)` on BIR filing headers/lines, GL lines, cashier shifts, payment intents, AP payments, `Pur_RestockRequests.EstimatedDaysToStockout`, and batch/COGS/return GL cost columns, and `INT` for discrete stock counts, with engine `CHECK` guards on non-negative batch quantities and credit balances.
*   **Schema Support for System Hub Contracts ([`vista_4app_architecture.md`](vista_4app_architecture.md)):**
    *   Include `SourceApp` across the `9` shared/provenance tables (`Inv_StockBatches`, `Inv_StockMovements`, `Inv_SaleCogs`, `Acc_RevenueRecords`, `Acc_ExpenseRecords`, `Acc_TamperAuditLog`, `Acc_JournalSequences`, `Acc_JournalEntries`, `Sys_ActivityLogs`), `Inv_Products.DefaultVatTreatment`, `Pos_SalesTransactions.TerminalId` and `IsVatRegisteredSnapshot`, and `AuthorizedBy` on `Pos_SalesReturns` / `Inv_ShrinkageRecords` / `Inv_ProductPriceHistory`.
    *   Use a single-row singleton `Pos_ReceiptSequence` (`Id = 1`, `FiscalYear`, `NextValue`, `LastIntegrityHash CHAR(64)`), composite `Pos_TransactionSequences` (`PRIMARY KEY (TerminalId, FiscalYear)`), widened `UNIQUE KEY (Year, Period, PeriodType, FormType, AmendmentNumber)` on `Acc_VatReturns`, `UNIQUE KEY (PreviousHash)` on `Pos_ReceiptIntegrity`, and covering/paging indexes (`IX_Pur_GoodsReceipts_ReceivedDate`, `IX_Pos_SalesReturns_ReturnDate`, `IX_Inv_StockBatches_Product_Rem_Exp_Cost`).
*   **Deterministic View Timezones & Immutability (`02_views.sql`, `03_triggers.sql`, `06_gl_and_shifts.sql`, `07_activity_logs.sql`, `08_procurement_closed_loop.sql`):** Implement the `3` `SQL SECURITY INVOKER` views (`v_CurrentStock`, `v_ProductCatalog`, `v_InventoryValuation`) filtered for active non-deleted products with fixed SARGable `+08:00` day-start bounds and `SIGNED` (`BIGINT` / `Int64`) casts, alongside `17` immutability triggers (`6` unconditional BIR triggers + `5` unconditional GL/CoA triggers + `1` conditional system-CoA protection trigger + `2` unconditional `Sys_ActivityLogs` triggers + `3` unconditional `Pur_VendorReturns`/`Lines` triggers, all raising `SIGNAL SQLSTATE '45000'`).
*   **Pre-Seeded Sequence/Period Bootstrap & 4-Account Least-Privilege Security (`04_seed.sql`, `05_grants.sql`, `06_gl_and_shifts.sql`–`09_cross_module_hardening.sql`):** Pre-seed active sequence and period anchors (`2026` singleton `Pos_ReceiptSequence`, `POS-01`..`POS-04` `Pos_TransactionSequences`, `Pur_OrderSequences`, `60` monthly `Acc_FinancialPeriods` for `2026–2030`, `25` CoA accounts, `20` `Acc_JournalSequences`), enforce active-only key uniqueness via virtual generated columns, require first-login rotation (`LastPasswordChangeAt = NULL`) on active seeded accounts (`superadmin` active for initial setup), seed `34` `Sys_Permissions` + `91` `Sys_RolePermissions`, self-register `'01_schema.sql'`–`'09_cross_module_hardening.sql'` in `__SchemaMigrations`, and enforce unqualified table/column privileges across `vista_pur`, `vista_inv`, `vista_pos`, and `vista_acc` (or `vista_test_*` on `vista_test`) with no `DEFINER` routines or `USE <db>;`.
*   **XAMPP Server Tuning & Hardening Baseline ([`db/my.vista.cnf`](../../db/my.vista.cnf), TLS Enabled on Cutover):** Enforce `innodb_lock_wait_timeout = 5 < DefaultCommandTimeout (10)`, strict `sql_mode`, `512M` InnoDB buffer pool, `max_connections = 300`, `default_time_zone = '+00:00'`, LAN TLS certificate directives (`SslMode=Required` + `REQUIRE SSL` on cutover), and optional commented-out `server-id = 1` / `log_bin` PITR directives.

---

## Non-Goals

*   **Application Code & WinForms UI:** Repository classes, service math (`PurchasePriceCalculator`, `SalesReturnService`, `IncomeStatementService`), `shared-primitives/`, and WinForms `.vb`/`.Designer.vb` screens live in [`vista_4app_architecture.md`](vista_4app_architecture.md) and Companion Documents 3–6 (`vista_procurement.md`, `vista_inventory.md`, `vista_pos.md`, `vista_accounting.md`).
*   **Deferred Archival & Snapshot Tables:** `Pos_OfficialReceiptArchive`, `Pos_ReceiptIntegrityArchive`, `Pos_ArchivalSession`, and `Acc_FinancialSnapshots` are excluded from `01_schema.sql`.
*   **Database Stored Routines, Events, or Accounting Triggers:** Zero `CREATE PROCEDURE`, zero `CREATE FUNCTION`, zero `CREATE EVENT`, zero `vista_owner` DB account, and zero `AFTER INSERT` accounting triggers.
*   **Runtime Client Schema Execution:** Client apps never execute [`db/01_schema.sql`](../../db/01_schema.sql)–`05_grants.sql` at startup; `SchemaVersionVerifier` ([`vista_4app_architecture.md`](vista_4app_architecture.md) §2) validates read-only against `__SchemaMigrations`.

---

## Critical User Journeys (CUJs)

### CUJ 1: Clean Database Provisioning Across `vista_central` & Isolated `vista_test`

*   **Given:** A fresh XAMPP MariaDB `10.4.32` (or `11.4.x`) instance running with [`db/my.vista.cnf`](../../db/my.vista.cnf) merged into `mysql/bin/my.ini` (and MariaDB restarted) with no existing `vista_*` databases.
*   **When:** An administrator runs [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) against `vista_central` (with valid `-CredentialMap` passwords) and separately against `vista_test` on an isolated dev/CI host, then re-runs [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) idempotently.
*   **Then:**
    1. All nine scripts ([`db/01_schema.sql`](../../db/01_schema.sql)–[`db/09_cross_module_hardening.sql`](../../db/09_cross_module_hardening.sql)) succeed on both initial and repeat runs with no `Error 1049` (no `USE <db>;` or `vista_central.` prefixes).
    2. `INFORMATION_SCHEMA` confirms:
       * `51` base tables (`22` with `BIGINT UNSIGNED` `RowVersion`, `29` without) and `45` `ON DELETE RESTRICT` FKs.
       * `3` `SQL SECURITY INVOKER` views and `17` `BEFORE UPDATE`/`BEFORE DELETE` triggers (`6` BIR + `6` GL/CoA + `2` `Sys_ActivityLogs` + `3` `Pur_VendorReturns`/`Lines`).
       * Pre-seeded `Pos_ReceiptSequence` (`Id = 1`, `FiscalYear = 2026`, `NextValue = 1`, `LastIntegrityHash = REPEAT('0', 64)`), `Pos_TransactionSequences` (`POS-01`..`POS-04` for `2026`–`2027`), `Pur_OrderSequences` (`PO-*`, `GR-*` for `2026`–`2027`), `60` monthly `Acc_FinancialPeriods` (`2026-01`–`2030-12`), `25` system CoA accounts, and `20` `Acc_JournalSequences` rows.
       * `7` `Sys_UserAccounts` rows (`superadmin` active with `LastPasswordChangeAt = NULL`), `34` `Sys_Permissions` + `91` `Sys_RolePermissions` grants, `9` `__SchemaMigrations` rows ending at `'09_cross_module_hardening.sql'`, and `4` DB accounts (`vista_pur`, `vista_inv`, `vista_pos`, `vista_acc`, or `vista_test_*` when provisioning `vista_test`).
    3. All four WinForms clients pass `SchemaVersionVerifier.VerifyAsync` (`COUNT(*) >= 9`, `MAX(ScriptName) >= '09_cross_module_hardening.sql'`) before showing `LoginForm` (each module's sign-in dialog in [`vista_4app_architecture.md`](vista_4app_architecture.md), which enforces password rotation when `LastPasswordChangeAt IS NULL`).

### CUJ 2: Privilege & Immutability Enforcement Under Adversarial SQL Calls

*   **Given:** `vista_test` is provisioned via `scripts/provision_db.ps1 -Database vista_test -Recreate` on a non-production MariaDB host.
*   **When:** Automated privilege verification suites execute valid cross-module workflows and adversarial SQL statements under each of the `4` MariaDB accounts, plus an admin-connection trigger verification transaction.
*   **Then:**
    1. **`vista_pur`:**
       * Allowed: `SELECT * FROM v_CurrentStock`, `SELECT ... FOR UPDATE` and `UPDATE` on `Inv_Products`, `SELECT` on `Acc_FinancialPeriods` and `Acc_VatReturns`, and `DELETE` on `Pur_PurchaseOrderLines` (where application logic enforces `Draft` parent PO status).
       * Blocked: `Error 1142` (`table access denied`) on `INSERT INTO Acc_ExpenseRecords`, and `Error 1143` (`column-level UPDATE denied`) on `UPDATE Sys_UserAccounts SET Role = 1`.
    2. **`vista_pos`:**
       * Allowed: `Acc_FinancialPeriods` (`LOCK IN SHARE MODE`), `Pos_SalesTransactions` (`FOR UPDATE` + `UPDATE`), `Pos_SalesTransactionLines` / `Inv_SaleCogs` (`LOCK IN SHARE MODE`), `Pos_VatConfiguration` (`UPDATE`), `Inv_StockBatches` (`SELECT`, `UPDATE`), and `Acc_RevenueRecords` (`INSERT`).
       * Blocked: `Error 1142` on `INSERT INTO Pos_VatConfiguration`, `INSERT INTO Inv_StockBatches`, `INSERT INTO Acc_ExpenseRecords`, `INSERT INTO Inv_ShrinkageRecords`, `UPDATE Pos_SalesTransactionLines`, and `UPDATE`/`DELETE` on `Pos_OfficialReceipts` / `Pos_ReceiptIntegrity` (and rolled-back admin-connection tests verify all `6` BIR triggers raise `SQLSTATE '45000'`).
    3. **`vista_inv`:**
       * Allowed: `SELECT` on `Acc_FinancialPeriods` (`PeriodType = 'Monthly'`, `IsClosed = 0`), `Pos_SalesTransactionLines`, and `Pos_SalesReturns`; `INSERT` of `'Shrinkage'` rows into `Acc_ExpenseRecords`.
    4. **`vista_acc`:**
       * Allowed: `UPDATE` and `DELETE` on `Acc_VatReturnLines`, and amending `Acc_VatReturns` (`AmendmentNumber = 1`).
       * Blocked: `Error 1142` on `UPDATE`/`DELETE` on `Acc_ExpenseRecords` and `Acc_TamperAuditLog`, and on `INSERT`/`UPDATE`/`DELETE` on `Acc_RevenueRecords`.

### CUJ 3: Midnight `+08:00` View Consistency & Single-Lock Concurrency Recovery

*   **Given:** Server session uses `SET time_zone = '+00:00'` and contains batch `BATCH-EXP` (`QuantityRemaining > 0` on active product `PEST-001` [`ProductId = 6`, `HasExpiry = 1`]) with `ExpiryDate = '2026-11-26 16:00:00'` UTC (`2026-11-27 00:00:00` PHT). System UTC clock advances from `2026-11-27 15:59:55` UTC (`23:59:55` Nov 27 PHT) to `2026-11-27 16:00:00` UTC (`00:00:00` Nov 28 PHT). Register terminals `POS-01` and `POS-02` run concurrent checkouts against `Pos_ReceiptSequence`.
*   **When:** `v_CurrentStock`, `v_ProductCatalog`, and `v_InventoryValuation` are queried immediately before and after `16:00:00` UTC, and both terminals acquire `Pos_ReceiptSequence` row locks (`Id = 1`).
*   **Then:**
    1. Because Manila business-day start advances from `'2026-11-26 16:00:00'` UTC (`2026-11-27 00:00:00` PHT) to `'2026-11-27 16:00:00'` UTC (`2026-11-28 00:00:00` PHT) at `16:00:00` UTC, `BATCH-EXP` (`ExpiryDate >= dayStart`) remains valid before `2026-11-27 16:00:00` UTC (including the `15:59:55` UTC check) and becomes excluded identically across all three views and [`ManilaBusinessClock`](vista_4app_architecture.md) POS queries at `16:00:00` UTC.
    2. Direct `SELECT ... FOR UPDATE` on pre-seeded `Pos_ReceiptSequence (Id = 1)` avoids `S -> X` upgrade deadlocks; if lock contention exceeds `5s`, `innodb_lock_wait_timeout = 5` raises MariaDB `1205` before the `10s` client `DefaultCommandTimeout` expires so [`DeadlockRetryHelper`](vista_4app_architecture.md) executes up to `5` attempts.

--------------------------------------------------------------------------------

## Technical Plan (Architecture)

### 1. Schema Summary, Prefix Partitioning, Enum Reference & Structural Rules

All tables use `ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci`. No script under `db/` contains `USE <db>;`, stored procedures (`CREATE PROCEDURE`/`FUNCTION`), or events.

| Prefix / Group | Total Tables | Mutable (`RowVersion BIGINT UNSIGNED`) | Append-Only / System (No `RowVersion`) | Owning App(s) |
| :--- | :-: | :-: | :-: | :--- |
| **`Pur_*`** | `15` (`11` + `Pur_AccountsPayablePayments` + `Pur_RestockRequests` + `Pur_VendorReturns` + `Pur_VendorReturnLines`) | `8` (`Pur_AccountsPayable`, `Pur_OrderSequences`, `Pur_PurchaseOrders`, `Pur_ReorderConfigs`, `Pur_RestockRequests`, `Pur_VendorProducts`, `Pur_VendorReturns`, `Pur_Vendors`) | `7` (`Pur_AccountsPayablePayments`, `Pur_GoodsReceiptLines`, `Pur_GoodsReceipts`, `Pur_PriceChangeAlerts`*, `Pur_PurchaseOrderLines`, `Pur_ReorderSuggestions`*, `Pur_VendorReturnLines`) | `VISTA.Procurement` (`VISTA.Inventory` writes `Pur_RestockRequests`; `VISTA.Accounting` reads) |
| **`Inv_*`** | `9` | `4` (`Inv_ProductCategories`, `Inv_Products`, `Inv_StockAlertConfigs`, `Inv_StockBatches`) | `5` (`Inv_ProductPriceHistory`, `Inv_SaleCogs`, `Inv_ShrinkageRecords`, `Inv_StockAuditRecords`, `Inv_StockMovements`) | `VISTA.Inventory` (shared write on Batches/Movements/COGS) |
| **`Pos_*`** | `12` (`10` + `Pos_CashierShifts`, `Pos_PaymentIntents`) | `7` (`Pos_CashierShifts`, `Pos_CreditAccounts`, `Pos_PaymentIntents`, `Pos_ReceiptSequence`, `Pos_SalesTransactions`, `Pos_TransactionSequences`, `Pos_VatConfiguration`) | `5` (`Pos_CreditPayments`, `Pos_OfficialReceipts`, `Pos_ReceiptIntegrity`, `Pos_SalesReturns`, `Pos_SalesTransactionLines`) | `VISTA.PointOfSale` (`VISTA.Accounting` / `Inventory` reads) |
| **`Acc_*`** | `10` (`6` + `4` GL tables) | `2` (`Acc_FinancialPeriods`, `Acc_VatReturns`) | `8` (`Acc_ChartOfAccounts`, `Acc_ExpenseRecords`, `Acc_JournalEntries`, `Acc_JournalEntryLines`, `Acc_JournalSequences`, `Acc_RevenueRecords`, `Acc_TamperAuditLog`, `Acc_VatReturnLines`) | `VISTA.Accounting` (shared read/append on GL & Revenue/Expense/Tamper) |
| **`Sys_*` & Meta** | `5` | `1` (`Sys_UserAccounts`) | `4` (`Sys_ActivityLogs`, `Sys_Permissions`, `Sys_RolePermissions`, `__SchemaMigrations`) | Shared Auth, RBAC & Schema Gate |
| **Total** | **`51`** | **`22`** | **`29`** | — |

*\*Note: `Pur_ReorderSuggestions` and `Pur_PriceChangeAlerts` receive single-clerk `UPDATE`s (`Status`, `IsAcknowledged`) under last-writer-wins semantics and intentionally omit `RowVersion` to stay aligned with the `22`-table `RowVersion` contract in [`vista_4app_architecture.md`](vista_4app_architecture.md).*

#### 1.1 Cross-Prefix Physical FK & Logical Key Rules

*   **`4` Physical Cross-Prefix Foreign Keys:** `FK_Acc_RevenueRecords_ProductId -> Inv_Products(Id) ON DELETE RESTRICT` prevents deleting a product from Inventory while ledger history references it; `Pos_CashierShifts` adds `FK_Pos_CashierShifts_CashierUserId` and `FK_Pos_CashierShifts_ClosedByUserId -> Sys_UserAccounts(Id) ON DELETE RESTRICT` in [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql); and `Pur_VendorReturnLines` adds `FK_Pur_VendorReturnLines_StockBatchId -> Inv_StockBatches(Id) ON DELETE RESTRICT` in [`db/08_procurement_closed_loop.sql`](../../db/08_procurement_closed_loop.sql).
*   **Unconstrained Logical Cross-Prefix Keys (`ProductId`, `TransactionId`, `SourceRowId`, `ReceiptId`, `ReversedJournalEntryId`):** `Pur_*` (`PurchaseOrderLines`, `GoodsReceiptLines`, `ReorderConfigs`, `ReorderSuggestions`, `PriceChangeAlerts`, `VendorProducts`, `RestockRequests`, `VendorReturnLines`), `Pos_SalesTransactionLines`, `Pos_SalesReturns.ProductId`, `Inv_SaleCogs.TransactionId`, `Inv_StockBatches.SourcePurchaseOrderId`, `Acc_ExpenseRecords.SourceReferenceId`, `Acc_RevenueRecords.SourceTransactionId`, `Acc_TamperAuditLog.ReceiptId`, polymorphic `Acc_VatReturnLines.SourceRowId`, and self-referencing `Acc_JournalEntries.ReversedJournalEntryId` omit cross-prefix/self FKs to avoid cross-module foreign-key coupling and delete/insert ordering restrictions.
*   **Intra-Prefix Foreign Keys:** `41` intra-prefix FKs (`14` `Pur_*` + `9` `Inv_*` + `13` `Pos_*` + `4` `Acc_*` + `1` `Sys_RolePermissions -> Sys_Permissions`) plus the `4` cross-prefix FKs use `ON DELETE RESTRICT` (`45` physical FKs total) so historical transactions cannot be cascade-deleted.

#### 1.2 Shared Enum & Discriminator Reference

Shared integer enums and string discriminators are defined canonically in [`vista_4app_architecture.md`](vista_4app_architecture.md) (module-local enums live in Companion Documents 3–6), while database-enforced and seed-enforced literals are partitioned explicitly:

| Column(s) | SQL Type | Canonical Values / Authoritative Source |
| :--- | :--- | :--- |
| `Sys_UserAccounts.Role`, `Sys_RolePermissions.Role` | `INT` | `UserRole` (`1 = Manager`, `2 = Owner`, `3 = SuperAdmin`, `4 = ProcurementClerk`, `5 = InventoryClerk`, `6 = Cashier`, `7 = Accountant`) in [`vista_4app_architecture.md`](vista_4app_architecture.md) §5.1. |
| `Inv_Products.DefaultVatTreatment`, `Pur_GoodsReceiptLines.VatClassification`, `Pur_VendorReturnLines.VatClassification`, `Pos_SalesTransactionLines.Treatment`, `Acc_RevenueRecords.VatTreatment`, `Acc_VatReturnLines.Treatment` | `INT` | `VatTreatment` (`0 = Vatable`, `1 = Exempt`, `2 = ZeroRated`) in [`vista_4app_architecture.md`](vista_4app_architecture.md) §6. |
| `Acc_VatReturns.FilingStatus` | `INT` | `VatFilingStatus` (`0 = Draft`, `1 = Generated`, `2 = Filed`, `3 = Amended`) in [`vista_4app_architecture.md`](vista_4app_architecture.md) Glossary. |
| `Inv_StockMovements.MovementType` | `VARCHAR(64)` | `MovementType` (`'Receipt'`, `'Sale'`, `'Shrinkage'`, `'Return'`, `'VendorReturn'`, `'Adjustment'`) in [`vista_4app_architecture.md`](vista_4app_architecture.md) §3. |
| `SourceApp` (`9` tables) | `VARCHAR(32)` | Owning executable name (`'VISTA.Procurement'`, `'VISTA.Inventory'`, `'VISTA.PointOfSale'`, `'VISTA.Accounting'`) across `Inv_StockBatches`, `Inv_StockMovements`, `Inv_SaleCogs`, `Acc_RevenueRecords`, `Acc_ExpenseRecords`, `Acc_TamperAuditLog`, `Acc_JournalSequences`, `Acc_JournalEntries`, `Sys_ActivityLogs`. |
| `Acc_ExpenseRecords.Category` | `VARCHAR(128)` | SQL-enforced literal via `CHK_Acc_ExpenseRecords_Category` (`'Shrinkage'`, `'Operating'`). |
| `Acc_FinancialPeriods.PeriodType` | `VARCHAR(64)` | Seed/application-enforced literal (`'Monthly'`, pre-seeded in `04_seed.sql`; no SQL `CHECK` constraint). |
| `Pur_PurchaseOrders.Status`, `Pos_*`/`Acc_RevenueRecords.PaymentMethod`, `Acc_VatReturns.PeriodType`/`FormType`, `Pur_ReorderSuggestions.Status`, `Pur_PriceChangeAlerts.ChangeDirection`, `Acc_TamperAuditLog.TamperKind` | `INT` / `VARCHAR` | Module-local workflow enums and status literals governed by Companion Documents 3–6 (`vista_procurement.md`, `vista_pos.md`, `vista_accounting.md`). |

---

### 2. Complete `51`-Table DDL Specification ([`db/01_schema.sql`](../../db/01_schema.sql) + [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql)–[`db/09_cross_module_hardening.sql`](../../db/09_cross_module_hardening.sql))

All `CREATE TABLE IF NOT EXISTS` statements omit `USE <db>;` and standardize audit timestamps in UTC (`DATETIME(6)`), unit/rate columns as `DECIMAL(18,4)` (including `Pur_VendorReturnLines.GlInventoryCostReversal`), `DECIMAL(18,2)` on `Acc_VatReturns`, `Acc_VatReturnLines`, `Acc_JournalEntryLines`, `Pos_CashierShifts`, `Pos_PaymentIntents`, `Pur_AccountsPayablePayments`, `Pur_RestockRequests.EstimatedDaysToStockout`, `Inv_StockBatches.{InitialGlCost,RemainingGlCost}`, `Inv_SaleCogs.GlCostDeducted`, and `Pos_SalesReturns.GlCostRestored`, discrete stock counts as `INT`, and optimistic concurrency on the `22` mutable tables as `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`. Every FK column in `01_schema.sql` declares an explicit secondary `KEY` (unless covered by a leading composite key or `UNIQUE KEY`) and `ON DELETE RESTRICT` (`9` FKs in `06_gl_and_shifts.sql` and `08_procurement_closed_loop.sql` rely on InnoDB auto-indexing). Note that [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql) adds `7` tables (`Acc_ChartOfAccounts`, `Acc_JournalSequences`, `Acc_JournalEntries`, `Acc_JournalEntryLines`, `Pos_CashierShifts`, `Pos_PaymentIntents`, `Pur_AccountsPayablePayments`), [`db/07_activity_logs.sql`](../../db/07_activity_logs.sql) adds `Sys_ActivityLogs`, [`db/08_procurement_closed_loop.sql`](../../db/08_procurement_closed_loop.sql) adds `3` tables (`Pur_RestockRequests`, `Pur_VendorReturns`, `Pur_VendorReturnLines`), and [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql)–[`db/09_cross_module_hardening.sql`](../../db/09_cross_module_hardening.sql) extend existing tables with the columns, `UX_Pos_SalesTransactions_PaymentIntentId`, `4` `ALTER TABLE` FKs, and `IX_Acc_JournalEntries_ReversedJournalEntryId` listed in `Overview` items 8, 11, and 12.

Master tables combining `IsDeleted TINYINT(1)` with natural-key uniqueness (`Pur_Vendors.Name`, `Pur_VendorProducts (VendorId, ProductId)`, `Inv_ProductCategories.Name`, `Inv_Products.Sku`) use **virtual generated active-key columns** (`Active* ... AS (IF(IsDeleted = 0, <KeyCol>, NULL)) VIRTUAL`) paired with `UNIQUE KEY` constraints (supported natively by InnoDB in MariaDB `10.2+`). Soft-deleted rows evaluate to `NULL` (allowing multiple retired historical rows without `Error 1062` while keeping retired `Id`s and `DeletedBy`/`DeletedAt` history intact), reserving reactivation strictly for an explicit operator restore flow rather than silent reactivation-on-conflict.

#### 2.1 Purchasing Tables (`Pur_*`, `11` Tables)

1.  **`Pur_Vendors`** (`RowVersion`: **Yes**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `Name VARCHAR(255) NOT NULL`, `ActiveName VARCHAR(255) GENERATED ALWAYS AS (IF(IsDeleted = 0, Name, NULL)) VIRTUAL`, `ContactPerson VARCHAR(255) NOT NULL`, `Phone VARCHAR(64) NOT NULL`, `Email VARCHAR(255) NULL`, `Address VARCHAR(512) NOT NULL`, `DefaultLeadTimeDays INT NOT NULL`, `Notes TEXT NULL`, `IsDeleted TINYINT(1) NOT NULL DEFAULT 0`, `DeletedBy VARCHAR(64) NULL`, `DeletedAt DATETIME(6) NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY IX_Pur_Vendors_ActiveName (ActiveName)`, `KEY IX_Pur_Vendors_Name (Name)`.

2.  **`Pur_PurchaseOrders`** (`RowVersion`: **Yes**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `OrderNumber VARCHAR(128) NOT NULL`, `VendorId INT NOT NULL`, `Status INT NOT NULL`, `OrderDate DATETIME(6) NOT NULL`, `ExpectedDeliveryDate DATETIME(6) NULL`, `TotalAmount DECIMAL(18,4) NOT NULL`, `Notes TEXT NULL`, `IsDeleted TINYINT(1) NOT NULL DEFAULT 0`, `DeletedBy VARCHAR(64) NULL`, `DeletedAt DATETIME(6) NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY IX_Pur_PurchaseOrders_OrderNumber (OrderNumber)`, `KEY IX_Pur_PurchaseOrders_VendorId (VendorId)`, `FK_Pur_PurchaseOrders_VendorId -> Pur_Vendors(Id) ON DELETE RESTRICT`.

3.  **`Pur_PurchaseOrderLines`** (`RowVersion`: **No**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `PurchaseOrderId INT NOT NULL`, `ProductId INT NOT NULL`, `ProductName VARCHAR(255) NOT NULL`, `QuantityOrdered INT NOT NULL`, `UnitCost DECIMAL(18,4) NOT NULL`, `LineTotal DECIMAL(18,4) NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`.
    *   Keys/Indexes/Constraints: `KEY IX_Pur_PurchaseOrderLines_PurchaseOrderId (PurchaseOrderId)`, `FK_Pur_PurchaseOrderLines_PurchaseOrderId -> Pur_PurchaseOrders(Id) ON DELETE RESTRICT`.

4.  **`Pur_GoodsReceipts`** (`RowVersion`: **No**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `PurchaseOrderId INT NOT NULL`, `ReceiptNumber VARCHAR(128) NOT NULL`, `ReceivedDate DATETIME(6) NOT NULL`, `ReceivedBy VARCHAR(64) NULL`, `Notes TEXT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY IX_Pur_GoodsReceipts_ReceiptNumber (ReceiptNumber)`, `KEY IX_Pur_GoodsReceipts_PurchaseOrderId (PurchaseOrderId)`, `KEY IX_Pur_GoodsReceipts_ReceivedDate (ReceivedDate)`, `FK_Pur_GoodsReceipts_PurchaseOrderId -> Pur_PurchaseOrders(Id) ON DELETE RESTRICT`.

5.  **`Pur_GoodsReceiptLines`** (`RowVersion`: **No**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `GoodsReceiptId INT NOT NULL`, `ProductId INT NOT NULL`, `ProductName VARCHAR(255) NOT NULL`, `QuantityOrdered INT NOT NULL`, `QuantityReceived INT NOT NULL`, `UnitCost DECIMAL(18,4) NOT NULL`, `ExpiryDate DATETIME(6) NULL`, `HasDiscrepancy TINYINT(1) NOT NULL DEFAULT 0`, `DiscrepancyNotes TEXT NULL`, `VatClassification INT NOT NULL DEFAULT 0`, `VatableSales DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `VatAmount DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`.
    *   Keys/Indexes/Constraints: `KEY IX_Pur_GoodsReceiptLines_GoodsReceiptId (GoodsReceiptId)`, `FK_Pur_GoodsReceiptLines_GoodsReceiptId -> Pur_GoodsReceipts(Id) ON DELETE RESTRICT`. *(Note: `VatAmount` stores line Input VAT; `VISTA.Accounting` queries `Pur_GoodsReceiptLines.VatAmount` directly for BIR Form `2550M`/`2550Q` and Summary List of Purchases (`SLP`) reporting.)*

6.  **`Pur_AccountsPayable`** (`RowVersion`: **Yes**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `PurchaseOrderId INT NOT NULL`, `VendorId INT NOT NULL`, `InvoiceNumber VARCHAR(128) NULL`, `InvoiceDate DATETIME(6) NOT NULL`, `DueDate DATETIME(6) NOT NULL`, `TotalAmount DECIMAL(18,4) NOT NULL`, `AmountPaid DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `Balance DECIMAL(18,4) NOT NULL`, `IsPaid TINYINT(1) NOT NULL DEFAULT 0`, `Notes TEXT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY IX_Pur_AccountsPayable_PurchaseOrderId (PurchaseOrderId)`, `KEY IX_Pur_AccountsPayable_VendorId_IsPaid (VendorId, IsPaid)`, `FK_Pur_AccountsPayable_PurchaseOrderId -> Pur_PurchaseOrders(Id) ON DELETE RESTRICT`, `FK_Pur_AccountsPayable_VendorId -> Pur_Vendors(Id) ON DELETE RESTRICT`. *(Note: Each PO admits at most one AP record under single-receipt intake per [`vista_4app_architecture.md`](vista_4app_architecture.md); any multi-delivery receiving rules are deferred to `vista_procurement.md`.)*

7.  **`Pur_VendorProducts`** (`RowVersion`: **Yes**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `VendorId INT NOT NULL`, `ProductId INT NOT NULL`, `ActiveVendorId INT GENERATED ALWAYS AS (IF(IsDeleted = 0, VendorId, NULL)) VIRTUAL`, `ActiveProductId INT GENERATED ALWAYS AS (IF(IsDeleted = 0, ProductId, NULL)) VIRTUAL`, `ProductName VARCHAR(255) NOT NULL`, `LastUnitCost DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `Notes TEXT NULL`, `IsDeleted TINYINT(1) NOT NULL DEFAULT 0`, `DeletedBy VARCHAR(64) NULL`, `DeletedAt DATETIME(6) NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY UX_Pur_VendorProducts_Active_Vendor_Product (ActiveVendorId, ActiveProductId)`, `KEY IX_Pur_VendorProducts_VendorId (VendorId)`, `FK_Pur_VendorProducts_VendorId -> Pur_Vendors(Id) ON DELETE RESTRICT`.

8.  **`Pur_ReorderConfigs`** (`RowVersion`: **Yes**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `ProductId INT NOT NULL`, `ProductName VARCHAR(255) NOT NULL`, `PreferredVendorId INT NULL`, `MinimumThreshold INT NOT NULL`, `SafetyStock INT NOT NULL`, `DefaultOrderQuantity INT NOT NULL`, `LeadTimeDays INT NOT NULL`, `IsSeasonalItem TINYINT(1) NOT NULL DEFAULT 0`, `SeasonalMultiplier DECIMAL(18,4) NOT NULL DEFAULT 1.0000`, `IsActive TINYINT(1) NOT NULL DEFAULT 1`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY IX_Pur_ReorderConfigs_ProductId (ProductId)`, `KEY IX_Pur_ReorderConfigs_IsActive (IsActive)`, `KEY IX_Pur_ReorderConfigs_PreferredVendorId (PreferredVendorId)`, `FK_Pur_ReorderConfigs_PreferredVendorId -> Pur_Vendors(Id) ON DELETE RESTRICT`. *(Note: `Pur_ReorderConfigs.MinimumThreshold` governs procurement reorder suggestions independently of `Inv_Products.MinimumThreshold` [catalog low-stock baseline] and `Inv_StockAlertConfigs.MinimumThreshold` [forward-synced from `Inv_Products` for `VISTA.Accounting` low-stock alert parity].)*

9.  **`Pur_ReorderSuggestions`** (`RowVersion`: **No**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `ProductId INT NOT NULL`, `ProductName VARCHAR(255) NOT NULL`, `CurrentStock INT NOT NULL`, `ReorderPoint INT NOT NULL`, `SuggestedQuantity INT NOT NULL`, `PreferredVendorId INT NULL`, `PreferredVendorName VARCHAR(255) NULL`, `EstimatedLeadTimeDays INT NOT NULL`, `IsSeasonalAdjusted TINYINT(1) NOT NULL DEFAULT 0`, `Status VARCHAR(64) NOT NULL`, `ConvertedToPOId INT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`.
    *   Keys/Indexes/Constraints: `KEY IX_Pur_ReorderSuggestions_Status (Status)`, `KEY IX_Pur_ReorderSuggestions_ProductId_Status (ProductId, Status)`.

10. **`Pur_PriceChangeAlerts`** (`RowVersion`: **No**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `ProductId INT NOT NULL`, `ProductName VARCHAR(255) NOT NULL`, `VendorId INT NOT NULL`, `VendorName VARCHAR(255) NOT NULL`, `PreviousUnitCost DECIMAL(18,4) NOT NULL`, `NewUnitCost DECIMAL(18,4) NOT NULL`, `ChangePercent DECIMAL(18,4) NOT NULL`, `ChangeDirection VARCHAR(32) NOT NULL`, `GoodsReceiptId INT NOT NULL`, `IsAcknowledged TINYINT(1) NOT NULL DEFAULT 0`, `AcknowledgedAt DATETIME(6) NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`.
    *   Keys/Indexes/Constraints: `KEY IX_Pur_PriceChangeAlerts_ProductId (ProductId)`, `KEY IX_Pur_PriceChangeAlerts_IsAcknowledged (IsAcknowledged)`.

11. **`Pur_OrderSequences`** (`RowVersion`: **Yes**)
    *   Columns: `SeqKey VARCHAR(16) PRIMARY KEY`, `NextValue INT NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.

#### 2.2 Inventory Tables (`Inv_*`, `9` Tables)

12. **`Inv_ProductCategories`** (`RowVersion`: **Yes**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `Name VARCHAR(255) NOT NULL`, `ActiveName VARCHAR(255) GENERATED ALWAYS AS (IF(IsDeleted = 0, Name, NULL)) VIRTUAL`, `Description TEXT NULL`, `IsDeleted TINYINT(1) NOT NULL DEFAULT 0`, `DeletedBy VARCHAR(64) NULL`, `DeletedAt DATETIME(6) NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY IX_Inv_ProductCategories_ActiveName (ActiveName)`, `KEY IX_Inv_ProductCategories_Name (Name)`.

13. **`Inv_Products`** (`RowVersion`: **Yes**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `Name VARCHAR(255) NOT NULL`, `Sku VARCHAR(128) NOT NULL`, `ActiveSku VARCHAR(128) GENERATED ALWAYS AS (IF(IsDeleted = 0, Sku, NULL)) VIRTUAL`, `CategoryId INT NOT NULL`, `Description TEXT NULL`, `RetailPrice DECIMAL(18,4) NOT NULL`, `DefaultVatTreatment INT NOT NULL DEFAULT 0`, `Unit VARCHAR(64) NULL`, `HasExpiry TINYINT(1) NOT NULL DEFAULT 0`, `MinimumThreshold INT NOT NULL`, `IsActive TINYINT(1) NOT NULL DEFAULT 1`, `IsDeleted TINYINT(1) NOT NULL DEFAULT 0`, `DeletedBy VARCHAR(64) NULL`, `DeletedAt DATETIME(6) NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY IX_Inv_Products_ActiveSku (ActiveSku)`, `KEY IX_Inv_Products_Sku (Sku)`, `KEY IX_Inv_Products_Name (Name)`, `KEY IX_Inv_Products_CategoryId (CategoryId)`, `FK_Inv_Products_CategoryId -> Inv_ProductCategories(Id) ON DELETE RESTRICT`.

14. **`Inv_ProductPriceHistory`** (`RowVersion`: **No**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `ProductId INT NOT NULL`, `OldPrice DECIMAL(18,4) NOT NULL`, `NewPrice DECIMAL(18,4) NOT NULL`, `ChangedAt DATETIME(6) NOT NULL`, `ChangedBy VARCHAR(64) NOT NULL`, `AuthorizedBy VARCHAR(64) NULL`, `Reason TEXT NULL`.
    *   Keys/Indexes/Constraints: `KEY IX_Inv_ProductPriceHistory_ProductId_ChangedAt (ProductId, ChangedAt)`, `FK_Inv_ProductPriceHistory_ProductId -> Inv_Products(Id) ON DELETE RESTRICT`.

15. **`Inv_StockAlertConfigs`** (`RowVersion`: **Yes**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `ProductId INT NOT NULL`, `MinimumThreshold INT NOT NULL`, `ExpiryAlertDays INT NOT NULL`, `IsAlertEnabled TINYINT(1) NOT NULL DEFAULT 1`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY IX_Inv_StockAlertConfigs_ProductId (ProductId)`, `FK_Inv_StockAlertConfigs_ProductId -> Inv_Products(Id) ON DELETE RESTRICT`. *(Note: `GetLowStockAlertCountQuery` reads `Inv_StockAlertConfigs.MinimumThreshold`, whereas `v_CurrentStock` and `v_ProductCatalog` read the baseline `Inv_Products.MinimumThreshold`.)*

16. **`Inv_StockBatches`** (`RowVersion`: **Yes** | Shared Write Table)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `ProductId INT NOT NULL`, `QuantityReceived INT NOT NULL`, `QuantityRemaining INT NOT NULL`, `UnitCost DECIMAL(18,4) NOT NULL`, `ReceiptDate DATETIME(6) NOT NULL`, `ExpiryDate DATETIME(6) NULL`, `SourcePurchaseOrderId INT NULL`, `SourceApp VARCHAR(32) NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `CONSTRAINT CHK_Inv_StockBatches_QtyNonNegative CHECK (QuantityRemaining >= 0)`, `KEY IX_Inv_StockBatches_ProductId_ReceiptDate (ProductId, ReceiptDate, Id)`, `KEY IX_Inv_StockBatches_Product_Rem_Exp_Cost (ProductId, QuantityRemaining, ExpiryDate, UnitCost)`, `FK_Inv_StockBatches_ProductId -> Inv_Products(Id) ON DELETE RESTRICT`.

17. **`Inv_StockMovements`** (`RowVersion`: **No** | Shared Write Table)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `ProductId INT NOT NULL`, `MovementType VARCHAR(64) NOT NULL`, `Quantity INT NOT NULL`, `OccurredAt DATETIME(6) NOT NULL`, `SourceApp VARCHAR(32) NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`.
    *   Keys/Indexes/Constraints: `KEY IX_Inv_StockMovements_ProductId_OccurredAt (ProductId, OccurredAt)`, `FK_Inv_StockMovements_ProductId -> Inv_Products(Id) ON DELETE RESTRICT`.

18. **`Inv_SaleCogs`** (`RowVersion`: **No** | Shared Write Table)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `TransactionId INT NOT NULL`, `ProductId INT NOT NULL`, `BatchId INT NOT NULL`, `QuantityDeducted INT NOT NULL`, `UnitCost DECIMAL(18,4) NOT NULL`, `Cogs DECIMAL(18,4) NOT NULL`, `DeductedAt DATETIME(6) NOT NULL`, `SourceApp VARCHAR(32) NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`.
    *   Keys/Indexes/Constraints: `KEY IX_Inv_SaleCogs_Tx_Product (TransactionId, ProductId)`, `KEY IX_Inv_SaleCogs_Batch (BatchId)`, `FK_Inv_SaleCogs_BatchId -> Inv_StockBatches(Id) ON DELETE RESTRICT`. *(Note: `SalesReturnService` reads `Inv_SaleCogs` using `LOCK IN SHARE MODE`, serialized by parent `Pos_SalesTransactions ... FOR UPDATE`.)*

19. **`Inv_ShrinkageRecords`** (`RowVersion`: **No** | Append-Only)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `ProductId INT NOT NULL`, `StockBatchId INT NULL`, `QuantityLost INT NOT NULL`, `UnitCost DECIMAL(18,4) NOT NULL`, `TotalValue DECIMAL(18,4) NOT NULL`, `Reason VARCHAR(255) NOT NULL`, `Notes TEXT NULL`, `RecordedDate DATETIME(6) NOT NULL`, `AuthorizedBy VARCHAR(64) NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`.
    *   Keys/Indexes/Constraints: `KEY IX_Inv_ShrinkageRecords_RecordedDate (RecordedDate)`, `KEY IX_Inv_ShrinkageRecords_ProductId (ProductId)`, `KEY IX_Inv_ShrinkageRecords_StockBatchId (StockBatchId)`, `FK_Inv_ShrinkageRecords_ProductId -> Inv_Products(Id) ON DELETE RESTRICT`, `FK_Inv_ShrinkageRecords_BatchId -> Inv_StockBatches(Id) ON DELETE RESTRICT`.

20. **`Inv_StockAuditRecords`** (`RowVersion`: **No** | Append-Only)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `ProductId INT NOT NULL`, `ExpectedQuantity INT NOT NULL`, `PhysicalCount INT NOT NULL`, `Variance INT NOT NULL`, `Reason VARCHAR(255) NOT NULL`, `Notes TEXT NULL`, `PerformedBy VARCHAR(64) NOT NULL`, `AuditedAt DATETIME(6) NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`.
    *   Keys/Indexes/Constraints: `KEY IX_Inv_StockAuditRecords_ProductId (ProductId)`, `KEY IX_Inv_StockAuditRecords_AuditedAt (AuditedAt)`, `FK_Inv_StockAuditRecords_ProductId -> Inv_Products(Id) ON DELETE RESTRICT`.

#### 2.3 Point of Sale Tables (`Pos_*`, `10` Tables)

21. **`Pos_CreditAccounts`** (`RowVersion`: **Yes**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `CustomerName VARCHAR(255) NOT NULL`, `Phone VARCHAR(64) NULL`, `Address VARCHAR(512) NULL`, `CurrentBalance DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `TotalCreditExtended DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `TotalPaymentsReceived DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `IsBlocked TINYINT(1) NOT NULL DEFAULT 0`, `LastTransactionDate DATETIME(6) NULL`, `Notes TEXT NULL`, `IsDeleted TINYINT(1) NOT NULL DEFAULT 0`, `DeletedBy VARCHAR(64) NULL`, `DeletedAt DATETIME(6) NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `CONSTRAINT CHK_Pos_CreditAccounts_BalanceNonNegative CHECK (CurrentBalance >= 0)`, `KEY IX_Pos_CreditAccounts_IsBlocked (IsBlocked)`.

22. **`Pos_CreditPayments`** (`RowVersion`: **No**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `CreditAccountId INT NOT NULL`, `PaymentAmount DECIMAL(18,4) NOT NULL`, `PaymentDate DATETIME(6) NOT NULL`, `PaymentMethod INT NOT NULL`, `Notes TEXT NULL`, `ReceivedBy VARCHAR(64) NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`.
    *   Keys/Indexes/Constraints: `KEY IX_Pos_CreditPayments_CreditAccountId (CreditAccountId)`, `FK_Pos_CreditPayments_CreditAccountId -> Pos_CreditAccounts(Id) ON DELETE RESTRICT`.

23. **`Pos_VatConfiguration`** (`RowVersion`: **Yes**)
    *   Columns: `Id INT PRIMARY KEY`, `IsVatRegistered TINYINT(1) NOT NULL DEFAULT 0`, `VatRate DECIMAL(18,4) NOT NULL DEFAULT 0.1200`, `NonVatPercentageTaxRate DECIMAL(18,4) NOT NULL DEFAULT 0.0300`, `EffectiveFrom DATETIME(6) NOT NULL`, `BusinessTIN VARCHAR(64) NULL`, `BusinessName VARCHAR(255) NULL`, `BusinessAddress VARCHAR(512) NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `CONSTRAINT CHK_Pos_VatConfiguration_Singleton CHECK (Id = 1)`.

24. **`Pos_ReceiptSequence`** (`RowVersion`: **Yes**)
    *   Columns: `Id INT PRIMARY KEY`, `FiscalYear INT NOT NULL`, `NextValue INT NOT NULL`, `LastIntegrityHash CHAR(64) NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `CONSTRAINT CHK_Pos_ReceiptSequence_Singleton CHECK (Id = 1)`.
    *   *Singleton Hash-Chain & Year-Rollover Protocol:* Checkout acquires `SELECT FiscalYear, NextValue, LastIntegrityHash FROM Pos_ReceiptSequence WHERE Id = 1 FOR UPDATE`. Let `effectiveNext = IF(FiscalYear < @currentManilaYear, 1, NextValue)` and `previousHash = LastIntegrityHash` (`REPEAT('0', 64)` on the very first `2026` receipt). It formats `OR-{@currentManilaYear}-{effectiveNext:D4}`, computes `newHash = SHA256(canonicalPayload & previousHash)` for both `Pos_OfficialReceipts.IntegrityHash` and `Pos_ReceiptIntegrity.IntegrityHash`, and updates `FiscalYear = @currentManilaYear, NextValue = effectiveNext + 1, LastIntegrityHash = @newHash, ModifiedBy = @user, ModifiedAt = @utc, RowVersion = RowVersion + 1 WHERE Id = 1` before `COMMIT`—preserving unbroken BIR hash-chain continuity across year boundaries with zero cross-year lock contention.

25. **`Pos_TransactionSequences`** (`RowVersion`: **Yes**)
    *   Columns: `TerminalId VARCHAR(64) NOT NULL`, `FiscalYear INT NOT NULL`, `NextValue INT NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `PRIMARY KEY (TerminalId, FiscalYear)`.

26. **`Pos_SalesTransactions`** (`RowVersion`: **Yes**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `TransactionNumber VARCHAR(128) NOT NULL`, `TerminalId VARCHAR(64) NOT NULL`, `TransactionDate DATETIME(6) NOT NULL`, `CustomerName VARCHAR(255) NULL`, `PaymentMethod INT NOT NULL`, `SubTotal DECIMAL(18,4) NOT NULL`, `DiscountAmount DECIMAL(18,4) NOT NULL`, `VatAmount DECIMAL(18,4) NOT NULL`, `TotalAmount DECIMAL(18,4) NOT NULL`, `AmountTendered DECIMAL(18,4) NOT NULL`, `ChangeAmount DECIMAL(18,4) NOT NULL`, `VatableSales DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `VatExemptSales DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `ZeroRatedSales DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `VatRateSnapshot DECIMAL(18,4) NOT NULL DEFAULT 0.1200`, `IsVatRegisteredSnapshot TINYINT(1) NOT NULL DEFAULT 0`, `IsVoided TINYINT(1) NOT NULL DEFAULT 0`, `VoidReason TEXT NULL`, `CreditAccountId INT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY IX_Pos_SalesTransactions_TransactionNumber (TransactionNumber)`, `KEY IX_Pos_SalesTransactions_TransactionDate (TransactionDate)`, `KEY IX_Pos_SalesTransactions_CreditAccountId (CreditAccountId)`, `FK_Pos_SalesTransactions_CreditAccountId -> Pos_CreditAccounts(Id) ON DELETE RESTRICT`.

27. **`Pos_SalesTransactionLines`** (`RowVersion`: **No**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `TransactionId INT NOT NULL`, `ProductId INT NOT NULL`, `ProductName VARCHAR(255) NOT NULL`, `Quantity INT NOT NULL`, `UnitPrice DECIMAL(18,4) NOT NULL`, `DiscountAmount DECIMAL(18,4) NOT NULL`, `LineTotal DECIMAL(18,4) NOT NULL`, `Treatment INT NOT NULL DEFAULT 0`, `VatableAmount DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `VatExemptAmount DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `ZeroRatedAmount DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `OutputVat DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`.
    *   Keys/Indexes/Constraints: `KEY IX_Pos_SalesTransactionLines_TransactionId (TransactionId)`, `FK_Pos_SalesTransactionLines_TransactionId -> Pos_SalesTransactions(Id) ON DELETE RESTRICT`.

28. **`Pos_SalesReturns`** (`RowVersion`: **No**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `OriginalTransactionId INT NOT NULL`, `ReturnDate DATETIME(6) NOT NULL`, `ProductId INT NOT NULL`, `ProductName VARCHAR(255) NOT NULL`, `QuantityReturned INT NOT NULL`, `UnitPrice DECIMAL(18,4) NOT NULL`, `RefundAmount DECIMAL(18,4) NOT NULL`, `Reason VARCHAR(255) NOT NULL`, `IsRestocked TINYINT(1) NOT NULL DEFAULT 0`, `AuthorizedBy VARCHAR(64) NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`.
    *   Keys/Indexes/Constraints: `KEY IX_Pos_SalesReturns_OriginalTransactionId (OriginalTransactionId)`, `KEY IX_Pos_SalesReturns_ReturnDate (ReturnDate)`, `FK_Pos_SalesReturns_OriginalTransactionId -> Pos_SalesTransactions(Id) ON DELETE RESTRICT`.

29. **`Pos_OfficialReceipts`** (`RowVersion`: **No** | Trigger-Immutable)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `TransactionId INT NOT NULL`, `ReceiptNumber VARCHAR(128) NOT NULL`, `BusinessName VARCHAR(255) NOT NULL`, `BusinessAddress VARCHAR(512) NULL`, `BusinessTIN VARCHAR(64) NULL`, `IssueDate DATETIME(6) NOT NULL`, `TotalAmount DECIMAL(18,4) NOT NULL`, `VatAmount DECIMAL(18,4) NOT NULL`, `IsVatRegistered TINYINT(1) NOT NULL DEFAULT 0`, `IntegrityHash CHAR(64) NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY IX_Pos_OfficialReceipts_TransactionId (TransactionId)`, `UNIQUE KEY IX_Pos_OfficialReceipts_ReceiptNumber (ReceiptNumber)`, `KEY IX_OfficialReceipts_IssueDate (IssueDate)`, `FK_Pos_OfficialReceipts_TransactionId -> Pos_SalesTransactions(Id) ON DELETE RESTRICT`.

30. **`Pos_ReceiptIntegrity`** (`RowVersion`: **No** | Trigger-Immutable)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `ReceiptId INT NOT NULL`, `IntegrityHash CHAR(64) NOT NULL`, `PreviousHash CHAR(64) NOT NULL`, `RetentionExpiresAt DATETIME(6) NOT NULL`, `CanonicalPayload LONGTEXT NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY IX_Pos_ReceiptIntegrity_ReceiptId (ReceiptId)`, `UNIQUE KEY UX_Pos_ReceiptIntegrity_PreviousHash (PreviousHash)`, `KEY IX_Pos_ReceiptIntegrity_RetentionExpiresAt (RetentionExpiresAt)`, `FK_Pos_ReceiptIntegrity_ReceiptId -> Pos_OfficialReceipts(Id) ON DELETE RESTRICT`.

#### 2.4 Accounting Tables (`Acc_*`, `6` Tables)

31. **`Acc_FinancialPeriods`** (`RowVersion`: **Yes**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `PeriodType VARCHAR(64) NOT NULL`, `StartDate DATETIME(6) NOT NULL`, `EndDate DATETIME(6) NOT NULL`, `IsClosed TINYINT(1) NOT NULL DEFAULT 0`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY UX_Acc_FinancialPeriods_Type_Start (PeriodType, StartDate)`, `KEY IX_Acc_FinancialPeriods_Range_Closed (StartDate, EndDate, IsClosed)`.
    *   *Period-Lock Protocol:* `VISTA.Accounting` owns creation and closure (`IsClosed = 1`) of `'Monthly'` rows. Writing workflows in `VISTA.Procurement` (`GoodsReceivingService`), `VISTA.PointOfSale`, and `VISTA.Inventory` execute `SELECT Id, IsClosed FROM Acc_FinancialPeriods WHERE PeriodType = 'Monthly' AND StartDate <= @utc AND @utc < EndDate LOCK IN SHARE MODE` (asserting `IsClosed = 0`) inside their write transaction so `VISTA.Accounting` cannot close an active period concurrently mid-posting.

32. **`Acc_ExpenseRecords`** (`RowVersion`: **No** | Shared Write Table, Append-Only)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `RecordDate DATETIME(6) NOT NULL`, `Category VARCHAR(128) NOT NULL`, `Description TEXT NULL`, `Amount DECIMAL(18,4) NOT NULL`, `SourceApp VARCHAR(32) NOT NULL`, `SourceReferenceId INT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`.
    *   Keys/Indexes/Constraints: `CONSTRAINT CHK_Acc_ExpenseRecords_Category CHECK (Category IN ('Shrinkage', 'Operating'))`, `KEY IX_Acc_ExpenseRecords_RecordDate_Category (RecordDate, Category)`.

33. **`Acc_RevenueRecords`** (`RowVersion`: **No** | Shared Write Table, Line-Level, Append-Only)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `RecordDate DATETIME(6) NOT NULL`, `SourceTransactionId INT NOT NULL`, `PaymentMethod INT NOT NULL`, `ProductId INT NOT NULL`, `ProductName VARCHAR(255) NOT NULL`, `QuantitySold INT NOT NULL`, `GrossAmount DECIMAL(18,4) NOT NULL`, `DiscountAmount DECIMAL(18,4) NOT NULL`, `NetAmount DECIMAL(18,4) NOT NULL`, `VatableAmount DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `VatExemptAmount DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `ZeroRatedAmount DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `OutputVat DECIMAL(18,4) NOT NULL DEFAULT 0.0000`, `VatTreatment INT NOT NULL DEFAULT 0`, `COGS DECIMAL(18,4) NOT NULL`, `GrossProfit DECIMAL(18,4) NOT NULL`, `SourceApp VARCHAR(32) NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`.
    *   Keys/Indexes/Constraints: `KEY IX_Acc_RevenueRecords_RecordDate (RecordDate)`, `KEY IX_Acc_RevenueRecords_ProductId (ProductId)`, `KEY IX_Acc_RevenueRecords_SourceTransactionId (SourceTransactionId)`, `FK_Acc_RevenueRecords_ProductId -> Inv_Products(Id) ON DELETE RESTRICT`.

34. **`Acc_VatReturns`** (`RowVersion`: **Yes**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `Year INT NOT NULL`, `Period INT NOT NULL`, `PeriodType INT NOT NULL`, `FormType INT NOT NULL`, `AmendmentNumber INT NOT NULL DEFAULT 0`, `TotalVatableSales DECIMAL(18,2) NOT NULL`, `TotalVatExemptSales DECIMAL(18,2) NOT NULL`, `TotalZeroRatedSales DECIMAL(18,2) NOT NULL`, `TotalOutputVat DECIMAL(18,2) NOT NULL`, `TotalVatablePurchases DECIMAL(18,2) NOT NULL`, `TotalInputVat DECIMAL(18,2) NOT NULL`, `VatPayable DECIMAL(18,2) NOT NULL`, `FilingStatus INT NOT NULL`, `FiledAt DATETIME(6) NULL`, `FiledBy VARCHAR(256) NULL`, `GeneratedAt DATETIME(6) NOT NULL`, `IsVatRegisteredSnapshot TINYINT(1) NOT NULL DEFAULT 0`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY UX_Acc_VatReturns_Year_Period_Type_Form_Amend (Year, Period, PeriodType, FormType, AmendmentNumber)`.

35. **`Acc_VatReturnLines`** (`RowVersion`: **No**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `VatReturnId INT NOT NULL`, `SourceModule VARCHAR(128) NOT NULL`, `SourceTable VARCHAR(128) NOT NULL`, `SourceRowId BIGINT NOT NULL`, `TransactionDate DATETIME(6) NOT NULL`, `VatableAmount DECIMAL(18,2) NOT NULL`, `VatExemptAmount DECIMAL(18,2) NOT NULL`, `ZeroRatedAmount DECIMAL(18,2) NOT NULL`, `OutputVat DECIMAL(18,2) NOT NULL`, `InputVat DECIMAL(18,2) NOT NULL`, `Treatment INT NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`.
    *   Keys/Indexes/Constraints: `KEY IX_Acc_VatReturnLines_VatReturnId (VatReturnId)`, `KEY IX_Acc_VatReturnLines_SourceModule_SourceTable_SourceRowId (SourceModule, SourceTable, SourceRowId)`, `FK_Acc_VatReturnLines_VatReturnId -> Acc_VatReturns(Id) ON DELETE RESTRICT`.

36. **`Acc_TamperAuditLog`** (`RowVersion`: **No** | Shared Write Table, Trigger-Immutable)
    *   Columns: `Id BIGINT AUTO_INCREMENT PK`, `DetectedAt DATETIME(6) NOT NULL`, `ReceiptId BIGINT NOT NULL`, `ReceiptNumber VARCHAR(128) NOT NULL`, `TamperKind VARCHAR(128) NOT NULL`, `DetectedByService VARCHAR(255) NOT NULL`, `ExpectedValue VARCHAR(512) NULL`, `ActualValue VARCHAR(512) NULL`, `AdditionalContextJson LONGTEXT NULL`, `SourceApp VARCHAR(32) NOT NULL`, `MachineName VARCHAR(255) NOT NULL`, `OperatingUser VARCHAR(255) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`.
    *   Keys/Indexes/Constraints: `KEY IX_Acc_TamperAuditLog_DetectedAt_TamperKind (DetectedAt, TamperKind)`.

#### 2.5 Security, Permissions & Migration Tracking Tables (`4` Tables)

37. **`Sys_UserAccounts`** (`RowVersion`: **Yes**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `Username VARCHAR(255) NOT NULL`, `PasswordHash VARCHAR(255) NOT NULL`, `Role INT NOT NULL`, `IsActive TINYINT(1) NOT NULL DEFAULT 1`, `FailedLoginAttempts INT NOT NULL DEFAULT 0`, `LockedUntil DATETIME(6) NULL`, `LastPasswordChangeAt DATETIME(6) NULL`, `CreatedAt DATETIME(6) NOT NULL`, `ModifiedAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY IX_Sys_UserAccounts_Username (Username)`.

38. **`Sys_Permissions`** (`RowVersion`: **No**)
    *   Columns: `Id INT AUTO_INCREMENT PK`, `PermissionCode VARCHAR(64) NOT NULL`, `ModuleName VARCHAR(32) NOT NULL`, `DisplayName VARCHAR(128) NOT NULL`, `Description VARCHAR(255) NULL`, `CreatedAt DATETIME(6) NOT NULL`.
    *   Keys/Indexes/Constraints: `UNIQUE KEY UX_Sys_Permissions_Code (PermissionCode)`, `KEY IX_Sys_Permissions_Module (ModuleName)`.

39. **`Sys_RolePermissions`** (`RowVersion`: **No**)
    *   Columns: `Role INT NOT NULL`, `PermissionId INT NOT NULL`, `IsAllowed TINYINT(1) NOT NULL DEFAULT 1`, `ModifiedBy VARCHAR(64) NULL`, `ModifiedAt DATETIME(6) NULL`.
    *   Keys/Indexes/Constraints: `PRIMARY KEY (Role, PermissionId)`, `KEY IX_Sys_RolePermissions_PermissionId (PermissionId)`, `FK_Sys_RolePermissions_PermissionId -> Sys_Permissions(Id) ON DELETE RESTRICT`.

40. **`__SchemaMigrations`** (`RowVersion`: **No**)
    *   Columns: `ScriptName VARCHAR(128) PRIMARY KEY`, `AppliedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)`.

#### 2.6 Incremental Migration Tables & Additive Columns (`41`–`51`, [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql)–[`db/09_cross_module_hardening.sql`](../../db/09_cross_module_hardening.sql))

41. **`Acc_ChartOfAccounts`** (`RowVersion`: **No**, `06_gl_and_shifts.sql`): `Id PK`, `AccountCode VARCHAR(16) UNIQUE`, `AccountName`, `AccountType`, `NormalBalance`, `CashFlowCategory`, `IsSystem`, `AllowManualEntry`, `IsActive`, `CreatedAt`, `UpdatedAt`.
42. **`Acc_JournalSequences`** (`RowVersion`: **No**, `06_gl_and_shifts.sql`): `PRIMARY KEY (SourceApp, FiscalYear)`, `Prefix`, `NextValue`.
43. **`Acc_JournalEntries`** (`RowVersion`: **No**, `06_gl_and_shifts.sql` + `09_cross_module_hardening.sql`): `Id PK`, `JournalNumber UNIQUE`, `EntryType`, `SourceApp`, `SourceReference`, `PeriodId FK -> Acc_FinancialPeriods(Id)`, `EntryDateUtc`, `Description`, `ReversedJournalEntryId INT NULL` (`IX_Acc_JournalEntries_ReversedJournalEntryId`), `CreatedBy`, `CreatedAt`.
44. **`Acc_JournalEntryLines`** (`RowVersion`: **No**, `06_gl_and_shifts.sql`): `Id PK`, `JournalEntryId FK -> Acc_JournalEntries(Id)`, `AccountCode FK -> Acc_ChartOfAccounts(AccountCode)`, `Debit DECIMAL(18,2)`, `Credit DECIMAL(18,2)`, `LineMemo`.
45. **`Pos_CashierShifts`** (`RowVersion`: **Yes**, `06_gl_and_shifts.sql`): `Id PK`, `TerminalId VARCHAR(32)`, `CashierUserId FK -> Sys_UserAccounts(Id)`, `Status`, `ActiveTerminalId VIRTUAL UNIQUE`, `OpeningFloat`, `ExpectedCash`, `ClosingFloat`, `CashVariance`, `OpenedAtUtc`, `ClosedAtUtc`, `ClosedByUserId FK -> Sys_UserAccounts(Id)`, `Notes`, `RowVersion`.
46. **`Pos_PaymentIntents`** (`RowVersion`: **Yes**, `06_gl_and_shifts.sql`): `Id PK`, `TerminalId VARCHAR(32)`, `ShiftId FK -> Pos_CashierShifts(Id)`, `PaymentMethod`, `Amount`, `CartSnapshotJson`, `GatewayProvider`, `GatewaySessionId UNIQUE`, `CheckoutUrl`, `GatewayReferenceNumber`, `Status`, `ExpiresAt`, `CreatedBy`, `CreatedAtUtc`, `RefundPaymentMethod`, `RefundShiftId FK -> Pos_CashierShifts(Id)`, `VoidSalesTransactionId FK -> Pos_SalesTransactions(Id)`, `VoidReason`, `AuthorizedBy`, `OverrideReason`, `CancelledAt`, `RowVersion`.
47. **`Pur_AccountsPayablePayments`** (`RowVersion`: **No**, `06_gl_and_shifts.sql`): `Id PK`, `AccountsPayableId FK -> Pur_AccountsPayable(Id)`, `PaymentMethod`, `AmountPaid`, `ReferenceNumber`, `PaymentDateUtc`, `CreatedBy`, `CreatedAt`.
48. **`Sys_ActivityLogs`** (`RowVersion`: **No**, `07_activity_logs.sql`): `Id BIGINT PK`, `OccurredAt`, `SourceApp`, `UserId`, `Username`, `UserRole`, `ActionType`, `EntityType`, `EntityId`, `Summary`, `MachineName`, `IsSuccess`.
49. **`Pur_RestockRequests`** (`RowVersion`: **Yes**, `08_procurement_closed_loop.sql`): `Id PK`, `ProductId`, `ProductName`, `RequestedQuantity`, `CurrentStockSnapshot`, `AvgDailySalesSnapshot DECIMAL(18,4)`, `EstimatedDaysToStockout DECIMAL(18,2)`, `Urgency`, `Reason VARCHAR(500)`, `Status`, `ConvertedToPOId INT NULL` *(logical reference, no physical FK)*, `RequestedBy`, `RequestedAt`, `ReviewedBy`, `ReviewedAt`, `ReviewNotes VARCHAR(500)`, `RowVersion`, `CHK_Pur_RestockRequests_Qty`, `IX_Pur_RestockRequests_Status_RequestedAt`, `IX_Pur_RestockRequests_ProductId_Status`.
50. **`Pur_VendorReturns`** (`RowVersion`: **Yes**, `08_procurement_closed_loop.sql`): `Id PK`, `ReturnNumber UNIQUE`, `GoodsReceiptId FK -> Pur_GoodsReceipts(Id)`, `PurchaseOrderId FK -> Pur_PurchaseOrders(Id)`, `VendorId FK -> Pur_Vendors(Id)`, `ReturnDate`, `Reason`, `Notes`, `SettlementMode`, `SupplierCreditMemoRef`, `TotalGrossAmount`, `TotalExVatAmount`, `TotalVatAmount`, `AuthorizedBy`, `CreatedBy`, `CreatedAt`, `ModifiedBy`, `ModifiedAt`, `RowVersion`.
51. **`Pur_VendorReturnLines`** (`RowVersion`: **No**, `08_procurement_closed_loop.sql`): `Id PK`, `VendorReturnId FK -> Pur_VendorReturns(Id)`, `GoodsReceiptLineId FK -> Pur_GoodsReceiptLines(Id)`, `StockBatchId FK -> Inv_StockBatches(Id)`, `ProductId`, `ProductName`, `QuantityReturned`, `GrossUnitCost`, `ExVatUnitCost`, `VatClassification`, `GrossLineTotal`, `VatableSalesReversal`, `VatAmountReversal`, `GlInventoryCostReversal DECIMAL(18,4)`, `CreatedBy`, `CreatedAt`, `CHK_Pur_VendorReturnLines_Qty`.
*   **Additive `ALTER TABLE` Extensions (`06`–`09`):** `Pur_Vendors.{TaxIdNumber,PaymentTermsDays}`, `Pur_PurchaseOrders.{CancelledBy,CancelledAt,CancellationReason}`, `Pur_GoodsReceipts.{SupplierInvoiceNumber,SupplierDeliveryReceiptNumber}`, `Pur_GoodsReceiptLines.SupplierLotNumber`, `Pur_AccountsPayable.CreditApplied`, `Inv_StockBatches.{InitialGlCost,RemainingGlCost,SupplierLotNumber}`, `Inv_SaleCogs.GlCostDeducted`, `Pos_SalesTransactions.{ShiftId,PaymentIntentId}` (+ `UX_Pos_SalesTransactions_PaymentIntentId`), `Pos_CreditPayments.ShiftId`, `Pos_SalesReturns.{ShiftId,RefundPaymentMethod,GlCostRestored}`, and `Acc_VatReturns.ExternalFilingReference`.

---

### 3. Standard `+08:00` View Contracts ([`db/02_views.sql`](../../db/02_views.sql))

All three views use `CREATE OR REPLACE SQL SECURITY INVOKER VIEW` (so caller MariaDB grants govern base-table reads) and filter `p.IsDeleted = 0 AND p.IsActive = 1`. Unexpired batch inclusion evaluates `b.QuantityRemaining > 0 AND (b.ExpiryDate IS NULL OR b.ExpiryDate >= (TIMESTAMP(DATE(UTC_TIMESTAMP() + INTERVAL 8 HOUR)) - INTERVAL 8 HOUR))` using fixed `+08:00` interval math compatible with Windows XAMPP lacking `mysql.time_zone_name` tables.

Because MariaDB widens `SUM(...)` to `DECIMAL(32,0)`, every view casts aggregated quantities with `CAST(... AS SIGNED)` and exposes threshold comparison predicates (`<= p.MinimumThreshold`)—both returning **64-bit signed integers (`BIGINT` / `Int64`)** consumed under `<OptionStrict>On</OptionStrict>` via `MySqlReaderExtensions` (`GetInt64Safe` / `GetBooleanSafe`, [`vista_4app_architecture.md`](vista_4app_architecture.md) §7).

| View Name | Base Tables & Join Type | Projected Columns | Ordering / Grouping |
| :--- | :--- | :--- | :--- |
| **`v_CurrentStock`** | `Inv_Products p LEFT JOIN Inv_StockBatches b` | `ProductId`, `ProductName`, `MinimumThreshold`, `CurrentQuantity` (`SIGNED`), `IsBelowThreshold` (`<= p.MinimumThreshold`) | `GROUP BY p.Id, p.Name, p.MinimumThreshold` |
| **`v_ProductCatalog`** | `Inv_Products p LEFT JOIN Inv_StockBatches b` | `ProductId`, `ProductName`, `Sku`, `DefaultVatTreatment`, `RetailPrice`, `AvailableStock` (`SIGNED`), `IsLowStock` (`<= p.MinimumThreshold`) | `GROUP BY p.Id, p.Name, p.Sku, p.DefaultVatTreatment, p.RetailPrice, p.MinimumThreshold` |
| **`v_InventoryValuation`** | `Inv_StockBatches b INNER JOIN Inv_Products p` | `ProductId`, `ProductName`, `TotalQuantity` (`SIGNED`), `TotalValue` (`SUM(b.QuantityRemaining * b.UnitCost)`) | `GROUP BY b.ProductId, p.Name` |

Exact `CREATE OR REPLACE SQL SECURITY INVOKER VIEW` DDL definitions live in [`Detailed Implementation Plan`](#2-db02_viewssql-create--phase-2a).

---

### 4. Seventeen Immutability Triggers ([`db/03_triggers.sql`](../../db/03_triggers.sql), [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql), [`db/07_activity_logs.sql`](../../db/07_activity_logs.sql), [`db/08_procurement_closed_loop.sql`](../../db/08_procurement_closed_loop.sql))

[`db/03_triggers.sql`](../../db/03_triggers.sql) idempotently drops prior definitions (`DROP TRIGGER IF EXISTS`) and installs six unconditional `BEFORE UPDATE` and `BEFORE DELETE` BIR triggers, while `06_gl_and_shifts.sql` (`6`), `07_activity_logs.sql` (`2`), and `08_procurement_closed_loop.sql` (`3`) install the remaining `11` triggers (`17` total, all raising `SIGNAL SQLSTATE '45000'`):

| Trigger Name | Target Table | Timing & Event | Signal Behavior |
| :--- | :--- | :--- | :--- |
| `tr_acc_tamper_no_update` | `Acc_TamperAuditLog` | `BEFORE UPDATE` | `SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'tamper-audit-immutable'` |
| `tr_acc_tamper_no_delete` | `Acc_TamperAuditLog` | `BEFORE DELETE` | `SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'tamper-audit-immutable'` |
| `tr_pos_receipts_no_update` | `Pos_OfficialReceipts` | `BEFORE UPDATE` | `SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'BIR-official-receipt-immutable'` |
| `tr_pos_receipts_no_delete` | `Pos_OfficialReceipts` | `BEFORE DELETE` | `SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'BIR-official-receipt-immutable'` |
| `tr_pos_integrity_no_update` | `Pos_ReceiptIntegrity` | `BEFORE UPDATE` | `SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'BIR-receipt-integrity-immutable'` |
| `tr_pos_integrity_no_delete` | `Pos_ReceiptIntegrity` | `BEFORE DELETE` | `SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'BIR-receipt-integrity-immutable'` |
| `trg_Acc_JournalEntries_NoUpdate` / `_NoDelete` | `Acc_JournalEntries` | `BEFORE UPDATE` / `DELETE` | `SIGNAL SQLSTATE '45000'` (`GL journal entries are immutable...`) |
| `trg_Acc_JournalEntryLines_NoUpdate` / `_NoDelete` | `Acc_JournalEntryLines` | `BEFORE UPDATE` / `DELETE` | `SIGNAL SQLSTATE '45000'` (`GL journal lines are immutable...`) |
| `trg_Acc_ChartOfAccounts_ProtectSystem` / `_NoDelete` | `Acc_ChartOfAccounts` | `BEFORE UPDATE` / `DELETE` | `SIGNAL SQLSTATE '45000'` (protects `IsSystem = 1` structural cols & blocks deletes) |
| `trg_Sys_ActivityLogs_NoUpdate` / `_NoDelete` | `Sys_ActivityLogs` | `BEFORE UPDATE` / `DELETE` | `SIGNAL SQLSTATE '45000'` (`Sys_ActivityLogs is append-only...`) |
| `trg_Pur_VendorReturns_NoDelete` | `Pur_VendorReturns` | `BEFORE DELETE` | `SIGNAL SQLSTATE '45000'` (`Pur_VendorReturns is immutable; DELETE is prohibited.`) |
| `trg_Pur_VendorReturnLines_NoUpdate` / `_NoDelete` | `Pur_VendorReturnLines` | `BEFORE UPDATE` / `DELETE` | `SIGNAL SQLSTATE '45000'` (`Pur_VendorReturnLines is append-only...`) |

Exact `CREATE TRIGGER` statements live in [`Detailed Implementation Plan`](#3-db03_triggerssql-create--phase-2a).

---

### 5. Idempotent Seed & Bootstrap Contract ([`db/04_seed.sql`](../../db/04_seed.sql))

[`db/04_seed.sql`](../../db/04_seed.sql) runs idempotently (`INSERT IGNORE` on primary/unique keys, no `USE <db>;`), setting `CreatedBy = 'System'` (on all tables defining `CreatedBy`), `ModifiedBy = 'System'` / `ModifiedAt = UTC_TIMESTAMP(6)` (on `Sys_RolePermissions`), and `CreatedAt = UTC_TIMESTAMP(6)` throughout. Complete seed row specifications live in [`Detailed Implementation Plan`](#4-db04_seedsql-create--phase-2a).

#### 5.1 Reference Master Data

*   **`Inv_ProductCategories` (`4` rows):** `Fertilizers` (`1`), `Pesticides/Chemicals` (`2`), `Seeds` (`3`), `Animal Feeds` (`4`).
*   **`Pur_Vendors` (`3` rows):** `AgriChem Supplies` (`1`), `FarmFresh Seeds Corp.` (`2`), `Golden Feeds Trading` (`3`).
*   **`Inv_Products` (`20` rows):** Agricultural input SKUs `FERT-001`–`FERT-005`, `PEST-001`–`PEST-005`, `SEED-001`–`SEED-005`, and `FEED-001`–`FEED-005`, assigning `DefaultVatTreatment = 0` (`Vatable`) for Categories `1–2` and `1` (`Exempt`) for Categories `3–4` per Philippine NIRC Sec. 106/109.
*   **`Pos_CreditAccounts` (`3` rows):** `Juan Dela Cruz`, `Maria Santos`, and `Pedro Reyes`, all seeded with `0.0000` opening balances and `IsBlocked = 0` so production `vista_central` launches with `₱0.00` AR (any overdue *utang* scenarios are created inside test setup).
*   **`Pos_VatConfiguration` (singleton `Id = 1`):** Non-VAT registered default (`IsVatRegistered = 0`, `VatRate = 0.1200`, `NonVatPercentageTaxRate = 0.0300`, `EffectiveFrom = '2026-01-01 00:00:00.000000'`, `BusinessName = 'Villon Farm Supply'`).

#### 5.2 Pre-Seeded Fiscal Sequence & Financial Period Anchors

*   **`Pos_ReceiptSequence` (singleton `Id = 1`):** Seeds `(Id = 1, FiscalYear = 2026, NextValue = 1, LastIntegrityHash = REPEAT('0', 64))` so checkout locks `WHERE Id = 1 FOR UPDATE` directly and carries `LastIntegrityHash` across fiscal years atomically without separate rollover rows.
*   **`Pos_TransactionSequences` (`2026`–`2027`, `POS-01`–`POS-04`):** Pre-seeds `8` rows covering the `1–4` register envelope (`NextValue = 1`), owned by `VISTA.PointOfSale` (which handles post-`2027` rollovers via `INSERT IGNORE` on miss).
*   **`Pur_OrderSequences` (`2026`–`2027`):** Pre-seeds `'PO-2026'`, `'GR-2026'`, `'PO-2027'`, `'GR-2027'` (`NextValue = 1`), owned by `VISTA.Procurement`.
*   **`Acc_FinancialPeriods` (`60` Monthly Rows, `2026-01`–`2030-12`):** Seeds `PeriodType = 'Monthly'`, `IsClosed = 0` aligned to `Asia/Manila` (`UTC+8`) month bounds converted to UTC (`StartDate = '<YYYY-MM-01> minus 8h'`, `EndDate = nextMonthMinus8h`), managed solely by `VISTA.Accounting`.

#### 5.3 Argon2id User Accounts (`Sys_UserAccounts`, `7` Rows) & RBAC Permission Seeds (`Sys_Permissions`, `Sys_RolePermissions`)

*   Seeds `7` baseline role accounts: `manager` (`1`), `owner` (`2`), `superadmin` (`3`, **`IsActive = 1`** so initial `SuperAdmin` setup can sign in, rotate password, and manage users/permissions), `p_clerk` (`4`), `inv_clerk` (`5`), `cashier` (`6`), and `accountant` (`7`).
*   Each row embeds a static PHC Argon2id hash string for bootstrap password `'Vista2026!'` generated during Phase 2A authoring using `Argon2PasswordHasher` ([`vista_4app_architecture.md`](vista_4app_architecture.md) §5.2; `19,456 KiB`, `t = 2`, `p = 1`, `7` distinct 16-byte random salts, `32`-byte hash) so deployment operators need no separate runtime CLI hasher.
*   Active seeded accounts set `LastPasswordChangeAt = NULL`, forcing password rotation via `LoginForm` (`ChangePasswordAsync` in `AuthenticationService`, [`vista_4app_architecture.md`](vista_4app_architecture.md) §5.2) before operational use.
*   Seeds `34` `Sys_Permissions` rows (`28` in `04_seed.sql` + `6` in `06_gl_and_shifts.sql`: `PUR_*` `8`, `INV_*` `6`, `POS_*` `8`, `ACC_*` `10`, `SYS_*` `2`) and `91` default `Sys_RolePermissions` grants across `7` roles (`Manager=31`, `Owner=5`, `SuperAdmin=33`, `ProcurementClerk=4`, `InventoryClerk=4`, `Cashier=4`, `Accountant=10`, the tenth being `POS_VAT_CONFIG` seeded by [`db/07_activity_logs.sql`](../../db/07_activity_logs.sql)).

#### 5.4 Per-Script Migration Registration (`__SchemaMigrations`)

*   Each SQL script (`01_schema.sql` through `09_cross_module_hardening.sql`) finishes by executing `INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt) VALUES ('<script>.sql', UTC_TIMESTAMP(6));` for itself—guaranteeing that skipped or failed view/trigger scripts never silently mark themselves applied.

---

### 6. Four Unqualified-Table MariaDB Accounts ([`db/05_grants.sql`](../../db/05_grants.sql))

[`db/05_grants.sql`](../../db/05_grants.sql) enforces least-privilege access across [`vista_4app_architecture.md`](vista_4app_architecture.md) §5.3 using **unqualified table/view names (`ON TableName`)** bound dynamically to whichever catalog receives the script:

*   **Unreplaced-Token Guard & Anonymous Cleanup:** A top-of-script `BEGIN NOT ATOMIC ... SIGNAL SQLSTATE '45000'` block verifies `'__VISTA_PUR_USER__'`, `'__VISTA_INV_USER__'`, `'__VISTA_POS_USER__'`, `'__VISTA_ACC_USER__'`, and `'__VISTA_*_PWD__'` were substituted before `DROP USER IF EXISTS ''@'localhost', ''@'127.0.0.1';`, `CREATE USER IF NOT EXISTS`, and `ALTER USER ... IDENTIFIED BY`.
*   **Privilege Boundaries vs. System Hub:**
    *   **`vista_pur` (`vista_test_pur` on `vista_test`):** Full `Pur_*` operational DML (`Pur_GoodsReceipts`/`Lines` and `Pur_VendorReturnLines` `SELECT, INSERT`-only; `Pur_PurchaseOrderLines` includes `DELETE` for `Draft` line removal; `Pur_AccountsPayablePayments` `SELECT, INSERT`; `Pur_RestockRequests` `SELECT, UPDATE`; `Pur_VendorReturns` `SELECT, INSERT, UPDATE`), `SELECT, UPDATE` on `Inv_Products`, `Inv_StockBatches` (expanded from `05_grants.sql`'s `SELECT, INSERT` by [`db/08_procurement_closed_loop.sql`](../../db/08_procurement_closed_loop.sql)), and `Inv_StockAlertConfigs`, `SELECT, INSERT` on `Inv_StockMovements`/`Inv_ProductPriceHistory`, `INSERT` on `Sys_ActivityLogs`, `SELECT, INSERT, UPDATE` on `Acc_JournalSequences`, `SELECT, INSERT` on `Acc_JournalEntries`/`Lines`, and `SELECT` on `Inv_ProductCategories`, `Pos_VatConfiguration`, `Pos_SalesTransactions`, `Pos_SalesTransactionLines`, `Pos_SalesReturns`, `Acc_ChartOfAccounts`, `v_CurrentStock`, `Sys_Permissions`, `Sys_RolePermissions`, `__SchemaMigrations`, and **`Acc_FinancialPeriods` / `Acc_VatReturns`**.
    *   **`vista_inv` (`vista_test_inv` on `vista_test`):** `Inv_*` operational DML (`Inv_ShrinkageRecords`, `Inv_StockAuditRecords`, `Inv_StockMovements`, `Inv_ProductPriceHistory` `SELECT, INSERT`-only), `SELECT, INSERT, UPDATE` on `Pur_RestockRequests` ([`db/08_procurement_closed_loop.sql`](../../db/08_procurement_closed_loop.sql)), `SELECT, INSERT` on `Acc_ExpenseRecords` and `Acc_JournalEntries`/`Lines`, `SELECT, INSERT, UPDATE` on `Acc_JournalSequences`, `INSERT` on `Sys_ActivityLogs`, `SELECT` on `Inv_SaleCogs`, `Pos_SalesTransactions`, `Pos_SalesTransactionLines`, `Pos_SalesReturns`, `Pos_VatConfiguration`, `Acc_ChartOfAccounts`, `Acc_FinancialPeriods`, all `3` views, `Sys_Permissions`, `Sys_RolePermissions`, and `__SchemaMigrations`.
    *   **`vista_pos` (`vista_test_pos` on `vista_test`):** `Pos_*` checkout/return/void DML (`Pos_SalesTransactionLines`, `Pos_CreditPayments`, `Pos_SalesReturns`, `Pos_OfficialReceipts`, `Pos_ReceiptIntegrity` `SELECT, INSERT`-only; `Pos_CashierShifts` and `Pos_PaymentIntents` `SELECT, INSERT, UPDATE`; `Pos_VatConfiguration` and singleton `Pos_ReceiptSequence` `SELECT, UPDATE` only), **`SELECT, UPDATE` on `Inv_StockBatches`** (no `INSERT`), `SELECT, INSERT, UPDATE` on `Acc_JournalSequences`, `SELECT, INSERT` on `Inv_StockMovements`, `Inv_SaleCogs`, `Acc_RevenueRecords`, `Acc_TamperAuditLog`, `Acc_JournalEntries`/`Lines`, `INSERT` on `Sys_ActivityLogs`, and `SELECT` on `Inv_Products`, `Inv_ProductCategories`, `Acc_ChartOfAccounts`, `Acc_FinancialPeriods`, `Acc_VatReturns`, `v_ProductCatalog`, `Sys_Permissions`, `Sys_RolePermissions`, `__SchemaMigrations`.
    *   **`vista_acc` (`vista_test_acc` on `vista_test`):** `SELECT` across all `Pur_*` (incl. `Pur_RestockRequests`, `Pur_VendorReturns`, `Pur_VendorReturnLines`), `Inv_*`, `Pos_*`, `Acc_*`, `v_*` (`SELECT, SHOW VIEW`), `Sys_Permissions`, and `__SchemaMigrations`; `SELECT, INSERT, UPDATE` on `Acc_ChartOfAccounts`, `Acc_JournalSequences`, `Acc_FinancialPeriods`, `Acc_VatReturns`, `Sys_RolePermissions`, and `Sys_UserAccounts` (Option A: `SuperAdmin` user/permission management hosted in `VISTA.Accounting` only); `SELECT, INSERT, UPDATE, DELETE` on `Acc_VatReturnLines` (draft updates); `SELECT, INSERT` on `Acc_JournalEntries`/`Lines`, `Acc_ExpenseRecords`, `Acc_TamperAuditLog`, and `Sys_ActivityLogs`; and `SELECT, UPDATE` on `Pos_VatConfiguration` (granted directly in [`db/05_grants.sql`](../../db/05_grants.sql) and idempotently in [`db/07_activity_logs.sql`](../../db/07_activity_logs.sql), alongside `SHOW VIEW`).
    *   **Shared Auth Columns (`vista_pur`, `vista_inv`, `vista_pos`):** `SELECT` plus column-scoped `UPDATE (PasswordHash, FailedLoginAttempts, LockedUntil, LastPasswordChangeAt, ModifiedAt, RowVersion)` on `Sys_UserAccounts` (`Role` and `IsActive` excluded).
*   **LAN TLS Cutover:** On LAN servers with TLS certificates active in `my.ini`, operators also run `ALTER USER 'vista_<app>'@'%' REQUIRE SSL;` for all four accounts alongside `SslMode=Required` in `appsettings.json`. Exact `GRANT` SQL statements live in [`Detailed Implementation Plan`](#5-db05_grantssql-create--phase-2a).

---

### 7. XAMPP MariaDB Server Tuning & Hardening Baseline ([`db/my.vista.cnf`](../../db/my.vista.cnf) / `my.ini`)

XAMPP MariaDB `10.4.32` defaults (`16M` buffer pool, `151` max connections, `1M` packet size, `50s` lock wait, permissive `sql_mode`, commented `# bind-address`) risk client lock-wait timeouts or data truncation. Merge the `[mysqld]` directives in [`db/my.vista.cnf`](../../db/my.vista.cnf) ([`Detailed Implementation Plan`](#6-dbmyvistacnf-create--phase-2a)) into XAMPP `C:/xampp/mysql/bin/my.ini` and restart MariaDB:

| Parameter | Default XAMPP Value | VISTA Setting | Engineering Rationale |
| :--- | :--- | :--- | :--- |
| **`bind-address`** | Commented (`# bind-address="127.0.0.1"`) | `0.0.0.0` (or static LAN NIC IP) | Explicitly ensures remote WinForms registers connect reliably over LAN. |
| **`max_connections`** | `151` | `300` | Accommodates 4 apps (`MaximumPoolSize = 25` each) across 1–4 counters + back office + heartbeats. |
| **`innodb_buffer_pool_size`** | `16M` | `512M` (1–2G if `>= 8GB` RAM host) | Retains frequently queried `Inv_StockBatches` and covering index pages in memory. |
| **`innodb_lock_wait_timeout`** | `50` | `5` | Below client `DefaultCommandTimeout = 10` so InnoDB raises `Error 1205` to [`DeadlockRetryHelper`](vista_4app_architecture.md) instead of dropping TCP commands. |
| **`max_allowed_packet`** | `1M` | `16M` | Prevents large multi-line seed batches or oversized `CanonicalPayload` receipts from exceeding MariaDB's `1M` default packet cap. |
| **`sql_mode`** | Varies by XAMPP build | `STRICT_TRANS_TABLES,ERROR_FOR_DIVISION_BY_ZERO,NO_AUTO_CREATE_USER,NO_ENGINE_SUBSTITUTION` | Prevents silent string/decimal truncation and implicit invalid defaults on `NOT NULL` inserts. |
| **`default_time_zone`** | `SYSTEM` | `'+00:00'` | Aligns with [`DbConnectionFactory`](vista_4app_architecture.md) `SET time_zone = '+00:00';` baseline. |
| **`innodb_flush_log_at_trx_commit` / `sync_binlog`** | `1` / `0` (XAMPP default) | `1` / default (`0`) | Preserves ACID redo durability (`= 1`) while retaining default `sync_binlog` to avoid extra per-commit disk `fsync` latency on local desktop storage. |
| **`server-id` / `log_bin` / `expire_logs_days`** | Unset / Off | Commented optional (`1` / `mysql-bin` / `7` days + `log_bin_trust_function_creators = 1`) | Disabled by default for local XAMPP dev/test to avoid silent binlog disk bloat; uncomment in production for off-host PITR (`10.4.32` & `11.4.x` compatible). |
| **`ssl-ca` / `cert` / `key`** | Unset | PEM cert paths (commented until generated) | Must be uncommented on LAN servers with `SslMode=Required` in `appsettings.json` and `REQUIRE SSL` grants (commented only for local dev/test without TLS certs using `SslMode=Preferred`). |

---

### 8. Parameterized Provisioning & Server Config Setup ([`scripts/provision_db.ps1`](../../scripts/provision_db.ps1))

*   **Manual Host Config Prerequisite:** Before running [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) or `scripts/test_all.ps1 -IncludeCuj`, operators must merge [`db/my.vista.cnf`](../../db/my.vista.cnf) into `C:/xampp/mysql/bin/my.ini` (uncommenting `ssl-*` and optional `log_bin` directives on production LAN cutover) and restart MariaDB.
*   **Credential & Coexistence Policy:**
    *   [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) sets `$OutputEncoding = [System.Text.UTF8Encoding]::new($false)` (preventing Windows PowerShell 5.1 US-ASCII pipe corruption), accepts `-CredentialMap` (`vista_pur`, `vista_inv`, `vista_pos`, `vista_acc`), and substitutes `'__VISTA_*_USER__'` and `'__VISTA_*_PWD__'` tokens in memory using `.Replace()` (never `-replace`, so passwords containing `$` are preserved) without modifying tracked SQL files on disk.
    *   When targeting `vista_central` (or any target other than `vista_test`), `provision_db.ps1` binds `vista_pur`/`vista_inv`/`vista_pos`/`vista_acc` and rejects missing, empty, `__VISTA_*`, or `CHANGE_ME` credentials before executing SQL.
    *   When `-Database vista_test` is passed, `provision_db.ps1` binds **`vista_test_pur`**, **`vista_test_inv`**, **`vista_test_pos`**, and **`vista_test_acc`** so `vista_test` and `vista_central` coexist cleanly on a single XAMPP MariaDB host with zero password overwrites or cross-catalog privilege bleed.
*   **Automated Execution & Demo Seeding:** [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) executes `01_schema.sql` through `05_grants.sql` followed by [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql)–[`db/09_cross_module_hardening.sql`](../../db/09_cross_module_hardening.sql) (`__VISTA_*_USER__` substitution in `05`–`08`; `-PostRestore` / `-ViewsAndTriggersOnly` re-apply views/triggers/grants against a restored database), and [`scripts/seed_defense_demo.ps1`](../../scripts/seed_defense_demo.ps1) provides an optional defense-demo overlay (`VAT` or `-NonVat`, opt-in `-SkipPasswordRotation`) without altering [`db/04_seed.sql`](../../db/04_seed.sql).

---

## Alternatives Considered

### Alternative A: Retaining Legacy `RowVersion TIMESTAMP(6)` Tokens With `GREATEST` Expressions

*   **Pros:** Reuses `TIMESTAMP(6)` columns verbatim from the legacy EF Core DDL.
*   **Cons:** Under `MySqlConnector` with `UseAffectedRows=True`, sequential updates inside one microsecond tick on Windows XAMPP return `RowsAffected = 0` and trigger false `ConcurrencyConflictException` errors unless wrapped in `GREATEST(UTC_TIMESTAMP(6), ...)` SQL workarounds, and `TIMESTAMP` hits MariaDB `10.4` `2038-01-19` limits.
*   **Reason for Rejection:** `BIGINT UNSIGNED NOT NULL DEFAULT 1` with explicit `SET RowVersion = RowVersion + 1` is deterministic, immune to clock resolution, and removes `2038` overflow risk across all `22` mutable tables.

### Alternative B: Using `CONVERT_TZ(..., 'UTC', 'Asia/Manila')` Inside Views

*   **Pros:** Concise timezone syntax where tzinfo tables are installed.
*   **Cons:** Default Windows XAMPP MariaDB ships with empty `mysql.time_zone_name` tables, causing `CONVERT_TZ` to return `NULL` silently and corrupt view expiry filters.
*   **Reason for Rejection:** Fixed `+08:00` interval arithmetic requires no timezone tables and works identically across XAMPP `10.4.32` and `11.4.x`.

### Alternative C: Hardcoding `USE vista_central;` and Qualified Grants (`vista_central.Table`)

*   **Pros:** Sets explicit default schema during standalone admin runs.
*   **Cons:** Raises `Error 1049` (`Unknown database`) when provisioning isolated `vista_test` or alternate catalog names.
*   **Reason for Rejection:** Omitting `USE <db>;` and granting on unqualified `TableName` identifiers allows identical script deployment into `vista_central` and `vista_test`.

### Alternative D: Keeping `Pos_ArchivalSession` and a Conditional `tr_pos_receipts_no_delete` Trigger

*   **Pros:** Preserves database-level archival deletions after 10-year retention windows.
*   **Cons:** Exposes a raw-SQL deletion bypass whenever an attacker or bug inserts `'archival_in_progress'` into `Pos_ArchivalSession`, weakening BIR receipt immutability.
*   **Reason for Rejection:** Enforce `17` `BEFORE UPDATE`/`BEFORE DELETE` triggers (`6` unconditional BIR + `5` unconditional GL/CoA + `1` conditional system-CoA protection trigger + `2` `Sys_ActivityLogs` append-only triggers + `3` `Pur_VendorReturns`/`Lines` triggers raising `SIGNAL SQLSTATE '45000'`) and keep receipt archival deferred.

### Alternative E: Adding a 7th `Acc_VatReturnLines` Immutability Trigger

*   **Pros:** Blocks raw-SQL modification of VAT return lines at the engine level.
*   **Cons:** Expands beyond the `6`-trigger BIR scope while `VatReportingService` requires updating/replacing `Draft` and `Generated` (`FilingStatus < 2`) lines prior to filing.
*   **Reason for Rejection:** Enforce `FilingStatus < 2` checks inside `VatReportingService` (`VISTA.Accounting`).

### Alternative F: Splitting `Sys_UserAccounts` + `SQL SECURITY DEFINER` Procs or Vertical Table Splits

*   **Pros:** Scopes `PasswordHash` writes to one user row via stored procedure or isolates mutable `RetailPrice` / `IsVoided` fields from table-level `UPDATE` grants.
*   **Cons:** `SQL SECURITY DEFINER` routines fail XAMPP restores when the restoring user lacks `SET USER`/`SUPER` privileges or the definer account is absent (violating [`vista_4app_architecture.md`](vista_4app_architecture.md) Non-Goals); per-workstation DPAPI run-as identities add OS provisioning overhead without stopping physical-access process inspection; and vertical splits (`Inv_ProductPricing`, `Pos_TransactionVoids`) add joins across read/write paths.
*   **Reason for Rejection:** Keep the `51`-table zero-stored-procedure topology, restrict `Sys_UserAccounts` updates on `vista_pur`/`vista_inv`/`vista_pos` to credential/lockout columns (`Role`/`IsActive` excluded; full `Sys_UserAccounts` + `Sys_RolePermissions` administration hosted solely by `vista_acc`), document DB grants accurately as a cross-module bug-containment boundary, and enforce OS standard-user/kiosk lockdown on terminals.

---

## Non-Functional Requirements

*   **Script Idempotency & Re-Run Safety:** `01_schema.sql` (`CREATE TABLE IF NOT EXISTS`), `02_views.sql` (`CREATE OR REPLACE`), `03_triggers.sql` (`DROP TRIGGER IF EXISTS` + `CREATE TRIGGER`), `04_seed.sql` (`INSERT IGNORE`), and `05_grants.sql` (`CREATE USER IF NOT EXISTS` + `ALTER USER` + additive `GRANT`) execute repeatedly against an active database without dropping production rows.
*   **Performance, Concurrency & Storage Targets:**
    *   Designed for **1–4 concurrent LAN POS registers** serializing receipt numbers on singleton `Pos_ReceiptSequence (Id = 1)` plus back-office workstations (`max_connections = 300`, `innodb_buffer_pool_size = 512M`, `innodb_lock_wait_timeout = 5 < DefaultCommandTimeout = 10`, covering index `IX_Inv_StockBatches_Product_Rem_Exp_Cost`).
    *   Design budget assumes ~`10–30 ms` InnoDB commit latency per checkout across 1–4 counters and ~`100–300 MB/year` append-only growth at `300–500` receipts/day assuming ~`1–2 KB` average `CanonicalPayload` size (remaining within standard local disk capacity and off-host `mysqldump` windows; post-10-year archival remains deferred).
*   **Backup & Point-in-Time Recovery:** Daily scheduled off-host `mysqldump --single-transaction --triggers` paired with optional production `mysql-bin` binary logs (`binlog_format = ROW`, `expire_logs_days = 7`, commented out by default for local XAMPP dev/test) protects `vista_central` against single-host XAMPP disk failure.
*   **Credential & Isolation Hygiene:** Never commit non-placeholder `vista_*` DB passwords or live `appsettings.json` credentials; [`db/05_grants.sql`](../../db/05_grants.sql) guards `'__VISTA_*_USER__'` / `'__VISTA_*_PWD__'` placeholders at runtime, [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) blocks missing/placeholder passwords on `vista_central` and binds isolated `vista_test_*` accounts on `vista_test` (allowing `vista_central` and `vista_test` to coexist on one XAMPP host), and `LoginForm` enforces password rotation (`LastPasswordChangeAt = NULL`) on active accounts prior to cutover.

---

## Risks & Mitigations

| Risk | Impact | Mitigation Strategy |
| :--- | :--- | :--- |
| **`binlog_expire_logs_seconds` or Uncreated TLS PEMs Crash XAMPP / Allow Plaintext** | MariaDB `10.4.32` refuses to boot `mysqld` if unsupported `my.ini` keys or missing cert paths are active; forgotten TLS allows `SslMode=Preferred` plaintext fallback on LAN. | Comment out `server-id = 1`, `log_bin`, `expire_logs_days = 7` (`10.4.32` & `11.4.x` compatible, with `log_bin_trust_function_creators = 1` note) and `ssl-ca`/`cert`/`key` in [`db/my.vista.cnf`](../../db/my.vista.cnf) for local XAMPP; uncomment `log_bin` in production and require `SslMode=Required` + `ALTER USER ... REQUIRE SSL` once PEM certs exist in `C:/xampp/mysql/certs/`. |
| **XAMPP Anonymous User or Shared-Host `vista_test` Bleed** | Connecting from `localhost` can authenticate as `''@'localhost'`; sharing `'vista_*'@'%'` usernames across `vista_central` and `vista_test` overwrites passwords and bleeds grants. | Execute `DROP USER IF EXISTS ''@'localhost', ''@'127.0.0.1';` in `05_grants.sql`, connect via TCP (`127.0.0.1`), parameterize `__VISTA_*_USER__` so `vista_test` binds `vista_test_{pur,inv,pos,acc}` while `vista_central` binds `vista_{pur,inv,pos,acc}`, and issue explicit `REVOKE` statements when tightening grants. |
| **Multi-Year Period / Sequence Rollover & Hash-Chain Continuity** | Unseeded future months cause `Acc_FinancialPeriods` `LOCK IN SHARE MODE` misses; separate per-year receipt heads risk hash-chain forks on Jan 1. | Pre-seed `60` monthly `Acc_FinancialPeriods` (`2026–2030`) managed by `VISTA.Accounting`; keep singleton `Pos_ReceiptSequence (Id = 1)` resetting `NextValue` atomically on year advance while preserving `LastIntegrityHash`; pre-seed `2026–2027` in `Pur_OrderSequences` / `Pos_TransactionSequences` with owning-app `INSERT IGNORE` fallback thereafter. |
| **Table-Level `UPDATE` Grants & Soft-Delete `Error 1062` (`duplicate unique key`)** | Local workstation operators can read `appsettings.json` (`Error 1062` also blocks re-entering soft-deleted natural keys). | Document the 4 DB accounts and column-scoped `Sys_UserAccounts` grants (`vista_pur`/`vista_inv`/`vista_pos`) as a cross-module bug-containment boundary (not local-operator isolation); restrict terminals via OS standard-user/kiosk lockdown without interactive MySQL clients; enforce active-key uniqueness via virtual generated columns; and retain [`SessionWriteGuard`](vista_4app_architecture.md) (shared role write guard), `Acc_TamperAuditLog`, and the 6 BIR triggers. |
| **Unreplaced `'__VISTA_*_PWD__'` or Unrotated `Sys_UserAccounts` Passwords** | Unsubstituted DB placeholders or default `'Vista2026!'` accounts expose unauthorized access. | [`db/05_grants.sql`](../../db/05_grants.sql) aborts immediately via `SIGNAL SQLSTATE '45000'` if `'__VISTA_*_USER__'` or `'__VISTA_*_PWD__'` tokens remain, [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) rejects missing/placeholder passwords on `vista_central`, and `04_seed.sql` seeds active accounts (including `superadmin`) with `LastPasswordChangeAt = NULL` for mandatory `LoginForm` rotation. |

--------------------------------------------------------------------------------

## Detailed Implementation Plan

This section specifies the Phase 2 database artifacts, provisioning script, test-runner integration, and CUJ verification suites. Phase 1 application scaffolds (`shared-primitives/`, `.slnx`/`.vbproj` files, [`scripts/build_all.ps1`](../../scripts/build_all.ps1), [`scripts/test_all.ps1`](../../scripts/test_all.ps1)) under [`vista_4app_architecture.md`](vista_4app_architecture.md) are prerequisites; Phase 1 also updates [`GEMINI.md`](../../GEMINI.md), [`docs/README.md`](../README.md), and [`SITEMAP.md`](SITEMAP.md) (the design discovery registry) to retire the prior SQLite specification.

### Phasing Checkpoints

*   **Phase 2A (Database DDL, Server Config & Provisioning):** Create [`db/01_schema.sql`](../../db/01_schema.sql)–[`db/05_grants.sql`](../../db/05_grants.sql), [`db/my.vista.cnf`](../../db/my.vista.cnf), and [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1). Verified after merging [`db/my.vista.cnf`](../../db/my.vista.cnf) into `my.ini` (and restarting MariaDB) by running [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) cleanly and idempotently (`CUJ 1`).
*   **Phase 2B (Test Runner Plumbing & Module CUJ Contract Suites):** Update [`scripts/test_all.ps1`](../../scripts/test_all.ps1) and create the 4 module `*DbContractTests.vb` suites (`<Trait("Category", "CUJ")>`). Verified by running `scripts/test_all.ps1 -IncludeCuj` against `vista_test` (`CUJ 2`, `CUJ 3`, and `INFORMATION_SCHEMA` contract assertions).

### Target Files to Create and Modify

#### 1. [`db/01_schema.sql`](../../db/01_schema.sql) (`Create` — Phase 2A)
*   **Scope:** Standalone MariaDB `40`-table DDL script (no `USE <db>;`, `ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci`).
*   **Schema Rules:**
    *   Create all `40` tables per `§2` (`11` `Pur_*`, `9` `Inv_*`, `10` `Pos_*`, `6` `Acc_*`, `Sys_UserAccounts`, `Sys_Permissions`, `Sys_RolePermissions`, `__SchemaMigrations`), setting `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1` on the `18` mutable tables (`§1`).
    *   Include virtual generated active-key columns + `UNIQUE KEY`s on `Pur_Vendors` (`ActiveName`), `Pur_VendorProducts` (`ActiveVendorId`, `ActiveProductId`), `Inv_ProductCategories` (`ActiveName`), and `Inv_Products` (`ActiveSku`).
    *   Include `Pos_ReceiptSequence` as singleton `Id INT PRIMARY KEY` with `CONSTRAINT CHK_Pos_ReceiptSequence_Singleton CHECK (Id = 1)` and `LastIntegrityHash CHAR(64) NOT NULL`.
    *   Include `CONSTRAINT CHK_Inv_StockBatches_QtyNonNegative CHECK (QuantityRemaining >= 0)`, `CONSTRAINT CHK_Pos_CreditAccounts_BalanceNonNegative CHECK (CurrentBalance >= 0)`, `CONSTRAINT CHK_Pos_VatConfiguration_Singleton CHECK (Id = 1)`, `CONSTRAINT CHK_Acc_ExpenseRecords_Category CHECK (Category IN ('Shrinkage', 'Operating'))`, and `UNIQUE KEY UX_Pos_ReceiptIntegrity_PreviousHash (PreviousHash)`.
    *   Include all `26` `ON DELETE RESTRICT` foreign keys (`1` cross-prefix `FK_Acc_RevenueRecords_ProductId` + `25` intra-prefix including `FK_Sys_RolePermissions_PermissionId`) with secondary indexes and covering/paging indexes (`IX_Inv_StockBatches_Product_Rem_Exp_Cost`, `IX_Pur_GoodsReceipts_ReceivedDate`, `IX_Pos_SalesReturns_ReturnDate`).
    *   Omit `Pos_OfficialReceiptArchive`, `Pos_ReceiptIntegrityArchive`, `Pos_ArchivalSession`, `Acc_FinancialSnapshots`, dead columns from `Goals`, `ModifiedBy`/`ModifiedAt` on the `4` append-only tables (`Inv_ShrinkageRecords`, `Inv_StockAuditRecords`, `Acc_ExpenseRecords`, `Acc_RevenueRecords`), `Pos_SalesTransactions.CustomerId`, `Pos_OfficialReceipts.Items`, and `__SchemaMigrations.Sha256`.
    *   Append `INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt) VALUES ('01_schema.sql', UTC_TIMESTAMP(6));` at the end of the file.

#### 2. [`db/02_views.sql`](../../db/02_views.sql) (`Create` — Phase 2A)
*   **Scope:** Standard `SQL SECURITY INVOKER` view DDL and self-registration in `__SchemaMigrations`.
*   **Exact SQL Content:**

```sql
CREATE OR REPLACE SQL SECURITY INVOKER VIEW v_CurrentStock AS
SELECT
    p.Id AS ProductId,
    p.Name AS ProductName,
    p.MinimumThreshold,
    CAST(COALESCE(SUM(b.QuantityRemaining), 0) AS SIGNED) AS CurrentQuantity,
    (COALESCE(SUM(b.QuantityRemaining), 0) <= p.MinimumThreshold) AS IsBelowThreshold
FROM Inv_Products p
LEFT JOIN Inv_StockBatches b
    ON p.Id = b.ProductId
    AND b.QuantityRemaining > 0
    AND (b.ExpiryDate IS NULL OR b.ExpiryDate >= (TIMESTAMP(DATE(UTC_TIMESTAMP() + INTERVAL 8 HOUR)) - INTERVAL 8 HOUR))
WHERE p.IsDeleted = 0 AND p.IsActive = 1
GROUP BY p.Id, p.Name, p.MinimumThreshold;

CREATE OR REPLACE SQL SECURITY INVOKER VIEW v_ProductCatalog AS
SELECT
    p.Id AS ProductId,
    p.Name AS ProductName,
    p.Sku,
    p.DefaultVatTreatment,
    p.RetailPrice,
    CAST(COALESCE(SUM(b.QuantityRemaining), 0) AS SIGNED) AS AvailableStock,
    (COALESCE(SUM(b.QuantityRemaining), 0) <= p.MinimumThreshold) AS IsLowStock
FROM Inv_Products p
LEFT JOIN Inv_StockBatches b
    ON p.Id = b.ProductId
    AND b.QuantityRemaining > 0
    AND (b.ExpiryDate IS NULL OR b.ExpiryDate >= (TIMESTAMP(DATE(UTC_TIMESTAMP() + INTERVAL 8 HOUR)) - INTERVAL 8 HOUR))
WHERE p.IsDeleted = 0 AND p.IsActive = 1
GROUP BY p.Id, p.Name, p.Sku, p.DefaultVatTreatment, p.RetailPrice, p.MinimumThreshold;

CREATE OR REPLACE SQL SECURITY INVOKER VIEW v_InventoryValuation AS
SELECT
    b.ProductId,
    p.Name AS ProductName,
    CAST(SUM(b.QuantityRemaining) AS SIGNED) AS TotalQuantity,
    SUM(b.QuantityRemaining * b.UnitCost) AS TotalValue
FROM Inv_StockBatches b
JOIN Inv_Products p ON b.ProductId = p.Id
WHERE p.IsDeleted = 0 AND p.IsActive = 1
    AND b.QuantityRemaining > 0
    AND (b.ExpiryDate IS NULL OR b.ExpiryDate >= (TIMESTAMP(DATE(UTC_TIMESTAMP() + INTERVAL 8 HOUR)) - INTERVAL 8 HOUR))
GROUP BY b.ProductId, p.Name;

INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt)
VALUES ('02_views.sql', UTC_TIMESTAMP(6));
```

#### 3. [`db/03_triggers.sql`](../../db/03_triggers.sql) (`Create` — Phase 2A)
*   **Scope:** Standalone BIR immutability trigger script installing only the `6` unconditional `BEFORE UPDATE`/`BEFORE DELETE` triggers plus `__SchemaMigrations` self-registration.
*   **Exact SQL Content:**

```sql
DELIMITER $$

DROP TRIGGER IF EXISTS tr_acc_tamper_no_update$$
CREATE TRIGGER tr_acc_tamper_no_update
BEFORE UPDATE ON Acc_TamperAuditLog
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'tamper-audit-immutable';
END$$

DROP TRIGGER IF EXISTS tr_acc_tamper_no_delete$$
CREATE TRIGGER tr_acc_tamper_no_delete
BEFORE DELETE ON Acc_TamperAuditLog
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'tamper-audit-immutable';
END$$

DROP TRIGGER IF EXISTS tr_pos_receipts_no_update$$
CREATE TRIGGER tr_pos_receipts_no_update
BEFORE UPDATE ON Pos_OfficialReceipts
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'BIR-official-receipt-immutable';
END$$

DROP TRIGGER IF EXISTS tr_pos_receipts_no_delete$$
CREATE TRIGGER tr_pos_receipts_no_delete
BEFORE DELETE ON Pos_OfficialReceipts
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'BIR-official-receipt-immutable';
END$$

DROP TRIGGER IF EXISTS tr_pos_integrity_no_update$$
CREATE TRIGGER tr_pos_integrity_no_update
BEFORE UPDATE ON Pos_ReceiptIntegrity
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'BIR-receipt-integrity-immutable';
END$$

DROP TRIGGER IF EXISTS tr_pos_integrity_no_delete$$
CREATE TRIGGER tr_pos_integrity_no_delete
BEFORE DELETE ON Pos_ReceiptIntegrity
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'BIR-receipt-integrity-immutable';
END$$

DELIMITER ;

INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt)
VALUES ('03_triggers.sql', UTC_TIMESTAMP(6));
```

#### 4. [`db/04_seed.sql`](../../db/04_seed.sql) (`Create` — Phase 2A)
*   **Scope:** Idempotent reference, sequence, period, and credential seed script using `INSERT IGNORE` (no `USE <db>;`), setting `CreatedBy = 'System'` (for every table with `CreatedBy`), `ModifiedBy = 'System'` / `ModifiedAt = UTC_TIMESTAMP(6)` (for `Sys_RolePermissions`), and `CreatedAt = UTC_TIMESTAMP(6)` across all seeded rows.
*   **Seed Specifications:**
    *   **`Inv_ProductCategories` (`4` rows, `IsDeleted = 0`):**
        *   `(1, 'Fertilizers', 'Soil nutrients and plant growth supplements.')`
        *   `(2, 'Pesticides/Chemicals', 'Insecticides, herbicides, and fungicides.')`
        *   `(3, 'Seeds', 'Planting seeds for various crops.')`
        *   `(4, 'Animal Feeds', 'Feeds for hogs, poultry, and aquaculture.')`
    *   **`Pur_Vendors` (`3` rows, `IsDeleted = 0`):**
        *   `(1, 'AgriChem Supplies', 'Juan dela Cruz', '09171234567', 'sales@agrichemsupplies.ph', '123 Magsaysay Ave, Cagayan de Oro City', 5, 'Pesticides and chemicals supplier.')`
        *   `(2, 'FarmFresh Seeds Corp.', 'Maria Santos', '09189876543', 'orders@farmfreshseeds.ph', '456 National Highway, Bukidnon', 7, 'Seeds and planting materials supplier.')`
        *   `(3, 'Golden Feeds Trading', 'Pedro Reyes', '09205551234', 'info@goldenfeedstrading.ph', '789 Rizal Street, Iligan City', 3, 'Animal feeds and livestock supplies.')`
    *   **`Inv_Products` (`20` rows, `IsActive = 1`, `IsDeleted = 0`):**

| Id | CategoryId | Sku | Name | Unit | RetailPrice | HasExpiry | MinimumThreshold | DefaultVatTreatment |
| :-: | :-: | :--- | :--- | :--- | --: | :-: | :-: | :-: |
| `1` | `1` | `FERT-001` | `Complete Fertilizer 14-14-14` | `bag` | `1250.0000` | `0` | `10` | `0` (`Vatable`) |
| `2` | `1` | `FERT-002` | `Urea 46-0-0` | `bag` | `1450.0000` | `0` | `10` | `0` (`Vatable`) |
| `3` | `1` | `FERT-003` | `Ammonium Sulfate` | `bag` | `1100.0000` | `0` | `10` | `0` (`Vatable`) |
| `4` | `1` | `FERT-004` | `Muriate of Potash 0-0-60` | `bag` | `1600.0000` | `0` | `5` | `0` (`Vatable`) |
| `5` | `1` | `FERT-005` | `Calcium Nitrate` | `bag` | `1800.0000` | `0` | `5` | `0` (`Vatable`) |
| `6` | `2` | `PEST-001` | `Malathion 57 EC` | `bottle` | `480.0000` | `1` | `5` | `0` (`Vatable`) |
| `7` | `2` | `PEST-002` | `Cypermethrin 10 EC` | `bottle` | `520.0000` | `1` | `5` | `0` (`Vatable`) |
| `8` | `2` | `PEST-003` | `Lambda-Cyhalothrin 2.5 EC` | `bottle` | `650.0000` | `1` | `5` | `0` (`Vatable`) |
| `9` | `2` | `PEST-004` | `Glyphosate 48 SL` | `bottle` | `390.0000` | `1` | `5` | `0` (`Vatable`) |
| `10` | `2` | `PEST-005` | `Mancozeb 80 WP` | `pack` | `280.0000` | `1` | `10` | `0` (`Vatable`) |
| `11` | `3` | `SEED-001` | `Hybrid Rice RC222` | `kg` | `1950.0000` | `1` | `5` | `1` (`Exempt`) |
| `12` | `3` | `SEED-002` | `Corn Yellow Hybrid` | `kg` | `1200.0000` | `1` | `5` | `1` (`Exempt`) |
| `13` | `3` | `SEED-003` | `Eggplant Seeds` | `pack` | `85.0000` | `1` | `10` | `1` (`Exempt`) |
| `14` | `3` | `SEED-004` | `Tomato Seeds` | `pack` | `95.0000` | `1` | `10` | `1` (`Exempt`) |
| `15` | `3` | `SEED-005` | `Ampalaya Seeds` | `pack` | `75.0000` | `1` | `10` | `1` (`Exempt`) |
| `16` | `4` | `FEED-001` | `Hog Grower Pellets` | `bag` | `1350.0000` | `1` | `10` | `1` (`Exempt`) |
| `17` | `4` | `FEED-002` | `Poultry Layer Mash` | `bag` | `1280.0000` | `1` | `10` | `1` (`Exempt`) |
| `18` | `4` | `FEED-003` | `Hog Starter Crumble` | `bag` | `1420.0000` | `1` | `5` | `1` (`Exempt`) |
| `19` | `4` | `FEED-004` | `Broiler Starter Mash` | `bag` | `1300.0000` | `1` | `5` | `1` (`Exempt`) |
| `20` | `4` | `FEED-005` | `Tilapia Pellets` | `bag` | `980.0000` | `1` | `5` | `1` (`Exempt`) |

    *   **`Pos_CreditAccounts` (`3` rows, `Phone = ''`, `Address = ''`, `Notes = 'Farmer'`, `IsDeleted = 0`):** `(1, 'Juan Dela Cruz', 0.0000, 0.0000, 0.0000, 0)`, `(2, 'Maria Santos', 0.0000, 0.0000, 0.0000, 0)`, `(3, 'Pedro Reyes', 0.0000, 0.0000, 0.0000, 0)`.
    *   **`Pos_VatConfiguration` (`Id = 1`):** `(1, 0, 0.1200, 0.0300, '2026-01-01 00:00:00.000000', NULL, 'Villon Farm Supply', NULL)`.
    *   **Fiscal Sequences & Periods (`CreatedBy = 'System'`, `CreatedAt = UTC_TIMESTAMP(6)`):**
        *   `Pos_ReceiptSequence`: `(1, 2026, 1, REPEAT('0', 64))`.
        *   `Pos_TransactionSequences`: `('POS-01', 2026, 1)`..`('POS-04', 2026, 1)` and `('POS-01', 2027, 1)`..`('POS-04', 2027, 1)`.
        *   `Pur_OrderSequences`: `('PO-2026', 1)`, `('GR-2026', 1)`, `('PO-2027', 1)`, `('GR-2027', 1)`.
        *   `Acc_FinancialPeriods`: `60` `'Monthly'` rows (`2026-01` through `2030-12`), `IsClosed = 0`, `StartDate = '<YYYY-MM-01> minus 8h'`, `EndDate = nextMonthMinus8h`.
    *   **`Sys_UserAccounts` (`7` rows, `CreatedAt = UTC_TIMESTAMP(6)`):** Pre-compute 7 distinct-salt static Argon2id PHC string literals (`$argon2id$v=19$m=19456,t=2,p=1$<16-byte-b64-salt>$<32-byte-b64-hash>`) via Phase 1's `Argon2PasswordHasher.HashPassword("Vista2026!")` and embed them as SQL literals for:
        *   `manager` (`Role = 1`, `IsActive = 1`, `LastPasswordChangeAt = NULL`)
        *   `owner` (`Role = 2`, `IsActive = 1`, `LastPasswordChangeAt = NULL`)
        *   `superadmin` (`Role = 3`, **`IsActive = 1`**, `LastPasswordChangeAt = NULL`)
        *   `p_clerk` (`Role = 4`, `IsActive = 1`, `LastPasswordChangeAt = NULL`)
        *   `inv_clerk` (`Role = 5`, `IsActive = 1`, `LastPasswordChangeAt = NULL`)
        *   `cashier` (`Role = 6`, `IsActive = 1`, `LastPasswordChangeAt = NULL`)
        *   `accountant` (`Role = 7`, `IsActive = 1`, `LastPasswordChangeAt = NULL`)
    *   **`Sys_Permissions` (`28` rows) & `Sys_RolePermissions` (`73` rows across `7` roles):** Seed all `28` canonical `PermissionCodes` (`PUR_*` `8`, `INV_*` `6`, `POS_*` `6`, `ACC_*` `6`, `SYS_*` `2`) and default role-permission grants (`Owner` `5` read-only `*_VIEW` + `ACC_OWNER_DASHBOARD`; `Manager` `25` operational permissions; `SuperAdmin` `27` non-Owner-only permissions; `ProcurementClerk` `4`; `InventoryClerk` `4`; `Cashier` `3`; `Accountant` `5`, with `ModifiedBy = 'System'`, `ModifiedAt = UTC_TIMESTAMP(6)`) using `INSERT IGNORE`.
    *   **Migration Registration:** Append `INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt) VALUES ('04_seed.sql', UTC_TIMESTAMP(6));`.

#### 5. [`db/05_grants.sql`](../../db/05_grants.sql) (`Create` — Phase 2A)
*   **Scope:** Least-privilege 4-account grant script with unreplaced-token guard (`__VISTA_*_USER__` and `__VISTA_*_PWD__`), unqualified object names, `Acc_FinancialPeriods`/`Acc_VatReturns` read grants for `vista_pur`, `SELECT, UPDATE`-only `Inv_StockBatches` and `Pos_ReceiptSequence` grants for `vista_pos`, `Sys_Permissions`/`Sys_RolePermissions` `SELECT` across all 4 apps, Option A `Sys_UserAccounts`/`Sys_RolePermissions` administration grants for `vista_acc`, and terminal `'05_grants.sql'` registration.
*   **Exact SQL Content:**

```sql
DELIMITER $$

BEGIN NOT ATOMIC
    IF '__VISTA_PUR_USER__' IN ('', CONCAT('__VISTA_', 'PUR_USER__'))
       OR '__VISTA_INV_USER__' IN ('', CONCAT('__VISTA_', 'INV_USER__'))
       OR '__VISTA_POS_USER__' IN ('', CONCAT('__VISTA_', 'POS_USER__'))
       OR '__VISTA_ACC_USER__' IN ('', CONCAT('__VISTA_', 'ACC_USER__'))
       OR '__VISTA_PUR_PWD__' IN ('', CONCAT('__VISTA_', 'PUR_PWD__'))
       OR '__VISTA_INV_PWD__' IN ('', CONCAT('__VISTA_', 'INV_PWD__'))
       OR '__VISTA_POS_PWD__' IN ('', CONCAT('__VISTA_', 'POS_PWD__'))
       OR '__VISTA_ACC_PWD__' IN ('', CONCAT('__VISTA_', 'ACC_PWD__'))
    THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Unreplaced __VISTA_*__ tokens in db/05_grants.sql; run scripts/provision_db.ps1.';
    END IF;
END$$

DELIMITER ;

DROP USER IF EXISTS ''@'localhost', ''@'127.0.0.1';

CREATE USER IF NOT EXISTS '__VISTA_PUR_USER__'@'%' IDENTIFIED BY '__VISTA_PUR_PWD__';
ALTER USER '__VISTA_PUR_USER__'@'%' IDENTIFIED BY '__VISTA_PUR_PWD__';
CREATE USER IF NOT EXISTS '__VISTA_INV_USER__'@'%' IDENTIFIED BY '__VISTA_INV_PWD__';
ALTER USER '__VISTA_INV_USER__'@'%' IDENTIFIED BY '__VISTA_INV_PWD__';
CREATE USER IF NOT EXISTS '__VISTA_POS_USER__'@'%' IDENTIFIED BY '__VISTA_POS_PWD__';
ALTER USER '__VISTA_POS_USER__'@'%' IDENTIFIED BY '__VISTA_POS_PWD__';
CREATE USER IF NOT EXISTS '__VISTA_ACC_USER__'@'%' IDENTIFIED BY '__VISTA_ACC_PWD__';
ALTER USER '__VISTA_ACC_USER__'@'%' IDENTIFIED BY '__VISTA_ACC_PWD__';

-- 1. VISTA.Procurement (__VISTA_PUR_USER__)
GRANT SELECT, INSERT, UPDATE ON Pur_Vendors TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pur_VendorProducts TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pur_ReorderConfigs TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pur_ReorderSuggestions TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pur_PurchaseOrders TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE, DELETE ON Pur_PurchaseOrderLines TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pur_AccountsPayable TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pur_PriceChangeAlerts TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pur_OrderSequences TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT ON Pur_GoodsReceipts TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT ON Pur_GoodsReceiptLines TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, UPDATE ON Inv_Products TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Inv_ProductCategories TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT ON Inv_StockBatches TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT ON Inv_StockMovements TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT ON Inv_ProductPriceHistory TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Pos_VatConfiguration TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Acc_FinancialPeriods TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Acc_VatReturns TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON v_CurrentStock TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Sys_Permissions TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Sys_RolePermissions TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON __SchemaMigrations TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Sys_UserAccounts TO '__VISTA_PUR_USER__'@'%';
GRANT UPDATE (PasswordHash, FailedLoginAttempts, LockedUntil, LastPasswordChangeAt, ModifiedAt, RowVersion)
    ON Sys_UserAccounts TO '__VISTA_PUR_USER__'@'%';

-- 2. VISTA.Inventory (__VISTA_INV_USER__)
GRANT SELECT, INSERT, UPDATE ON Inv_ProductCategories TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Inv_Products TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Inv_StockBatches TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Inv_StockAlertConfigs TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT ON Inv_StockMovements TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT ON Inv_ShrinkageRecords TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT ON Inv_StockAuditRecords TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT ON Inv_ProductPriceHistory TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT ON Acc_ExpenseRecords TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Inv_SaleCogs TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Pos_SalesTransactions TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Pos_SalesTransactionLines TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Pos_SalesReturns TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Pos_VatConfiguration TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Acc_FinancialPeriods TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON v_CurrentStock TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON v_ProductCatalog TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON v_InventoryValuation TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Sys_Permissions TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Sys_RolePermissions TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON __SchemaMigrations TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Sys_UserAccounts TO '__VISTA_INV_USER__'@'%';
GRANT UPDATE (PasswordHash, FailedLoginAttempts, LockedUntil, LastPasswordChangeAt, ModifiedAt, RowVersion)
    ON Sys_UserAccounts TO '__VISTA_INV_USER__'@'%';

-- 3. VISTA.PointOfSale (__VISTA_POS_USER__)
GRANT SELECT, INSERT, UPDATE ON Pos_CreditAccounts TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, UPDATE ON Pos_VatConfiguration TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, UPDATE ON Pos_ReceiptSequence TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pos_TransactionSequences TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, UPDATE ON Inv_StockBatches TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pos_SalesTransactions TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Pos_SalesTransactionLines TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Pos_CreditPayments TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Pos_SalesReturns TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Pos_OfficialReceipts TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Pos_ReceiptIntegrity TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Inv_StockMovements TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Inv_SaleCogs TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Acc_RevenueRecords TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Acc_TamperAuditLog TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON Inv_Products TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON Inv_ProductCategories TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON Acc_FinancialPeriods TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON Acc_VatReturns TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON v_ProductCatalog TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON Sys_Permissions TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON Sys_RolePermissions TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON __SchemaMigrations TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON Sys_UserAccounts TO '__VISTA_POS_USER__'@'%';
GRANT UPDATE (PasswordHash, FailedLoginAttempts, LockedUntil, LastPasswordChangeAt, ModifiedAt, RowVersion)
    ON Sys_UserAccounts TO '__VISTA_POS_USER__'@'%';

-- 4. VISTA.Accounting (__VISTA_ACC_USER__ — Option A SuperAdmin host)
GRANT SELECT ON Pur_Vendors TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_VendorProducts TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_ReorderConfigs TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_ReorderSuggestions TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_PurchaseOrders TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_PurchaseOrderLines TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_GoodsReceipts TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_GoodsReceiptLines TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_AccountsPayable TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_PriceChangeAlerts TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_OrderSequences TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_ProductCategories TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_Products TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_ProductPriceHistory TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_StockAlertConfigs TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_StockBatches TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_StockMovements TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_SaleCogs TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_ShrinkageRecords TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_StockAuditRecords TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_CreditAccounts TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_CreditPayments TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, UPDATE ON Pos_VatConfiguration TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_ReceiptSequence TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_TransactionSequences TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_SalesTransactions TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_SalesTransactionLines TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_SalesReturns TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_OfficialReceipts TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_ReceiptIntegrity TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Acc_FinancialPeriods TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Acc_VatReturns TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT, UPDATE, DELETE ON Acc_VatReturnLines TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT ON Acc_ExpenseRecords TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT ON Acc_TamperAuditLog TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Acc_RevenueRecords TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON v_CurrentStock TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON v_ProductCatalog TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON v_InventoryValuation TO '__VISTA_ACC_USER__'@'%';
GRANT SHOW VIEW ON v_CurrentStock TO '__VISTA_ACC_USER__'@'%';
GRANT SHOW VIEW ON v_ProductCatalog TO '__VISTA_ACC_USER__'@'%';
GRANT SHOW VIEW ON v_InventoryValuation TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Sys_Permissions TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Sys_RolePermissions TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Sys_UserAccounts TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON __SchemaMigrations TO '__VISTA_ACC_USER__'@'%';

INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt)
VALUES ('05_grants.sql', UTC_TIMESTAMP(6));
FLUSH PRIVILEGES;
```

*(LAN TLS cutover add-on executed once PEMs are active: `ALTER USER 'vista_pur'@'%' REQUIRE SSL; ALTER USER 'vista_inv'@'%' REQUIRE SSL; ALTER USER 'vista_pos'@'%' REQUIRE SSL; ALTER USER 'vista_acc'@'%' REQUIRE SSL;`)*

#### 6. [`db/my.vista.cnf`](../../db/my.vista.cnf) (`Create` — Phase 2A)
*   **Scope:** XAMPP MariaDB `10.4.32` / `11.4.x` server tuning & hardening baseline merged into `C:/xampp/mysql/bin/my.ini` prior to MariaDB service restart.
*   **Exact INI Content:**

```ini
[mysqld]
# Network & Multi-Terminal LAN Access
bind-address = 0.0.0.0
port = 3306
max_connections = 300
max_allowed_packet = 16M

# InnoDB Memory, ACID Durability, Strict SQL & Deadlock Fast-Fail
innodb_buffer_pool_size = 512M
innodb_flush_log_at_trx_commit = 1
innodb_lock_wait_timeout = 5
transaction-isolation = READ-COMMITTED
sql_mode = STRICT_TRANS_TABLES,ERROR_FOR_DIVISION_BY_ZERO,NO_AUTO_CREATE_USER,NO_ENGINE_SUBSTITUTION

# Timezone & UTF-8 Encoding Invariants
default_time_zone = '+00:00'
character-set-server = utf8mb4
collation-server = utf8mb4_unicode_ci

# Optional Production Binary Logging & Off-Host PITR (uncomment in production; 10.4.32 & 11.4.x compatible)
# server-id = 1
# log_bin = mysql-bin
# binlog_format = ROW
# expire_logs_days = 7
# log_bin_trust_function_creators = 1

# LAN TLS Directives (uncomment after generating PEM certificates in C:/xampp/mysql/certs/)
# ssl-ca = C:/xampp/mysql/certs/ca-cert.pem
# ssl-cert = C:/xampp/mysql/certs/server-cert.pem
# ssl-key = C:/xampp/mysql/certs/server-key.pem
```

#### 7. [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) (`Create` — Phase 2A)
*   **Scope:** Parameterized Windows PowerShell / PowerShell 7 provisioning script ([`db/01_schema.sql`](../../db/01_schema.sql)–[`db/09_cross_module_hardening.sql`](../../db/09_cross_module_hardening.sql)).
*   **Behavior Contract:**
    *   **Parameters:** `[string]$Database = 'vista_central'`, `[string]$DbHost = '127.0.0.1'`, `[int]$Port = 3306`, `[string]$AdminUser = 'root'`, `[string]$AdminPwd = ''`, `[switch]$Recreate`, `[hashtable]$CredentialMap = @{}`, `[string]$ClientExe = ''`, `[switch]$PostRestore`, `[switch]$ViewsAndTriggersOnly`.
    *   **Input & Host Guards:**
        *   Set `$OutputEncoding = [System.Text.UTF8Encoding]::new($false)` so Windows PowerShell 5.1 pipes UTF-8 SQL cleanly without US-ASCII corruption.
        *   Validate `$Database` against `^[A-Za-z0-9_]+$` (exit non-zero on invalid identifier).
        *   Reject `-PostRestore` combined with `-Recreate`, and reject `-ViewsAndTriggersOnly` without `-PostRestore`.
        *   Use `-ClientExe` if provided; otherwise locate `mariadb`, `mysql`, or `C:\xampp\mysql\bin\mysql.exe` (exit non-zero if no client binary is found).
        *   Build admin CLI arguments omitting `-p`/`--password` when `$AdminPwd` is empty (avoiding interactive hangs on passwordless XAMPP `root`) and passing `--password=$AdminPwd` only when non-empty.
    *   **Credential Map, Coexistence & Escaping:**
        *   Bind `__VISTA_*_USER__` to `vista_{pur,inv,pos,acc}` for `vista_central` (or any non-test target) and to **`vista_test_{pur,inv,pos,acc}`** when `$Database -eq 'vista_test'` so `vista_test` coexists safely alongside `vista_central` on a single XAMPP laptop.
        *   When `$Database -eq 'vista_test'`, supply default test passwords (`VistaTestPur!2026`, `VistaTestInv!2026`, `VistaTestPos!2026`, `VistaTestAcc!2026`) for missing keys.
        *   For any other target (including `vista_central`), fail before connecting if any key (`vista_pur`, `vista_inv`, `vista_pos`, `vista_acc`) is missing, empty, or contains `'__VISTA_'` or `'CHANGE_ME'` (unless `-ViewsAndTriggersOnly` is set).
        *   Escape `\` -> `\\` and `'` -> `''` on each credential value, and perform all token replacements using `.Replace(...)` (never PowerShell `-replace`, which corrupts `$` characters in passwords).
    *   **Execution & Post-Check:**
        *   Execute `DROP DATABASE IF EXISTS \`$Database\`;` (when `-Recreate` is set) and `CREATE DATABASE IF NOT EXISTS \`$Database\` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;` at server scope (no `--database`).
        *   Read [`db/05_grants.sql`](../../db/05_grants.sql), [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql), [`db/07_activity_logs.sql`](../../db/07_activity_logs.sql), and [`db/08_procurement_closed_loop.sql`](../../db/08_procurement_closed_loop.sql) and replace `__VISTA_*_USER__` and `__VISTA_*_PWD__` in memory via `.Replace(...)` without modifying tracked files on disk.
        *   Pipe `01_schema.sql`–`09_cross_module_hardening.sql` sequentially into `$Database` (`--default-character-set=utf8mb4`), failing immediately on any non-zero exit code (or in `-PostRestore` mode, re-apply `02_views.sql`, all `17` triggers, and optionally grants when `-ViewsAndTriggersOnly` is omitted).
        *   Query `SELECT @@GLOBAL.innodb_lock_wait_timeout, @@GLOBAL.sql_mode;` and exit non-zero if `innodb_lock_wait_timeout > 5` or `STRICT_TRANS_TABLES` is missing from `sql_mode`.

#### 8. [`scripts/test_all.ps1`](../../scripts/test_all.ps1) (`Modify` — Phase 2B)
*   **Scope:** Root test orchestrator (`-IncludeCuj` database wiring and CUJ execution order).
*   **Proposed Changes:**
    *   Accept optional `-DbHost` (default `'127.0.0.1'`), `-Port` (default `3306`), `-AdminUser` (default `'root'`), `-AdminPwd` (default `''`), `-ClientExe` (default `''`), and `[switch]$SkipProvision` alongside `-IncludeCuj`.
    *   When `-IncludeCuj` is passed (and `-SkipProvision` is not set), invoke `scripts/provision_db.ps1 -Database vista_test -Recreate` with the supplied host/admin parameters.
    *   Inside a `try { ... } finally { ... }` block, export `VISTA_TEST_CONN_PUR`, `VISTA_TEST_CONN_INV`, `VISTA_TEST_CONN_POS`, `VISTA_TEST_CONN_ACC`, and `VISTA_TEST_CONN_ADMIN` using `Server=$DbHost;Port=$Port;Database=vista_test;Uid=<user>;Password=<pwd>;AllowZeroDateTime=True;ConvertZeroDateTime=True;UseAffectedRows=True;DefaultCommandTimeout=10;SslMode=Preferred;` (mapping the 4 app connections to `vista_test_pur`/`VistaTestPur!2026`, `vista_test_inv`/`VistaTestInv!2026`, `vista_test_pos`/`VistaTestPos!2026`, `vista_test_acc`/`VistaTestAcc!2026`, and `VISTA_TEST_CONN_ADMIN` to `$AdminUser`/`$AdminPwd`), clearing all 5 variables in `finally`.
    *   Execute `[Trait("Category", "CUJ")]` tests sequentially in order: `VISTA.Procurement.Tests` -> `VISTA.Accounting.Tests` -> `VISTA.Inventory.Tests` -> `VISTA.PointOfSale.Tests` (running `Accounting` before `PointOfSale` so `CUJ 1` genesis assertions run before the committed `8x25` checkout stress test).

#### 9. Module CUJ Contract Test Suites (`Create` — Phase 2B)
Decorate all four `*DbContractTests` classes with `<Trait("Category", "CUJ")>` so default [`scripts/test_all.ps1`](../../scripts/test_all.ps1) (`--filter "Category!=CUJ"`) excludes live MariaDB tests.

*   **[`src/VISTA.Procurement/VISTA.Procurement.Tests/Database/ProcurementDbContractTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Database/ProcurementDbContractTests.vb) (`Create`):**
    *   Reads `VISTA_TEST_CONN_PUR`.
    *   Verifies `SchemaVersionVerifier.VerifyAsync` passes (`AppliedCount >= 9`, `LatestScript = "09_cross_module_hardening.sql"`).
    *   Verifies positive `vista_test_pur` operations inside a rolled-back transaction: `v_CurrentStock`, `Acc_FinancialPeriods` & `Acc_VatReturns` `SELECT`, `Inv_Products ... FOR UPDATE` + no-op `UPDATE Inv_Products`, and inserting a synthetic `Pur_PurchaseOrders` + `Pur_PurchaseOrderLines` row then deleting the synthetic `Pur_PurchaseOrderLines` row (`vista_pur` holds no `DELETE` grant on `Pur_PurchaseOrders`).
    *   Verifies negative rejections: `Error 1142` (`INSERT INTO Acc_ExpenseRecords` and `UPDATE Acc_JournalEntries`) and `Error 1143` (`UPDATE Sys_UserAccounts SET Role = 1`).
    *   Verifies `ChangePasswordAsync` `RowVersion` increment on seeded user `p_clerk` (restoring original `PasswordHash` and `LastPasswordChangeAt` in `Finally`).
*   **[`src/VISTA.Accounting/VISTA.Accounting.Tests/Database/AccountingDbContractTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Database/AccountingDbContractTests.vb) (`Create`):**
    *   Reads `VISTA_TEST_CONN_ACC` and `VISTA_TEST_CONN_ADMIN`.
    *   Verifies `SchemaVersionVerifier.VerifyAsync` passes under `VISTA_TEST_CONN_ACC` (`AppliedCount >= 9`, `LatestScript = "09_cross_module_hardening.sql"`).
    *   Under `VISTA_TEST_CONN_ADMIN`, verifies `CUJ 1` `INFORMATION_SCHEMA` (`TABLE_SCHEMA = DATABASE()`, comparing table/view/trigger names with **`StringComparer.OrdinalIgnoreCase`** because Windows MariaDB sets `lower_case_table_names = 1` under `<OptionCompare>Binary</OptionCompare>`) and `mysql.user` contracts (`51` tables, `22` `BIGINT UNSIGNED` `RowVersion` columns, `45` FKs, `3` `SQL SECURITY INVOKER` views, `17` triggers, `4` `vista_test_*` accounts, `0` anonymous `mysql.user` rows, seeded master-table counts [`4` categories, `3` vendors, `20` products, `3` zero-balance credit accounts, `Pos_VatConfiguration` singleton `Id = 1`], `25` system CoA rows [`3` `AllowManualEntry=0` control accounts], `20` `Acc_JournalSequences` rows, `34` `Sys_Permissions`, `91` `Sys_RolePermissions` [`31/5/33/4/4/4/10`], `9` `__SchemaMigrations` rows, `Pos_ReceiptSequence` `Id = 1` with `FiscalYear = 2026`, `NextValue = 1`, `LastIntegrityHash = REPEAT('0', 64)`, `8` `Pos_TransactionSequences`, `4` `Pur_OrderSequences`, `60` `Acc_FinancialPeriods` verified against `ManilaBusinessClock.GetMonthBoundsUtc`, `7` active `Sys_UserAccounts` verified with `Argon2PasswordHasher.VerifyPassword("Vista2026!")` and distinct salts, and `@@GLOBAL.innodb_lock_wait_timeout <= 5` + `STRICT_TRANS_TABLES`).
    *   Under `VISTA_TEST_CONN_ACC` inside a rolled-back transaction, inserts a synthetic `Draft` `Acc_VatReturns` (`AmendmentNumber = 0`) + child `Acc_VatReturnLines` row, verifies `Acc_VatReturnLines` `UPDATE`/`DELETE` and `AmendmentNumber = 1` insert, verifies `Sys_UserAccounts` / `Sys_RolePermissions` write access, and verifies `Error 1142` on `Acc_ExpenseRecords`/`Acc_TamperAuditLog`/`Acc_JournalEntries`/`Acc_JournalEntryLines` `UPDATE`/`DELETE` and `Acc_RevenueRecords` `INSERT`/`UPDATE`/`DELETE`.
    *   Under `VISTA_TEST_CONN_ADMIN` inside a rolled-back transaction, unconditionally inserts synthetic rows into `Acc_TamperAuditLog`, `Pos_SalesTransactions -> Pos_OfficialReceipts -> Pos_ReceiptIntegrity`, and `Acc_JournalEntries -> Acc_JournalEntryLines`, then verifies `UPDATE` and `DELETE` across all BIR and GL/CoA triggers (`GlAndChartOfAccountsTriggers_RaiseSqlState45000OnMutation`) raise `MySqlException` with `SqlState = "45000"` (`Number = 1644`).
*   **[`src/VISTA.Inventory/VISTA.Inventory.Tests/Database/InventoryDbContractTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Database/InventoryDbContractTests.vb) (`Create`):**
    *   Reads `VISTA_TEST_CONN_INV` and `VISTA_TEST_CONN_ADMIN`.
    *   Verifies `SchemaVersionVerifier.VerifyAsync` passes under `VISTA_TEST_CONN_INV` (`AppliedCount >= 9`, `LatestScript = "09_cross_module_hardening.sql"`).
    *   Verifies `vista_test_inv` queries (`Acc_FinancialPeriods`, `Pos_SalesTransactionLines`, `Pos_SalesReturns`, and all `3` views: `v_CurrentStock`, `v_ProductCatalog`, `v_InventoryValuation`), `'Shrinkage'` `Acc_ExpenseRecords` insert, and `CHK_Acc_ExpenseRecords_Category` rejection of `'Purchase'` (`Error 4025`/`3819`) inside a rolled-back transaction.
    *   Executes `CUJ 3` UTC midnight view test inside a rolled-back admin transaction (`SET time_zone = '+00:00'`, inserting synthetic `BATCH-EXP` on `PEST-001` [`Id = 6`, `HasExpiry = 1`] with `ExpiryDate = '2026-11-26 16:00:00'`, checking `v_CurrentStock`, `v_ProductCatalog`, and `v_InventoryValuation` under `SET TIMESTAMP = UNIX_TIMESTAMP('2026-11-27 15:59:55')` vs `UNIX_TIMESTAMP('2026-11-27 16:00:00')`, then `SET TIMESTAMP = DEFAULT` and `ROLLBACK`) verifying DB cutoff parity against `ManilaBusinessClock.GetDayBoundsUtc` (pure `ManilaBusinessClock` unit tests stay in `Shared/ManilaBusinessClockTests.vb` under `Category!=CUJ`).
*   **[`src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Database/PosDbContractTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Database/PosDbContractTests.vb) (`Create`):**
    *   Reads `VISTA_TEST_CONN_POS`.
    *   Verifies `SchemaVersionVerifier.VerifyAsync` passes under `VISTA_TEST_CONN_POS` (`AppliedCount >= 9`, `LatestScript = "09_cross_module_hardening.sql"`).
    *   Verifies `CUJ 2` `vista_pos` positive ops inside a rolled-back transaction (`VistaPos_AllowsPaymentIntentsShiftsAndVatShareLock`, `Pos_CashierShifts`, `Pos_PaymentIntents`, `Acc_FinancialPeriods LOCK IN SHARE MODE`, `Pos_SalesTransactions FOR UPDATE`, `Pos_VatConfiguration`, `Inv_StockBatches`, `Acc_RevenueRecords INSERT`).
    *   Verifies `Error 1142` rejections (`INSERT Pos_VatConfiguration`, `INSERT Inv_StockBatches`, `INSERT Acc_ExpenseRecords`, `INSERT Inv_ShrinkageRecords`, `UPDATE Pos_SalesTransactionLines`, `UPDATE`/`DELETE` `Pos_OfficialReceipts`, `Pos_ReceiptIntegrity`, & `Acc_JournalEntries`).
    *   Executes `CUJ 3` `Pos_ReceiptSequence` raw `MySqlConnector` stress test (`8` parallel workers x `25` checkouts, **without `DeadlockRetryHelper`** so any `1213`/`1205` fails immediately): captures pre-stress `(FiscalYear, NextValue, LastIntegrityHash)` anchor, cycles `TerminalId` across `POS-01`..`POS-04` (`(workerIdx Mod 4) + 1`), locks and increments `Pos_TransactionSequences` per terminal (`TX-{fy}-{terminalId}-{seq:D6}`), inserts synthetic `Pos_SalesTransactions`, locks `Pos_ReceiptSequence WHERE Id = 1 FOR UPDATE`, inserts `Pos_OfficialReceipts` + `Pos_ReceiptIntegrity` (`SHA256(canonicalPayload + PreviousHash)`), updates `Pos_ReceiptSequence`, commits, and asserts `200` gap-free unique OR numbers plus unbroken `PreviousHash -> IntegrityHash` chain linkage from the starting anchor.
    *   Executes deterministic `Error 1205` probe: Connection A holds `Pos_ReceiptSequence WHERE Id = 1 FOR UPDATE` for `6s` while Connection B executes `SELECT ... FOR UPDATE` directly **without `DeadlockRetryHelper`** (`DefaultCommandTimeout=10`) and asserts `MySqlException.Number = 1205` before command timeout.

---

### Verification Plan

*   **Phase 2A Provisioning & Negative CLI Gates (`CUJ 1`):**
    *   Ensure [`db/my.vista.cnf`](../../db/my.vista.cnf) is merged into XAMPP `mysql/bin/my.ini` and MariaDB `10.4.32` is restarted.
    *   Execute `scripts/provision_db.ps1 -Database vista_test -Recreate` and re-run `scripts/provision_db.ps1 -Database vista_test` without `-Recreate`, confirming no `Error 1049` or re-run errors and verifying `innodb_lock_wait_timeout <= 5` + `STRICT_TRANS_TABLES`.
    *   Execute an isolated negative CLI check invoking `scripts/provision_db.ps1 -Database vista_central` with missing or placeholder (`__VISTA_*` / `CHANGE_ME_*`) credentials and confirm it fails before connecting.
*   **Phase 2B Contract & CUJ Suite Gate (`CUJ 2` & `CUJ 3`):**
    *   Run `scripts/test_all.ps1 -IncludeCuj` against `vista_test` (`VISTA.Procurement.Tests -> VISTA.Accounting.Tests -> VISTA.Inventory.Tests -> VISTA.PointOfSale.Tests`) and confirm `100%` pass (`0` skipped assertions) across all 4 `.Tests` assemblies covering the Item 9 contracts.
*   **Workspace & Hygiene Gate:**
    *   Run [`scripts/build_all.ps1`](../../scripts/build_all.ps1) and [`scripts/test_all.ps1`](../../scripts/test_all.ps1) (`100%` pass, `0` skipped assertions).
    *   Verify [`GEMINI.md`](../../GEMINI.md) and [`AGENTS.md`](../../AGENTS.md) (each `<= 24,000` bytes, only root `.md` files), confirm [`db/05_grants.sql`](../../db/05_grants.sql) retains only `__VISTA_*_USER__` / `__VISTA_*_PWD__` placeholders, verify [`db/05_grants.sql`](../../db/05_grants.sql) and `§2`–`§6` counts match [`vista_4app_architecture.md`](vista_4app_architecture.md) and `vista_schema_ddl.md` is registered in [`SITEMAP.md`](SITEMAP.md), and confirm a clean working tree (`git status --short` returns empty).

--------------------------------------------------------------------------------

*Drafted with EGM*
