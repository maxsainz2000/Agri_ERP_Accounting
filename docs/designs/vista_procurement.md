# VISTA Procurement Application & Domain Specification (`VISTA.Procurement`)

*   **Author:** Max Sainz
*   **Status:** Implemented
*   **Date:** 2026-12-09

--------------------------------------------------------------------------------

## Overview

This specification (**Document 3 of 7** in the `docs/designs/` suite) defines **`VISTA.Procurement`** ([`src/VISTA.Procurement/VISTA.Procurement.slnx`](../../src/VISTA.Procurement/VISTA.Procurement.slnx)), the standalone `.NET 10` Visual Basic .NET Windows Forms executable for supplier, purchasing, intake, accounts payable, and replenishment workflows in the four-application VISTA agricultural retail ERP suite. Together with **the Hub** ([`vista_4app_architecture.md`](vista_4app_architecture.md), Document 1), the centralized schema specification ([`vista_schema_ddl.md`](vista_schema_ddl.md), Document 2), sibling module specifications (`vista_inventory.md`, `vista_pos.md`, `vista_accounting.md`, Documents 4–6), and the desktop design system specification ([`vista_design_system.md`](vista_design_system.md), Document 7), it establishes target contracts for `VISTA.Procurement`.

`VISTA.Procurement.exe` compiles with zero cross-solution `<ProjectReference>` links, zero shared custom DLLs, zero Entity Framework Core packages, zero MediatR handlers, and zero inter-process communication. It connects directly to centralized XAMPP MariaDB (`vista_central`) via **`MySqlConnector 2.6.2`** under the least-privilege account **`vista_pur`** and coordinates across departments through `IsolationLevel.ReadCommitted` ACID transactions and read-only views.

Inside the `51`-table schema (extending [`db/01_schema.sql`](../../db/01_schema.sql) with [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql)–[`db/09_cross_module_hardening.sql`](../../db/09_cross_module_hardening.sql)), `VISTA.Procurement` owns the **`15` `Pur_*` tables** (`Pur_Vendors`, `Pur_VendorProducts`, `Pur_PurchaseOrders`, `Pur_PurchaseOrderLines`, `Pur_GoodsReceipts`, `Pur_GoodsReceiptLines`, `Pur_AccountsPayable`, `Pur_AccountsPayablePayments`, `Pur_OrderSequences`, `Pur_ReorderConfigs`, `Pur_ReorderSuggestions`, `Pur_PriceChangeAlerts`, `Pur_RestockRequests`, `Pur_VendorReturns`, `Pur_VendorReturnLines`), logs `PO_SUBMITTED`/`PO_RECEIVED`/`PO_CANCELLED`/`VENDOR_RETURN_POSTED`/`RESTOCK_REQUEST_RESOLVED` and auth events to `Sys_ActivityLogs`, uses standardized `"Supplier"`/`"Receiving"` UI terminology with `F5` refresh, debounced search, supplier filter, typed programmatic PO sorting, and single-PO PDF export ([`vista_proposal_reconciliation.md`](vista_proposal_reconciliation.md)), and posts balanced double-entry GL entries (`JE-PUR-YYYY`) across four core workflows:

1.  **Vendor Directory & Catalog Management:** Maintains active/soft-deleted supplier profiles (`Pur_Vendors`, incl. TIN and `PaymentTermsDays`), vendor-product cost mappings (`Pur_VendorProducts`), virtual active-key uniqueness (`ActiveName`, `(ActiveVendorId, ActiveProductId)`), and explicit reactivation while blocking vendor deletion whenever non-deleted open purchase orders (`IsDeleted = 0 AND Status IN (1, 2, 3, 4)`) or unpaid accounts payable (`IsPaid = 0`) exist.
2.  **Purchase Order Lifecycle & Sequence Allocation:** Manages distinct-product purchase order lines through the 6-state `PurchaseOrderStatus` workflow (`Draft = 1` -> `Submitted = 2` -> `Received = 3` -> `Verified = 4` -> `Closed = 5`, plus `Cancelled = 6`), normalizing calendar dates to `Asia/Manila` (`UTC+8`), confining edits and deletions to `Draft`, allowing `Verified -> Closed` independent of Net-30 AP payment status, and allocating `PO-YYYY-NNNN` / `GR-YYYY-NNNN` / `RTV-YYYY-NNNN` identifiers via `Pur_OrderSequences ... FOR UPDATE`.
3.  **VAT-Aware Atomic Goods Intake, 20% Ex-VAT Markup, Intake GL & Supplier Returns (RTV):** Executes single-receipt dock intake inside one canonical lock-ordered transaction—locking `Pur_Vendors` (`RowLockMode.Share`) for `PaymentTermsDays`, accepting `SupplierInvoiceNumber`/`SupplierDeliveryReceiptNumber` and per-line `SupplierLotNumber`, checking fiscal periods (`Acc_FinancialPeriods`) and filed BIR VAT returns (`Acc_VatReturns`), computing Input VAT via `Shared/Finance/VatCalculator.ExtractVatInclusive` from transactional `Pos_VatConfiguration`, evaluating `PurchasePriceCalculator` 20% ex-VAT retail auto-markup, inserting `Inv_StockBatches` (`InitialGlCost`/`RemainingGlCost`, `SupplierLotNumber`) / `Inv_StockMovements` / `Inv_ProductPriceHistory`, generating `1` AP obligation per PO (`InvoiceNumber` preferring `SupplierInvoiceNumber` else `GR-*`, `DueDate = receivedUtc.AddDays(PaymentTermsDays)`), posting balanced GL entries (`Dr 1200 Inventory`, `Dr 1150 Input VAT` if VAT / `Cr 2010 Accounts Payable`), updating active `Pur_VendorProducts` costs atomically, and emitting unit-cost variance alerts (`Pur_PriceChangeAlerts`). `VendorReturnService.PostVendorReturnAsync` posts `RTV-YYYY-NNNN` supplier returns with FIFO batch deduction and `Dr 2010|1010|1020 / Cr 1200|1150` (`±5030`) GL entries.
4.  **Accounts Payable, Aging, Reorder Replenishment, Notifications, PDFs & `5`-Tab Composite UI:** Tracks supplier invoices, Cash/BankTransfer settlements (`Pur_AccountsPayablePayments`, locked against open `Acc_FinancialPeriods`, posting `Dr 2010 / Cr 1010|1020`), and `0–30 / 31–60 / 61–90 / 90+` AP Aging (deducting `ApCredit` RTVs); drives demand-driven replenishment from `v_CurrentStock`, 30-day net POS sales, `SafetyStock`, on-order qty, near-expiry exclusion, and `Pur_RestockRequests`; surfaces auto-refreshing `NotificationBellControl` alerts (`ProcurementNotificationQueryService`) and `QuestPDF` A4 previews (`ProcurementPdfReportExporter` via [`VistaA4ReportTemplate.vb`](../../shared-primitives/Exporting/VistaA4ReportTemplate.vb)); and consolidates navigation into `5` top-level tabs (`Dashboard`, `Purchase Orders`, `Receiving`, `Accounts Payable`, `Suppliers & Reorder` hosting [`SuppliersAndReorderCompositeControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/SuppliersAndReorderCompositeControl.vb)) with `"Export / Tools"` overflow inside `1280×720` shells alongside `10` modal dialogs (`Dialogs/`).

---

## The Problem

The legacy WPF purchasing module (`MerchSys.Purchasing` inside the external `MerchSys.App` monolith outside this repository) could not operate standalone or safely across multi-terminal MariaDB deployments due to eight defects documented in the external legacy migration audit (`merchsys_purchasing_audit_report.md` / external visual audit `appendix_03_purchasing.md` §5.1, §6):

1.  **Split MediatR Intake Transactions & `Acc_ExpenseRecords` Pollution:** Legacy `GoodsReceivingService.ReceiveGoodsAsync` committed `Pur_GoodsReceipts` and `Pur_AccountsPayable` before dispatching `GoodsReceivedEvent` and `GoodsReceivedWithVatEvent` in memory, risking orphaned AP liabilities without `Inv_StockBatches` stock while accounting handlers wrote duplicate gross and ex-VAT `'Purchase'` rows into `Acc_ExpenseRecords`.
2.  **EF Core 10 VB.NET Runtime Failures & Model Drift:** Mixing `MySql.EntityFrameworkCore` and `MySqlConnector` broke VB.NET EF Core `ToListAsync()` materialization (returning empty lists in legacy `VendorService`, `PurchaseOrderService`, `AccountsPayableService`, and `PriceChangeService`), crashed `SaveDraft` on unignored `RowVersion` properties in `Pur_PurchaseOrderLines`, failed model construction on `GoodsReceiptLine.VatClassification`, truncated `Pur_PurchaseOrders.TotalAmount` to 2 decimals against `DECIMAL(18,4)`, and conflicted with `ON DELETE RESTRICT` foreign keys.
3.  **Same-Microsecond Collision-Prone `TIMESTAMP(6)` Concurrency & Partial-Index Crashes:** Legacy mutable tables used `TIMESTAMP(6)` `RowVersion` columns (producing false `ConcurrencyConflictException` errors within identical-microsecond ticks under `UseAffectedRows=True`), `Pur_OrderSequences` relied on `IsolationLevel.Serializable` retry loops, and `Pur_VendorProducts` declared a filtered EF index (`HasFilter("IsDeleted = 0")`) that MariaDB ignored, causing `Error 1062` whenever a soft-deleted catalog item was re-added.
4.  **Gross Retail Auto-Markup & Hardcoded VAT Rates:** Legacy intake compared gross `RetailPrice < grossUnitCost` and multiplied gross cost by `1.2D`, understating ex-VAT margins on `Vatable` SKUs under VAT-registered stores, while legacy `GoodsReceiptVatCalculator` hardcoded `/ 1.12D` instead of reading `Pos_VatConfiguration (Id = 1)` transactionally.
5.  **Missing Fiscal Period, Filed-VAT & Cross-App Lock Ordering Guards:** Legacy intake skipped checks for closed `Acc_FinancialPeriods` months and filed `Acc_VatReturns` (`2550M` Monthly / `2550Q` Quarterly VAT returns), and locked `Inv_Products` in caller-supplied line order, creating AB-BA deadlocks under concurrent receiving.
6.  **Timezone Drift in Delivery & Overdue Cutoffs:** Legacy `PurchaseOrderService.SubmitAsync` and `AccountsPayableService` evaluated local OS dates and UTC midnight rather than `Asia/Manila` (`UTC+8`) boundaries.
7.  **Monolith Role & Privilege Drift:** Legacy 3-role `UserRole` lacked `ProcurementClerk`, lacked a dedicated read-only `ProcurementOwnerShellForm` for `Owner`, and allowed `Force Overwrite` conflict resolution that could overwrite concurrent edits.
8.  **WPF `1280x720` Crowding & Column Clipping:** External visual captures documented horizontal truncation on `"Purchase Orders"` (`"Purchase Or"`), `Order Number` (`"PO-2026-00"`), `Order Date` mid-timestamp (`11/27/2026 00:0`), `"Expected Delivery"` (`"Expected Delive"`), `Phone`, `Email`, and long vendor names caused by embedded slide-in drawers squeezing grids at `1280x720`.

---

## Goals

*   **Standalone Zero-DLL Solution (`src/VISTA.Procurement/`):** Build isolated `.NET 10` VB.NET WinForms and test projects adhering to the compiler strictness flags, package whitelist (`MySqlConnector 2.6.2`, `Konscious.Security.Cryptography.Argon2 1.3.0`, `QuestPDF 2026.5.0`), and `35` canonical `Shared/` primitives governed by [`vista_4app_architecture.md`](vista_4app_architecture.md) §1 and §7.
*   **4 Store Interfaces & 8 Application Services:** Replace EF Core and MediatR with parameterized `MySqlConnector 2.6.2` SQL stores behind `IVendorCatalogStore`, `IPurchaseOrderIntakeStore`, `IReorderStore`, `IVendorReturnStore`, and `IPurchasingTransactionRunner` (`IsolationLevel.ReadCommitted` + `DeadlockRetryHelper`), mapping columns via `Shared/Data/MySqlReaderExtensions` (`GetUtcDateTime`/`GetNullableUtcDateTime`) and monotonic `BIGINT UNSIGNED` `RowVersion` checks.
*   **Deterministic Atomic Intake & Ex-VAT Costing:** Enforce canonical lock/check order in `GoodsReceivingService.ReceiveGoodsAsync`, 1-to-1 persisted `Pur_PurchaseOrderLines` matching, direct `VatCalculator.ExtractVatInclusive` tax decomposition, `PurchasePriceCalculator` 20% ex-VAT retail markup, atomic active-only `Pur_VendorProducts` cost upsert, `Pur_PriceChangeAlerts` variance alerts, `1` AP entry per PO, and zero `Acc_ExpenseRecords` writes.
*   **PO Lifecycle, Active-Key Soft Delete & Explicit Restore:** Restrict PO lines to one distinct `ProductId` per order, confine edits and draft deletion to `Draft`, allow `CloseAsync` on `Verified` POs independent of AP settlement (Net-30 terms), guard `VendorService.DeleteAsync` against non-deleted open POs or unpaid AP, and preserve soft-delete audit history with explicit manager restore flows.
*   **4-Role Entry & Role-Routed Shells (`vista_pur` Containment):** Route `ProcurementClerk (4)` -> `ProcurementMainForm`, `Manager (1)` & `SuperAdmin (3)` -> `ProcurementManagerShellForm`, and `Owner (2)` -> `ProcurementOwnerShellForm` (strictly read-only; `Roles 5–7` [`InventoryClerk = 5`, `Cashier = 6`, `Accountant = 7`] blocked at login before password rotation), enforcing DB-backed `Sys_Permissions`/`Sys_RolePermissions` (`PermissionCodes.PUR_*`) and `SessionWriteGuard` so `ProcurementClerk` is restricted from vendor/catalog CRUD, draft deletion, PO verify/close, AP disbursement recording, reorder acceptance/dismissal/config editing, and price-alert acknowledgement, and `Owner` is blocked from all writes.
*   **Overflow-Free `1280x720` UI & Phased Verification:** Replace legacy slide-in drawers with `10` modal dialogs (`Dialogs/`) so all `7` `ProcurementMainForm`-hosted controls fit within `<= 990px` at `1280x720` (`100%` DPI baseline) without horizontal scrollbars, meeting offline calculator branch coverage (`>= 90%`), offline service statement coverage (`>= 85%`), and live `vista_test` Critical User Journey (`CUJ`) gates.

---

## Non-Goals

*   **EF Core, MediatR, Shared DLLs, or IPC:** No `MySql.EntityFrameworkCore`, `MediatR`, `VISTA.Core` assembly, or cross-executable IPC.
*   **Modifying Frozen `shared-primitives/`:** `VISTA.Procurement` implementation consumes the `35` canonical `Shared/` files verbatim ([`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1)) with no edits to [`vista_4app_architecture.md`](vista_4app_architecture.md).
*   **Accounting Expense/Sales Ledger Writes:** `VISTA.Procurement` holds zero privileges on `Acc_ExpenseRecords`, `Inv_SaleCogs`, `Pos_Sales*`, or `Acc_RevenueRecords` (GL writes are strictly limited to balanced `JE-PUR-YYYY` intake `Dr 1200/1150 / Cr 2010` and AP settlement `Dr 2010 / Cr 1010|1020` entries in `Acc_JournalEntries`/`Acc_JournalEntryLines`).
*   **Partial Multi-Receipt Receiving, `Submitted` Edits, Draft Restoration, or All-Zero Receipts:** `PurchaseOrderStatus` spans `Draft = 1` through `Closed = 5` plus `Cancelled = 6`, and `Pur_AccountsPayable` enforces `1` AP row per PO (`UNIQUE KEY (PurchaseOrderId)`). Once `Status >= Submitted`, PO headers and lines are immutable; `Submitted` POs receive once (`Submitted -> Received`) with at least one line `> 0` and positive unit costs, recording short or over-deliveries via `HasDiscrepancy = 1` and mandatory `DiscrepancyNotes` (backorders open a new PO), or may be cancelled via `CancelSubmittedAsync` (`Submitted -> Cancelled` with reason when no goods receipts exist). Discarded unsubmitted `Draft` POs do not expose a restore workflow.
*   **`ManagerOverrideDialog` or `Owner` Writes:** `VISTA.Procurement` uses no in-session manager override prompt (`Owner (2)` signs into read-only `ProcurementOwnerShellForm` with zero write actions; all mutations blocked by `SessionWriteGuard`).
*   **Dark Theme, Gallery/Debug Views, or Startup DDL:** No Dark palette, no `DesignGalleryView`/`DebugMenuView`, and no client DDL execution (`SchemaVersionVerifier` checks `__SchemaMigrations` read-only before `LoginForm`).

---

## Critical User Journeys (CUJs)

### CUJ 1: PO Creation, Submission & `RowVersion` Concurrency Recovery

*   **Given:** `VISTA.Procurement.exe` passes `SchemaVersionVerifier.VerifyAsync` against `vista_central` (`vista_pur`), and `p_clerk` (`UserRole.ProcurementClerk`) signs in via `LoginForm` (completing mandatory password rotation if `LastPasswordChangeAt IS NULL`). Active vendor `AgriChem Supplies` (`Id = 1`, `DefaultLeadTimeDays = 5`) and active catalog item `FERT-001` (`LastUnitCost = ₱1,050.0000`) exist. Simultaneously, `manager` opens the same draft PO in a second session (`RowVersion = 1`).
*   **When:**
    1. `p_clerk` creates a draft PO in `PurchaseOrderListControl` via `PurchaseOrderEditorDialog` selecting `AgriChem Supplies`, delivery date `5` Manila calendar days ahead, and `10` bags of `FERT-001` at `₱1,050.0000`, then saves the draft.
    2. `manager` updates `Notes` and saves (`RowVersion` advances `1 -> 2`).
    3. `p_clerk` edits the expected delivery date on stale `RowVersion = 1`, clicks `Save Draft`, selects `Refresh Record` in `ConcurrencyConflictForm`, and clicks `Submit PO`.
*   **Then:**
    1. Creating the draft passes `SessionWriteGuard` for `{ProcurementClerk, Manager, SuperAdmin}`, validates distinct `ProductId` lines and sorted active vendor/product locks (`LOCK IN SHARE MODE`), locks `Pur_OrderSequences` (`'PO-2026'`) `FOR UPDATE`, allocates `PO-2026-0001` (`4`-digit zero-padded), normalizes `ExpectedDeliveryDate` to Manila midnight UTC, inserts `Pur_PurchaseOrders` (`Status = 1`, `TotalAmount = 10500.0000`, `RowVersion = 1`) and `Pur_PurchaseOrderLines` (`LineTotal = 10500.0000`), and commits.
    2. When `p_clerk` saves stale `RowVersion = 1`, zero rows match the `RowVersion` predicate under `UseAffectedRows=True`; the store transaction rolls back and throws `ConcurrencyConflictException`. `ConcurrencyConflictForm` presents `Refresh Record` or `Cancel Edit`, never overwriting `manager`'s edits.
    3. After refreshing (`RowVersion = 2`), `SubmitAsync` validates active vendor/products, non-empty positive lines, non-null `ExpectedDeliveryDate`, and normalized `ExpectedDeliveryDate >= todayManilaStartUtc`, advancing `Status = 2` (`Submitted`, `RowVersion = 3`) and blocking subsequent `UpdateDraftAsync` or `DeleteDraftAsync` calls.

