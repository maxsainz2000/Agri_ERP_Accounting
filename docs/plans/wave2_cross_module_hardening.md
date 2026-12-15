# Wave 2 Design Specification & Execution Plan: Cross-Module Hardening (`VISTA.Accounting`, `VISTA.Inventory`, `VISTA.PointOfSale`)

* **Status:** `active`
* **Date:** 2026-12-15
* **Baseline:** Wave 1 (`eebc2b5` — `51` base tables, `22` `RowVersion` tables, `17` immutability triggers, `8` migrations, `35/35` shared primitives)
* **Target Modules:** `db/09_cross_module_hardening.sql`, `scripts/provision_db.ps1`, `shared-primitives/`, `VISTA.Accounting`, `VISTA.Inventory`, `VISTA.Procurement` (lot intake), `VISTA.PointOfSale`
* **Archival Target (Post-Implementation):** `docs/archive/plans/YYYY-MM-DD_wave2_cross_module_hardening/` (archive only after all 5 verification gates pass and `docs/designs/vista_*.md`, `docs/designs/SITEMAP.md`, and `docs/README.md` are synchronized)

---

## Scope & Architectural Rationale

Wave 2 applies the thesis professor's **4-Point ERP Evaluation Rubric** across `VISTA.Accounting`, `VISTA.Inventory`, and `VISTA.PointOfSale`, closing every remaining high-value gap with **zero new database tables, zero new database triggers, and zero database grant expansions**:

