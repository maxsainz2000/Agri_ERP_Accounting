# VISTA Point of Sale Application & Domain Specification (`VISTA.PointOfSale`)

*   **Author:** Max Sainz
*   **Status:** Implemented
*   **Date:** 2026-12-09
*   **Target Solution:** [`src/VISTA.PointOfSale/VISTA.PointOfSale.slnx`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.slnx)
*   **Related Specs:** [`vista_4app_architecture.md`](vista_4app_architecture.md), [`vista_schema_ddl.md`](vista_schema_ddl.md), [`vista_procurement.md`](vista_procurement.md), [`vista_inventory.md`](vista_inventory.md), [`vista_accounting.md`](vista_accounting.md), [`vista_design_system.md`](vista_design_system.md), [`SITEMAP.md`](SITEMAP.md)

---

## Overview

**Document 5 of 7.** `VISTA.PointOfSale` targets a standalone `.NET 10` Visual Basic .NET Windows Forms desktop terminal application under `src/VISTA.PointOfSale/` within the four-application **VISTA** agricultural retail Enterprise Resource Planning (ERP) suite (`vista_pos` MariaDB identity over centralized `vista_central`; see [`vista_4app_architecture.md`](vista_4app_architecture.md), referred to below as the **Hub**). Each terminal binary loads a per-station `VistaApp:TerminalId` (such as `"POS-01"` through `"POS-04"`), compiles independently with zero cross-solution `<ProjectReference>` links or shared custom DLLs, and coordinates across departments solely through parameterized `MySqlConnector 2.6.2` SQL transactions.

