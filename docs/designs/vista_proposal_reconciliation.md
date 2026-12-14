# VISTA Proposal Revision Reconciliation (Groups 5–8)

*   **Author:** Max Sainz
*   **Status:** Proposed
*   **Date:** 2026-12-13

--------------------------------------------------------------------------------

## Overview

This design reconciles all four standalone `.NET 10` Visual Basic .NET Windows Forms executables (`VISTA.Procurement`, `VISTA.Inventory`, `VISTA.PointOfSale`, and `VISTA.Accounting`) against the proposal defense revision sheets (Groups 5–8) without compromising FIFO batch costing, double-entry General Ledger (GL) integrity, Bureau of Internal Revenue (BIR) receipt immutability, `1280×720` zero-horizontal-scroll layouts, or least-privilege MariaDB isolation (`vista_pur`, `vista_inv`, `vista_pos`, `vista_acc`).

Rather than reintroducing legacy monolith patterns that broke accounting or concurrency rules, this reconciliation closes every practical UI, reporting, audit, and workflow gap identified against the original `VISTA_Project` proposal while explicitly documenting why conflicting panel requests remain out of scope.

## The Problem

A three-way audit comparing the original `VISTA_Project` WPF codebase, the four panel revision sheets (Groups 5–8), and the current four-executable WinForms build surfaced two distinct problem classes:

1. **Unresolved Panel Checklist Gaps & One Regression in the Revised WinForms Build:**
   * **Procurement (Group 5):** Sidebar navigation was renamed to `Suppliers & Reorder`, yet multiple screens and grids still display `"Vendor"` (`Active Vendors`, `Top 5 Vendors`, `All Vendors`, `Vendor` columns) and `"Goods Receiving"` (instead of `"Receiving"`). `PurchaseOrderListControl` defaults to `"All"` but disables column sorting (`AddNotSortableColumn`), lacks a dedicated Supplier filter dropdown, lacks a single-PO printable PDF, and keeps manual `Refresh` buttons.
   * **Inventory (Group 6):** Rebuilding `StockDashboardControl` added `Expired Batches` next to `Near-Expiry Batches`, but dropped the separate `Critical` KPI card that existed in the original `StockDashboardView` (`Critical Stockout Risk`). Monthly shrinkage totals are also absent from `Stock Dashboard`, and `ShrinkageControl` does not explicitly label itself as `"Stock Out / Shrinkage (Reason)"`.
   * **Point of Sale (Group 7):** `SalesCartControl` requires clicking `Find` instead of offering live type-ahead filtering (`Automatic Suggestion`), does not edit row quantity on `dgvCart` double-click, and `CartDiscountDialog` lacks discount category presets (`%` vs `₱`). `DailySummaryControl` omits transaction/OR/gateway `Reference Number` visibility.
   * **Accounting (Group 8):** `FinancialOverviewControl` still renders a visible `Refresh` button, `VatReturnControl` and `IncomeStatementControl` use unconstrained `NumericUpDown` `Year` inputs instead of years present in recorded periods/transactions, tax percentage settings (`Pos_VatConfiguration`) are editable only in POS, and `AuditAndAdminCompositeControl` lacks both an operational `Activity Logs` viewer and a `SuperAdmin` `Database Backup` tool.
2. **Panel Requests That Directly Conflict with Financial, Security, or Platform Invariants:**
   * Allowing `INVENTORY SET UNIT COST` or manual `ADD STOCK` inside `VISTA.Inventory` bypasses `Pur_AccountsPayable` and breaks FIFO batch valuation and `1200 Inventory` / `2010 AP` GL reconciliation.
   * Placing `User Management` inside `VISTA.PointOfSale` violates `vista_pos` least-privilege database isolation (`Sys_UserAccounts` write access belongs strictly to `SuperAdmin` in `VISTA.Accounting`).
   * Downgrading from `.NET 10` to `.NET Framework 4.8` breaks `MySqlConnector 2.6.2` and `QuestPDF 2.6.5` (`2026.5.0`), while adding `Credit (Interest)`, split-tender `Down payment`, statutory Senior/PWD VAT-exemption overrides, or box-to-piece UOM conversion requires major schema, tax, and GL rewrites.

## Goals

*   **Cross-App Activity Logging & `SuperAdmin` Backup (`db/07_activity_logs.sql` + `VISTA.Accounting`):**
    *   Add an append-only `Sys_ActivityLogs` table (`BEFORE UPDATE`/`BEFORE DELETE` immutability triggers, `INSERT`-only grants for `vista_pur`, `vista_inv`, `vista_pos`, `vista_acc`, and `SELECT`-only for `vista_acc`), bump [`SchemaVersionVerifier`](../../shared-primitives/Data/SchemaVersionVerifier.vb) across all four apps (`07_activity_logs.sql`, count `7`), and log logins, failed logins, logouts, password/user/role edits, database backups, and key operational writes.
    *   Provide a read-only `Activity Logs` viewer and a `SuperAdmin`-only `Database Backup` export (`vista_acc` credentials only; `mysqldump.exe` when locally installed with automatic pure-`MySqlConnector` SQL snapshot fallback) inside `AuditAndAdminCompositeControl`.
*   **Mirrored Tax-Rate Settings & Data-Driven Years (`VISTA.Accounting`):**
    *   Grant `vista_acc` `UPDATE` on `Pos_VatConfiguration` ([`db/05_grants.sql`](../../db/05_grants.sql)) and `Accountant` `POS_VAT_CONFIG` permission (`db/07_activity_logs.sql`), exposing editable `IsVatRegistered`, `VatRate`, and `NonVatPercentageTaxRate` settings inside `BirTaxAndReliefCompositeControl` for `Accountant`, `Manager`, and `SuperAdmin` (`Owner` read-only) with the exact same open `Acc_FinancialPeriods` lock and `RowVersion` check as POS.
    *   Replace `NumericUpDown` year inputs in `VatReturnControl` and `IncomeStatementControl` with `DropDownList` `ComboBox`es populated from recorded years in `Acc_FinancialPeriods` / existing entries (falling back to the current Manila year).
*   **Auto-Refresh Without `Refresh` Buttons (`VISTA.Procurement` & `VISTA.Accounting`):**
    *   Remove visible `Refresh` buttons from `FinancialOverviewControl` and `VISTA.Procurement` screens, relying on tab-switch auto-refresh, post-mutation refresh, `F5` keyboard shortcut, and guarded non-reentrant background refresh.
