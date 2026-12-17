# VISTA Capstone Evaluation Readiness & 4-Phase Upgrade

*   **Author:** Max Sainz
*   **Status:** Implemented
*   **Date:** 2026-12-09

--------------------------------------------------------------------------------

## Overview

This design covers a 4-phase upgrade for **VISTA**, a 4-executable `.NET 10` Visual Basic .NET Windows Forms agricultural retail ERP (`VISTA.Procurement`, `VISTA.Inventory`, `VISTA.PointOfSale`, and `VISTA.Accounting`) that coordinates solely through centralized XAMPP MariaDB (`vista_central`) with zero shared custom DLLs, zero cross-solution `<ProjectReference>` links, and zero inter-process communication.

The upgrade prepares VISTA for its **Jan 25–29, 2027** academic capstone defense (with a **Jan 17, 2027** feature freeze and **Jan 18–24, 2027** reserved for QA and defense rehearsals) across three evaluator groups:

1. **Accountant Evaluators:** Require a complete double-entry General Ledger (`Debit = Credit`) accounting cycle—Chart of Accounts, automatic operational journal postings across all 4 executables, manual Adjusting Entries, General Journal and Account Ledger views, Unadjusted/Adjusted/Post-Closing Trial Balances, articulating Income Statement, Balance Sheet (`Assets = Liabilities + Equity`), Indirect Statement of Cash Flows, Period Closing Entries into Retained Earnings, and `0–30 / 31–60 / 61–90 / 90+` AR/AP aging schedules.
2. **Professor / IT Evaluators:** Require a live, testable sandbox e-wallet / Philippine QR standard (`QRPh`) checkout (Xendit Invoices & Refunds API `GCASH`/`PAYMAYA`/`QRPH` behind `IPaymentGatewayClient`) with gateway reference persistence and failure recovery, alongside existing RBAC and Bureau of Internal Revenue (`BIR`) Official Receipt (`OR`) integrity controls.
3. **Store Operators:** Require simpler screen ergonomics (one primary action per screen, secondary tools placed in an `"Export / Tools"` menu), an actionable top-bar notification bell per app, cashier shift Open/Close cash-drawer accountability (`X-Reading` mid-shift cash check, `Z-Reading` end-of-shift close report, and `Cash Short/Over`), and standardized A4 `QuestPDF` reports across all 4 executables.

| Roadmap Phase | Execution Window | Core Deliverables |
| :--- | :--- | :--- |
| **Phase 1: Double-Entry GL, Shifts & Period Close** | Weeks 1–3 (Dec 8–28, 2026) | [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql), shared GL primitives, cross-app GL auto-posting, `Pos_CashierShifts` (`X-Reading`/`Z-Reading`), Trial Balances, Balance Sheet, Indirect Cash Flow, AR/AP Aging, Period/Year-End Close, `2550M`/`2550Q`/`2551Q` GL clearing. |
| **Phase 4: Live Sandbox E-Wallet & Recovery** *(pulled ahead)* | Week 4 (Dec 29, 2026–Jan 4, 2027) | `Pos_PaymentIntents`, Xendit Invoices & Refunds (`GCASH`, `PAYMAYA`, `QRPH`), lock-free `2.5s` async polling, `PaidUnreconciled` (`2190`) recovery, two-phase `RefundingUnreconciled` / `RefundingVoid` handling, and manager `Pending` override. |
| **Phase 3: Composite UX, Notification Bell & Shared PDFs** | Week 5 (Jan 5–11, 2027) | `4–6` top-level tabs per app with `"Export / Tools"` overflow, shared `NotificationBellControl`, shared `VistaA4ReportTemplate` + `ReportPreviewDialog` (Tier-1 Accounting statements & POS `Z-Reading`; Tier-2 Procurement/Inventory PDFs). |
| **Week 6 Verification & Defense Rehearsals** | Jan 12–24, 2027 (Freeze Jan 17) | [`scripts/seed_defense_demo.ps1`](../../scripts/seed_defense_demo.ps1), all 5 automated verification gates (`-IncludeCuj`, `Strict` + Layer-2 layout audit), [`vista_adversarial_desktop_qa.md`](vista_adversarial_desktop_qa.md), and timed 20-minute defense rehearsals. |

## The Problem

Today, VISTA records operational sub-ledgers—purchase orders and accounts payable (`Pur_AccountsPayable`), FIFO stock batches (`Inv_StockBatches`), POS sales, returns, and *utang* credit (`Pos_SalesTransactions`, `Pos_CreditAccounts`), and flat tax/P&L aggregates (`Acc_RevenueRecords`, `Acc_ExpenseRecords`)—plus Bureau of Internal Revenue (`BIR`) VAT filings (`2550M` monthly VAT return, `2550Q` quarterly VAT return, `2551Q` quarterly 3% non-VAT percentage tax return) and `RELIEF` (`SLS` Summary List of Sales / `SLP` Summary List of Purchases) exports in `VISTA.Accounting`. However, it lacks a double-entry General Ledger, Trial Balances, Balance Sheet, Statement of Cash Flows, cashier shift cash-drawer accountability, live online e-wallet checkout, and cross-app A4 PDF reporting or unified alerts.

Seven concrete risks in the current codebase must be solved together rather than patched piecemeal:

1. **Dual-Ledger P&L vs. GL Divergence:** `IncomeStatementService` and `FinancialDashboardService` currently aggregate `Acc_RevenueRecords` and `Acc_ExpenseRecords` (`Category IN ('Shrinkage', 'Operating')`). Adding double-entry GL postings for Inventory Audit Variances, Cash Short/Over, and manual Adjusting Entries (such as Depreciation or Accrued Utilities) would make an Income Statement reading only `Acc_RevenueRecords`/`Acc_ExpenseRecords` disagree with Balance Sheet Retained Earnings and Cash Flow Net Income.
2. **Sub-Ledger Valuation Drift (`v_InventoryValuation` vs. GL `1200 Inventory`):** [`db/02_views.sql`](../../db/02_views.sql) excludes expired batches from `v_InventoryValuation` as soon as Manila midnight passes (before any expiry write-off transaction is posted), while [`GoodsReceivingService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/GoodsReceivingService.vb) (`PurchasePriceCalculator.ComputeBatchUnitCost`) rounds `Inv_StockBatches.UnitCost` to 4 decimal places (`Round(100 / 1.12, 4) = 89.2857`) even though `VatableSales` and `VatAmount` sum to a 2-decimal `grossLineTotal`. Without explicit 2-decimal GL cost tracking on `Inv_StockBatches` and `Inv_SaleCogs`, intake, partial returns, and final-unit depletion drift from GL `1200 Inventory` by cumulative centavos.
3. **Missing Period-Lock Guards on AP & *Utang* Payments:** Neither [`AccountsPayableService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/AccountsPayableService.vb) (`RecordPaymentAsync`) nor [`CreditManagementService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/CreditManagementService.vb) (`RecordPaymentAsync`) currently locks `Acc_FinancialPeriods`. Once they post GL entries, payments could alter closed-period balances.
4. **Cross-App Lock Contention on a Singleton Journal Sequence:** Locking one global sequence row (`FOR UPDATE`) across all 4 apps would serialize or deadlock (`1213`/`1205`) POS checkouts, Procurement intake, Inventory write-offs, and Accounting entries under `innodb_lock_wait_timeout = 5` ([`scripts/provision_db.ps1`](../../scripts/provision_db.ps1)).
5. **Distributed Payment Failure (Gateway Paid, Local DB Fails):** `DefaultCommandTimeout=10` and `innodb_lock_wait_timeout = 5` prohibit holding a MariaDB transaction open during 30–180 second external gateway polling. Releasing DB locks creates a failure window where the gateway confirms `PAID` and local `CheckoutService` then fails due to stock depletion, price change, or DB timeout.
6. **Governance Gates Blocking Phase 1 & Phase 3:** [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1) enforces a 25-file manifest and restricts `QuestPDF` to `VISTA.Accounting`; [`scripts/test_all.ps1`](../../scripts/test_all.ps1) enforces `>= 90%` branch coverage on `*.Calculators.*` and `>= 85%` line coverage on `*.Services.*` and `$pureSharedCoveredClasses`; and [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) (`Strict`, running `VistaLayoutAuditor` and Layer-2 visual review per [`vista_design_system.md`](vista_design_system.md)) audits every screen at `1280×720` and `1920×1080` and modals at `<= 960×640`.
7. **5-Week Holiday Compression:** Dec 8, 2026 to Jan 17, 2027 spans 28–30 coding days across Christmas and New Year for one primary developer, requiring composite tabbed views instead of adding top-level sidebar navigation tabs, early Week 1 Day 1 gateway verification, pulling Phase 4 ahead of Phase 3, and a clear Week 5 Tier-1/Tier-2 cut-line.

## Goals

*   **Immutable Double-Entry GL Foundation:** Deliver double-entry GL tables (`Acc_ChartOfAccounts`, `Acc_JournalSequences`, `Acc_JournalEntries`, `Acc_JournalEntryLines`) with `BEFORE UPDATE`/`BEFORE DELETE` immutability triggers, period-lock guards, and least-privilege grants across all 4 DB accounts in [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql), gated at startup by [`SchemaVersionVerifier.vb`](../../shared-primitives/Data/SchemaVersionVerifier.vb) (originally `MinRequiredMigrationCount = 6`, `AppMinRequiredScript = "06_gl_and_shifts.sql"`; since bumped to `9` / `"09_cross_module_hardening.sql"` in Wave 2).
*   **Atomic Cross-App GL Auto-Posting:** Post balanced (`Dr = Cr`) journal entries atomically inside existing transactions across `VISTA.Procurement` (receiving + `Pur_AccountsPayablePayments` Cash/Bank settlement), `VISTA.Inventory` (expiry write-offs + `InventoryAuditService` variances), `VISTA.PointOfSale` (sales, returns, voids, shift Cash Short/Over, and *utang* settlements), and `VISTA.Accounting` (operating expenses, VAT/`2551Q` tax clearing, Adjusting Entries, Opening Balances, Closing Entries), with exact 2-decimal `GL 1200 Inventory` parity.
*   **Complete Accounting Cycle & Articulation:** Deliver manual Adjusting Entries (insert-only, blocked on sub-ledger control accounts `1120`, `1200`, `2010`), General Journal/Account Ledger views, Unadjusted/Adjusted/Post-Closing Trial Balances, GL-backed Income Statement (`OwnerDashboardControl` / `FinancialOverviewControl` / `IncomeStatementControl`), Balance Sheet (`Assets = Liabilities + Equity`), Indirect Statement of Cash Flows reconciling to `Ending Cash (1010 + 1020 + 1030)` to the exact centavo, Period Closing Entries, `0–30 / 31–60 / 61–90 / 90+` AR/AP Aging schedules, and a Sub-Ledger Reconciliation strip and modal.
*   **Cashier Shift Accountability:** Enforce `Pos_CashierShifts` Open/Close (`1` open shift per `TerminalId`), `X-Reading` mid-shift cash summary, `Z-Reading` end-of-shift PDF, `ExpectedCash`/`CashVariance` snapshots, cross-shift void blocking, and `Cash Short/Over` GL posting.
*   **Live Sandbox E-Wallet Checkout & Failure Recovery:** Implement `Pos_PaymentIntents` against Xendit Invoices & Refunds (`GCASH`, `PAYMAYA`, `QRPH`) with lock-free async polling, browser fallback, gateway expiry/manager-override close rules, `PaidUnreconciled` `2190` recovery (retry checkout or gateway/cash refund), and two-phase `VoidTransactionService` e-wallet voids (`RefundingVoid`).
*   **Composite UX Declutter, Notification Bell & Shared A4 PDFs:** Consolidate each app to `4–6` top-level sidebar navigation tabs with 1 green primary CTA and `"Export / Tools"` overflow, add shared code-only `NotificationBellControl` + `NotificationItemDto` across all 4 apps, and generalize `QuestPDF` via shared `VistaA4ReportTemplate.vb` + `ReportPreviewDialog.vb` (protecting the Jan 17 freeze with Tier-1 mandatory `VISTA.Accounting` financial statements + POS `Z-Reading` PDF + `NotificationBellControl`, and Tier-2 secondary operational PDFs in Procurement/Inventory).
*   **Deterministic Defense Readiness & All 5 Verification Gates:** Ship [`scripts/seed_defense_demo.ps1`](../../scripts/seed_defense_demo.ps1) (`IsVatRegistered = 1` + `2026 -> 2027` receipt rollover check while keeping [`db/04_seed.sql`](../../db/04_seed.sql) baseline CUJ tests clean) and pass all 5 automated gates ([`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1), [`scripts/build_all.ps1`](../../scripts/build_all.ps1), [`scripts/test_all.ps1`](../../scripts/test_all.ps1) `-IncludeCuj`, [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1), [`scripts/verify_docs_links.ps1`](../../scripts/verify_docs_links.ps1)) plus [`vista_adversarial_desktop_qa.md`](vista_adversarial_desktop_qa.md) before defense.

## Non-Goals

*   Senior Citizen / PWD 20% VAT-exempt POS discount (deferred beyond the Jan 2027 defense due to BIR receipt disclosure, `SalesReturnService` proration, and `2550M/Q` impact).
*   Bulk-sack-to-kilo repacking (retain `Integer` discrete retail units; repacked goods stay separate SKUs).
*   Partial multi-delivery purchase orders (supplier debit memos were originally deferred here, then implemented in Wave 1 [`db/08_procurement_closed_loop.sql`](../../db/08_procurement_closed_loop.sql) via `Pur_VendorReturns`/`Pur_VendorReturnLines`).
*   Split tender checkouts (combining Cash + GCash in a single transaction).
*   10-year receipt archival (`Pos_ArchivalSession`, `*Archive`), multi-branch sync, or merging the 4 standalone WinForms executables into a single monolith or shared custom DLL.

## Open Questions

*   *All design questions resolved:* Xendit Invoices & Refunds (`XenditGatewayClient` behind `IPaymentGatewayClient`) was activated as the Week 4 sandbox gateway; `VISTA.Accounting` uses compact `32px` inline segmented switchers inside `General Ledger` and `Financial Statements` to stay safely within `AccountingOwnerShellForm`'s `567px` vertical budget; and [`scripts/test_all.ps1`](../../scripts/test_all.ps1) adds only pure non-UI classes (`GlAccountCodes`, `JournalPostingBuilder`, `ReportDocumentSpec`, `ReportPdfResult`, `VistaA4ReportTemplate`, `NotificationItemDto`) to `$pureSharedCoveredClasses` (WinForms `Shared.UI` controls are already outside `Test-CoberturaGate`'s filter).