Inside the `48`-table schema ([`vista_schema_ddl.md`](vista_schema_ddl.md), [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql), [`db/07_activity_logs.sql`](../../db/07_activity_logs.sql)), `VISTA.PointOfSale` owns the **`12` `Pos_*` tables** (`Pos_CreditAccounts`, `Pos_CreditPayments`, `Pos_VatConfiguration`, `Pos_ReceiptSequence`, `Pos_TransactionSequences`, `Pos_SalesTransactions`, `Pos_SalesTransactionLines`, `Pos_SalesReturns`, `Pos_OfficialReceipts`, `Pos_ReceiptIntegrity`, `Pos_CashierShifts`, `Pos_PaymentIntents`), shares `Global.VISTA.Shared.Enums.PaymentMethod`, posts balanced double-entry GL entries (`JE-POS-YYYY`) across all sales, returns, voids, *utang* settlements, and shift variances, logs `POS_CHECKOUT`/`POS_RETURN`/`POS_VOID`/`VAT_CONFIG_UPDATED` to `Sys_ActivityLogs`, provides debounced live catalog search, double-click cart quantity editing ([`CartQuantityPromptDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CartQuantityPromptDialog.vb)), categorized `%`/`₱` cart discounts ([`CartDiscountDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CartDiscountDialog.vb)), and period reference visibility on [`DailySummaryControl.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/DailySummaryControl.vb) ([`vista_proposal_reconciliation.md`](vista_proposal_reconciliation.md)), and consolidates into `4` top-level tabs (`Counter Checkout`, `Shifts (X/Z)`, `Transactions`, `Utang (Credit)`) with top-bar `VAT Settings`, `NotificationBellControl` ([`PosNotificationQueryService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/PosNotificationQueryService.vb)), and `QuestPDF` `Z-Reading` / *utang* SOA reports ([`PosPdfReportExporter.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Exporting/PosPdfReportExporter.vb)) across five operational domains:

1.  **Counter Sales Checkout & Official Receipt (`OR`) Issuance:** Reads live active SKUs from `v_ProductCatalog` and `Inv_Products`, supports a `1`-slot in-memory held cart, calculates proportional cart-discount proration (`MidpointRounding.ToEven`) and line-level Bureau of Internal Revenue (`BIR`) Value-Added Tax (`VAT`) decomposition, depletes unexpired `Inv_StockBatches` in First-In, First-Out (`FIFO`) order (`GlCostDeducted`), writes `Inv_StockMovements` (`'Sale'`), `Inv_SaleCogs`, line-level `Acc_RevenueRecords`, and balanced `Acc_JournalEntries` (`Dr 1010/1020/1030/1120/2190, 5010 / Cr 4010, 2110, 1200`), acquires sequential transaction and receipt numbers under direct `FOR UPDATE` row locks, appends SHA-256 hash-chained `Pos_OfficialReceipts` and `Pos_ReceiptIntegrity` snapshots, and prints receipts via WinForms `PrintDocument`.
2.  **Cashier Shift Accountability (`Pos_CashierShifts`, [`CashierShiftService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/CashierShiftService.vb)):** Enforces at most one open shift per `TerminalId` (`ActiveTerminalId`), snapshots `ExpectedCash`/`ClosingFloat`/`CashVariance` at close (`Z-Reading` PDF via [`ShiftCloseDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/ShiftCloseDialog.vb)), posts `Cash Short/Over (6080)` to GL when non-zero, provides mid-shift `X-Reading` summaries ([`ShiftManagementControl.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/ShiftManagementControl.vb)), and blocks cross-shift voids.
3.  **Live Sandbox E-Wallet/QRPh Checkout & Recovery (`Pos_PaymentIntents`, [`XenditGatewayClient.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/XenditGatewayClient.vb), [`PaymentIntentService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/PaymentIntentService.vb)):** Integrates Xendit Invoices & Refunds (`GCASH`, `PAYMAYA`, `QRPH`) with lock-free `2.5s` async polling in [`EWalletPaymentDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/EWalletPaymentDialog.vb), `PaidUnreconciled` (`2190`) recovery (retry checkout or two-phase `RefundingUnreconciled`/cash payout), two-phase `VoidTransactionService` e-wallet voids (`RefundingVoid`), and manager `Pending`-intent shift-close overrides (`POS_SHIFT_OVERRIDE`).
4.  **Customer *Utang* (Store Credit Accounts Receivable, `AR`) & Settlement:** Enforces a zero-balance credit gate (`IsBlocked = 0` and `CurrentBalance = 0.0000`) on `PaymentMethod.Credit` (`4`), tracks outstanding balances and 30-day Manila inactivity overdue accounts (`Pos_CreditAccounts`), and records partial or full non-credit settlements (`Cash = 1`, `GCash = 2`, `BankTransfer = 3`) in `Pos_CreditPayments` with open-period and GL (`Dr 1010/1020/1030 / Cr 1120`) posting, unlocking the account automatically when `CurrentBalance` reaches `0.0000`.
5.  **Transaction History, Receipt Verification, Returns, Voids & VAT Settings:** Supports bounded keyset-paged lookup, receipt print-preview/reprint with deterministic SHA-256 hash verification (recording mismatches to `Acc_TamperAuditLog`), Manager-elevated full or partial `SalesReturnService` returns (`AuthorizedBy`, `GlCostRestored`-capped restocking, remainder-capped proportional refunds, negative `Acc_RevenueRecords` + GL reversals), same-shift Manager/SuperAdmin `VoidTransactionAsync` reversals leaving immutable Official Receipts untouched, Manila daily/weekly/monthly summaries, and `Pos_VatConfiguration (Id = 1)` governance.

Cross-module write isolation is enforced by `vista_pos` database grants (`§3`, [`vista_schema_ddl.md`](vista_schema_ddl.md) `§6`): `VISTA.PointOfSale` holds zero privileges on `Pur_*`, `Acc_ExpenseRecords`, `Inv_ShrinkageRecords`, `Inv_StockAuditRecords`, or `Inv_ProductPriceHistory`, holds `SELECT, UPDATE`-only rights on `Inv_StockBatches` and `Pos_VatConfiguration`, and holds `SELECT, INSERT`-only rights on `Pos_SalesTransactionLines`, `Pos_CreditPayments`, `Pos_SalesReturns`, `Pos_OfficialReceipts`, `Pos_ReceiptIntegrity`, `Inv_StockMovements`, `Inv_SaleCogs`, `Acc_RevenueRecords`, and `Acc_TamperAuditLog`.

---

## The Problem

Porting the external legacy `MerchSys.POS` Windows Presentation Foundation (`WPF`) architecture directly into WinForms would reintroduce seven design defects alongside Hub `## The Problem`:

1.  **Un-Canonicalized Receipt Hashing & EF Core Collection Bugs:** Applying EF Core `.Include().ToListAsync()` hits VB.NET EF Core 10's empty-result defect, while legacy `BuildCanonicalPayload` serializes unnormalized `DateTime.ToString("o")` ticks and variable-scale `Decimal` values—producing false SHA-256 tamper mismatches against MariaDB `DATETIME(6)` and `DECIMAL(18,4)` readbacks.
2.  **Receipt Hash-Chain Tail Scans & Split-Commit Checkouts:** Committing `Pos_SalesTransactions` before invoking `ReceiptService` (`ReceiptIntegrityService.GetPreviousHashAsync` tail scans under `ReadCommitted`) and dispatching post-commit `MediatR` `SaleCompletedEvent` / `SaleCompletedWithVatEvent` handlers forks SHA-256 chains and risks premature `VISTA.Accounting` COGS reads under multi-terminal load.
3.  **Un-Snapshotted Receipt Headers, Hardcoded `12%` Labels & Cached VAT Drift:** Legacy `BirCompliantReceiptBodyComposer` reads mutable `vatConfig` headers, rejects blank `BusinessTIN` on non-VAT receipts, hardcodes `"Output VAT (12%):"`, and computes an un-snapshotted `Percentage Tax` line, while static `VatConfigurationLoader` caching goes stale across concurrent POS terminals.
4.  **Missing VAT Edit Concurrency, Period Guards & Blank-TIN Normalization:** Legacy `VatConfigurationWriter.UpdateAsync` lacks `RowVersion` optimistic concurrency, open-period checks, and explicit SQL `NULL` persistence for blank non-VAT `TIN`s.
5.  **Over-Refunding Returns, Incomplete Void Reversals & Cross-Category Expense Writes:** Legacy `SalesReturnService` refunds `QuantityReturned * UnitPrice` (ignoring discounts), omits Manager elevation (`AuthorizedBy`), clamps negative credit balances to zero instead of blocking over-returns, skips period/VAT checks and row locks, and triggers `Acc_ExpenseRecords` `'Return'` rows without `Inv_SaleCogs` restock caps; `CartService.VoidTransactionAsync` sets only `IsVoided = 1` without reversing batches, AR balances, or `Acc_RevenueRecords`.
6.  **Local-Clock Drift, Unbounded Reprints, Memory Hydration & Deferred Archival Overhead:** Legacy services mix OS local clocks (`DateTime.Now`, `.Date`) with UTC `DATETIME(6)` storage, `DailySummaryService` hydrates raw period transactions and lines into client memory instead of aggregating in SQL, `ReceiptService.PrintReceiptAsync` reprints without hash verification, `Pos_OfficialReceipts` carries a dead `Items` column, and `ReceiptArchivalService` runs row-by-row deletes blocked by BIR triggers.
7.  **Multi-Pane WPF Layout Clipping at `1280×720`:** Packing product search, cart lines, held-cart actions, customer lookup, tender controls, and inline return/history drawers into one view clips headers and causes horizontal scrolling at `1280×720`.

---

## Goals

*   **Standalone Zero-DLL Terminal Application (`src/VISTA.PointOfSale/`):** Deliver independent `.NET 10` VB.NET WinForms and test projects obeying Hub §1 compiler strictness flags, `MySqlConnector 2.6.2`, `QuestPDF 2026.5.0`, WinForms `PrintDocument` printing, and the `35` canonical `Shared/` primitives.
*   **Layered Parameterized Data Access & Deterministic Retries:** Remove EF Core, MediatR, `VatConfigurationLoader` caching, and presentation-layer SQL behind `5` explicit store interfaces, `IPosTransactionRunner` (`IsolationLevel.ReadCommitted` + `DeadlockRetryHelper` `5` attempts / `4` waits on MariaDB `1213`/`1205`), `Shared/Data/MySqlReaderExtensions`, and monotonic `BIGINT UNSIGNED` `RowVersion` checks.
*   **Optimistic Checkout Quote Verification & Atomic Accounting Writes:** Validate UI-quoted `ExpectedUnitPrice`, `ExpectedIsVatRegistered`, `ExpectedVatAmount`, and `ExpectedGrandTotal` against locked `Inv_Products` and `Pos_VatConfiguration` inside `CheckoutService` prior to payment; prorate cart discounts (`ToEven`) with line-summed VAT; deduct unexpired `Inv_StockBatches` FIFO (`(ProductId ASC, ReceiptDate ASC, Id ASC)`); and insert `Inv_StockMovements`, `Inv_SaleCogs`, and line-level `Acc_RevenueRecords` (`GrossProfit = ExVatNet - COGS`).
*   **Single-Lock Receipt Hashing & Deterministic Canonicalization:** Lock pre-seeded `Pos_TransactionSequences (TerminalId, FiscalYear)` and singleton `Pos_ReceiptSequence (Id = 1)` (`FOR UPDATE`) right before `COMMIT` (using monotonic non-regressing `effectiveFiscalYear = Math.Max(seqHead.FiscalYear, manilaYear)`, rolling `NextValue` to `1` on advance while preserving `LastIntegrityHash`), and serialize `CanonicalPayload` using microsecond-truncated UTC `IssueDate` and `"0.0000"` `Decimal` strings.
*   **Enforced `PaymentMethod` Rules & Zero-Tolerance *Utang* Controls:** Enforce `Cash` (`>= GrandTotal` with change), `GCash`/`BankTransfer` (exact `GrandTotal`, `0` change), and `Credit` (`GrandTotal > 0`, locked `IsBlocked = 0` and `CurrentBalance = 0.0000`); restrict credit settlements in `CreditManagementControl` to `Cash`/`GCash`/`BankTransfer` (`<= CurrentBalance`); and track 30-day Manila overdue balances accurately.
*   **Manager-Audited Returns & Same-Order Full Voids:** Gate `SalesReturnService` on open return-date `Acc_FinancialPeriods`, unfiled return-date `Acc_VatReturns` (`< 2`), remainder-capped prorated refunds, non-negative credit checks, `Inv_SaleCogs`-bounded restocking (`(ProductId ASC, ReceiptDate ASC, BatchId ASC)`), post-batch `AuthorizedBy` validation (`Sys_UserAccounts`), and negative `Acc_RevenueRecords`. Gate `VoidTransactionAsync` on `Manager`/`SuperAdmin`, `expectedRowVersion`, open sale-date period and unfiled VAT checks, zero prior returns, immutable ORs, batch/credit reversals, and negative `Acc_RevenueRecords` stamped at `RecordDate = origTx.TransactionDate`.
*   **Integrity Verification, SQL Manila Summaries & VAT Governance:** Verify hashes on receipt preview/reprint (autocommit `Acc_TamperAuditLog`), compute `Asia/Manila` (`UTC+8`) summaries via SQL aggregates (`NetSales = TotalSales - ReturnValue`), and validate BIR TIN format (`^\d{3}-\d{3}-\d{3}(-\d{3}|-\d{5})?$`) with `RowVersion` and open current-Manila period locks in `VatSettingsService`.
*   **4-Role Entry, Role-Routed Shells & Overflow-Free `1280×720` `30/45/25%` Layout:** Route `Cashier (6)` -> `PosMainForm`, `Manager (1)` & `SuperAdmin (3)` -> `PosManagerShellForm`, and `Owner (2)` -> strictly read-only `PosOwnerShellForm` (`Shifts (X/Z)` [`ShiftManagementControl` hosting `DailySummaryControl`], `Transactions`, `Utang (Credit)`; `Roles 4, 5, 7` blocked at login before password rotation); render `SalesCartControl` (`328px | 10px | 100% (416px) | 10px | 252px` nominal 3-pane split) and sibling tabs inside `1016px` usable width at `1280×720` (`100%` DPI) via modal dialogs; and meet offline (`>= 90%` calculator branch, `>= 85%` service statement) and live `vista_test` end-to-end verification gates.

---

## Non-Goals

*   **EF Core, MediatR, In-Memory VAT Caching, Shared DLLs, or IPC:** No `MySql.EntityFrameworkCore`, no cross-solution `<ProjectReference>` links, no `MediatR`, no `VatConfigurationLoader` cache singleton, no `VISTA.Core` assembly, and no IPC channels.
*   **Modifying Frozen `shared-primitives/`:** `VISTA.PointOfSale` consumes the `35` canonical `shared-primitives/` files verbatim ([`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1)) without cross-solution DLLs.
*   **Database-Persisted Held Carts, Split Tenders, or Partial Credit Eligibility:** Held carts live in memory inside `SalesCartControl` (`1` active + `1` held slot), retained across same-user idle unlock and cleared on explicit Sign Out, application close, or different-user unlock; each transaction settles via a single `PaymentMethod`; credit sales require `GrandTotal > 0.00`, reject any customer with `CurrentBalance > 0.0000` or `IsBlocked = 1`, and charge the full `GrandTotal`.
*   **Receipt Archival, Raw ESC/POS Printing, or Full-Year Chain Sweeps:** Cold archival (`Pos_ArchivalSession`, `*Archive`), raw ESC/POS port commands, and full-year `ValidateChainAsync` batch audits (owned by `VISTA.Accounting`) are excluded; POS verifies individual receipts on preview/inspection, prints counter receipts via WinForms `PrintDocument`, and exports `Z-Reading`, `X-Reading`, and *utang* SOA A4 PDFs via shared `QuestPDF` (`VistaA4ReportTemplate`).
*   **Stock Batch Creation, Shrinkage, Procurement, or GL Expense Writes:** `VISTA.PointOfSale` holds zero grants on `Acc_ExpenseRecords`, `Inv_ShrinkageRecords`, or `Pur_*` and cannot insert `Inv_StockBatches`.
*   **Modifying Immutable Receipts or Permitting `Owner` Writes:** `Pos_OfficialReceipts`, `Pos_ReceiptIntegrity`, and `Acc_JournalEntries` remain immutable (`14` BIR/GL/CoA/`Sys_ActivityLogs` triggers); `Owner (2)` signs into read-only `PosOwnerShellForm` (zero write controls; all mutations blocked by `SessionWriteGuard`).

---

## Critical User Journeys (CUJs)

### CUJ 1: Mixed-VAT Multi-Terminal Checkout, Held Cart Recall & Single-Lock Receipt Hash Chain

*   **Given:** `VISTA.PointOfSale.exe` (`TerminalId = "POS-01"`, `vista_pos`) passes `SchemaVersionVerifier.VerifyAsync`, and `cashier` (`UserRole.Cashier`) signs in via `LoginForm`. `Pos_VatConfiguration (Id = 1)` has `IsVatRegistered = True` (`VatRate = 0.1200`, `BusinessTIN = "123-456-789-000"`). `Acc_FinancialPeriods` has `'2026-11'` open (`IsClosed = 0`), and `Pos_ReceiptSequence (Id = 1)` + `Pos_TransactionSequences ('POS-01', 2026)` are pre-seeded. Unexpired batches hold `FERT-001` (`Vatable`, retail `₱1,344.00`, FIFO cost `₱1,000.0000`) and `SEED-001` (`Exempt`, retail `₱656.00`, FIFO cost `₱500.0000`). A second terminal (`POS-02`) checks out `FERT-001` concurrently.
*   **When:** `cashier` scans `1` bag of `FERT-001` and clicks **Hold Cart**, serves another quick `GCash` (`2`) customer paying exact `GrandTotal` (`Change = ₱0.00`), clicks **Recall Cart** (refreshing live prices, stock, and VAT state), adds `1` pack of `SEED-001` (`Subtotal = ₱2,000.00`), applies a `₱100.00` cart discount (`GrandTotal = ₱1,900.00`), selects `Cash` (`1`), enters `₱2,000.00` tendered (`Change = ₱100.00`), and clicks **Pay**.
*   **Then:**
    1.  Holding/recalling operates in memory (`1` held slot), stays intact across same-user idle lock, and clears on Sign Out, exit, or different-user unlock; recalling refreshes live catalog unit prices, VAT treatments, and stock availability via `CheckoutService.GetCatalogItemsByIdsAsync` and `VatSettingsService.GetCurrentAsync`.
    2.  `CheckoutService` checks `SessionWriteGuard`, validates cash tender `>= GrandTotal` (or exact `GrandTotal` for `GCash`/`BankTransfer`), opens `IsolationLevel.ReadCommitted` under `DeadlockRetryHelper` (`5` attempts), locks `Acc_FinancialPeriods` (`LOCK IN SHARE MODE`) and `Pos_VatConfiguration` (`SHARE`), checks `ExpectedUnitPrice`, `ExpectedIsVatRegistered`, `ExpectedVatAmount`, and `ExpectedGrandTotal` against locked state (`ConcurrencyConflictException` on price or VAT shift), sorts distinct `ProductId`s ascending, locks unexpired `Inv_StockBatches` (`(ProductId ASC, ReceiptDate ASC, Id ASC) FOR UPDATE`), verifies total unexpired `QuantityRemaining >= item.Quantity`, deducts FIFO batches, and inserts `Inv_StockMovements` (`'Sale'`).
    3.  Immediately before `COMMIT`, `CheckoutService` locks `Pos_TransactionSequences ('POS-01', 2026)` and singleton `Pos_ReceiptSequence (Id = 1)` (`FOR UPDATE`), allocates `TX-POS-01-2026-0001` and `OR-2026-0001` (`D4` minimum zero-padding; rolling `NextValue` to `1` on fiscal year advance while keeping `LastIntegrityHash`), prorates the `₱100.00` discount (`ToEven`: `FERT-001` `₱67.20`, `SEED-001` `₱32.80`), computes line-summed VAT (`VatableSales = ₱1,140.00`, `VatExemptSales = ₱623.20`, `OutputVat = ₱136.80`), and persists `SalesTransactionLine.Treatment = EffectiveTreatment`.
    4.  `CheckoutService` inserts `Pos_SalesTransactions`, `Pos_SalesTransactionLines`, **`Inv_SaleCogs`** (using the inserted `Pos_SalesTransactions.Id`), `Pos_OfficialReceipts`, `Pos_ReceiptIntegrity` (`RetentionExpiresAt = utcNow.AddYears(10)`, `SHA256(canonicalPayload & previousHash)` with microsecond-normalized UTC `IssueDate` and `"0.0000"` decimal strings), and two line-level `Acc_RevenueRecords` rows (`GrossProfit = (VatableAmount + VatExemptAmount + ZeroRatedAmount) - COGS`: `FERT-001` `₱140.00`, `SEED-001` `₱123.20`), updates `Pos_ReceiptSequence.LastIntegrityHash` + `RowVersion`, and commits without deadlocks or hash forks against `POS-02`.
    5.  `SalesCartControl` clears the active cart immediately on commit and invokes `_printer.Print(BirCompliantReceiptBodyComposer.Compose(CheckoutResult.Receipt, CheckoutResult.Transaction))`, rendering dynamic `Output VAT (12%):` and `Change: ₱100.00` directly without opening `ReceiptPreviewDialog` (displaying a non-fatal error dialog offering `ReceiptPreviewDialog` recovery only if printing fails).

### CUJ 2: Customer *Utang* Credit Gate, Non-Credit Settlement, Overdue Tracking & Concurrency Recovery

*   **Given:** Customer `Maria Santos` (`Pos_CreditAccounts.Id = 2`) has `CurrentBalance = ₱0.0000`, `IsBlocked = 0`. Two registers or back-office sessions view her account (`RowVersion = 1`).
*   **When:**
    1.  `cashier` completes a `₱1,500.00` sale on `PaymentMethod.Credit` (`4`) for `Maria Santos`, then attempts a second `Credit` sale for her before settlement.
    2.  In `CreditManagementControl`, `cashier` attempts to settle `₱500.00` using `PaymentMethod.Credit` (`4`), then attempts `₱2,000.00` via `GCash`, and finally records `₱1,000.00` via `GCash` while a concurrent session already updated her account (`RowVersion = 2`), refreshes via `ConcurrencyConflictForm`, and settles the remaining `₱500.00` via `BankTransfer` (`3`).
*   **Then:**
    1.  The first credit sale locks `Pos_CreditAccounts (Id = 2) FOR UPDATE`, verifies `IsBlocked = 0` and `CurrentBalance = 0.0000` and `GrandTotal > 0.00`, increments `CurrentBalance` and `TotalCreditExtended` by `₱1,500.00`, sets `IsBlocked = 1` (`newBalance > 0.0000`) and `LastTransactionDate = utcNow`, and increments `RowVersion`; the second credit attempt fails with `CreditBlockedException`.
    2.  `CreditManagementService.RecordPaymentAsync` rejects `PaymentMethod.Credit` (`4`) and overpayments (`> CurrentBalance`), throws `ConcurrencyConflictException` on stale `RowVersion` (handled via `ConcurrencyConflictForm`), records valid `GCash`/`BankTransfer`/`Cash` payments in `Pos_CreditPayments` with zero writes to `Acc_ExpenseRecords`, unlocks `IsBlocked = 0` once `CurrentBalance = 0.0000`, and flags unpaid accounts inactive for `>= 30` Manila days in the Overdue KPI/filter.

### CUJ 3: Receipt Tamper Detection, Manager-Elevated Partial Return & Manager Void Reversal

*   **Given:** `TX-POS-01-2026-0001` (`Cash`, from CUJ 1: `FERT-001` `₱1,276.80` net, `OutputVat = ₱136.80`, `COGS = ₱1,000.00`; `SEED-001` `₱623.20` net, `COGS = ₱500.00`) and an unreturned `Cash` sale `TX-POS-01-2026-0003` (`SEED-002`, `₱500.00` net, `COGS = ₱400.00`) exist in open period `'2026-11'` with zero `Filed` (`2`) `Acc_VatReturns`. Separately, an external test modifies `Pos_SalesTransactionLines` on a test receipt row (or crafts a pre-tampered `Pos_OfficialReceipts` / `Pos_ReceiptIntegrity` pair at `INSERT` time, since BIR triggers prohibit post-insert `UPDATE`).
*   **When:**
    1.  `cashier` triggers receipt integrity verification / reprint on the tampered test receipt in `TransactionHistoryControl`.
    2.  `cashier` initiates a return of `1` bag of `FERT-001` (`IsRestocked = True`) on `TX-POS-01-2026-0001` and completes `ManagerOverrideDialog` (`manager` credentials); later, `manager` signs in and voids `TX-POS-01-2026-0003` with reason `"Cashier key entry error"`.
*   **Then:**
    1.  Recomputing `SHA256(canonicalPayload & PreviousHash)` detects the mismatch, inserts a tamper row into `Acc_TamperAuditLog` on a separate autocommit connection (`SourceApp = 'VISTA.PointOfSale'`, `MachineName`, `OperatingUser`), and alerts the operator while refusing silent unverified reprinting.
    2.  `SalesReturnService.ProcessReturnAsync` locks `Acc_FinancialPeriods` (`ReturnDate`, `LOCK IN SHARE MODE`), checks zero `Filed`/`Amended` `Acc_VatReturns` covering `ReturnDate`, locks `Pos_SalesTransactions ... FOR UPDATE` (`IsVoided = 0`), reads `Pos_SalesTransactionLines` (`LOCK IN SHARE MODE`), and checks `0 < qty <= remainingReturnable`. It computes remainder-capped refund `₱1,276.80` and `OutputVat = -₱136.80` from `origTx.IsVatRegisteredSnapshot` + `origLine.Treatment`, restores `1` bag to `Inv_StockBatches` bounded by `Inv_SaleCogs` (locked `(ProductId ASC, ReceiptDate ASC, BatchId ASC) FOR UPDATE`), verifies `AuthorizedBy` (`Sys_UserAccounts` `Role IN (1, 3)` and `IsActive = 1` `LOCK IN SHARE MODE`), logs `Inv_StockMovements` (`'Return'`), inserts `Pos_SalesReturns` (`AuthorizedBy = 'manager'`), and writes negative line-level `Acc_RevenueRecords` (`QuantitySold = -1`, `NetAmount = -₱1,276.80`, `COGS = -₱1,000.00`, `GrossProfit = -₱140.00`, zero `Acc_ExpenseRecords`; credit returns reject `CurrentBalance < RefundNet`).
    3.  `VoidTransactionAsync` verifies `Manager`/`SuperAdmin` role, `expectedRowVersion` (`ConcurrencyConflictException` before `IsVoided`), open `Acc_FinancialPeriods`, and unfiled `Acc_VatReturns (< 2)` on `TransactionDate`, then locks `Pos_SalesTransactions ... FOR UPDATE` and rejects if any `Pos_SalesReturns` exist. It leaves `Pos_OfficialReceipts` and `Pos_ReceiptIntegrity` untouched (trigger-protected), sets `IsVoided = 1` + `VoidReason` + `RowVersion + 1`, restores `Inv_StockBatches` (`(ProductId ASC, ReceiptDate ASC, BatchId ASC) FOR UPDATE`), logs `Inv_StockMovements` (`'Adjustment'`), reverses `Pos_CreditAccounts` if `Credit`, and inserts negative line-level `Acc_RevenueRecords` (`RecordDate = origTx.TransactionDate`, `CreatedAt = utcNow`, `-₱500.00` net, `-₱400.00` COGS, `-₱100.00` GrossProfit, zero `Acc_ExpenseRecords`).

### CUJ 4: Manila Shift Summaries, VAT Configuration Governance & `1280×720` `30/45/25%` Verification

*   **Given:** Open Manila period `'2026-11'` contains completed sales, returns, and voided transactions. Non-POS roles (`p_clerk`, `inv_clerk`, `accountant`) and POS-allowed roles (`cashier`, `manager`, `owner`, `superadmin`) exist in `Sys_UserAccounts`.
*   **When:**
    1.  `p_clerk` tries signing into `VISTA.PointOfSale.exe`; `owner` signs into `PosOwnerShellForm`; `cashier` opens `DailySummaryControl` for Daily/Weekly/Monthly `Asia/Manila` (`PHT`, `UTC+8`) periods; `manager` updates `Pos_VatConfiguration (Id = 1)` with TIN `"123-456-789-00000"`.
    2.  [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) captures all `VISTA.PointOfSale` desktop screens (`1280×720` `100%` DPI and `1920×1080` for login, role shells, and controls).
*   **Then:**
    1.  `LoginForm` rejects `Roles 4, 5, 7` before password rotation (`SessionContext.ClearSession()`). `Owner` opens read-only `PosOwnerShellForm` (`TransactionHistoryControl`, `CreditManagementControl`, `DailySummaryControl`; zero checkout/write actions; `SessionWriteGuard` rejects mutations). `DailySummaryControl` computes `PHT` cutoffs excluding voided sales via SQL aggregates, displaying `TotalSales`, `ReturnValue`, `NetSales = TotalSales - ReturnValue`, `PaymentBreakdown`, and Top-5 products (`TotalRevenue = SUM(l.LineTotal)`, ordered `QuantitySold DESC, TotalRevenue DESC, ProductId ASC`).
    2.  `PosMainForm` hides `VatSettingsControl` in navigation for `Cashier` (and `VatSettingsService.UpdateAsync` throws `UnauthorizedWriteException`); `Manager`/`SuperAdmin` saves validate `^\d{3}-\d{3}-\d{3}(-\d{3}|-\d{5})?$`, require an open current-Manila `Acc_FinancialPeriods` row, check `Pos_VatConfiguration.RowVersion`, update `EffectiveFrom = utcNow` (persisting SQL `NULL` for blank non-VAT `BusinessTIN`), and write directly without in-memory caching so subsequent checkouts reflect updated rates immediately.
    3.  `SalesCartControl` renders its nominal 3-pane workspace (`328px` catalog search | `10px` gutter | `100% (416px)` cart + bottom bar | `10px` gutter | `252px` totals/tender stack) alongside `TransactionHistoryControl`, `CreditManagementControl`, `DailySummaryControl`, `VatSettingsControl`, and modal dialogs within `1016px` usable host width at `1280×720` with zero horizontal scrollbars or clipped labels.

---

## Technical Plan (Architecture)

### 1. Standalone Solution Topology & Startup Lifecycle

`VISTA.PointOfSale` targets `src/VISTA.PointOfSale/` with zero cross-solution `<ProjectReference>` links, zero shared custom DLLs, zero EF Core (`MySql.EntityFrameworkCore`), zero `MediatR`, and zero IPC (referencing `QuestPDF 2026.5.0` via `VistaA4ReportTemplate` for `Z-Reading`, `X-Reading`, and *utang* SOA PDFs).

```text
src/VISTA.PointOfSale/
├── VISTA.PointOfSale.slnx
├── VISTA.PointOfSale/
│   ├── VISTA.PointOfSale.vbproj          (WinExe, net10.0-windows, OptionStrict On, TreatWarningsAsErrors, InternalsVisibleTo Tests)
│   ├── Program.vb                        (Composition root, #If DEBUG --preview-batch, SchemaVersionVerifier)
│   ├── PosServices.vb                    (Typed DI container for TerminalId, 10 services, AuthenticationService, WinFormsReceiptPrinter)
│   ├── appsettings.Example.json          (Template: Uid=vista_pos, TerminalId="POS-01", PaymentGateway; live json gitignored)
│   ├── Preview/
│   │   └── PreviewHarness.vb             (#If DEBUG batch preview harness for shell, control, and modal targets)
│   ├── Shared/                           (35 frozen byte-identical files from shared-primitives/)
│   ├── Domain/                           (PosEnums, PosModels, PosDtos, CreditBlockedException, PosDateNormalization)
│   ├── Calculators/                      (PosVatAndDiscountCalculator, CanonicalReceiptPayloadBuilder)
│   ├── Exporting/                        (PosPdfReportExporter)
│   ├── Printing/                         (BirCompliantReceiptBodyComposer, WinFormsReceiptPrinter)
│   ├── Repositories/                     (PosStoreInterfaces, MySqlPosTransactionRunner,
│   │                                      PosCatalogAndSalesStore, PosCreditStore, PosReceiptAndVatStore,
│   │                                      PosShiftAndPaymentIntentStore)
│   ├── Services/                         (CheckoutService, CreditManagementService, SalesReturnService,
│   │                                      VoidTransactionService, ReceiptIntegrityService,
│   │                                      DailySummaryService, VatSettingsService, CashierShiftService,
│   │                                      PaymentIntentService, IPaymentGatewayClient, XenditGatewayClient,
│   │                                      PosNotificationQueryService)
│   ├── Forms/                            (LoginForm, SessionTimeoutWarningForm, ConcurrencyConflictForm,
│   │                                      ManagerOverrideDialog, PosShellHelper,
│   │                                      PosMainForm, PosManagerShellForm, PosOwnerShellForm)
│   ├── Controls/                         (SalesCartControl, ShiftManagementControl, TransactionHistoryControl,
│   │                                      CreditManagementControl, DailySummaryControl, VatSettingsControl)
│   └── Dialogs/                          (CreditCustomerPickerDialog, CartDiscountDialog, ReceiptPreviewDialog,
│                                          SalesReturnDialog, VoidTransactionDialog, CreditAccountEditorDialog,
│                                          RecordCreditPaymentDialog, CreditAccountHistoryDialog,
│                                          ShiftCloseDialog, EWalletPaymentDialog)
└── VISTA.PointOfSale.Tests/
    ├── VISTA.PointOfSale.Tests.vbproj    (net10.0-windows, UseWindowsForms=true, xunit 2.9.3, coverlet 6.0.4)
    ├── AssemblyInfo.vb                   (DisableTestParallelization:=True & PosTestCollectionOrderer)
    ├── Shared/                           (9 baseline Shared primitive unit test files)
    ├── Calculators/                      (PosCalculatorAndPayloadTests.vb: >= 90% branch coverage)
    ├── Controls/                         (PosUiLayoutTests.vb)
    ├── Exporting/                        (PosPdfReportExporterTests.vb)
    ├── Services/                         (PosServiceTests.vb, PaymentGatewayAndShiftTests.vb, PosNotificationQueryServiceTests.vb)
    └── Database/                         (PosDbContractTests.vb & PosCujTests.vb: Trait Category=CUJ)
```

*   **Inherited Hub Standards & Terminal Configuration:** Compiler strictness flags (`OptionStrict On`, `OptionExplicit On`, `OptionCompare Binary`, `TreatWarningsAsErrors`), NuGet packages (`MySqlConnector 2.6.2`, `Konscious.Security.Cryptography.Argon2 1.3.0`, `QuestPDF 2026.5.0`), the `35` canonical `shared-primitives/` files (including `Enums/PaymentMethod`, `Finance/{GlAccountCodes,JournalPostingBuilder}`, `Exporting/{ReportDocumentSpec,ReportPdfResult,VistaA4ReportTemplate}`, and `UI/{NotificationItemDto,NotificationBellControl,ReportPreviewDialog}`), Argon2id credential policy, and `LoginForm` lockout rules inherit directly from Hub §1, §5, §7, and [`vista_design_system.md`](vista_design_system.md). `ManagerOverrideDialog` resides in `Forms/` (invoking `AuthenticationService.VerifyManagerOverrideAsync` and returning verified `AuthorizedBy As String` on `DialogResult.OK`). `appsettings.Example.json` configures `Uid=vista_pos`, `VistaApp:AppName="VISTA.PointOfSale"`, `VistaApp:TerminalId="POS-01"` (`"POS-01"`..`"POS-04"`, required non-empty `<= 32` chars matching `VARCHAR(32)` in [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql)), and `PaymentGateway` (`Provider`, `SecretKey`, `BaseUrl`, parsed into `PaymentGatewayOptions` with `RequestTimeoutSeconds = 15`).
*   **Startup, Idle Lock & Held-Cart Lifecycle (`Program.vb`, `PosMainForm`, `PosManagerShellForm`, `PosOwnerShellForm`, `SalesCartControl`):**
    1.  `#If DEBUG --preview-batch=<manifest.json>` delegates to [`PreviewHarness.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Preview/PreviewHarness.vb) and `VistaLayoutAuditor.RunBatch` under `HighDpiMode.DpiUnaware`, capturing `40` deterministic PNGs in a single process launch (`9` screens at `1280×720` and `1920×1080`, `3` `LoginForm` states, `14` natural-size modals `<= 960×640`, and `5` state captures) with frozen `ManilaBusinessClock` and `Strict` layout/DPI assertions before writing `artifacts/ui-previews/audit-report.json`.
    2.  Production startup enables `HighDpiMode.PerMonitorV2`, invokes synchronous `SchemaVersionVerifier.VerifyAsync(...).GetAwaiter().GetResult()` (`AppMinRequiredScript = "06_gl_and_shifts.sql"`, `MinRequiredMigrationCount = 6`, exiting `2` on missing-table `Error 1146` or version skew), and launches `LoginForm`. Immediately after `AuthenticationService.AuthenticateAsync` and before forced password rotation (`LastPasswordChangeAt IS NULL`), `LoginForm` calls `Friend Shared Function EnforcePosRoleGate() As Boolean` asserting `SessionContext.CurrentRole` is in `{Manager (1), Owner (2), SuperAdmin (3), Cashier (6)}`, clearing `SessionContext` and denying `Roles 4, 5, 7`, then routes to `PosMainForm` (`Cashier`), `PosManagerShellForm` (`Manager`, `SuperAdmin`), or strictly read-only `PosOwnerShellForm` (`Owner`). On `Shown`, `PosMainForm` and `PosManagerShellForm` run `PaymentIntent.ReconcileTerminalIntentsAsync`.
    3.  Each shell binds `WinFormsIdleMonitor` (`20m` timeout / `60s` `SessionTimeoutWarningForm`), `ConnectionHealthMonitor` (`15s` probe), and tracks the authenticated `(Username, UserRole)` with a re-entrancy guard preventing duplicate idle-lock prompts. When idle lock unlocks under the **same** `(Username, UserRole)`, `SalesCartControl`'s in-memory active and `1`-slot held carts remain intact. If an unauthorized non-POS role attempts idle unlock, `LoginForm.EnforcePosRoleGate()` clears `SessionContext` and keeps the workstation locked until an allowed role unlocks or explicitly confirms Sign Out (cancelling the unlock `LoginForm` prompts `Yes/No` to either Sign Out cleanly back to the login screen or stay locked). If idle unlock succeeds under a **different** `(Username, UserRole)`, `Program.vb` cleanly closes the prior shell, discards both active and held carts and unsaved edits, cancels/disposes active control `CancellationTokenSource` reloads, and opens the shell form matching the newly authenticated role (`Sign Out` or app close performs the same cleanup).

---

### 2. Domain Enums, Entity Models & Module DTOs (`Namespace VISTA.PointOfSale.Domain`)

Shared enums (`UserRole`, `VatTreatment`, `MovementType`, `PaymentMethod`) come from `Global.VISTA.Shared.Enums` (Hub `§7`). All `RowVersion` fields use `ULong` (`BIGINT UNSIGNED`), monetary values use `Decimal`, and quantities use `Integer`.

#### 2.1 Module Enums (`PosEnums.vb`)

```vb
Public Enum RowLockMode
    None = 0
    Share = 1
    ForUpdate = 2
End Enum

Public Enum SummaryPeriodMode
    Daily = 0
    Weekly = 1
    Monthly = 2
End Enum

Public Enum CashierShiftStatus
    Open = 1
    Closed = 2
End Enum

Public Enum PaymentIntentStatus
    Pending = 0
    Paid = 1
    Completed = 2
    Failed = 3
    Expired = 4
    Cancelled = 5
    PaidUnreconciled = 6
    RefundingUnreconciled = 7
    RefundingVoid = 8
    Refunded = 9
End Enum

Public Enum GatewayRefundStatus
    Pending = 0
    Succeeded = 1
    Failed = 2
End Enum
```

Methods operating in a single lock mode (for example `GetTransactionLinesLockedAsync`) omit `RowLockMode`; multi-mode header reads (`GetTransactionByIdAsync`, `GetAccountByIdAsync`, `GetVatConfigurationAsync`) accept `Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None`.

#### 2.2 Table-Mapped Entities (`PosModels.vb`)

Exact SQL schemas reside in [`vista_schema_ddl.md`](vista_schema_ddl.md) `§2.2–§2.4`. Shared inventory and accounting tables (`Inv_StockBatches`, `Inv_StockMovements`, `Inv_SaleCogs`, `Acc_RevenueRecords`, `Acc_TamperAuditLog`) map through explicit `#### 2.3` DTOs.

| Model Class | MariaDB Table | Concurrency Token | Key Properties & Notes |
| :--- | :--- | :--- | :--- |
| **`VatConfiguration`** | `Pos_VatConfiguration` | `RowVersion As ULong` | `Id (= 1)`, `IsVatRegistered`, `VatRate`, `NonVatPercentageTaxRate` *(edited by POS and `VISTA.Accounting` via `TaxSettingsControl`)*, `EffectiveFrom`, `BusinessTIN` *(nullable)*, `BusinessName`, `BusinessAddress`, Audit fields |
| **`CreditAccount`** | `Pos_CreditAccounts` | `RowVersion As ULong` | `Id`, `CustomerName`, `Phone`, `Address`, `CurrentBalance`, `TotalCreditExtended`, `TotalPaymentsReceived`, `IsBlocked`, `LastTransactionDate` *(nullable)*, `Notes`, Soft-delete & Audit fields |
| **`CreditPayment`** | `Pos_CreditPayments` | **None** *(append-only)* | `Id`, `CreditAccountId`, `ShiftId As Integer?`, `PaymentAmount`, `PaymentDate`, `PaymentMethod` (`1..3` only), `Notes`, `ReceivedBy`, `CreatedBy`, `CreatedAt` |
| **`SalesTransaction`** | `Pos_SalesTransactions` | `RowVersion As ULong` | `Id`, `TransactionNumber`, `TerminalId`, `ShiftId As Integer?`, `PaymentIntentId As Integer?`, `TransactionDate`, `CustomerName` *(nullable)*, `PaymentMethod`, `SubTotal`, `DiscountAmount`, `VatAmount`, `TotalAmount`, `AmountTendered`, `ChangeAmount`, `VatableSales`, `VatExemptSales`, `ZeroRatedSales`, `VatRateSnapshot`, `IsVatRegisteredSnapshot`, `IsVoided`, `VoidReason` *(nullable)*, `CreditAccountId` *(nullable)*, Audit fields, `Lines As IReadOnlyList(Of SalesTransactionLine)` |
| **`SalesTransactionLine`** | `Pos_SalesTransactionLines` | **None** *(append-only)* | `Id`, `TransactionId`, `ProductId`, `ProductName`, `Quantity`, `UnitPrice`, `DiscountAmount`, `LineTotal`, `Treatment` *(stores `EffectiveTreatment`: `Exempt` when `IsVatRegistered = False`)*, `VatableAmount`, `VatExemptAmount`, `ZeroRatedAmount`, `OutputVat`, `CreatedBy`, `CreatedAt` |
| **`SalesReturn`** | `Pos_SalesReturns` | **None** *(append-only)* | `Id`, `OriginalTransactionId`, `ShiftId As Integer?`, `ReturnDate`, `ProductId`, `ProductName`, `QuantityReturned`, `UnitPrice` *(records `origLine.UnitPrice`)*, `RefundAmount`, `RefundPaymentMethod As PaymentMethod`, `GlCostRestored As Decimal`, `Reason`, `IsRestocked`, `AuthorizedBy`, `CreatedBy`, `CreatedAt` |
| **`OfficialReceipt`** | `Pos_OfficialReceipts` | **None** *(trigger-immutable)* | `Id`, `TransactionId`, `ReceiptNumber`, `BusinessName`, `BusinessAddress` *(nullable)*, `BusinessTIN` *(nullable)*, `IssueDate`, `TotalAmount`, `VatAmount`, `IsVatRegistered`, `IntegrityHash`, `CreatedBy`, `CreatedAt` |
| **`ReceiptIntegrity`** | `Pos_ReceiptIntegrity` | **None** *(trigger-immutable)* | `Id`, `ReceiptId`, `IntegrityHash`, `PreviousHash`, `RetentionExpiresAt`, `CanonicalPayload`, `CreatedBy`, `CreatedAt` |
| **`CashierShift`** | `Pos_CashierShifts` | `RowVersion As ULong` | `Id`, `TerminalId`, `CashierUserId`, `CashierUsername`, `Status As CashierShiftStatus`, `OpeningFloat`, `ExpectedCash`, `ClosingFloat`, `CashVariance`, `OpenedAtUtc`, `ClosedAtUtc`, `ClosedByUserId`, `ClosedByUsername`, `Notes` |
| **`PaymentIntent`** | `Pos_PaymentIntents` | `RowVersion As ULong` | `Id`, `TerminalId`, `ShiftId`, `PaymentMethod`, `Amount`, `CartSnapshotJson`, `GatewayProvider`, `GatewaySessionId`, `CheckoutUrl`, `GatewayReferenceNumber`, `Status As PaymentIntentStatus`, `ExpiresAt`, `CreatedBy`, `CreatedAtUtc`, `RefundPaymentMethod`, `RefundShiftId`, `VoidSalesTransactionId`, `VoidReason`, `AuthorizedBy`, `OverrideReason`, `CancelledAt` |

#### 2.3 Module DTOs, Requests & Date/Microsecond Normalization (`PosDtos.vb`, `PosDateNormalization.vb`)

| Category / Type | Properties & Purpose |
| :--- | :--- |
| **Catalog & Cart State** | |
| `PosProductCatalogItem` | `ProductId As Integer`, `Sku As String`, `ProductName As String`, `DefaultVatTreatment As VatTreatment`, `RetailPrice As Decimal`, `AvailableStock As Integer`, `IsLowStock As Boolean`, `IsActive As Boolean` *(SearchCatalogAsync via `v_ProductCatalog` binds `IsActive = True`)* |
| `CartLineState` | `ProductId As Integer`, `Sku As String`, `ProductName As String`, `Quantity As Integer`, `UnitPrice As Decimal` *(refreshed from catalog)*, `AvailableStock As Integer`, `Treatment As VatTreatment`, `IsOverStock As Boolean`, `AllocatedDiscount As Decimal`, `LineTotal As Decimal` *(distinct by `ProductId`)* |
| `HeldCartSnapshot` | `CartDiscountAmount As Decimal`, `CartDiscountCategory As String`, `SelectedCustomerId As Integer?`, `SelectedCustomerName As String` *(nullable)*, `Lines As IReadOnlyList(Of CartLineState)` *(in-memory inside `SalesCartControl`)* |
| **Checkout & Allocation** | |
| `CheckoutItemRequest` | `ProductId As Integer` (`> 0`), `Quantity As Integer` (`> 0`), `ExpectedUnitPrice As Decimal` |
| `CheckoutRequest` | `TerminalId As String`, `CustomerName As String` *(nullable; trimmed or `Nothing` for walk-in)*, `Items As IReadOnlyList(Of CheckoutItemRequest)` *(distinct `ProductId`)*, `CartDiscountAmount As Decimal` *(`<= 2` decimal places)*, `ExpectedIsVatRegistered As Boolean`, `ExpectedVatAmount As Decimal`, `ExpectedGrandTotal As Decimal`, `PaymentMethod As PaymentMethod`, `AmountTendered As Decimal`, `CreditAccountId As Integer?` |
| `CheckoutResult` | `Transaction As SalesTransaction` *(carries `Lines`)*, `Receipt As OfficialReceipt`, `Integrity As ReceiptIntegrity` |
| `CheckoutCalculationInput` | `ProductId As Integer`, `Quantity As Integer`, `UnitPrice As Decimal`, `Treatment As VatTreatment` |
| `CheckoutVatLineResult` | `ProductId As Integer`, `Quantity As Integer`, `UnitPrice As Decimal`, `GrossAmount As Decimal`, `AllocatedDiscount As Decimal`, `NetAmount As Decimal`, `EffectiveTreatment As VatTreatment`, `VatableAmount As Decimal`, `VatExemptAmount As Decimal`, `ZeroRatedAmount As Decimal`, `OutputVat As Decimal` |
| `CheckoutCalculationResult` | `SubTotal As Decimal`, `DiscountAmount As Decimal`, `GrandTotal As Decimal`, `VatableSales As Decimal`, `VatExemptSales As Decimal`, `ZeroRatedSales As Decimal`, `VatAmount As Decimal`, `Lines As IReadOnlyList(Of CheckoutVatLineResult)` |
| `StockBatchSnapshot` | `BatchId As Integer`, `ProductId As Integer`, `QuantityRemaining As Integer`, `UnitCost As Decimal`, `ReceiptDate As DateTime`, `ExpiryDate As DateTime?`, `RowVersion As ULong` |
| `PosStockMovementInsertDto` | `ProductId As Integer`, `MovementType As String` *(referencing `Global.VISTA.Shared.Enums.MovementType` constants)*, `Quantity As Integer`, `OccurredAt As DateTime`, `CreatedBy As String`, `CreatedAt As DateTime` *(store binds `SourceApp = "VISTA.PointOfSale"`)* |
| `SaleCogsRecord` | `Id As Integer` *(`0` on insert)*, `TransactionId As Integer`, `ProductId As Integer`, `BatchId As Integer`, `QuantityDeducted As Integer`, `UnitCost As Decimal`, `Cogs As Decimal`, `DeductedAt As DateTime`, `SourceApp As String`, `CreatedBy As String` |
| `RevenueRecordInsertDto` | `RecordDate As DateTime`, `SourceTransactionId As Integer`, `PaymentMethod As PaymentMethod`, `ProductId As Integer`, `ProductName As String`, `QuantitySold As Integer`, `GrossAmount As Decimal`, `DiscountAmount As Decimal`, `NetAmount As Decimal`, `VatableAmount As Decimal`, `VatExemptAmount As Decimal`, `ZeroRatedAmount As Decimal`, `OutputVat As Decimal`, `VatTreatment As VatTreatment`, `COGS As Decimal`, `GrossProfit As Decimal`, `CreatedBy As String`, `CreatedAt As DateTime` *(store binds `SourceApp = "VISTA.PointOfSale"`)* |
| **Returns, Voids & Integrity** | |
| `ReturnRequest` | `OriginalTransactionId As Integer`, `ProductId As Integer`, `QuantityReturned As Integer`, `Reason As String`, `IsRestocked As Boolean`, `AuthorizedBy As String` *(nullable for `Manager`/`SuperAdmin`)* |
| `ReturnMathResult` | `RefundNet As Decimal`, `GrossReversal As Decimal`, `DiscountReversal As Decimal`, `VatableReversal As Decimal`, `ExemptReversal As Decimal`, `ZeroRatedReversal As Decimal`, `OutputVatReversal As Decimal` |
| `PriorReturnAndReversalTotals` | `PriorReturnedQty As Integer`, `PriorRestockedQty As Integer`, `PriorRefundedNet As Decimal`, `PriorRevGross As Decimal`, `PriorRevDiscount As Decimal`, `PriorRevVatable As Decimal`, `PriorRevExempt As Decimal`, `PriorRevZeroRated As Decimal`, `PriorRevOutputVat As Decimal` |
| `RestockPlanSlice` | `BatchId As Integer`, `QuantityToRestore As Integer`, `UnitCost As Decimal`, `CogsToRestore As Decimal` |
| `ReceiptSequenceHead` | `FiscalYear As Integer`, `NextValue As Integer`, `LastIntegrityHash As String`, `RowVersion As ULong` |
| `ReceiptIntegrityCheckResult` | `ReceiptId As Integer`, `ReceiptNumber As String`, `IsValid As Boolean`, `FailureKind As String` *(`""`, `"MissingIntegrityRecord"`, `"PayloadMismatch"`, `"HashMismatch"`)*, `ExpectedHash As String`, `ActualHash As String`, `TamperLogged As Boolean` |
| `TamperAuditInsertDto` | `DetectedAt As DateTime`, `ReceiptId As Long`, `ReceiptNumber As String`, `TamperKind As String`, `DetectedByService As String`, `ExpectedValue As String` *(nullable)*, `ActualValue As String` *(nullable)*, `AdditionalContextJson As String` *(nullable)*, `SourceApp As String`, `MachineName As String`, `OperatingUser As String`, `CreatedAt As DateTime`, `CreatedBy As String` |
| `ReceiptPrintModel` | `ReceiptId As Integer`, `ReceiptNumber As String`, `IsVoided As Boolean`, `HeaderLines As IReadOnlyList(Of String)`, `ItemLines As IReadOnlyList(Of String)`, `TotalsBlock As IReadOnlyList(Of String)`, `VatDisclosureBlock As IReadOnlyList(Of String)`, `FooterLines As IReadOnlyList(Of String)` |
| **Credit, History, Summaries & VAT** | |
| `SaveCreditAccountRequest` | `CustomerName As String`, `Phone As String` *(nullable)*, `Address As String` *(nullable)*, `Notes As String` *(nullable)* |
| `RecordCreditPaymentRequest` | `CreditAccountId As Integer`, `ExpectedRowVersion As ULong`, `Amount As Decimal`, `PaymentMethod As PaymentMethod` *(`1..3` only)*, `Notes As String` *(nullable)* |
| `CreditAccountSummaryStats` | `TotalOutstanding As Decimal`, `BlockedCount As Integer`, `OverdueCount As Integer` *(filtered over active accounts using `GetManila30DaysAgoStartUtc()`)* |
| `CreditTransactionHistoryItem` | `TransactionId As Integer`, `TransactionNumber As String`, `TransactionDate As DateTime`, `TotalAmount As Decimal`, `IsVoided As Boolean`, `ReceiptNumber As String` *(nullable)* |
| `TransactionPageRequest` | `CursorDateUtc As DateTime?`, `CursorId As Integer?`, `PageSize As Integer` *(default `100`)*, `FromUtc As DateTime?`, `ToUtcExclusive As DateTime?`, `QueryText As String` *(nullable `TX#`/`OR#` substring filter)*, `PaymentMethodFilter As PaymentMethod?` |
| `TransactionSummaryRow` | `Id As Integer`, `TransactionNumber As String`, `ReceiptId As Integer`, `ReceiptNumber As String`, `TransactionDate As DateTime`, `CustomerName As String` *(nullable)*, `PaymentMethod As PaymentMethod`, `SubTotal As Decimal`, `DiscountAmount As Decimal`, `VatAmount As Decimal`, `TotalAmount As Decimal`, `IsVoided As Boolean`, `HasReturns As Boolean`, `RowVersion As ULong` |
| `TransactionPageResult` | `Items As IReadOnlyList(Of TransactionSummaryRow)`, `HasMore As Boolean`, `NextCursorDateUtc As DateTime?`, `NextCursorId As Integer?` |
| `PaymentBreakdownDto` | `PaymentMethod As PaymentMethod`, `TransactionCount As Integer`, `TotalAmount As Decimal`, `PercentageShare As Decimal` |
| `TopProductSalesDto` | `ProductId As Integer`, `ProductName As String`, `QuantitySold As Integer`, `TotalRevenue As Decimal` *(`SUM(LineTotal)`, VAT-inclusive net of line-allocated discount)* |
| `PosSummaryReportDto` | `PeriodLabel As String` *(`Daily`: `"yyyy-MM-dd (PHT)"`; `Weekly`: `"{mon:yyyy-MM-dd} to {sun:yyyy-MM-dd} (PHT)"`; `Monthly`: `"yyyy-MM (PHT)"`)*, `TotalSales As Decimal`, `ReturnValue As Decimal`, `NetSales As Decimal`, `TransactionCount As Integer`, `AverageTicket As Decimal`, `ReturnCount As Integer`, `PaymentBreakdown As IReadOnlyList(Of PaymentBreakdownDto)`, `TopProducts As IReadOnlyList(Of TopProductSalesDto)` |
| `UpdateVatSettingsRequest` | `ExpectedRowVersion As ULong`, `IsVatRegistered As Boolean`, `BusinessTIN As String` *(nullable)*, `VatRate As Decimal`, `NonVatPercentageTaxRate As Decimal`, `BusinessName As String`, `BusinessAddress As String` |
| **Domain Exceptions** | |
| `CreditBlockedException` | Inherits `InvalidOperationException` (`Domain/CreditBlockedException.vb`); exposes `CreditAccountId As Integer`, `CurrentBalance As Decimal`, `IsBlocked As Boolean` with constructor `(creditAccountId As Integer, currentBalance As Decimal, isBlocked As Boolean, Optional message As String = Nothing)` |

*   **Date & Microsecond Normalization (`Domain/PosDateNormalization.vb`):** Wraps frozen `ManilaBusinessClock` locally without modifying `Shared/`. Enforces `DateTimeKind.Utc` via `EnsureUtc` (`ArgumentException` otherwise), provides `TruncateToMicroseconds` matching MariaDB `DATETIME(6)` precision, maps readback timestamps via `SpecifyUtc`, derives Manila calendar day/week/month cutoffs (`GetManila30DaysAgoStartUtc(Optional manilaToday As Date? = Nothing)` computes `ManilaBusinessClock.GetDayBoundsUtc(If(manilaToday, ManilaBusinessClock.TodayManila).AddDays(-30)).StartUtc`), converts UTC timestamps to `Asia/Manila` (`UTC+8`) for display and range queries, and formats canonical ISO-8601 strings via `"yyyy-MM-ddTHH:mm:ss.ffffffZ"` (`CultureInfo.InvariantCulture`).

---

### 3. Store Interfaces, `MySqlConnector 2.6.2` Data Access & Canonical Locking

All stores open connections through `DbConnectionFactory.OpenConnectionAsync()` (`SET time_zone = '+00:00';`, `UseAffectedRows=True`, `DefaultCommandTimeout=10`) and map columns using `Shared/Data/MySqlReaderExtensions` plus native `GetUInt64` / `GetDecimal`. `MySqlPosTransactionRunner` executes ACID write blocks under `IsolationLevel.ReadCommitted` and `DeadlockRetryHelper` (`5` total attempts / `4` waits on MariaDB `1213` deadlock / `1205` lock-wait timeout), while `DatabaseConstraintHelper` maps SQL errors (`1062` duplicate key, `1451` foreign-key constraint, and `45000` trigger signals) to `InvalidOperationException`.

```vb
' Repositories/PosStoreInterfaces.vb
Public Interface IPosTransaction
    Inherits IAsyncDisposable
End Interface

Public Interface IPosTransactionRunner
    Function RunInTransactionAsync(Of T)(
        work As Func(Of IPosTransaction, CancellationToken, Task(Of T)),
        Optional ct As CancellationToken = Nothing) As Task(Of T)
    Function RunInTransactionAsync(
        work As Func(Of IPosTransaction, CancellationToken, Task),
        Optional ct As CancellationToken = Nothing) As Task
End Interface

Public Interface IPosCatalogAndSalesStore
    Function SearchCatalogAsync(searchTerm As String, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PosProductCatalogItem))
    Function GetCatalogItemsByIdsAsync(productIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem))
    Function IsManilaPeriodOpenAsync(tx As IPosTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
    Function GetOpenManilaPeriodIdAsync(tx As IPosTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?)
    Function HasFiledVatReturnCoveringAsync(tx As IPosTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
    Function GetProductsLockedForCheckoutAsync(tx As IPosTransaction, orderedProductIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem))
    Function GetAvailableBatchesLockedAsync(tx As IPosTransaction, productId As Integer, manilaTodayStartUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockBatchSnapshot))
    Function DeductStockBatchAsync(tx As IPosTransaction, batchId As Integer, quantityToDeduct As Integer, glCostToDeduct As Decimal, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function RestoreStockBatchAsync(tx As IPosTransaction, batchId As Integer, quantityToRestore As Integer, glCostToRestore As Decimal, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function GetBatchesByIdsLockedAsync(tx As IPosTransaction, orderedBatchIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, StockBatchSnapshot))
    Function AllocateTransactionNumberAsync(tx As IPosTransaction, terminalId As String, fiscalYear As Integer, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of String)
    Function InsertSalesTransactionAsync(tx As IPosTransaction, record As SalesTransaction, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function InsertSalesTransactionLinesAsync(tx As IPosTransaction, lines As IReadOnlyList(Of SalesTransactionLine), Optional ct As CancellationToken = Nothing) As Task
    Function InsertStockMovementsAsync(tx As IPosTransaction, movements As IReadOnlyList(Of PosStockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task
    Function InsertSaleCogsAsync(tx As IPosTransaction, allocations As IReadOnlyList(Of SaleCogsRecord), Optional ct As CancellationToken = Nothing) As Task
    Function InsertRevenueRecordsAsync(tx As IPosTransaction, rows As IReadOnlyList(Of RevenueRecordInsertDto), Optional ct As CancellationToken = Nothing) As Task
    Function GetTransactionsPageAsync(request As TransactionPageRequest, Optional ct As CancellationToken = Nothing) As Task(Of TransactionPageResult)
    Function GetTransactionDetailAsync(transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of (Transaction As SalesTransaction, Receipt As OfficialReceipt, Returns As IReadOnlyList(Of SalesReturn)))
    Function GetTransactionByIdAsync(id As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of SalesTransaction)
    Function GetTransactionLinesLockedAsync(tx As IPosTransaction, transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SalesTransactionLine))
    Function GetPriorReturnAndReversalTotalsAsync(tx As IPosTransaction, transactionId As Integer, productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of PriorReturnAndReversalTotals)
    Function HasAnyReturnsForTransactionAsync(tx As IPosTransaction, transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
    Function GetSaleCogsForTransactionAsync(tx As IPosTransaction, transactionId As Integer, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SaleCogsRecord))
    Function InsertSalesReturnAsync(tx As IPosTransaction, record As SalesReturn, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function MarkTransactionVoidedAsync(tx As IPosTransaction, transactionId As Integer, expectedRowVersion As ULong, voidReason As String, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function IsActiveAuthorizerAsync(tx As IPosTransaction, username As String, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
    Function GetPeriodSalesAndReturnsAsync(startUtc As DateTime, endUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (PaymentBuckets As IReadOnlyList(Of PaymentBreakdownDto), ReturnCount As Integer, ReturnValue As Decimal, TopProducts As IReadOnlyList(Of TopProductSalesDto)))
    Function InsertJournalEntryAsync(tx As IPosTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
End Interface

Public Interface IPosCreditStore
    Function GetAccountsAsync(Optional searchTerm As String = Nothing, Optional includeDeleted As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditAccount))
    Function GetAccountByIdAsync(id As Integer, Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of CreditAccount)
    Function InsertAccountAsync(tx As IPosTransaction, account As CreditAccount, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function UpdateAccountDetailsAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, name As String, phone As String, address As String, notes As String, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function SoftDeleteAccountAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function ChargeCreditBalanceAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, chargeAmount As Decimal, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function ApplyCreditReductionAsync(tx As IPosTransaction, id As Integer, expectedRowVersion As ULong, reductionAmount As Decimal, countAsPayment As Boolean, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function InsertCreditPaymentAsync(tx As IPosTransaction, payment As CreditPayment, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function GetPaymentHistoryAsync(creditAccountId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditPayment))
    Function GetCreditTransactionsAsync(creditAccountId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditTransactionHistoryItem))
    Function GetArAgingCandidatesAsync(asOfUtcExclusive As DateTime, Optional creditAccountId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of (CreditAccountId As Integer, CustomerName As String, Phone As String, CurrentBalance As Decimal, TransactionDate As DateTime, TotalAmount As Decimal)))
End Interface

' Plus IPosShiftStore & IPosPaymentIntentStore in PosStoreInterfaces.vb (implemented by PosShiftAndPaymentIntentStore.vb)

Public Interface IPosReceiptAndVatStore
    Function GetVatConfigurationAsync(Optional tx As IPosTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VatConfiguration)
    Function UpdateVatConfigurationAsync(tx As IPosTransaction, expectedRowVersion As ULong, request As UpdateVatSettingsRequest, effectiveFromUtc As DateTime, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function LockReceiptSequenceHeadAsync(tx As IPosTransaction, Optional ct As CancellationToken = Nothing) As Task(Of ReceiptSequenceHead)
    Function UpdateReceiptSequenceHeadAsync(tx As IPosTransaction, newFiscalYear As Integer, nextValueAfterIssue As Integer, newHash As String, expectedRowVersion As ULong, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function InsertOfficialReceiptAsync(tx As IPosTransaction, receipt As OfficialReceipt, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function InsertReceiptIntegrityAsync(tx As IPosTransaction, integrity As ReceiptIntegrity, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function GetReceiptIntegrityBundleAsync(receiptId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of (Receipt As OfficialReceipt, Transaction As SalesTransaction, Integrity As ReceiptIntegrity))
    Function InsertTamperAuditLogAutocommitAsync(entry As TamperAuditInsertDto, Optional ct As CancellationToken = Nothing) As Task
End Interface
```

*   **Global Partial Lock Order (Zero Cross-App Cycles):** Every write transaction acquires locks in ascending partial order matching `VISTA.Procurement` and `VISTA.Inventory`: `Acc_FinancialPeriods (SHARE)` -> `Acc_VatReturns (SHARE check)` -> `Pos_CashierShifts (SHARE)` -> `Pos_VatConfiguration (Id = 1, SHARE / FOR UPDATE)` -> `Pos_PaymentIntents (FOR UPDATE)` -> `Pos_SalesTransactions (FOR UPDATE)` -> `Pos_SalesTransactionLines / Pos_SalesReturns (SHARE)` -> `Pos_CreditAccounts (FOR UPDATE)` -> `Inv_Products (ProductId ASC, SHARE)` -> `Inv_SaleCogs (SHARE)` -> `Inv_StockBatches (ProductId ASC, ReceiptDate ASC, Id ASC, FOR UPDATE)` -> `Pos_TransactionSequences (TerminalId, FiscalYear, FOR UPDATE)` -> `Pos_ReceiptSequence (Id = 1, FOR UPDATE)` -> `Acc_JournalSequences (SourceApp, FiscalYear, FOR UPDATE)` -> `Sys_UserAccounts (SHARE)`.
*   **Accounting Period, Unexpired Batch & SQL Summary Queries:**
    *   `IsManilaPeriodOpenAsync` queries `SELECT IsClosed FROM Acc_FinancialPeriods WHERE PeriodType = 'Monthly' AND StartDate <= @utcTimestamp AND @utcTimestamp < EndDate LIMIT 1 LOCK IN SHARE MODE`, returning `True` only when a row exists with `IsClosed = 0` (missing period rows return `False`, treated identically to closed).
    *   `GetAvailableBatchesLockedAsync` locks batches matching `QuantityRemaining > 0 AND (ExpiryDate IS NULL OR ExpiryDate >= @manilaTodayStartUtc)` ordered `ReceiptDate ASC, Id ASC FOR UPDATE` (matching `v_ProductCatalog` in [`vista_schema_ddl.md`](vista_schema_ddl.md) `§3`). `GetBatchesByIdsLockedAsync` queries `Inv_StockBatches` ordered `ProductId ASC, ReceiptDate ASC, Id ASC FOR UPDATE` so return and void restock locks match checkout batch ordering.
    *   `GetPeriodSalesAndReturnsAsync` executes `3` parameterized single-grain SQL aggregate queries over `[startUtc, endUtcExclusive)`: (`1`) non-voided `Pos_SalesTransactions` `GROUP BY PaymentMethod` (`COUNT(*)`, `COALESCE(SUM(TotalAmount), 0.0000)`), (`2`) `Pos_SalesReturns r INNER JOIN Pos_SalesTransactions t ON r.OriginalTransactionId = t.Id WHERE t.IsVoided = 0` (`COUNT(*)`, `COALESCE(SUM(r.RefundAmount), 0.0000)`), and (`3`) `Pos_SalesTransactionLines l INNER JOIN Pos_SalesTransactions t ON l.TransactionId = t.Id WHERE t.IsVoided = 0` (`GROUP BY l.ProductId, l.ProductName ORDER BY QuantitySold DESC, TotalRevenue DESC, l.ProductId ASC LIMIT 5` with `TotalRevenue = COALESCE(SUM(l.LineTotal), 0.0000)`), returning `<= 10` summary rows with zero dynamic `IN (...)` concatenation or `1:N` join duplication.
*   **Pre-Seeded Sequences & Post-2027 Rollover:** `Pos_TransactionSequences` (`POS-01`..`POS-04`, `2026–2027`) and singleton `Pos_ReceiptSequence (Id = 1)` (pre-seeded with genesis `LastIntegrityHash = REPEAT('0', 64)`) reside in [`db/04_seed.sql`](../../db/04_seed.sql). Both `TX-{TerminalId}-{YYYY}-{effectiveNext:D4}` and `OR-{YYYY}-{effectiveNext:D4}` enforce minimum `D4` zero-padding (expanding naturally to `5+` digits at `>= 10000`). On post-`2027` year advance, `AllocateTransactionNumberAsync` runs `INSERT IGNORE INTO Pos_TransactionSequences ...` only if `SELECT ... FOR UPDATE` finds no row, then re-runs `SELECT ... FOR UPDATE`. `LockReceiptSequenceHeadAsync` locks `Pos_ReceiptSequence WHERE Id = 1 FOR UPDATE`, rolling `effectiveNext = If(head.FiscalYear < manilaYear, 1, head.NextValue)` (issuing `effectiveNext` and storing `nextValueAfterIssue = effectiveNext + 1`) while preserving `head.LastIntegrityHash` across Jan 1 rollovers.
*   **Filed VAT Return Check (`HasFiledVatReturnCoveringAsync`):** Checks `Acc_VatReturns` where `FilingStatus >= 2` (`Filed` / `Amended`) for either the Manila month `(PeriodType = 0 AND Year = manilaDate.Year AND Period = manilaDate.Month)` or Manila quarter `(PeriodType = 1 AND Year = manilaDate.Year AND Period = ((manilaDate.Month - 1) \ 3) + 1)`.
*   **Least-Privilege `vista_pos` Boundary ([`db/05_grants.sql`](../../db/05_grants.sql) + [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql) + [`db/07_activity_logs.sql`](../../db/07_activity_logs.sql)):** Per [`vista_schema_ddl.md`](vista_schema_ddl.md) `§6`, `vista_pos` holds zero grants on `Pur_*`, `Acc_ExpenseRecords`, `Inv_ShrinkageRecords`, `Inv_StockAuditRecords`, or `Inv_ProductPriceHistory`, holds `SELECT, UPDATE` only on `Inv_StockBatches`, `Pos_VatConfiguration`, and `Acc_JournalSequences`, holds `SELECT, INSERT, UPDATE` on `Pos_CashierShifts` and `Pos_PaymentIntents`, holds `SELECT, INSERT` only on `Pos_SalesTransactionLines`, `Pos_CreditPayments`, `Pos_SalesReturns`, `Pos_OfficialReceipts`, `Pos_ReceiptIntegrity`, `Inv_StockMovements`, `Inv_SaleCogs`, `Acc_RevenueRecords`, `Acc_TamperAuditLog`, `Acc_JournalEntries`, and `Acc_JournalEntryLines`, holds `SELECT` on `Acc_ChartOfAccounts`, and holds column-scoped auth `UPDATE` on `Sys_UserAccounts`.

---

### 4. Pure Calculators, Receipt Canonicalization & Application Services

#### 4.1 Pure Calculators, Canonical Payload & Receipt Formatting (`Calculators/`, `Printing/`)

```vb
' Calculators/PosVatAndDiscountCalculator.vb — Pure Decimal math (MidpointRounding.ToEven)
PosVatAndDiscountCalculator.ComputeCheckoutLines(lines As IReadOnlyList(Of CheckoutCalculationInput), cartDiscountAmount As Decimal, vatConfig As VatConfiguration) As CheckoutCalculationResult
PosVatAndDiscountCalculator.ComputeReturnAmounts(origLine As SalesTransactionLine, origIsVatRegistered As Boolean, origVatRate As Decimal, qtyReturned As Integer, priorTotals As PriorReturnAndReversalTotals) As ReturnMathResult
PosVatAndDiscountCalculator.BuildRestockPlan(saleCogsRows As IReadOnlyList(Of SaleCogsRecord), priorRestockedQty As Integer, qtyToRestock As Integer, Optional priorGlCostRestored As Decimal = 0D) As IReadOnlyList(Of RestockPlanSlice)

' Calculators/CanonicalReceiptPayloadBuilder.vb — Deterministic SHA-256 payload & hash
CanonicalReceiptPayloadBuilder.BuildCanonicalPayload(receipt As OfficialReceipt, lines As IReadOnlyList(Of SalesTransactionLine)) As String
CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(canonicalPayload As String, previousHash As String) As String

' Printing/BirCompliantReceiptBodyComposer.vb & WinFormsReceiptPrinter.vb
BirCompliantReceiptBodyComposer.Compose(receipt As OfficialReceipt, transaction As SalesTransaction) As ReceiptPrintModel
' Instance method on WinFormsReceiptPrinter (injected via PosServices)
printer.Print(model As ReceiptPrintModel, Optional printerName As String = Nothing)
```

*   **Proportional Cart Discount & Line-Summed VAT (`PosVatAndDiscountCalculator`):**
    1.  Rejects empty `lines`, `cartDiscountAmount < 0D`, `> 2` decimal places (`Math.Round(cartDiscountAmount, 2, MidpointRounding.ToEven) <> cartDiscountAmount`), or `cartDiscountAmount > SUM(Math.Round(Quantity * UnitPrice, 2, MidpointRounding.ToEven))` (`ArgumentException`). Computes per-line gross `Math.Round(CDec(Quantity) * UnitPrice, 2, MidpointRounding.ToEven)` (keeping totals compatible with `<= 2` decimal place Philippine Peso tender and discounts), `SubTotal = SUM(lineGross)`, and `GrandTotal = SubTotal - DiscountAmount`. When `cartDiscountAmount = 0D` or `SubTotal = 0D`, short-circuits with `0D` allocated discount per line (avoiding zero division); otherwise allocates proportionally (`MidpointRounding.ToEven`, clamped `<= lineGross`), assigns the exact remainder to the last line, and redistributes any clamping residual backward so `SUM(AllocatedDiscount) = cartDiscountAmount` always holds.
    2.  Each line computes `NetAmount = lineGross - AllocatedDiscount`. When `vatConfig.IsVatRegistered = False`, `EffectiveTreatment = VatTreatment.Exempt`, `VatExemptAmount = NetAmount`, `OutputVat = 0D`. When `vatConfig.IsVatRegistered = True`, `Vatable` delegates to **`Global.VISTA.Shared.Finance.VatCalculator.ExtractVatInclusive(NetAmount, vatConfig.VatRate)`** (`NetExVat` -> `VatableAmount`, `VatAmount` -> `OutputVat`); `Exempt` sets `VatExemptAmount = NetAmount`; `ZeroRated` sets `ZeroRatedAmount = NetAmount`.
    3.  `Pos_SalesTransactionLines.Treatment` records `EffectiveTreatment`, and header totals (`VatableSales`, `VatExemptSales`, `ZeroRatedSales`, `VatAmount`) plus `Pos_OfficialReceipts.VatAmount` equal the exact sum of line buckets.
*   **Multi-Step Return Capping & `Inv_SaleCogs` Skip-Offset (`PosVatAndDiscountCalculator`):**
    1.  `remainingReturnable = origLine.Quantity - priorTotals.PriorReturnedQty`. On the final unit(s) (`qtyReturned = remainingReturnable`), returns exact remaining balances (`RefundNet = origLine.LineTotal - priorTotals.PriorRefundedNet`, plus remaining `Gross`, `Discount`, `Vatable`, `Exempt`, `ZeroRated`, and `OutputVat`).
    2.  On earlier partial returns (`qtyReturned < remainingReturnable`), computes `rawRefund = Math.Round((origLine.LineTotal * CDec(qtyReturned)) / CDec(origLine.Quantity), 2, MidpointRounding.ToEven)`, `RefundNet = Math.Min(origLine.LineTotal - priorTotals.PriorRefundedNet, rawRefund)`, `GrossReversal = Math.Min(Math.Round(origLine.Quantity * origLine.UnitPrice, 2, MidpointRounding.ToEven) - priorTotals.PriorRevGross, Math.Round(qtyReturned * origLine.UnitPrice, 2, MidpointRounding.ToEven))`, `DiscountReversal = GrossReversal - RefundNet`, and decomposes `RefundNet` via `Shared/Finance/VatCalculator` only when `origIsVatRegistered AndAlso origLine.Treatment = VatTreatment.Vatable` (clamped to remaining line VAT balances so `VatableReversal + OutputVatReversal = RefundNet`; otherwise assigns `Math.Min(remZeroRated, RefundNet)` to `ZeroRatedReversal` when `origIsVatRegistered AndAlso origLine.Treatment = VatTreatment.ZeroRated`, or `Math.Min(remExempt, RefundNet)` to `ExemptReversal`).
    3.  `BuildRestockPlan` skips `priorRestockedQty` units across `saleCogsRows` (`ORDER BY Id ASC`), slices up to `qtyToRestock` from remaining capacities, rejects insufficient capacity (`InvalidOperationException`), and emits slices consumed by services after locking `Inv_StockBatches` in canonical `(ProductId ASC, ReceiptDate ASC, Id ASC)` order.
*   **Microsecond & 4-Decimal `CanonicalPayload` (`CanonicalReceiptPayloadBuilder`):**
    *   Normalizes `receipt.IssueDate` via `PosDateNormalization.EnsureUtc` + `TruncateToMicroseconds` (reading DB `DATETIME(6)` values via `MySqlReaderExtensions.GetUtcDateTime`) and serializes `IssueDate` as `"yyyy-MM-ddTHH:mm:ss.ffffffZ"` (`CultureInfo.InvariantCulture`).
    *   Writes exact property types via `Utf8JsonWriter` (default compact `JsonWriterOptions`, `Indented = False`) sorted by `ProductId ASC`: `ReceiptNumber` *(JSON string)*, `IssueDate` *(JSON string)*, `TransactionId` *(JSON number)*, `BusinessTIN` *(JSON string; serializes `Nothing` or blank `BusinessTIN` as `""`, otherwise `businessTin.Trim()`)*, `TotalAmount` *(JSON string `"0.0000"`)*, `VatAmount` *(JSON string `"0.0000"`)*, and `Items: [{ "ProductId": <JSON number>, "Qty": <JSON number>, "UnitPrice": "<0.0000 string>", "LineTotal": "<0.0000 string>" }]`.
    *   Computes lowercase 64-char hex `SHA256.HashData(Encoding.UTF8.GetBytes(canonicalPayload & previousHash))`.
*   **Immutable Snapshot Receipt Composition & Printing (`BirCompliantReceiptBodyComposer`, `WinFormsReceiptPrinter`):**
    *   `BirCompliantReceiptBodyComposer.Compose(receipt, transaction)` validates non-null arguments and `transaction.Lines`, reading seller identity (`BusinessName`, `BusinessAddress`, `BusinessTIN`), tax status (`IsVatRegistered`), totals (`TotalAmount`, `VatAmount`), and `IssueDate` from `receipt` alongside `transaction` and `transaction.Lines`.
    *   Throws `InvalidOperationException` if `receipt.IsVatRegistered = True` and `receipt.BusinessTIN` is null or blank; deterministically omits the `TIN:` line from `HeaderLines` when `receipt.IsVatRegistered = False` and `receipt.BusinessTIN` is null or blank.
    *   `HeaderLines` prepends `"*** VOIDED ***"` (plus `"Reason: " & transaction.VoidReason.Trim()` when non-blank) if `transaction.IsVoided = True`, followed by `BusinessName`, optional `BusinessAddress`, optional `TIN: {BusinessTIN}`, 40-hyphen divider, `OR #: {ReceiptNumber}`, `TX #: {TransactionNumber}`, `Terminal: {TerminalId}`, `Asia/Manila` (`PHT`, `UTC+8`) `Date: {yyyy-MM-dd HH:mm} PHT`, optional `Customer: {CustomerName}`, and 40-hyphen divider. `ItemLines` lists qty, name, unit price, and line total per `SalesTransactionLine`. `TotalsBlock` (prefixed by divider) emits `₱`-prefixed `Subtotal`, `Discount`, `Total Due`, `Payment Method`, `Amount Tendered`, and `Change`. `VatDisclosureBlock` (prefixed by divider) emits `₱`-prefixed `Vatable Sales`, `VAT-Exempt Sales`, `Zero-Rated Sales`, and `Output VAT ({Math.Round(transaction.VatRateSnapshot * 100D, 2, MidpointRounding.ToEven).ToString("0.##", CultureInfo.InvariantCulture)}%):` when `receipt.IsVatRegistered = True`, or `NON-VAT REGISTERED` and `Total Exempt Sales` when `False` (non-snapshotted `Percentage Tax` omitted). `FooterLines` emits a divider, `Cashier: {receipt.CreatedBy}`, `"Thank you for your purchase!"`, and `"THIS SERVES AS YOUR OFFICIAL RECEIPT"`.
    *   `WinFormsReceiptPrinter.Print` renders via `System.Drawing.Printing.PrintDocument` using `Consolas` (fallback `Courier New`) `8.5pt` monospaced formatting (`0.25in` margins, 40-column thermal layout); print failures (`InvalidPrinterException` / `Win32Exception`) and cancelled or incomplete print jobs (`e.Cancel` on `EndPrint` or zero/partial pages rendered, e.g., cancelling `Microsoft Print to PDF`, raising `OperationCanceledException`) are caught by the caller to show `"Printer Warning"` with `TX#`/`OR#` and `ReceiptPreviewDialog` reprint recovery.

#### 4.2 `CheckoutService` (Atomic Checkout, FIFO COGS & Single-Lock Receipt Issuance)

*   **Dependencies & Public Surface:** Constructor `(txRunner As IPosTransactionRunner, catalogStore As IPosCatalogAndSalesStore, creditStore As IPosCreditStore, receiptStore As IPosReceiptAndVatStore)`. Custom exceptions remain restricted to `ConcurrencyConflictException`, `UnauthorizedWriteException`, and `CreditBlockedException`; business-rule rejections throw `InvalidOperationException`, and input validation failures throw `ArgumentException`.
    *   `SearchCatalogAsync(searchTerm As String, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PosProductCatalogItem))`
    *   `GetCatalogItemsByIdsAsync(productIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem))`
    *   `GetTransactionsPageAsync(request As TransactionPageRequest, Optional ct As CancellationToken = Nothing) As Task(Of TransactionPageResult)`
    *   `GetTransactionDetailAsync(transactionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of (Transaction As SalesTransaction, Receipt As OfficialReceipt, Returns As IReadOnlyList(Of SalesReturn)))`
    *   `CompleteCheckoutAsync(request As CheckoutRequest, Optional ct As CancellationToken = Nothing) As Task(Of CheckoutResult)`

```mermaid
sequenceDiagram
    autonumber
    actor Cashier
    participant Svc as CheckoutService
    participant DB as vista_central (ReadCommitted)

    Cashier->>Svc: CompleteCheckoutAsync(CheckoutRequest)
    Svc->>Svc: SessionWriteGuard(Cashier, Manager, SuperAdmin) + Validate Distinct SKUs & Scale
    Svc->>DB: BEGIN TRANSACTION (DeadlockRetryHelper 5x) & utcNow = TruncateToMicroseconds(UtcNow)
    Svc->>DB: Acc_FinancialPeriods (SHARE; IsClosed=0) + Pos_VatConfiguration (Id=1 SHARE)
    opt PaymentMethod = Credit (4)
        Svc->>DB: Pos_CreditAccounts FOR UPDATE (IsDeleted=0, IsBlocked=0, CurrentBalance=0.0000)
    end
    Svc->>DB: Inv_Products ORDER BY Id ASC (SHARE; IsActive=1, IsDeleted=0)
    Svc->>Svc: Assert ExpectedUnitPrice & CartDiscountAmount <= liveSubtotal
    Svc->>DB: Inv_StockBatches ORDER BY ProductId ASC, ReceiptDate ASC, Id ASC FOR UPDATE + Stock Check
    Svc->>Svc: PosVatAndDiscountCalculator + Assert IsVatRegistered, VatAmount & GrandTotal
    Svc->>DB: Deduct Inv_StockBatches, Update Credit if Credit, Insert Inv_StockMovements ('Sale')
    Svc->>DB: Pos_TransactionSequences (TerminalId, ManilaYear) FOR UPDATE -> TX-TID-YYYY-NNNN
    Svc->>DB: Pos_ReceiptSequence (Id=1) FOR UPDATE -> OR-YYYY-NNNN (preserve LastIntegrityHash on year advance)
    Svc->>DB: Insert Pos_SalesTransactions, Lines, Inv_SaleCogs, Pos_OfficialReceipts, Pos_ReceiptIntegrity, line Acc_RevenueRecords
    Svc->>DB: Update Pos_ReceiptSequence (FiscalYear, NextValue, LastIntegrityHash, RowVersion+1) -> COMMIT
    Svc-->>Cashier: CheckoutResult
```

*   **Quote, Stock & Request Validation:** Rejects empty `Items`, `Quantity <= 0`, duplicate or `<= 0` `ProductId`, invalid `TerminalId` (`1..32` matching `VARCHAR(32)` in [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql)), `CartDiscountAmount < 0D`, or `CartDiscountAmount` exceeding `2` decimal places (`ArgumentException`). Validates optional `ShiftId` (`Pos_CashierShifts` `SHARE`, `Status = Open`) and `PaymentIntentId` (`Pos_PaymentIntents` `FOR UPDATE`, `UseSnapshotPricing` bypassing live price conflict on gateway intents), loads locked active `Inv_Products` and `Pos_VatConfiguration`, verifies `SUM(unexpired QuantityRemaining) >= item.Quantity` per SKU against locked `Inv_StockBatches` (`InvalidOperationException` naming SKU and stock if insufficient), computes live `calcResult`, and throws `ConcurrencyConflictException` before sequence allocation or stock deduction if any item's `RetailPrice <> item.ExpectedUnitPrice`, `vatConfig.IsVatRegistered <> request.ExpectedIsVatRegistered`, `calcResult.VatAmount <> request.ExpectedVatAmount`, or `calcResult.GrandTotal <> request.ExpectedGrandTotal`. Zero affected rows from `DeductStockBatchAsync` also throws `ConcurrencyConflictException`. Generates balanced `JE-POS-YYYY` GL postings (`Dr 1010/1020/1030/1120/2190, 5010 / Cr 4010, 2110, 1200`).
*   **Tender & Credit Gate Rules:** Rejects `CartDiscountAmount > liveSubtotal` (`InvalidOperationException`). Validates Cash `AmountTendered` (`<= 2` decimal places, `ArgumentException`, and `>= liveGrandTotal`, `InvalidOperationException`, setting `Change = AmountTendered - liveGrandTotal`); enforces `AmountTendered = liveGrandTotal` (`ArgumentException` otherwise, `Change = 0D`) for `GCash` and `BankTransfer`; and for `Credit` rejects `liveGrandTotal <= 0D` (`InvalidOperationException`), requires `CreditAccountId.HasValue` (`ArgumentException`), persists `AmountTendered = 0D` (`ChangeAmount = 0D`) on `Pos_SalesTransactions`, locks `Pos_CreditAccounts FOR UPDATE` asserting `IsDeleted = 0 AndAlso IsBlocked = 0 AndAlso CurrentBalance = 0.0000D` (`CreditBlockedException` otherwise), sets `IsBlocked = (newBalance > 0D)` (`newBalance > 0.0000`), and updates `LastTransactionDate = utcNow`.
*   **Tax, Persistence & Revenue Accounting:** Requires non-blank `vatConfig.BusinessName` (`InvalidOperationException`), requires non-blank `vatConfig.BusinessTIN` (`InvalidOperationException`) and `VatRate > 0D` when `IsVatRegistered = True` (permitting `Nothing`/`NULL` `BusinessTIN` when non-VAT), persists `SalesTransactionLine.Treatment = calcLine.EffectiveTreatment`, sets `Pos_ReceiptIntegrity.RetentionExpiresAt = utcNow.AddYears(10)`, and computes `Acc_RevenueRecords.GrossProfit = (VatableAmount + VatExemptAmount + ZeroRatedAmount) - COGS` per line.

#### 4.3 `CreditManagementService` (Customer *Utang* Accounts & Non-Credit Settlements)

*   **Dependencies & Public Surface:** Constructor `(txRunner As IPosTransactionRunner, creditStore As IPosCreditStore, catalogStore As IPosCatalogAndSalesStore, Optional shiftStore As IPosShiftStore = Nothing)` (adds `GetArAgingSummaryAsync`, open-period & optional open-shift checks, `CreditPayment.ShiftId`, and GL `Dr 1010/1020/1030 / Cr 1120` ref `CRED-PAY-{paymentId}` in `RecordPaymentAsync`):
    *   `GetAccountsAsync(Optional searchTerm As String = Nothing, Optional includeDeleted As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditAccount))`
    *   `GetAccountByIdAsync(id As Integer, Optional ct As CancellationToken = Nothing) As Task(Of CreditAccount)`
    *   `GetCreditSummaryStats(accounts As IReadOnlyList(Of CreditAccount)) As CreditAccountSummaryStats`
    *   `GetPaymentHistoryAsync(creditAccountId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditPayment))`
    *   `GetCreditTransactionsAsync(creditAccountId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditTransactionHistoryItem))`
    *   `CreateAccountAsync(request As SaveCreditAccountRequest, Optional ct As CancellationToken = Nothing) As Task(Of Integer)`
    *   `UpdateAccountAsync(id As Integer, expectedRowVersion As ULong, request As SaveCreditAccountRequest, Optional ct As CancellationToken = Nothing) As Task`
    *   `SoftDeleteAccountAsync(id As Integer, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task`
    *   `RecordPaymentAsync(request As RecordCreditPaymentRequest, Optional ct As CancellationToken = Nothing) As Task`
*   **Rules:** Enforces `SessionWriteGuard(Cashier, Manager, SuperAdmin)` on all write methods; validates trimmed `CustomerName` (`1..255`) plus optional trimmed `Phone` (`<= 64`) and `Address` (`<= 512`) (`ArgumentException`). Missing account IDs on update, soft-delete, or payment throw `InvalidOperationException`. `UpdateAccountAsync` and `SoftDeleteAccountAsync` lock `Pos_CreditAccounts FOR UPDATE`, verify `RowVersion` first (`ConcurrencyConflictException`), and reject `IsDeleted = 1` (`InvalidOperationException`); `SoftDeleteAccountAsync` additionally rejects `CurrentBalance > 0.0000D` (`InvalidOperationException`). `RecordPaymentAsync` rejects `PaymentMethod.Credit` (`4`), `Amount <= 0D`, or `Amount` `> 2` decimal places (`ArgumentException`), checks `RowVersion` first (`ConcurrencyConflictException`), rejects `IsDeleted = 1` or `Amount > CurrentBalance` (`InvalidOperationException`), calls `ApplyCreditReductionAsync(..., countAsPayment:=True, ...)` updating `CurrentBalance -= Amount`, `TotalPaymentsReceived += Amount`, `LastTransactionDate = utcNow`, and `IsBlocked = False` at `0.0000D`, and inserts `Pos_CreditPayments` (zero `Acc_ExpenseRecords` writes). `GetCreditSummaryStats` counts `OverdueCount` where `Not IsDeleted AndAlso CurrentBalance > 0D AndAlso (Not LastTransactionDate.HasValue OrElse LastTransactionDate.Value < PosDateNormalization.GetManila30DaysAgoStartUtc())`.

#### 4.4 `SalesReturnService` & `VoidTransactionService`

*   **`SalesReturnService` — Constructor `(txRunner As IPosTransactionRunner, catalogStore As IPosCatalogAndSalesStore, creditStore As IPosCreditStore, Optional shiftStore As IPosShiftStore = Nothing, Optional paymentIntentStore As IPosPaymentIntentStore = Nothing)`:** Exposes `ProcessReturnAsync(request As ReturnRequest, Optional ct As CancellationToken = Nothing) As Task(Of Integer)`:
    1.  Enforces `SessionWriteGuard(Cashier, Manager, SuperAdmin)`, trimmed `Reason` (`1..255`), `QuantityReturned > 0`, and non-blank `request.AuthorizedBy` (`ArgumentException`) for `Cashier`. Captures `utcNow = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())` inside the retryable transaction delegate.
    2.  Locks in `§3` partial order: `Acc_FinancialPeriods` (`SHARE`) covering `utcNow` -> `HasFiledVatReturnCoveringAsync(tx, utcNow)` (`Acc_VatReturns` `SHARE`, `InvalidOperationException` if closed/filed) -> optional `Pos_CashierShifts` (`SHARE`, `Status = Open`) -> `Pos_PaymentIntents` (`FOR UPDATE`, `Status = Completed`) -> `Pos_SalesTransactions` (`FOR UPDATE`, `IsVoided = 0`); reads `Pos_SalesTransactionLines` (`SHARE`) and aggregates `GetPriorReturnAndReversalTotalsAsync` (`Pos_SalesReturns` `SHARE` + negative `Acc_RevenueRecords` rows under the transaction lock); validates `QuantityReturned <= (origLine.Quantity - PriorReturnedQty)` (`InvalidOperationException`); validates `RefundPaymentMethod`; and computes `ReturnMathResult`.
    3.  If `origTx.PaymentMethod = Credit`: locks `Pos_CreditAccounts FOR UPDATE`, rejects `CurrentBalance < RefundNet` (`InvalidOperationException`), and calls `ApplyCreditReductionAsync(..., countAsPayment:=False, ...)` preserving `TotalPaymentsReceived` and `LastTransactionDate`.
    4.  If `IsRestocked = True`: locks `Inv_SaleCogs` (`SHARE`), calls `BuildRestockPlan`, locks target `Inv_StockBatches` via `GetBatchesByIdsLockedAsync` (`ORDER BY ProductId ASC, ReceiptDate ASC, Id ASC FOR UPDATE`), restores quantities and `GlCostRestored` ordered `(ProductId ASC, ReceiptDate ASC, BatchId ASC)` (`0` rows -> `ConcurrencyConflictException`), and logs `MovementType.[Return]` (`+QuantityReturned`). If `IsRestocked = False`, `restoredCogs = 0D`.
    5.  Resolves `EffectiveAuthorizer`: `Manager`/`SuperAdmin` use `SessionContext.CurrentUsername`; `Cashier` verifies `request.AuthorizedBy` after `Inv_StockBatches` locks via `IsActiveAuthorizerAsync` (`Role IN (1, 3) AND IsActive = 1 AND LastPasswordChangeAt IS NOT NULL AND (LockedUntil IS NULL OR LockedUntil <= @utcNow)`; `InvalidOperationException` otherwise).
    6.  Inserts `Pos_SalesReturns` (`UnitPrice = origLine.UnitPrice`, `RefundPaymentMethod`, `GlCostRestored`, `AuthorizedBy = EffectiveAuthorizer`), negative line-level `Acc_RevenueRecords` (`RecordDate = utcNow`, `QuantitySold = -QuantityReturned`, negative `Gross`/`Discount`/`Net`/`VAT`, `COGS = -restoredCogs`, `GrossProfit = -(VatableReversal + ExemptReversal + ZeroRatedReversal) - (-restoredCogs)`), and balanced `JE-POS-YYYY` GL entry (`Dr 4020, 2110 / Cr 1010|1020|1030|1120` + `Dr 1200 / Cr 5010` on restock, ref `RET-{returnId}`), writing zero `Acc_ExpenseRecords`.
*   **`VoidTransactionService` — Constructor `(txRunner As IPosTransactionRunner, catalogStore As IPosCatalogAndSalesStore, creditStore As IPosCreditStore, Optional shiftStore As IPosShiftStore = Nothing, Optional paymentIntentStore As IPosPaymentIntentStore = Nothing, Optional gatewayClient As IPaymentGatewayClient = Nothing)`:** Exposes `VoidTransactionAsync(transactionId As Integer, expectedRowVersion As ULong, voidReason As String, Optional currentShiftId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task`:
    1.  Enforces `SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.POS_VOID_SALE, UserRole.Manager, UserRole.SuperAdmin)` (`UnauthorizedWriteException` for `Cashier` and `Owner`) and trimmed `voidReason` (`1..255`, `ArgumentException`).
    2.  Pre-reads `origTx` unlocked via `GetTransactionByIdAsync(transactionId, lockMode:=RowLockMode.None)` (`InvalidOperationException` if missing). For e-wallet intents (`PaymentIntentId.HasValue`), runs two-phase gateway void (`Completed -> RefundingVoid` -> external `CreateRefundAsync` with no DB lock held -> `CompleteRefundingVoidPhase2Async` -> `Refunded`, reverting to `Completed` on failure). Otherwise runs in `§3` order: `Acc_FinancialPeriods` (`SHARE`) covering `origTx.TransactionDate` -> `HasFiledVatReturnCoveringAsync` (`Acc_VatReturns` `SHARE`) -> `Pos_CashierShifts` (`SHARE`, enforcing same-shift open-shift rule) -> `GetTransactionByIdAsync(transactionId, tx, RowLockMode.ForUpdate)` verifying `RowVersion` first (`ConcurrencyConflictException`) before `IsVoided` (`InvalidOperationException`) -> `Pos_SalesTransactionLines` (`SHARE`) -> `HasAnyReturnsForTransactionAsync` (`InvalidOperationException` if returns exist).
    3.  If `Credit`: locks `Pos_CreditAccounts FOR UPDATE` asserting `CurrentBalance >= origTx.TotalAmount` (`InvalidOperationException` if partial payment settled) and calls `ApplyCreditReductionAsync(..., countAsPayment:=False, ...)`.
    4.  Locks `Inv_SaleCogs` (`SHARE`), locks `Inv_StockBatches` via `GetBatchesByIdsLockedAsync` (`ORDER BY ProductId ASC, ReceiptDate ASC, Id ASC FOR UPDATE`), restores full quantities (`0` rows -> `ConcurrencyConflictException`), logs `MovementType.Adjustment` (`+qty` per SKU), updates `Pos_SalesTransactions` (`IsVoided = 1`, `VoidReason`, `RowVersion + 1`), leaves trigger-immutable receipts untouched, inserts one negative `Acc_RevenueRecords` row per original line using **`RecordDate = origTx.TransactionDate`** and **`CreatedAt = utcNow`**, and posts balanced `JE-POS-YYYY` GL reversal (`Dr 4010, 2110 / Cr 1010|1020|1030|1120` + `Dr 1200 / Cr 5010`, ref `VOID-{TransactionNumber}`).
*   **Shift, E-Wallet Intent, Notification & PDF Services:** `CashierShiftService` manages `Pos_CashierShifts` (`OpenShift`, `GetXReading`, `CloseShift` with `6080` GL variance and manager `Pending` override); `PaymentIntentService` + `XenditGatewayClient` (`IPaymentGatewayClient`) manage `Pos_PaymentIntents` lifecycle and `PaidUnreconciled` (`2190`) recovery; `PosNotificationQueryService` surfaces overdue *utang*, open-shift, and unreconciled intent alerts; and `PosPdfReportExporter` renders `Z-Reading`, `X-Reading`, and Customer SOA PDFs via `VistaA4ReportTemplate`.

#### 4.5 `ReceiptIntegrityService`, `DailySummaryService` & `VatSettingsService`

*   **`ReceiptIntegrityService` — Constructor `(receiptStore As IPosReceiptAndVatStore)`:** Exposes `VerifyReceiptForInspectionOrReprintAsync(receiptId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of ReceiptIntegrityCheckResult)` and `PrepareReceiptPreviewAsync(receiptId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of (Integrity As ReceiptIntegrityCheckResult, PrintModel As ReceiptPrintModel))` (passing `bundle.Transaction.Lines` to `BuildCanonicalPayload` and `Compose(bundle.Receipt, bundle.Transaction)`). Reads rely on `LoginForm.EnforcePosRoleGate()`; tamper detections evaluate in strict short-circuit precedence (`MissingIntegrityRecord` -> `HashMismatch` -> `PayloadMismatch`, matching `VISTA.Accounting` for cross-app deduplication) and log to `Acc_TamperAuditLog` via `InsertTamperAuditLogAutocommitAsync` across all permitted POS roles (`DetectedAt = utcNow`, `ReceiptId`, `ReceiptNumber`, `TamperKind`, `DetectedByService = "ReceiptIntegrityService"`, `SourceApp = "VISTA.PointOfSale"`, `MachineName`, `OperatingUser = currentUser`, `CreatedAt = utcNow`, `CreatedBy = currentUser`):
    *   `"MissingIntegrityRecord"`: `ExpectedValue = receipt.IntegrityHash`, `ActualValue = Nothing`, `AdditionalContextJson = {"transactionId": receipt.TransactionId}`.
    *   `"HashMismatch"`: `ExpectedValue = ComputeIntegrityHash(integrity.CanonicalPayload, integrity.PreviousHash)`, `ActualValue = If(Not String.Equals(receipt.IntegrityHash, expectedHash, StringComparison.Ordinal), receipt.IntegrityHash, integrity.IntegrityHash)`, `AdditionalContextJson = {"transactionId": receipt.TransactionId, "receiptIntegrityHash": receipt.IntegrityHash, "storedIntegrityHash": integrity.IntegrityHash}`.
    *   `"PayloadMismatch"`: `ExpectedValue = integrity.IntegrityHash`, `ActualValue = ComputeIntegrityHash(liveCanonical, integrity.PreviousHash)`, `AdditionalContextJson = {"transactionId": receipt.TransactionId, "liveTotalAmount": receipt.TotalAmount.ToString("0.0000")}`.
*   **`DailySummaryService` — Constructor `(catalogStore As IPosCatalogAndSalesStore)`:** Exposes `GetDailySummaryAsync(manilaDate As Date, ...)`, `GetWeeklySummaryAsync(manilaDateInWeek As Date, ...)`, and `GetMonthlySummaryAsync(year As Integer, month As Integer, ...)` returning `Task(Of PosSummaryReportDto)` (read access gated by `LoginForm.EnforcePosRoleGate()`). Converts Manila period bounds to UTC `[startUtc, endUtcExclusive)` via `PosDateNormalization`, sets `PeriodLabel` (`"yyyy-MM-dd (PHT)"`, `"{mon:yyyy-MM-dd} to {sun:yyyy-MM-dd} (PHT)"`, or `"yyyy-MM (PHT)"`), and calls `GetPeriodSalesAndReturnsAsync`. Computes `TotalSales = PaymentBuckets.Sum(b => b.TotalAmount)`, `TransactionCount = PaymentBuckets.Sum(b => b.TransactionCount)`, `NetSales = TotalSales - ReturnValue`, `AverageTicket = If(TransactionCount = 0, 0D, Math.Round(TotalSales / CDec(TransactionCount), 2, MidpointRounding.ToEven))`, zero-filled 4-method `PaymentBreakdown` (`PercentageShare` rounded 2dp `ToEven`, ordered `TotalAmount DESC, PaymentMethod ASC`), and passes through the SQL Top-5 `TopProducts` list (`QuantitySold DESC, TotalRevenue DESC, ProductId ASC` where `TotalRevenue = SUM(LineTotal)`).
*   **`VatSettingsService` — Constructor `(txRunner As IPosTransactionRunner, catalogStore As IPosCatalogAndSalesStore, receiptStore As IPosReceiptAndVatStore)`:** Exposes `GetCurrentAsync(Optional ct As CancellationToken = Nothing) As Task(Of VatConfiguration)` (reading MariaDB directly with zero cache), `UpdateAsync(request As UpdateVatSettingsRequest, Optional ct As CancellationToken = Nothing) As Task(Of VatConfiguration)`, and `Public Shared Function IsValidBirTinFormat(tin As String) As Boolean`. `UpdateAsync` checks `SessionWriteGuard(Manager, SuperAdmin)`, trims inputs, validates `VatRate` and `NonVatPercentageTaxRate` in `(0D, 1D)` (`ArgumentException`), validates `BusinessName` (`1..255`) and `BusinessAddress` (`1..512`), validates `BusinessTIN` against `^\d{3}-\d{3}-\d{3}(-\d{3}|-\d{5})?$` via `IsValidBirTinFormat` (required non-blank when `IsVatRegistered = True`; blank stored as `Nothing` / SQL `NULL` when `False`), locks open current-Manila `Acc_FinancialPeriods` (`SHARE`, `InvalidOperationException` if closed), locks `Pos_VatConfiguration (Id = 1) FOR UPDATE`, verifies `RowVersion` (`ConcurrencyConflictException`), stamps `EffectiveFrom = utcNow` alongside `ModifiedAt = utcNow`, and returns the updated `VatConfiguration`.

---

### 5. Role-Based Access Control Matrix (`SessionWriteGuard` & `PermissionCodes`)

| Action / Operation (`PermissionCode`) | `Manager` (`1`) | `SuperAdmin` (`3`) | `Cashier` (`6`) | `Owner` (`2`) (`PosOwnerShellForm`) | `Roles 4, 5, 7` (`ProcurementClerk`, `InventoryClerk`, `Accountant`) |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Sign into & Unlock `VISTA.PointOfSale.exe` | `PosManagerShellForm` | `PosManagerShellForm` | `PosMainForm` | `PosOwnerShellForm` (Read-Only) | **Blocked at `LoginForm.EnforcePosRoleGate()`** |
| Scan Catalog, Hold/Recall Cart, Complete Checkout (`POS_CHECKOUT`) | Allowed | Allowed | Allowed | **Hidden/Omitted (`UnauthorizedWriteException`)** | **Blocked** |
| View & Verify/Print Receipts (`POS_VIEW`; logs tamper detections to `Acc_TamperAuditLog`) | Allowed | Allowed | Allowed | **Allowed (Read-Only)** | **Blocked** |
| Create/Edit/Soft-Delete *Utang* Accounts & Settle (`POS_CREDIT_MANAGE`) | Allowed | Allowed | Allowed | **Hidden/Omitted (`UnauthorizedWriteException`)** | **Blocked** |
| View Daily/Weekly/Monthly Summaries & Transaction History (`POS_VIEW`) | Allowed | Allowed | Allowed | **Allowed (Read-Only)** | **Blocked** |
| Process Sales Return (`POS_RETURN_PROCESS`) | Allowed directly | Allowed directly | **Requires `ManagerOverrideDialog` (`AuthorizedBy`)** | **Blocked** | **Blocked** |
| Void Sale (`POS_VOID_SALE`) | Allowed | Allowed | **UI hidden; service throws `UnauthorizedWriteException`** | **Blocked** | **Blocked** |
| View/Update VAT Settings (`POS_VAT_CONFIG`) | Allowed | Allowed | **UI hidden; service throws `UnauthorizedWriteException`** | **Blocked** | **Blocked** |
| Open/Close Cashier Shifts (`POS_SHIFT_OPERATE`) | Allowed | Allowed | Allowed | **Blocked** | **Blocked** |
| Override Pending E-Wallet Intents on Shift Close (`POS_SHIFT_OVERRIDE`) | Allowed | Allowed | **Requires `ManagerOverrideDialog` (`AuthorizedBy`)** | **Blocked** | **Blocked** |

---

### 6. `1280×720` Fluent Light WinForms UI & Density Budgets

`VISTA.PointOfSale` implements [`vista_design_system.md`](vista_design_system.md) (`AutoScaleMode.Dpi` + `(96, 96)` across all forms, controls, and dialogs; `VistaCardPanel` / `CreateMetricCard` surfaces; `VistaStateOverlay` empty/error/loading states; `UiPreviewContext.ShowWarning`; and `DataGridViewAntiSlopExtensions.ApplyVistaGridStyle` with `PosCounter` `34px`/`34px` on `SalesCartControl` and `ErpOperational` `30px`/`32px` on back-office views and modals). Grids use hybrid `Fill` sizing (fixed widths on `CriticalData` columns + `ApplyCurrencyColumn()`, `Fill` on primary descriptive `EllipsizableText` columns with `ShowCellToolTips = True`). Every control and dialog delegates reads and writes strictly to its owning `Services/` classes, cancels and disposes any in-flight async load `CancellationTokenSource` before starting a refresh or on tab switch, idle lock, sign-out, or control disposal, and handles `OperationCanceledException` silently.

#### 6.1 `PosMainForm` & `SalesCartControl` Layout Budget (`PosCounter` Mode A)

*   **Shell Geometry (`PosMainForm` / `PosManagerShellForm` / `PosOwnerShellForm`):** `1280×720` outer frame (`ClientSize >= 1264×681`) splits into a `216px` sidebar (Terminal `POS-01` badge, `FlowLayoutPanel` nav buttons: `4` tabs `Counter Checkout`, `Shifts (X/Z)`, `Transactions`, `Utang (Credit)` in `PosMainForm` and `PosManagerShellForm` [with `VAT Settings` on top-bar `btnTopVatSettings` modal `780×520` for Manager/SuperAdmin], `3` tabs `Shifts (X/Z)`, `Transactions`, `Utang (Credit)` in `PosOwnerShellForm`, Sign Out), a `52px` top `pnlHeader` bar (`lblHeaderTitle`, `NotificationBellControl`, `lblUserBadge`), a `1048px` content host (`1016px` usable width after `16px` left/right padding), and a `28px` status strip. `PosShellHelper.CancelActiveControlRefresh` cancels in-flight CTS across all hosted controls including `ShiftManagementControl` on tab switch, idle lock, and sign-out. `PosOwnerShellForm` adds a `34px` docked `pnlOwnerBanner` (`StyleReadOnlyBanner`) between `pnlHeader` and `pnlContentHost`.
*   **`SalesCartControl` (`328px | 10px gap | 100% | 10px gap | 252px`; `1016px` usable width at `1280×720`):** Nested `TableLayoutPanel` + `VistaCardPanel` panes:
    *   **Left Pane (`328px` Search & Catalog):** Barcode/SKU search `TextBox` (`AttachPosFocusTint`, `F2` focus, `Enter` adds exact SKU or single match), plus `dgvCatalog` (`ApplyVistaGridStyle(PosCounter)`): `Product` (`Fill`, `EllipsizableText`) | `Price` (`78px`, `ApplyCurrencyColumn`) | `Avail` (`50px`, `CriticalData`). Adding an item checks `AvailableStock` (blocking `0`-stock additions and showing an inline stock-limit warning).
    *   **Middle Pane (`100%` Cart & Action Bar):** `dgvCart` (`ApplyVistaGridStyle(PosCounter)`): `Item` (`Fill`, `EllipsizableText`) | `Qty` (`50px`) | `Price` (`90px`, `ApplyCurrencyColumn`) | `Total` (`96px`, `ApplyCurrencyColumn`). Bottom `1`-row action strip (`+ Qty`, `- Qty`, `Remove`, `btnCartTools` `"Cart Tools ▾"` hosting `Discount (F4)...`, `Hold Cart (F8)`, `Recall Cart` / `Recall Held Cart (1)`, `Clear Cart`). Clicking **Recall Cart** (`F8` when cart is empty) refreshes live prices, stock, VAT, and `_selectedCustomer`, displays a notice banner on changes, and resynchronizes tender controls. Enforces an open cashier shift before checkout and routes `GCash`/`BankTransfer` through `PaymentIntentService.CreatePaymentIntentAsync` -> `EWalletPaymentDialog`.
    *   **Right Pane (`252px` Totals & Tender Rail):** Customer selector (`Customer...` -> `CreditCustomerPickerDialog`), Totals (`Subtotal`, `Discount`, dynamic `Output VAT (X%)` or `Non-VAT`), `VistaCardPanel` Grand Total focal card (`KpiValueFont` `20.0pt Bold`), `Payment Method` + `Tendered` (`AttachPosFocusTint`), `Change`, shortcut hints (`F2 Find · F4 Disc · F8 Hold · F12 Pay`), and full-width `>= 44px` `Pay & Issue OR (F12)` primary CTA.
    *   **Tender Resynchronization, Quote Conflict & Direct Print Recovery:**
        1.  On any cart, quantity, discount, or **Recall Cart** change, `GCash` and `BankTransfer` re-bind `AmountTendered = GrandTotal` (`Change = 0.00`), `Credit` sets `AmountTendered = 0.00` (`Change = 0.00`, matching persisted `AmountTendered = 0D` on `Pos_SalesTransactions`), while `Cash` re-evaluates `AmountTendered >= GrandTotal` (`Pay & Issue OR (F12)` stays disabled until valid tender, zero over-stock lines, `GrandTotal > 0` and `Not selectedCustomer.IsBlocked AndAlso selectedCustomer.CurrentBalance = 0D` for `Credit`, and `CartDiscountAmount <= liveSubtotal` hold).
        2.  If `CompleteCheckoutAsync` raises `ConcurrencyConflictException` (quoted `ExpectedUnitPrice`, `ExpectedIsVatRegistered`, `ExpectedVatAmount`, or `ExpectedGrandTotal` shifted), `SalesCartControl` refreshes live catalog/VAT state via `CheckoutService.GetCatalogItemsByIdsAsync` + `VatSettingsService.GetCurrentAsync`, notifies the cashier, and requires explicit tender re-confirmation before retry.
        3.  Upon `CompleteCheckoutAsync` commit, `SalesCartControl` clears the active cart immediately and prints directly via `_printer.Print(BirCompliantReceiptBodyComposer.Compose(CheckoutResult.Receipt, CheckoutResult.Transaction))` without opening `ReceiptPreviewDialog`; if printing throws, `SalesCartControl` displays a non-fatal error dialog with committed `TX#`/`OR#` and opens `ReceiptPreviewDialog(CheckoutResult.Receipt.Id)` on demand (or directs recovery via `TransactionHistoryControl`).

#### 6.2 Secondary Tab Controls & Modal Dialogs (`ErpOperational` Mode B)

| Control / Dialog | Service Ownership & Layout / Column Widths |
| :--- | :--- |
| **`ShiftManagementControl`** | Uses `CashierShiftService`, `DailySummaryService`, `PosPdfReportExporter`. Active shift Open/Close bar, `10`-column shift history grid, X/Z-Reading PDF menu, and `Daily Sales Summary` segmented sub-tab (`DailySummaryControl`). |
| **`TransactionHistoryControl`** | Uses `CheckoutService`, `ReceiptIntegrityService`, `SalesReturnService`, `VoidTransactionService`, `PaymentIntentService`. Segmented `Sales` / `Intents` sub-tabs (`7`-column `dgvIntents` with `Retry`, `Gateway Refund`, `Cash Refund`, `Override Cancel`), `VistaCardPanel` filter bar (`From`, `To`, `TX#/OR#`, `Method`, `Search`, `Load More 100`) + `dgvTransactions` (`TX #` `152` \| `OR #` `118` \| `Date (PHT)` `132` \| `Customer` `Fill` \| `Method` `104` \| `Total` `105` \| `Status` `98` \| `Returns` `78` with `ApplyStatusCellStyle`) + `VistaStateOverlay` (`empty`/`error`) + bottom action strip (`Receipt Preview`, `Verify Hash`, `Return...`, `Void...` with open-shift gating). |
| **`CreditManagementControl`** | Uses `CreditManagementService`, `PosPdfReportExporter`. `3` `CreateMetricCard` KPIs (`Total Outstanding Utang`, `Blocked Accounts`, `Overdue >= 30 Manila Days`), `pnlAgingStrip` (`0-30d / 31-60d / 61-90d / 90+d`), `VistaCardPanel` toolbar (`Search`, `All / Blocked / With Balance / Overdue / Cleared`, `+ New Account`, `btnExportTools` -> `Customer SOA PDF...`), `dgvAccounts` (`Customer` `Fill` \| `Phone` `115` \| `Balance` `108` \| `Extended` `108` \| `Paid` `108` \| `Last Activity` `112` \| `Status` `148` with `ApplyStatusCellStyle`) + `VistaStateOverlay` (`empty`/`error`), action bar (`Record Payment` with open-shift gating, `Account History`, `Edit`, `Archive`). |
| **`DailySummaryControl`** | Uses `DailySummaryService` (hosted inside `ShiftManagementControl`). `TabControl` (`Summary` \| `Period Reference Numbers`): `Summary` hosts `VistaCardPanel` period bar (`Daily` / `Weekly` / `Monthly`, Manila selectors, `Refresh`), `4` `CreateMetricCard` KPIs (`Net Sales`, `Transactions`, `Average Ticket`, `Returns`), and `50% / 50%` split `VistaCardPanel` grids (`dgvBreakdown` & `dgvTopProducts`); `Period Reference Numbers` displays `DailySummaryReferenceRowDto` rows (`TX #`, `OR #`, `Method`, `Gateway Ref`, `Total`, `Time (PHT)`) via `GetPeriodReferencesAsync`. |
| **`VatSettingsControl`** | Uses `VatSettingsService` (launched in `780×520` modal from `btnTopVatSettings`). Centered `680px` `VistaCardPanel` (`IsVatRegistered`, `BusinessTIN` with BIR format guide, `VatRate`, `NonVatPercentageTaxRate`, `BusinessName`, `BusinessAddress`, `EffectiveFrom` read-only, `Save Settings`). |
| **Modal Dialogs (`<= 960×640`)** | `CreditCustomerPickerDialog` (`760×500`), `CartDiscountDialog` (`460×310`, category + `%`/`₱` mode + inline `lblValidationError` rejecting negative, over-subtotal/over-100%, or `> 2`-decimal input without silent clamping), `CartQuantityPromptDialog` (`380×200`), `ReceiptPreviewDialog` (`560×600`, displays SHA-256 verification status banner and disables Reprint when tampered), `SalesReturnDialog` (`660×540`), `VoidTransactionDialog` (`540×340`), `CreditAccountEditorDialog` (`520×420`), `RecordCreditPaymentDialog` (`500×380`), `CreditAccountHistoryDialog` (`860×540`), `ShiftCloseDialog` (`720×520`), `EWalletPaymentDialog` (`600×380`), `Forms/ManagerOverrideDialog` (`440×290`), `Forms/ConcurrencyConflictForm` (`460×210`), `Forms/SessionTimeoutWarningForm` (`440×190`). |

---

## Alternatives Considered

### Alternative A: Retaining EF Core (`MySql.EntityFrameworkCore`), MediatR, `VatConfigurationLoader` Caching & `CountAsync` Sequences

*   **Pros:** Reuses legacy `MerchSys.POS` service signatures with minimal structural rewriting.
*   **Cons:** Dual driver pools break `DbTransaction` enlistment and VB.NET EF Core 10 full-entity `ToListAsync()` calls return empty collections; MediatR post-commit dispatch forks COGS and `Acc_RevenueRecords` consistency; `VatConfigurationLoader`'s in-process cache propagates stale tax flags across concurrent LAN terminals; and `CountAsync() + 1` collides under concurrent checkouts.
*   **Reason for Rejection:** Single-stack `MySqlConnector 2.6.2` ACID transactions, transactional `Pos_VatConfiguration (Id = 1)` reads, and pre-seeded `FOR UPDATE` sequences eliminate pool splits, stale cross-terminal caches, and race failures.

### Alternative B: Persisting Held Carts in MariaDB (`Pos_HeldCarts`) & Supporting Split-Tender Payments

*   **Pros:** Allows held carts to survive terminal restarts or cross-terminal transfers and allows combining Cash plus GCash in one transaction.
*   **Cons:** Requires adding tables or child payment schemas outside the locked `48`-table catalog in [`vista_schema_ddl.md`](vista_schema_ddl.md), adds abandoned-cart cleanup workflows, and complicates single-`PaymentMethod` columns on `Pos_SalesTransactions` and `Acc_RevenueRecords`.
*   **Reason for Rejection:** An in-memory `1`-slot held cart (retained across same-user idle unlock and cleared on sign-out, exit, or different-user unlock) plus single-tender checkout preserves the `48`-table schema contract and deterministic accounting lines.

### Alternative C: Allowing `VoidTransactionAsync` After Partial Credit Settlement or Clamping Credit Returns to Zero

*   **Pros:** Lets a manager void an entire credit invoice even after a partial payment or return an item exceeding remaining credit balance by clamping `CurrentBalance` at `0.0000`.
*   **Cons:** Silently clamping credit reductions destroys AR reconciliation (`TotalCreditExtended - TotalPaymentsReceived - CreditReturns/Voids <> CurrentBalance`) and masks unreturned cash refunds owed to the customer.
*   **Reason for Rejection:** Per Hub `§6.5`, `VoidTransactionAsync` requires `CurrentBalance >= origTx.TotalAmount`, and `SalesReturnService` rejects credit returns when `CurrentBalance < RefundNet`, routing post-payment adjustments through `SalesReturnService` within remaining balance.

### Alternative D: Rebuilding `ReceiptArchivalService`, Raw ESC/POS, or Full-Year `ValidateChainAsync` Inside POS

*   **Pros:** Reproduces legacy cold-archival sweeps, thermal byte-escape printing, and full-year receipt chain sweeps directly in the counter binary.
*   **Cons:** Archival deletion conflicts with the `14` BIR/GL/CoA immutability triggers (`vista_schema_ddl.md` `§4`); raw ESC/POS couples to hardware models; and scanning full fiscal years on a register blocks counter throughput.
*   **Reason for Rejection:** WinForms `PrintDocument` serves counter printing, shared `QuestPDF` (`VistaA4ReportTemplate`) handles `Z-Reading`/`X-Reading`/SOA A4 exports, POS limits tamper verification to single-receipt checks with autocommit `Acc_TamperAuditLog`, and `VISTA.Accounting` owns full-year BIR chain audits.

### Alternative E: Retaining Unnormalized `CanonicalPayload` / `GetPreviousHashAsync` Tail Scans & Inline Side Drawers

*   **Pros:** Copies legacy `ReceiptIntegrityService.BuildCanonicalPayload` (`DateTime.ToString("o")` + raw `Decimal`) and keeps customer pickers and return drawers embedded inside `SalesCartControl` / `TransactionHistoryControl`.
*   **Cons:** `DATETIME(6)` 6-digit truncation and `DECIMAL(18,4)` 4-decimal readbacks produce JSON mismatches against 7-digit ticks and 2-decimal in-memory numbers; tail scans fork SHA-256 chains under `ReadCommitted`; and inline drawers squeeze `1016px` grids into horizontal clipping at `1280×720`.
*   **Reason for Rejection:** Microsecond-truncated UTC + `"0.0000"` canonical JSON, singleton `Pos_ReceiptSequence (Id = 1)` locking, and `<= 960×640` modal dialogs eliminate false tamper alerts, hash forks, and desktop grid overflow.

---

## Non-Functional Requirements

### Security, RBAC & Tamper Auditing

Inherits Argon2id hashing, `5`-attempt / `15`-minute lockouts, forced first-login password rotation, gitignored credential files, and `SslMode=Required` + `REQUIRE SSL` LAN transport encryption from Hub `§5`. Enforces the `{Manager, Owner, SuperAdmin, Cashier}` gate at `LoginForm.EnforcePosRoleGate()` before rotation and on idle unlock; validates `AuthorizedBy` server-side inside the return transaction (`Role IN (1, 3)` and `IsActive = 1`); retains in-memory active/held carts across same-user idle unlock and clears them on sign-out, application exit, or different-user unlock; writes `Acc_TamperAuditLog` over an independent autocommit connection; and confines SQL access to `vista_pos` (`vista_schema_ddl.md` `§6`).

### Performance, Concurrency & Scale Envelope

Sized for **1–4 concurrent LAN POS registers** serializing receipt numbers on singleton `Pos_ReceiptSequence (Id = 1)` alongside back-office apps (`MaximumPoolSize = 25` per station, `DefaultCommandTimeout = 10` > MariaDB `innodb_lock_wait_timeout = 5`). All mutating transactions run under `IsolationLevel.ReadCommitted` and `DeadlockRetryHelper` (`5` total attempts / `4` waits on `1213`/`1205`) following the `§3` acyclic partial lock order; transaction history enforces keyset pagination (`PageSize = 100`), and period summaries execute `3` SQL aggregate queries (`<= 10` rows returned).

### UI Fidelity & Automated Verification Gates

Forms, controls, and dialogs maintain `.vb`/`.Designer.vb`/`.resx` triads under Hub §1 compiler flags, `AutoScaleMode.Dpi`, and `Strict` Layer-1/Layer-2 verification ([`vista_design_system.md`](vista_design_system.md)) covering `40` `VISTA.PointOfSale` captures (`9` screens at `1280×720` and `1920×1080`, `3` `LoginForm` states, `14` natural-size modals `<= 960×640`, and `5` state captures). Startup schema verification aborts with `Exit 2` on mismatch; offline tests enforce Cobertura `>= 90%` branch coverage on `Calculators/` and `>= 85%` statement coverage on the `7` `Services/`.

---

## Risks & Mitigations

| Risk | Impact | Mitigation Strategy |
| :--- | :--- | :--- |
| **Multi-Terminal Deadlocks & Hash-Chain Contention** | Concurrent registers selling overlapping SKUs or issuing ORs hit `1213` deadlocks, `1205` lock timeouts, or forked receipt chains. | Sort distinct `ProductId`s ascending, lock `Inv_StockBatches` strictly `(ProductId ASC, ReceiptDate ASC, Id ASC)` across Checkout/Return/Void, lock `Pos_TransactionSequences` + singleton `Pos_ReceiptSequence (Id = 1)` right before `COMMIT`, and wrap in `DeadlockRetryHelper` (`5` attempts). |
| **`CanonicalPayload` Round-Trip Drift** | MariaDB `DATETIME(6)` truncation or `DECIMAL(18,4)` scale changes break SHA-256 verification on DB reload. | Normalize `IssueDate` to microseconds via `PosDateNormalization.TruncateToMicroseconds`, serialize `"yyyy-MM-ddTHH:mm:ss.ffffffZ"`, serialize blank/null `BusinessTIN` as `""`, and format monetary fields `"0.0000"` (`InvariantCulture`) sorted by `ProductId ASC`. |
| **Mid-Cart Shelf Price / VAT Shifts & In-Memory Held Carts** | Held/active carts hold stale prices or tax flags after back-office edits, or lose held state across restart. | Verify `ExpectedUnitPrice`, `ExpectedIsVatRegistered`, `ExpectedVatAmount`, and `ExpectedGrandTotal` in `CheckoutService` (`ConcurrencyConflictException` before OR issuance), refresh live prices/stock/VAT on **Recall Cart**, and retain held carts in single-slot session memory across same-user idle unlock (`Alternative B`). |
| **Post-Commit Receipt Printer Failure** | Thermal printer offline or `Win32Exception` occurs after MariaDB has already committed the Official Receipt. | Clear active cart in `SalesCartControl` immediately upon commit, show a non-fatal printer error dialog with the committed `TX#`/`OR#`, and recover printing via `ReceiptPreviewDialog(CheckoutResult.Receipt.Id)` or `TransactionHistoryControl` reprint. |
| **Multi-Step Return Rounding or Restock Drift** | Repeated partial returns over-refund centavos or restore more units than originally deducted per batch. | Cap final-unit returns to exact remaining line balances (`origLine.LineTotal - priorRefund`), compute `Inv_SaleCogs` skip-offset slices using cumulative `priorRestockedQty`, and lock `Inv_StockBatches` (`ProductId ASC, ReceiptDate ASC, Id ASC`) with `CHECK (QuantityRemaining >= 0)`. |
| **Closed Periods, Filed VAT & Credit Overdue Skew** | Returns/voids/VAT edits alter closed/filed periods, or voids/returns refresh `LastTransactionDate` hiding 30-day overdue accounts. | Guard sale-date (`VoidTransactionAsync`), return-date (`SalesReturnService`), and today-Manila (`VatSettingsService`) periods/VAT returns under locks; stamp `LastTransactionDate` only on credit sales and `RecordPaymentAsync` (`countAsPayment = True`). |
| **`1280×720` Grid Overflow** | Narrow `SalesCartControl` panes (`328px | 10px | 416px | 10px | 252px`) or 8-column history tables trigger horizontal scrollbars. | Keep `SortMode = NotSortable`, use `AutoSizeColumnsMode.Fill` with DPI-scaled fixed `CriticalData` columns and `Fill` descriptive columns, offload modals to `<= 960×640` dialogs, and verify the `27` target definitions (`40` PNGs: `18` desktop screen captures at `1280×720` and `1920×1080`, `3` `LoginForm` states, `14` natural-size modals `<= 960×640`, and `5` state captures) via `--preview-batch`. |

---

## Detailed Implementation Plan

### Phasing Boundary (Phase 1 vs. DDL Phase 2A/2B vs. Module Phase 2B vs. Phase 3)

*   **External Prerequisites (Specified Outside This Document):**
    *   **Phase 1 ([`vista_4app_architecture.md`](vista_4app_architecture.md)):** Scaffolds `VISTA.PointOfSale.slnx`, project files, `appsettings.Example.json` (`Uid=vista_pos`, `VistaApp:AppName="VISTA.PointOfSale"`, `VistaApp:TerminalId="POS-01"`, `PaymentGateway`), `35` frozen `Shared/` primitives, `9` `Shared/` unit test files, role shells (`Forms/{LoginForm,SessionTimeoutWarningForm,ConcurrencyConflictForm,ManagerOverrideDialog,PosMainForm,PosManagerShellForm,PosOwnerShellForm}`), baseline `Program.vb` and `Preview/PreviewHarness.vb` (`LoginForm` and role-shell previews), and PowerShell automation scripts ([`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1), [`scripts/build_all.ps1`](../../scripts/build_all.ps1), [`scripts/test_all.ps1`](../../scripts/test_all.ps1), [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1)).
    *   **DDL Phase 2A & Test Harness Phase 2B ([`vista_schema_ddl.md`](vista_schema_ddl.md) `§2–§7`, `Detailed Implementation Plan`):** Deploys [`db/01_schema.sql`](../../db/01_schema.sql)–[`db/07_activity_logs.sql`](../../db/07_activity_logs.sql), [`db/my.vista.cnf`](../../db/my.vista.cnf), [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1), unmodified `scripts/test_all.ps1 -IncludeCuj` orchestration, and `Database/PosDbContractTests.vb` (`8x25` raw `Pos_ReceiptSequence` stress test and `Error 1205` probe).
*   **Module Phase 2B Scope:** Implements `Domain/` (`5` files including `CreditBlockedException`), `Calculators/` (`2` files), `Exporting/` ([`PosPdfReportExporter.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Exporting/PosPdfReportExporter.vb)), `Printing/` (`2` files), `Repositories/` (`6` files: `PosStoreInterfaces.vb` and `5` implementations incl. [`PosShiftAndPaymentIntentStore.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosShiftAndPaymentIntentStore.vb)), `Services/` (`10` concrete services + [`IPaymentGatewayClient.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/IPaymentGatewayClient.vb)), `PosServices.vb`, `Forms/PosShellHelper.vb`, Phase-1 UI/shell wiring (`LoginForm.vb`, `PosMainForm`/`PosManagerShellForm`/`PosOwnerShellForm`, `Program.vb`), `6` `Controls/` (`18` files incl. `ShiftManagementControl`), `10` `Dialogs/` (`30` files incl. `ShiftCloseDialog` & `EWalletPaymentDialog`), `VISTA.PointOfSale.Tests/AssemblyInfo.vb` (`PosTestCollectionOrderer` + `<Assembly: CollectionBehavior(DisableTestParallelization:=True)>`), `Calculators/PosCalculatorAndPayloadTests.vb`, [`PosUiLayoutTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Controls/PosUiLayoutTests.vb), [`PosPdfReportExporterTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Exporting/PosPdfReportExporterTests.vb), [`PaymentGatewayAndShiftTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Services/PaymentGatewayAndShiftTests.vb), [`PosNotificationQueryServiceTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Services/PosNotificationQueryServiceTests.vb), and `Services/PosServiceTests.vb` (declaring local `<CollectionDefinition("SessionContext")>`).
*   **Phase 3 Scope:** Implements `Database/PosCujTests.vb` (`[Trait("Category", "CUJ")]`), extends [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) with the `VISTA.PointOfSale` desktop and modal batch targets (`27` target definitions / `40` PNGs), and updates the `4` Phase-3 documentation-parity files.

### Target Files to Create and Modify

#### A. Domain Types, Calculators, Printing, Stores & Services (Module Phase 2B)

1.  **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosEnums.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosEnums.vb)** & **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/CreditBlockedException.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/CreditBlockedException.vb)** (`Create`, `2` files)
    *   *Type / Scope:* Module Enum Definitions & Credit Gate Exception.
    *   *Proposed Changes:* Define `PaymentMethod` (`Cash = 1`, `GCash = 2`, `BankTransfer = 3`, `Credit = 4`), `RowLockMode` (`None = 0`, `Share = 1`, `ForUpdate = 2`), and `SummaryPeriodMode` (`Daily = 0`, `Weekly = 1`, `Monthly = 2`) in `PosEnums.vb`, plus `CreditBlockedException` (`Inherits InvalidOperationException`) in `CreditBlockedException.vb`.
2.  **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosModels.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosModels.vb)** (`Create`)
    *   *Type / Scope:* Table-Mapped Entities (`Pos_*`).
    *   *Proposed Changes:* Define `VatConfiguration`, `CreditAccount`, `CreditPayment`, `SalesTransaction`, `SalesTransactionLine`, `SalesReturn`, `OfficialReceipt`, and `ReceiptIntegrity` matching `§2.2` (`ULong` `RowVersion` on `VatConfiguration`, `CreditAccount`, and `SalesTransaction`).
3.  **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosDtos.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosDtos.vb)** (`Create`)
    *   *Type / Scope:* Request, Allocation, Integrity, History & Summary DTOs (`§2.3`).
    *   *Proposed Changes:*
        *   **Catalog & Cart:** `PosProductCatalogItem`, `CartLineState`, and `HeldCartSnapshot`.
        *   **Checkout & Accounting:** `CheckoutItemRequest` (`ExpectedUnitPrice`), `CheckoutRequest` (`CustomerName`, `ExpectedIsVatRegistered`, `ExpectedVatAmount`, `ExpectedGrandTotal`), `CheckoutResult`, `CheckoutCalculationInput`, `CheckoutVatLineResult`, `CheckoutCalculationResult`, `StockBatchSnapshot`, `PosStockMovementInsertDto`, `SaleCogsRecord`, and `RevenueRecordInsertDto`.
        *   **Returns, Voids & Integrity:** `ReturnRequest`, `ReturnMathResult`, `PriorReturnAndReversalTotals`, `RestockPlanSlice`, `ReceiptSequenceHead`, `ReceiptIntegrityCheckResult`, `TamperAuditInsertDto`, and `ReceiptPrintModel`.
        *   **Credit, History, Summaries & VAT:** `SaveCreditAccountRequest`, `RecordCreditPaymentRequest`, `CreditAccountSummaryStats`, `CreditTransactionHistoryItem`, `TransactionPageRequest`, `TransactionSummaryRow`, `TransactionPageResult`, `PaymentBreakdownDto`, `TopProductSalesDto`, `PosSummaryReportDto`, and `UpdateVatSettingsRequest`.
4.  **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosDateNormalization.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosDateNormalization.vb)** (`Create`)
    *   *Type / Scope:* Manila Business Clock & Microsecond Helper.
    *   *Proposed Changes:* Wrap frozen `ManilaBusinessClock` locally with `EnsureUtc`, `SpecifyUtc`, `TruncateToMicroseconds` (`New DateTime(utc.Ticks - (utc.Ticks Mod 10L), DateTimeKind.Utc)`), `FormatCanonicalIsoUtc` (`"yyyy-MM-ddTHH:mm:ss.ffffffZ"`), `ToManilaDateTime`, `GetManilaDayRangeUtc`, `GetManilaWeekRangeUtc`, `GetManilaMonthRangeUtc`, and `GetManila30DaysAgoStartUtc(Optional manilaToday As Date? = Nothing)` computing `ManilaBusinessClock.GetDayBoundsUtc(If(manilaToday, ManilaBusinessClock.TodayManila).AddDays(-30)).StartUtc`.