*   **Procurement Terminology, Sorting, Filtering & Single-PO Print (`VISTA.Procurement`):**
    *   Rename visible UI labels `"Vendor"` to `"Supplier"` (preserving `Pur_Vendors` SQL/schema names) and `"Goods Receiving"` to `"Receiving"`.
    *   Keep `cboStatus` defaulting to `"All"`, enable typed programmatic sorting (`SortMode.Programmatic`) on `PurchaseOrderListControl`, add a Supplier filter dropdown, and add a single-PO printable PDF export.
*   **Inventory `Low`/`Critical` Separation & Shrinkage Visibility (`VISTA.Inventory`):**
    *   Restore separate `Low` and `Critical` stock visibility and surface monthly Shrinkage on `StockDashboardControl`; clarify `ShrinkageControl` labels as `"Stock Out / Shrinkage (Reason)"`.
*   **POS Search, Double-Click Qty, Discount Categories & Reference Numbers (`VISTA.PointOfSale`):**
    *   Add live type-ahead filtering (`Automatic Suggestion`) and `dgvCart.CellDoubleClick` quantity editing in `SalesCartControl`.
    *   Add a `DiscountCategory` selector (`Manual`, `Bulk / Wholesale`, `Seasonal Promo`, `Loyalty / Suki`, `Clearance / Damaged`) with `%` or `₱` mode inside `CartDiscountDialog` feeding `CartDiscountAmount`.
    *   Surface transaction/OR/gateway `Reference Number` visibility on `DailySummaryControl`.
*   **Verification Gates:**
    *   Pass [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1), [`scripts/build_all.ps1`](../../scripts/build_all.ps1) (`Release`, 0 warnings), [`scripts/test_all.ps1`](../../scripts/test_all.ps1) (`-IncludeCuj`, `100%` pass), [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) (`Strict` at `1280×720` with zero horizontal scrollbars or clipped headers), and [`scripts/verify_docs_links.ps1`](../../scripts/verify_docs_links.ps1).

## Non-Goals

*   Downgrading any solution from `.NET 10` (`net10.0-windows`) to `.NET Framework 4.8`.
*   Adding manual `ADD STOCK` or `INVENTORY SET UNIT COST` workflows inside `VISTA.Inventory`.
*   Adding `User Management` inside `VISTA.PointOfSale`.
*   Implementing `Credit (Interest)` or split-tender `Down payment` in `VISTA.PointOfSale`.
*   Implementing statutory Senior Citizen / PWD VAT-exemption overrides or changing `CanonicalReceiptPayloadBuilder` / Official Receipt schemas.
*   Implementing box-to-piece unit-of-measure (`UOM`) conversion (`UnitsPerBox`).
*   Editing thesis-paper-only items (`OPEN term (Not VISTA)`, IPO title, SOP 2, Tabular Discussion, Revision of Diagrams).

## Open Questions

None — both architectural questions were resolved by the author (Two-Row Compact KPI Band for `StockDashboardControl`; full `Sys_UserAccounts` export with explicit operator sensitivity warning and `Sys_ActivityLogs` audit entry for `DatabaseBackupService`).

## Critical User Journeys (CUJs)

### CUJ 1: Cross-App `Sys_ActivityLogs` Capture & `SuperAdmin` Database Backup

*   **Given:** `db/07_activity_logs.sql` is applied across `vista_central` / `vista_test`, `SchemaVersionVerifier` passes across all four executables (`MinRequiredMigrationCount = 7`), and `superadmin` (`Role = 3`) is signed into `VISTA.Accounting.exe`.
*   **When:**
    1. A user enters an invalid password in `VISTA.PointOfSale.exe`, then a `ProcurementClerk` signs into `VISTA.Procurement.exe`, submits a PO, and signs out.
    2. `superadmin` opens `Audit & Admin` -> `Activity Logs` in `VISTA.Accounting.exe`, filters by `SourceApp` / action, then opens `Database Backup` and exports a `.sql` snapshot using `vista_acc` credentials (tested both with local `mysqldump.exe` and with `mysqldump` unavailable to exercise the pure-`MySqlConnector` fallback).
*   **Then:**
    1. The failed login (persisted via autocommit even before `SessionContext` is set), successful login, PO submission (written inside the PO submit transaction), and logout all appear in `Sys_ActivityLogs` with accurate `SourceApp`, `Username`, `ActionType`, and UTC timestamps; `vista_pur`/`vista_inv`/`vista_pos` cannot `SELECT`, `UPDATE`, or `DELETE` `Sys_ActivityLogs`, and `vista_acc` cannot `UPDATE` or `DELETE` rows (blocked by grants and immutability triggers).
    2. `DatabaseBackupService` writes a valid `.sql` snapshot without `root` credentials, logs the backup event into `Sys_ActivityLogs`, and `Owner` / `Accountant` / `Manager` are blocked from running backups.

### CUJ 2: Mirrored Tax-Percentage Configuration & Data-Driven Year Filtering

*   **Given:** `Acc_FinancialPeriods` has `'2026-12'` open (`IsClosed = 0`) and contains periods for `2025` and `2026`. `Pos_VatConfiguration (Id = 1)` has `RowVersion = 1`.
*   **When:** `accountant` (`Role = 7`) opens `BIR Tax & RELIEF` -> `Tax Settings` in `VISTA.Accounting.exe`, changes `NonVatPercentageTaxRate` or `VatRate`, and saves while a second session holds stale `RowVersion = 1`; meanwhile `owner` (`Role = 2`) opens the same tab, and `accountant` switches to `BIR VAT Returns` and `Income Statement`.
*   **Then:**
    1. `accountant`'s save succeeds (`RowVersion` advances `1 -> 2`), logs to `Sys_ActivityLogs`, and the stale second session raises `ConcurrencyConflictException` without overwriting; `owner` sees read-only fields with zero save button (`SessionWriteGuard` blocks direct calls).
    2. Both `VatReturnControl` and `IncomeStatementControl` populate their `Year` `DropDownList` solely with `2026` and `2025` from recorded periods/data.

### CUJ 3: Procurement Terminology, Typed Sorting, Supplier Filtering, Single-PO PDF & Auto-Refresh

*   **Given:** `VISTA.Procurement.exe` has active suppliers (`AgriChem Supplies`, `FarmFresh Seeds Corp.`) and multiple POs across `Draft`, `Submitted`, `Received`, and `Closed` statuses.
*   **When:** `p_clerk` opens `Purchase Orders` (defaulting to `"All"`), clicks the `Expected Delivery` and `Total Amount` column headers to sort ascending/descending, filters by a specific supplier in the Supplier dropdown, exports a single selected PO to PDF, switches to `Receiving` (`GoodsReceivingControl` renamed), and presses `F5` after a concurrent update.
*   **Then:**
    1. All visible Procurement labels read `"Supplier"` and `"Receiving"` (zero visible `"Vendor"` or `"Goods Receiving"` strings), zero manual `Refresh` buttons appear on screen, `PurchaseOrderListControl` sorts accurately by underlying `DateTime` / `Decimal` values with sort glyphs and zero header clipping at `1280×720`, the Supplier filter narrows the grid, and the single-PO PDF renders cleanly via `ReportPreviewDialog`.