## Critical User Journeys (CUJs)

### CUJ 1: Cross-App Atomic Double-Entry GL Posting & Accounting Cycle Close

*   **Given**: `vista_central` has run [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql)–[`db/09_cross_module_hardening.sql`](../../db/09_cross_module_hardening.sql) (`SchemaVersionVerifier` at `9`), `Acc_ChartOfAccounts` holds the seeded accounts (`AllowManualEntry = 0` on `1120`, `1200`, `2010`; `1` on `1030`), and `2026-12` / `2027-01` periods and `Acc_JournalSequences` are open.
*   **When**: Procurement receives inventory and records an AP bank payment; Inventory records an audit variance and an expiry write-off; POS completes a Cash sale and a partial restocked return; and Accountant posts an Adjusting Entry, files `2550M`, inspects Trial Balances, Income Statement, Balance Sheet, Cash Flow, AR/AP Aging, and Sub-Ledger Reconciliation, and closes the period/fiscal year.
*   **Then**: Every operational event atomically writes a balanced (`Dr = Cr`), immutable `Acc_JournalEntries` + `Acc_JournalEntryLines` record using its `(SourceApp, FiscalYear)` sequence; `GL 1200 Inventory` matches `SUM(Inv_StockBatches.RemainingGlCost) WHERE QuantityRemaining > 0` to the exact centavo; Adjusting Entries reject `1120`/`1200`/`2010` and closed periods; Trial Balances balance; Balance Sheet satisfies `Assets = Liabilities + Equity`; and Indirect Cash Flow reconciles Net Income + non-cash/working-capital/investing/financing deltas to `Ending Cash (1010 + 1020 + 1030)` to the exact centavo.

### CUJ 2: Cashier Shift Open/Close Accountability, X/Z-Reading & AP/AR Aging

*   **Given**: Terminal `POS-01` has no active shift, `Pos_CashierShifts` enforces at most one open shift per `TerminalId` via `ActiveTerminalId`, and an existing unpaid `Credit` sale exists for a blocked *utang* customer alongside a partial AP payment history in `Pur_AccountsPayablePayments`.
*   **When**: Cashier opens a shift with an `OpeningFloat`, completes Cash sales, records an *utang* Cash collection, processes a same-shift Cash void and a prior-shift Cash return (while cross-shift voids are blocked), views `X-Reading`, closes the shift with counted cash (`Z-Reading`), and Accountant/Procurement/POS inspect AR/AP Aging (`0–30 / 31–60 / 61–90 / 90+`).
*   **Then**: All POS writes acquire `Pos_CashierShifts (LOCK IN SHARE MODE, Status = Open)`; `ExpectedCash` reflects exact shift cash inflows minus shift cash returns/refunds; closing persists `ExpectedCash`/`ClosingFloat`/`CashVariance` and posts `Cash Short/Over (6080)` to GL when non-zero; AR aging anchors to the originating unpaid `Pos_SalesTransactions.TransactionDate`; and AP aging reflects `Pur_AccountsPayablePayments` `Cash`/`BankTransfer` settlements as of the query date.

### CUJ 3: Live Sandbox E-Wallet/QRPh Checkout, Timeout Expiry & `PaidUnreconciled` Recovery

*   **Given**: `PaymentGateway:SecretKey` is configured in gitignored `appsettings.json` (lazily validated on e-wallet checkout), an active shift is open on `POS-01`, and `Pos_PaymentIntents` enforces `RowVersion` optimistic concurrency.
*   **When**:
    1. Cashier starts a GCash/`QRPh` checkout, opens the payment URL or scans QR in `EWalletPaymentDialog`, and completes sandbox authorization while async polling runs (`2.5s` interval) without holding MariaDB locks.
    2. Separately, a `Paid` intent encounters a simulated local DB failure (`PaidUnreconciled`), and the operator triggers Retry Checkout or two-phase `RefundingUnreconciled -> Refunded` / manager-confirmed cash refund in `Transactions`; or an abandoned `Pending` intent past `ExpiresAt` encounters an unreachable gateway at shift close.
*   **Then**: Normal checkout commits `Paid -> Completed` (`UNIQUE KEY` on `Pos_SalesTransactions.PaymentIntentId`) and posts `Dr 1030 E-Wallet Clearing`; `PaidUnreconciled` posts `Dr 1030 / Cr 2190`, retrying debits `2190` so `1030` is debited once, and two-phase `RefundingUnreconciled` validates preconditions before calling the gateway refund API (permitting stranded `RefundingUnreconciled`/`RefundingVoid` resumption); `Pending` cancel at shift close provides a manager-authorized override persisting `AuthorizedBy`, `OverrideReason`, and `CancelledAt` on `Pos_PaymentIntents` while `Paid`/`PaidUnreconciled`/`RefundingUnreconciled`/`RefundingVoid` strictly block shift close.

### CUJ 4: Composite Tabbed UX Declutter, Actionable Notification Bell & Cross-App Shared A4 PDFs

*   **Given**: All 4 executables enforce `1280×720` (`100%` and `150%` DPI) under `VistaLayoutAuditor` (`Strict`), [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1) registers the updated shared-primitives manifest and `QuestPDF` allowance, and each app exposes `4–6` top-level sidebar navigation tabs with 1 green primary CTA and an `"Export / Tools"` overflow menu.
*   **When**: Operators sign into any of the 4 apps, click an item in the top-bar `NotificationBellControl`, generate Tier-1 A4 PDFs (`VISTA.Accounting` statements and `VISTA.PointOfSale` `Z-Reading`) via shared `VistaA4ReportTemplate.vb` + `ReportPreviewDialog.vb`, and run [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1).
*   **Then**: Clicking a bell notification navigates directly to the relevant composite tab/sub-tab; shared A4 PDFs render non-empty `%PDF-` files from `ReportDocumentSpec` without duplicating `.resx` preview dialogs; and all 4 executables pass `VistaLayoutAuditor` (`Strict`) and Layer-2 visual review with zero horizontal scrollbars or clipped labels.

## Technical Plan (Architecture)

### 1. System Topology & Shared Primitives (`25 -> 34` Capstone, `35` Current Canonical Files)

The four executables (`VISTA.Procurement`, `VISTA.Inventory`, `VISTA.PointOfSale`, and `VISTA.Accounting`) remain independent `.NET 10` WinForms processes with zero cross-solution `<ProjectReference>` links, zero shared custom DLLs, and zero inter-process communication. All cross-module coordination runs through parameterized `MySqlConnector 2.6.2` `ReadCommitted` transactions against MariaDB `vista_central`.

```mermaid
flowchart LR
    Pur["VISTA.Procurement (vista_pur)"] --> DB[("MariaDB vista_central + db/06_gl_and_shifts.sql")]
    Inv["VISTA.Inventory (vista_inv)"] --> DB
    Pos["VISTA.PointOfSale (vista_pos)"] --> DB
    Acc["VISTA.Accounting (vista_acc)"] --> DB
    Pos -- "HTTPS JSON (No DB Lock Held)" --> GW["Xendit Sandbox (GCASH / PAYMAYA / QRPH)"]
```

To share GL account constants, balanced journal construction, `PaymentMethod` enums, A4 PDF rendering, and alert bell UI without introducing a shared DLL, `shared-primitives/` expanded from `25` to `34` canonical files in Capstone (and to **`35`** with [`ActivityLogWriter.vb`](../../shared-primitives/Security/ActivityLogWriter.vb) in Proposal Reconciliation), mirrored into all four `Shared/` folders using `Global.VISTA.Shared.*` namespaces and verified by SHA-256 parity in [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1):

*   **`Enums\PaymentMethod.vb` (`Global.VISTA.Shared.Enums`):** Promoted from [`PosEnums.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosEnums.vb) and [`AccountingEnums.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Domain/AccountingEnums.vb) (`Cash = 1`, `GCash = 2`, `BankTransfer = 3`, `Credit = 4`), removing both local duplicates to prevent type ambiguity.
*   **`Finance\GlAccountCodes.vb` & `Finance\JournalPostingBuilder.vb` (`Global.VISTA.Shared.Finance`):** Canonical Chart of Accounts constants (`1010`–`6080`) and pure `Decimal` (`MidpointRounding.ToEven`) balanced entry builder asserting `SUM(Debit) = SUM(Credit)`, `Debit >= 0`, `Credit >= 0`, and `NOT (Debit > 0 AND Credit > 0)` before any SQL `INSERT`.
*   **`Exporting\ReportDocumentSpec.vb`, `Exporting\ReportPdfResult.vb`, & `Exporting\VistaA4ReportTemplate.vb` (`Global.VISTA.Shared.Exporting`):** Shared A4 PDF document specification, result DTO (promoted out of `AccountingDtos.vb`), and `QuestPDF 2026.5.0` renderer (`QuestPDF.Settings.License = LicenseType.Community` set once in `Shared Sub New()`), reusing `ManilaBusinessClock.ToManila` plus inline filename sanitization (consumed by [`QuestPdfReportExporter.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Exporting/QuestPdfReportExporter.vb) and the other 3 module PDF exporters).
*   **`UI\NotificationItemDto.vb`, `UI\NotificationBellControl.vb`, & `UI\ReportPreviewDialog.vb` (`Global.VISTA.Shared.UI`):** Code-only (zero `.resx`) shared UI primitives so all four executables render alerts and A4 PDF previews uniformly without duplicating `.resx` forms.

Governance scripts update in lockstep:
*   [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1) expanded `$canonicalRelativePaths` to `34` files (now `35`) and permits `QuestPDF 2026.5.0` across all 4 executables.
*   [`scripts/test_all.ps1`](../../scripts/test_all.ps1) appends exact pure class names (`GlAccountCodes`, `JournalPostingBuilder`, `ReportDocumentSpec`, `ReportPdfResult`, `VistaA4ReportTemplate`, `NotificationItemDto`) to `$pureSharedCoveredClasses` (`>= 85%` line coverage), enforces `>= 85%` on each app's `NotificationQueryService` and new GL/Shift/Payment services, and relies on `Test-CoberturaGate`'s existing filter (which skips `Shared.UI` WinForms controls `NotificationBellControl` and `ReportPreviewDialog` without needing new UI exclusion rules) while unit-testing `VistaA4ReportTemplate` via `ReportDocumentSpec` and non-empty `%PDF-` output.
*   [`SchemaVersionVerifier.vb`](../../shared-primitives/Data/SchemaVersionVerifier.vb) bumped `MinRequiredMigrationCount = 6` / `AppMinRequiredScript = "06_gl_and_shifts.sql"` in Capstone (now `9` / `"09_cross_module_hardening.sql"`) so binaries fail fast (`Exit 2`) against an un-migrated database.

### 2. Database Migration ([`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql)), Schema, Triggers & Grants

[`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) executes [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql) strictly **after** [`db/05_grants.sql`](../../db/05_grants.sql) (`01..09` numeric order with subsequent `07`–`09` migrations) with `__VISTA_*__` token substitution:

#### New Tables & Additive Columns ([`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql))