5.  **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Calculators/PosVatAndDiscountCalculator.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Calculators/PosVatAndDiscountCalculator.vb)** (`Create`)
    *   *Type / Scope:* Pure Domain Financial & Allocation Calculator.
    *   *Proposed Changes:*
        *   Implement `ComputeCheckoutLines`: compute per-line gross `Math.Round(CDec(Quantity) * UnitPrice, 2, MidpointRounding.ToEven)`, `SubTotal = SUM(lineGross)`, and `GrandTotal = SubTotal - DiscountAmount`; reject empty lines, negative/`> SubTotal`/more-than-2-decimal discounts (`ArgumentException`); short-circuit zero discounts or zero `SubTotal` without division; allocate proportional `ToEven` discounts across indices `0..N-2` (clamped `<= lineGross`) with index `N-1` remainder absorption + backward residual redistribution; delegate VAT extraction to `Global.VISTA.Shared.Finance.VatCalculator.ExtractVatInclusive`; and output `EffectiveTreatment` per `§4.1`.
        *   Implement `ComputeReturnAmounts` (multi-step partial return remainder capping aligned on `EffectiveTreatment`) and `BuildRestockPlan` (`SaleCogsRecord` skip-offset slicing throwing `InvalidOperationException` on capacity overflow).
6.  **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Calculators/CanonicalReceiptPayloadBuilder.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Calculators/CanonicalReceiptPayloadBuilder.vb)** (`Create`)
    *   *Type / Scope:* Pure BIR Receipt Canonicalizer & SHA-256 Hasher.
    *   *Proposed Changes:* Serialize `CanonicalPayload` via `Utf8JsonWriter` and compute 64-char lowercase hex `SHA256(canonicalPayload & previousHash)` per `§4.1` (numeric `TransactionId`/`ProductId`/`Qty`, `"0.0000"` monetary strings, empty-string `BusinessTIN` normalization, `"yyyy-MM-ddTHH:mm:ss.ffffffZ"` `IssueDate`, sorted `ProductId ASC`).