### CUJ 4: Inventory `Low`/`Critical` & Shrinkage Dashboard + POS Counter Enhancements

*   **Given:** `VISTA.Inventory` holds active SKUs with normal, low, critical, near-expiry, and expired batches plus current-month shrinkage records; `VISTA.PointOfSale` holds an open cashier shift and active catalog items.
*   **When:**
    1. `inv_clerk` opens `Stock Dashboard` and `Stock Out / Shrinkage` (`ShrinkageControl`).
    2. `cashier` types a partial SKU/name in `SalesCartControl` (`Automatic Suggestion`), double-clicks a row in `dgvCart` to set quantity to `5`, opens `CartDiscountDialog`, selects category `Bulk / Wholesale` with `10%` mode, completes the sale, and opens `Daily Summary`.
*   **Then:**
    1. `StockDashboardControl` displays separate `Low` and `Critical` counts/filters plus the current-month Shrinkage total within `1280×720`; `ShrinkageControl` displays `"Stock Out / Shrinkage (Reason)"` labels.
    2. `SalesCartControl` filters suggestions live as the cashier types, updates row quantity on `dgvCart` double-click, computes `10%` (`MidpointRounding.ToEven`) into `CartDiscountAmount` without altering BIR receipt hashing, and `DailySummaryControl` displays transaction/OR/gateway `Reference Number` values.

--------------------------------------------------------------------------------

## Technical Plan (Architecture)

```mermaid
flowchart TD
    PUR["VISTA.Procurement (vista_pur)"] -->|"INSERT Sys_ActivityLogs"| DB[("MariaDB vista_central / vista_test")]
    INV["VISTA.Inventory (vista_inv)"] -->|"INSERT Sys_ActivityLogs"| DB
    POS["VISTA.PointOfSale (vista_pos)"] -->|"INSERT Sys_ActivityLogs + UPDATE Pos_VatConfiguration"| DB
    ACC["VISTA.Accounting (vista_acc)"] -->|"INSERT + SELECT Sys_ActivityLogs"| DB
    ACC -->|"UPDATE Pos_VatConfiguration (RowVersion + Open Period)"| DB
    ACC -->|"DatabaseBackupService (mysqldump or MySqlConnector fallback)"| SQL["Timestamped .sql Snapshot"]
```

### 1. Database Migration & Grants (`db/07_activity_logs.sql`, [`db/05_grants.sql`](../../db/05_grants.sql), [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1))

*   **`Sys_ActivityLogs` Table & Immutability Triggers (`db/07_activity_logs.sql`):**
    *   Columns: `Id BIGINT AUTO_INCREMENT PRIMARY KEY`, `OccurredAt DATETIME(6) NOT NULL`, `SourceApp VARCHAR(32) NOT NULL`, `UserId INT NULL`, `Username VARCHAR(64) NOT NULL`, `UserRole TINYINT NULL`, `ActionType VARCHAR(64) NOT NULL`, `EntityType VARCHAR(64) NULL`, `EntityId VARCHAR(64) NULL`, `Summary VARCHAR(500) NOT NULL`, `MachineName VARCHAR(128) NOT NULL`, `IsSuccess TINYINT(1) NOT NULL DEFAULT 1`.
    *   Indexes: `IX_Sys_ActivityLogs_OccurredAt (OccurredAt DESC, Id DESC)` and `IX_Sys_ActivityLogs_SourceAction (SourceApp, ActionType, OccurredAt DESC)`.
    *   Immutability Triggers: `trg_sys_activitylogs_no_update` (`BEFORE UPDATE`) and `trg_sys_activitylogs_no_delete` (`BEFORE DELETE`) raising `SQLSTATE '45000'` (matching `Acc_TamperAuditLog` and GL triggers).
*   **Least-Privilege Grants & Permissions ([`db/05_grants.sql`](../../db/05_grants.sql) + `db/07_activity_logs.sql`):**
    *   Grant `INSERT` only on `Sys_ActivityLogs` to `__VISTA_PUR_USER__`, `__VISTA_INV_USER__`, `__VISTA_POS_USER__`, and `__VISTA_ACC_USER__`.
    *   Grant `SELECT` only on `Sys_ActivityLogs` to `__VISTA_ACC_USER__`.
    *   Grant `SELECT, UPDATE` on `Pos_VatConfiguration` to `__VISTA_ACC_USER__` in [`db/05_grants.sql`](../../db/05_grants.sql) (and idempotently in `db/07_activity_logs.sql`).
    *   Insert `Sys_RolePermissions` (`INSERT IGNORE`) granting `Accountant (Role = 7)` the existing `POS_VAT_CONFIG` permission (`Code = 'POS_VAT_CONFIG'`) so `SessionWriteGuard` permits `Accountant`, `Manager`, and `SuperAdmin` while blocking `Owner`.
    *   Record `('07_activity_logs.sql', UTC_TIMESTAMP(6))` in `__SchemaMigrations` and update [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) to execute `db/07_activity_logs.sql` with `__VISTA_*__` token substitution.

### 2. Shared Primitives & Startup Verification (`shared-primitives/`, [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1))

*   **Canonical Manifest Expansion (`34 -> 35` files):** Add `shared-primitives/Security/ActivityLogWriter.vb` and register it in [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1)'s `$canonicalRelativePaths`, then run `-Sync` so all four `Shared/` trees stay byte-identical:
    *   `WriteAutocommitAsync(factory As DbConnectionFactory, entry As ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task` — opens a short-lived autocommit connection for pre-session auth events (failed logins, lockouts, logins, logouts, denied role attempts) and `DatabaseBackup` exports.
    *   `InsertInTransactionAsync(connection As MySqlConnection, transaction As MySqlTransaction, entry As ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task` — writes operational audit rows inside the caller's `ReadCommitted` transaction (PO submit/receive, shrinkage/audit, checkout/return/void, VAT config update, user/role edits) so rolled-back business writes never pollute `Sys_ActivityLogs`.