| Table / Target | Columns, Types, Nullability, Constraints & Generated Keys |
| :--- | :--- |
| **`Acc_ChartOfAccounts`** | `Id INT AUTO_INCREMENT PK`, `AccountCode VARCHAR(16) NOT NULL UNIQUE`, `AccountName VARCHAR(120) NOT NULL`, `AccountType ENUM('Asset','Liability','Equity','Revenue','Expense') NOT NULL`, `NormalBalance ENUM('Debit','Credit') NOT NULL`, `CashFlowCategory ENUM('Cash','OperatingWC','NonCashAdjustment','Investing','Financing','Excluded') NOT NULL`, `IsSystem TINYINT(1) NOT NULL DEFAULT 0`, `AllowManualEntry TINYINT(1) NOT NULL DEFAULT 1`, `IsActive TINYINT(1) NOT NULL DEFAULT 1`, `CreatedAt DATETIME(6) NOT NULL`, `UpdatedAt DATETIME(6) NULL`. |
| **`Acc_JournalSequences`** | `SourceApp VARCHAR(32) NOT NULL`, `FiscalYear INT NOT NULL`, `Prefix VARCHAR(16) NOT NULL`, `NextValue INT NOT NULL DEFAULT 1`, `PRIMARY KEY (SourceApp, FiscalYear)`. Pre-seeded `2026–2030` for `VISTA.Procurement` (`JE-PUR`), `VISTA.Inventory` (`JE-INV`), `VISTA.PointOfSale` (`JE-POS`), `VISTA.Accounting` (`JE-ACC`); repositories also run `INSERT IGNORE INTO Acc_JournalSequences (...) VALUES (@app, @yr, @prefix, 1)` on demand before `FOR UPDATE` so post-2030 years never fail. |
| **`Acc_JournalEntries`** | `Id INT AUTO_INCREMENT PK`, `JournalNumber VARCHAR(32) NOT NULL UNIQUE`, `EntryType TINYINT NOT NULL` (`Opening=1, Operational=2, Adjusting=3, Closing=4`), `SourceApp VARCHAR(32) NOT NULL`, `SourceReference VARCHAR(80) NOT NULL`, `PeriodId INT NOT NULL FK -> Acc_FinancialPeriods(Id)`, `EntryDateUtc DATETIME(6) NOT NULL`, `Description VARCHAR(255) NOT NULL`, `ReversedJournalEntryId INT NULL` (added in [`db/09_cross_module_hardening.sql`](../../db/09_cross_module_hardening.sql)), `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `KEY IX_AccJournalEntries_Period_Date (PeriodId, EntryDateUtc)`, `KEY IX_AccJournalEntries_SourceRef (SourceReference)`, `KEY IX_Acc_JournalEntries_ReversedJournalEntryId (ReversedJournalEntryId)`. |
| **`Acc_JournalEntryLines`** | `Id INT AUTO_INCREMENT PK`, `JournalEntryId INT NOT NULL FK -> Acc_JournalEntries(Id)`, `AccountCode VARCHAR(16) NOT NULL FK -> Acc_ChartOfAccounts(AccountCode)`, `Debit DECIMAL(18,2) NOT NULL DEFAULT 0.00 CHECK (Debit >= 0.00)`, `Credit DECIMAL(18,2) NOT NULL DEFAULT 0.00 CHECK (Credit >= 0.00)`, `LineMemo VARCHAR(200) NULL`, `CHECK (NOT (Debit > 0.00 AND Credit > 0.00))`, `KEY IX_AccJournalLines_Account (AccountCode, JournalEntryId)`. |
| **`Pos_CashierShifts`** | `Id INT AUTO_INCREMENT PK`, `TerminalId VARCHAR(32) NOT NULL`, `CashierUserId INT NOT NULL FK -> Sys_UserAccounts(Id)`, `Status TINYINT NOT NULL DEFAULT 1` (`Open=1, Closed=2`), `ActiveTerminalId VARCHAR(32) GENERATED ALWAYS AS (IF(Status = 1, TerminalId, NULL)) VIRTUAL UNIQUE`, `OpeningFloat DECIMAL(18,2) NOT NULL`, `ExpectedCash DECIMAL(18,2) NULL`, `ClosingFloat DECIMAL(18,2) NULL`, `CashVariance DECIMAL(18,2) NULL`, `OpenedAtUtc DATETIME(6) NOT NULL`, `ClosedAtUtc DATETIME(6) NULL`, `ClosedByUserId INT NULL FK -> Sys_UserAccounts(Id)`, `Notes VARCHAR(255) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`. |
| **`Pos_PaymentIntents`** | `Id INT AUTO_INCREMENT PK`, `TerminalId VARCHAR(32) NOT NULL`, `ShiftId INT NOT NULL FK -> Pos_CashierShifts(Id)`, `PaymentMethod INT NOT NULL` (`GCash=2, BankTransfer=3`), `Amount DECIMAL(18,2) NOT NULL`, `CartSnapshotJson LONGTEXT NOT NULL`, `GatewayProvider VARCHAR(32) NOT NULL DEFAULT 'Xendit'`, `GatewaySessionId VARCHAR(120) NULL UNIQUE`, `CheckoutUrl VARCHAR(512) NULL`, `GatewayReferenceNumber VARCHAR(120) NULL`, `Status ENUM('Pending','Paid','Completed','Failed','Expired','Cancelled','PaidUnreconciled','RefundingUnreconciled','RefundingVoid','Refunded') NOT NULL DEFAULT 'Pending'`, `ExpiresAt DATETIME(6) NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAtUtc DATETIME(6) NOT NULL`, `RefundPaymentMethod INT NULL`, `RefundShiftId INT NULL FK -> Pos_CashierShifts(Id)`, `VoidSalesTransactionId INT NULL FK -> Pos_SalesTransactions(Id)`, `VoidReason VARCHAR(255) NULL`, `AuthorizedBy VARCHAR(64) NULL`, `OverrideReason VARCHAR(255) NULL`, `CancelledAt DATETIME(6) NULL`, `RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1`, `KEY IX_PaymentIntents_Shift_Status (ShiftId, Status)`. |
| **`Pur_AccountsPayablePayments`** | `Id INT AUTO_INCREMENT PK`, `AccountsPayableId INT NOT NULL FK -> Pur_AccountsPayable(Id)`, `PaymentMethod INT NOT NULL` (`Cash=1, BankTransfer=3`), `AmountPaid DECIMAL(18,2) NOT NULL CHECK (AmountPaid > 0.00)`, `ReferenceNumber VARCHAR(80) NULL`, `PaymentDateUtc DATETIME(6) NOT NULL`, `CreatedBy VARCHAR(64) NOT NULL`, `CreatedAt DATETIME(6) NOT NULL`, `KEY IX_ApPayments_ApId_Date (AccountsPayableId, PaymentDateUtc)`. |
| **`Inv_StockBatches`** *(alter + backfill)* | `InitialGlCost DECIMAL(18,2) NOT NULL DEFAULT 0.00`, `RemainingGlCost DECIMAL(18,2) NOT NULL DEFAULT 0.00`; idempotent backfill `UPDATE Inv_StockBatches SET InitialGlCost = ROUND(QuantityReceived * UnitCost, 2), RemainingGlCost = ROUND(QuantityRemaining * UnitCost, 2) WHERE InitialGlCost = 0.00 AND QuantityReceived > 0;`. |
| **`Inv_SaleCogs`** *(alter + backfill)* | `GlCostDeducted DECIMAL(18,2) NOT NULL DEFAULT 0.00`; idempotent backfill `UPDATE Inv_SaleCogs SET GlCostDeducted = ROUND(Cogs, 2) WHERE GlCostDeducted = 0.00 AND Cogs > 0;`. |
| **`Pos_SalesTransactions`**, **`Pos_CreditPayments`**, **`Pos_SalesReturns`** *(alter)* | `Pos_SalesTransactions`: `ShiftId INT NULL FK -> Pos_CashierShifts(Id)`, `PaymentIntentId INT NULL UNIQUE FK -> Pos_PaymentIntents(Id)`. `Pos_CreditPayments`: `ShiftId INT NULL FK -> Pos_CashierShifts(Id)`. `Pos_SalesReturns`: `ShiftId INT NULL FK -> Pos_CashierShifts(Id)`, `RefundPaymentMethod INT NULL`, `GlCostRestored DECIMAL(18,2) NOT NULL DEFAULT 0.00`. |

#### Immutability Triggers ([`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql))

*   `trg_Acc_JournalEntries_NoUpdate` / `trg_Acc_JournalEntries_NoDelete` (`BEFORE UPDATE` / `BEFORE DELETE` on `Acc_JournalEntries`): `SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'GL journal entries are immutable and cannot be updated or deleted.';` (matching [`db/03_triggers.sql`](../../db/03_triggers.sql)).
*   `trg_Acc_JournalEntryLines_NoUpdate` / `trg_Acc_JournalEntryLines_NoDelete` (`BEFORE UPDATE` / `BEFORE DELETE` on `Acc_JournalEntryLines`): `SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'GL journal lines are immutable and cannot be updated or deleted.';`.
*   `trg_Acc_ChartOfAccounts_ProtectSystem` (`BEFORE UPDATE`) & `trg_Acc_ChartOfAccounts_NoDelete` (`BEFORE DELETE` on `Acc_ChartOfAccounts`): reject `DELETE` on any account (`SIGNAL SQLSTATE '45000'`), and on `UPDATE` reject changes to `AccountCode`, `AccountType`, `NormalBalance`, `CashFlowCategory`, `IsSystem`, `AllowManualEntry`, or `IsActive = 0` whenever `OLD.IsSystem = 1`.

#### Seeded Chart of Accounts (`Acc_ChartOfAccounts`, 25 System Accounts `1010`–`6080`)

| Code | Account Name | AccountType | NormalBalance | CashFlowCategory | IsSystem | AllowManualEntry |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `1010` | Cash on Hand | `Asset` | `Debit` | `Cash` | `1` | `1` |
| `1020` | Cash in Bank | `Asset` | `Debit` | `Cash` | `1` | `1` |
| `1030` | E-Wallet Clearing | `Asset` | `Debit` | `Cash` | `1` | `1` |
| `1120` | Accounts Receivable | `Asset` | `Debit` | `OperatingWC` | `1` | `0` |
| `1150` | Input VAT | `Asset` | `Debit` | `OperatingWC` | `1` | `1` |
| `1155` | Excess Input VAT Carryover | `Asset` | `Debit` | `OperatingWC` | `1` | `1` |
| `1200` | Inventory | `Asset` | `Debit` | `OperatingWC` | `1` | `0` |
| `1510` | Store Equipment | `Asset` | `Debit` | `Investing` | `1` | `1` |
| `1590` | Accumulated Depreciation | `Asset` | `Credit` | `NonCashAdjustment` | `1` | `1` |
| `2010` | Accounts Payable | `Liability` | `Credit` | `OperatingWC` | `1` | `0` |
| `2020` | Accrued Expenses | `Liability` | `Credit` | `OperatingWC` | `1` | `1` |
| `2110` | Output VAT | `Liability` | `Credit` | `OperatingWC` | `1` | `1` |
| `2120` | Percentage Tax Payable | `Liability` | `Credit` | `OperatingWC` | `1` | `1` |
| `2130` | VAT Payable | `Liability` | `Credit` | `OperatingWC` | `1` | `1` |
| `2190` | Unreconciled E-Wallet Liability | `Liability` | `Credit` | `OperatingWC` | `1` | `1` |
| `3010` | Owner's Capital | `Equity` | `Credit` | `Financing` | `1` | `1` |
| `3020` | Retained Earnings | `Equity` | `Credit` | `Excluded` | `1` | `1` |
| `4010` | Sales Revenue | `Revenue` | `Credit` | `Excluded` | `1` | `1` |
| `4020` | Sales Returns & Allowances | `Revenue` | `Debit` | `Excluded` | `1` | `1` |
| `5010` | Cost of Goods Sold | `Expense` | `Debit` | `Excluded` | `1` | `1` |
| `5020` | Inventory Shrinkage Expense | `Expense` | `Debit` | `Excluded` | `1` | `1` |
| `5030` | Inventory Audit Variance | `Expense` | `Debit` | `Excluded` | `1` | `1` |
| `6010` | Operating Expenses | `Expense` | `Debit` | `Excluded` | `1` | `1` |
| `6070` | Percentage Tax Expense | `Expense` | `Debit` | `Excluded` | `1` | `1` |
| `6080` | Cash Short/Over | `Expense` | `Debit` | `Excluded` | `1` | `1` |

#### RBAC (`PermissionCodes.vb` & `Sys_RolePermissions`) & Least-Privilege DB Grants

*   **6 New `PermissionCodes.vb` Constants (`Id 29..34` in `Sys_Permissions`):**
    *   `29` `ACC_GL_POST` (`Accounting`): Post manual Adjusting Entries and GL clearing entries.
    *   `30` `ACC_COA_MANAGE` (`Accounting`): Create, update, or deactivate non-system Chart of Accounts entries.
    *   `31` `ACC_OPENING_POST` (`Accounting`): Post one-time Opening Balance entries.
    *   `32` `ACC_YEAR_CLOSE` (`Accounting`): Execute Fiscal Year-End Closing into `3020 Retained Earnings`.
    *   `33` `POS_SHIFT_OPERATE` (`PointOfSale`): Open/close cashier shifts and generate `X-Reading` / `Z-Reading`.
    *   `34` `POS_SHIFT_OVERRIDE` (`PointOfSale`): Execute manager shift-close `Pending`-intent overrides and un-reconciled cash payouts.
*   **`Sys_RolePermissions` Default Grants (`UserRole 1..7`):**
    *   `Role 1 (Manager)`: `ACC_GL_POST`, `ACC_COA_MANAGE`, `ACC_OPENING_POST`, `ACC_YEAR_CLOSE`, `POS_SHIFT_OPERATE`, `POS_SHIFT_OVERRIDE` (`29..34`).
    *   `Role 2 (Owner)`: zero of `29..34` (Owner remains strictly read-only across all VISTA modules).
    *   `Role 3 (SuperAdmin)`: `ACC_GL_POST`, `ACC_COA_MANAGE`, `ACC_OPENING_POST`, `ACC_YEAR_CLOSE`, `POS_SHIFT_OPERATE`, `POS_SHIFT_OVERRIDE` (`29..34`).
    *   `Role 4 (ProcurementClerk)` & `Role 5 (InventoryClerk)`: zero of `29..34`.
    *   `Role 6 (Cashier)`: `POS_SHIFT_OPERATE` (`33` only).
    *   `Role 7 (Accountant)`: `ACC_GL_POST`, `ACC_COA_MANAGE`, `ACC_OPENING_POST`, `ACC_YEAR_CLOSE` (`29..32`; plus `POS_VAT_CONFIG` added in [`db/07_activity_logs.sql`](../../db/07_activity_logs.sql) for `10` total permissions).
*   **Least-Privilege MariaDB Grants:** Grant `vista_pur`, `vista_inv`, and `vista_pos` `SELECT` on `Acc_ChartOfAccounts`, `SELECT, INSERT, UPDATE` on `Acc_JournalSequences`, and `SELECT, INSERT` on `Acc_JournalEntries`/`Acc_JournalEntryLines` (zero `UPDATE`/`DELETE`); grant `vista_pos` `SELECT, INSERT, UPDATE` on `Pos_CashierShifts` and `Pos_PaymentIntents`; grant `vista_pur` `SELECT, INSERT` on `Pur_AccountsPayablePayments`; and grant `vista_acc` `SELECT` on all new operational tables plus `SELECT, INSERT, UPDATE` on `Acc_ChartOfAccounts`, `SELECT, INSERT, UPDATE` on `Acc_JournalSequences`, and `SELECT, INSERT` on `Acc_JournalEntries`/`Acc_JournalEntryLines`.

### 3. Double-Entry Accounting Cycle, Posting Matrix & Statement Articulation

`Acc_RevenueRecords` and `Acc_ExpenseRecords` remain active for BIR VAT/percentage-tax (`2550M`/`2550Q`/`2551Q`), `RELIEF` (`SLS`/`SLP`), per-product margins, and existing CUJ parity, while `Acc_JournalEntries` + `Acc_JournalEntryLines` become the single authoritative source for Trial Balances, formal Income Statement (`IncomeStatementService` and `FinancialDashboardService`, grouping `5010 COGS` under Cost of Goods Sold and `5020 Shrinkage`, `5030 Audit Variance`, `6070 Percentage Tax Expense`, `6080 Cash Short/Over`, and `6xxx` Operating Expenses under Operating & Inventory Expenses), Balance Sheet, Indirect Cash Flow, and Period Closing Entries.