7.  **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Printing/BirCompliantReceiptBodyComposer.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Printing/BirCompliantReceiptBodyComposer.vb)** & **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Printing/WinFormsReceiptPrinter.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Printing/WinFormsReceiptPrinter.vb)** (`Create`, `2` files)
    *   *Type / Scope:* BIR Receipt Formatter & WinForms `PrintDocument` Renderer.
    *   *Proposed Changes:* Implement `BirCompliantReceiptBodyComposer.Compose(receipt, transaction)` using `receipt` headers and `transaction.Lines`, omitting `TIN:` when non-VAT and blank (`InvalidOperationException` when VAT-registered and blank), formatting `Output VAT ({rate%}):` via `.ToString("0.##", CultureInfo.InvariantCulture)` with non-snapshotted `Percentage Tax` omitted (`PHT` timestamps, `"*** VOIDED ***"` banner), and print via `System.Drawing.Printing.PrintDocument` (`Consolas`/`Courier New` `8.5pt`, `0.25in` margins).
8.  **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosStoreInterfaces.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosStoreInterfaces.vb)** (`Create`)
    *   *Type / Scope:* Persistence Interfaces & Transaction Runner Contract.
    *   *Proposed Changes:* Declare `IPosTransaction`, `IPosTransactionRunner`, `IPosCatalogAndSalesStore`, `IPosCreditStore`, and `IPosReceiptAndVatStore` per `§3`.