*   **Startup Schema Gate ([`SchemaVersionVerifier.vb`](../../shared-primitives/Data/SchemaVersionVerifier.vb)):** Bump `AppMinRequiredScript = "07_activity_logs.sql"` and `MinRequiredMigrationCount = 7`.
*   **Authentication Auditing ([`AuthenticationService.vb`](../../shared-primitives/Security/AuthenticationService.vb)):** Accept optional `sourceApp As String = "VISTA"` on `AuthenticateAsync` and `RotatePasswordAsync`, recording login success, invalid password, lockout, disabled/disallowed-role block, and password rotation via `ActivityLogWriter.WriteAutocommitAsync` using explicit `(userId?, username, role?, sourceApp)` values before `SessionContext` is populated.

### 3. `VISTA.Accounting` Technical Design

*   **Mirrored Tax-Percentage Configuration (`TaxSettingsControl` + `AccountingVatSettingsService`):**
    *   Hosted as a third segmented sub-tab (`"Tax Settings"`) inside `BirTaxAndReliefCompositeControl` alongside `"BIR VAT Returns"` and `"VAT RELIEF"`, preserving the 6-tab top-level sidebar.
    *   Replicates `VISTA.PointOfSale`'s `VatSettingsService.UpdateAsync` contract: checks `SessionWriteGuard` (`Accountant`, `Manager`, `SuperAdmin`; `Owner` strictly read-only with Save hidden), locks open current-Manila `Acc_FinancialPeriods` (`LOCK IN SHARE MODE`, `IsClosed = 0`), validates `0 < VatRate < 1`, `0 < NonVatPercentageTaxRate < 1`, and BIR TIN regex when `IsVatRegistered = True`, updates `Pos_VatConfiguration` (`WHERE Id = 1 AND RowVersion = @expectedRv`), and writes `Sys_ActivityLogs` inside the same transaction.
*   **`Activity Logs` Viewer & `SuperAdmin` `Database Backup` (`AuditAndAdminCompositeControl`):**
    *   Expand `AuditAndAdminCompositeControl` segmented bar to host `"Tamper Audit"`, `"Activity Logs"` (visible to `Accountant`, `Manager`, `Owner` [read-only], and `SuperAdmin`), `"Users & Permissions"` (`SuperAdmin` only), and `"Database Backup"` (`SuperAdmin` only).
    *   `ActivityLogsControl` queries `Sys_ActivityLogs` (`LIMIT 500`, ordered `OccurredAt DESC, Id DESC`) with filters for `SourceApp`, `ActionType`, `Username`, and Manila date range.
    *   `DatabaseBackupService` uses `vista_acc` credentials only (never `root`). The UI displays an explicit sensitivity warning noting that full `Sys_UserAccounts` rows (including Argon2id password hashes) and BIR/financial records are exported for complete restore fidelity. When `mysqldump.exe` is detected locally, it executes `--single-transaction --skip-lock-tables --skip-triggers --no-tablespaces`; when `mysqldump.exe` is unavailable, it falls back automatically to a pure-`MySqlConnector` `ReadCommitted` snapshot exporter (`SHOW FULL TABLES WHERE Table_type = 'BASE TABLE'`, `SHOW CREATE TABLE`, and chunked escaped `INSERT INTO` batches wrapped in `SET FOREIGN_KEY_CHECKS=0/1`), logging every backup to `Sys_ActivityLogs`.
*   **Auto-Refresh & Data-Driven Year Selectors:**
    *   Remove `btnRefresh` from `FinancialOverviewControl`; wire `F5` (`ProcessCmdKey`), tab-switch `ReloadAsync`, and guarded `60s` refresh.
    *   Replace `numYear` (`NumericUpDown`) in `VatReturnControl` and `IncomeStatementControl` with `cboYear` (`DropDownStyle = DropDownList`) bound to `GetAvailableFiscalYearsAsync()` (distinct years from `Acc_FinancialPeriods` union existing returns/journal entries, descending, falling back to `{ManilaToday.Year}`).

### 4. `VISTA.Procurement` Technical Design

*   **UI Terminology & `Refresh` Removal:** Rename visible UI strings `"Vendor"` to `"Supplier"` and `"Goods Receiving"` to `"Receiving"` across `ProcurementShellHelper`, grid headers, KPI cards, filter labels, and dialogs (keeping `Pur_Vendors`/`Pur_VendorProducts` SQL intact). Remove visible `btnRefresh` buttons from `PurchasingDashboardControl`, `PurchaseOrderListControl`, `GoodsReceivingControl`, and `AccountsPayableControl`, replacing them with `F5` (`ProcessCmdKey`), tab-switch reload, and post-mutation reload.
*   **Typed Programmatic Sorting, Supplier Filter & Single-PO PDF (`PurchaseOrderListControl`):**
    *   Keep `cboStatus` defaulting to `"All"` and add `cboSupplier` (`"All Suppliers"` + active suppliers).
    *   Switch `dgvOrders` columns to `DataGridViewColumnSortMode.Programmatic` (instead of `AddNotSortableColumn`), sorting the backing `List(Of PurchaseOrder)` by typed properties (`OrderNumber`, `VendorName`, `Status`, `OrderDate`, `ExpectedDeliveryDate`, `TotalAmount`) and updating `HeaderCell.SortGlyphDirection` while tuning column widths for `VistaLayoutAuditor` `Strict` at `1280×720`.
    *   Add `"Print Selected PO..."` in `PurchaseOrderListControl`'s `Export / Tools` menu calling `ProcurementPdfReportExporter.GeneratePurchaseOrderPdf(selectedPo)` and `ReportPreviewDialog`.

### 5. `VISTA.Inventory` Technical Design

*   **Separate `Low` / `Critical` & Monthly Shrinkage (`StockDashboardService` + `StockDashboardControl`):**
    *   Extend `StockDashboardDto` with `CriticalStockCount As Integer` (alert-enabled SKUs where `CurrentStock = 0` or `StockoutRisk = StockoutRiskLevel.Critical`), narrow `LowStockCount` to non-critical alert-enabled SKUs (`0 < CurrentStock <= MinimumThreshold`), add `DashboardFilterMode.Critical`, and add `MonthlyShrinkageValue As Decimal` (Manila current-month sum from `Inv_ShrinkageRecords`).
    *   Update `StockDashboardControl` to the author-selected **Two-Row Compact KPI Band**: Row 1 (`4` equal cards at `25%` width: `Total Active SKUs`, `Total Stock Value`, `Critical Stockout`, `Low-Stock Items`); Row 2 (`3` equal cards at `33.3%` width: `Near-Expiry Batches`, `Expired Batches`, `Monthly Shrinkage (PHT)`), verified under `VistaLayoutAuditor` `Strict` at `1280×720`.