| Source Event | Debit (`Dr`) | Credit (`Cr`) | Key Invariant |
| :--- | :--- | :--- | :--- |
| **Procurement Intake (VAT / Non-VAT)** | `1200 Inventory`, `1150 Input VAT` (if VAT) | `2010 Accounts Payable` | Exact 2-decimal batch sum (`InitialGlCost`) |
| **AP Settlement (`Pur_AccountsPayablePayments`)** | `2010 Accounts Payable` | `1010 Cash on Hand` or `1020 Cash in Bank` | Locks `Acc_FinancialPeriods (LOCK IN SHARE MODE)` |
| **Inventory Expiry Write-Off** | `5020 Shrinkage Expense` | `1200 Inventory` | Zeroes batch `RemainingGlCost = 0.00` |
| **Inventory Audit Variance** | `5030 Audit Variance` (shortage) / `1200` (surplus) | `1200 Inventory` (shortage) / `5030` (surplus) | Residual centavos absorbed on `QuantityRemaining = 0` |
| **POS Sale & COGS** | `1010` / `1020` (non-GW Bank) / `1030` / `1120 AR`; `5010 COGS` | `4010 Sales Revenue`, `2110 Output VAT` (if VAT); `1200 Inventory` | Uses `GlCostDeducted` (`QuantityRemaining = 0` absorbs residual) |
| **POS Return (`SalesReturnService`)** | `4020 Sales Returns`, `2110 Output VAT`; `1200` (if `IsRestocked`) | `1010` / `1020` / `1030` / `1120 AR`; `5010` (if `IsRestocked`) | Restock capped at `Inv_SaleCogs.GlCostDeducted` minus prior `GlCostRestored` & `InitialGlCost` |
| **Same-Shift POS Void (`VoidTransactionService`)** | Reverses original sale + `1200` / `5010` | Reverses original cash/`1020`/`1030`/`1120`, `4010`, `2110` | Stamped against `origTx.TransactionDate` period; cross-shift voids blocked |
| **Utang Collection** | `1010` / `1030` / `1020` | `1120 Accounts Receivable` | Locks `Acc_FinancialPeriods (LOCK IN SHARE MODE)` |
| **Shift Close Variance** | `6080 Cash Short/Over` (short) / `1010` (over) | `1010 Cash on Hand` (short) / `6080` (over) | Posted when `CashVariance <> 0` at `Z-Reading` |
| **Operating Expense & Adjusting Entry** | `6xxx` / Asset / Expense | `1010`/`1020` / `2020 Accrued Expenses` / `1590 Accum. Depr.` | Insert-only; blocks `1120`, `1200`, `2010` (`AllowManualEntry = 0`) |
| **VAT (`2550M`/`2550Q`) & Percentage Tax (`2551Q`)** | `2110 Output VAT`, `1155 Excess Input VAT Carryover` (if `Input > Output`); or `6070` (`2551Q`) | `1150 Input VAT`, `2130 VAT Payable` (if `Output > Input`); or `2120 Percentage Tax Payable` (`2551Q`) | Keyed by `SourceReference` (`VAT-2550M-YYYY-MM` / `VAT-2550Q-YYYY-QN`); `2550Q` clears only months not yet cleared by `2550M` (skipping GL clearing if all 3 months are cleared); `AmendReturnAsync` reverses prior GL; remittance via `Dr 2130 / Cr 1020` |
| **E-Wallet Settlement / Bank Deposit** | `1020 Cash in Bank` | `1030 E-Wallet Clearing` / `1010 Cash on Hand` | Manual Journal Entry in `VISTA.Accounting` (`AllowManualEntry = 1` on `1030`) |
| **Fiscal Year-End Closing** | `4xxx` Revenue | `5xxx`–`6xxx` Expenses + `3020 Retained Earnings` | Locks `Acc_FinancialPeriods.IsClosed = 1` monthly; closes nominal accounts at year-end |

Statement articulation rules:
*   **Unadjusted Trial Balance:** `Opening + Operational` entries (plus prior-year `"Prior Year Unclosed Net Income"` `3020-PY` synthesis).
*   **Adjusted Trial Balance & Formal Income Statement:** `1xxx–3xxx` sum `Opening + Operational + Adjusting <= AsOfDate` plus prior `Closing < FiscalYearStart`; `4xxx–6xxx` sum `Opening + Operational + Adjusting` strictly within the current fiscal year (synthesizing `"Prior Year Unclosed Net Income"` if prior nominal accounts remain unclosed). Formal Income Statement sums `4xxx–6xxx` (`EntryType <> Closing`) within `[StartDate, EndDate]`.
*   **Post-Closing Trial Balance & Balance Sheet:** Post-Closing Trial Balance displays only `1xxx–3xxx` permanent accounts (`4xxx–6xxx` at `0.00`), requiring Fiscal Year-End Close first (or synthesizing `"Current Period Net Income (Unclosed)"` mid-year). Interim Balance Sheets synthesize `"Current Period Net Income (Unclosed)"` (`SUM(Credit - Debit)` across `4xxx–6xxx` including `Closing <= AsOfDate`) so `Assets = Liabilities + Equity` holds across mixed open/closed periods.
*   **Indirect Statement of Cash Flows:** Filters strictly by `Acc_ChartOfAccounts.CashFlowCategory = 'OperatingWC'` (`11xx`/`12xx`/`20xx`/`21xx`), excludes `EntryType IN (Opening, Closing)` from period activity while folding `Opening < EndUtc` into `BeginningBalance`, routes non-nominal `Excluded` activity to Investing/Financing, and reconciles `Net Income` + Depreciation (`1590` `NonCashAdjustment`) + working capital/investing/financing deltas directly to `Ending Cash (1010 + 1020 + 1030)`.
*   **Sub-Ledger Reconciliation & Aging:** `SubLedgerReconciliationSummary` emits `6` items tying `GL 1120` to `Pos_CreditAccounts`, `GL 2010` to `Pur_AccountsPayable`, `GL 1200` to `SUM(Inv_StockBatches.RemainingGlCost) WHERE QuantityRemaining > 0`, unfiled `GL Net VAT` to BIR `2550M/Q`, operational `4010`/`4020` to `Acc_RevenueRecords`, and operational `5020`/`6xxx` (excluding `6070`/`6080`) to `Acc_ExpenseRecords`. AR Aging (`0–30 / 31–60 / 61–90 / 90+`) anchors via FIFO to the originating unpaid non-voided `Credit` `Pos_SalesTransactions.TransactionDate` for `Pos_CreditAccounts.CurrentBalance`; AP Aging reconstructs as-of balances from `Pur_AccountsPayablePayments`.

### 4. Concurrency, Global Lock Ordering & Cashier Shift Accountability

All write transactions execute under `IsolationLevel.ReadCommitted` using `DeadlockRetryHelper` and acquire locks in a single partial order to prevent cross-app deadlocks under `innodb_lock_wait_timeout = 5`:

1.  `Acc_FinancialPeriods (LOCK IN SHARE MODE, IsClosed = 0)`
2.  `Pos_CashierShifts (LOCK IN SHARE MODE, Status = Open)` (whenever `ShiftId` is supplied—required in all production POS UI flows across `CheckoutService`, `CreditManagementService.RecordPaymentAsync`, `SalesReturnService`, `VoidTransactionService`, and `CreatePaymentIntent`)
3.  Operational tables in FIFO / ascending primary-key order (`Inv_Products` / `Inv_StockBatches` (`ReceiptDate ASC, Id ASC` FIFO) / `Pos_PaymentIntents` / `Pos_SalesTransactions` / `Pur_AccountsPayable`)
4.  `Pos_ReceiptSequence (Id = 1 FOR UPDATE)` (POS sales only)
5.  `Acc_JournalSequences (SourceApp, FiscalYear FOR UPDATE)` **last, immediately before `COMMIT`**

Shift close snapshots `ExpectedCash`:
`ExpectedCash = OpeningFloat + SUM(Cash Sales WHERE ShiftId = @sid AND IsVoided = 0) + SUM(Cash CreditPayments WHERE ShiftId = @sid) - SUM(Cash SalesReturns WHERE ShiftId = @sid) - SUM(Refunded Cash Intents WHERE Status = 'Refunded' AND RefundPaymentMethod = Cash AND RefundShiftId = @sid)`

Cross-shift voids are blocked in `VoidTransactionService` (routing prior-shift reversals strictly through `SalesReturnService`). Shift close is blocked while any terminal intent has `Status IN ('Pending', 'Paid', 'PaidUnreconciled', 'RefundingUnreconciled', 'RefundingVoid')`, with a manager-authorized cancel override (`AuthorizedBy`, `OverrideReason`, `CancelledAt` persisted on `Pos_PaymentIntents`) for `Pending` intents past `ExpiresAt` when the gateway is unreachable.

### 5. Sandbox E-Wallet Architecture (`Pos_PaymentIntents`) & Failure Recovery

Gateway HTTP calls (`System.Net.Http.HttpClient` + `System.Text.Json`) sit behind an injectable `HttpMessageHandler` / `IPaymentGatewayClient` for offline unit testing, reading `PaymentGateway:SecretKey` lazily from gitignored `appsettings.json` (showing a clear configuration error if triggered when unconfigured). No MariaDB lock is held during `EWalletPaymentDialog`'s `2.5s` (`180s` timeout) async polling or browser test-authorize fallback.

*   **`IPaymentGatewayClient` Signatures:** `CreateCheckoutSessionAsync(amount As Decimal, description As String, paymentMethodTypes As IReadOnlyList(Of String), referenceNumber As String, Optional ct As CancellationToken = Nothing) As Task(Of GatewaySessionResult)`, `GetSessionStatusAsync(sessionId As String, Optional ct As CancellationToken = Nothing) As Task(Of GatewaySessionStatusResult)`, `ExpireSessionAsync(sessionId As String, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)`, `CreateRefundAsync(paymentId As String, amount As Decimal, reason As String, idempotencyKey As String, Optional ct As CancellationToken = Nothing) As Task(Of GatewayRefundResult)`, and `GetRefundStatusAsync(refundId As String, Optional ct As CancellationToken = Nothing) As Task(Of GatewayRefundResult)`.
*   **Xendit REST Contract (`XenditGatewayClient`):** Calls `POST /v2/invoices` (sending `payment_methods: ["GCASH", "PAYMAYA", "QRPH"]`, `currency: "PHP"`, `invoice_duration: 180`, rounded `Decimal` amount, and `Authorization: Basic Base64(SecretKey + ":")`), `GET /v2/invoices/{id}`, `POST /invoices/{id}/expire!`, `POST /refunds` (passing `idempotency-key: vista-refund-{PaymentIntentId}-{TargetRef}`), and `GET /refunds/{id}`. Maps gateway `PENDING` -> `Pending`, `PAID`/`SETTLED`/`SUCCEEDED` -> `Paid`, `EXPIRED` -> `Expired`, `CANCELLED`/`VOIDED` -> `Cancelled`, and `FAILED` -> `Failed`.

```mermaid
stateDiagram-v2
    [*] --> Pending: "Gateway Session Created"
    Pending --> Cancelled: "Expire Session Confirmed or Manager Override"
    Pending --> Expired: "Session Timed Out"
    Pending --> Paid: "Gateway Confirmed Paid"
    Paid --> Completed: "CompleteCheckoutAsync Committed"
    Paid --> PaidUnreconciled: "Local DB Failure (Dr 1030 / Cr 2190)"
    PaidUnreconciled --> Completed: "Retry Checkout (Dr 2190)"
    Completed --> RefundingVoid: "Void Phase 1 Preconditions OK"
    PaidUnreconciled --> RefundingUnreconciled: "Gateway Refund Initiated"
    RefundingUnreconciled --> Refunded: "Gateway Refund Confirmed (Dr 2190 / Cr 1030)"
    RefundingVoid --> Refunded: "Void Phase 2 Committed (Dr 4010,2110 / Cr 1030 + Stock)"
    Completed --> Completed: "Prior-Shift Manual Return (SalesReturnService)"
```

*   **Checkout Completion:** Uses cart-snapshot prices/taxes stored in `Pos_PaymentIntents` (`CartSnapshotJson`, isolated from concurrent Procurement auto-markups), commits `Paid -> Completed` with `RowVersion` and `UNIQUE KEY` on `Pos_SalesTransactions.PaymentIntentId`, and posts `Dr 1030 E-Wallet Clearing`.
*   **`PaidUnreconciled` Recovery:** Surfaces `GatewayReferenceNumber` in a modal error dialog and `Transactions` view for either `"Retry Checkout"` (debiting `2190 Unreconciled E-Wallet Liability` instead of `1030`), two-phase `FOR UPDATE` gateway refund (`PaidUnreconciled -> RefundingUnreconciled` committed before calling `CreateRefundAsync` outside any DB lock, then `RefundingUnreconciled -> Refunded` with `Dr 2190 / Cr 1030` or stranded `RefundingUnreconciled` resumption), or manager-confirmed cash payout (`Dr 2190 / Cr 1010`, open `RefundShiftId`, `AuthorizedBy`, open period guard).
*   **Void & Return Separation:** `VoidTransactionService` reads `origTx.TransactionDate` unlocked first to resolve its period/return state, then acquires locks strictly in Section 4 order (`Acc_FinancialPeriods`, `Pos_CashierShifts`, `Pos_PaymentIntents`, `Pos_SalesTransactions`, `Acc_VatReturns (FilingStatus: Draft=0, Generated=1, Filed=2, Amended=3; requires < 2)`) before committing Phase 1 (`Completed -> RefundingVoid`, storing `VoidSalesTransactionId` and `VoidReason`). Outside DB locks it invokes `CreateRefundAsync`, then Phase 2 executes the sale void + stock restore + `Dr 4010, 2110 / Cr 1030` (`RefundingVoid -> Refunded`). `SalesReturnService` locks `Pos_PaymentIntents (Status = 'Completed')` before `Pos_SalesTransactions`, rejects `Status IN ('RefundingUnreconciled', 'RefundingVoid', 'Refunded')`, and handles prior-shift e-wallet returns strictly via manager-confirmed manual portal/bank-transfer refund (`Cr 1030`) or manager-approved cash payout (`Cr 1010`). Post-login (`PosMainForm` / `PosManagerShellForm`) and pre-shift-open/close hooks reconcile stale `Pending` intents, resume stranded `RefundingUnreconciled` / `RefundingVoid` intents deterministically, and recover crashed `Paid` intents by retrying `CompleteCheckoutAsync` or transitioning to `PaidUnreconciled` (`Dr 1030 / Cr 2190`).

### 6. Composite Tabbed UX, Notification Bell & Shared `QuestPDF` Pipeline