### CUJ 2: VAT-Aware Goods Intake, 20% Ex-VAT Markup, Discrepancy & Price Alert

*   **Given:** `Pos_VatConfiguration (Id = 1)` has `IsVatRegistered = True` (`VatRate = 0.1200`). `Acc_FinancialPeriods` has `'2026-11'` open (`IsClosed = 0`) and `Acc_VatReturns` has zero `Filed` (`2`) or `Amended` (`3`) monthly/quarterly returns covering November 2026. `FERT-001` (`Id = 1`, `DefaultVatTreatment = Vatable`, `HasExpiry = False`) has `RetailPrice = ₱1,100.0000`; `SEED-001` (`Id = 11`, `Hybrid Rice RC222`, `DefaultVatTreatment = Exempt`, `HasExpiry = True`) has seeded `RetailPrice = ₱1,950.0000`. Submitted PO `PO-2026-0002` orders `10` bags of `FERT-001` at gross unit cost `₱1,050.0000` and `10` kg of `SEED-001` at `₱1,000.0000` (`Status = 2`, `RowVersion = 2`). A soft-deleted (`IsDeleted = 1`) historical `Pur_VendorProducts` row exists for `(VendorId = 1, ProductId = 1)`.
*   **When:** `p_clerk` opens `GoodsReceivingControl`, selects `PO-2026-0002`, enters `FERT-001` (`QtyReceived = 10`, gross billed `UnitCost = ₱1,120.0000`, `VatClassification = Vatable`) and `SEED-001` (`QtyReceived = 8`, `UnitCost = ₱1,000.0000`, `VatClassification = Exempt`, `ExpiryDate = 2027-06-30`, `DiscrepancyNotes = "2 kg torn sacks rejected at dock"`), and confirms receipt while a second session concurrently tries to receive the same PO.
*   **Then:**
    1. `GoodsReceivingService.ReceiveGoodsAsync` enforces `SessionWriteGuard`, validates at least one positive received quantity, non-negative quantities, positive unit costs (`>= 0.01D`), and acquires checks/locks in canonical order inside one `ReadCommitted` transaction:
        *   `Acc_FinancialPeriods` (`LOCK IN SHARE MODE`, confirming period row exists and `IsClosed = 0`).
        *   `Acc_VatReturns` check confirming zero `FilingStatus >= 2` monthly (`0`) or quarterly (`1`) filings cover the Manila receipt date.
        *   `Pur_PurchaseOrders` (`FOR UPDATE`, verifying **`RowVersion` first** -> `ConcurrencyConflictException`, then `Status = 2`), reading `Pur_Vendors.Name` separately and loading persisted `Pur_PurchaseOrderLines` to verify 1-to-1 line matching and authoritative `QuantityOrdered` / agreed `poLine.UnitCost` alongside `DiscrepancyNotes`.
        *   `Inv_Products` locked ascending by `ProductId` (`1`, `11`) `FOR UPDATE`, followed by `HasExpiry` validation (`SEED-001` `ExpiryDate` normalized to Manila midnight UTC `2027-06-29 16:00:00`).
        *   `Pur_OrderSequences` (`'GR-2026'`, `FOR UPDATE`) allocating `GR-2026-0001`.
    2. It inserts `Pur_GoodsReceipts` (`ReceivedBy = 'p_clerk'`) and `Pur_GoodsReceiptLines`, calling `Shared/Finance/VatCalculator.ExtractVatInclusive` on `Vatable` `FERT-001` (`11,200.00` gross -> `VatableSales = 10000.0000`, `VatAmount = 1200.0000`, ex-VAT batch cost `1000.0000`) while setting `VatableSales = 0.0000` and `VatAmount = 0.0000` on `Exempt` `SEED-001` (`HasDiscrepancy = 1`).
    3. Using `Inv_Products.DefaultVatTreatment` (`Vatable`) and transactional `Pos_VatConfiguration (Id = 1)`, `PurchasePriceCalculator` evaluates `Math.Round(1100.0000 / 1.1200, 4, ToEven) = 982.1429 < 1000.0000`, updates `FERT-001` `RetailPrice = 1344.0000` (`RowVersion + 1`), and logs `Inv_ProductPriceHistory` (`ChangedBy = 'p_clerk'`, `AuthorizedBy = NULL`, `Reason = "Auto-markup on GR-2026-0001"`). `SEED-001` (`1950.0000 >= 1000.0000`) keeps `RetailPrice = 1950.0000`.
    4. It inserts `Inv_StockBatches` (`SourcePurchaseOrderId = @poId`, `SourceApp = 'VISTA.Procurement'`), `Inv_StockMovements` (`'Receipt'`, `+10` and `+8`), `Pur_AccountsPayable` (`InvoiceNumber = 'GR-2026-0001'`, `TotalAmount = 19200.0000`, `Balance = 19200.0000`, `DueDate = ReceivedDate + 30d`), runs sorted atomic active-only `Pur_VendorProducts` upsert (inserting a fresh active row for `(1, 1)` with `Notes = NULL` without reactivating soft-deleted history), inserts `Pur_PriceChangeAlerts` for `FERT-001` (`ChangePercent = 6.6667`, `ChangeDirection = 'Increase'`, `VendorName = 'AgriChem Supplies'`), advances PO `Status = 3` (`Received`), and writes zero rows to `Acc_ExpenseRecords`.
    5. The concurrent second intake session fails with `ConcurrencyConflictException`, leaving `1` `Pur_GoodsReceipts` and `1` `Pur_AccountsPayable` row.

### CUJ 3: PO Verification/Closure, AP Settlement, Vendor Soft-Delete Guards & Role Isolation

*   **Given:** Open AP entry `GR-2026-0001` (`Balance = ₱19,200.0000`, `DueDate` earlier than `todayManilaStartUtc`, `IsPaid = 0`) linked to `Received` PO `PO-2026-0002` (`Status = 3`, `VendorId = 1`). Retired vendor `"Old Mill"` has zero non-deleted open POs or unpaid AP entries.
*   **When:**
    1. `owner` (`UserRole.Owner`) signs into `ProcurementOwnerShellForm` and attempts a write service call; `inv_clerk` (`InventoryClerk`) attempts to sign into `VISTA.Procurement.exe`; `p_clerk` attempts to record an AP payment, verify/close a PO, or delete a vendor.
    2. `manager` signs into `ProcurementManagerShellForm`, executes `VerifyAsync` (`3 -> 4`) and `CloseAsync` (`4 -> 5`) on `PO-2026-0002` before paying AP, then records `₱10,000.00` followed by `₱9,200.00` via `RecordPaymentDialog`.
    3. `manager` attempts to delete Vendor `1` while unpaid AP exists, then soft-deletes `"Old Mill"`, adds a new vendor named `"Old Mill"`, and explicitly restores another soft-deleted vendor/catalog row.
*   **Then:**
    1. `Owner` opens read-only `ProcurementOwnerShellForm` (zero write buttons; `SessionWriteGuard` throws `UnauthorizedWriteException` on direct mutations); `LoginForm` blocks `Roles 5–7` before any password-rotation prompt; `p_clerk`'s restricted buttons and grid action columns remain hidden or disabled, and `SessionWriteGuard` / `AssertHasPermission` throws `UnauthorizedWriteException` on direct unauthorized calls.
    2. `PurchaseOrderService.VerifyAsync` and `CloseAsync` complete independently of `Pur_AccountsPayable.IsPaid` (preserving Net-30 workflows); `RecordPaymentAsync` validates `amount > 0D` and `amount <= Balance`, updating `AmountPaid`, `Balance`, `IsPaid = 1`, and `RowVersion`.
    3. `VendorService.DeleteAsync` locks `Pur_Vendors ... FOR UPDATE` and rejects deletion of Vendor `1` until all vendor POs reach `Closed (5)` and all AP entries are paid (`IsPaid = 1`). Soft-deleting `"Old Mill"` clears `ActiveName` (`NULL`), permitting a new active `"Old Mill"` record with zero `Error 1062` conflicts, while `RestoreVendorAsync` and `RestoreCatalogEntryAsync` reactivate rows only when no active duplicate holds that key.

### CUJ 4: Reorder Engine Generation, PO Conversion & `1280x720` UI Verification

*   **Given:** `FERT-001` has active `Pur_ReorderConfigs` (`MinimumThreshold = 20`, `DefaultOrderQuantity = 50`, `LeadTimeDays = 5`, `IsSeasonalItem = True`, `SeasonalMultiplier = 1.5000`, `ReorderPoint = 30`). `v_CurrentStock` reports `CurrentQuantity = 18` (`Int64`). `FERT-002` previously had a dismissed suggestion (`CurrentStock = 8`) while `v_CurrentStock` still reports `8`. Product `FERT-003` has `Pur_ReorderConfigs.IsActive = 0`. Catalog entries with `LastUnitCost = 0.0000` exist alongside valid positive-cost vendor entries.
*   **When:** `p_clerk` clicks `Generate Suggestions` in `ReorderSuggestionsControl`; `manager` switches to the `Suggestions` tab, clicks `Accept` on `FERT-001`, and [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) captures all `VISTA.Procurement` screens across `1280x720` (`100%` DPI baseline) and `1920x1080`.
*   **Then:**
    1. `ReorderService.GenerateSuggestionsAsync` executes under `IReorderStore.ExecuteUnderReorderLockAsync` (`CommitAsync()` completing before `RELEASE_LOCK`), excludes `IsActive = 0` (`FERT-003`) without falling back to `v_CurrentStock.MinimumThreshold`, filters active catalog options to `LastUnitCost > 0D`, applies vendor-selection precedence (configured `PreferredVendorId` if valid, else lowest `LastUnitCost` then lowest `VendorId`), triggers for `FERT-001` (`CurrentQuantity <= ReorderPoint`, emitting `'Pending'`, `SuggestedQuantity = 50`, `IsSeasonalAdjusted = 1`), and suppresses `FERT-002` because stock has not dropped strictly below `8`.
    2. Clicking `Accept` (`Manager`/`SuperAdmin` only) transitions the `'Pending'` suggestion to `'Accepted'` (`RowsAffected = 1`, else `InvalidOperationException`), locks the active vendor (`LOCK IN SHARE MODE`) and active catalog entry (`GetActiveCatalogEntryAsync`, `LastUnitCost > 0D`), computes `leadDays`, and creates a `PO-YYYY-NNNN` draft PO (`ExpectedDeliveryDate = TodayManila().AddDays(leadDays)` normalized to Manila midnight UTC, `50` bags of `FERT-001` at `LastUnitCost`).
    3. [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) exits `0` at `1280x720` (`100%` DPI baseline) and `1920x1080` across `LoginForm`, `ProcurementMainForm`, `ProcurementManagerShellForm`, `ProcurementOwnerShellForm`, and all `7` hosted `UserControl`s, with zero horizontal scrollbars and zero clipped headers.

--------------------------------------------------------------------------------

## Technical Plan (Architecture)

### 1. Standalone Solution Topology & Startup Lifecycle

`VISTA.Procurement` lives under `src/VISTA.Procurement/` with zero cross-solution `<ProjectReference>` links or shared custom DLLs.

```text
src/VISTA.Procurement/
├── VISTA.Procurement.slnx
├── VISTA.Procurement/
│   ├── VISTA.Procurement.vbproj         (WinExe, net10.0-windows, OptionStrict On, TreatWarningsAsErrors)
│   ├── Program.vb                       (Composition root, #If DEBUG --preview-batch, SchemaVersionVerifier)
│   ├── Preview/                         (PreviewHarness.vb — #If DEBUG batch capture & sample doubles)
│   ├── ProcurementServices.vb           (Service container injected into role shells)
│   ├── appsettings.Example.json         (Template; live appsettings.json gitignored)
│   ├── Shared/                          (35 byte-identical .vb copies from shared-primitives/)
│   ├── Domain/                          (Enums, Models, DTOs, ProcurementDateNormalization)
│   ├── Calculators/                     (PurchasePriceCalculator, ReorderCalculator, VendorReturnCalculator)
│   ├── Exporting/                       (ProcurementPdfReportExporter)
│   ├── Repositories/                    (ProcurementStoreInterfaces, MySqlPurchasingTransactionRunner,
│   │                                     VendorCatalogStore, PurchaseOrderIntakeStore, ReorderStore, VendorReturnStore)
│   ├── Services/                        (ProcurementAccessGuard, VendorService, VendorProductService,
│   │                                     PurchaseOrderService, GoodsReceivingService, AccountsPayableService,
│   │                                     ReorderService, VendorReturnService, ProcurementNotificationQueryService)
│   ├── Forms/                           (LoginForm, SessionTimeoutWarningForm, ConcurrencyConflictForm,
│   │                                     ProcurementShellHelper, ProcurementMainForm,
│   │                                     ProcurementManagerShellForm, ProcurementOwnerShellForm)
│   ├── Controls/                        (8 operational UserControls incl. SuppliersAndReorderCompositeControl + GDI+ SpendBarChartControl)
│   └── Dialogs/                         (PurchaseOrderEditorDialog, VendorEditorDialog, AddCatalogProductDialog,
│                                         RecordPaymentDialog, ReorderConfigEditDialog, PriceChangeAlertsDialog,
│                                         CancelPurchaseOrderDialog, ReorderToPoDialog, VendorReturnDialog,
│                                         VendorReturnHistoryDialog)
└── VISTA.Procurement.Tests/
    ├── VISTA.Procurement.Tests.vbproj   (net10.0-windows, UseWindowsForms=true, xunit 2.9.3, coverlet 6.0.4)
    ├── AssemblyInfo.vb                  (DisableTestParallelization:=True for SessionContext isolation)
    ├── Shared/                          (9 baseline Shared primitive test files)
    ├── Calculators/                     (Pure unit tests: >= 90% branch coverage; incl. VendorReturnCalculatorTests)
    ├── Controls/                        (ProcurementUiLayoutTests.vb — SpendBarChartControl & composite layout)
    ├── Exporting/                       (ProcurementPdfReportExporterTests.vb)
    ├── Services/                        (ProcurementServiceTests, VendorReturnServiceTests, ProcurementNotificationQueryServiceTests)
    ├── Wave2ProcurementLotTests.vb      (Wave 2 lot/invoice/DR & RTV tests)
    └── Database/                        (ProcurementDbContractTests & ProcurementCujTests: Trait Category=CUJ)
```