*   **Shrinkage Label Clarity (`ShrinkageControl`):** Update section and form labels to `"Stock Out / Shrinkage (Reason)"`.

### 6. `VISTA.PointOfSale` Technical Design

*   **Live Search & Double-Click Quantity (`SalesCartControl`):** Add a `150ms` debounced WinForms timer on `txtSearch.TextChanged` (`Automatic Suggestion`) to refresh catalog matches live, and handle `dgvCart.CellDoubleClick` with a compact quantity prompt clamped to `[1, line.AvailableStock]` that recalculates cart totals immediately.
*   **Categorized `%`/`₱` Discount Calculator (`CartDiscountDialog`):** Add `cboCategory` (`Manual`, `Bulk / Wholesale`, `Seasonal Promo`, `Loyalty / Suki`, `Clearance / Damaged`) and `rdoAmount` (`₱`) / `rdoPercent` (`%`) radio buttons with live peso calculation (`Math.Round(_maxSubtotal * (pct / 100D), 2, MidpointRounding.ToEven)`), returning `DiscountAmount` and `DiscountCategory` (`CheckoutService`, `Pos_SalesTransactions`, and `CanonicalReceiptPayloadBuilder` stay unchanged; `DiscountCategory` is included in `Sys_ActivityLogs.Summary` on discounted checkouts).
*   **Reference Number Visibility (`DailySummaryControl` + `DailySummaryService`):** Add `RecentReferences As IReadOnlyList(Of DailySummaryReferenceRowDto)` (`TransactionNumber`, `ReceiptNumber`, `PaymentMethod`, `GatewayReferenceNumber`, `TotalAmount`, `OccurredAtUtc`) displayed in a compact `Period Reference Numbers` grid alongside Payment Breakdown and Top-5 Products inside `1280×720`.

--------------------------------------------------------------------------------

## Alternatives Considered

### Alternative A: Schema-Neutral `Activity Logs` via Union Query Over Existing Audit Columns

*   **Pros:** Keeps the database at 47 tables with zero `SchemaVersionVerifier` bump and zero changes to `VISTA.Procurement`, `VISTA.Inventory`, or `VISTA.PointOfSale`.
*   **Cons:** Cannot record logins, failed logins, account lockouts, logouts, password/role changes, or database backups because existing tables only store `CreatedBy`/`ModifiedBy`/`AuthorizedBy` on business rows.
*   **Reason for Rejection:** Rejected by author: capturing authentication events, user/role edits, and database backups requires a dedicated append-only `Sys_ActivityLogs` table.

### Alternative B: Keep Tax-Percentage Settings (`Pos_VatConfiguration`) Strictly in `VISTA.PointOfSale`

*   **Pros:** Preserves single-application write ownership on `Pos_VatConfiguration` and keeps `vista_acc` read-only on all `Pos_*` tables.
*   **Cons:** Group 8 panelists reviewing `VISTA.Accounting` cannot edit tax percentage rates (`VatRate`, `NonVatPercentageTaxRate`) inside the Accounting module.
*   **Reason for Rejection:** Rejected by author: Group 8 requires editable tax percentage settings in `VISTA.Accounting`; granting `vista_acc` `UPDATE` on `Pos_VatConfiguration` and enforcing identical open-period and `RowVersion` locks preserves multi-terminal concurrency.

### Alternative C: Require Local `mysqldump.exe` or `root` Credentials, or Exclude/Redact `Sys_UserAccounts` in Backups

*   **Pros:** Calling `mysqldump.exe` as `root` or skipping `Sys_UserAccounts` avoids writing pure-`MySqlConnector` SQL export logic and keeps password hashes out of backup files.
*   **Cons:** Storing `root` breaks least-privilege database isolation; client LAN laptops may not have XAMPP `mysqldump.exe` installed; excluding or redacting `Sys_UserAccounts` breaks `Pos_CashierShifts` foreign keys or blocks post-restore sign-in until manual SQL password resets are run.
*   **Reason for Rejection:** Rejected by author: `DatabaseBackupService` must use `vista_acc` credentials only with a pure-`MySqlConnector` fallback, exporting full `Sys_UserAccounts` rows alongside an explicit operator sensitivity warning and `Sys_ActivityLogs` audit entry.

### Alternative D: Single-Row 6-Card Strip or 5-Card Sub-Line Counters on `StockDashboardControl`

*   **Pros:** Preserves a single KPI row at the top of `StockDashboardControl` without reducing vertical space for the stock grid.
*   **Cons:** A 6-card single row narrows each card to `~160px`, risking currency truncation at `1280×720` / `150%` DPI under `VistaLayoutAuditor` `Strict`, while sub-line counters hide `Critical` and `Shrinkage` from top-level KPI headers during defense inspection.
*   **Reason for Rejection:** Rejected by author: the Two-Row Compact KPI Band keeps every metric (`Low`, `Critical`, `Monthly Shrinkage`) in a legible top-level card.

### Alternative E: Persist `DiscountCategory` on `Pos_SalesTransactions` / Official Receipts or Add Statutory Senior/PWD VAT-Exemption Overrides

*   **Pros:** Prints discount category labels directly on BIR Official Receipts and models statutory Senior/PWD VAT exemptions.
*   **Cons:** Alters frozen `Pos_SalesTransactions` / `Pos_OfficialReceipts` schemas and breaks `CanonicalReceiptPayloadBuilder` SHA-256 hash-chain compatibility.
*   **Reason for Rejection:** Rejected by author: keeping `CartDiscountDialog` as a `%`/`₱` calculator feeding `CartDiscountAmount` (logging `DiscountCategory` in `Sys_ActivityLogs`) preserves BIR receipt immutability.

### Alternative F: Implement Conflicting Panel Notes (`INVENTORY SET UNIT COST`, `ADD STOCK` in Inventory, `User Management` in POS, `Credit (Interest)`, Split-Tender `Down payment`, Box-to-Piece UOM, or `.NET Framework 4.8`)

*   **Pros:** Satisfies every literal line item on the proposal sheets without defense push-back.
*   **Cons:** Breaks FIFO batch valuation, `1200 Inventory`/`2010 AP` GL reconciliation, `vista_pos` least-privilege isolation, single-tender checkout/return/void contracts, or `.NET 10` / `MySqlConnector 2.6.2` / `QuestPDF 2026.5.0` dependencies.
*   **Reason for Rejection:** Rejected by author: core accounting, FIFO, security, and `.NET 10` invariants take precedence over conflicting proposal notes.

--------------------------------------------------------------------------------

## Non-Functional Requirements