To absorb new views without adding top-level sidebar navigation tabs or exceeding `VistaLayoutAuditor` (`Strict`, `1280×720` `100%`/`150%` DPI, modals `<= 960×640`), each app consolidates to `4–6` top-level sidebar navigation tabs with 1 green primary CTA and an `"Export / Tools"` dropdown (`ContextMenuStrip`):

*   **`VISTA.Accounting` (6 tabs):** `Overview` (`OwnerOverviewCompositeControl` for `Owner`), `General Ledger` (3 sub-views: Journal Entries + Adjusting Entry/Reversal modals, Account Ledger, Trial Balance, with `Chart of Accounts`, `Opening Balances`, and `Record Tax Remittance` modals in `"Export / Tools"`), `Financial Statements` (4 sub-views: Income Statement with `Operating Expense`/`Close Period` actions, Balance Sheet, Cash Flow, AR & AP Aging, plus an inline `Sub-Ledger Reconciliation` status strip with `"Reconciliation Details"` modal in `"Export / Tools"`), `Sales Summary`, `BIR Tax & RELIEF` (`BirTaxAndReliefCompositeControl` hosting [`VatReturnControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/VatReturnControl.vb), [`VatReliefControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/VatReliefControl.vb), and [`TaxSettingsControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/TaxSettingsControl.vb)), and `Audit & Admin` (`AuditAndAdminCompositeControl` hosting [`TamperAuditControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/TamperAuditControl.vb), [`ActivityLogsControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/ActivityLogsControl.vb), plus SuperAdmin-only [`UserPermissionManagementControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/UserPermissionManagementControl.vb) and [`DatabaseBackupControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/DatabaseBackupControl.vb))—using `30px` segmented buttons inside a `36px` bar (`32px` container) within `AccountingOwnerShellForm`'s `567px` vertical content budget.
*   **`VISTA.PointOfSale` (4 tabs):** `Counter Checkout` (`"Pay & Issue OR (F12)"`, shift badge, Hold/Recall/Discount placed in `"Export / Tools"`), `Shifts (X/Z)`, `Transactions`, `Utang (Credit)` (Aging + Statement of Account (`SOA`) PDF), plus top-bar `VAT Settings` (read-only `PosOwnerShellForm` exposes `3` tabs—`Shifts (X/Z)`, `Transactions`, `Utang (Credit)`—omitting `Counter Checkout` and top-bar `VAT Settings`).
*   **`VISTA.Procurement` (5 tabs):** `Dashboard`, `Purchase Orders`, `Receiving` (renamed from `"Goods Receiving"`), `Accounts Payable`, `Suppliers & Reorder` (`SuppliersAndReorderCompositeControl` hosting `"Supplier Directory"`, `"Supplier Catalog"`, and `"Reorder Suggestions"` via a `30px` segmented switcher).
*   **`VISTA.Inventory` (4 tabs):** `Stock Dashboard`, `Products & Pricing`, `Expiry & Shrinkage` (`ExpiryAndShrinkageCompositeControl` hosting [`ExpiryMonitorControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/ExpiryMonitorControl.vb) and `"Stock Out / Shrinkage"` [`ShrinkageControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/ShrinkageControl.vb) via a `30px` segmented switcher), `Stock Audit`.

`NotificationBellControl` + `NotificationItemDto` (`shared-primitives/UI/`) bind non-blocking per-app async query providers (mapping `FinancialAlertDto`, `Pur_PriceChangeAlerts`, `Pur_ReorderSuggestions`, and low-stock/expiry queries) to badge counts and direct tab navigation. Standardized A4 PDFs render through `VistaA4ReportTemplate` + `ReportDocumentSpec` + code-only `ReportPreviewDialog` (`WinForms PrintDocument` stays on counter ORs; CSV stays on BIR `RELIEF` / spreadsheets), protected by the Week 5 cut-line (Tier-1 mandatory: `VISTA.Accounting` statements + POS `Z-Reading` PDF + `NotificationBellControl`; Tier-2 cuttable: secondary operational PDFs in Procurement/Inventory).

## Alternatives Considered

### Alternative A: Keep Formal Income Statement & Dashboards on Legacy Sub-Ledgers (`Acc_RevenueRecords` + `Acc_ExpenseRecords`)

*   **Pros**: Zero changes required to `IncomeStatementService` or `FinancialDashboardService`; existing BIR and per-product margin queries remain untouched.
*   **Cons**: Audit variances (`5030`), Cash Short/Over (`6080`), and manual Adjusting Entries (Depreciation, Accrued Utilities) exist only in the General Ledger, causing formal Income Statement Net Income to diverge from Balance Sheet Retained Earnings and Cash Flow Net Income.
*   **Reason for Rejection**: Rejected by author: formal Income Statement (`IncomeStatementControl`), `FinancialDashboardService`, and Operating & Shrinkage Expenses must read `Acc_JournalEntryLines` (`EntryType <> Closing`) so financial statements articulate, while `Per-Product Margins` and BIR `SLS`/`2550M`/`2551Q` retain `Acc_RevenueRecords`.

### Alternative B: Global Singleton `Acc_JournalSequences` Row Across All 4 Executables

*   **Pros**: Single unbroken `JE-YYYY-NNNN` counter across the entire ERP without per-app prefixes.
*   **Cons**: Every Procurement receipt, Inventory write-off, POS checkout, and Accounting expense would lock the same sequence row (`FOR UPDATE`), creating serialization bottlenecks and `1213`/`1205` deadlocks under `innodb_lock_wait_timeout = 5`.
*   **Reason for Rejection**: Rejected by author: partitioning `Acc_JournalSequences` by `(SourceApp, FiscalYear)` (`JE-PUR-2026`, `JE-INV-2026`, `JE-POS-2026`, `JE-ACC-2026`) and locking last immediately before `COMMIT` eliminates cross-app sequence contention on `Acc_JournalSequences` and makes entry provenance explicit.

### Alternative C: Hold MariaDB Transaction Open During 30–180s E-Wallet QR Polling

*   **Pros**: Avoids building `Pos_PaymentIntents` and `PaidUnreconciled` recovery because stock and sales rows stay locked until the customer finishes scanning.
*   **Cons**: `DefaultCommandTimeout=10` and `innodb_lock_wait_timeout = 5` terminate long-running DB transactions, while holding stock row locks for up to 180 seconds blocks other counter checkouts and Inventory operations.
*   **Reason for Rejection**: Rejected by author: `Pos_PaymentIntents` isolates external gateway polling outside MariaDB transactions while using `RowVersion` and `PaidUnreconciled` `2190` recovery for local DB failures after `Paid`.

### Alternative D: Add 6 Standalone Sidebar Tabs in `VISTA.Accounting` Instead of Composite Tabbed Workspaces

*   **Pros**: Avoids refactoring existing shell navigation controls into composite tabbed views.
*   **Cons**: Doubles top-level sidebar navigation items, multiplies standalone top-level screens requiring `VistaLayoutAuditor` (`Strict`) and Layer-2 visual review at `1280×720` and `1920×1080`, and collides with the Jan 17 freeze.
*   **Reason for Rejection**: Rejected by author: consolidating each executable to `4–6` top-level composite tabs with `"Export / Tools"` overflow menus keeps navigation clear and bounds visual audit volume.

### Alternative E: Strict Sequential Build Order (Phase 1 -> 2 -> 3 -> 4, Deferring Payment Gateway to Week 5)

*   **Pros**: Follows numeric phase ordering across the 4-phase roadmap.
*   **Cons**: Defers external Xendit sandbox onboarding and async polling edge cases until Week 5 right before the Jan 17 feature freeze, leaving zero buffer for third-party API surprises.
*   **Reason for Rejection**: Rejected by author: verify Xendit sandbox credentials on Week 1 Day 1 and pull Phase 4 into Week 4 ahead of Phase 3 UX/PDF work in Week 5.

### Alternative F: PayMongo as Primary Payment Gateway Instead of Xendit

*   **Pros**: Hosted Checkout Sessions (`gcash`, `paymaya`, `qrph`) with a simple redirect flow.
*   **Cons**: Requires separate PayMongo webhook/checkout-session onboarding when Xendit Invoices & Refunds (`GCASH`, `PAYMAYA`, `QRPH`) already provide deterministic sandbox polling (`GET /v2/invoices/{id}`) and idempotent `POST /refunds`.
*   **Reason for Rejection**: Rejected by author: activate Xendit (`XenditGatewayClient`) behind `IPaymentGatewayClient` so checkout, expiry, and two-phase refunds share one REST contract.

### Alternative G: Separate `1010 Safe` and `1011 Drawer` Float-Transfer Journal Entries on Shift Open/Close

*   **Pros**: Models vault-to-drawer physical cash transfers inside the General Ledger on every shift open and close.
*   **Cons**: Generates daily transfer entries without changing net cash position (`1010`), adding extra GL lines and test complexity.
*   **Reason for Rejection**: Rejected by author: keep a single `1010 Cash on Hand` GL account with custody-tracked `OpeningFloat` on `Pos_CashierShifts` and post to GL (`6080 Cash Short/Over`) only when `CashVariance <> 0` at `Z-Reading`.

### Alternative H: Silent In-Place Schema Migration Without Bumping `SchemaVersionVerifier`

*   **Pros**: Existing `MinRequiredMigrationCount = 5` binaries and scripts remain untouched.
*   **Cons**: Updated executables launched against an un-migrated `vista_central` would pass startup checks and crash mid-workflow with MariaDB `Error 1146`.
*   **Reason for Rejection**: Rejected by author: bump [`SchemaVersionVerifier.vb`](../../shared-primitives/Data/SchemaVersionVerifier.vb) to `MinRequiredMigrationCount = 6` and `AppMinRequiredScript = "06_gl_and_shifts.sql"` so un-migrated databases fail fast (`Exit 2`) at startup.

### Alternative I: Restrict `QuestPDF` to `VISTA.Accounting` Only (or Duplicate Bespoke PDF Layouts Per App)

*   **Pros**: Leaves [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1) `QuestPDF` restriction unchanged.
*   **Cons**: Prevents standardized A4 PDF exports for POS `Z-Reading`, *utang* SOA, Purchase Orders, AP Aging, Inventory Valuation, and Stock Audit reports, or forces duplicating QuestPDF layout code across multiple executables.
*   **Reason for Rejection**: Rejected by author: share code-only `VistaA4ReportTemplate.vb`, `ReportDocumentSpec.vb`, `ReportPdfResult.vb`, and `ReportPreviewDialog.vb` across all 4 apps under `shared-primitives/`, while protecting the Week 5 schedule with a Tier-1/Tier-2 priority cut-line.

--------------------------------------------------------------------------------

## Non-Functional Requirements

*   **Security & Privacy:** MariaDB least-privilege accounts (`vista_pur`, `vista_inv`, `vista_pos`, `vista_acc`) grant `INSERT`/`SELECT` only on `Acc_JournalEntries`/`Acc_JournalEntryLines` (zero `UPDATE`/`DELETE`), reinforced by `BEFORE UPDATE`/`BEFORE DELETE` immutability triggers on GL tables and `IsSystem = 1` rows of `Acc_ChartOfAccounts`. RBAC actions map to `Sys_Permissions`/`Sys_RolePermissions` and [`PermissionCodes.vb`](../../shared-primitives/Security/PermissionCodes.vb). Gateway credentials (`PaymentGateway:SecretKey`) stay strictly inside gitignored `appsettings.json` and are validated lazily on e-wallet checkout. Manager-authorized shift-close overrides persist `AuthorizedBy`, `OverrideReason`, and `CancelledAt` on `Pos_PaymentIntents`.
*   **Performance & Concurrency:** Write paths run under `IsolationLevel.ReadCommitted` with `DeadlockRetryHelper`, respecting `innodb_lock_wait_timeout <= 5` and `DefaultCommandTimeout = 10`. Locking `Acc_JournalSequences (SourceApp, FiscalYear)` last immediately before `COMMIT` prevents cross-app sequence contention; `Pos_PaymentIntents` isolates `2.5s` async gateway polling from MariaDB locks; and `NotificationBellControl` executes non-blocking async queries.
*   **Rollout, Backfill & Rollback:** [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql) runs strictly after [`db/05_grants.sql`](../../db/05_grants.sql) via [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) with idempotent backfill `UPDATE`s for pre-existing `Inv_StockBatches` (`InitialGlCost`/`RemainingGlCost`) and `Inv_SaleCogs` (`GlCostDeducted`). `SchemaVersionVerifier` (`MinRequiredMigrationCount = 6`) blocks mismatched binaries at startup (`Exit 2`). [`db/04_seed.sql`](../../db/04_seed.sql) remains zero-balance to preserve baseline CUJ tests, while [`scripts/seed_defense_demo.ps1`](../../scripts/seed_defense_demo.ps1) seeds defense demo data (`IsVatRegistered = 1` + `2026 -> 2027` sequence verification).

--------------------------------------------------------------------------------

## Additional Resources

*   [`GEMINI.md`](../../GEMINI.md)
*   [`vista_4app_architecture.md`](vista_4app_architecture.md)
*   [`vista_schema_ddl.md`](vista_schema_ddl.md)
*   [`vista_procurement.md`](vista_procurement.md)
*   [`vista_inventory.md`](vista_inventory.md)
*   [`vista_pos.md`](vista_pos.md)
*   [`vista_accounting.md`](vista_accounting.md)
*   [`vista_design_system.md`](vista_design_system.md)
*   [`vista_adversarial_desktop_qa.md`](vista_adversarial_desktop_qa.md)

## Future Improvements

*   **Senior Citizen / PWD 20% VAT-Exempt POS Discount:** Post-capstone expansion covering BIR receipt disclosure, `SalesReturnService` discount proration, and `2550M/Q` tax adjustments.
*   **Partial Multi-Delivery Purchase Orders & Supplier Debit Memos:** Expanding Procurement beyond `1` AP row per PO.
*   **Split-Tender Checkouts & 10-Year Receipt Archival:** Supporting combined Cash + GCash tenders and `Pos_ArchivalSession` / `*Archive` retention workflows.

--------------------------------------------------------------------------------

## Detailed Implementation Plan

The 42 file-change steps execute in 6 dependency-ordered incremental phases so each phase compiles and passes automated verification before starting the next.

### Phase 1A (Week 1): Database Schema, Shared Primitives & Governance Foundation

*Includes Week 1 Day 1 Xendit Sandbox onboarding verification (`POST /v2/invoices` test-mode check).*

1. [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql) (**Create**)
   * **Type / Scope:** MariaDB DDL, Trigger, Seed & Grants Script
   * **Proposed Changes:** Create `Acc_ChartOfAccounts` (seeded with all `25` system accounts `1010`–`6080`), `Acc_JournalSequences` (pre-seeded `2026–2030` per `SourceApp`), `Acc_JournalEntries`, `Acc_JournalEntryLines`, `Pos_CashierShifts` (`ActiveTerminalId` virtual unique column + `RowVersion`), `Pos_PaymentIntents` (`Status` including `RefundingUnreconciled` and `RefundingVoid`, `VoidSalesTransactionId`/`VoidReason`, `RowVersion`, override provenance), and `Pur_AccountsPayablePayments`; alter `Inv_StockBatches`, `Inv_SaleCogs`, `Pos_SalesTransactions`, `Pos_CreditPayments`, and `Pos_SalesReturns` with idempotent backfill `UPDATE`s; install `BEFORE UPDATE`/`BEFORE DELETE` triggers on GL tables and `Acc_ChartOfAccounts.IsSystem`; seed `Sys_Permissions (29..34)` + `Sys_RolePermissions`; and apply `__VISTA_*__` least-privilege grants (including `SELECT, UPDATE` on `Acc_JournalSequences` for all 4 DB accounts).

2. [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) (**Modify**)
   * **Type / Scope:** PowerShell Database Provisioning Script
   * **Proposed Changes:** Execute [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql) strictly after [`db/05_grants.sql`](../../db/05_grants.sql) (`01..06` numeric order) with `__VISTA_*__` token substitution on `vista_central` and `vista_test`.

3. [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1) (**Modify**)
   * **Type / Scope:** PowerShell Governance Gate
   * **Proposed Changes:** Expand `$canonicalRelativePaths` from `25` to `34` files (`PaymentMethod.vb`, `GlAccountCodes.vb`, `JournalPostingBuilder.vb`, `ReportDocumentSpec.vb`, `ReportPdfResult.vb`, `VistaA4ReportTemplate.vb`, `NotificationItemDto.vb`, `NotificationBellControl.vb`, `ReportPreviewDialog.vb`) and allow `QuestPDF 2026.5.0` across all 4 executables.

4. [`scripts/test_all.ps1`](../../scripts/test_all.ps1) (**Modify**)
   * **Type / Scope:** PowerShell Test & Coverage Gate
   * **Proposed Changes:** Append `GlAccountCodes`, `JournalPostingBuilder`, `ReportDocumentSpec`, `ReportPdfResult`, `VistaA4ReportTemplate`, and `NotificationItemDto` to `$pureSharedCoveredClasses` (`>= 85%` line coverage), keeping existing UI filtering intact.

5. [`shared-primitives/Data/SchemaVersionVerifier.vb`](../../shared-primitives/Data/SchemaVersionVerifier.vb) (**Modify**)
   * **Type / Scope:** Shared Startup Schema Guard
   * **Proposed Changes:** Bump `MinRequiredMigrationCount = 6` and `AppMinRequiredScript = "06_gl_and_shifts.sql"` (`Exit 2` on un-migrated databases).

6. [`shared-primitives/Security/PermissionCodes.vb`](../../shared-primitives/Security/PermissionCodes.vb) (**Modify**)
   * **Type / Scope:** Shared RBAC Constants (`Global.VISTA.Shared.Security`)
   * **Proposed Changes:** Add `ACC_GL_POST`, `ACC_COA_MANAGE`, `ACC_OPENING_POST`, `ACC_YEAR_CLOSE`, `POS_SHIFT_OPERATE`, and `POS_SHIFT_OVERRIDE` (extending `AllCodes` from `28` to `34` constants).

7. [`shared-primitives/Enums/PaymentMethod.vb`](../../shared-primitives/Enums/PaymentMethod.vb) (**Create**)
   * **Type / Scope:** Shared Enum (`Global.VISTA.Shared.Enums`)
   * **Proposed Changes:** `Public Enum PaymentMethod`: `Cash = 1`, `GCash = 2`, `BankTransfer = 3`, `Credit = 4` (replacing local copies in `PosEnums.vb` and `AccountingEnums.vb`).

8. [`shared-primitives/Finance/GlAccountCodes.vb`](../../shared-primitives/Finance/GlAccountCodes.vb) (**Create**)
   * **Type / Scope:** Shared Finance Constants (`Global.VISTA.Shared.Finance`)
   * **Proposed Changes:** `Public NotInheritable Class GlAccountCodes` with `Public Const` strings matching the `25` seeded codes (`CashOnHand = "1010"`, `CashInBank = "1020"`, `EWalletClearing = "1030"`, `AccountsReceivable = "1120"`, `InputVat = "1150"`, `ExcessInputVatCarryover = "1155"`, `Inventory = "1200"`, `StoreEquipment = "1510"`, `AccumulatedDepreciation = "1590"`, `AccountsPayable = "2010"`, `AccruedExpenses = "2020"`, `OutputVat = "2110"`, `PercentageTaxPayable = "2120"`, `VatPayable = "2130"`, `UnreconciledEWalletLiability = "2190"`, `OwnersCapital = "3010"`, `RetainedEarnings = "3020"`, `SalesRevenue = "4010"`, `SalesReturns = "4020"`, `CostOfGoodsSold = "5010"`, `ShrinkageExpense = "5020"`, `AuditVariance = "5030"`, `OperatingExpenses = "6010"`, `PercentageTaxExpense = "6070"`, `CashShortOver = "6080"`).

9. [`shared-primitives/Finance/JournalPostingBuilder.vb`](../../shared-primitives/Finance/JournalPostingBuilder.vb) (**Create**)
   * **Type / Scope:** Shared Pure Builder (`Global.VISTA.Shared.Finance`)
   * **Proposed Changes:** `JournalPostingLine` + `JournalPostingDraft` + `JournalPostingBuilder` exposing `AddDebit(...)`, `AddCredit(...)`, and `Build(entryType As JournalEntryType, sourceApp As String, sourceRef As String, periodId As Integer, entryDateUtc As DateTime, description As String, createdBy As String, Optional reversedJournalEntryId As Integer? = Nothing) As JournalPostingDraft` validating `MidpointRounding.ToEven`, `> 0` amounts, and `SUM(Debit) = SUM(Credit)`.

10. [`shared-primitives/Exporting/ReportDocumentSpec.vb`](../../shared-primitives/Exporting/ReportDocumentSpec.vb) & [`ReportPdfResult.vb`](../../shared-primitives/Exporting/ReportPdfResult.vb) (**Create**)
    * **Type / Scope:** Shared PDF DTOs (`Global.VISTA.Shared.Exporting`)
    * **Proposed Changes:** `ReportDocumentSpec` (`Title`, `Subtitle`, `SellerName`, `SellerAddress`, `SellerTin`, `Columns As IReadOnlyList(Of String)`, `Rows As IReadOnlyList(Of IReadOnlyList(Of String))`, `FirstRightAlignedColumn`, `Sections As IReadOnlyList(Of ReportTableSection)`, `SummaryLines As IReadOnlyList(Of String)`, `FooterNote`, `GeneratedAtUtc As DateTime`, `SuggestedFileName`) and `ReportPdfResult` (`PdfBytes As Byte()`, `PageImages As IReadOnlyList(Of Byte())`, `SuggestedFileName As String`, promoted out of [`AccountingDtos.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Domain/AccountingDtos.vb)).