1. **`VISTA.Accounting`:**
   * **Closed-Loop Triggers:** Pre-close readiness checklist on `CloseFinancialPeriodAsync` and `CloseFiscalYearAsync` (using existing `SELECT` grants on `Pos_CashierShifts`, `Pos_PaymentIntents`, `Pur_PurchaseOrders`, `Acc_VatReturns`, and sub-ledger reconciliation), plus surfacing `Acc_TamperAuditLog` incidents and unclosed prior Manila months in `AccountingNotificationQueryService`.
   * **Bidirectional Symmetry & Bug Fix:** One-click `ReverseJournalEntryAsync` for `Adjusting` entries, plus fixing the hardcoded `LIKE '6%'` custom-expense bug in `GeneralLedgerStore.GetSubLedgerReconciliationRawAsync`.
   * **External Boundary & Auditability:** `ExternalFilingReference` (eBIRForms / eFPS confirmation #) on `Acc_VatReturns` and core Accounting `Sys_ActivityLogs` coverage.
2. **`VISTA.Inventory` (& `VISTA.Procurement` Lot Intake):**
   * **Closed-Loop & Smart Prioritization:** Smart cycle-count priority queue (`AuditPriorityCalculator` + `AuditPriorityDialog`) surfacing never-audited, overdue, high-velocity, high-shrinkage, and high-value SKUs while keeping any active SKU selectable.
   * **Bell Parity:** Align `InventoryNotificationQueryService` with `StockDashboardService` per-SKU `Inv_StockAlertConfigs.ExpiryAlertDays` and `IsAlertEnabled` (eliminating the hardcoded `30`-day lookahead).
   * **External Traceability & Disposal Certificate:** Capture optional `SupplierLotNumber` on `GoodsReceivingControl` -> `Pur_GoodsReceiptLines` -> `Inv_StockBatches`, display `SourcePurchaseOrderId` + `SupplierLotNumber` in Inventory dialogs/controls, and add a Shrinkage/Expiry Disposal PDF in `InventoryPdfReportExporter`.
3. **`VISTA.PointOfSale`:**
   * **Customer Boundary Documents & SOA Fix:** Fix the `GenerateCustomerSoaPdf` math gap by including credit-sale `Pos_SalesReturns`, and add printable Sales Return Slip / Credit Memo PDF and *Utang* Payment Receipt PDF.
   * **Overdue *Utang* Unification & Bell Deep-Link:** Align `CreditManagementControl` / `CreditManagementService` overdue classification with FIFO charge age (`>= 30d` via `GetArAgingSummaryAsync`) so partial payments never reset the overdue clock, and wire `NavigateToAsync` for `subTabKey = "Aging"`.
   * **Checkout Polish:** Surface the already-fetched `IsLowStock` indicator in `SalesCartControl` and require `ManagerOverrideDialog` when a `Cashier` applies a cart discount `> 20%` (`DiscountAuthorizedBy` recorded in `Sys_ActivityLogs.Summary`).

### Explicit Out-of-Scope / Defense Boundaries

* **No live BIR eFPS API, external bank statement feed/reconciliation engine, or BIR `.DAT` binary file exporter:** VISTA operates as a local-first LAN ERP coordinating solely through `vista_central`; tax filings and bank settlements are offline/file-based with external confirmation reference tracking.
* **No split-tender checkout or relaxing the 1-unpaid-balance *utang* rule:** Explicitly retained as intentional small agri-retail credit-risk and schema boundaries.

---

## 1. Database Migration (`db/09_cross_module_hardening.sql`) & Provisioning (`scripts/provision_db.ps1`)

Create `db/09_cross_module_hardening.sql` (no `USE <db>;` directive; idempotent MariaDB 10.4+ DDL; zero new triggers; zero new grants):

```sql
-- 09_cross_module_hardening.sql — Wave 2 additive columns & index (zero new tables/triggers/grants).

ALTER TABLE Acc_VatReturns
    ADD COLUMN IF NOT EXISTS ExternalFilingReference VARCHAR(128) NULL;

ALTER TABLE Pur_GoodsReceiptLines
    ADD COLUMN IF NOT EXISTS SupplierLotNumber VARCHAR(64) NULL;

ALTER TABLE Inv_StockBatches
    ADD COLUMN IF NOT EXISTS SupplierLotNumber VARCHAR(64) NULL;

ALTER TABLE Acc_JournalEntries
    ADD COLUMN IF NOT EXISTS ReversedJournalEntryId INT NULL;

DELIMITER $$

BEGIN NOT ATOMIC
    IF NOT EXISTS (
        SELECT 1
        FROM INFORMATION_SCHEMA.STATISTICS
        WHERE TABLE_SCHEMA = DATABASE()
          AND TABLE_NAME = 'Acc_JournalEntries'
          AND INDEX_NAME = 'IX_Acc_JournalEntries_ReversedJournalEntryId'
    ) THEN
        CREATE INDEX IX_Acc_JournalEntries_ReversedJournalEntryId
            ON Acc_JournalEntries (ReversedJournalEntryId);
    END IF;
END$$

DELIMITER ;

INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt)
VALUES ('09_cross_module_hardening.sql', UTC_TIMESTAMP(6));
```

### Provisioning & Tooling Updates
* **`scripts/provision_db.ps1`:** Apply `09_cross_module_hardening.sql` in the fresh-provision path immediately after `08_procurement_closed_loop.sql`. (Because `09_cross_module_hardening.sql` has zero triggers and zero grants, `-PostRestore` does not need extra trigger/grant extraction for it.)
* **`scripts/demo/prepare_demo_kit.ps1` & `scripts/qa/qa_probe.ps1`:** Audit for any hardcoded migration count (`8 -> 9`) or latest script name (`08_procurement_closed_loop.sql -> 09_cross_module_hardening.sql`) and update if present.

---

## 2. Shared Primitives (`shared-primitives/`)

After editing files in `shared-primitives/`, run `powershell -ExecutionPolicy Bypass -File scripts/verify_shared_primitives.ps1 -Sync` so all four `Shared/` trees stay byte-for-byte identical (`35` canonical files, `34` `PermissionCodes` unchanged).

1. **`shared-primitives/Data/SchemaVersionVerifier.vb`:**
   * Bump `AppMinRequiredScript = "09_cross_module_hardening.sql"` and `MinRequiredMigrationCount = 9`.
2. **`shared-primitives/Security/ActivityLogWriter.vb`:**
   * Add constants to `ActivityActionTypes`:
     * `GL_ADJUSTING_POSTED = "GL_ADJUSTING_POSTED"`
     * `GL_REVERSAL_POSTED = "GL_REVERSAL_POSTED"`
     * `GL_OPENING_POSTED = "GL_OPENING_POSTED"`
     * `TAX_REMITTANCE_POSTED = "TAX_REMITTANCE_POSTED"`
     * `EXPENSE_POSTED = "EXPENSE_POSTED"`
     * `PERIOD_CLOSED = "PERIOD_CLOSED"`
     * `FISCAL_YEAR_CLOSED = "FISCAL_YEAR_CLOSED"`
     * `VAT_RETURN_FILED = "VAT_RETURN_FILED"`
     * `VAT_RETURN_AMENDED = "VAT_RETURN_AMENDED"`

---

## 3. `VISTA.Accounting`: Pre-Close Readiness, Reversal Symmetry, BIR Ref #, Bell & Reconciliation Fixes

### 3.1 Pre-Close Readiness Checklist (`PeriodCloseReadinessCalculator.vb` + `GetPeriodCloseReadinessAsync`)
* **Pure Calculator (`Calculators/PeriodCloseReadinessCalculator.vb`, `>= 90%` branch coverage):**
  * Evaluates raw counts/amounts into `PeriodCloseReadinessDto` (`CanClose As Boolean`, `Blockers As IReadOnlyList(Of String)`, `Warnings As IReadOnlyList(Of String)`, plus scalar counts):
  * **Hard Blockers** (enforced inside `IncomeStatementService.CloseFinancialPeriodAsync` and `GeneralLedgerService.CloseFiscalYearAsync` — reject close with itemized `InvalidOperationException` when `Blockers.Count > 0`):
    1. Open `Pos_CashierShifts` (`Status = 1 AND OpenedAtUtc < endUtcExclusive`).
    2. Unresolved `Pos_PaymentIntents` (`Status IN (2, 5, 6)` — `PaidUnreconciled`, `RefundingUnreconciled`, `RefundingVoid` — `CreatedAt < endUtcExclusive`).
    3. Non-zero GL vs. Sub-Ledger Reconciliation variance (`GetSubLedgerReconciliationRawAsync` over the period).
  * **Advisory Warnings** (surfaced in `PeriodCloseReadinessDto` and displayed in `FinancialPeriodsDialog`, without breaking workflows that close a month before BIR filing):
    4. Unverified `Received` POs (`Pur_PurchaseOrders` `IsDeleted = 0 AND Status = 3 AND OrderDate < endUtcExclusive`).
    5. Active/expired `Pending` `Pos_PaymentIntents` (`Status = 0 AND CreatedAt < endUtcExclusive`).
    6. Unfiled BIR return (`Acc_VatReturns` `FilingStatus >= 2`) for the period.
* **Store & Services:**
  * Add `GetPeriodCloseReadinessRawAsync(startUtc, endUtcExclusive, Optional tx = Nothing, Optional ct = Nothing)` on `IGeneralLedgerStore` / `GeneralLedgerStore` (using existing `SELECT` grants on `Pos_CashierShifts`, `Pos_PaymentIntents`, `Pur_PurchaseOrders`, `Acc_VatReturns`, plus `GetSubLedgerReconciliationRawAsync`).
  * Expose `GetPeriodCloseReadinessAsync(periodId As Integer, Optional ct = Nothing) As Task(Of PeriodCloseReadinessDto)` on `IncomeStatementService`.
  * Call readiness check inside `IncomeStatementService.CloseFinancialPeriodAsync` (using period bounds) and `GeneralLedgerService.CloseFiscalYearAsync` (using fiscal year bounds), throwing `InvalidOperationException` listing all blockers when `Not readiness.CanClose`.
* **UI (`Dialogs/FinancialPeriodsDialog.vb`):**
  * Add a `"Check Readiness"` button (and automatically run readiness before confirming `"Close Selected Period"`), showing Blockers/Warnings in a clear dialog summary and blocking confirmation if any Hard Blocker exists.

### 3.2 Notification Bell Completeness (`Services/AccountingNotificationQueryService.vb`)
* Inject `ILedgerAndPeriodStore` (or expose read-only summary methods on `FinancialDashboardService`) to surface two missing triggers:
  1. **`Critical` — Receipt Tamper Incidents:** When `Acc_TamperAuditLog` has `> 0` rows -> `("Audit & Admin", "Tamper Audit")`.
  2. **`Warning` — Unclosed Prior Financial Month(s):** When `Acc_FinancialPeriods` has `PeriodType = 'Monthly' AND IsClosed = 0 AND EndDate <= manilaTodayStartUtc` -> `("Financial Statements", "Income Statement")`.

### 3.3 One-Click Reverse Journal Entry (`GeneralLedgerService.ReverseJournalEntryAsync`)
* **Domain & Store:** Add `ReversedJournalEntryId As Integer?` to `JournalEntry` and `JournalPostingDraft` (`InsertJournalEntryAsync` writes `ReversedJournalEntryId`; `GetJournalEntriesAsync` / `GetJournalEntryByIdAsync` selects it; add `HasReversalEntryAsync(tx, journalEntryId, ct)`).
* **Service (`GeneralLedgerService.ReverseJournalEntryAsync(journalEntryId As Integer, reason As String)`):**
  * Permission: `SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.ACC_GL_POST, UserRole.Accountant, UserRole.Manager, UserRole.SuperAdmin)`.
  * Validate non-empty `reason` (`<= 300` chars).
  * Inside transaction:
    * Load target JE (`LOCK IN SHARE MODE`); throw if not found.
    * Assert `target.EntryType = JournalEntryType.Adjusting` (`3`) — strictly protect operational sub-ledger JEs (`1120`/`1200`/`2010`) and closing JEs.
    * Assert `Not Await _glStore.HasReversalEntryAsync(tx, target.Id, token)` (reject double-reversal).
    * Verify open `Acc_FinancialPeriods` for reversal date (`ManilaBusinessClock.UtcNow()`).
    * Build exact swapped-Dr/Cr counter-entry (`EntryType = JournalEntryType.Adjusting`, `SourceReference = $"REV-{target.JournalNumber}"`, `ReversedJournalEntryId = target.Id`, `Description = $"Reversal of {target.JournalNumber}: {reason.Trim()}"`).
    * Insert via `InsertJournalEntryAsync` and log `ActivityActionTypes.GL_REVERSAL_POSTED` to `Sys_ActivityLogs`.
* **UI (`Controls/GeneralLedgerControl.vb`):**
  * Add `"Reverse Selected JE..."` button (visible for `Accountant`/`Manager`/`SuperAdmin`; hidden for `Owner`; enabled only when the selected JE is `Adjusting` and `Not IsReversed`). Prompts for mandatory reversal reason and refreshes grid + bell.

### 3.4 BIR External Filing Reference # (`Acc_VatReturns.ExternalFilingReference`)
* Add `ExternalFilingReference As String` (`<= 128` chars, optional trimmed) to `VatReturn`, `FileVatReturnRequest`, `AmendVatReturnRequest`, `VatReportingStore` (`SELECT`, `INSERT`, `UPDATE`), `VatReportingService.FileReturnAsync` / `AmendReturnAsync`, `VatReturnControl` (input prompt/textbox when filing or amending + display in return summary), and `QuestPdfReportExporter` / `CsvReportExporter` VAT Return exports.

### 3.5 Custom Expense Account Reconciliation Fix (`GeneralLedgerStore.GetSubLedgerReconciliationRawAsync`)
* Replace `l.AccountCode = '5020' OR (l.AccountCode LIKE '6%' AND l.AccountCode NOT IN ('6070', '6080'))` with:
  ```sql
  INNER JOIN Acc_ChartOfAccounts c ON c.AccountCode = l.AccountCode
  WHERE e.EntryType = 2
    AND e.EntryDateUtc >= @startUtc AND e.EntryDateUtc < @endUtc
  ```
  and aggregate `GlOpExp` using `CASE WHEN c.AccountType = 'Expense' AND l.AccountCode NOT IN ('5010', '5030', '6070', '6080') THEN l.Debit - l.Credit ELSE 0.00 END` so custom Expense accounts outside `6xxx` reconcile cleanly with `Acc_ExpenseRecords`.

### 3.6 Core Accounting `Sys_ActivityLogs` Coverage
* Log `GL_ADJUSTING_POSTED`, `GL_REVERSAL_POSTED`, `GL_OPENING_POSTED`, `TAX_REMITTANCE_POSTED`, `EXPENSE_POSTED`, `PERIOD_CLOSED`, `FISCAL_YEAR_CLOSED`, `VAT_RETURN_FILED`, and `VAT_RETURN_AMENDED` atomically inside each service transaction via `InsertActivityLogAsync`.

---

## 4. `VISTA.Inventory` (& `VISTA.Procurement` Lot Intake): Smart Cycle-Count Queue, Bell Expiry Parity, Traceability & Disposal PDF

### 4.1 Smart Cycle-Count Audit Prioritization (`AuditPriorityCalculator.vb` + `AuditPriorityDialog`)
* **Pure Calculator (`Calculators/AuditPriorityCalculator.vb`, `>= 90%` branch coverage):**
  * Computes `AuditPriorityItemDto` (`ProductId`, `Sku`, `ProductName`, `LastAuditedAtUtc`, `DaysSinceLastAudit`, `VelocityTier`, `StockValue`, `PriorityScore`, `PriorityReason`):
    * `Never Audited` (`+50`) or `Overdue (> 30d)` (`+35`)
    * `Fast` velocity (`+30`) / `Moderate` velocity (`+15`)
    * `Recent Shrinkage (30d)` (`+25`)
    * `High Stock Value (>= ₱10,000)` (`+15`)
  * Returns sorted descending by `PriorityScore`, then `StockValue`, then `ProductName`.
* **Service & UI (`InventoryAuditService.GetAuditPriorityQueueAsync`, `StockAuditControl.vb`, `Dialogs/AuditPriorityDialog.vb`):**
  * Add `"Suggested Audits..."` button on `StockAuditControl` (hidden for `Owner`) opening `AuditPriorityDialog` (`<= 960×640`). Selecting a row sets `cboProduct.SelectedValue = item.ProductId` (while keeping `cboProduct` freely selectable for any active SKU).
  * Register `AuditPriorityDialog` in `VISTA.Inventory/Preview/PreviewHarness.vb`.

### 4.2 Bell Expiry Parity (`Services/InventoryNotificationQueryService.vb`)
* Replace `Await _expiryService.GetExpiryMonitorBatchesAsync(30, Nothing, ct)` with `StockDashboardService.GetDashboardDataAsync(ct)`'s `ExpiredBatchCount` and `NearExpiryBatchCount` (which honor per-SKU `Inv_StockAlertConfigs.ExpiryAlertDays` and `IsAlertEnabled`), eliminating any bell-vs-dashboard count mismatch.

### 4.3 Batch PO & Supplier Lot Traceability
* **`VISTA.Procurement` Intake (`GoodsReceivingControl`, `ReceiveGoodsLineDto`, `GoodsReceiptLine`, `StockBatchInsertDto`, `GoodsReceivingService`, `PurchaseOrderIntakeStore`):**
  * Add optional `SupplierLotNumber As String` (`<= 64` chars, trimmed or `Nothing`) to `ReceiveGoodsLineDto`, `GoodsReceiptLine`, and `StockBatchInsertDto`.
  * Add compact editable `Lot #` column (`colLotNumber`) to `GoodsReceivingControl.dgvIntake` within `1280×720` `Strict` budget.
  * Persist `SupplierLotNumber` into both `Pur_GoodsReceiptLines.SupplierLotNumber` and `Inv_StockBatches.SupplierLotNumber` inside `GoodsReceivingService.ReceiveGoodsAsync`.
* **`VISTA.Inventory` Visibility:**
  * Map `SupplierLotNumber` on `StockBatch` and `ExpiryMonitorBatchDto` in `StockOperationsStore`.
  * Display `PO #{SourcePurchaseOrderId}` and `SupplierLotNumber` in `ProductDetailDialog.dgvBatches` (`Source / PO` + `Lot #`), `ExpiryMonitorControl` (`PO / Lot` column), and `ShrinkageControl` batch dropdown items.

### 4.4 Shrinkage / Expiry Disposal Certificate PDF (`Exporting/InventoryPdfReportExporter.vb`)
* Add `GenerateShrinkageDisposalPdf(records As IReadOnlyList(Of ShrinkageRecord), periodLabel As String)` via `VistaA4ReportTemplate` (columns: `Date (PHT)`, `Product`, `Batch #`, `Qty Lost`, `Unit Cost`, `Total Value`, `Reason`, `Authorized By`; summary total loss value + `Prepared By / Manager Approved By` signature lines).
* Wire `"Shrinkage / Disposal PDF..."` into `Export / Tools` on `ShrinkageControl` and `ExpiryMonitorControl`.

---

## 5. `VISTA.PointOfSale`: Customer Boundary PDFs & SOA Fix, Overdue Unification & Checkout Polish

### 5.1 Customer SOA Return Math Fix & Boundary PDFs (`Exporting/PosPdfReportExporter.vb`)
* **SOA Fix:**
  * Add `CreditReturnHistoryItem` DTO (`ReturnDate As DateTime`, `TransactionNumber As String`, `ProductName As String`, `QuantityReturned As Integer`, `RefundAmount As Decimal`, `AuthorizedBy As String`) and `IPosCreditStore.GetCreditReturnsByAccountAsync(creditAccountId, Optional limit = 100, Optional ct = Nothing)` querying `Pos_SalesReturns` joined to `Pos_SalesTransactions WHERE CreditAccountId = @id AND IsVoided = 0 AND RefundPaymentMethod = 4`.
  * Update `PosPdfReportExporter.GenerateCustomerSoaPdf(account, transactions, payments, Optional vatConfig = Nothing, Optional returns As IReadOnlyList(Of CreditReturnHistoryItem) = Nothing)` to include a **`Credit Returns / Adjustments`** section and `"Total Credit Returns"` in the summary line so `TotalCreditExtended - TotalCreditReturns - TotalPaymentsReceived == CurrentBalance` reconciles cleanly.
* **Sales Return Slip / Credit Memo PDF:**
  * Add `SalesReturnSlipDto` and `PosPdfReportExporter.GenerateSalesReturnSlipPdf(slip, vatConfig)`.
  * After `SalesReturnService.ProcessReturnAsync` succeeds in `SalesReturnDialog`, offer `"Print Return Slip?"` (`ReportPreviewDialog`) and add `"Print Return Slip..."` in `TransactionHistoryControl` for transactions with returns.
* ***Utang* Payment Receipt PDF:**
  * Add `CreditPaymentReceiptDto` and `PosPdfReportExporter.GenerateCreditPaymentReceiptPdf(receipt, vatConfig)`.
  * After `CreditManagementService.RecordPaymentAsync` succeeds in `RecordCreditPaymentDialog`, offer `"Print Payment Receipt?"` (`ReportPreviewDialog`) and add `"Print Receipt..."` in `CreditManagementControl` payment history.

### 5.2 Unify Overdue *Utang* Definition & Wire `"Aging"` Bell Deep-Link
* Update `CreditManagementService.GetCreditSummaryStats` and `CreditManagementControl.BindKpisAndGrid` to determine `isOverdue` using FIFO charge age (`AgeDays >= 30` from `GetArAgingSummaryAsync` — passed into `BindKpisAndGrid` / stored as `_overdueAccountIds As HashSet(Of Integer)`) so a partial payment never resets the 30-day overdue clock on an older unpaid charge, matching `PosNotificationQueryService` 100%.
* Update `NavigateToAsync` in `PosMainForm`, `PosManagerShellForm`, and `PosOwnerShellForm` to forward `subTabKey = "Aging"` to `CreditManagementControl.ApplyFilterPreset("Overdue")` (selecting `"Overdue (>= 30d)"`).

### 5.3 Checkout Low-Stock Indicator & High-Discount Manager Override
* **Low-Stock Badge in `SalesCartControl.BindCatalogGrid`:** Highlight rows where `item.AvailableStock > 0 AndAlso item.IsLowStock` with `VistaStatusTone.Warning` (`"Low ({qty})"`) without blocking checkout.
* **High-Discount Manager Override (`> 20%`):**
  * In `CartDiscountDialog` / `SalesCartControl`: when `SessionContext.CurrentRole = UserRole.Cashier` and computed `CartDiscountAmount > Math.Round(SubTotal * 0.20D, 2, MidpointRounding.ToEven)` (`> 20%`), require `ManagerOverrideDialog` authorization before applying the discount.
  * Carry `DiscountAuthorizedBy As String` on `CheckoutRequest` (and `HeldCartSnapshot` / `CartSnapshotJson`) and include it in `Sys_ActivityLogs.Summary` on `POS_CHECKOUT` (`Managers` / `SuperAdmins` apply directly without override).

---

## 6. Ordered Implementation Checklist, Test Plan & Verification Gates

### 6.1 Implementation Sequence
1. **Database & Provisioning:** Author `db/09_cross_module_hardening.sql`, update `scripts/provision_db.ps1` (and check `prepare_demo_kit.ps1` / `qa_probe.ps1`), and run `powershell -ExecutionPolicy Bypass -File scripts/provision_db.ps1 -Database vista_test -Recreate`.
2. **Shared Primitives:** Update `SchemaVersionVerifier.vb` and `ActivityLogWriter.vb`, then run `powershell -ExecutionPolicy Bypass -File scripts/verify_shared_primitives.ps1 -Sync`.
3. **`VISTA.Accounting`:** Implement `PeriodCloseReadinessCalculator`, pre-close checks + `FinancialPeriodsDialog` UI, bell tamper/unclosed-month alerts, `ReverseJournalEntryAsync` + UI, `ExternalFilingReference` on VAT returns, custom-expense reconciliation fix, and core `Sys_ActivityLogs` logging.
4. **`VISTA.Procurement` (Lot Intake) & `VISTA.Inventory`:** Implement `SupplierLotNumber` intake + `AuditPriorityCalculator` + `AuditPriorityDialog`, bell expiry parity, `SourcePurchaseOrderId` + `SupplierLotNumber` UI visibility, and `GenerateShrinkageDisposalPdf`.
5. **`VISTA.PointOfSale`:** Implement SOA credit-return fix, Sales Return Slip & *Utang* Payment Receipt PDFs, FIFO overdue unification + `"Aging"` deep-link, `IsLowStock` catalog badge, and `> 20%` cashier discount `ManagerOverrideDialog`.
6. **Tests & Coverage:**
   * Pure calculator unit tests (`PeriodCloseReadinessCalculator`, `AuditPriorityCalculator`): `>= 90%` branch coverage.
   * Service & exporter unit tests across Accounting, Inventory, and POS: `>= 85%` statement/line coverage.
   * Live `vista_test` CUJ integration tests (`Trait Category=CUJ`):
     * Open shift blocks period close -> closing shift unblocks period close; `ReverseJournalEntryAsync` balances GL & blocks double reversal; custom non-`6xxx` Expense account reconciles with `₱0.00` variance; BIR filing stores `ExternalFilingReference`.
     * Procurement lot intake populates `Inv_StockBatches.SupplierLotNumber` -> Inventory displays PO/Lot & exports Disposal PDF; Inventory bell matches dashboard per-SKU `ExpiryAlertDays`.
     * POS Customer SOA with credit return ties to `CurrentBalance`; partial *utang* payment preserves FIFO `30+d` overdue status; `> 20%` cashier discount requires Manager override.
7. **All 5 Mandatory Verification Gates:**
   * `powershell -ExecutionPolicy Bypass -File scripts/verify_shared_primitives.ps1`
   * `powershell -ExecutionPolicy Bypass -File scripts/build_all.ps1` (`0` errors, `0` warnings across all 4 solutions)
   * `powershell -ExecutionPolicy Bypass -File scripts/test_all.ps1 -IncludeCuj` (`100%` pass, `0` skipped, coverage thresholds met)
   * `powershell -ExecutionPolicy Bypass -File scripts/preview_ui.ps1` (`Strict` `1280×720` zero horizontal scrollbars + blind Layer-2 Visual Critic review of all new/modified screens & dialogs)
   * `powershell -ExecutionPolicy Bypass -File scripts/verify_docs_links.ps1`
8. **Living Spec Synchronization & Plan Archival (Definition of Done):**
   * Synchronize `docs/designs/vista_4app_architecture.md`, `vista_schema_ddl.md`, `vista_accounting.md`, `vista_inventory.md`, `vista_procurement.md`, `vista_pos.md`, `vista_design_system.md`, `docs/designs/SITEMAP.md`, and `docs/README.md`.
   * Archive this plan to `docs/archive/plans/YYYY-MM-DD_wave2_cross_module_hardening/` and commit atomically.