*   **Hub Inheritance & Module Deltas:** Compiler flags, NuGet dependencies (`MySqlConnector 2.6.2`, `Konscious.Security.Cryptography.Argon2 1.3.0`, `QuestPDF 2026.5.0`), default SDK compilation of the `35` canonical `shared-primitives/` files, `DeadlockRetryHelper`, `Argon2id`, and `UiThemePalette` follow [`vista_4app_architecture.md`](vista_4app_architecture.md) §1, §5, and §7 and [`vista_design_system.md`](vista_design_system.md). `VISTA.Procurement` adds only its `appsettings.Example.json` deltas (`Uid=vista_pur`, `VistaApp:AppName="VISTA.Procurement"`, `SslMode=Preferred` locally or `SslMode=Required` on LAN).
*   **Startup, Auth & Preview Flow (`Program.vb`):**
    1.  Parse `#If DEBUG` `--preview-batch=<manifest.json>` **before** `Application.SetHighDpiMode`, configuring `HighDpiMode.DpiUnaware` for deterministic `96 DPI` batch capture via [`PreviewHarness.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Preview/PreviewHarness.vb) and [`VistaLayoutAuditor`](../../shared-primitives/UI/VistaLayoutAuditor.vb) (`AuditProfile.Strict`) across `11` screens (`1280×720` and `1920×1080`), `LoginForm` (`idle`, `rotation`, `error`), `12` modal dialogs (`<= 960×640`), and `4` `empty`/`error` `VistaStateOverlay` states (`41` captures total).
    2.  Otherwise configure `HighDpiMode.PerMonitorV2`, WinForms visual styles, and `UiThemePalette.BodyFont`, execute synchronous `SchemaVersionVerifier.VerifyAsync(...).GetAwaiter().GetResult()` (`AppMinRequiredScript = "09_cross_module_hardening.sql"`, `MinRequiredMigrationCount = 9`, exiting `2` on `Error 1146` [`ER_NO_SUCH_TABLE`] or version skew before login), present `LoginForm`, verify `SessionContext.CurrentRole` is in `{Manager, Owner, SuperAdmin, ProcurementClerk}` **immediately after `AuthenticationService.AuthenticateAsync` and before forced first-login password rotation (`LastPasswordChangeAt IS NULL`)**—calling `SessionContext.ClearSession()` and denying `Roles 5–7`—then route to `ProcurementMainForm` (`ProcurementClerk`), `ProcurementManagerShellForm` (`Manager`, `SuperAdmin`), or strictly read-only `ProcurementOwnerShellForm` (`Owner`), bound to `WinFormsIdleMonitor` (`20m` / `60s`) and `ConnectionHealthMonitor` (`15s`).
    3.  On idle-unlock re-authentication inside `LoginForm`, re-run the same `{Manager, Owner, SuperAdmin, ProcurementClerk}` role gate (clearing `SessionContext` and denying disallowed roles before unlocking); when authorized under a different `(Username, UserRole)`, `Program.vb` cleanly closes the prior shell and launches the shell form matching the newly authenticated role, discarding unsaved drafts.

---

### 2. Domain Enums, Entity Models & Module DTOs (`Namespace VISTA.Procurement.Domain`)

Shared enums (`UserRole`, `VatTreatment`, `MovementType`) and `VatDecomposition` reside in `Global.VISTA.Shared.*` ([`vista_4app_architecture.md`](vista_4app_architecture.md) §7). All `RowVersion` properties use `ULong` (`BIGINT UNSIGNED`).

#### 2.1 Module Enums & Helper Enums (`PurchaseOrderStatus`, `VatReturnPeriodType`, `RowLockMode`, `AccountsPayableFilter`)

```vb
Public Enum PurchaseOrderStatus
    Draft = 1
    Submitted = 2
    Received = 3
    Verified = 4
    Closed = 5
    Cancelled = 6
End Enum

Public Enum VatReturnPeriodType
    Monthly = 0
    Quarterly = 1
End Enum

Public Enum RowLockMode
    None = 0
    Share = 1
    ForUpdate = 2
End Enum

Public Enum AccountsPayableFilter
    All = 0
    Outstanding = 1
    Overdue = 2
    Paid = 3
End Enum
```

*(Note: `Acc_FinancialPeriods.PeriodType` remains `VARCHAR(64)` `'Monthly'`, whereas `Acc_VatReturns.PeriodType` is `INT NOT NULL` [`0 = Monthly`, `1 = Quarterly`] per [`vista_schema_ddl.md`](vista_schema_ddl.md) §2.4.)*

#### 2.2 Table-Mapped Entities & `RowVersion` Alignment (`Pur_*` `15` Tables)

Exact schema definitions live in [`vista_schema_ddl.md`](vista_schema_ddl.md) §2.1 & §2.6 (`DECIMAL(18,4)` maps to `Decimal`; quantities map to `Integer`; `RowVersion` sits on the `8` mutable `Pur_*` tables):

| Model Class | MariaDB Table | Concurrency Token | Module Mapping Deltas & Joined Projections |
| :--- | :--- | :--- | :--- |
| **`Vendor`** | `Pur_Vendors` | `RowVersion As ULong` | Schema columns + `DefaultLeadTimeDays As Integer`, `TaxIdNumber As String`, `PaymentTermsDays As Integer`, Soft-delete & Audit cols |
| **`VendorProduct`** | `Pur_VendorProducts` | `RowVersion As ULong` | `VendorId`, `ProductId`, `Sku As String` *(joined via `LEFT JOIN Inv_Products`)*, `ProductName`, `LastUnitCost As Decimal`, `Notes`, Soft-delete & Audit |
| **`PurchaseOrder`** | `Pur_PurchaseOrders` | `RowVersion As ULong` | Header columns + `VendorName` *(joined)*, `Status As PurchaseOrderStatus`, `ExpectedDeliveryDate As DateTime?`, `CancelledBy`, `CancelledAt`, `CancellationReason`, `Lines As List(Of PurchaseOrderLine)` |
| **`PurchaseOrderLine`** | `Pur_PurchaseOrderLines` | **None** | Line columns + joined `LEFT JOIN Inv_Products` projections (`DefaultVatTreatment As VatTreatment`, `HasExpiry As Boolean`) for `GoodsReceivingControl` |
| **`GoodsReceipt`** | `Pur_GoodsReceipts` | **None** | Receipt header + `SupplierInvoiceNumber`, `SupplierDeliveryReceiptNumber`, `Lines As List(Of GoodsReceiptLine)` |
| **`GoodsReceiptLine`** | `Pur_GoodsReceiptLines` | **None** | Line receipt columns (`VatClassification As VatTreatment`, `VatableSales`, `VatAmount`, `ExpiryDate As DateTime?`, `SupplierLotNumber As String`) |
| **`AccountsPayableEntry`** | `Pur_AccountsPayable` | `RowVersion As ULong` | Payable columns + `CreditApplied As Decimal`, `OrderNumber` *(joined)*, `VendorName` *(joined)* |
| **`AccountsPayablePayment`** | `Pur_AccountsPayablePayments` | **None** | `Id`, `AccountsPayableId`, `PaymentMethod As PaymentMethod`, `AmountPaid As Decimal`, `ReferenceNumber As String`, `PaymentDateUtc As DateTime`, `CreatedBy`, `CreatedAt` |
| **`PriceChangeAlert`** | `Pur_PriceChangeAlerts` | **None** | Variance alert columns (`ChangeDirection`: `"Increase"` / `"Decrease"`, unsigned `ChangePercent`) |
| **`ReorderConfig`** | `Pur_ReorderConfigs` | `RowVersion As ULong` | Threshold columns + `PreferredVendorName` *(joined)*, `SafetyStock As Integer`. Unconfigured `LEFT JOIN` projections set `Id = 0`, `RowVersion = 0UL`, `MinimumThreshold = p.MinimumThreshold`, `SafetyStock = 0`, `DefaultOrderQuantity = 0`, `LeadTimeDays = 0`, `IsSeasonalItem = False`, `SeasonalMultiplier = 1.0000D`, `IsActive = True`. |
| **`ReorderSuggestion`** | `Pur_ReorderSuggestions` | **None** | Suggestion columns (`Status`: `"Pending"`, `"Accepted"`, `"Dismissed"`) |
| **`RestockRequest`** | `Pur_RestockRequests` | `RowVersion As ULong` | Wave 1 request (`ProductId`, `ProductName`, `RequestedQuantity`, `CurrentStockSnapshot`, `AvgDailySalesSnapshot`, `EstimatedDaysToStockout`, `Urgency`, `Reason`, `Status`, `ConvertedToPOId`, `RequestedBy`, `RequestedAt`, `ReviewedBy`, `ReviewedAt`, `ReviewNotes`, `DisplayCode`) |
| **`VendorReturn`** | `Pur_VendorReturns` | `RowVersion As ULong` | Wave 1 RTV header (`ReturnNumber`, `GoodsReceiptId`, `PurchaseOrderId`, `OrderNumber` *(joined)*, `ReceiptNumber` *(joined)*, `VendorId`, `VendorName` *(joined)*, `ReturnDate`, `Reason`, `Notes`, `SettlementMode`, `SupplierCreditMemoRef`, `TotalGrossAmount`, `TotalExVatAmount`, `TotalVatAmount`, `AuthorizedBy`, `CreatedBy`, `CreatedAt`, `ModifiedBy`, `ModifiedAt`, `Lines`) |
| **`VendorReturnLine`** | `Pur_VendorReturnLines` | **None** | Wave 1 RTV line (`VendorReturnId`, `GoodsReceiptLineId`, `StockBatchId`, `ProductId`, `ProductName`, `QuantityReturned`, `GrossUnitCost`, `ExVatUnitCost`, `VatClassification`, `GrossLineTotal`, `VatableSalesReversal`, `VatAmountReversal`, `GlInventoryCostReversal`, `CreatedBy`, `CreatedAt`) |
| **`OrderSequence`** | `Pur_OrderSequences` | `RowVersion As ULong` | `SeqKey As String` (`"PO-2026"`, `"GR-2026"`, `"RTV-2026"`), `NextValue As Integer` + Audit |

#### 2.3 Module DTOs, Helper Requests & Calculation Value Types

*   **Vendor, Catalog & PO Requests:**
    *   `SaveVendorRequest`: `Name As String`, `ContactPerson As String`, `Phone As String`, `Email As String`, `Address As String`, `DefaultLeadTimeDays As Integer`, `TaxIdNumber As String`, `PaymentTermsDays As Integer`, `Notes As String`.
    *   `CreatePOLineDto`: `ProductId As Integer`, `ProductName As String`, `QuantityOrdered As Integer`, `UnitCost As Decimal`.
    *   `SavePurchaseOrderRequest`: `PurchaseOrderId As Integer?`, `VendorId As Integer`, `ExpectedDeliveryDate As DateTime?`, `Notes As String`, `ExpectedRowVersion As ULong?`, `Lines As IReadOnlyList(Of CreatePOLineDto)`.
    *   `ReceiveGoodsLineDto`: `PurchaseOrderLineId As Integer`, `QuantityReceived As Integer`, `UnitCost As Decimal`, `ExpiryDate As DateTime?`, `DiscrepancyNotes As String`, `VatClassification As VatTreatment`, `SupplierLotNumber As String` *(omits caller-supplied `ProductId`, `ProductName`, and `QuantityOrdered`; loaded authoritatively from `Pur_PurchaseOrderLines`)*.
*   **Store Intake & AP Aging Records:**
    *   `CatalogIntakeUpsertItem`: `ProductId As Integer`, `ProductName As String`, `LastUnitCost As Decimal`.
    *   `StockBatchInsertDto`, `StockMovementInsertDto`, and `ProductPriceHistoryInsertDto`: typed write parameters mapping 1:1 to `Inv_StockBatches` (adding `InitialGlCost As Decimal`, `RemainingGlCost As Decimal`, and `SupplierLotNumber As String`), `Inv_StockMovements`, and `Inv_ProductPriceHistory` columns in [`vista_schema_ddl.md`](vista_schema_ddl.md) §2.2 (with `SourceApp = "VISTA.Procurement"`, UTC timestamps, `CreatedBy` / `ChangedBy = CurrentUsername`, and `AuthorizedBy = Nothing`).
    *   `ApAgingRowDto` & `ApAgingSummaryDto`: as-of AP aging projections (`0–30`, `31–60`, `61–90`, `90+` Manila calendar day buckets from `InvoiceDate`, net of `ApCredit` RTVs).
*   **Reorder, Pricing, RTV & Dashboard Projections:**
    *   `SaveReorderConfigRequest`: `ConfigId As Integer?`, `ProductId As Integer`, `ProductName As String`, `PreferredVendorId As Integer?`, `MinimumThreshold As Integer`, `SafetyStock As Integer`, `DefaultOrderQuantity As Integer`, `LeadTimeDays As Integer`, `IsSeasonalItem As Boolean`, `SeasonalMultiplier As Decimal`, `IsActive As Boolean`.
    *   `ReorderCalculationBreakdownDto`, `ConvertReorderToPoLineDto`, `ConvertReorderToPoRequest`, `LiveReorderAlertSummaryDto`, and `VendorReturnSettlementModes` / `ReturnableReceiptLineDto` / `PostVendorReturnLineDto` / `PostVendorReturnRequest` / `VendorReturnLineCalcResult` (Wave 1 demand-driven reorder, PO consolidation, live bell summary, and RTV DTOs).
    *   `CatalogVendorOptionDto`: `ProductId As Integer`, `VendorId As Integer`, `VendorName As String`, `DefaultLeadTimeDays As Integer`, `LastUnitCost As Decimal`.
    *   `IntakePricingDecision`: `BatchUnitCost As Decimal`, `OldRetailPrice As Decimal`, `NewRetailPrice As Decimal`, `ShouldUpdateRetailPrice As Boolean`.
    *   `ProductLookupDto`: `Id As Integer`, `Sku As String`, `Name As String`, `DefaultVatTreatment As VatTreatment`, `RetailPrice As Decimal`, `HasExpiry As Boolean`, `Unit As String`, `MinimumThreshold As Integer`, `RowVersion As ULong`.
    *   `CurrentStockDto`: `ProductId As Integer`, `ProductName As String`, `MinimumThreshold As Integer`, `CurrentQuantity As Long`, `IsBelowThreshold As Boolean` *(from `v_CurrentStock` `Int64` columns)*.
    *   `VatConfigSnapshot`: `IsVatRegistered As Boolean`, `VatRate As Decimal`, `BusinessName As String`, `BusinessAddress As String`, `BusinessTIN As String`.
    *   `PurchasingDashboardSummaryDto`: `TotalOutstandingAp As Decimal`, `OverdueApAmount As Decimal`, `PendingDeliveriesCount As Integer`, `PendingReordersCount As Integer`, `UnacknowledgedPriceAlertsCount As Integer`, `ActiveVendorsCount As Integer`, `MonthlyTrend As IReadOnlyList(Of MonthlySpendPointDto)`, `TopVendors As IReadOnlyList(Of TopVendorSpendDto)`, `PendingDeliveries As IReadOnlyList(Of PendingDeliveryRowDto)`.
    *   `MonthlySpendPointDto` (`MonthKey As String` [`"yyyy-MM"`], `MonthLabel As String` [`"MMM yyyy"`], `TotalSpend As Decimal`, `OrderCount As Integer`), `TopVendorSpendDto` (`VendorId As Integer`, `VendorName As String`, `OrderCount As Integer`, `TotalSpend As Decimal`), `PendingDeliveryRowDto` (`PurchaseOrderId As Integer`, `OrderNumber As String`, `VendorName As String`, `OrderDate As DateTime`, `ExpectedDeliveryDate As DateTime?`, `Status As PurchaseOrderStatus`, `TotalAmount As Decimal`, `IsOverdue As Boolean`).
*   **Date Normalization Helper (`Domain/ProcurementDateNormalization.vb`):** All database `DATETIME(6)` columns must be read via `MySqlReaderExtensions.GetUtcDateTime` / `GetNullableUtcDateTime` (stamping `DateTimeKind.Utc`). Converts `DateTimeKind.Utc` database timestamps to `Asia/Manila` (`+8h` / `"Singapore Standard Time"` via `ManilaBusinessClock`) before taking `.Date` or formatting `yyyy-MM-dd` in grids, and normalizes `DateTimeKind.Unspecified`/`Local` `DateTimePicker` dates via `ManilaBusinessClock.GetDayBoundsUtc(d.Date).StartUtc` (`16:00:00 UTC` prior day).

---

### 3. Store Interfaces, `MySqlConnector 2.6.2` Data Access & Sequences

*   **Connection, Reader Mapping & Transactions:** Store implementations open connections via `DbConnectionFactory.OpenConnectionAsync()` (`SET time_zone = '+00:00';`, `UseAffectedRows=True`, `DefaultCommandTimeout=10`) and map columns with `Shared/Data/MySqlReaderExtensions` (`GetUtcDateTime`, `GetNullableUtcDateTime`, `GetBooleanSafe`, `GetInt32Safe`, `GetInt64Safe`, `GetUInt64Safe`, `GetDecimalSafe`) ([`vista_4app_architecture.md`](vista_4app_architecture.md) §7). `MySqlPurchasingTransactionRunner` wraps write units of work in `DeadlockRetryHelper` and `IsolationLevel.ReadCommitted` (passing `CancellationToken.None` to `RollbackAsync`; services capture `utcNow` and allocate local collections inside each retry attempt), while `DatabaseConstraintHelper` translates MariaDB `1062` / `1451` / exhausted transient lock errors. Non-transactional reads accept `tx As IPurchasingTransaction = Nothing` and open a short-lived connection internally when `tx Is Nothing`; `IN (...)` helpers short-circuit on empty ID sets.
*   **Store Interfaces (`Repositories/ProcurementStoreInterfaces.vb`):**

```vb
Public Interface IPurchasingTransaction
    Inherits IAsyncDisposable
End Interface

Public Interface IPurchasingTransactionRunner
    Function RunInTransactionAsync(Of T)(
        work As Func(Of IPurchasingTransaction, CancellationToken, Task(Of T)),
        Optional ct As CancellationToken = Nothing) As Task(Of T)
    Function RunInTransactionAsync(
        work As Func(Of IPurchasingTransaction, CancellationToken, Task),
        Optional ct As CancellationToken = Nothing) As Task
End Interface

Public Interface IVendorCatalogStore
    Function GetVendorsAsync(includeDeleted As Boolean, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Vendor))
    Function GetVendorByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Vendor)
    Function HasOpenPurchaseOrdersAsync(tx As IPurchasingTransaction, vendorId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
    Function HasUnpaidPayablesAsync(tx As IPurchasingTransaction, vendorId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
    Function InsertVendorAsync(tx As IPurchasingTransaction, vendor As Vendor, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function UpdateVendorAsync(tx As IPurchasingTransaction, vendor As Vendor, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function SoftDeleteVendorAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function RestoreVendorAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function GetCatalogByVendorAsync(vendorId As Integer, includeDeleted As Boolean, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VendorProduct))
    Function GetCatalogEntryByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct)
    Function GetActiveCatalogEntryAsync(tx As IPurchasingTransaction, vendorId As Integer, productId As Integer, Optional lockMode As RowLockMode = RowLockMode.Share, Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct)
    Function GetActiveProductsLookupAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductLookupDto))
    Function GetActiveProductsByIdsAsync(tx As IPurchasingTransaction, sortedProductIds As IReadOnlyList(Of Integer), Optional lockMode As RowLockMode = RowLockMode.Share, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ProductLookupDto))
    Function InsertCatalogEntryAsync(tx As IPurchasingTransaction, entry As VendorProduct, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function UpdateCatalogEntryAsync(tx As IPurchasingTransaction, id As Integer, lastUnitCost As Decimal, notes As String, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function SoftDeleteCatalogEntryAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function RestoreCatalogEntryAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function UpsertActiveCatalogCostsAsync(tx As IPurchasingTransaction, vendorId As Integer, items As IReadOnlyList(Of CatalogIntakeUpsertItem), user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task
End Interface

Public Interface IPurchaseOrderIntakeStore
    Function AllocateNextSequenceAsync(tx As IPurchasingTransaction, prefix As String, manilaYear As Integer, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of String)
    Function GetPurchaseOrdersAsync(Optional status As PurchaseOrderStatus? = Nothing, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PurchaseOrder))
    Function GetPurchaseOrderByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockForUpdate As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)
    Function InsertPurchaseOrderWithLinesAsync(tx As IPurchasingTransaction, po As PurchaseOrder, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function UpdateDraftPurchaseOrderWithLinesAsync(tx As IPurchasingTransaction, po As PurchaseOrder, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function TransitionPurchaseOrderStatusAsync(tx As IPurchasingTransaction, poId As Integer, expectedStatus As PurchaseOrderStatus, newStatus As PurchaseOrderStatus, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function SoftDeleteDraftPurchaseOrderAsync(tx As IPurchasingTransaction, poId As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function GetVatConfigurationAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot)
    Function IsManilaPeriodOpenAsync(tx As IPurchasingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
    Function GetOpenManilaPeriodIdAsync(tx As IPurchasingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?)
    Function HasFiledVatReturnAsync(tx As IPurchasingTransaction, manilaYear As Integer, manilaMonth As Integer, manilaQuarter As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
    Function InsertGoodsReceiptWithLinesAsync(tx As IPurchasingTransaction, receipt As GoodsReceipt, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function InsertStockBatchesAndMovementsAsync(tx As IPurchasingTransaction, batches As IReadOnlyList(Of StockBatchInsertDto), movements As IReadOnlyList(Of StockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task
    Function UpdateProductRetailPriceAsync(tx As IPurchasingTransaction, productId As Integer, newRetailPrice As Decimal, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function InsertProductPriceHistoryAsync(tx As IPurchasingTransaction, entry As ProductPriceHistoryInsertDto, Optional ct As CancellationToken = Nothing) As Task
    Function InsertPriceChangeAlertsAsync(tx As IPurchasingTransaction, alerts As IReadOnlyList(Of PriceChangeAlert), Optional ct As CancellationToken = Nothing) As Task
    Function GetPriceChangeAlertsAsync(Optional unacknowledgedOnly As Boolean = True, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PriceChangeAlert))
    Function AcknowledgePriceAlertAsync(tx As IPurchasingTransaction, alertId As Integer, acknowledgedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function InsertAccountsPayableAsync(tx As IPurchasingTransaction, entry As AccountsPayableEntry, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function GetAccountsPayableAsync(filterMode As AccountsPayableFilter, manilaTodayStartUtc As DateTime, Optional vendorId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayableEntry))
    Function GetAccountsPayableByIdForUpdateAsync(tx As IPurchasingTransaction, apId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of AccountsPayableEntry)
    Function UpdateAccountsPayableSettlementAsync(tx As IPurchasingTransaction, apId As Integer, newAmountPaid As Decimal, newBalance As Decimal, isPaid As Boolean, notes As String, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function InsertAccountsPayablePaymentAsync(tx As IPurchasingTransaction, payment As AccountsPayablePayment, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function GetAccountsPayablePaymentsAsync(apId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayablePayment))
    Function GetApAgingSnapshotAsync(asOfUtcExclusive As DateTime, Optional vendorId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ApAgingRowDto))
    Function InsertJournalEntryAsync(tx As IPurchasingTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function GetDashboardSummaryAsync(manilaTodayStartUtc As DateTime, sixMonthWindowStartUtc As DateTime, topVendorsLimit As Integer, Optional ct As CancellationToken = Nothing) As Task(Of PurchasingDashboardSummaryDto)
    ' Wave 1 additions on IPurchaseOrderIntakeStore: CancelSubmittedPurchaseOrderAsync, HasGoodsReceiptsForPoAsync, InsertActivityLogAsync
End Interface

Public Interface IReorderStore
    Function ExecuteUnderReorderLockAsync(Of T)(lockName As String, timeoutSeconds As Integer, work As Func(Of CancellationToken, Task(Of T)), Optional ct As CancellationToken = Nothing) As Task(Of T)
    Function GetCurrentStockLevelsAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CurrentStockDto))
    Function GetAllReorderConfigsByProductAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ReorderConfig))
    Function GetConfigurationGridRowsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderConfig))
    Function GetActiveCatalogVendorOptionsAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, IReadOnlyList(Of CatalogVendorOptionDto)))
    Function GetLatestSuggestionsByProductAsync(tx As IPurchasingTransaction, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ReorderSuggestion))
    Function GetOpenConvertedPoIdsAsync(tx As IPurchasingTransaction, poIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlySet(Of Integer))
    Function GetSuggestionsAsync(Optional statusFilter As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderSuggestion))
    Function GetSuggestionByIdForUpdateAsync(tx As IPurchasingTransaction, suggestionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of ReorderSuggestion)
    Function InsertSuggestionsAsync(tx As IPurchasingTransaction, suggestions As IReadOnlyList(Of ReorderSuggestion), Optional ct As CancellationToken = Nothing) As Task
    Function MarkSuggestionAcceptedAsync(tx As IPurchasingTransaction, suggestionId As Integer, convertedPoId As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function MarkSuggestionDismissedAsync(tx As IPurchasingTransaction, suggestionId As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function UpsertReorderConfigAsync(tx As IPurchasingTransaction, config As ReorderConfig, expectedRowVersion As ULong?, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    ' Wave 1 additions on IReorderStore (10 methods): SyncProductMinimumThresholdAsync, GetNetPosSales30DaysAsync,
    ' GetOnOrderQuantitiesByProductAsync, GetExpiringStockByProductAsync, GetRestockRequestsAsync,
    ' GetRestockRequestsByIdsForUpdateAsync, MarkRestockRequestsConvertedAsync, DismissRestockRequestAsync,
    ' GetSuggestionsByIdsForUpdateAsync, MarkSuggestionsAcceptedAsync
End Interface

' Plus IVendorReturnStore (11 methods in Repositories/ProcurementStoreInterfaces.vb, implemented by VendorReturnStore.vb)
```

*   **Optimistic Concurrency & `Pur_OrderSequences` Rollover:**
    *   All `8` mutable `Id`-keyed `Pur_*` entities (`Pur_Vendors`, `Pur_VendorProducts`, `Pur_PurchaseOrders`, `Pur_AccountsPayable`, `Pur_ReorderConfigs`, `Pur_RestockRequests`, `Pur_VendorReturns`, plus `Inv_Products`) increment `RowVersion` guarded by `WHERE Id = @id AND RowVersion = @expectedRowVersion`, rolling back and throwing `ConcurrencyConflictException` on `RowsAffected = 0`.
    *   `AllocateNextSequenceAsync` (`Pur_OrderSequences`, pre-seeded for `2026–2027` in [`db/04_seed.sql`](../../db/04_seed.sql)) acquires `SELECT ... FOR UPDATE` on `SeqKey` inside the caller transaction (`INSERT IGNORE` + re-`SELECT ... FOR UPDATE` only on post-`2027` / `RTV-*` misses), formats a `4`-digit zero-padded identifier (`PO-YYYY-NNNN` / `GR-YYYY-NNNN` / `RTV-YYYY-NNNN`), and updates `NextValue + 1, RowVersion + 1` by `SeqKey` (`RowsAffected = 1`, no redundant `WHERE RowVersion` predicate under `FOR UPDATE`).
*   **Least-Privilege `vista_pur` Table Boundary ([`db/05_grants.sql`](../../db/05_grants.sql) + [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql) + [`db/07_activity_logs.sql`](../../db/07_activity_logs.sql) + [`db/08_procurement_closed_loop.sql`](../../db/08_procurement_closed_loop.sql)):** Per [`vista_schema_ddl.md`](vista_schema_ddl.md) §6, `vista_pur` holds zero privileges on `Acc_ExpenseRecords`, `SELECT, INSERT`-only on `Pur_GoodsReceipts`/`Lines`, `Pur_VendorReturnLines`, `Pur_AccountsPayablePayments`, `Acc_JournalEntries`/`Lines`, and `Inv_StockMovements`/`Inv_ProductPriceHistory`, `INSERT`-only on `Sys_ActivityLogs`, `DELETE` limited to `Pur_PurchaseOrderLines` (`Draft` line replacement), `SELECT, INSERT, UPDATE` on `Pur_VendorReturns` and `Acc_JournalSequences`, `SELECT, UPDATE` on `Pur_RestockRequests`, `Inv_StockAlertConfigs`, and `Inv_StockBatches` (supporting RTV batch deductions), `SELECT` on `Acc_ChartOfAccounts`, `Acc_FinancialPeriods`, `Acc_VatReturns`, `Pos_VatConfiguration`, `Pos_SalesTransactions`, `Pos_SalesTransactionLines`, `Pos_SalesReturns`, and `v_CurrentStock`, and column-scoped credential `UPDATE` on `Sys_UserAccounts`.

---

### 4. Domain Engines & Application Services

#### 4.1 `PurchasePriceCalculator` & `ReorderCalculator` (Pure `Decimal` / Integer Math)

*   **Gross Billed vs. Ex-VAT Costing Convention:** `Pur_PurchaseOrderLines.UnitCost`, `Pur_VendorProducts.LastUnitCost`, `ReceiveGoodsLineDto.UnitCost`, and `Pur_GoodsReceiptLines.UnitCost` store **gross supplier-billed unit costs** (`>= 0.01D`). Per [`vista_4app_architecture.md`](vista_4app_architecture.md) §6.2, `Inv_StockBatches.UnitCost` stores `4`-decimal ex-VAT unit cost when `Pos_VatConfiguration.IsVatRegistered = True AndAlso VatClassification = VatTreatment.Vatable`, and stores gross unit cost otherwise (`MidpointRounding.ToEven`).
*   **`PurchasePriceCalculator`:**
    *   `ComputeBatchUnitCost(grossUnitCost As Decimal, lineVatClassification As VatTreatment, vatConfig As VatConfigSnapshot) As Decimal`: divides by `1D + vatConfig.VatRate` (`4` decimals, `ToEven`) when `vatConfig.IsVatRegistered AndAlso lineVatClassification = VatTreatment.Vatable`; otherwise rounds `grossUnitCost` to `4` decimals `ToEven`.
    *   `EvaluateRetailAutoMarkup(currentRetailPrice As Decimal, batchUnitCost As Decimal, productDefaultVatTreatment As VatTreatment, vatConfig As VatConfigSnapshot) As IntakePricingDecision`:
        *   When `vatConfig.IsVatRegistered AndAlso productDefaultVatTreatment = VatTreatment.Vatable`, computes `exVatRetail = Math.Round(currentRetailPrice / (1D + vatConfig.VatRate), 4, MidpointRounding.ToEven)`, tests `exVatRetail < batchUnitCost`, and computes `NewRetailPrice = Math.Round(batchUnitCost * 1.20D * (1D + vatConfig.VatRate), 2, MidpointRounding.ToEven)` (`>= 0.01D`) when true.
        *   Otherwise tests `currentRetailPrice < batchUnitCost` and computes `Math.Round(batchUnitCost * 1.20D, 2, MidpointRounding.ToEven)` when true.
        *   When `ShouldUpdateRetailPrice = False`, sets `OldRetailPrice = currentRetailPrice` and `NewRetailPrice = currentRetailPrice`.
*   **`ReorderCalculator`:**
    *   `ComputeBaseMinimum(config As ReorderConfig, vCurrentStockMinThreshold As Integer) As Integer`: returns `config.MinimumThreshold` when `config IsNot Nothing`, else `vCurrentStockMinThreshold`.
    *   `ComputeReorderPoint(baseMin As Integer, config As ReorderConfig) As Integer`: returns `CInt(Math.Ceiling(CDec(baseMin) * config.SeasonalMultiplier))` when `config IsNot Nothing AndAlso config.IsSeasonalItem AndAlso config.SeasonalMultiplier > 1.0D`, else `baseMin`.
    *   `ShouldTriggerReorder(currentQty As Long, reorderPoint As Integer) As Boolean`: returns `currentQty <= CLng(reorderPoint)`.
    *   `ComputeSuggestedQuantity(currentQty As Long, reorderPoint As Integer, config As ReorderConfig) As Integer`: returns `config.DefaultOrderQuantity` when `config IsNot Nothing AndAlso config.DefaultOrderQuantity > 0`, else `Math.Max(reorderPoint - CInt(Math.Min(currentQty, Integer.MaxValue)), 1)`.
    *   `ShouldSuppressSuggestion(currentQty As Long, latestSuggestion As ReorderSuggestion, openPoIds As IReadOnlySet(Of Integer)) As Boolean`: returns `True` when `latestSuggestion` is `'Pending'`, `'Accepted'` with an open converted PO (`Status IN (1, 2) AND IsDeleted = 0`), or `'Dismissed'` with `currentQty >= latestSuggestion.CurrentStock`.
    *   Wave 1 demand-driven methods on `ReorderCalculator`: `ComputeEffectiveAvailableStock`, `ComputeDemandDrivenReorderPoint` (incorporating `SafetyStock` + velocity + lead time), `ComputeDemandDrivenSuggestedQuantity`, and `ComputeDemandDrivenBreakdown`.
*   **`VendorReturnCalculator`:** `ComputeLine(...) As VendorReturnLineCalcResult` (pure `Decimal` VAT/ex-VAT/FIFO GL cost reversal math for `Pur_VendorReturns`).

#### 4.2 `GoodsReceivingService` (`ReceiveGoodsAsync` & Price Alerts)

```vb
' Services/GoodsReceivingService.vb — Constructor(txRunner As IPurchasingTransactionRunner, intakeStore As IPurchaseOrderIntakeStore, catalogStore As IVendorCatalogStore)
Public Function GetVatConfigurationAsync(Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot)
Public Function ReceiveGoodsAsync(poId As Integer, expectedPoRowVersion As ULong, lines As IReadOnlyList(Of ReceiveGoodsLineDto), Optional notes As String = Nothing, Optional ct As CancellationToken = Nothing, Optional supplierInvoiceNumber As String = Nothing, Optional supplierDeliveryReceiptNumber As String = Nothing) As Task(Of GoodsReceipt)
Public Function GetPriceChangeAlertsAsync(Optional unacknowledgedOnly As Boolean = True, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PriceChangeAlert))
Public Function AcknowledgePriceAlertAsync(alertId As Integer, Optional ct As CancellationToken = Nothing) As Task
```

```mermaid
sequenceDiagram
    autonumber
    actor User as Clerk / Manager
    participant Svc as GoodsReceivingService
    participant DB as vista_central (ReadCommitted)

    User->>Svc: ReceiveGoodsAsync(poId, expectedPoRv, lines, notes)
    Svc->>Svc: SessionWriteGuard + Validate lines (>0 total, qty>=0, cost>=0.01)
    Svc->>DB: BEGIN TRANSACTION (DeadlockRetryHelper: max 5 attempts)
    Svc->>DB: Read Pos_VatConfiguration (Id=1)
    Svc->>DB: Acc_FinancialPeriods LOCK IN SHARE MODE (Assert row exists & IsClosed=0)
    Svc->>DB: Check Acc_VatReturns (PeriodType 0/1, FilingStatus >= 2 returns 0)
    Svc->>DB: Pur_PurchaseOrders FOR UPDATE (Status=Submitted & Rv) + load lines + Pur_Vendors.Name
    Svc->>Svc: Validate 1-to-1 line IDs & DiscrepancyNotes
    Svc->>DB: GetActiveProductsByIdsAsync (sorted ProductId ASC FOR UPDATE)
    Svc->>Svc: Validate HasExpiry ExpiryDate -> Manila midnight UTC
    Svc->>DB: Allocate GR-YYYY-NNNN from Pur_OrderSequences FOR UPDATE
    Svc->>DB: Insert Pur_GoodsReceipts (ReceivedBy=CurrentUsername) & Pur_GoodsReceiptLines (VatCalculator)
    loop Each line with QuantityReceived > 0
        opt PurchasePriceCalculator triggers 20% auto-markup
            Svc->>DB: Update Inv_Products.RetailPrice (RowVersion+1) & Insert Inv_ProductPriceHistory
        end
    end
    Svc->>DB: Batch Insert Inv_StockBatches, Inv_StockMovements ('Receipt') & Pur_PriceChangeAlerts
    Svc->>DB: Atomic ON DUPLICATE KEY UPDATE active Pur_VendorProducts (sorted ProductId ASC, Notes=NULL on insert)
    Svc->>DB: Insert Pur_AccountsPayable (InvoiceNumber=GR#, TotalAmount=SUM gross, DueDate=+30d)
    Svc->>DB: Update Pur_PurchaseOrders SET Status=Received, RowVersion=RowVersion+1
    Svc->>DB: COMMIT (Zero writes to Acc_ExpenseRecords)
```

*   **Pre-Transaction & Authoritative PO-Line Validation:** Enforces `SessionWriteGuard.AssertCanWrite(ProcurementClerk, Manager, SuperAdmin)` + `AssertHasPermission(PermissionCodes.PUR_GOODS_RECEIVE)`, non-empty `lines`, non-negative `QuantityReceived`, at least one line with `QuantityReceived > 0`, and `UnitCost >= 0.01D`. Inside the transaction, locks **only** `Pur_PurchaseOrders ... FOR UPDATE` (verifying **`RowVersion` first** -> `ConcurrencyConflictException`, then `Status = Submitted`), locks `Pur_Vendors` (`RowLockMode.Share`) via `_catalogStore.GetVendorByIdAsync(po.VendorId, tx, RowLockMode.Share, txCt)` to read `vendor.Name` and `vendor.PaymentTermsDays` (default `30`), loads persisted `Pur_PurchaseOrderLines`, requires 1-to-1 `PurchaseOrderLineId` coverage, treats persisted `ProductId`, `ProductName`, `QuantityOrdered`, and `poLine.UnitCost` as authoritative, and requires non-whitespace `DiscrepancyNotes` whenever `QuantityReceived <> poLine.QuantityOrdered`.
*   **Date Normalization, `HasExpiry` & Fiscal Serialization:** Normalizes `ExpiryDate` inputs via `ProcurementDateNormalization` (Manila midnight UTC `16:00:00 UTC` prior day). Locks distinct `Inv_Products` ascending (`ProductId ASC`) via `IVendorCatalogStore.GetActiveProductsByIdsAsync(..., RowLockMode.ForUpdate)` and requires non-null `ExpiryDate` when `HasExpiry = True AndAlso QuantityReceived > 0` (`HasExpiry = False` stores `NULL` when omitted). Asserts a matching `'Monthly'` `Acc_FinancialPeriods` row exists (`LOCK IN SHARE MODE`, `IsClosed = 0`) and `Acc_VatReturns` holds zero `FilingStatus >= 2` monthly (`0`) or quarterly (`1`) returns for that Manila period. Under `ReadCommitted`, this serialization depends on `VISTA.Accounting`'s `VatReportingService.FileReturnAsync` acquiring `FOR UPDATE` in ascending order across all covering monthly `Acc_FinancialPeriods` rows prior to summing `InputVat`.
*   **VAT, Markup, Catalog Upsert & Billing:** Computes `grossLineTotal` rounded to `2` decimals `ToEven`; when `IsVatRegistered = False`, forces `Pur_GoodsReceiptLines.VatClassification = VatTreatment.Exempt` (`0.0000` `VatableSales`/`VatAmount`); for `IsVatRegistered = True AndAlso VatClassification = Vatable`, stamps `VatableSales` and `VatAmount` via `Shared/Finance/VatCalculator.ExtractVatInclusive` (zeroing both otherwise). Persists `SupplierLotNumber` on both `Pur_GoodsReceiptLines` and `Inv_StockBatches`. Evaluates auto-markup using `Inv_Products.DefaultVatTreatment` regardless of line `VatClassification` overrides, inserting `Inv_ProductPriceHistory` (`ChangedBy = CurrentUsername`, `AuthorizedBy = Nothing`, `Reason = $"Auto-markup on {receiptNumber}"`). Captures prior active `Pur_VendorProducts.LastUnitCost` before running sorted (`ProductId ASC`) atomic `Pur_VendorProducts` `ON DUPLICATE KEY UPDATE` against `(ActiveVendorId, ActiveProductId)`—updating `LastUnitCost = VALUES(LastUnitCost), ProductName = VALUES(ProductName), ModifiedBy = VALUES(CreatedBy), ModifiedAt = VALUES(CreatedAt), RowVersion = RowVersion + 1` (inserting new active rows with `Notes = NULL`, leaving soft-deleted history untouched). Inserts `Pur_PriceChangeAlerts` whenever `grLine.UnitCost <> costBaseline` (where `costBaseline` is the prior active `Pur_VendorProducts.LastUnitCost` when `> 0D`, else `poLine.UnitCost`), storing unsigned `ChangePercent = Math.Round(Math.Abs((grLine.UnitCost - costBaseline) / costBaseline) * 100D, 4, MidpointRounding.ToEven)` alongside `ChangeDirection` (`"Increase"` / `"Decrease"`) and `VendorName`. Stamps `Pur_GoodsReceipts.ReceivedBy = CurrentUsername`, `SupplierInvoiceNumber`, and `SupplierDeliveryReceiptNumber`, and creates `Pur_AccountsPayable` (`InvoiceNumber = If(Not String.IsNullOrWhiteSpace(trimmedSupInv), trimmedSupInv, receiptNumber)`, `InvoiceDate = utcNow`, `DueDate = utcNow.AddDays(paymentTermsDays)`, `TotalAmount = Balance = SUM(grossLineTotal)`, `AmountPaid = 0D`, `IsPaid = False`, `RowVersion = 1`). Zero-received lines write only `Pur_GoodsReceiptLines`.
*   **VAT Config & Price Alerts:** `GetVatConfigurationAsync` reads `Pos_VatConfiguration (Id = 1)` for `GoodsReceivingControl`. `GetPriceChangeAlertsAsync` reads `Pur_PriceChangeAlerts`; `AcknowledgePriceAlertAsync` enforces `Manager` / `SuperAdmin`, updates `IsAcknowledged = 1, AcknowledgedAt = utcNow, ModifiedBy = CurrentUsername, ModifiedAt = utcNow`, and throws `InvalidOperationException` on `RowsAffected = 0` (missing or already acknowledged).

#### 4.3 `PurchaseOrderService` (`6`-State Lifecycle, `Draft` Mutability, Cancellation & Dashboard Summary)

```vb
' Services/PurchaseOrderService.vb — Constructor(txRunner As IPurchasingTransactionRunner, intakeStore As IPurchaseOrderIntakeStore, catalogStore As IVendorCatalogStore)
Public Function GetAllAsync(Optional status As PurchaseOrderStatus? = Nothing, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PurchaseOrder))
Public Function GetByIdAsync(id As Integer, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)
Public Function CreateDraftAsync(request As SavePurchaseOrderRequest, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)
Public Function UpdateDraftAsync(request As SavePurchaseOrderRequest, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)
Public Function SubmitAsync(poId As Integer, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)
Public Function CancelSubmittedAsync(poId As Integer, expectedRowVersion As ULong, reason As String, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)
Public Function DeleteDraftAsync(poId As Integer, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task
Public Function VerifyAsync(poId As Integer, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)
Public Function CloseAsync(poId As Integer, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)
Public Function GetDashboardSummaryAsync(Optional ct As CancellationToken = Nothing) As Task(Of PurchasingDashboardSummaryDto)
```

Every state-mutating method validates `expectedRowVersion` **first** (`WHERE Id = @id AND RowVersion = @expectedRowVersion`, rolling back and throwing `ConcurrencyConflictException` on `RowsAffected = 0` before checking `Status` or `IsDeleted`):

*   `CreateDraftAsync` & `UpdateDraftAsync` (`Clerk` / `Manager` / `SuperAdmin`): Validate non-empty `Lines`, unique `ProductId` per PO, `QuantityOrdered > 0`, and `UnitCost >= 0.01D`. `UpdateDraftAsync` locks `Pur_PurchaseOrders (FOR UPDATE)` **first** (verifying `RowVersion`, then `IsDeleted = 0` and `Status = Draft`) before locking active `Pur_Vendors` (`LOCK IN SHARE MODE`) and sorted distinct `Inv_Products` (`GetActiveProductsByIdsAsync` `ORDER BY Id ASC LOCK IN SHARE MODE`), keeping canonical lock order aligned with `SubmitAsync` and `ReceiveGoodsAsync`; normalize optional `ExpectedDeliveryDate` via `ProcurementDateNormalization`; allocate `PO-YYYY-NNNN` on creation; round `LineTotal` and sum `TotalAmount` to `2` decimals `ToEven`. `UpdateDraftAsync` unconditionally overwrites `VendorId`, `Notes`, and `ExpectedDeliveryDate` (permitting `Nothing`), and replaces `Pur_PurchaseOrderLines`.
*   `SubmitAsync` (`Clerk` / `Manager` / `SuperAdmin`): Locks `Pur_PurchaseOrders ... FOR UPDATE` (verifying `RowVersion` first, then `IsDeleted = 0` and `Status = Draft`), re-locks active vendor and sorted active `Inv_Products` (`LOCK IN SHARE MODE`), requires non-empty positive lines, **explicitly rejects `Not po.ExpectedDeliveryDate.HasValue` (`ExpectedDeliveryDate Is Nothing`)**, checks `ProcurementDateNormalization` against `ManilaBusinessClock.GetDayBoundsUtc(TodayManila).StartUtc`, and transitions `Status = Submitted`.
*   `DeleteDraftAsync` (`Manager` / `SuperAdmin` ONLY): Locks `Pur_PurchaseOrders ... FOR UPDATE`, checks `RowVersion` first, then enforces `IsDeleted = 0` and `Status = Draft`, setting `IsDeleted = 1, DeletedBy, DeletedAt` (no un-delete workflow is exposed).
*   `VerifyAsync` & `CloseAsync` (`Manager` / `SuperAdmin` ONLY): Check `RowVersion` first; `VerifyAsync` transitions `Received (3) -> Verified (4)`; `CloseAsync` transitions `Verified (4) -> Closed (5)` independent of `Pur_AccountsPayable.IsPaid` for Net-30 terms.
*   `GetDashboardSummaryAsync`: Aggregates the `5` KPI scalars (`TotalOutstandingAp`, `OverdueApAmount`, `PendingDeliveriesCount`, `PendingReordersCount`, `ActiveVendorsCount`) plus `UnacknowledgedPriceAlertsCount` badge count via `IPurchaseOrderIntakeStore.GetDashboardSummaryAsync`; groups `6`-month zero-filled Manila `MonthlyTrend` using `OrderDate + INTERVAL 8 HOUR` (`IsDeleted = 0 AND Status IN (2, 3, 4, 5)`), `TopVendors(5)` (`IsDeleted = 0 AND Status IN (2, 3, 4, 5)`, descending `TotalSpend`), and `PendingDeliveries` (`IsDeleted = 0 AND Status = 2`, ascending `ExpectedDeliveryDate`, marking `IsOverdue` against Manila today-start UTC). Also `CancelSubmittedAsync` (`Manager`/`SuperAdmin`, `PUR_PO_APPROVE`) transitions `Submitted (2) -> Cancelled (6)` when zero goods receipts exist, logging `PO_CANCELLED`.

#### 4.4 `VendorService` & `VendorProductService`

```vb
' Services/VendorService.vb — Constructor(txRunner As IPurchasingTransactionRunner, catalogStore As IVendorCatalogStore)
Public Function GetAllAsync(Optional includeDeleted As Boolean = False, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Vendor))
Public Function GetByIdAsync(id As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Vendor)
Public Function CreateAsync(request As SaveVendorRequest, Optional ct As CancellationToken = Nothing) As Task(Of Vendor)
Public Function UpdateAsync(id As Integer, request As SaveVendorRequest, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Vendor)
Public Function DeleteAsync(id As Integer, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task
Public Function RestoreVendorAsync(id As Integer, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Vendor)

' Services/VendorProductService.vb — Constructor(txRunner As IPurchasingTransactionRunner, catalogStore As IVendorCatalogStore)
Public Function GetByVendorAsync(vendorId As Integer, Optional includeDeleted As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VendorProduct))
Public Function GetActiveProductsLookupAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductLookupDto))
Public Function AddCatalogEntryAsync(vendorId As Integer, productId As Integer, lastUnitCost As Decimal, Optional notes As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct)
Public Function UpdateCatalogEntryAsync(id As Integer, lastUnitCost As Decimal, notes As String, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct)
Public Function RemoveCatalogEntryAsync(id As Integer, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task
Public Function RestoreCatalogEntryAsync(id As Integer, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct)
```

*   **`VendorService`:** Mutations require `Manager` / `SuperAdmin`. `CreateAsync` and `UpdateAsync` validate `Name` (`1..255`), `ContactPerson` (`1..255`), `Phone` (`1..64`), optional `Email` (`<= 255` chars, valid format when non-blank), `Address` (`1..512`), `0 <= DefaultLeadTimeDays <= 365`, `0 <= PaymentTermsDays <= 365`, and optional `TaxIdNumber` (`<= 32` chars matching `^\d{3}-\d{3}-\d{3}(-\d{3}|-\d{5})?$`), relying directly on `IX_Pur_Vendors_ActiveName` + `DatabaseConstraintHelper` `1062` translation (`RestoreVendorAsync` checks `RowVersion` first, sets `IsDeleted = 0, DeletedBy = NULL, DeletedAt = NULL`, and converts `1062` into an active-duplicate error without needing a pre-check query). `DeleteAsync` acquires `FOR UPDATE` on `Pur_Vendors`, checks `RowVersion` first, blocks deletion whenever non-deleted open POs (`IsDeleted = 0 AND Status IN (1, 2, 3, 4)`) or unpaid AP (`IsPaid = 0`) exist, and sets `IsDeleted = 1` leaving child `Pur_VendorProducts` / `Pur_ReorderConfigs` audit rows intact (filtered by active vendor joins).
*   **`VendorProductService`:** Reads are permitted across all allowed Purchasing roles; mutations enforce `Manager` / `SuperAdmin` and **`LastUnitCost >= 0.01D`**. `AddCatalogEntryAsync` and `RestoreCatalogEntryAsync` (`RowVersion`-first, setting `IsDeleted = 0, DeletedBy = NULL, DeletedAt = NULL`) lock parent `Pur_Vendors` (`LOCK IN SHARE MODE`, `IsDeleted = 0`), verify active `Inv_Products` via `GetActiveProductsByIdsAsync`, and rely atomically on `UX_Pur_VendorProducts_Active_Vendor_Product` (`Error 1062` translated via `DatabaseConstraintHelper`).

#### 4.5 `AccountsPayableService` & `ReorderService`

```vb
' Services/AccountsPayableService.vb — Constructor(txRunner As IPurchasingTransactionRunner, intakeStore As IPurchaseOrderIntakeStore)
Public Function GetEntriesAsync(filterMode As AccountsPayableFilter, Optional vendorId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayableEntry))
Public Function GetPaymentHistoryAsync(apEntryId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayablePayment))
Public Async Function GetAgingSummaryAsync(Optional asOfManilaDate As Date? = Nothing, Optional vendorId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of ApAgingSummaryDto)
Public Function RecordPaymentAsync(apEntryId As Integer, amount As Decimal, notes As String, expectedRowVersion As ULong, Optional paymentMethod As PaymentMethod = PaymentMethod.Cash, Optional referenceNumber As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of AccountsPayableEntry)