11. [`shared-primitives/Exporting/VistaA4ReportTemplate.vb`](../../shared-primitives/Exporting/VistaA4ReportTemplate.vb) (**Create**)
    * **Type / Scope:** Shared `QuestPDF 2026.5.0` Renderer (`Global.VISTA.Shared.Exporting`)
    * **Proposed Changes:** Expose `Shared Function Render(spec As ReportDocumentSpec) As ReportPdfResult`, setting `QuestPDF.Settings.License = LicenseType.Community` once in `Shared Sub New()`, formatting dates with `ManilaBusinessClock.ToManila`, and sanitizing `SuggestedFileName`.

12. [`shared-primitives/UI/NotificationItemDto.vb`](../../shared-primitives/UI/NotificationItemDto.vb) & [`NotificationBellControl.vb`](../../shared-primitives/UI/NotificationBellControl.vb) (**Create**)
    * **Type / Scope:** Shared Code-Only UI Control (`Global.VISTA.Shared.UI`, zero `.resx`)
    * **Proposed Changes:** `NotificationItemDto` (`Title`, `Detail`, `Severity`, `TargetTabKey`, `TargetSubTabKey`) and `NotificationBellControl` exposing `BindProvider(provider As Func(Of Task(Of IReadOnlyList(Of NotificationItemDto))), onNavigate As Action(Of NotificationItemDto))` + `RefreshAsync() As Task`.

13. [`shared-primitives/UI/ReportPreviewDialog.vb`](../../shared-primitives/UI/ReportPreviewDialog.vb) (**Create**)
    * **Type / Scope:** Shared Code-Only Modal Dialog (`Global.VISTA.Shared.UI`, zero `.resx`, `<= 960×640`)
    * **Proposed Changes:** `Public Class ReportPreviewDialog : Inherits Form` constructor `(result As ReportPdfResult)` providing A4 page navigation, system print, and Save PDF actions.

**Phase 1A Checkpoint:** Run `pwsh -File scripts/provision_db.ps1`, `pwsh -File scripts/verify_shared_primitives.ps1 -Sync`, `pwsh -File scripts/verify_shared_primitives.ps1`, and `pwsh -File scripts/build_all.ps1`.

---

### Phase 1B (Week 2): Cross-App Operational GL Postings & Cashier Shift Accountability

14. [`ProcurementModels.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Domain/ProcurementModels.vb) & [`ProcurementDtos.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Domain/ProcurementDtos.vb) (**Modify**)
    * **Type / Scope:** Procurement Domain Models & DTOs
    * **Proposed Changes:** Add `PaymentMethod`, `ReferenceNumber`, `Pur_AccountsPayablePayments` DTOs, AP Aging bucket models (`0–30 / 31–60 / 61–90 / 90+`), and `InitialGlCost`/`RemainingGlCost` intake batch fields.

15. [`ProcurementStoreInterfaces.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Repositories/ProcurementStoreInterfaces.vb) & [`PurchaseOrderIntakeStore.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Repositories/PurchaseOrderIntakeStore.vb) (**Modify**)
    * **Type / Scope:** Procurement Repository Layer
    * **Proposed Changes:** Persist `Inv_StockBatches.InitialGlCost`/`RemainingGlCost`, insert `Pur_AccountsPayablePayments`, query as-of AP aging, and insert `Acc_JournalEntries`/`Acc_JournalEntryLines` locking `Acc_JournalSequences ('VISTA.Procurement', FiscalYear)` (with `INSERT IGNORE` fallback) last immediately before `COMMIT`.

16. [`GoodsReceivingService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/GoodsReceivingService.vb) & [`AccountsPayableService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/AccountsPayableService.vb) (**Modify**)
    * **Type / Scope:** Procurement Application Services
    * **Proposed Changes:** Emit balanced intake GL entry (`Dr 1200`, `Dr 1150` if VAT / `Cr 2010`) with exact 2-decimal `InitialGlCost`; add `Acc_FinancialPeriods (LOCK IN SHARE MODE, IsClosed = 0)` guard, `Pur_AccountsPayablePayments` insertion, and `Dr 2010 / Cr 1010|1020` GL posting in `RecordPaymentAsync`.

17. [`ProcurementServiceTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Services/ProcurementServiceTests.vb), [`ProcurementCujTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Database/ProcurementCujTests.vb), & [`ProcurementDbContractTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Database/ProcurementDbContractTests.vb) (**Modify**)
    * **Type / Scope:** Procurement Unit & CUJ Tests
    * **Proposed Changes:** Assert intake & AP Cash/Bank GL balance, period-lock rejection on AP payments, and `Pur_AccountsPayablePayments` persistence.

18. [`InventoryModels.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Domain/InventoryModels.vb) & [`InventoryDtos.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Domain/InventoryDtos.vb) (**Modify**)
    * **Type / Scope:** Inventory Domain Models & DTOs
    * **Proposed Changes:** Add `InitialGlCost`/`RemainingGlCost` batch properties and audit variance GL summary fields.

19. [`InventoryStoreInterfaces.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Repositories/InventoryStoreInterfaces.vb) & [`StockOperationsStore.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Repositories/StockOperationsStore.vb) (**Modify**)
    * **Type / Scope:** Inventory Repository Layer
    * **Proposed Changes:** Update `RemainingGlCost` atomically on expiry (`0.00`) and stock audit variance (residual centavo absorption on `QuantityRemaining = 0`), and append GL entries locking `Acc_JournalSequences ('VISTA.Inventory', FiscalYear)` last immediately before `COMMIT`.

20. [`ExpiryTrackingService.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Services/ExpiryTrackingService.vb), [`ShrinkageService.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Services/ShrinkageService.vb), & [`InventoryAuditService.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Services/InventoryAuditService.vb) (**Modify**)
    * **Type / Scope:** Inventory Application Services
    * **Proposed Changes:** Post `Dr 5020 / Cr 1200` on expiry/shrinkage write-offs and `Dr 5030 / Cr 1200` (shortage) or `Dr 1200 / Cr 5030` (surplus) on stock audit variances inside `ReadCommitted` transactions.

21. [`InventoryServiceTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Services/InventoryServiceTests.vb), [`InventoryCujTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Database/InventoryCujTests.vb), & [`InventoryDbContractTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Database/InventoryDbContractTests.vb) (**Modify**)
    * **Type / Scope:** Inventory Unit & CUJ Tests
    * **Proposed Changes:** Verify centavo-exact `RemainingGlCost` depletion/write-off/audit variance GL postings.

22. [`PosEnums.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosEnums.vb), [`PosModels.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosModels.vb), & [`PosDtos.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosDtos.vb) (**Modify**)
    * **Type / Scope:** POS Domain Enums, Models & DTOs
    * **Proposed Changes:** Remove duplicate `PaymentMethod` from `PosEnums.vb` (import `Global.VISTA.Shared.Enums`), and add `CashierShift`, `ShiftCloseSummary`, `XReadingReport`, `ZReadingReport`, and AR Aging bucket DTOs.