*   **Security & Privacy:** `Sys_ActivityLogs` grants `INSERT` only to operational DB accounts (`vista_pur`, `vista_inv`, `vista_pos`), `SELECT` + `INSERT` to `vista_acc`, and enforces `BEFORE UPDATE`/`BEFORE DELETE` immutability triggers. `DatabaseBackupService` is restricted to `SuperAdmin` using `vista_acc` credentials only and presents an explicit sensitivity warning because the `.sql` export includes `Sys_UserAccounts` Argon2id hashes and BIR/financial records. `Owner` remains strictly read-only across mirrored `Tax Settings`, `Activity Logs`, and `Database Backup`.
*   **Performance & Latency:** POS live search debounces keystrokes at `150ms` with `CancellationTokenSource` cancellation on rapid typing. `ActivityLogsControl` bounds UI queries to `LIMIT 500` backed by `IX_Sys_ActivityLogs_OccurredAt (OccurredAt DESC, Id DESC)`. `DatabaseBackupService` uses `--single-transaction --skip-lock-tables` (or `IsolationLevel.ReadCommitted` in pure-`MySqlConnector` fallback) so active POS checkouts are never blocked by table locks.
*   **Rollout & Rollback:** `db/07_activity_logs.sql` is additive and gated by `SchemaVersionVerifier` (`MinRequiredMigrationCount = 7`) across all four executables. Rolling back requires reverting the `SchemaVersionVerifier` bump, dropping `Sys_ActivityLogs`, and revoking `UPDATE` on `Pos_VatConfiguration` from `vista_acc`, leaving all `47` existing tables intact.

--------------------------------------------------------------------------------

## Detailed Implementation Plan

### Target Files to Create/Modify

1.  **Database & Provisioning (`db/`, `scripts/`)**
    *   `db/07_activity_logs.sql` (**Create** — MariaDB Migration): Define `Sys_ActivityLogs` (`Id`, `OccurredAt`, `SourceApp`, `UserId`, `Username`, `UserRole`, `ActionType`, `EntityType`, `EntityId`, `Summary`, `MachineName`, `IsSuccess`), `IX_Sys_ActivityLogs_OccurredAt` and `IX_Sys_ActivityLogs_SourceAction`, immutability triggers `trg_sys_activitylogs_no_update` and `trg_sys_activitylogs_no_delete`, `INSERT` grants for `__VISTA_PUR_USER__`/`__VISTA_INV_USER__`/`__VISTA_POS_USER__`/`__VISTA_ACC_USER__`, `SELECT` grant for `__VISTA_ACC_USER__`, `UPDATE` grant on `Pos_VatConfiguration` for `__VISTA_ACC_USER__`, `INSERT IGNORE` granting `Accountant (7)` `POS_VAT_CONFIG` in `Sys_RolePermissions`, and `__SchemaMigrations` row `'07_activity_logs.sql'`.
    *   [`db/05_grants.sql`](../../db/05_grants.sql) (**Modify** — MariaDB Grants): Grant `UPDATE` on `Pos_VatConfiguration` to `__VISTA_ACC_USER__` for clean-install parity with `db/07_activity_logs.sql`.
    *   [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) (**Modify** — Provisioning Script): Add `07_activity_logs.sql` to the ordered SQL execution list with `__VISTA_*__` token substitution.

2.  **Shared Primitives & Parity (`shared-primitives/`, `scripts/`)**
    *   `shared-primitives/Security/ActivityLogWriter.vb` (**Create** — Shared Security Primitive): Define `ActivityLogEntry` DTO plus `WriteAutocommitAsync(factory, entry, ct)` (pre-session auth, logout, and DB backup events) and `InsertInTransactionAsync(connection, transaction, entry, ct)` (in-transaction operational writes).
    *   [`shared-primitives/Data/SchemaVersionVerifier.vb`](../../shared-primitives/Data/SchemaVersionVerifier.vb) (**Modify** — Startup Verifier): Bump `AppMinRequiredScript = "07_activity_logs.sql"` and `MinRequiredMigrationCount = 7`.
    *   [`shared-primitives/Security/AuthenticationService.vb`](../../shared-primitives/Security/AuthenticationService.vb) (**Modify** — Auth Service): Add optional `sourceApp As String = "VISTA"` parameter on `AuthenticateAsync` and `RotatePasswordAsync` to log login success, invalid password, lockout, disabled/disallowed-role block, and password rotation via `ActivityLogWriter.WriteAutocommitAsync`.
    *   [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1) (**Modify** — Manifest Audit): Register `Security\ActivityLogWriter.vb` in `$canonicalRelativePaths` (`34 -> 35` files) and run `-Sync` to propagate identical copies to all four `Shared/` folders.