' Services/ProcurementNotificationQueryService.vb — Constructor(apService, receivingService, reorderService, Optional poService As PurchaseOrderService = Nothing)
Public Async Function GetNotificationsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of NotificationItemDto))

' Services/ReorderService.vb — Constructor(txRunner As IPurchasingTransactionRunner, reorderStore As IReorderStore, catalogStore As IVendorCatalogStore, intakeStore As IPurchaseOrderIntakeStore)
Public Function GenerateSuggestionsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderSuggestion))
Public Function GetSuggestionsAsync(Optional statusFilter As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderSuggestion))
Public Function GetConfigurationRowsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderConfig))
Public Function AcceptSuggestionAsync(suggestionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder)
Public Function DismissSuggestionAsync(suggestionId As Integer, Optional ct As CancellationToken = Nothing) As Task
Public Function SaveConfigAsync(config As SaveReorderConfigRequest, expectedRowVersion As ULong?, Optional ct As CancellationToken = Nothing) As Task(Of ReorderConfig)
' Wave 1 ReorderService additions: GetRestockRequestsAsync, GetLiveReorderAlertSummaryAsync, GetCalculationBreakdownsAsync, ConvertToDraftPoAsync, DismissRestockRequestAsync
' Plus Services/VendorReturnService.vb (PostVendorReturnAsync, UpdateSupplierCreditMemoRefAsync, GetReturnsByPoAsync, GetReturnableLinesAsync)
```

*   **`AccountsPayableService`:** Read methods (`GetEntriesAsync`, `GetPaymentHistoryAsync`, `GetAgingSummaryAsync`) enforce `ProcurementAccessGuard.AssertCanView()`. `GetAgingSummaryAsync` computes `0-30`, `31-60`, `61-90`, and `90+` Manila calendar-day buckets from `InvoiceDate`, deducting `Pur_VendorReturns` (`SettlementMode = 'ApCredit'`) from `BalanceAsOfDate`. `RecordPaymentAsync` enforces `Manager` / `SuperAdmin` (`PermissionCodes.PUR_AP_PAY`), validates `paymentMethod IN (Cash, BankTransfer)`, `referenceNumber <= 80` chars, and `amount >= 0.01D` with `<= 2` decimal places (`MidpointRounding.ToEven`), checks open `Acc_FinancialPeriods` (`LOCK IN SHARE MODE`), locks `Pur_AccountsPayable ... FOR UPDATE`, checks `RowVersion` first (`ConcurrencyConflictException`), rejects already-paid rows or overpayment (`amount > Balance`), preserves existing `Pur_AccountsPayable.Notes` whenever supplied `notes` is blank, updates `AmountPaid`, `Balance`, `IsPaid = (Balance = 0.0000D)`, inserts `Pur_AccountsPayablePayments`, and posts balanced `JE-PUR-YYYY` GL entry (`Dr 2010 / Cr 1010|1020`, `SourceReference = $"AP-PAY-{paymentId}"`). (`GoodsReceivingService.ReceiveGoodsAsync` similarly stamps `InitialGlCost`/`RemainingGlCost` on batches and posts `Dr 1200`, `Dr 1150` if VAT / `Cr 2010`, `SourceReference = receiptNumber`.) All read methods across all `8` services enforce `ProcurementAccessGuard.AssertCanView()` (`PUR_VIEW`).
*   **`ReorderService` & `VendorReturnService`:**
    *   `GenerateSuggestionsAsync` (`Clerk` / `Manager` / `SuperAdmin`): Executes `txRunner.RunInTransactionAsync` **inside** `reorderStore.ExecuteUnderReorderLockAsync("vista_pur_reorder_gen", 5, ...)` (asserting `GET_LOCK(...) = 1` and passing `CancellationToken.None` to `RELEASE_LOCK` in `Finally`) so `CommitAsync()` finishes before `RELEASE_LOCK` runs. Loads `v_CurrentStock` (safely clamping `CurrentQuantity` `Int64 -> Integer`), 30-day net POS sales, expiring-within-lead-time stock, on-order qty, all `Pur_ReorderConfigs` rows, and active `Pur_VendorProducts` joined to active `Pur_Vendors` filtered to **`LastUnitCost > 0D`** (`DEFAULT 0.0000` rows excluded). Skips any SKU whose config sets **`IsActive = False`** (explicit opt-out without fallback) and any SKU with zero positive-cost catalog options. Evaluates `ReorderCalculator.ComputeDemandDrivenBreakdown` and suppresses via only the latest `Pur_ReorderSuggestions` row per `ProductId`. Selects the vendor from valid active options using **`Pur_ReorderConfigs.PreferredVendorId` first if present**, else lowest `LastUnitCost` tie-broken by lowest `VendorId`; stamps `EstimatedLeadTimeDays` from active config else chosen vendor `DefaultLeadTimeDays`.
    *   `AcceptSuggestionAsync` (`Manager` / `SuperAdmin` ONLY): Locks suggestion (`Status = 'Pending'`), requires non-null `PreferredVendorId`, locks active `Pur_Vendors` (`LOCK IN SHARE MODE`), sorted active `Inv_Products` (`GetActiveProductsByIdsAsync`), and active `Pur_VendorProducts` (`GetActiveCatalogEntryAsync` confirming `LastUnitCost > 0D`, throwing `InvalidOperationException` if missing/inactive), allocates `PO-YYYY-NNNN` (`ExpectedDeliveryDate = TodayManila().AddDays(leadDays)` normalized to Manila midnight UTC), inserts a `1`-line Draft PO (`UnitCost = LastUnitCost`), and transitions the suggestion (`Status = 'Accepted'`, throwing `InvalidOperationException` on `RowsAffected = 0`).
    *   `DismissSuggestionAsync` (`Manager` / `SuperAdmin` ONLY): Transitions `'Pending' -> 'Dismissed'`, throwing `InvalidOperationException` on `RowsAffected = 0`.
    *   `SaveConfigAsync` (`Manager` / `SuperAdmin` ONLY): Upserts by `ProductId`, validating `1.00D <= SeasonalMultiplier <= 5.00D`, `MinimumThreshold >= 0`, `SafetyStock >= 0`, `DefaultOrderQuantity >= 0`, `LeadTimeDays >= 0`, locking/validating active `Inv_Products` via `GetActiveProductsByIdsAsync(..., RowLockMode.Share)`, and when `PreferredVendorId.HasValue` validating active `Pur_Vendors` (`LOCK IN SHARE MODE`), persisting `SafetyStock` (`RowVersion = 1` on insert; `WHERE Id = @id AND RowVersion = @expectedRowVersion` on update), syncing `MinimumThreshold` to `Inv_Products`/`Inv_StockAlertConfigs` via `SyncProductMinimumThresholdAsync`, and translating concurrent first-time insert `Error 1062` (`IX_Pur_ReorderConfigs_ProductId`) to `ConcurrencyConflictException`.
    *   `GetConfigurationRowsAsync`: Queries active `Inv_Products LEFT JOIN Pur_ReorderConfigs` returning defaulted `ReorderConfig` rows (`Id = 0`, `RowVersion = 0UL`, `MinimumThreshold = product.MinimumThreshold`, `IsActive = True`) per `§2.2`.

---

### 5. Role-Based Access Control Matrix (`SessionWriteGuard` & `PermissionCodes`)

| Action / Operation (`PermissionCode`) | `Manager` (`1`) | `SuperAdmin` (`3`) | `ProcurementClerk` (`4`) | `Owner` (`2`) (`ProcurementOwnerShellForm`) | `Roles 5–7` (`InventoryClerk`, `Cashier`, `Accountant`) |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Sign into & Unlock `VISTA.Procurement.exe` | `ProcurementManagerShellForm` | `ProcurementManagerShellForm` | `ProcurementMainForm` | `ProcurementOwnerShellForm` (Read-Only) | **Blocked at `LoginForm` (before rotation/unlock)** |
| View Dashboard, POs, Vendors, Catalog, AP, Reorders, Alerts (`PUR_VIEW`) | Allowed | Allowed | Allowed | **Allowed (Read-Only)** | **Blocked** |
| Create / Update `Draft` PO (`PUR_PO_DRAFT`) | Allowed | Allowed | Allowed | **Blocked (`UnauthorizedWriteException`)** | **Blocked** |
| Submit PO (`PUR_PO_DRAFT`: `Draft -> Submitted`) | Allowed | Allowed | Allowed | **Blocked** | **Blocked** |
| Execute Goods Intake (`PUR_GOODS_RECEIVE`: `Submitted -> Received`) | Allowed | Allowed | Allowed | **Blocked** | **Blocked** |
| Generate Reorder Suggestions (`PUR_REORDER_GENERATE`) | Allowed | Allowed | Allowed | **Blocked** | **Blocked** |
| Delete `Draft` PO (`PUR_PO_APPROVE`) | Allowed | Allowed | **Blocked** | **Blocked** | **Blocked** |
| Verify / Close PO (`PUR_PO_APPROVE`) | Allowed | Allowed | **Blocked** | **Blocked** | **Blocked** |
| Record AP Payment (`PUR_AP_PAY`) | Allowed | Allowed | **Blocked** | **Blocked** | **Blocked** |
| Create / Edit / Delete / Restore Vendor (`PUR_VENDOR_MANAGE`) | Allowed | Allowed | **Blocked** | **Blocked** | **Blocked** |
| Add / Edit / Remove / Restore Vendor Catalog (`PUR_VENDOR_MANAGE`) | Allowed | Allowed | **Blocked** | **Blocked** | **Blocked** |
| Convert Reorder / Restock Requests to Draft PO (`PUR_PO_DRAFT`) | Allowed | Allowed | Allowed | **Blocked** | **Blocked** |
| Cancel `Submitted` PO (`PUR_PO_APPROVE`) | Allowed | Allowed | **Blocked** | **Blocked** | **Blocked** |
| Post Supplier Return / Update Credit Memo (`PUR_PO_APPROVE`) | Allowed | Allowed | **Blocked** | **Blocked** | **Blocked** |
| Accept / Dismiss Reorder Suggestion, Dismiss Restock Request & Edit `Pur_ReorderConfigs` (`PUR_REORDER_MANAGE`) | Allowed | Allowed | **Blocked** | **Blocked** | **Blocked** |
| Acknowledge Cost Alert (`PUR_PO_APPROVE`) | Allowed | Allowed | **Blocked** | **Blocked** | **Blocked** |

---

### 6. `1280x720` Fluent Light WinForms UI & Column Width Budgets

#### 6.1 Shell Geometry, Role-Gated Grid Columns & Modal Dialogs

`VISTA.Procurement` renders Windows 11 Fluent Light controls (`UiDensityProfile.ErpOperational`) via [`UiThemePalette`](../../shared-primitives/UI/UiThemePalette.vb), [`VistaControlStyling`](../../shared-primitives/UI/VistaControlStyling.vb), [`VistaSurfacePrimitives`](../../shared-primitives/UI/VistaSurfacePrimitives.vb) (`VistaCardPanel`, `VistaStateOverlay`), [`VistaDpiHelper`](../../shared-primitives/UI/VistaDpiHelper.vb), and [`DataGridViewAntiSlopExtensions`](../../shared-primitives/UI/DataGridViewAntiSlopExtensions.vb) (`ApplyVistaGridStyle(UiDensityProfile.ErpOperational)`, `RowHeadersVisible = False`, `EnableHeadersVisualStyles = False`, `AddNotSortableColumn` with `VistaColumnKind.CriticalData` / `EllipsizableText`, `ApplyCurrencyColumn`, and `ApplyStatusCellStyle`; see [`vista_design_system.md`](vista_design_system.md)). Every `Form`, `UserControl`, and `Dialog` declares `AutoScaleDimensions = (96, 96)` and `AutoScaleMode = AutoScaleMode.Dpi`. Primary screens target **`1280x720` at `100%` (`96 DPI`)** as the zero-horizontal-scroll baseline under `HighDpiMode.PerMonitorV2`, with container-driven `TableLayoutPanel`/`FlowLayoutPanel`/`Dock` layouts and `AutoScroll = True` (zero hardcoded `AutoScrollMinSize`) on all role shells (`ProcurementMainForm`, `ProcurementManagerShellForm`, `ProcurementOwnerShellForm`) so higher OS scaling (`125%` / `150%`) stays navigable without clipping.

*   **Shell Geometry (`ProcurementMainForm`, `ProcurementManagerShellForm`, `ProcurementOwnerShellForm`):** Outer `1280x720` (`ClientSize >= 1264x681`) splits into a `216px` left sidebar (`pnlBrand` `52px`, `pnlNavHost` `CreateSidebarNavFlow` with `5` named composite nav buttons `Dashboard`, `Purchase Orders`, `Receiving`, `Accounts Payable`, `Suppliers & Reorder` [hosting `SuppliersAndReorderCompositeControl` with `Supplier Directory` / `Supplier Catalog` / `Reorder Suggestions` segmented sub-tabs, preserving `"Vendor Directory"`/`"Vendor Catalog"` aliases], and `50px` `pnlSidebarFooter` hosting `btnSignOut`), a `52px` docked top header bar (`tlpHeader` holding `lblHeaderTitle`, `NotificationBellControl` running `_bell.StartAutoRefresh(60000, ...)` and refreshing on `DataMutated` events, and `lblUserBadge`), a `1048px` content host (`1016px` usable grid width after DPI-scaled `16px` horizontal padding), and a `28px` status strip (`ConnectionHealthMonitor`, active user/role, freshness). `ProcurementOwnerShellForm` adds a `34px` top `pnlOwnerBanner` (`StyleReadOnlyBanner`), omits `Receiving` (remapping `"Receiving"` / `"Goods Receiving"` alert clicks to `"Purchase Orders"`), and hides/omits all create/edit/delete/approve/pay buttons.
*   **RBAC Grid Columns, Conflict Recovery & Warning Routing:** `DataGridViewButtonColumn` action columns in `VendorCatalogControl` (`Save`, `Archive`/`Restore`) and `ReorderSuggestionsControl` (`Accept`, `Dismiss`, `Edit`) set `Visible = False` for `ProcurementClerk` and `Owner` (backed by service-level `SessionWriteGuard`). All `8` optimistic-concurrency screens (`PurchaseOrderEditorDialog`, `VendorEditorDialog`, `RecordPaymentDialog`, `ReorderConfigEditDialog`, `VendorCatalogControl`, `PurchaseOrderListControl`, `GoodsReceivingControl`, `VendorDirectoryControl`) catch `ConcurrencyConflictException` and open `ConcurrencyConflictForm` (`Refresh Record` / `Cancel Edit`); the `4` grid-hosted controls refresh their grids unconditionally after `ConcurrencyConflictForm` closes. Operational warning/error paths route through `ProcurementShellHelper.ShowWarning` (`UiPreviewContext.ShowWarning`) and `VistaStateOverlay` (`PurchaseOrderListControl`, `VendorDirectoryControl`, `AccountsPayableControl`).
*   **Modal Dialogs (Replacing Slide-In Drawers):**
    1.  `PurchaseOrderEditorDialog`: Modal PO header (`Supplier`, `ExpectedDeliveryDate`, `Notes`), editable line-items grid enforcing distinct `ProductId` lines, running total, and `Save Draft` / `Cancel`.
    2.  `VendorEditorDialog`: Modal supplier create/edit form (`Show Archived` & `Restore` live exclusively on `VendorDirectoryControl`).
    3.  `AddCatalogProductDialog`: Searchable active `Inv_Products` picker enforcing initial `LastUnitCost >= 0.01D` + `Notes`.
    4.  `RecordPaymentDialog`: Invoice/PO summary, `Balance`, `cboPaymentMethod` (`Cash` / `Bank Transfer`), `txtReferenceNumber`, payment `Decimal` input (`amount > 0D` and `amount <= Balance`), `Notes`, `Enter` submit / `Esc` cancel.
    5.  `ReorderConfigEditDialog`: Product threshold editor (`MinimumThreshold`, `SafetyStock` [`nudSafetyStock`], `DefaultOrderQuantity`, `LeadTimeDays`, `IsSeasonalItem`, `SeasonalMultiplier` `1.00–5.00`, `PreferredVendorId` labeled `"Preferred Supplier:"`, `IsActive`; maps `Id = 0` to `ConfigId = Nothing`).
    6.  `PriceChangeAlertsDialog`: Launched from `"Cost Alerts (N)"` on `PurchasingDashboardControl`; displays unacknowledged `Pur_PriceChangeAlerts` with role-gated `Acknowledge` action.
    7.  Wave 1 Modal Dialogs: `CancelPurchaseOrderDialog`, `ReorderToPoDialog`, `VendorReturnDialog`, and `VendorReturnHistoryDialog`.

#### 6.2 `1280x720` Operational Grid Widths (`<= 990px` Total Width)

Every `DataGridView` (`RowHeadersVisible = False`) targets zero horizontal scrolling (`HorizontalScrollBar.Visible = False`) and full header visibility (`DisplayedColumnCount(False) = visible ColumnCount`) using flexible `Fill` columns plus minimum anti-clipping widths:

| Control (`UserControl`) | Layout Structure | Key Column Sizing & Visual Guarantees |
| :--- | :--- | :--- |
| **`PurchasingDashboardControl`** | `TableLayoutPanel`: `5` KPI cards (`Outstanding AP`, `Overdue AP`, `Pending Deliveries`, `Pending Reorders`, `Active Suppliers`) + `"Cost Alerts (N)"` bar + `SpendBarChartControl` \| Top `5` Suppliers + Pending Deliveries (`Fill`) | Top `5` Suppliers (`~495px`): `Supplier` (`Fill`, min `185px`), `Purchase Orders` (`>= 130px`), `Total Spend` (`>= 132px`). Pending Deliveries: `PO Number` (`>= 125px`), `Order Date` (`>= 100px`, `yyyy-MM-dd`), `Expected Delivery` (`>= 130px`, `yyyy-MM-dd`), `Supplier` (`Fill`, min `210px`), `Status` (`>= 95px`), `State` (`>= 96px`, `"Overdue"` / `"On Track"`), `Total Amount` (`>= 130px`) [`<= 940px` fit]. |
| **`PurchaseOrderListControl`** | Toolbar (`New PO`, `Edit`, `Submit`, `Verify`, `Close`, `Cancel PO`, `Return to Supplier`, `Delete`, `btnExportTools` `"Tools ▾"` -> `Print Selected PO...` / `Supplier Returns...`, `cboStatus` filter, `cboSupplier` filter, `250ms` debounced `txtSearch` box) + Full-width grid (`PurchaseOrderEditorDialog` modal; `Programmatic` typed sorting) | `PO Number` (`>= 128px`), `Supplier` (`Fill`, min `200px`), `Status` (`>= 98px`), `Order Date` (`>= 120px`), `Expected Delivery` (`>= 154px`, nulls sort last), `Total Amount` (`>= 138px`) [`838px <= 860px` fit]. |
| **`GoodsReceivingControl`** | `Submitted PO` selector bar (`txtSupplierInvoice`, `txtSupplierDr`, `btnTools` `"Tools ▾"` -> `Price Change Alerts...`, `txtNotes` optional receipt notes, `Confirm Receipt`) + Discrepancy legend + Editable grid (`colExpiry` pre-filled `+6 months` for `HasExpiry = True`) + Read-only totals footer strip (`Ex-VAT Subtotal`, `Total VAT`, `Gross Total`) | `Product` (`Fill`, min `145px`), `Ordered` (`66px`), `Received` (`72px`), `Unit Cost` (`>= 92px`), `Lot #` (`colLotNumber`, `130px`), `Expiry Date` (`>= 96px`, `yyyy-MM-dd`), `VAT Class` ComboBox (`>= 96px`, initialized to `DefaultVatTreatment`; locked `Exempt` if non-VAT), per-edit `VAT Amt` (`83px`), `Discrepancy Notes` (`Fill`, min `115px`) [`895px <= 990px` fit; `#FEF3C7` mismatch highlight]. |
| **`VendorDirectoryControl`** | `250ms` debounced Search/`Show Archived` toolbar + `Add Supplier`/`Edit`/`Archive`/`Restore` + Full-width grid (`VendorEditorDialog` modal) | `Supplier Name` (`>= 180px`), `Contact Person` (`>= 132px`), `Phone` (`>= 110px`), `Email` (`>= 168px`), `Lead (d)` (`>= 72px`), `Terms (d)` (`>= 80px`), `Status` (`>= 80px`), `Notes` (`Fill`, min `110px`) [`932px <= 940px` fit]. |
| **`VendorCatalogControl`** | `SplitContainer`: `230px` left `Suppliers` list + `~765px` right header (`+ Add Product`, `Show Archived`) & grid | `Product` (`Fill`, min `180px`), `SKU` (`>= 95px`), `Last Cost` (`>= 95px`, editable for Manager/SuperAdmin), `Notes` (`Fill`, min `120px`), role-gated `Save` (`>= 65px`) and `Archive`/`Restore` (`>= 75px`) action columns [`<= 740px` right-pane fit]. |
| **`AccountsPayableControl`** | `Total Outstanding` badge + `pnlAgingStrip` (`0–30 / 31–60 / 61–90 / 90+`) + Filter bar (`All`, `Outstanding`, `Overdue`, `Paid`, `Supplier`, `Record Payment`, `btnExportTools` `"Export / Tools ▾"` -> `Payment History...` / `AP Aging PDF...`) + Grid (`RecordPaymentDialog` modal) | `Supplier` (`Fill`, min `190px`), `Invoice #` (`>= 120px`), `PO Number` (`>= 120px`), `Invoice Date`, `Due Date`, `Total Amt`, `Balance`, `Status` [`<= 970px` fit; cell-level Fluent badges on `colStatus` via `ApplyStatusCellStyle` (`Danger`/`Success`/`Info`)]. |
| **`ReorderSuggestionsControl`** | `Generate Suggestions` + `btnBuildPo` header + `TabControl` (`Suggestions` \| `Configuration` \| `Restock Requests`) | Suggestions: `Sel`, `Product` (`Fill`, min `150px`), `Stock`, `Reorder Pt`, `Sugg. Qty`, `Preferred Supplier` (`152px`), `Lead (d)`, `Seasonal`, `Status`, role-gated `Accept`/`Dismiss` [`932px <= 957px` fit]. Configuration: `Product` (`Fill`, min `150px`), `Min Thr`, `Safety` (`colSafety`), `Order Qty`, `Lead (d)`, `Seasonal`, `Mult`, `Preferred Supplier` (`158px`), `Active`, role-gated `Edit` [`858px <= 879px` fit]. Restock Requests: `Sel`, product/qty/urgency/status & dismiss. |