23. [`PosShiftAndPaymentIntentStore.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosShiftAndPaymentIntentStore.vb) (**Create**), plus [`PosStoreInterfaces.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosStoreInterfaces.vb), [`PosCatalogAndSalesStore.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosCatalogAndSalesStore.vb), [`PosCreditStore.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosCreditStore.vb), & [`MySqlPosTransactionRunner.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/MySqlPosTransactionRunner.vb) (**Modify**)
    * **Type / Scope:** POS Repository / Transaction Layer
    * **Proposed Changes:** Implement `Pos_CashierShifts` (`LOCK IN SHARE MODE` open guard + `RowVersion` close snapshot + `ExpectedCash` SQL aggregation), track `Inv_SaleCogs.GlCostDeducted` & `Pos_SalesReturns.GlCostRestored`, anchor AR aging to unpaid `Pos_SalesTransactions.TransactionDate`, and lock `Acc_JournalSequences ('VISTA.PointOfSale', FiscalYear)` last immediately before `COMMIT`.

24. [`CashierShiftService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/CashierShiftService.vb) (**Create**), plus [`CheckoutService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/CheckoutService.vb), [`CreditManagementService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/CreditManagementService.vb), [`SalesReturnService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/SalesReturnService.vb), [`VoidTransactionService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/VoidTransactionService.vb), & [`PosServices.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/PosServices.vb) (**Modify**)
    * **Type / Scope:** Core POS Services & Composition Root
    * **Proposed Changes:** Implement `CashierShiftService` (`OpenShift`, `GetXReading`, `CloseShift` with `Cash Short/Over (6080)` GL); enforce `Pos_CashierShifts (LOCK IN SHARE MODE, Status = Open)` when `ShiftId` is supplied; post atomic sale/COGS, remainder-capped return (`GlCostRestored`), *utang* collection (with `Acc_FinancialPeriods` lock), and same-shift void GL entries; and block cross-shift voids.

**Phase 1B Checkpoint:** Run `pwsh -File scripts/build_all.ps1` and `pwsh -File scripts/test_all.ps1 -IncludeCuj` for Procurement, Inventory, and POS GL/shift baselines.

---

### Phase 2 (Week 3): Full Accounting Cycle, Financial Statements & BIR GL Clearing

25. [`AccountingEnums.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Domain/AccountingEnums.vb), [`AccountingModels.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Domain/AccountingModels.vb), & [`AccountingDtos.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Domain/AccountingDtos.vb) (**Modify**)
    * **Type / Scope:** Accounting Domain Enums, Models & DTOs
    * **Proposed Changes:** Remove duplicate `PaymentMethod` from `AccountingEnums.vb` (import `Global.VISTA.Shared.Enums`), remove local `ReportPdfResult` from `AccountingDtos.vb` (import `Global.VISTA.Shared.Exporting`), and add `ChartOfAccount`, `JournalEntry`, `JournalEntryLine`, `TrialBalanceRow`, `BalanceSheetReport`, `CashFlowReport`, `SubLedgerReconciliationSummary`, and `CombinedAgingRow` models.

26. [`FinancialStatementArticulationCalculator.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Calculators/FinancialStatementArticulationCalculator.vb) (**Create**) & [`IncomeStatementCalculator.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Calculators/IncomeStatementCalculator.vb) (**Modify**)
    * **Type / Scope:** Pure Financial Calculators (`>= 90%` Branch Coverage)
    * **Proposed Changes:** Implement Unadjusted/Adjusted/Post-Closing Trial Balance aggregation (`Prior Year Unclosed Net Income` and `Current Period Net Income (Unclosed)` rules), GL-backed Balance Sheet (`Assets = Liabilities + Equity`), and Indirect Cash Flow (`CashFlowCategory = 'OperatingWC'` across `11xx`/`12xx`/`20xx`/`21xx` + `1590` `NonCashAdjustment`).

27. [`GeneralLedgerStore.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Repositories/GeneralLedgerStore.vb) (**Create**), plus [`AccountingStoreInterfaces.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Repositories/AccountingStoreInterfaces.vb), [`LedgerAndPeriodStore.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Repositories/LedgerAndPeriodStore.vb), [`VatReportingStore.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Repositories/VatReportingStore.vb), & [`MySqlAccountingTransactionRunner.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Repositories/MySqlAccountingTransactionRunner.vb) (**Modify**)
    * **Type / Scope:** Accounting Repository / Transaction Layer
    * **Proposed Changes:** Query CoA, GL Journal/Ledger, Period/Year-End Closing, Sub-Ledger Reconciliation (`GL 1120`, `GL 2010`, `GL 1200 = SUM(RemainingGlCost)`, unfiled `GL Net VAT`, and operational `Acc_JournalEntryLines` `4010`/`4020` & `5020`/`6xxx` vs. `Acc_RevenueRecords`/`Acc_ExpenseRecords`), AR/AP cross-app aging reads, and lock `Acc_JournalSequences ('VISTA.Accounting', FiscalYear)` last immediately before `COMMIT`.

28. [`GeneralLedgerService.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Services/GeneralLedgerService.vb) & [`FinancialStatementsService.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Services/FinancialStatementsService.vb) (**Create**), plus [`IncomeStatementService.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Services/IncomeStatementService.vb), [`FinancialDashboardService.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Services/FinancialDashboardService.vb), [`VatReportingService.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Services/VatReportingService.vb), & [`AccountingServices.vb`](../../src/VISTA.Accounting/VISTA.Accounting/AccountingServices.vb) (**Modify**)
    * **Type / Scope:** Accounting Services & Composition Root
    * **Proposed Changes:** Implement manual Adjusting Entries (`AllowManualEntry = 1` + open period guard), one-time `"Post Opening Balances"` guard, Fiscal Year-End Closing (`EntryType = Closing -> 3020`), GL-backed Income Statement & Owner/Financial Dashboards, and `FileReturnAsync` open-period guard + `SourceReference` (`VAT-2550M-YYYY-MM` / `VAT-2550Q-YYYY-QN`) month-overlap deduplication + `AmendReturnAsync` counter-entry reversal.

29. [`GeneralLedgerAndStatementsTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Services/GeneralLedgerAndStatementsTests.vb), [`AccountingNotificationQueryServiceTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Services/AccountingNotificationQueryServiceTests.vb), [`AccountingPdfExporterTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Exporting/AccountingPdfExporterTests.vb), & [`GlAndExportPrimitivesTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Shared/GlAndExportPrimitivesTests.vb) (**Create**), plus [`AccountingCalculatorAndExportTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Calculators/AccountingCalculatorAndExportTests.vb), [`AccountingServiceTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Services/AccountingServiceTests.vb), [`AccountingCujTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Database/AccountingCujTests.vb), & [`AccountingDbContractTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Database/AccountingDbContractTests.vb) (**Modify**)
    * **Type / Scope:** Accounting Calculator, Service & CUJ Tests
    * **Proposed Changes:** Assert `>= 90%` calculator branch coverage across Trial Balance, Balance Sheet, and Indirect Cash Flow formulas, `AllowManualEntry = 0` enforcement, `2550M`/`2550Q` deduplication and `AmendReturnAsync` reversal, and multi-period exact-centavo CUJ articulation.

**Phase 2 Checkpoint:** Run `pwsh -File scripts/build_all.ps1` and `pwsh -File scripts/test_all.ps1 -IncludeCuj`.

---

### Phase 4 (Week 4): Live Sandbox E-Wallet Gateway, Recovery & Void Separation

30. [`appsettings.Example.json`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/appsettings.Example.json) (**Modify**)
    * **Type / Scope:** POS Config Template
    * **Proposed Changes:** Document optional `PaymentGateway` (`Provider: "Xendit"`, `SecretKey`, `BaseUrl: "https://api.xendit.co"`) settings in [`appsettings.Example.json`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/appsettings.Example.json).

31. [`IPaymentGatewayClient.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/IPaymentGatewayClient.vb), [`XenditGatewayClient.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/XenditGatewayClient.vb), & [`PaymentIntentService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/PaymentIntentService.vb) (**Create**) *(Xendit activated as gateway provider)*
    * **Type / Scope:** E-Wallet Gateway & Intent Lifecycle Services
    * **Proposed Changes:** Implement injectable `HttpMessageHandler` `IPaymentGatewayClient` / `XenditGatewayClient` (`POST /v2/invoices`, `GET /v2/invoices/{id}`, `POST /invoices/{id}/expire!`, `POST /refunds` with `idempotency-key`), `Pos_PaymentIntents` lifecycle (`CreatePaymentIntentAsync`, `PollAndCompleteAsync`, `ExpireOrCancelIntentAsync`, `PaidUnreconciled` retry/two-phase `RefundingUnreconciled`/cash refund, post-login & shift-close reconciliation), and update `CashierShiftService.CloseShiftAsync` to block open intents (`Pending`, `Paid`, `PaidUnreconciled`, `RefundingUnreconciled`, `RefundingVoid`) with manager `Pending` override (`POS_SHIFT_OVERRIDE`).

32. [`VoidTransactionService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/VoidTransactionService.vb) & [`SalesReturnService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/SalesReturnService.vb) (**Modify**)
    * **Type / Scope:** POS E-Wallet Void & Return Separation
    * **Proposed Changes:** Update `VoidTransactionService` to read `origTx.TransactionDate` unlocked first, acquire locks in Section 4 order (`Acc_FinancialPeriods`, `Pos_CashierShifts`, `Pos_PaymentIntents`, `Pos_SalesTransactions`, `Acc_VatReturns < 2`), commit Phase 1 (`Completed -> RefundingVoid`), call `CreateRefundAsync`, and commit Phase 2; update `SalesReturnService` to lock `Pos_PaymentIntents (Status = 'Completed')` before `Pos_SalesTransactions`, reject `Status IN ('RefundingUnreconciled', 'RefundingVoid', 'Refunded')`, and handle prior-shift returns via manual portal/bank-transfer (`Cr 1030`) or cash payout (`Cr 1010`) only.

33. [`PaymentGatewayAndShiftTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Services/PaymentGatewayAndShiftTests.vb) (**Create**), plus [`PosCalculatorAndPayloadTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Calculators/PosCalculatorAndPayloadTests.vb), [`PosServiceTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Services/PosServiceTests.vb), [`PosCujTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Database/PosCujTests.vb), & [`PosDbContractTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Database/PosDbContractTests.vb) (**Modify**)
    * **Type / Scope:** Offline Fault-Injection & Live CUJ Tests
    * **Proposed Changes:** Cover `IPaymentGatewayClient` mock polling, `PaidUnreconciled` `2190` retry vs. stranded `RefundingUnreconciled`/`RefundingVoid` recovery, `SalesReturnService` double-refund rejection & remainder-capped `GlCostRestored`, `Pos_CashierShifts` `LOCK IN SHARE MODE` & `ExpectedCash`, cross-shift void rejection, manager `Pending` override, and live `vista_test` CUJ verification.

**Phase 4 Checkpoint:** Run `pwsh -File scripts/build_all.ps1` and `pwsh -File scripts/test_all.ps1 -IncludeCuj`.

---

### Phase 5 (Week 5): Composite UX Declutter, Notification Bell & Shared `QuestPDF`

*Tier-1 Mandatory (must complete before Jan 17 freeze): `VISTA.Accounting` PDF statements + `VISTA.PointOfSale` `Z-Reading` PDF + `NotificationBellControl` + composite tab reductions across all 4 apps. Tier-2 Cuttable if behind schedule: secondary operational PDFs in `VISTA.Procurement` and `VISTA.Inventory`.*