9.  **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/MySqlPosTransactionRunner.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/MySqlPosTransactionRunner.vb)** (`Create`)
    *   *Type / Scope:* Transactional MySqlConnector Executor.
    *   *Proposed Changes:* Wrap `IsolationLevel.ReadCommitted` work in `DbConnectionFactory.OpenConnectionAsync()` and `DeadlockRetryHelper` (`5` total attempts / `4` waits on `1213`/`1205`).
10. **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosCatalogAndSalesStore.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosCatalogAndSalesStore.vb)** (`Create`)
    *   *Type / Scope:* Catalog, Checkout, Return, Void & Period Summary SQL Store.
    *   *Proposed Changes:*
        *   Implement catalog search (`v_ProductCatalog` + indexed `Inv_Products`), `IsManilaPeriodOpenAsync` (`PeriodType = 'Monthly' AND StartDate <= @utcTimestamp AND @utcTimestamp < EndDate LOCK IN SHARE MODE`, `False` if missing), `HasFiledVatReturnCoveringAsync`, ascending `Inv_Products (LOCK IN SHARE MODE)` and `Inv_StockBatches (FOR UPDATE)` locks (`ExpiryDate IS NULL OR ExpiryDate >= @manilaTodayStartUtc`), `GetBatchesByIdsLockedAsync` (`ORDER BY ProductId ASC, ReceiptDate ASC, Id ASC FOR UPDATE`), unified `GetTransactionByIdAsync(id, tx, lockMode)`, pre-seeded `Pos_TransactionSequences` allocation (`D4` minimum padding + post-2027 `INSERT IGNORE` fallback), `Inv_SaleCogs`, `Inv_StockMovements`, line-level `Acc_RevenueRecords` (`SourceApp = "VISTA.PointOfSale"`), and `IsActiveAuthorizerAsync`.
        *   Implement `GetPriorReturnAndReversalTotalsAsync` aggregating `Pos_SalesReturns` (`QuantityReturned`, restocked qty, `RefundAmount`) and negated `Acc_RevenueRecords` (`WHERE SourceTransactionId = @txId AND ProductId = @productId AND QuantitySold < 0 AND SourceApp = 'VISTA.PointOfSale'` over `Gross`/`Discount`/`Vatable`/`Exempt`/`ZeroRated`/`OutputVat`).
        *   Implement `SearchCatalogAsync` and `GetTransactionsPageAsync` (clamping `limit` / `PageSize <= 0` to `100` and upper-bound clamping to `500`), joining `Pos_SalesTransactions t` and `Pos_OfficialReceipts r` with `[FromUtc, ToUtcExclusive)` bounds, `PaymentMethodFilter`, escaped substring matching (`LIKE CONCAT('%', @escapedQuery, '%') ESCAPE '\\'`), `EXISTS` `HasReturns`, keyset cursor `(t.TransactionDate < @cursorDateUtc OR (t.TransactionDate = @cursorDateUtc AND t.Id < @cursorId))`, `ORDER BY t.TransactionDate DESC, t.Id DESC`, and `LIMIT @pageSizePlusOne`.
        *   Implement `GetPeriodSalesAndReturnsAsync` executing the `3` parameterized single-grain SQL aggregate queries per `§3` (`GROUP BY PaymentMethod`, joined `Pos_SalesReturns` `COUNT/SUM`, and joined `Pos_SalesTransactionLines` `GROUP BY ProductId, ProductName ORDER BY QuantitySold DESC, TotalRevenue DESC, ProductId ASC LIMIT 5` with `TotalRevenue = SUM(LineTotal)`).