--------------------------------------------------------------------------------

## Alternatives Considered

### Alternative A: Retaining EF Core (`MySql.EntityFrameworkCore 10.0.7`) With `RowVersion` Ignores and ADO.NET Query Workarounds

*   **Pros:** Reuses legacy `PurchasingDbContext` and EF entity mapping classes with fewer initial query rewrites.
*   **Cons:** Splits connections across `MySql.EntityFrameworkCore` and `MySqlConnector` pools, breaks VB.NET EF Core `ToListAsync()` calls (`GetAllAsync` silent empty-list defect), requires manual `Ignore(RowVersion)` overrides on child tables, truncates `DECIMAL(18,4)` totals when configured with 2-decimal precision, and conflicts with [`vista_4app_architecture.md`](vista_4app_architecture.md) §2.
*   **Reason for Rejection:** Standardizing on parameterized `MySqlConnector 2.6.2` SQL stores trades EF change-tracking convenience for a unified transaction pool, deterministic `BIGINT UNSIGNED` `RowVersion` affected-row checks, and immunity to EF Core 10 VB.NET materialization and decimal mapping drift.

### Alternative B: Writing `'Purchase'` Rows to `Acc_ExpenseRecords`, Keeping `GoodsReceiptVatCalculator`, and Gross Retail Markup