34. [`AccountingNotificationQueryService.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Services/AccountingNotificationQueryService.vb), [`PosNotificationQueryService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/PosNotificationQueryService.vb), [`ProcurementNotificationQueryService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/ProcurementNotificationQueryService.vb), & [`InventoryNotificationQueryService.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Services/InventoryNotificationQueryService.vb) (**Create**), plus [`AccountingServices.vb`](../../src/VISTA.Accounting/VISTA.Accounting/AccountingServices.vb), [`PosServices.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/PosServices.vb), [`ProcurementServices.vb`](../../src/VISTA.Procurement/VISTA.Procurement/ProcurementServices.vb), & [`InventoryServices.vb`](../../src/VISTA.Inventory/VISTA.Inventory/InventoryServices.vb) (**Modify**)
    * **Type / Scope:** Cross-App Notification Services (`>= 85%` Line Coverage)
    * **Proposed Changes:** Map `FinancialAlertDto` (Accounting), overdue *utang* + open-shift reminders (POS), `Pur_PriceChangeAlerts` + `Pur_ReorderSuggestions` + overdue AP (Procurement), and expiring/low-stock SKUs (Inventory) to `NotificationItemDto` providers.

35. [`VISTA.Accounting.vbproj`](../../src/VISTA.Accounting/VISTA.Accounting/VISTA.Accounting.vbproj) (retaining `QuestPDF 2026.5.0`), [`QuestPdfReportExporter.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Exporting/QuestPdfReportExporter.vb) (**Modify**), & module-local `ReportPreviewDialog.vb` (+ `.Designer.vb` / `.resx`) (**Deleted in Phase 1A** in favor of [`shared-primitives/UI/ReportPreviewDialog.vb`](../../shared-primitives/UI/ReportPreviewDialog.vb)), plus [`VISTA.PointOfSale.vbproj`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/VISTA.PointOfSale.vbproj), [`VISTA.Procurement.vbproj`](../../src/VISTA.Procurement/VISTA.Procurement/VISTA.Procurement.vbproj), & [`VISTA.Inventory.vbproj`](../../src/VISTA.Inventory/VISTA.Inventory/VISTA.Inventory.vbproj) (**Modify**)
    * **Type / Scope:** Shared `QuestPDF 2026.5.0` Migration & Duplicate Dialog Removal
    * **Proposed Changes:** Route [`QuestPdfReportExporter.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Exporting/QuestPdfReportExporter.vb) builders through `Global.VISTA.Shared.Exporting.VistaA4ReportTemplate`, delete the module-local `.resx`-backed `ReportPreviewDialog` in `VISTA.Accounting` in favor of shared `Shared/UI/ReportPreviewDialog.vb`, add `<PackageReference Include="QuestPDF" Version="2026.5.0" />` to POS (Tier-1 `Z-Reading` + *utang* SOA) and Procurement/Inventory (Tier-2 operational PDFs).

36. [`OwnerOverviewCompositeControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/OwnerOverviewCompositeControl.vb), [`GeneralLedgerControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/GeneralLedgerControl.vb), [`FinancialStatementsControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/FinancialStatementsControl.vb), [`BirTaxAndReliefCompositeControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/BirTaxAndReliefCompositeControl.vb), [`AuditAndAdminCompositeControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/AuditAndAdminCompositeControl.vb), [`AdjustingEntryDialog.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Dialogs/AdjustingEntryDialog.vb), [`ChartOfAccountsDialog.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Dialogs/ChartOfAccountsDialog.vb), [`OpeningBalancesDialog.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Dialogs/OpeningBalancesDialog.vb), [`SubLedgerReconciliationDialog.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Dialogs/SubLedgerReconciliationDialog.vb), & [`TaxRemittanceDialog.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Dialogs/TaxRemittanceDialog.vb) (**Create**), plus [`IncomeStatementControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/IncomeStatementControl.vb), [`FinancialOverviewControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/FinancialOverviewControl.vb), [`OwnerDashboardControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/OwnerDashboardControl.vb), [`VatReturnControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/VatReturnControl.vb), [`VatReliefControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/VatReliefControl.vb), [`TamperAuditControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/TamperAuditControl.vb), [`UserPermissionManagementControl.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Controls/UserPermissionManagementControl.vb), [`OperatingExpenseDialog.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Dialogs/OperatingExpenseDialog.vb), [`AccountingMainForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/AccountingMainForm.vb), [`AccountingManagerShellForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/AccountingManagerShellForm.vb), [`AccountingOwnerShellForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/AccountingOwnerShellForm.vb), [`AccountingSuperAdminShellForm.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/AccountingSuperAdminShellForm.vb), [`AccountingShellHelper.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Forms/AccountingShellHelper.vb), & [`PreviewHarness.vb`](../../src/VISTA.Accounting/VISTA.Accounting/Preview/PreviewHarness.vb) (**Modify**)
    * **Type / Scope:** `VISTA.Accounting` Composite UI (`6` Tabs + Modals)
    * **Proposed Changes:** Host `OwnerOverviewCompositeControl` (for `Owner`), `GeneralLedgerControl` (3 sub-views via `30px` segmented switcher + `ChartOfAccountsDialog`/`AdjustingEntryDialog`/`OpeningBalancesDialog`/`TaxRemittanceDialog`), `FinancialStatementsControl` (4 sub-views via `30px` segmented switcher + `Sub-Ledger Reconciliation` status strip & `SubLedgerReconciliationDialog` in `"Export / Tools"`), `BirTaxAndReliefCompositeControl` (wrapping `VatReturnControl` + `VatReliefControl`), and `AuditAndAdminCompositeControl` (wrapping `TamperAuditControl` + `UserPermissionManagementControl`) within `AccountingOwnerShellForm`'s `567px` vertical budget plus `NotificationBellControl`.

37. [`PosPdfReportExporter.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Exporting/PosPdfReportExporter.vb), [`PosPdfReportExporterTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Exporting/PosPdfReportExporterTests.vb), [`ShiftManagementControl.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/ShiftManagementControl.vb), [`EWalletPaymentDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/EWalletPaymentDialog.vb), & [`ShiftCloseDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/ShiftCloseDialog.vb) (**Create**), plus [`SalesCartControl.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/SalesCartControl.vb), [`TransactionHistoryControl.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/TransactionHistoryControl.vb), [`CreditManagementControl.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/CreditManagementControl.vb), [`SalesReturnDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/SalesReturnDialog.vb), [`VoidTransactionDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/VoidTransactionDialog.vb), [`PosMainForm.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/PosMainForm.vb), [`PosManagerShellForm.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/PosManagerShellForm.vb), [`PosOwnerShellForm.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/PosOwnerShellForm.vb), [`PosShellHelper.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/PosShellHelper.vb), & [`PreviewHarness.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Preview/PreviewHarness.vb) (**Modify**)
    * **Type / Scope:** `VISTA.PointOfSale` Composite UI (`4` Tabs + Modals)
    * **Proposed Changes:** Consolidate POS to `4` top-level sidebar tabs (`Counter Checkout` with `"Pay & Issue OR (F12)"`, `Shifts (X/Z)` + `Z-Reading` PDF, `Transactions` with `PaidUnreconciled` retry/refund recovery, `Utang (Credit)` with Aging + SOA PDF, and top-bar `VAT Settings` gear + `NotificationBellControl`; read-only `PosOwnerShellForm` exposes `3` tabs—`Shifts (X/Z)`, `Transactions`, `Utang (Credit)`—omitting `Counter Checkout` and `VAT Settings`), run post-login intent reconciliation, and add `EWalletPaymentDialog` (`2.5s` async polling + browser button).

38. [`SuppliersAndReorderCompositeControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/SuppliersAndReorderCompositeControl.vb) & [`ProcurementPdfReportExporter.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Exporting/ProcurementPdfReportExporter.vb) (**Create**), plus [`RecordPaymentDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/RecordPaymentDialog.vb), [`AccountsPayableControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/AccountsPayableControl.vb), [`PurchaseOrderListControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/PurchaseOrderListControl.vb), [`GoodsReceivingControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/GoodsReceivingControl.vb), [`ProcurementMainForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementMainForm.vb), [`ProcurementManagerShellForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementManagerShellForm.vb), [`ProcurementOwnerShellForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementOwnerShellForm.vb), [`ProcurementShellHelper.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementShellHelper.vb), [`Program.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Program.vb), & [`PreviewHarness.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Preview/PreviewHarness.vb) (**Modify**)
    * **Type / Scope:** `VISTA.Procurement` Composite UI (`5` Tabs)
    * **Proposed Changes:** Add `PaymentMethod` (`Cash`/`BankTransfer`) and `ReferenceNumber` inputs in `RecordPaymentDialog`, AP aging/payment history display, wrap `VendorDirectoryControl`/`VendorCatalogControl`/`ReorderSuggestionsControl` in `SuppliersAndReorderCompositeControl` (`30px` segmented switcher), consolidate to `5` top-level tabs (`Dashboard`, `Purchase Orders`, `Receiving`, `Accounts Payable`, `Suppliers & Reorder`; `OwnerCompositeNavItems` exposes `4` tabs, omitting `Receiving`) with `"Export / Tools"` + `NotificationBellControl`, and wire Tier-2 PO & AP Aging PDF exports (`ProcurementPdfReportExporter`).

39. [`ExpiryAndShrinkageCompositeControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/ExpiryAndShrinkageCompositeControl.vb) & [`InventoryPdfReportExporter.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Exporting/InventoryPdfReportExporter.vb) (**Create**), plus [`StockDashboardControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/StockDashboardControl.vb), [`StockAuditControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/StockAuditControl.vb), [`InventoryMainForm.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Forms/InventoryMainForm.vb), [`InventoryManagerShellForm.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Forms/InventoryManagerShellForm.vb), [`InventoryOwnerShellForm.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Forms/InventoryOwnerShellForm.vb), [`InventoryShellHelper.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Forms/InventoryShellHelper.vb), [`Program.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Program.vb), & [`PreviewHarness.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Preview/PreviewHarness.vb) (**Modify**)
    * **Type / Scope:** `VISTA.Inventory` Composite UI (`4` Tabs)
    * **Proposed Changes:** Wrap `ExpiryMonitorControl` + `ShrinkageControl` inside `ExpiryAndShrinkageCompositeControl` (`30px` segmented switcher), consolidate to `4` top-level tabs (`Stock Dashboard`, `Products & Pricing`, `Expiry & Shrinkage`, `Stock Audit`) with `"Export / Tools"` + `NotificationBellControl`, and wire Tier-2 Stock Valuation & Stock Audit PDF exports (`InventoryPdfReportExporter`).

40. [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) (**Modify**), [`PosUiLayoutTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Controls/PosUiLayoutTests.vb) (**Create**), & Existing Layout Test Suites ([`ProcurementUiLayoutTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Controls/ProcurementUiLayoutTests.vb), [`InventoryUiLayoutTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Controls/InventoryUiLayoutTests.vb), [`AccountingUiLayoutTests.vb`](../../src/VISTA.Accounting/VISTA.Accounting.Tests/Controls/AccountingUiLayoutTests.vb)) (**Modify**)
    * **Type / Scope:** Visual Audit Script & Layout Unit Tests
    * **Proposed Changes:** Update `$targets` in [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) to add `SuppliersAndReorderCompositeControl`, `ExpiryAndShrinkageCompositeControl`, `ShiftManagementControl`, `EWalletPaymentDialog`, `ShiftCloseDialog`, `OwnerOverviewCompositeControl`, `GeneralLedgerControl`, `FinancialStatementsControl`, `BirTaxAndReliefCompositeControl`, `AuditAndAdminCompositeControl`, `AdjustingEntryDialog`, `ChartOfAccountsDialog`, `OpeningBalancesDialog`, `SubLedgerReconciliationDialog`, `TaxRemittanceDialog`, and shared `ReportPreviewDialog`; remove the deleted local `VISTA.Accounting/Dialogs/ReportPreviewDialog` target; and verify `1280×720` (`100%`/`150%` DPI), `1920×1080`, and modals `<= 960×640` under `VistaLayoutAuditor` `Strict`.

**Phase 5 Checkpoint:** Run `pwsh -File scripts/build_all.ps1`, `pwsh -File scripts/test_all.ps1`, and `pwsh -File scripts/preview_ui.ps1` + Layer-2 Visual Review.

---

### Phase 6 (Week 6): Defense Demo Seeding, Living Documentation & Full QA Gate

41. [`scripts/seed_defense_demo.ps1`](../../scripts/seed_defense_demo.ps1) (**Create**, upgraded in Wave 1–2 to gate on `09_cross_module_hardening.sql` with `11` centavo assertions)
    * **Type / Scope:** PowerShell Defense Demo Seed Script
    * **Proposed Changes:** Accept `-Database`, `-DbHost`, `-Port`, `-AdminUser`, `-AdminPwd`, `[switch]$NonVat`, `[switch]$SkipPasswordRotation`, and `-ClientExe` (mirroring [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1)); default `IsVatRegistered = 1` (or `0` when `-NonVat` is set to demonstrate `2551Q` 3% percentage tax); post opening balances (`1010 Cash on Hand = ₱50,000.00`, `1020 Cash in Bank = ₱250,000.00`, `3010 Owner's Capital = ₱300,000.00`); insert sample `2026-12` and `2027-01` operational transactions; and verify `2026 -> 2027` `Pos_ReceiptSequence` rollover inside a rolled-back probe transaction while leaving [`db/04_seed.sql`](../../db/04_seed.sql) zero-balance for baseline CUJ tests.

42. [`vista_4app_architecture.md`](vista_4app_architecture.md), [`vista_schema_ddl.md`](vista_schema_ddl.md), [`vista_procurement.md`](vista_procurement.md), [`vista_inventory.md`](vista_inventory.md), [`vista_pos.md`](vista_pos.md), [`vista_accounting.md`](vista_accounting.md), [`vista_design_system.md`](vista_design_system.md), [`docs/README.md`](../README.md), & [`SITEMAP.md`](SITEMAP.md) (**Modify**)
    * **Type / Scope:** Living Technical Specifications & Sitemap
    * **Proposed Changes:** Synchronize the `35`-file shared-primitives manifest (`34` Capstone + `ActivityLogWriter.vb`), [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql) schema/triggers/grants, extended global lock order, cashier shift and `Pos_PaymentIntents` workflows, composite tab specifications, and [`SITEMAP.md`](SITEMAP.md) registration.

### Verification Plan

*   **Shared Primitives & Project Audit:** `pwsh -File scripts/verify_shared_primitives.ps1 -Sync` followed by `pwsh -File scripts/verify_shared_primitives.ps1` must confirm `34/34` Capstone parity (`35/35` current) across all 4 `Shared/` trees, zero stray files, strict VB flags (`OptionStrict On`, `OptionExplicit On`, `OptionCompare Binary`, `TreatWarningsAsErrors true`), and zero cross-solution `<ProjectReference>` links.
*   **All-Solution Release Build:** `pwsh -File scripts/build_all.ps1` must compile all `4` `.slnx` solutions in `Release` with `0` errors and `0` warnings.
*   **Database Provisioning & Migration Guard:** `pwsh -File scripts/provision_db.ps1` must execute `01..06` cleanly on `vista_central` and `vista_test`, backfill existing `Inv_StockBatches`/`Inv_SaleCogs`, and verify `SchemaVersionVerifier` rejects un-migrated databases (`Exit 2`).
*   **Unit, Coverage & Live MariaDB CUJ Tests:** `pwsh -File scripts/test_all.ps1 -IncludeCuj` must execute with `100%` passing tests (`0` failed, `0` skipped), enforcing `>= 90%` branch coverage on `*.Calculators.*` / `VatCalculator` and `>= 85%` line coverage on `*.Services.*` and `$pureSharedCoveredClasses`.
*   **Visual & Layout Audit (`Strict` + Layer-2):** `pwsh -File scripts/preview_ui.ps1` (`VistaLayoutAuditor` `Strict` at `1280×720` `100%`/`150%` DPI, `1920×1080`, modals `<= 960×640`) plus Layer-2 visual review must pass with zero horizontal scrollbars, zero clipped controls, and all Tier-1 `QuestPDF` exports producing non-empty `%PDF-` files.
*   **Documentation Links & Hygiene:** `pwsh -File scripts/verify_docs_links.ps1` must pass with zero broken links, zero links into `docs/archive/`, and full [`SITEMAP.md`](SITEMAP.md) registration.
*   **Week 6 Defense Rehearsal & QA:** Run [`scripts/seed_defense_demo.ps1`](../../scripts/seed_defense_demo.ps1), execute [`vista_adversarial_desktop_qa.md`](vista_adversarial_desktop_qa.md) (`150%` DPI smoke + 4-app cross-module relay against `vista_test`), verify Accountant centavo tie-out across all statements and sub-ledgers, and complete a timed 20-minute defense rehearsal with `0` crashes.

--------------------------------------------------------------------------------

*Drafted with EGM*