11. **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosCreditStore.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosCreditStore.vb)** (`Create`)
    *   *Type / Scope:* *Utang* Credit Account & Payment SQL Store.
    *   *Proposed Changes:* Implement `Pos_CreditAccounts` CRUD/soft-delete/charging, `ApplyCreditReductionAsync` (stamping `LastTransactionDate` only when `countAsPayment = True`), `Pos_CreditPayments`, and `CreditAccountId`-keyed payment/credit-sale history queries.
12. **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosReceiptAndVatStore.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosReceiptAndVatStore.vb)** (`Create`)
    *   *Type / Scope:* VAT Config, Receipt Sequence, Integrity & Autocommit Tamper SQL Store.
    *   *Proposed Changes:* Implement `Pos_VatConfiguration (Id = 1)` reads/updates (`NULL` for blank non-VAT `BusinessTIN`, `EffectiveFrom`, `RowVersion + 1`), singleton `Pos_ReceiptSequence (Id = 1)` `FOR UPDATE` locking and year-rollover updates (`effectiveNext` + `nextValueAfterIssue`), `Pos_OfficialReceipts` / `Pos_ReceiptIntegrity` (`RetentionExpiresAt`) inserts, `GetReceiptIntegrityBundleAsync` returning `(Receipt, Transaction, Integrity)` with `Transaction.Lines`, and autocommit `InsertTamperAuditLogAutocommitAsync`.