*   **Pros:** Mirrors legacy `GoodsReceivedAccountingHandler` and `MerchSys.Purchasing` event bucket aggregation with minimal accounting changes.
*   **Cons:** `vista_pur` holds zero grants on `Acc_ExpenseRecords` (`Error 1142` `ER_TABLEACCESS_DENIED_ERROR`), `CHK_Acc_ExpenseRecords_Category` rejects `'Purchase'`, writing purchase intake as operating expenses double-counts inventory costs against FIFO COGS, comparing gross `RetailPrice < grossUnitCost` misprices `Vatable` products under VAT-registered stores, and `Pur_GoodsReceipts` omits the four legacy tax-bucket header totals.
*   **Reason for Rejection:** Leaving `Acc_ExpenseRecords` untouched, computing per-line Input VAT directly via `Shared/Finance/VatCalculator.ExtractVatInclusive` (so `VISTA.Accounting` aggregates `2550M`/`2550Q` and Summary List of Purchases [`SLP`] directly from `Pur_GoodsReceiptLines`), and evaluating ex-VAT 20% markup through `PurchasePriceCalculator` eliminates double-counted expenses, dead MediatR buckets, and margin erosion.

### Alternative C: Supporting Multi-Receipt Partial PO Deliveries and Blocking `CloseAsync` Until AP Settlement

*   **Pros:** Allows multiple deliveries to fulfill one PO and holds PO closure until supplier invoices settle.
*   **Cons:** `PurchaseOrderStatus` has no partial status (`1..6`), `Pur_AccountsPayable` enforces `UNIQUE KEY (PurchaseOrderId)` (`1` bill per PO), and blocking `CloseAsync` until `IsPaid = 1` prevents closing verified deliveries during Net-30 supplier credit windows.
*   **Reason for Rejection:** Enforcing single-receipt intake (`Submitted -> Received`) with mandatory discrepancy notes (and opening a new PO for backorders) preserves the `1`-AP-per-PO invariant and decouples physical receiving verification (`Verified -> Closed`) from Net-30 AP disbursement tracking.

### Alternative D: Retaining Embedded Slide-In Drawers Inside `1280x720` Operational Grids

*   **Pros:** Enables inline PO and vendor editing inside the same screen without secondary modal windows.
*   **Cons:** Inside a `1048px` content host (`1016px` usable grid width) at `1280x720`, side slide-in drawers narrow grid viewports and trigger the header/column truncation documented in the external visual audit (`appendix_03_purchasing.md` §5.1).
*   **Reason for Rejection:** Replacing slide-in drawers with modal dialogs (`PurchaseOrderEditorDialog`, `VendorEditorDialog`, etc.) trades inline editing for full `1016px` grid width and eliminates clipping regressions across all `7` operational controls.

### Alternative E: Silent Un-Deletion of Soft-Deleted `Pur_Vendors` and `Pur_VendorProducts` on Insert Conflict

*   **Pros:** Automatically reactivates soft-deleted rows when an operator re-adds a deleted vendor or receives a removed catalog item.
*   **Cons:** Silently overwrites `DeletedBy`/`DeletedAt` audit columns without explicit manager confirmation and bypasses the virtual active-key schema design in [`vista_schema_ddl.md`](vista_schema_ddl.md) §2.
*   **Reason for Rejection:** Virtual active-key columns (`ActiveName`, `(ActiveVendorId, ActiveProductId)`) allow fresh active records with zero `Error 1062` conflicts while preserving historical soft-deleted audit trails and gating reactivation on explicit `RestoreVendorAsync` and `RestoreCatalogEntryAsync` manager commands.

--------------------------------------------------------------------------------

## Non-Functional Requirements

### Security, RBAC & Credential Hygiene

*   **Authentication & Role Enforcement:** `LoginForm` inherits Argon2id hashing and `5`-attempt / `15`-minute lockout from [`vista_4app_architecture.md`](vista_4app_architecture.md) §5, executing the `{Manager, Owner, SuperAdmin, ProcurementClerk}` gate immediately after authentication and before forced first-login password rotation (`LastPasswordChangeAt IS NULL`), blocking `Roles 5–7`. Mutating services invoke `SessionWriteGuard.AssertCanWrite(...)` and `AssertHasPermission(...)` before opening write transactions.
*   **Least-Privilege Containment:** `VISTA.Procurement` connects solely as `vista_pur` per [`vista_schema_ddl.md`](vista_schema_ddl.md) §6 (zero `Acc_ExpenseRecords` grants; `DELETE` restricted to `Draft` PO line replacement).
*   **Config & Session Isolation:** Live `appsettings.json` credentials stay gitignored (`SslMode=Required` + `REQUIRE SSL` on LAN). `WinFormsIdleMonitor` triggers `SessionTimeoutWarningForm`; on idle unlock, `LoginForm` re-checks the 4-role gate (clearing `SessionContext` on denial) and `Program.vb`'s session loop cleanly switches role shells if `(Username, UserRole)` changed, discarding unsaved drafts.