3.  **`VISTA.Accounting` (`src/VISTA.Accounting/`)**
    *   `src/VISTA.Accounting/VISTA.Accounting/Services/AccountingVatSettingsService.vb` (**Create** — Application Service): Mirror `VISTA.PointOfSale` VAT settings updates (`SessionWriteGuard` + `POS_VAT_CONFIG` for `Accountant`/`Manager`/`SuperAdmin`, open `Acc_FinancialPeriods` `LOCK IN SHARE MODE`, `RowVersion` check, `0 < rate < 1` and BIR TIN validation, and in-transaction `Sys_ActivityLogs` write).
    *   `src/VISTA.Accounting/VISTA.Accounting/Services/DatabaseBackupService.vb` (**Create** — Application Service): Implement `SuperAdmin`-only export using `vista_acc` credentials (`mysqldump.exe --single-transaction --skip-lock-tables --skip-triggers --no-tablespaces` with pure-`MySqlConnector` `ReadCommitted` snapshot fallback exporting full `Sys_UserAccounts` rows and logging every export via `ActivityLogWriter.WriteAutocommitAsync`).
    *   `src/VISTA.Accounting/VISTA.Accounting/Repositories/ActivityLogStore.vb` (**Create** — Repository): Implement parameterized `LIMIT 500` filtered queries on `Sys_ActivityLogs` (`SourceApp`, `ActionType`, `Username`, Manila date range).
    *   `src/VISTA.Accounting/VISTA.Accounting/Controls/TaxSettingsControl.vb` (**Create** with `.Designer.vb` and `.resx` — WinForms Control): Render `IsVatRegistered`, `VatRate`, `NonVatPercentageTaxRate`, and BIR header fields; hide save controls for `Owner`.
    *   `src/VISTA.Accounting/VISTA.Accounting/Controls/ActivityLogsControl.vb` (**Create** with `.Designer.vb` and `.resx` — WinForms Control): Render read-only 500-row filtered `Sys_ActivityLogs` grid.
    *   `src/VISTA.Accounting/VISTA.Accounting/Controls/DatabaseBackupControl.vb` (**Create** with `.Designer.vb` and `.resx` — WinForms Control): Render `SuperAdmin`-only backup trigger with explicit credential/BIR sensitivity warning and `SaveFileDialog`.
    *   [`AccountingDtos.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Domain/AccountingDtos.vb), [`AccountingStoreInterfaces.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Repositories/AccountingStoreInterfaces.vb), [`VatReportingStore.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Repositories/VatReportingStore.vb), [`LedgerAndPeriodStore.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Repositories/LedgerAndPeriodStore.vb) (**Modify** — Domain & Repositories): Add `ActivityLogFilterDto`, `ActivityLogRowDto`, `UpdateAccountingVatSettingsRequest`, `DatabaseBackupResult`, and `GetAvailableFiscalYearsAsync()`.
    *   [`UserAdministrationService.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Services/UserAdministrationService.vb), [`AccountingServices.vb`](../../src/VISTA.Accounting/VISTA.Accounting/AccountingServices.vb), [`Program.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Program.vb) (**Modify** — Services & Composition): Log user/role/password mutations to `Sys_ActivityLogs` and wire new services/stores into DI and logout logging.
    *   [`BirTaxAndReliefCompositeControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/BirTaxAndReliefCompositeControl.vb), [`AuditAndAdminCompositeControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/AuditAndAdminCompositeControl.vb), [`FinancialOverviewControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/FinancialOverviewControl.vb) + [`.Designer.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/FinancialOverviewControl.Designer.vb), [`VatReturnControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/VatReturnControl.vb) + [`.Designer.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/VatReturnControl.Designer.vb), [`IncomeStatementControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/IncomeStatementControl.vb) + [`.Designer.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/IncomeStatementControl.Designer.vb) (**Modify** — Controls): Add `"Tax Settings"`, `"Activity Logs"`, and `"Database Backup"` sub-tabs; remove `btnRefresh` from `FinancialOverviewControl` (`F5` + auto-refresh); replace `numYear` with data-driven `cboYear` `DropDownList`s.
    *   [`LoginForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/LoginForm.vb), [`AccountingMainForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/AccountingMainForm.vb), [`AccountingManagerShellForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/AccountingManagerShellForm.vb), [`AccountingOwnerShellForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/AccountingOwnerShellForm.vb), [`AccountingSuperAdminShellForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/AccountingSuperAdminShellForm.vb), [`PreviewHarness.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Preview/PreviewHarness.vb) (**Modify** — Shells & Preview): Pass `"VISTA.Accounting"` to `AuthenticationService`, log sign-outs, and register new preview targets.
    *   [`AccountingServiceTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Services/AccountingServiceTests.vb), [`AccountingUiLayoutTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Controls/AccountingUiLayoutTests.vb), [`AccountingDbContractTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Database/AccountingDbContractTests.vb), [`AccountingCujTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Database/AccountingCujTests.vb) (**Modify** — Tests): Add unit, backup-snapshot, layout, negative-grant, and CUJ tests for VAT mirror, Activity Logs, DB Backup, and data-driven Year dropdowns.

4.  **`VISTA.Procurement` (`src/VISTA.Procurement/`)**
    *   [`ProcurementShellHelper.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementShellHelper.vb), [`ProcurementMainForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementMainForm.vb), [`ProcurementManagerShellForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementManagerShellForm.vb), [`ProcurementOwnerShellForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementOwnerShellForm.vb), [`LoginForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/LoginForm.vb) (**Modify** — Forms & Auth): Rename `"Goods Receiving"` to `"Receiving"`, wire `F5` refresh, pass `"VISTA.Procurement"` to auth, and log sign-outs to `Sys_ActivityLogs`.
    *   [`PurchasingDashboardControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/PurchasingDashboardControl.vb) + [`.Designer.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/PurchasingDashboardControl.Designer.vb), [`PurchaseOrderListControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/PurchaseOrderListControl.vb) + [`.Designer.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/PurchaseOrderListControl.Designer.vb), [`GoodsReceivingControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/GoodsReceivingControl.vb) + [`.Designer.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/GoodsReceivingControl.Designer.vb), [`AccountsPayableControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/AccountsPayableControl.vb) + [`.Designer.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/AccountsPayableControl.Designer.vb), [`VendorDirectoryControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/VendorDirectoryControl.vb) + [`.Designer.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/VendorDirectoryControl.Designer.vb), [`VendorCatalogControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/VendorCatalogControl.vb) + [`.Designer.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/VendorCatalogControl.Designer.vb), [`VendorEditorDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/VendorEditorDialog.vb) + [`.Designer.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/VendorEditorDialog.Designer.vb), [`PurchaseOrderEditorDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/PurchaseOrderEditorDialog.vb) + [`.Designer.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/PurchaseOrderEditorDialog.Designer.vb), [`PreviewHarness.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Preview/PreviewHarness.vb) (**Modify** — UI Controls & Dialogs): Rename visible `"Vendor"` labels to `"Supplier"`, remove visible `btnRefresh` buttons, add `cboSupplier` filter + typed `SortMode.Programmatic` sorting + `"Print Selected PO..."` PDF action on `PurchaseOrderListControl`, and update preview harness keys.
    *   [`PurchaseOrderService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/PurchaseOrderService.vb), [`GoodsReceivingService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/GoodsReceivingService.vb) (**Modify** — Services): Record PO submit/receive actions in `Sys_ActivityLogs` inside existing intake/submit transactions.
    *   [`ProcurementServiceTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Services/ProcurementServiceTests.vb), [`ProcurementUiLayoutTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Controls/ProcurementUiLayoutTests.vb), [`ProcurementDbContractTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Database/ProcurementDbContractTests.vb), [`ProcurementCujTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Database/ProcurementCujTests.vb) (**Modify** — Tests): Add tests for typed PO sorting, Supplier filtering, single-PO PDF, `"Supplier"`/`"Receiving"` UI labels, and `Sys_ActivityLogs` writes.