13. **Application Services (`Create`, `7` files):**
    *   [`src/VISTA.PointOfSale/VISTA.PointOfSale/Services/CheckoutService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/CheckoutService.vb)
    *   [`src/VISTA.PointOfSale/VISTA.PointOfSale/Services/CreditManagementService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/CreditManagementService.vb)
    *   [`src/VISTA.PointOfSale/VISTA.PointOfSale/Services/SalesReturnService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/SalesReturnService.vb)
    *   [`src/VISTA.PointOfSale/VISTA.PointOfSale/Services/VoidTransactionService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/VoidTransactionService.vb)
    *   [`src/VISTA.PointOfSale/VISTA.PointOfSale/Services/ReceiptIntegrityService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/ReceiptIntegrityService.vb)
    *   [`src/VISTA.PointOfSale/VISTA.PointOfSale/Services/DailySummaryService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/DailySummaryService.vb)
    *   [`src/VISTA.PointOfSale/VISTA.PointOfSale/Services/VatSettingsService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/VatSettingsService.vb)
    *   *Proposed Changes:* Implement constructors, public read/write contracts, `SessionWriteGuard` (`§5`), `§3` lock ordering, and exception rules from `§4.2–§4.5` (including quote-tuple verification, locked-stock & credit guards, `(ProductId ASC, ReceiptDate ASC, Id ASC)` restock batch locks, post-batch `IsActiveAuthorizerAsync`, unlocked `GetTransactionByIdAsync` + `RecordDate = origTx.TransactionDate` void reversals, `TamperAuditInsertDto` mapping, SQL-aggregate summary calculations with `PeriodLabel`, and `VatSettingsService.UpdateAsync`).

#### B. WinForms Composition Root, Role-Gated Shell, Controls & Modal Dialogs (Module Phase 2B)

14. **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/LoginForm.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/LoginForm.vb)** (`Modify`)
    *   *Type / Scope:* 4-Role Auth & Password-Rotation Gate.
    *   *Proposed Changes:* Declare `Friend Shared Function EnforcePosRoleGate() As Boolean` validating `SessionContext.CurrentRole` in `{Manager (1), Owner (2), SuperAdmin (3), Cashier (6)}` (calling `SessionContext.ClearSession()` on rejection of `Roles 4, 5, 7`), and invoke it post-`AuthenticateAsync` before forced password rotation and on idle unlock.
15. **`src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/{PosMainForm,PosManagerShellForm,PosOwnerShellForm}.{vb,Designer.vb,resx}`** & **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/PosShellHelper.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Forms/PosShellHelper.vb)** (`Modify`/`Create`, `10` files)
    *   *Type / Scope:* Role-Routed Desktop Shells (`1280×720`, `216px` sidebar, `1048px` host, `1016px` usable width, `28px` status strip) & Shared Shell Helper.
    *   *Proposed Changes:* Route `Cashier` -> `PosMainForm`, `Manager` / `SuperAdmin` -> `PosManagerShellForm`, and `Owner` -> strictly read-only `PosOwnerShellForm` (`TransactionHistoryControl`, `CreditManagementControl`, `DailySummaryControl`; zero checkout/write actions); expose `PosIdleLockOutcome`, `PosShellExitReason`, and shared idle-lock/navigation helpers in `PosShellHelper.vb`; display `TerminalId` and live user/role badges; bind `WinFormsIdleMonitor` and `ConnectionHealthMonitor`; retain active and `1`-slot held carts across same-user idle unlock; keep session locked when `Roles 4, 5, 7` fail `LoginForm.EnforcePosRoleGate()`; and close the prior shell, discard carts/modals, and cancel/dispose reload `CancellationTokenSource`s on Sign Out, exit, or different-user/role unlock.
16. **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Program.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Program.vb)**, **[`src/VISTA.PointOfSale/VISTA.PointOfSale/PosServices.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/PosServices.vb)** & **[`src/VISTA.PointOfSale/VISTA.PointOfSale/Preview/PreviewHarness.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Preview/PreviewHarness.vb)** (`Modify`/`Create`, `3` files)
    *   *Type / Scope:* Composition Root, Service Bundle Container & `#If DEBUG --preview-batch` Harness.
    *   *Proposed Changes:* Wire stores (`PosShiftAndPaymentIntentStore` + `PreviewShiftStore`), `MySqlPosTransactionRunner`, all `10` services, `AuthenticationService`, and `WinFormsReceiptPrinter` into `PosServices`; extract `#If DEBUG` preview doubles into `Preview/PreviewHarness.vb` supplying deterministic sample data for all `25` distinct UI targets (`27` target definitions / `40` PNGs, including `14` modal dialogs) in [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) without MariaDB dependencies.
17. **`src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/SalesCartControl.{vb,Designer.vb,resx}`** (`Create`, `3` files)
    *   *Type / Scope:* Primary 3-Pane Counter Checkout Workspace (`1016px` usable width).
    *   *Proposed Changes:*
        *   Implement `328px | 10px | 100% (416px) | 10px | 252px` panes (`dgvCatalog` and `dgvCart` using `AutoSizeColumnsMode.Fill` with DPI-scaled fixed `CriticalData` columns and `Fill` descriptive columns, consolidating duplicate `ProductId` scans, 2-row cart action bar, dynamic VAT label, `F2`/`F12` scan shortcuts) delegating all reads/writes to `CheckoutService`, `CreditManagementService`, and `VatSettingsService`.
        *   Prevent zero-stock and above-available-stock additions in `dgvCatalog`, barcode scans, and `+ Qty`; implement `1`-slot in-memory Hold/Recall using `CheckoutService.GetCatalogItemsByIdsAsync`, `VatSettingsService.GetCurrentAsync`, and `CreditManagementService.GetAccountByIdAsync` to drop inactive/deleted/zero-stock SKUs, flag over-stock lines, recompute VAT on `DefaultVatTreatment` or VAT-regime changes, refresh `_selectedCustomer`, display the notice banner, and resynchronize tender controls.
        *   Send `ExpectedUnitPrice`, `ExpectedIsVatRegistered`, `ExpectedVatAmount`, and `ExpectedGrandTotal` on checkout; handle `ConcurrencyConflictException` by refreshing live catalog/VAT state for re-confirmation; clear active cart immediately on commit and invoke `_printer.Print(BirCompliantReceiptBodyComposer.Compose(CheckoutResult.Receipt, CheckoutResult.Transaction))` without opening `ReceiptPreviewDialog` automatically (showing a non-fatal printer error dialog offering `ReceiptPreviewDialog(CheckoutResult.Receipt.Id)` / `TransactionHistoryControl` recovery on print failure).
18. **`src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/TransactionHistoryControl.{vb,Designer.vb,resx}`** (`Create`, `3` files)
    *   *Type / Scope:* Keyset-Paged History, Tamper Verification, Return & Void Workspace.
    *   *Proposed Changes:* Delegate reads/actions to `CheckoutService` (`GetTransactionsPageAsync`, `GetTransactionDetailAsync`), `ReceiptIntegrityService`, `SalesReturnService`, and `VoidTransactionService`; cancel/dispose `CancellationTokenSource` on reload/unload; render filter bar, `100`-row `Load More`, `AutoSizeColumnsMode.Fill` hybrid grid (`§6.2`), and modal triggers (`Void...` hidden for `Cashier`).
19. **`src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/CreditManagementControl.{vb,Designer.vb,resx}`** (`Create`, `3` files)
    *   *Type / Scope:* *Utang* Account & Overdue Dashboard.
    *   *Proposed Changes:* Delegate to `CreditManagementService` with `CancellationTokenSource` disposal; implement `3` KPI cards, status/search filters (`Overdue >= 30d`), `AutoSizeColumnsMode.Fill` hybrid grid (`§6.2` status badge precedence), and modal triggers with `ConcurrencyConflictForm` recovery.
20. **`src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/DailySummaryControl.{vb,Designer.vb,resx}`** (`Create`, `3` files)
    *   *Type / Scope:* Manila Shift & Period Summary Workspace.
    *   *Proposed Changes:* Delegate to `DailySummaryService` with `CancellationTokenSource` disposal; implement `Daily`/`Weekly`/`Monthly` Manila selectors, `4` KPI cards (`Net Sales` showing `NetSales`, `Transactions`, `Avg Ticket`, `Returns`), and side-by-side `50% / 50%` `dgvBreakdown` and `dgvTopProducts` hybrid `Fill` grids (`§6.2`).
21. **`src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/VatSettingsControl.{vb,Designer.vb,resx}`** (`Create`, `3` files)
    *   *Type / Scope:* Manager/SuperAdmin BIR VAT Configuration Panel.
    *   *Proposed Changes:* Delegate to `VatSettingsService` with `CancellationTokenSource` disposal; render centered `680px` settings card with live TIN pattern validation, open-period error display, and `ConcurrencyConflictForm` recovery on stale `RowVersion`.
22. **Modal WinForms Dialogs (`Create`, `24` files across `8` `.vb`/`.Designer.vb`/`.resx` triads; `<= 960×640`):**
    *   `src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CreditCustomerPickerDialog.{vb,Designer.vb,resx}` (`CreditManagementService`)
    *   `src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CartDiscountDialog.{vb,Designer.vb,resx}`
    *   `src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/ReceiptPreviewDialog.{vb,Designer.vb,resx}` (`ReceiptIntegrityService.PrepareReceiptPreviewAsync`, tamper alert banner + disabled Print when `Not Integrity.IsValid`, `WinFormsReceiptPrinter`)
    *   `src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/SalesReturnDialog.{vb,Designer.vb,resx}` (`CheckoutService.GetTransactionDetailAsync`, `SalesReturnService`, `ManagerOverrideDialog` for `Cashier`)
    *   `src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/VoidTransactionDialog.{vb,Designer.vb,resx}` (`VoidTransactionService`)
    *   `src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CreditAccountEditorDialog.{vb,Designer.vb,resx}` (`CreditManagementService`)
    *   `src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/RecordCreditPaymentDialog.{vb,Designer.vb,resx}` (`CreditManagementService`)
    *   `src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CreditAccountHistoryDialog.{vb,Designer.vb,resx}` (`CreditManagementService` payment & credit-sale tabs)

#### C. Offline Unit Tests (Module Phase 2B)

23. **[`src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Calculators/PosCalculatorAndPayloadTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Calculators/PosCalculatorAndPayloadTests.vb)** (`Create`)
    *   *Type / Scope:* Pure Calculator & Payload Unit Suite (`>= 90%` branch coverage).
    *   *Proposed Changes:*
        *   `PosVatAndDiscountCalculator`: zero-discount and zero-`SubTotal` short-circuits, proportional `ToEven` proration, remainder absorption, backward clamping residual redistribution, more-than-two-decimal discount `ArgumentException`, VAT-registered vs. non-VAT `EffectiveTreatment` 3-bucket sums, multi-step partial return rounding/capping (`Exempt`/`ZeroRated`/`Vatable`), and `BuildRestockPlan` skip-offset plus capacity-overflow `InvalidOperationException`.
        *   `CanonicalReceiptPayloadBuilder` & `BirCompliantReceiptBodyComposer`: `"yyyy-MM-ddTHH:mm:ss.ffffffZ"`, `"0.0000"` scale, JSON numeric IDs/Qty, null/blank `BusinessTIN` `""` serialization, `ProductId` sort, SHA-256 invariance, `"0.##"` `Output VAT ({rate%}):` colon placement, omitted `TIN:` on blank non-VAT receipts, `InvalidOperationException` on VAT-registered blank `TIN`, `"*** VOIDED ***"` banner, and non-snapshotted `Percentage Tax` omission.
        *   `PosDateNormalization`: `EnsureUtc` non-UTC rejection, Manila day/Monday–Sunday week/month cutoffs, and deterministic `GetManila30DaysAgoStartUtc(manilaToday)` verification.
24. **[`src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Services/PosServiceTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Services/PosServiceTests.vb)** & **[`src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/AssemblyInfo.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/AssemblyInfo.vb)** (`Create`/`Modify`)
    *   *Type / Scope:* Offline Service Test Suite via Store Doubles (`>= 85%` statement coverage).
    *   *Proposed Changes:*
        *   **Assembly Serialization & Session Collection:** Declare `<Assembly: CollectionBehavior(DisableTestParallelization:=True)>` and `PosTestCollectionOrderer` inside `AssemblyInfo.vb`, and local `<CollectionDefinition("SessionContext")>` inside `PosServiceTests.vb` with `SessionContext.ClearSession()` cleanup in `Dispose`; test `SessionWriteGuard` denials (`Owner`, `Roles 4, 5, 7`, `Cashier` on void/VAT).
        *   **`CheckoutService`:** Tender validations (including Cash `> 2`-decimal `ArgumentException`), duplicate `ProductId`, insufficient stock, `ExpectedUnitPrice` / `ExpectedIsVatRegistered` / `ExpectedVatAmount` / `ExpectedGrandTotal` `ConcurrencyConflictException`, `CartDiscountAmount > liveSubtotal`, `GrandTotal = 0D` `Credit` denial, blocked/non-zero *utang* denial, blank `BusinessName` / VAT-registered blank `TIN` / `VatRate <= 0D` rejections, `0`-row stock batch `ConcurrencyConflictException`, `RetentionExpiresAt = utcNow.AddYears(10)`, `GrossProfit`, Jan 1 `ReceiptSequenceHead` rollover, and monotonic non-regressing `FiscalYear` (`Math.Max(seqHead.FiscalYear, manilaYear)`) via mocked sequence store.
        *   **`CreditManagementService` & `ReceiptIntegrityService`:** `Credit` settlement, overpayment, and `Phone`/`Address` length rejections, `UpdateAccountAsync`/`SoftDeleteAccountAsync` `IsDeleted = 1` and non-zero balance denials, `countAsPayment` `LastTransactionDate` rules, `ConcurrencyConflictException`, and `MissingIntegrityRecord` / `PayloadMismatch` / `HashMismatch` `TamperAuditInsertDto` verification.
        *   **`SalesReturnService`, `VoidTransactionService`, `DailySummaryService` & `VatSettingsService`:** Invalid return args, post-batch `IsActiveAuthorizerAsync` checks, return/sale-date period & VAT-return denials, `RowVersion`-before-`IsVoided` check, unlocked `GetTransactionByIdAsync` pre-read, `RecordDate = origTx.TransactionDate`, prior-return & partial-credit denials, zero-count `AverageTicket = 0.00D`, `PeriodLabel`, `NetSales`, `PaymentBreakdown` sort, 14-digit branch TINs, `(0,1)` rates & name/address bounds, blank non-VAT `BusinessTIN` -> `Nothing`, `EffectiveFrom = utcNow`, and closed current Manila period denial.

#### D. Live MariaDB CUJ Tests, Visual Previews & Doc Parity (Phase 3)

25. **[`src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Database/PosCujTests.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Database/PosCujTests.vb)** (`Create`, `[Trait("Category", "CUJ")]`, `<Collection("SessionContext")>`)
    *   *Type / Scope:* Live `vista_test` End-to-End & Multi-Terminal CUJ Suite (serialized with `PosDbContractTests.vb` via `<Assembly: CollectionBehavior(DisableTestParallelization:=True)>`).
    *   *Proposed Changes:*
        *   **CUJ & Security Coverage:** Complementing `PosDbContractTests.vb` (`vista_schema_ddl.md` `Detailed Implementation Plan Item 9`), run `LoginForm.EnforcePosRoleGate()` headless role-gate denials post-`AuthenticateAsync` (`Roles 4, 5, 7`), `Owner` read-only `SessionWriteGuard` denials, `AuthenticationService.VerifyManagerOverrideAsync` elevation DB checks, multi-terminal `CheckoutService` concurrency, *utang* block/settle/overdue lifecycle, database tamper mutation (via `Pos_SalesTransactionLines` update or pre-tampered `INSERT`) + autocommit `Acc_TamperAuditLog`, multi-step partial `SalesReturnService` + `VoidTransactionAsync` with `Acc_RevenueRecords` / `Inv_StockBatches` reconciliation (asserting sequential OR progression rather than hardcoded `OR-2026-0001`, since `PosDbContractTests` commits `200` ORs first), SQL `DailySummaryService` `GROUP BY` / `LIMIT 5` / void exclusion checks, `VatSettingsService` persistence, and live `2027` forward sequence rollover verified on `PosReceiptAndVatStore` inside an explicit rolled-back transaction (`mysqlTx.Rollback()` in `Finally`).
        *   **Safe Cleanup & Exemptions:** Use `VISTA_TEST_CONN_POS` for module workflows and `VISTA_TEST_CONN_ADMIN` only for fixture setup, restoring mutable baseline tables (`Pos_VatConfiguration`, `Sys_UserAccounts`, `Pos_CreditAccounts` `1..3`, `Inv_Products` `1, 11, 12`, `Acc_FinancialPeriods`), setting synthetic `Inv_SaleCogs`-referenced `Inv_StockBatches` rows to `QuantityRemaining = 0` (`UPDATE`, never `DELETE`), and deleting un-receipted/unreferenced synthetic child rows—explicitly exempting `Pos_ReceiptSequence`, `Pos_TransactionSequences`, trigger-immutable `Pos_OfficialReceipts` / `Pos_ReceiptIntegrity` / `Acc_TamperAuditLog`, and FK-restricted receipted `Pos_SalesTransactions` / `Pos_CreditAccounts` rows whenever committed receipts remain (relying on `VISTA.PointOfSale.Tests` running last in `scripts/test_all.ps1 -IncludeCuj`).
26. **[`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1)** (`Modify`)
    *   *Type / Scope:* Automated WinForms Batch Visual Capture & `Strict` Audit (`40` `VISTA.PointOfSale` captures under `artifacts/ui-previews/`).
    *   *Proposed Changes:* Configure `VISTA.PointOfSale` (`AuditProfile = 'Strict'`) for `9` desktop screens (`1280×720` and `1920×1080`), `LoginForm` (`idle`/`rotation`/`error`), `13` natural-size modals, and `4` `empty`/`error` states via [`PreviewHarness.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Preview/PreviewHarness.vb).
27. **[`docs/designs/vista_pos.md`](vista_pos.md)** (`Modify`)
    *   *Type / Scope:* Living Specification Status Sync.
    *   *Proposed Changes:* Synchronize `vista_pos.md` (`Status: Implemented`) with Phase 3 composite UI, cashier shifts, Xendit `Pos_PaymentIntents`, and `QuestPDF` reports.
28. **[`docs/designs/vista_4app_architecture.md`](vista_4app_architecture.md)** (`Modify`)
    *   *Type / Scope:* System Hub Table Sync.
    *   *Proposed Changes:* Update Document `5` status in `## Overview` from `Draft` to `Implemented` upon Phase 3 completion.
29. **[`docs/designs/SITEMAP.md`](SITEMAP.md)** & **[`docs/README.md`](../README.md)** (`Modify`, `2` files)
    *   *Type / Scope:* Documentation Index & Test Metrics Parity.
    *   *Proposed Changes:* Synchronize Document `5` summary in `SITEMAP.md` and update [`docs/README.md`](../README.md) active indices and verified `VISTA.PointOfSale` test metrics upon Phase 3 completion.

---

### Verification Plan

*   **Module Phase 2B — Parity, Build & Offline Coverage Acceptance Gates:**
    *   Run [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1) (must exit `0`, confirming `35`-file `Shared/` SHA-256 identity, Hub §1 compiler flags, zero cross-solution `<ProjectReference>` links, and NuGet package constraints: no `MySql.EntityFrameworkCore`/`MediatR`, and `QuestPDF 2026.5.0` across all 4 executables).
    *   Run [`scripts/build_all.ps1`](../../scripts/build_all.ps1) (must exit `0`, confirming zero-warning `Release` compilation of `VISTA.PointOfSale.slnx`).
    *   Run `dotnet test src/VISTA.PointOfSale/VISTA.PointOfSale.slnx --filter "Category!=CUJ" --collect:"XPlat Code Coverage"`: must pass `100%` with zero skipped assertions while meeting Cobertura `>= 90%` branch coverage on `Calculators/` and `>= 85%` statement coverage on `Services/`; run unmodified [`scripts/test_all.ps1`](../../scripts/test_all.ps1) across all four `.slnx` solutions (executing Phase 1 `Shared/` tests on every module plus implemented Phase 2 module suites).
*   **Phase 3 — Live MariaDB CUJ & Visual Verification Gates:**
    *   With [`db/my.vista.cnf`](../../db/my.vista.cnf) applied (`vista_schema_ddl.md` §7), run unmodified `scripts/test_all.ps1 -IncludeCuj` (`scripts/provision_db.ps1 -Database vista_test -Recreate` followed by sequential execution ending on `VISTA.PointOfSale`): must exit `0` with zero skipped assertions across `PosDbContractTests` and `PosCujTests`.
    *   Run [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) across all `40` `VISTA.PointOfSale` `Strict` targets: must exit `0` with `0` violations in `artifacts/ui-previews/audit-report.json` and pass Layer-2 Blind Visual Critic review.
*   **Workspace & Documentation Parity Gate:**
    *   Confirm [`SITEMAP.md`](SITEMAP.md), [`docs/README.md`](../README.md), [`vista_4app_architecture.md`](vista_4app_architecture.md), and [`docs/designs/vista_pos.md`](vista_pos.md) match implemented status and test metrics, verify [`GEMINI.md`](../../GEMINI.md) and [`AGENTS.md`](../../AGENTS.md) (each `<= 24,000` bytes) remain the only root markdown files, and confirm a clean working tree (`git status --short`).

---

*Drafted with EGM*

--------------------------------------------------------------------------------

## Proposal Reconciliation Addendum (Groups 5–8)

Delivered by [`vista_proposal_reconciliation.md`](vista_proposal_reconciliation.md) and supersedes earlier wording in this document:

*   **Tax settings:** `Pos_VatConfiguration` now has two writers, `VISTA.PointOfSale` (`VatSettingsService`) and `VISTA.Accounting` (`AccountingVatSettingsService`), both enforcing open-period `LOCK IN SHARE MODE`, `RowVersion` concurrency, and `VAT_CONFIG_UPDATED` logging.
*   **`SalesCartControl`:** `150ms` debounced live catalog search on an isolated `_searchCts` (post-`Await` guards check `IsDisposed`, `Disposing`, and `IsHandleCreated`; the debounce timer is disposed in `CancelPendingRefresh`), double-click quantity editing through `CartQuantityPromptDialog`, and categorized `%` / `₱` discounts (`CartDiscountDialog`; `%` to `₱` conversion uses `MidpointRounding.ToEven`; the category resets to `"Manual"` when the cart empties).
*   **Discount category:** `CheckoutRequest.DiscountCategory` and `HeldCartSnapshot.CartDiscountCategory` flow through Hold/Recall and `PaymentIntentService` `CartSnapshotJson`; `POS_CHECKOUT` logs the category only when `CartDiscountAmount > 0`.
*   **`DailySummaryControl`:** two tabs; `"Period Reference Numbers"` shows `DailySummaryReferenceRowDto` rows from `IPosCatalogAndSalesStore.GetPeriodReferencesAsync` (`RecentReferences` on `PosSummaryReportDto`).
*   **Audit logging:** `POS_CHECKOUT`, `POS_RETURN`, `POS_VOID` via `InsertActivityLogAsync` in-transaction; `LOGOUT` from the pre-shell snapshot in `Program.vb`.

## Wave 2 POS Hardening Addendum (2026-12-15)

*   **Customer SOA Return Credit Lines & Printable Documents:** [`PosCreditStore.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Repositories/PosCreditStore.vb) (`GetCreditReturnsByAccountAsync`) and [`PosPdfReportExporter.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Exporting/PosPdfReportExporter.vb) (`GenerateCustomerSoaPdf`) include returned credit-sale offsets in customer Statements of Account, alongside [`GenerateSalesReturnSlipPdf`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Exporting/PosPdfReportExporter.vb) (wired in [`SalesReturnDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/SalesReturnDialog.vb) and [`TransactionHistoryControl.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/TransactionHistoryControl.vb)) and [`GenerateCreditPaymentReceiptPdf`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Exporting/PosPdfReportExporter.vb) (wired in [`RecordCreditPaymentDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/RecordCreditPaymentDialog.vb) and [`CreditAccountHistoryDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CreditAccountHistoryDialog.vb)).
*   **FIFO Overdue Parity & Discount Override:** [`CreditManagementService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/CreditManagementService.vb) and [`CreditManagementControl.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Controls/CreditManagementControl.vb) unify `OverdueCount` with FIFO overdue invoice IDs and support the `"Overdue"` filter preset. [`CartDiscountDialog.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Dialogs/CartDiscountDialog.vb), [`CheckoutService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/CheckoutService.vb), and [`PaymentIntentService.vb`](../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/PaymentIntentService.vb) enforce `Manager`/`SuperAdmin` override (`DiscountAuthorizedBy`) when a `Cashier` applies `> 20%` cart discount (`113` unit + `10` CUJ tests passing).