### Performance, Concurrency & Scale Envelope

*   **Concurrency Envelope & Retries:** Sized for back-office procurement alongside `1–4` concurrent LAN POS terminals (`MaximumPoolSize = 25`, `DefaultCommandTimeout = 10` > MariaDB `innodb_lock_wait_timeout = 5`). `ReceiveGoodsAsync` acquires checks/locks in `§4.2` canonical order wrapped in `DeadlockRetryHelper` ([`vista_4app_architecture.md`](vista_4app_architecture.md) §4).
*   **Responsive Async I/O:** Store queries and commands run asynchronously (`Async`/`Await`) alongside `ConnectionHealthMonitor` `15s` heartbeats.

### UI Fidelity, Maintainability & Verification Gates

*   **WinForms Triad & Compiler Strictness:** Every form, control, and dialog maintains `.vb`, `.Designer.vb`, and `.resx` files under the compiler flags in [`vista_4app_architecture.md`](vista_4app_architecture.md) §1.
*   **`1280x720` Visual Contract:** Operational grids target `<= 990px` within the `1016px` usable host at `1280x720` (`100%` DPI baseline, `AutoScaleMode.Dpi` + `AutoScroll = True` fallback for higher DPI), verified by `#If DEBUG --preview-batch` assertions (`AuditProfile.Strict`) across `41` captures (`11` screens at `1280x720`/`1920x1080`, `LoginForm` `idle`/`rotation`/`error`, `12` non-login natural dialogs, and `4` `empty`/`error` states) and Layer-2 Blind Visual Critic review.
*   **Read-Only Schema Gate & Test Coverage:** `SchemaVersionVerifier.VerifyAsync` checks `AppMinRequiredScript = "09_cross_module_hardening.sql"` (`MinRequiredMigrationCount = 9`) before login (exit `2` on failure). [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1) validates `35/35` `Shared/` template parity. Offline unit tests (`Category!=CUJ`) target `100%` pass with Cobertura `>= 90%` branch coverage on `Calculators/` and `>= 85%` statement coverage on the `8` `Services/` via store doubles; live `vista_test` CUJ integration (`-IncludeCuj`) targets `100%` pass (including `Sys_ActivityLogs` `INSERT` grants in [`db/07_activity_logs.sql`](../../db/07_activity_logs.sql) and Wave 1–2 schema/grants in [`db/08_procurement_closed_loop.sql`](../../db/08_procurement_closed_loop.sql)–[`db/09_cross_module_hardening.sql`](../../db/09_cross_module_hardening.sql)).

--------------------------------------------------------------------------------

## Risks & Mitigations

| Risk | Impact | Mitigation Strategy |
| :--- | :--- | :--- |
| **Shared `Inv_Products` / `Inv_StockBatches` Lock Contention** | Dock intake touching active SKUs during POS checkout could raise lock waits or deadlocks. | Enforce ascending `ProductId` locking (`GetActiveProductsByIdsAsync` in both `PurchaseOrderService` `Share` and `GoodsReceivingService` `ForUpdate`), avoid `FOR UPDATE` on `Pur_Vendors` during intake, insert fresh `Inv_StockBatches` without locking sale batches, keep `innodb_lock_wait_timeout = 5 < DefaultCommandTimeout = 10`, and retry `1213`/`1205` via `DeadlockRetryHelper`. |
| **Concurrent `Pur_VendorProducts`, `Pur_Vendors`, `ReorderService` & `2028+` Races** | Catalog/config `Error 1062` races, delete-vs-draft races, duplicate `'Pending'` reorder clicks, or `2028+` sequence collisions could fail writes. | Use native `ON DUPLICATE KEY UPDATE` (`VALUES(CreatedBy)`/`VALUES(CreatedAt)`) on `(ActiveVendorId, ActiveProductId)`, translate concurrent `IX_Pur_ReorderConfigs_ProductId` `1062` inserts to `ConcurrencyConflictException`, apply `LOCK IN SHARE MODE`/`FOR UPDATE` parent vendor checks, serialize `GenerateSuggestionsAsync` via `IReorderStore.ExecuteUnderReorderLockAsync` outside `RunInTransactionAsync`, assert `RowsAffected = 1` on `'Pending'` transitions, and use post-`2027` sequence `INSERT IGNORE` + `FOR UPDATE`. |
| **Zero-Quantity Partial Lines on Dock Receipt** | Recording batches, catalog costs, or price alerts on `0`-received lines creates unusable zero-quantity stock batches and false alerts. | Reject all-zero receipts upfront, allow `0`-received lines only with mandatory `DiscrepancyNotes`, write only `Pur_GoodsReceiptLines` (`HasDiscrepancy = 1`, VAT zeroed), and skip stock, pricing, catalog, and alert writes when `QuantityReceived = 0`. |
| **Intake Into Filed BIR VAT Period** | Back-dated receipts landing in a `Filed`/`Amended` `2550M`/`2550Q` period omit Input VAT from statutory filings. | Execute canonical check/lock order (`Acc_FinancialPeriods LOCK IN SHARE MODE` + `Acc_VatReturns FilingStatus >= 2` check) serialized against `VatReportingService.FileReturnAsync` acquiring ascending `FOR UPDATE` locks on covering `Acc_FinancialPeriods` months prior to `InputVat` aggregation. |
| **WinForms High-DPI Column & Date Shift Regressions** | Higher OS DPI (`125%`, `1024x576` logical DIPs), grid headers, or UTC round-trips could clip columns or shift dates by 1 day. | Enable `HighDpiMode.PerMonitorV2`, budget grids `<= 990px` at `100%` DPI with `AutoScaleMode.Dpi` + `AutoScroll = True`, convert UTC timestamps via `ProcurementDateNormalization` before `.Date`/display, and enforce `--preview-batch` assertions (`AuditProfile.Strict`) across `1280x720`, `1920x1080`, natural modals, and `empty`/`error` states. |

--------------------------------------------------------------------------------

## Detailed Implementation Plan

### Phasing Boundary (Phase 1 vs. DDL Phase 2A/2B vs. Module Phase 2B vs. Phase 3)

*   **External Prerequisites (Specified Outside This Document):**
    *   **Phase 1 ([`vista_4app_architecture.md`](vista_4app_architecture.md)):** Scaffolds [`src/VISTA.Procurement/VISTA.Procurement.slnx`](../../src/VISTA.Procurement/VISTA.Procurement.slnx), `2` `.vbproj` files, `appsettings.Example.json`, frozen `Shared/` primitives (`35` total: `34` after capstone upgrade plus `ActivityLogWriter`), `Shared/` unit tests (`9` total after `GlAndExportPrimitivesTests.vb`), `Forms/{LoginForm,SessionTimeoutWarningForm,ConcurrencyConflictForm,ProcurementMainForm,ProcurementManagerShellForm,ProcurementOwnerShellForm}.{vb,Designer.vb,resx}`, baseline `Program.vb`, [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1), [`scripts/build_all.ps1`](../../scripts/build_all.ps1), [`scripts/test_all.ps1`](../../scripts/test_all.ps1), and [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1).
    *   **DDL Phase 2A & Test Harness Phase 2B ([`vista_schema_ddl.md`](vista_schema_ddl.md) §2–§8 & Detailed Implementation Plan Items `1–5`, `8–9`):** Deploys [`db/01_schema.sql`](../../db/01_schema.sql)–[`db/09_cross_module_hardening.sql`](../../db/09_cross_module_hardening.sql) (`§2–§6`), [`db/my.vista.cnf`](../../db/my.vista.cnf) (`§7`), and [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1) (`§8`), and provides `scripts/test_all.ps1 -IncludeCuj` orchestration (`VISTA_TEST_CONN_*` and sequential `VISTA.Procurement.Tests -> VISTA.Accounting.Tests -> VISTA.Inventory.Tests -> VISTA.PointOfSale.Tests` execution on `vista_test`, without requiring modifications to [`scripts/test_all.ps1`](../../scripts/test_all.ps1)) plus `Database/ProcurementDbContractTests.vb` (DDL `Items 8–9`).