5.  **`VISTA.Inventory` (`src/VISTA.Inventory/`)**
    *   [`InventoryEnums.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Domain/InventoryEnums.vb), [`InventoryDtos.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Domain/InventoryDtos.vb), [`StockDashboardService.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Services/StockDashboardService.vb) (**Modify** — Domain & Service): Add `DashboardFilterMode.Critical`, `CriticalStockCount`, non-critical `LowStockCount`, and `MonthlyShrinkageValue` to `StockDashboardDto`.
    *   [`StockDashboardControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/StockDashboardControl.vb) + [`.Designer.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/StockDashboardControl.Designer.vb), [`ShrinkageControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/ShrinkageControl.vb) + [`.Designer.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/ShrinkageControl.Designer.vb), [`PreviewHarness.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Preview/PreviewHarness.vb) (**Modify** — UI Controls): Implement Two-Row Compact KPI Band (4 cards Row 1, 3 cards Row 2 incl. `Monthly Shrinkage (PHT)`) and clarify `ShrinkageControl` labels as `"Stock Out / Shrinkage (Reason)"`.
    *   [`ShrinkageService.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Services/ShrinkageService.vb), [`InventoryAuditService.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Services/InventoryAuditService.vb), [`LoginForm.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Forms/LoginForm.vb) (**Modify** — Services & Auth): Pass `"VISTA.Inventory"` to auth and record shrinkage/audit writes in `Sys_ActivityLogs`.
    *   [`InventoryServiceTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Services/InventoryServiceTests.vb), [`InventoryUiLayoutTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Controls/InventoryUiLayoutTests.vb), [`InventoryDbContractTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Database/InventoryDbContractTests.vb), [`InventoryCujTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Database/InventoryCujTests.vb) (**Modify** — Tests): Add tests for `Low` vs `Critical` classification, `MonthlyShrinkageValue`, Two-Row KPI layout, and `Sys_ActivityLogs`.

6.  **`VISTA.PointOfSale` (`src/VISTA.PointOfSale/`)**
    *   `src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CartQuantityPromptDialog.vb` (**Create** with `.Designer.vb` and `.resx` — WinForms Dialog): Compact numeric quantity modal launched on `dgvCart.CellDoubleClick`, bounded to `[1, AvailableStock]`.
    *   [`PosDtos.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosDtos.vb), [`PosStoreInterfaces.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosStoreInterfaces.vb), [`PosCatalogAndSalesStore.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosCatalogAndSalesStore.vb), [`DailySummaryService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/DailySummaryService.vb) (**Modify** — Domain, Store & Service): Add `DailySummaryReferenceRowDto` and `RecentReferences` query (`TransactionNumber`, `ReceiptNumber`, `PaymentMethod`, `GatewayReferenceNumber`, `TotalAmount`, `OccurredAtUtc`).
    *   [`SalesCartControl.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/SalesCartControl.vb) + [`.Designer.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/SalesCartControl.Designer.vb), [`CartDiscountDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CartDiscountDialog.vb) + [`.Designer.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CartDiscountDialog.Designer.vb), [`DailySummaryControl.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/DailySummaryControl.vb) + [`.Designer.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/DailySummaryControl.Designer.vb), [`PreviewHarness.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Preview/PreviewHarness.vb) (**Modify** — UI Controls & Dialogs): Add `150ms` debounced `txtSearch_TextChanged` live filtering, `dgvCart.CellDoubleClick` -> `CartQuantityPromptDialog`, `DiscountCategory` + `%`/`₱` mode in `CartDiscountDialog`, and `Period Reference Numbers` grid on `DailySummaryControl`.
    *   [`CheckoutService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/CheckoutService.vb), [`SalesReturnService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/SalesReturnService.vb), [`VoidTransactionService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/VoidTransactionService.vb), [`LoginForm.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/LoginForm.vb) (**Modify** — Services & Auth): Pass `"VISTA.PointOfSale"` to auth and record checkout (with `DiscountCategory` in `Summary` if discounted), return, and void events in `Sys_ActivityLogs`.
    *   [`PosServiceTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Services/PosServiceTests.vb), [`PosUiLayoutTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Controls/PosUiLayoutTests.vb), [`PosDbContractTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Database/PosDbContractTests.vb), [`PosCujTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Database/PosCujTests.vb) (**Modify** — Tests): Add tests for `%`/`₱` `CartDiscountDialog` rounding, `DailySummaryControl` reference numbers, `dgvCart` double-click bounds, and `Sys_ActivityLogs`.

7.  **Living Documentation Synchronization (`docs/designs/`)**
    *   Synchronize [`vista_schema_ddl.md`](./vista_schema_ddl.md), [`vista_4app_architecture.md`](./vista_4app_architecture.md), [`vista_accounting.md`](./vista_accounting.md), [`vista_procurement.md`](./vista_procurement.md), [`vista_inventory.md`](./vista_inventory.md), [`vista_pos.md`](./vista_pos.md), [`docs/README.md`](../README.md), and [`SITEMAP.md`](./SITEMAP.md).

### Verification Plan

Run all five mandatory PowerShell gates from the repository root after implementation:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/verify_shared_primitives.ps1
powershell -ExecutionPolicy Bypass -File scripts/build_all.ps1
powershell -ExecutionPolicy Bypass -File scripts/test_all.ps1 -IncludeCuj
powershell -ExecutionPolicy Bypass -File scripts/preview_ui.ps1
powershell -ExecutionPolicy Bypass -File scripts/verify_docs_links.ps1
```

*   **Shared Primitives & Strict Flags ([`verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1)):** `35/35` SHA-256 parity across `shared-primitives/` and all 4 `Shared/` trees, `OptionStrict On` / `TreatWarningsAsErrors true`, zero cross-solution `<ProjectReference>` links.
*   **All-Solution Release Build ([`build_all.ps1`](../../scripts/build_all.ps1)):** All 4 `.slnx` solutions compile in `Release` with `0` errors and `0` warnings.
*   **Offline Unit, Coverage & Live MariaDB CUJ Suites ([`test_all.ps1`](../../scripts/test_all.ps1)):** `100%` passing (`0` failed, `0` skipped) against `vista_test`, maintaining `>= 90%` branch coverage on `Calculators/` and `>= 85%` statement coverage on `Services/` and `Shared/`, including negative grant checks (`Sys_ActivityLogs` immutability and `Pos_VatConfiguration` permissions).
*   **Automated UI Layout & Visual Critic ([`preview_ui.ps1`](../../scripts/preview_ui.ps1)):** `0` `VistaLayoutAuditor` `Strict` violations at `1280×720` across all updated screens (validating `PurchaseOrderListControl` sort glyphs, `StockDashboardControl` Two-Row KPI Band, `DailySummaryControl` reference grid, and new `VISTA.Accounting` sub-tabs).
*   **Documentation & Link Hygiene ([`verify_docs_links.ps1`](../../scripts/verify_docs_links.ps1)):** `0` broken relative links/anchors, `0` bare concrete file paths in `docs/designs/vista_*.md`, complete `SITEMAP.md` registration, and clean `git status --short`.

--------------------------------------------------------------------------------

*Drafted with EGM*