*   **Module Phase 2B Scope (Domain, Stores, Services, UI & Offline Verification Gate):** Implements `Domain/` enums, models, DTOs, and `ProcurementDateNormalization`, `3` pure calculators (`PurchasePriceCalculator`, `ReorderCalculator`, [`VendorReturnCalculator.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Calculators/VendorReturnCalculator.vb)), [`ProcurementPdfReportExporter.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Exporting/ProcurementPdfReportExporter.vb), `4` store interfaces (`IVendorCatalogStore`, `IPurchaseOrderIntakeStore`, `IReorderStore`, `IVendorReturnStore`) + `IPurchasingTransactionRunner` + `6` `Repositories/` files (adding [`VendorReturnStore.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Repositories/VendorReturnStore.vb)), `8` application services (adding [`VendorReturnService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/VendorReturnService.vb)) + [`ProcurementAccessGuard.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/ProcurementAccessGuard.vb) (`9` files in `Services/`), role-gate/shell/preview wiring (`LoginForm`, `ProcurementMainForm`, `Program.vb`, `PreviewHarness.vb`), `SpendBarChartControl`, `8` `UserControl` screens (incl. `SuppliersAndReorderCompositeControl`), `10` modal dialogs in `Dialogs/` (`12` non-login modals total including `ConcurrencyConflictForm`/`SessionTimeoutWarningForm`), and offline unit tests (`PurchasePriceCalculatorTests.vb`, `ReorderCalculatorTests.vb`, `ProcurementUiLayoutTests.vb`, [`ProcurementPdfReportExporterTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Exporting/ProcurementPdfReportExporterTests.vb), `ProcurementServiceTests.vb`, [`ProcurementNotificationQueryServiceTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Services/ProcurementNotificationQueryServiceTests.vb)). *Exit Checkpoint:* `verify_shared_primitives.ps1`, `build_all.ps1`, and offline `dotnet test` (`Category!=CUJ`) pass `100%` meeting calculator (`>= 90%` branch) and service (`>= 85%` statement) Cobertura thresholds.
*   **Phase 3 Scope (Live E2E MariaDB CUJ & Visual Verification Gate):** Implements `Database/ProcurementCujTests.vb` (`[Trait("Category", "CUJ")]`) and updates [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) with `VISTA.Procurement` capture targets. *Exit Checkpoint:* `scripts/test_all.ps1 -IncludeCuj` passes `100%` on `vista_test` (restoring a clean baseline for downstream suites) and [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) passes `1280x720` (`100%` DPI) and `1920x1080` visual/metric gates.

### Target Files to Create and Modify

#### A. Domain Types, Pure Calculators, Stores & Services (Module Phase 2B)

1.  **[`PurchaseOrderStatus.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Domain/PurchaseOrderStatus.vb)** (`Create`)
    *   Defines `PurchaseOrderStatus` (`1..6`), `VatReturnPeriodType` (`0..1`), `RowLockMode` (`0..2`), and `AccountsPayableFilter` (`0..3`).
2.  **[`ProcurementModels.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Domain/ProcurementModels.vb)** (`Create`)
    *   Defines the `15` `Pur_*` domain entities listed in `§2.2` (`ULong` `RowVersion` on the `8` mutable tables; `SafetyStock` on `ReorderConfig`; `PurchaseOrderLine` VAT/Expiry joined projections).
3.  **[`ProcurementDtos.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Domain/ProcurementDtos.vb)** (`Create`)
    *   Defines all request, intake, projection, calculator, and dashboard DTOs specified in `§2.3` (including `ProductLookupDto.RowVersion` and `ReceiveGoodsLineDto` omitting redundant product/order fields).
4.  **[`ProcurementDateNormalization.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Domain/ProcurementDateNormalization.vb)** (`Create`)
    *   Normalizes `Unspecified`/`Local` calendar dates to Manila midnight UTC (`ManilaBusinessClock.GetDayBoundsUtc`) and converts `DateTimeKind.Utc` timestamps to `Asia/Manila` before date extraction or UI formatting without altering `Shared/`.
5.  **[`PurchasePriceCalculator.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Calculators/PurchasePriceCalculator.vb)** (`Create`)
    *   Implements `ComputeBatchUnitCost` and `EvaluateRetailAutoMarkup` (`NewRetailPrice = currentRetailPrice` when `ShouldUpdateRetailPrice = False`, `>= 0.01D` positive floor).
6.  **[`ReorderCalculator.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Calculators/ReorderCalculator.vb)** (`Create`)
    *   Implements `ComputeBaseMinimum`, `ComputeReorderPoint`, `ShouldTriggerReorder` (`<=`), `ComputeSuggestedQuantity`, and `ShouldSuppressSuggestion`.
7.  **[`ProcurementStoreInterfaces.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Repositories/ProcurementStoreInterfaces.vb)** (`Create`)
    *   Defines `IPurchasingTransaction`, `IPurchasingTransactionRunner`, `IVendorCatalogStore`, `IPurchaseOrderIntakeStore`, and `IReorderStore` per `§3`.
8.  **[`MySqlPurchasingTransactionRunner.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Repositories/MySqlPurchasingTransactionRunner.vb)** (`Create`)
    *   Implements `IPurchasingTransactionRunner` over `DbConnectionFactory.OpenConnectionAsync()`, `DeadlockRetryHelper`, and `IsolationLevel.ReadCommitted`.
9.  **[`VendorCatalogStore.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Repositories/VendorCatalogStore.vb)** (`Create`)
    *   Implements `IVendorCatalogStore`: vendor/catalog CRUD, `GetActiveCatalogEntryAsync`, sorted `GetActiveProductsByIdsAsync`, active-vendor `LOCK IN SHARE MODE` / `FOR UPDATE`, and atomic `ON DUPLICATE KEY UPDATE` (`LastUnitCost`, `ProductName`, `Modified* = VALUES(Created*)`, `Notes = NULL` on insert).
10. **[`PurchaseOrderIntakeStore.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Repositories/PurchaseOrderIntakeStore.vb)** (`Create`)
    *   Implements `IPurchaseOrderIntakeStore`: `Pur_OrderSequences` allocation, PO lifecycle + `LEFT JOIN Inv_Products` line projections, `GetVatConfigurationAsync` (`Optional tx`), fiscal/VAT guards, intake writes (`Pur_GoodsReceipts`/`Lines`, `Inv_*` intake records, `Pur_PriceChangeAlerts`, `Pur_AccountsPayable`), and Manila `+08:00` dashboard SQL (`GetDashboardSummaryAsync`).
11. **[`ReorderStore.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Repositories/ReorderStore.vb)** (`Create`)
    *   Implements `IReorderStore`: `ExecuteUnderReorderLockAsync` (`Using` connection `GET_LOCK` / async `RELEASE_LOCK` with `CancellationToken.None`), `v_CurrentStock`, all `Pur_ReorderConfigs` reads, `Inv_Products LEFT JOIN Pur_ReorderConfigs` (`Id = 0`, `RowVersion = 0UL` defaults), `LastUnitCost > 0D` catalog options, and suggestion suppression/accept/dismiss/upsert (`Error 1062` -> `ConcurrencyConflictException`).
12. **`src/VISTA.Procurement/VISTA.Procurement/Services/` ([`ProcurementAccessGuard.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/ProcurementAccessGuard.vb), [`VendorService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/VendorService.vb), [`VendorProductService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/VendorProductService.vb), [`PurchaseOrderService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/PurchaseOrderService.vb), [`GoodsReceivingService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/GoodsReceivingService.vb), [`AccountsPayableService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/AccountsPayableService.vb), [`ReorderService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/ReorderService.vb), [`ProcurementNotificationQueryService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/ProcurementNotificationQueryService.vb))** (`Create`, `8` files)
    *   Implements exact method contracts (`§4.2–§4.5`), `PUR_VIEW` read enforcement (`ProcurementAccessGuard`), and `SessionWriteGuard` rules (`§5`).

#### B. WinForms Composition Root, Role-Gated Shell, Controls & Modal Dialogs (Module Phase 2B) + Preview Script (Phase 3)

13. **[`LoginForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/LoginForm.vb)** (`Modify` Phase-1 form)
    *   Enforces `{Manager, Owner, SuperAdmin, ProcurementClerk}` gate immediately after authentication and before forced first-login password rotation (`LastPasswordChangeAt IS NULL`), plus idle-unlock role re-verification, calling `SessionContext.ClearSession()` on disallowed roles (`5–7`).
14. **[`ProcurementShellHelper.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementShellHelper.vb) & [`ProcurementMainForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementMainForm.vb) / [`ProcurementManagerShellForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementManagerShellForm.vb) / [`ProcurementOwnerShellForm.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Forms/ProcurementOwnerShellForm.vb)** (`Create` helper + `Modify` Phase-1 shells, `10` files)
    *   Wires the `216px` sidebar (`CreateSidebarNavFlow`), `1048px` host (`AutoScroll = True`, DPI-scaled `16px` padding, `MinimumSize = 1024×576`), `28px` status strip (`stsConnection`, `stsUserRole`, `stsFreshness`), in-place idle-unlock re-authentication / shell switching, and `UserControl` hosting per `§6.1` (`ProcurementOwnerShellForm` strictly read-only).
15. **[`Program.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Program.vb), [`ProcurementServices.vb`](../../src/VISTA.Procurement/VISTA.Procurement/ProcurementServices.vb) & [`PreviewHarness.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Preview/PreviewHarness.vb)** (`Modify` Phase-1 composition root + `Create` service bundle & `#If DEBUG` preview harness)
    *   Constructs stores and services into `ProcurementServices`, routes authenticated roles to `ProcurementMainForm` / `ProcurementManagerShellForm` / `ProcurementOwnerShellForm`, and wires `--preview-batch` (`§1`) for `LoginForm` (`idle`/`rotation`/`error`), role shells, `items 17–23` + `SuppliersAndReorderCompositeControl` (hosted), `12` non-login modal dialogs, and `4` `empty`/`error` states (`41` captures total).
16. **[`SpendBarChartControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/SpendBarChartControl.vb)** (`.vb`/`.Designer.vb`/`.resx`, `Create`, `3` files)
    *   Renders the DPI-scaled GDI+ 6-month purchasing spend chart inside `PurchasingDashboardControl` using pure `ComputeChartLayout`.
17. **[`PurchasingDashboardControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/PurchasingDashboardControl.vb)** (`.vb`/`.Designer.vb`/`.resx`, `Create`, `3` files)
    *   Binds to `PurchaseOrderService.GetDashboardSummaryAsync` (`5` KPI cards, `"Cost Alerts (N)"` -> `PriceChangeAlertsDialog`, `SpendBarChartControl`, Top `5` Vendors, Pending Deliveries per `§6.2`).
18. **[`PurchaseOrderListControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/PurchaseOrderListControl.vb)** (`.vb`/`.Designer.vb`/`.resx`, `Create`, `3` files)
    *   Renders PO toolbar (`New PO`, `Edit`, `Submit`, `Verify`, `Close`, `Cancel PO`, `Return to Supplier`, `Delete`, `btnExportTools`, `cboStatus` status filter, `cboSupplier` filter, `txtSearch` search box; no draft restore or manual `Refresh` button) and grid per `§6.2`.
19. **[`GoodsReceivingControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/GoodsReceivingControl.vb)** (`.vb`/`.Designer.vb`/`.resx`, `Create`, `3` files)
    *   Calls `GoodsReceivingService.GetVatConfigurationAsync`, binds `Submitted` PO lines with `DefaultVatTreatment`/`HasExpiry` checks (pre-populating `colExpiry` to `ManilaBusinessClock.TodayManila().AddMonths(6)` when `HasExpiry = True`), accepts optional `txtNotes`, computes per-edit `VatCalculator` previews, validates positive unit costs and required expiry dates, and highlights discrepancies (`#FEF3C7`) per `§6.2`.
20. **[`VendorDirectoryControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/VendorDirectoryControl.vb)** (`.vb`/`.Designer.vb`/`.resx`, `Create`, `3` files)
    *   Renders vendor search/`Show Archived` toolbar, role-gated CRUD triggers, and directory grid per `§6.2`.
21. **[`VendorCatalogControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/VendorCatalogControl.vb)** (`.vb`/`.Designer.vb`/`.resx`, `Create`, `3` files)
    *   Renders vendor selector + catalog grid with `ProcurementClerk`-hidden button columns and `ConcurrencyConflictForm` handling per `§6.1–§6.2`.
22. **[`AccountsPayableControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/AccountsPayableControl.vb)** (`.vb`/`.Designer.vb`/`.resx`, `Create`, `3` files)
    *   Renders AP filters, `Total Outstanding` badge, `Record Payment` trigger, `VistaStateOverlay`, and cell-level `colStatus` Fluent badges via `ApplyStatusCellStyle` per `§6.2`.
23. **[`ReorderSuggestionsControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/ReorderSuggestionsControl.vb)** (`.vb`/`.Designer.vb`/`.resx`, `Create`, `3` files)
    *   Renders `Suggestions` and `Configuration` (`Inv_Products LEFT JOIN Pur_ReorderConfigs`) tabs with `ProcurementClerk`-hidden action columns per `§6.1–§6.2`.
24. **[`PurchaseOrderEditorDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/PurchaseOrderEditorDialog.vb)** (`.vb`/`.Designer.vb`/`.resx`, `Create`, `3` files)
    *   Modal PO editor with inline-editable `Qty`/`Unit Cost` line-items grid enforcing distinct `ProductId` lines and `ConcurrencyConflictForm` recovery.
25. **[`VendorEditorDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/VendorEditorDialog.vb)** (`.vb`/`.Designer.vb`/`.resx`, `Create`, `3` files)
    *   Modal vendor create/edit dialog with `ConcurrencyConflictForm` recovery (`Show Archived` / restore stays on `VendorDirectoryControl`).
26. **[`AddCatalogProductDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/AddCatalogProductDialog.vb)** (`.vb`/`.Designer.vb`/`.resx`, `Create`, `3` files)
    *   Searchable active `Inv_Products` picker enforcing `LastUnitCost >= 0.01D`.
27. **[`RecordPaymentDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/RecordPaymentDialog.vb)** (`.vb`/`.Designer.vb`/`.resx`, `Create`, `3` files)
    *   Modal AP settlement dialog enforcing `0D < amount AndAlso amount <= Balance`, Enter/Esc shortcuts, and `ConcurrencyConflictForm` recovery.
28. **[`ReorderConfigEditDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/ReorderConfigEditDialog.vb)** (`.vb`/`.Designer.vb`/`.resx`, `Create`, `3` files)
    *   Modal `Pur_ReorderConfigs` editor mapping unconfigured `Id = 0` rows (`ConfigId = Nothing`), exposing `SafetyStock`, and handling `ConcurrencyConflictForm`.
29. **[`PriceChangeAlertsDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/PriceChangeAlertsDialog.vb)** (`.vb`/`.Designer.vb`/`.resx`, `Create`, `3` files)
    *   Modal listing unacknowledged `Pur_PriceChangeAlerts` with role-gated `Acknowledge` action.
30. **[`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1)** (`Modify` — Phase 3 / Phase 4)
    *   Executes `VISTA.Procurement.exe --preview-batch` under `AuditProfile = 'Strict'` across `41` captures (`11` screens at `1280x720` and `1920x1080`, `LoginForm` `idle`/`rotation`/`error`, `12` non-login natural-size modals, and `4` `empty`/`error` states).

#### C. Offline Unit Tests (Module Phase 2B) & Live MariaDB CUJ Tests (Phase 3)

31. **[`PurchasePriceCalculatorTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Calculators/PurchasePriceCalculatorTests.vb)** (`Create`, Phase 2B)
    *   Verifies `ComputeBatchUnitCost` and `EvaluateRetailAutoMarkup` across VAT-registered `Vatable`/`Exempt`/`ZeroRated`, non-VAT store, exact parity (`NewRetailPrice = currentRetailPrice`), and `MidpointRounding.ToEven` ties.
32. **[`ReorderCalculatorTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Calculators/ReorderCalculatorTests.vb)** & **[`ProcurementUiLayoutTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Controls/ProcurementUiLayoutTests.vb)** (`Create`, Phase 2B / Phase 4)
    *   Verifies `ComputeBaseMinimum`, `ComputeReorderPoint` (`IsSeasonalItem = False` and `True`), `ShouldTriggerReorder` (inclusive `CurrentQuantity = ReorderPoint`), `DefaultOrderQuantity` fallback, latest-suggestion suppression, and `SpendBarChartControl.ComputeChartLayout` DPI/collision invariants.
33. **[`ProcurementServiceTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Services/ProcurementServiceTests.vb)** & **[`AssemblyInfo.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/AssemblyInfo.vb)** (`Create`, Phase 2B)
    *   Annotated `<Collection("SessionContext")>` with `SessionContext.ClearSession()` in `Dispose`, testing all `6` services via in-memory `IPurchasingTransactionRunner`, `IVendorCatalogStore`, `IPurchaseOrderIntakeStore`, and `IReorderStore` doubles:
        *   *Security & Concurrency:* `SessionWriteGuard` denials (`Owner`, `Roles 5–7`, `ProcurementClerk`) and `ConcurrencyConflictException` propagation (including concurrent first-time `SaveConfigAsync` `1062` conflicts).
        *   *Vendor & Catalog (`VendorService`, `VendorProductService`):* Email/lead-time validation, `DeleteAsync` open-PO/unpaid-AP guards, `RestoreVendorAsync` / `RestoreCatalogEntryAsync`, and `>= 0.01D` catalog cost floor.
        *   *PO, Dashboard & Intake (`PurchaseOrderService`, `GoodsReceivingService`):* Distinct `ProductId` enforcement, `Draft`-only updates/deletes, `SubmitAsync` rejecting `ExpectedDeliveryDate Is Nothing` and enforcing Manila today floor, `VerifyAsync`/`CloseAsync` Net-30 independence, `GetDashboardSummaryAsync`, `GetVatConfigurationAsync`, `AcknowledgePriceAlertAsync` (`InvalidOperationException` on `0` rows), and `ReceiveGoodsAsync` rejection paths (all-zero, negative, `< 0.01D`, `HasExpiry` missing date, missing `DiscrepancyNotes`, 1-to-1 line mismatch, missing/closed period, filed VAT) plus positive outputs (`ReceivedBy`, `VatCalculator`, markup + history, active-only upsert, unsigned `ChangePercent` alerts).
        *   *AP & Reorder (`AccountsPayableService`, `ReorderService`):* `Overdue` filter, `RecordPaymentAsync` bounds and blank-notes preservation; `GenerateSuggestionsAsync` (`ExecuteUnderReorderLockAsync` commitment before unlock + timeout exception, `IsActive = 0` skip, `LastUnitCost <= 0D` exclusion, `PreferredVendorId` precedence, explicit `LeadTimeDays = 0` preservation), `AcceptSuggestionAsync` / `DismissSuggestionAsync` (`RowsAffected = 0` throws `InvalidOperationException`), and `SaveConfigAsync`.
34. **[`ProcurementCujTests.vb`](../../src/VISTA.Procurement/VISTA.Procurement.Tests/Database/ProcurementCujTests.vb)** (`Create`, Phase 3, `[Trait("Category", "CUJ")]`)
    *   Verifies CUJ 1–4 against `vista_test` alongside `ProcurementDbContractTests.vb` per [`vista_schema_ddl.md`](vista_schema_ddl.md) Items `8–9`:
        *   *Connections & Fixtures:* Runs all `VISTA.Procurement` workflows on `VISTA_TEST_CONN_PUR`; seeds `SessionContext` directly in CUJ 1 (leaving `Sys_UserAccounts` auth/rotation tests to `ProcurementDbContractTests.vb`); uses `VISTA_TEST_CONN_ADMIN` for fixture setup/teardown and cross-table verification (toggling `Pos_VatConfiguration (Id = 1)` and `FERT-001.RetailPrice`, seeding closed `Acc_FinancialPeriods`, filed `Acc_VatReturns`, soft-deleted/`0.0000`-cost `Pur_VendorProducts`, and `'Dismissed'` `Pur_ReorderSuggestions` fixtures, executing verification `SELECT`s, and running pre-/post-test `CleanupBaseline`).
        *   *End-to-End & Race Assertions:* Verifies `RowVersion` rollbacks, `ReceiveGoodsAsync` canonical check/lock order, Manila UTC round-trip date handling, `Pur_VendorProducts` `ON DUPLICATE KEY UPDATE` audit stamps (`ModifiedBy` / `ModifiedAt` non-null) with `Notes = NULL` on insert, dual-session concurrent `ReceiveGoodsAsync` (`1` succeeds, `1` fails, `1` `Pur_GoodsReceipts` and `1` `Pur_AccountsPayable` row), Net-30 `CloseAsync`, `RecordPaymentAsync`, `VendorService.DeleteAsync` + `RestoreVendorAsync` / `RestoreCatalogEntryAsync`, `ReorderService` (`ExecuteUnderReorderLockAsync`, `IsActive = 0`, `LastUnitCost > 0D`), and `2028+` sequence rollover.
        *   *`Finally` Baseline Restoration:* On `VISTA_TEST_CONN_ADMIN`, restores mutated seeded rows (`Pos_VatConfiguration`, `FERT-001.RetailPrice`, `Pur_Vendors Id IN (1, 2, 3)`, `Pur_OrderSequences`, `Acc_FinancialPeriods`) and deletes synthetic test rows in child-before-parent FK order across `Pur_*` (including `Pur_Vendors WHERE Id > 3` and `2028+` `Pur_OrderSequences`), `Inv_*` intake tables, and synthetic `Acc_VatReturns` so downstream `VISTA.Accounting.Tests -> VISTA.Inventory.Tests -> VISTA.PointOfSale.Tests` see a clean baseline.

35. **[`docs/designs/vista_procurement.md`](vista_procurement.md), [`docs/designs/vista_4app_architecture.md`](vista_4app_architecture.md), [`docs/designs/SITEMAP.md`](SITEMAP.md), [`docs/README.md`](../README.md)** (`Modify` — Phase 3)
    *   Synchronize document `Status` (`Draft` -> `Implemented`), `SITEMAP.md` summary, and [`docs/README.md`](../README.md) active indices and verified test metrics upon Phase 3 completion.

---

### Verification Plan

*   **Module Phase 2B Gate (Shared Parity, Zero-Warning Build & Offline Coverage):**
    *   Run [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1) (`Exit 0`) to verify `35/35` `Shared/` parity, strict VB.NET compiler flags, zero cross-solution `<ProjectReference>`, and compliant NuGet dependencies (`QuestPDF 2026.5.0`).
    *   Run [`scripts/build_all.ps1`](../../scripts/build_all.ps1) (`Exit 0`) to confirm `VISTA.Procurement.slnx` compiles cleanly in `Release`.
    *   Run offline unit tests (`dotnet test src/VISTA.Procurement/VISTA.Procurement.slnx --filter "Category!=CUJ" --collect:"XPlat Code Coverage"`, or [`scripts/test_all.ps1`](../../scripts/test_all.ps1)) to confirm `100%` pass (`0` skipped assertions) with Cobertura `>= 90%` branch coverage on `Calculators/` and `>= 85%` statement coverage on the `8` `Services/`.
*   **Phase 3 & Phase 4 Gates (Live MariaDB CUJ & Fluent Light `Strict` Visual Verification):**
    *   Provision `vista_test` (`vista_schema_ddl.md` `§7–§8`) and execute `scripts/test_all.ps1 -IncludeCuj` (`vista_schema_ddl.md` Items `8–9`, unmodified) to verify `100%` pass across `ProcurementDbContractTests` and `ProcurementCujTests` with a clean post-run baseline.
    *   Run [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) (`Exit 0`) under `AuditProfile = 'Strict'` across all `41` `VISTA.Procurement` captures (`1280x720`, `1920x1080`, `12` natural modals, and `4` `empty`/`error` states), and pass Layer-2 Blind Visual Critic review (`0 BLOCKER, 0 MAJOR`).
*   **Workspace & Documentation Parity Gate:**
    *   Verify [`SITEMAP.md`](SITEMAP.md) index fields, [`docs/README.md`](../README.md) active index, [`vista_4app_architecture.md`](vista_4app_architecture.md) `## Overview` status (`Draft` pre-implementation -> `Implemented` alongside `vista_procurement.md` `L4` upon Phase 3 completion), [`GEMINI.md`](../../GEMINI.md) and [`AGENTS.md`](../../AGENTS.md) (each `<= 24,000` bytes, only root `.md` files), and an empty `git status --short`.

--------------------------------------------------------------------------------

*Drafted with EGM*

--------------------------------------------------------------------------------

## Proposal Reconciliation Addendum (Groups 5–8)

Delivered by [`vista_proposal_reconciliation.md`](vista_proposal_reconciliation.md) and supersedes earlier wording in this document:

*   **Terminology:** Every visible `"Vendor"` label is now `"Supplier"` and `"Goods Receiving"` is `"Receiving"` (`ProcurementShellHelper.NormalizeScreenKey` maps legacy keys; the Owner shell redirects `"Receiving"` to `"Purchase Orders"`). SQL objects (`Pur_Vendors`, `Pur_VendorProducts`) are unchanged.
*   **Refresh removal:** `btnRefresh` is removed from all seven controls; shell-wide `F5` re-runs the active screen's refresh action.
*   **`PurchaseOrderListControl`:** adds `cboSupplier`, typed `DataGridViewColumnSortMode.Programmatic` sorting (default `OrderDate DESC`, null `ExpectedDeliveryDate` always last), a `250ms` debounced `txtSearch` (also on `VendorDirectoryControl`), and the `"Print Selected PO..."` single-PO PDF action.
*   **Audit logging:** `PO_SUBMITTED` / `PO_RECEIVED` / `PO_CANCELLED` / `VENDOR_RETURN_POSTED` / `RESTOCK_REQUEST_RESOLVED` are written to `Sys_ActivityLogs` inside the business transaction; `vista_pur` holds `INSERT` only ([`db/07_activity_logs.sql`](../../db/07_activity_logs.sql)). Shared primitives total `35`.

---

## Wave 1 Closed-Loop Procurement, Reorder & RTV Addendum (2026-12-15)

*   **Live Bell & Closed-Loop Reorder:** [`ProcurementNotificationQueryService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/ProcurementNotificationQueryService.vb) surfaces `5` live read-only categories (overdue AP, price alerts, open `Pur_RestockRequests`, live low-stock/pending suggestions, overdue pending POs). [`ReorderCalculator.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Calculators/ReorderCalculator.vb) and [`ReorderService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/ReorderService.vb) compute demand-driven reorder points (30-day POS velocity, lead time, `SafetyStock`, on-order qty, near-expiry exclusion, seasonal multiplier), sync `MinimumThreshold` to `Inv_Products`/`Inv_StockAlertConfigs`, and consolidate selected suggestions and restock requests into multi-line Draft POs via [`ReorderToPoDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/ReorderToPoDialog.vb).
*   **PO Cancellation & Supplier Boundary Traceability:** Adds `PurchaseOrderStatus.Cancelled = 6` via [`CancelPurchaseOrderDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/CancelPurchaseOrderDialog.vb) (excluded from dashboard spend and unblocking supplier archival), supplier BIR `TaxIdNumber` & `PaymentTermsDays` (`0–365`) in [`VendorService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/VendorService.vb), `SupplierInvoiceNumber` & `SupplierDeliveryReceiptNumber` in [`GoodsReceivingService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/GoodsReceivingService.vb), smart catalog defaults in [`PurchaseOrderEditorDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/PurchaseOrderEditorDialog.vb), and enriched PO / Supplier Debit Memo PDFs in [`ProcurementPdfReportExporter.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Exporting/ProcurementPdfReportExporter.vb).
*   **Return-to-Vendor (RTV):** [`VendorReturnCalculator.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Calculators/VendorReturnCalculator.vb) and [`VendorReturnService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/VendorReturnService.vb) (surfaced via [`VendorReturnDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/VendorReturnDialog.vb) and [`VendorReturnHistoryDialog.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Dialogs/VendorReturnHistoryDialog.vb)) deduct `Inv_StockBatches` (`RemainingGlCost`), emit negative `MovementType.VendorReturn` rows, credit `Pur_AccountsPayable.CreditApplied` (`ApCredit`) or cash/bank (`CashRefund`/`BankRefund`), and post balanced GL journals (`2010`/`1010`/`1020` vs. `1200`, `1150`, and `5030` rounding variance) guarded by closed-period and filed-VAT checks.

## Wave 2 Supplier Lot Traceability Addendum (2026-12-15)

*   **Supplier Lot Capture at Receiving:** [`GoodsReceivingControl.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Controls/GoodsReceivingControl.vb) (`colLotNumber`), [`GoodsReceivingService.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Services/GoodsReceivingService.vb), and [`PurchaseOrderIntakeStore.vb`](../../src/VISTA.Procurement/VISTA.Procurement/Repositories/PurchaseOrderIntakeStore.vb) capture optional `SupplierLotNumber` (`VARCHAR(64)`, trimmed/clamped) during goods receiving and persist it onto both `Pur_GoodsReceiptLines.SupplierLotNumber` and `Inv_StockBatches.SupplierLotNumber` (`124` executed unit test cases [`120` unit test methods] + `9` CUJ tests passing).
