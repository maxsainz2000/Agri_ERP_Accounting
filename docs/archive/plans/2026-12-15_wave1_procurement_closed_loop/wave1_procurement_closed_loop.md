# Wave 1 Design Specification & Execution Plan: Closed-Loop Procurement, Flexible Reorder, Return-to-Vendor & Supplier Traceability

* **Status:** `active`
* **Date:** 2026-12-15
* **Target Modules:** `db/08_procurement_closed_loop.sql`, `scripts/provision_db.ps1`, `shared-primitives/`, `VISTA.Inventory`, `VISTA.Procurement`, `VISTA.PointOfSale`, `VISTA.Accounting`
* **Archival Target (Post-Implementation):** `docs/archive/plans/YYYY-MM-DD_wave1_procurement_closed_loop/` (archive only after all 5 verification gates pass and `docs/designs/vista_*.md`, `docs/designs/SITEMAP.md`, and `docs/README.md` are synchronized)

---

## Scope & Architectural Rationale

This plan resolves the thesis professor's three Procurement architectural challenges alongside the systemic `NotificationBellControl` staleness across all four VISTA executables, without violating the 4-app zero-DLL topology, `MySqlConnector 2.6.2` `IsolationLevel.ReadCommitted` ACID model, `OptionStrict On` / `TreatWarningsAsErrors true` compiler rules, `Decimal` (`MidpointRounding.ToEven`) / `Integer` numeric invariants, or `1280×720` Fluent Light UI standards:

1. **Closed-Loop Triggers (Anti-Manual Initiation):**
   * `VISTA.Inventory` gains a `"Request Restock"` workflow (`Pur_RestockRequests`) allowing clerks/managers to push restock signals directly from `StockDashboardControl` with live stock, 30-day POS velocity, and stockout runway snapshots.
   * `VISTA.Procurement`'s `ProcurementNotificationQueryService` queries live `v_CurrentStock` + active `Pur_ReorderConfigs` + open POs, open `Pur_RestockRequests`, overdue `Submitted` PO deliveries, overdue AP, and unacknowledged cost alerts—eliminating silent `0`-alert states before manual suggestion generation.
   * `NotificationBellControl` gains guarded background auto-refresh (`StartAutoRefresh(60000, ...)`) plus `F5` and post-mutation refreshes across all four executables.
2. **Advanced, Flexible Reorder Engine & Threshold Sync:**
   * Activates `Pur_ReorderConfigs.SafetyStock` and `LeadTimeDays` and synchronizes `Pur_ReorderConfigs.MinimumThreshold` back to `Inv_Products.MinimumThreshold` (and `Inv_StockAlertConfigs.MinimumThreshold` where applicable) so Inventory and Procurement share a single threshold truth.
   * Upgrades `ReorderCalculator` and `ReorderService` to compute demand-driven reorder points using **30-day net-of-returns POS sales velocity**, **`LeadTimeDays`**, **`SafetyStock`**, **`SeasonalMultiplier`**, **on-order `Draft`/`Submitted` PO quantities**, and **near-expiry stock expiring within lead time**.
   * Replaces rigid 1-click single-line acceptance with a **Flexible PO Builder** (`ReorderToPoDialog`) where buyers review the calculation breakdown, customize supplier, quantity, unit cost, and expected delivery date, and consolidate multiple suggestions and/or Inventory restock requests into one multi-line Draft PO per supplier—while preserving free ad-hoc manual PO creation (now pre-filled with catalog `LastUnitCost` and `DefaultLeadTimeDays`).
3. **Bidirectional Lifecycle Symmetry & Supplier Boundary Traceability:**
   * Adds `PurchaseOrderStatus.Cancelled = 6` (`CancelSubmittedAsync`) so vendor-rejected `Submitted` POs no longer remain permanently trapped.
   * Adds **Return-to-Vendor (RTV / Supplier Debit Memo)** (`Pur_VendorReturns`, `Pur_VendorReturnLines`, `VendorReturnService`, `VendorReturnCalculator`) with stock batch deduction, `MovementType.VendorReturn`, `Pur_AccountsPayable` credit application (or Cash/Bank refund), Input VAT `1150` reversal, balanced GL reversal, and cross-app `VISTA.Accounting` BIR `2550M`/`2550Q`, `RELIEF SLP`, `SubLedgerReconciliation`, and AP Aging sync.
   * Captures `TaxIdNumber` and `PaymentTermsDays` on `Pur_Vendors`, `SupplierInvoiceNumber` and `SupplierDeliveryReceiptNumber` on `Pur_GoodsReceipts`, enriches the outbound PO PDF, and adds an RTV Debit Memo PDF + `SupplierCreditMemoRef` tracking.

### Explicit Out-of-Scope / Defense Pushback

* **Do NOT build a 5th external Vendor App / B2B Supplier Portal.**
  * *Defense Rationale:* VISTA is an internal LAN ERP for a single agricultural retail store. External suppliers are independent third-party businesses operating their own systems; exposing internal `vista_central` MariaDB credentials or LAN WinForms clients to external vendors violates least-privilege security boundaries. External counterparties interact with Procurement via **official boundary artifacts and external reference tracking**: enriched outbound Purchase Order PDFs, captured Supplier Sales Invoice # / Delivery Receipt # at receiving, and Return-to-Vendor Debit Memo PDFs with recorded Supplier Credit Memo reference numbers.

---

## 1. Database Migration (`db/08_procurement_closed_loop.sql`) & Provisioning (`scripts/provision_db.ps1`)

Create `db/08_procurement_closed_loop.sql` (no `USE <db>;` directive; idempotent MariaDB 10.4+ DDL) following the exact token-guard and section-marker conventions of `db/07_activity_logs.sql`.

### 1.1 Token Guard Header
Include the exact `DELIMITER $$` `BEGIN NOT ATOMIC` check validating `__VISTA_PUR_USER__`, `__VISTA_INV_USER__`, `__VISTA_POS_USER__`, and `__VISTA_ACC_USER__` are replaced before execution.

### 1.2 New Table: `Pur_RestockRequests`
```sql
CREATE TABLE IF NOT EXISTS Pur_RestockRequests (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ProductId INT NOT NULL,
    ProductName VARCHAR(255) NOT NULL,
    RequestedQuantity INT NOT NULL,
    CurrentStockSnapshot INT NOT NULL,
    AvgDailySalesSnapshot DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    EstimatedDaysToStockout DECIMAL(18,2) NULL,
    Urgency VARCHAR(16) NOT NULL,
    Reason VARCHAR(500) NOT NULL,
    Status VARCHAR(32) NOT NULL DEFAULT 'Open',
    ConvertedToPOId INT NULL,
    RequestedBy VARCHAR(64) NOT NULL,
    RequestedAt DATETIME(6) NOT NULL,
    ReviewedBy VARCHAR(64) NULL,
    ReviewedAt DATETIME(6) NULL,
    ReviewNotes VARCHAR(500) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    CONSTRAINT CHK_Pur_RestockRequests_Qty CHECK (RequestedQuantity > 0),
    KEY IX_Pur_RestockRequests_Status_RequestedAt (Status, RequestedAt DESC),
    KEY IX_Pur_RestockRequests_ProductId_Status (ProductId, Status)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
```
* Display identifier in UI/logs: `REQ-{Id:D4}` (computed in domain/UI; no extra sequence table required).
* Allowed `Urgency` values: `'Critical'`, `'High'`, `'Normal'`.
* Allowed `Status` values: `'Open'`, `'ConvertedToPO'`, `'Dismissed'`, `'Cancelled'`.

### 1.3 Idempotent Column Additions (`ALTER TABLE ... ADD COLUMN IF NOT EXISTS`)
* **`Pur_Vendors`:**
  * `TaxIdNumber VARCHAR(32) NULL`
  * `PaymentTermsDays INT NOT NULL DEFAULT 30` (validate `0 <= PaymentTermsDays <= 365` in `VendorService`)
* **`Pur_PurchaseOrders`:**
  * `CancelledBy VARCHAR(64) NULL`
  * `CancelledAt DATETIME(6) NULL`
  * `CancellationReason VARCHAR(500) NULL`
* **`Pur_GoodsReceipts`:**
  * `SupplierInvoiceNumber VARCHAR(128) NULL`
  * `SupplierDeliveryReceiptNumber VARCHAR(128) NULL`
* **`Pur_AccountsPayable`:**
  * `CreditApplied DECIMAL(18,4) NOT NULL DEFAULT 0.0000`
  * *Invariant:* `TotalAmount` retains the original gross invoice amount for historical AP Aging, while live `Balance = TotalAmount - AmountPaid - CreditApplied`.

### 1.4 New Tables: `Pur_VendorReturns` & `Pur_VendorReturnLines`
```sql
CREATE TABLE IF NOT EXISTS Pur_VendorReturns (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ReturnNumber VARCHAR(128) NOT NULL,
    GoodsReceiptId INT NOT NULL,
    PurchaseOrderId INT NOT NULL,
    VendorId INT NOT NULL,
    ReturnDate DATETIME(6) NOT NULL,
    Reason VARCHAR(64) NOT NULL,
    Notes TEXT NULL,
    SettlementMode VARCHAR(32) NOT NULL,
    SupplierCreditMemoRef VARCHAR(128) NULL,
    TotalGrossAmount DECIMAL(18,4) NOT NULL,
    TotalExVatAmount DECIMAL(18,4) NOT NULL,
    TotalVatAmount DECIMAL(18,4) NOT NULL,
    AuthorizedBy VARCHAR(64) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY UX_Pur_VendorReturns_ReturnNumber (ReturnNumber),
    KEY IX_Pur_VendorReturns_GoodsReceiptId (GoodsReceiptId),
    KEY IX_Pur_VendorReturns_VendorId_ReturnDate (VendorId, ReturnDate),
    CONSTRAINT FK_Pur_VendorReturns_GoodsReceiptId FOREIGN KEY (GoodsReceiptId) REFERENCES Pur_GoodsReceipts(Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Pur_VendorReturns_PurchaseOrderId FOREIGN KEY (PurchaseOrderId) REFERENCES Pur_PurchaseOrders(Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Pur_VendorReturns_VendorId FOREIGN KEY (VendorId) REFERENCES Pur_Vendors(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pur_VendorReturnLines (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    VendorReturnId INT NOT NULL,
    GoodsReceiptLineId INT NOT NULL,
    StockBatchId INT NOT NULL,
    ProductId INT NOT NULL,
    ProductName VARCHAR(255) NOT NULL,
    QuantityReturned INT NOT NULL,
    GrossUnitCost DECIMAL(18,4) NOT NULL,
    ExVatUnitCost DECIMAL(18,4) NOT NULL,
    VatClassification INT NOT NULL DEFAULT 0,
    GrossLineTotal DECIMAL(18,4) NOT NULL,
    VatableSalesReversal DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    VatAmountReversal DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    GlInventoryCostReversal DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    CONSTRAINT CHK_Pur_VendorReturnLines_Qty CHECK (QuantityReturned > 0),
    KEY IX_Pur_VendorReturnLines_VendorReturnId (VendorReturnId),
    KEY IX_Pur_VendorReturnLines_GoodsReceiptLineId (GoodsReceiptLineId),
    CONSTRAINT FK_Pur_VendorReturnLines_VendorReturnId FOREIGN KEY (VendorReturnId) REFERENCES Pur_VendorReturns(Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Pur_VendorReturnLines_GoodsReceiptLineId FOREIGN KEY (GoodsReceiptLineId) REFERENCES Pur_GoodsReceiptLines(Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Pur_VendorReturnLines_StockBatchId FOREIGN KEY (StockBatchId) REFERENCES Inv_StockBatches(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
```
* `ReturnNumber` format: `RTV-YYYY-NNNN` allocated via `Pur_OrderSequences` with `SeqKey = 'RTV-{year}'` under `FOR UPDATE`.
* Allowed `SettlementMode` values: `'ApCredit'`, `'CashRefund'`, `'BankRefund'`.

### 1.5 Three New Immutability Triggers (`14 -> 17` Total Triggers)
Wrap in `-- === TRIGGERS START ===` and `-- === TRIGGERS END ===`:
* `trg_Pur_VendorReturns_NoDelete` (`BEFORE DELETE ON Pur_VendorReturns` -> `SIGNAL SQLSTATE '45000'`)
* `trg_Pur_VendorReturnLines_NoUpdate` (`BEFORE UPDATE ON Pur_VendorReturnLines` -> `SIGNAL SQLSTATE '45000'`)
* `trg_Pur_VendorReturnLines_NoDelete` (`BEFORE DELETE ON Pur_VendorReturnLines` -> `SIGNAL SQLSTATE '45000'`)
*(Header `UPDATE` on `Pur_VendorReturns` remains permitted strictly in `VendorReturnService.UpdateSupplierCreditMemoRefAsync` to record/update `SupplierCreditMemoRef` & `Notes` with `RowVersion` check; financial totals are never modified.)*

### 1.6 Least-Privilege Grants (`-- === GRANTS START ===` / `-- === GRANTS END ===`)
* **`__VISTA_PUR_USER__`:**
  * `GRANT SELECT, INSERT, UPDATE ON Pur_VendorReturns TO '__VISTA_PUR_USER__'@'%';`
  * `GRANT SELECT, INSERT ON Pur_VendorReturnLines TO '__VISTA_PUR_USER__'@'%';`
  * `GRANT SELECT, UPDATE ON Pur_RestockRequests TO '__VISTA_PUR_USER__'@'%';`
  * `GRANT UPDATE ON Inv_StockBatches TO '__VISTA_PUR_USER__'@'%';`
  * `GRANT SELECT ON Pos_SalesTransactions TO '__VISTA_PUR_USER__'@'%';`
  * `GRANT SELECT ON Pos_SalesTransactionLines TO '__VISTA_PUR_USER__'@'%';`
  * `GRANT SELECT ON Pos_SalesReturns TO '__VISTA_PUR_USER__'@'%';`
* **`__VISTA_INV_USER__`:**
  * `GRANT SELECT, INSERT, UPDATE ON Pur_RestockRequests TO '__VISTA_INV_USER__'@'%';`
* **`__VISTA_ACC_USER__`:**
  * `GRANT SELECT ON Pur_RestockRequests TO '__VISTA_ACC_USER__'@'%';`
  * `GRANT SELECT ON Pur_VendorReturns TO '__VISTA_ACC_USER__'@'%';`
  * `GRANT SELECT ON Pur_VendorReturnLines TO '__VISTA_ACC_USER__'@'%';`

### 1.7 Migration Ledger & Provisioning Scripts
* End `db/08_procurement_closed_loop.sql` with:
  ```sql
  INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt)
  VALUES ('08_procurement_closed_loop.sql', UTC_TIMESTAMP(6));
  FLUSH PRIVILEGES;
  ```
* Update `scripts/provision_db.ps1`:
  * In the fresh-provision path, apply `08_procurement_closed_loop.sql` after `07_activity_logs.sql` using `Replace-VistaTokens`.
  * In `-PostRestore`, re-apply `08_procurement_closed_loop.sql` triggers (`-- === TRIGGERS START ===`..`-- === TRIGGERS END ===`) and, when `-not $ViewsAndTriggersOnly`, its grants (`-- === GRANTS START ===`..`-- === GRANTS END ===`).
* Audit `scripts/demo/prepare_demo_kit.ps1` and `scripts/qa/qa_probe.ps1` for any hardcoded migration count (`7 -> 8`), script name (`07_activity_logs.sql -> 08_procurement_closed_loop.sql`), or trigger count (`14 -> 17`), and update them if present.

---

## 2. Shared Primitives (`shared-primitives/`)

After editing files in `shared-primitives/`, run `powershell -File scripts/verify_shared_primitives.ps1 -Sync` so all four `Shared/` trees remain byte-for-byte identical (`35` canonical files, zero new files added to the manifest).

1. **`shared-primitives/Data/SchemaVersionVerifier.vb`:**
   * Bump `AppMinRequiredScript = "08_procurement_closed_loop.sql"` and `MinRequiredMigrationCount = 8`.
2. **`shared-primitives/Enums/MovementType.vb`:**
   * Add `Public Const VendorReturn As String = "VendorReturn"`.
3. **`shared-primitives/Security/ActivityLogWriter.vb`:**
   * Add constants to `ActivityActionTypes`:
     * `PO_CANCELLED = "PO_CANCELLED"`
     * `VENDOR_RETURN_POSTED = "VENDOR_RETURN_POSTED"`
     * `RESTOCK_REQUESTED = "RESTOCK_REQUESTED"`
     * `RESTOCK_REQUEST_RESOLVED = "RESTOCK_REQUEST_RESOLVED"`
4. **`shared-primitives/UI/NotificationBellControl.vb`:**
   * Add `Private _refreshTimer As System.Windows.Forms.Timer`, `Private _isEligible As Func(Of Boolean)`, and `Private _isRefreshing As Boolean`.
   * Add backward-compatible methods:
     * `Public Sub StartAutoRefresh(intervalMs As Integer, Optional isEligible As Func(Of Boolean) = Nothing)` — no-op if `UiPreviewContext.IsPreviewMode`; clamps `intervalMs >= 5000`; creates/starts `_refreshTimer` whose `Tick` checks `Not IsDisposed AndAlso Not Disposing AndAlso Not _isRefreshing AndAlso (_isEligible Is Nothing OrElse _isEligible.Invoke())` before calling `Await RefreshAsync()`.
     * `Public Sub StopAutoRefresh()` — stops and disposes `_refreshTimer` if active.
   * Guard `RefreshAsync()` with `_isRefreshing` re-entrancy protection and ensure `Dispose(Boolean)` calls `StopAutoRefresh()`.
5. **Cross-App Shell Bell Wiring (`VISTA.Procurement`, `VISTA.Inventory`, `VISTA.PointOfSale`, `VISTA.Accounting`):**
   * In each module's operational, manager, owner, and superadmin shell forms:
     * Call `_bell.StartAutoRefresh(60000, Function() Not IsDisposed AndAlso Visible AndAlso SessionContext.IsAuthenticated AndAlso Form.ActiveForm IsNot Nothing)` in `Shown` (keep preview mode clean).
     * Refresh `_bell.RefreshAsync()` on `F5` alongside active screen refresh, and after key mutations (e.g., PO submit/cancel/receive/AP pay/reorder build/RTV in Procurement; restock request/expiry/shrinkage/audit in Inventory; shift open/close via `ShiftManagementControl.ShiftStateChanged` + checkout/return/void/credit pay in POS; period close/VAT file/tax settings in Accounting).
6. **RBAC Permission Code Reuse (Zero `34`-Code Regression):**
   * Reuse existing `PermissionCodes` (`34` canonical codes) so `Sys_Permissions` / `Sys_RolePermissions` and existing RBAC unit tests require zero structural changes:
     * `PUR_PO_DRAFT`: creating/editing Draft POs, converting Reorder Suggestions / Restock Requests into Draft POs.
     * `PUR_PO_APPROVE`: Manager/SuperAdmin PO verify/close, PO cancellation (`CancelSubmittedAsync`), RTV posting (`PostVendorReturnAsync`), and Supplier Credit Memo ref updates.
     * `PUR_REORDER_MANAGE`: Manager/SuperAdmin reorder rule editing and dismissing suggestions/restock requests.
     * `VISTA.Inventory` Restock Requests: `SessionWriteGuard.AssertCanWrite(UserRole.InventoryClerk, UserRole.Manager, UserRole.SuperAdmin)` (with `INV_VIEW` / standard operational access; `Owner` strictly read-only).

---

## 3. `VISTA.Inventory`: Closed-Loop Restock Requests

### 3.1 Domain & Store (`Domain/`, `Repositories/`)
* Add `RestockUrgency` constants (`Critical = "Critical"`, `High = "High"`, `Normal = "Normal"`), `RestockRequestStatus` constants (`Open = "Open"`, `ConvertedToPO = "ConvertedToPO"`, `Dismissed = "Dismissed"`, `Cancelled = "Cancelled"`), `RestockRequest` model, and `CreateRestockRequestDto` (`ProductId`, `RequestedQuantity`, `Urgency`, `Reason`).
* Extend `IStockOperationsStore` & `StockOperationsStore`:
  * `InsertRestockRequestAsync(tx, request As RestockRequest, ct) As Task(Of Integer)`
  * `GetRestockRequestsAsync(Optional statusFilter As String = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest))`
  * `HasOpenRestockRequestForProductAsync(tx, productId As Integer, ct) As Task(Of Boolean)`
  * `CancelRestockRequestAsync(tx, requestId As Integer, expectedRowVersion As ULong, username As String, utcNow As DateTime, ct) As Task(Of Integer)` (`WHERE Id = @id AND RowVersion = @rv AND Status = 'Open'`)
  * `InsertActivityLogAsync(tx, entry As ActivityLogEntry, ct) As Task` (already present or ensure wired).

### 3.2 Service (`Services/RestockRequestService.vb`)
* Inject `IInventoryTransactionRunner`, `IInventoryCatalogStore`, `IStockOperationsStore`, `IInventoryAnalyticsStore`.
* `CreateRequestAsync(dto As CreateRestockRequestDto)`:
  * `SessionWriteGuard.AssertCanWrite(UserRole.InventoryClerk, UserRole.Manager, UserRole.SuperAdmin)`
  * Validate `RequestedQuantity > 0`, valid `Urgency`, non-empty `Reason` (`<= 500` chars).
  * Inside transaction: verify product is active and not deleted (`RowLockMode.Share`), check `HasOpenRestockRequestForProductAsync` (reject duplicate `Open` request for the same SKU with a clear actionable message referencing the open request), compute live unexpired `CurrentStockSnapshot`, 30-day net-of-returns `AvgDailySalesSnapshot`, and `EstimatedDaysToStockout`, insert into `Pur_RestockRequests`, and log `ActivityActionTypes.RESTOCK_REQUESTED` (`EntityType = "Pur_RestockRequests"`, `EntityId = id`) to `Sys_ActivityLogs`.
* `CancelRequestAsync(requestId As Integer, expectedRowVersion As ULong)`:
  * `SessionWriteGuard.AssertCanWrite(UserRole.InventoryClerk, UserRole.Manager, UserRole.SuperAdmin)`
  * Transitions `'Open' -> 'Cancelled'` (`RowsAffected = 1`, else `ConcurrencyConflictException` or `InvalidOperationException`).

### 3.3 UI (`Controls/StockDashboardControl.vb`, `Dialogs/RequestRestockDialog.vb`)
* Add a compact `"Request Restock"` button on `StockDashboardControl` toolbar (hidden for `UserRole.Owner`; disabled when no row is selected; fits within `1280×720` `Strict` layout budget without horizontal scroll).
* Add `"Restock Requests..."` item under `Export / Tools` opening a lightweight `RestockRequestsDialog` (or second tab inside `RequestRestockDialog`) showing submitted requests (`REQ-0001`, Status, Urgency, Converted PO #, Review Notes) with `"Cancel Request"` for `'Open'` rows.
* `RequestRestockDialog` (`<= 960×640`): displays read-only selected SKU's live `CurrentStock`, `30-day Avg Daily Sales`, and `Estimated Days to Stockout`, auto-selects `Urgency` (`Critical` if `CurrentStock = 0` or runway `<= 7d`, `High` if `<= MinimumThreshold` or runway `<= 14d`, else `Normal`), pre-fills recommended quantity (`Max(1, Ceiling(AvgDailySales * 14) - CurrentStock)` or `Max(1, MinimumThreshold * 2 - CurrentStock)`), and allows full user customization of `RequestedQuantity`, `Urgency`, and `Reason`.
* Register `RequestRestockDialog` in `VISTA.Inventory/Preview/PreviewHarness.vb` for `#If DEBUG --preview-batch` capture.

---

## 4. `VISTA.Procurement`: Closed-Loop Triggers, Advanced Reorder Engine & Flexible PO Builder

### 4.1 Live Notification Bell (`Services/ProcurementNotificationQueryService.vb`)
Inject `IReorderStore` (or `ReorderService`) and `PurchaseOrderService` alongside `AccountsPayableService` and `GoodsReceivingService`. Keep `GetNotificationsAsync` **strictly read-only** (never mutate DB during bell refresh) and surface 5 prioritized categories:
1. **`Critical` — Overdue Supplier Payables:** `AccountsPayableFilter.Overdue` -> `("Accounts Payable", "")`.
2. **`Critical` / `Warning` — Open Inventory Restock Requests:** `Pur_RestockRequests WHERE Status = 'Open'` (`Critical` if any request has `Urgency = 'Critical'`, else `Warning`) -> `("Suppliers & Reorder", "Reorder Suggestions")`.
3. **`Warning` — Live Low-Stock SKUs / Pending Reorder Suggestions:** Count `Pending` `Pur_ReorderSuggestions` **plus** live `v_CurrentStock` SKUs that breach active reorder thresholds and do not already have a `Pending` suggestion or open `Draft`/`Submitted` PO -> `("Suppliers & Reorder", "Reorder Suggestions")`.
4. **`Warning` — Overdue Pending Deliveries:** `Submitted` POs where `ExpectedDeliveryDate < manilaTodayStartUtc` -> `("Receiving", "")` (redirected to `"Purchase Orders"` for `Owner`).
5. **`Warning` — Unacknowledged Cost Alerts:** `GetPriceChangeAlertsAsync(True)` -> `("Receiving", "")` (redirected to `"Purchase Orders"` for `Owner`).

### 4.2 Threshold Sync & Activated Reorder Config Fields
* Activate `Pur_ReorderConfigs.SafetyStock` (`>= 0`) and `LeadTimeDays` (`>= 0`) across `ReorderStore`, `ReorderService.SaveConfigAsync`, `SaveReorderConfigRequest`, `ReorderConfigEditDialog`, and `ReorderSuggestionsControl.dgvConfigs`.
* Inside `ReorderService.SaveConfigAsync` transaction: after upserting `Pur_ReorderConfigs`, lock `Inv_Products (FOR UPDATE)` for `config.ProductId` and update `Inv_Products.MinimumThreshold = config.MinimumThreshold` (`RowVersion = RowVersion + 1`, `ModifiedBy`, `ModifiedAt`) whenever the value differs, so Procurement and Inventory thresholds stay synchronized.
* In `ReorderConfigEditDialog`, allow setting `SafetyStock`, `LeadTimeDays`, `MinimumThreshold`, `DefaultOrderQuantity`, `IsSeasonalItem`, `SeasonalMultiplier`, `PreferredVendorId`, and `IsActive`.

### 4.3 Advanced `ReorderCalculator` & `ReorderService`
* **New `IReorderStore` / `ReorderStore` Queries:**
  * `GetNetPosSales30DaysAsync(tx, windowStartUtc, windowEndUtcExclusive, ct) As Task(Of IReadOnlyDictionary(Of Integer, Integer))` — exact same net-of-returns Manila 30-day POS sales query used by `VISTA.Inventory` (`Pos_SalesTransactions` `IsVoided = 0` minus `Pos_SalesReturns`), divided by `30D` for `AvgDailySales`.
  * `GetOnOrderQuantitiesByProductAsync(tx, ct) As Task(Of IReadOnlyDictionary(Of Integer, Integer))` — `SUM(l.QuantityOrdered)` from `Pur_PurchaseOrderLines l INNER JOIN Pur_PurchaseOrders po ON po.Id = l.PurchaseOrderId WHERE po.IsDeleted = 0 AND po.Status IN (1, 2)` grouped by `l.ProductId`.
  * `GetExpiringStockByProductAsync(tx, manilaTodayStartUtc, ct) As Task(Of IReadOnlyList(Of (ProductId As Integer, QuantityRemaining As Integer, ExpiryDate As DateTime)))` — unexpired `Inv_StockBatches` with `ExpiryDate IS NOT NULL` so the calculator can exclude units expiring before `manilaTodayStartUtc.AddDays(leadTimeDays)`.
* **Pure `ReorderCalculator` Formulas (`Decimal` + `MidpointRounding.ToEven`, `>= 90%` branch coverage):**
  * `EffectiveAvailableStock = Math.Max(0L, currentQty - expiringWithinLeadTimeQty)`
  * `NetInventoryPosition = EffectiveAvailableStock + CLng(onOrderQty)`
  * `EffectiveMultiplier = If(config IsNot Nothing AndAlso config.IsSeasonalItem AndAlso config.SeasonalMultiplier > 1.0D, config.SeasonalMultiplier, 1.0D)`
  * `DemandDuringLeadTime = CInt(Math.Ceiling(avgDailySales * CDec(leadTimeDays) * EffectiveMultiplier))`
  * `StaticFloor = CInt(Math.Ceiling(CDec(baseMin) * EffectiveMultiplier))`
  * `ReorderPoint = Math.Max(StaticFloor, DemandDuringLeadTime + safetyStock)`
  * `ShouldTriggerReorder(netInventoryPosition, reorderPoint)` -> `netInventoryPosition <= CLng(reorderPoint)`
  * `ComputeSuggestedQuantity(netInventoryPosition, reorderPoint, avgDailySales, effectiveMultiplier, config)`:
    * Target cycle cover (`14` days): `targetStock = reorderPoint + CInt(Math.Ceiling(avgDailySales * 14D * effectiveMultiplier))`
    * Demand-driven need: `need = Math.Max(1, targetStock - CInt(Math.Min(CLng(Integer.MaxValue), Math.Max(0L, netInventoryPosition))))`
    * If `config IsNot Nothing AndAlso config.DefaultOrderQuantity > 0`, return `Math.Max(config.DefaultOrderQuantity, reorderPoint - CInt(Math.Min(CLng(Integer.MaxValue), netInventoryPosition)))` (or `need` when `DefaultOrderQuantity = 0`).
* **Explainable Preview DTO (`ReorderCalculationBreakdownDto`):** Return/display `CurrentStock`, `ExpiringWithinLeadTime`, `OnOrderQty`, `NetInventoryPosition`, `AvgDailySales`, `LeadTimeDays`, `SafetyStock`, `ReorderPoint`, and `SuggestedQuantity` so buyers see *why* each quantity was recommended.

### 4.4 Flexible PO Builder (`ReorderToPoDialog`) & Manual PO Smart Defaults
* **`ReorderService.ConvertToDraftPoAsync(request As ConvertReorderToPoRequest)`:**
  * Permission: `SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_PO_DRAFT, UserRole.ProcurementClerk, UserRole.Manager, UserRole.SuperAdmin)`.
  * `ConvertReorderToPoRequest`: `VendorId As Integer`, `ExpectedDeliveryDate As DateTime?`, `Notes As String`, `Lines As IReadOnlyList(Of ConvertReorderToPoLineDto)` (`ProductId`, `QuantityOrdered`, `UnitCost`, `SuggestionId As Integer?`, `RestockRequestId As Integer?`).
  * Inside one transaction:
    * Lock active `Pur_Vendors (SHARE)` and sorted active `Inv_Products (SHARE)`.
    * Lock any referenced `Pur_ReorderSuggestions (FOR UPDATE)` (assert `Status = 'Pending'`) and any referenced `Pur_RestockRequests (FOR UPDATE)` (assert `Status = 'Open'`).
    * Allocate `PO-YYYY-NNNN`, insert `PurchaseOrderStatus.Draft` PO + consolidated distinct-product lines (merging duplicate `ProductId`s if selected from both a suggestion and a restock request, or validating distinct lines).
    * Mark included suggestions `'Accepted'` (`ConvertedToPOId = po.Id`) and included restock requests `'ConvertedToPO'` (`ConvertedToPOId = po.Id`, `ReviewedBy`, `ReviewedAt`, `RowVersion + 1`), and log `RESTOCK_REQUEST_RESOLVED` to `Sys_ActivityLogs` for each resolved restock request.
  * Keep existing `AcceptSuggestionAsync(suggestionId)` working cleanly (delegating or intact for existing unit tests, with `ExpectedDeliveryDate` defaulted to `ManilaToday.AddDays(leadTimeDays)` instead of `Nothing`).
* **`ReorderService.DismissRestockRequestAsync(requestId, expectedRowVersion, reviewNotes)`:**
  * Permission: `PUR_REORDER_MANAGE` (`Manager`, `SuperAdmin`). Transitions `'Open' -> 'Dismissed'` with `RowVersion` check and logs `RESTOCK_REQUEST_RESOLVED`.
* **`ReorderSuggestionsControl` UI (`1280×720` `Strict`):**
  * Host 3 sub-tabs inside its `TabControl`: `Suggestions` (multi-select checkboxes + `"Build Draft PO..."` + `"Dismiss"`), `Inventory Requests` (displays `Pur_RestockRequests` with Urgency badge, Stock, Velocity, Runway, Reason, RequestedBy, plus `"Build Draft PO..."` and `"Dismiss"`), and `Reorder Rules` (with `SafetyStock` and `Lead (d)` columns).
* **`PurchaseOrderEditorDialog` Smart Defaults:**
  * Inject `VendorProductService` into `PurchaseOrderListControl` -> `PurchaseOrderEditorDialog`.
  * When selecting a vendor on a new PO, default `dtpExpected.Value` to `ManilaToday.AddDays(vendor.DefaultLeadTimeDays)` (freely editable).
  * When selecting a product in the line editor, auto-fill `nudCost` from `Pur_VendorProducts.LastUnitCost` if an active catalog entry exists (freely editable).

---

## 5. `VISTA.Procurement`: PO Cancellation, Return-to-Vendor (RTV) & Supplier Boundary Traceability

### 5.1 PO Cancellation (`PurchaseOrderStatus.Cancelled = 6`)
* Add `Cancelled = 6` to `PurchaseOrderStatus` enum (`Domain/PurchaseOrderStatus.vb`).
* Add `CancelledBy`, `CancelledAt`, `CancellationReason` to `PurchaseOrder` model.
* Add `PurchaseOrderService.CancelSubmittedAsync(poId As Integer, expectedRowVersion As ULong, reason As String)`:
  * `SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_PO_APPROVE, UserRole.Manager, UserRole.SuperAdmin)`
  * Validate non-empty `reason` (`<= 500` chars).
  * Inside transaction: lock `Pur_PurchaseOrders (FOR UPDATE)`, verify `RowVersion` and `Status = Submitted` (`IsDeleted = 0`), verify zero `Pur_GoodsReceipts` exist for `poId`, transition `Status = 6` (`Cancelled`), stamp `CancelledBy`/`CancelledAt`/`CancellationReason`, and log `ActivityActionTypes.PO_CANCELLED` to `Sys_ActivityLogs`.
* **Mandatory Ripple-Effect Fixes:**
  * `VendorCatalogStore.HasOpenPurchaseOrdersAsync`: change `Status < 5` to `Status IN (1, 2, 3, 4)` so `Cancelled (6)` POs do **not** block vendor archival.
  * `PurchaseOrderIntakeStore.GetDashboardSummaryAsync` (`MonthlyTrend` and `TopVendors`): change `Status >= 2` to `Status IN (2, 3, 4, 5)` so `Cancelled (6)` POs do **not** inflate spend metrics.
  * `PurchaseOrderListControl`: add `Cancelled` to `cboStatus`, render `Cancelled` with `VistaStatusTone.Danger` / muted badge, and add `"Cancel PO"` button (visible for `Manager`/`SuperAdmin` when `Status = Submitted`) opening `CancelPurchaseOrderDialog`.

### 5.2 Supplier Metadata & Receiving Boundary
* **Supplier TIN & Payment Terms:**
  * Add `TaxIdNumber As String` and `PaymentTermsDays As Integer` (`Default = 30`, valid `0..365`) to `Vendor`, `SaveVendorRequest`, `VendorCatalogStore`, `VendorService`, and `VendorEditorDialog` (validate optional BIR TIN format `^\d{3}-\d{3}-\d{3}(-\d{3}|-\d{5})?$`).
* **Receiving Supplier Invoice # & DR #:**
  * Add `SupplierInvoiceNumber As String` and `SupplierDeliveryReceiptNumber As String` to `GoodsReceipt`, `GoodsReceivingService.ReceiveGoodsAsync` (optional parameters with trim/clamp `<= 128`), and `GoodsReceivingControl` header bar.
  * In `GoodsReceivingService.ReceiveGoodsAsync`:
    * Load `Vendor` (`LOCK IN SHARE MODE`) to get `vendor.PaymentTermsDays`.
    * Set `Pur_AccountsPayable.InvoiceNumber = If(Not String.IsNullOrWhiteSpace(supplierInvoiceNumber), supplierInvoiceNumber.Trim(), receiptNumber)`.
    * Set `Pur_AccountsPayable.DueDate = utcNow.AddDays(vendor.PaymentTermsDays)`.
* **Enriched Outbound PO PDF (`ProcurementPdfReportExporter.GeneratePurchaseOrderPdf`):**
  * Add overload `GeneratePurchaseOrderPdf(po As PurchaseOrder, vendor As Vendor, vatConfig As VatConfigSnapshot)` (keeping existing 1-arg overload delegating with `Nothing, Nothing` for backward compatibility).
  * Include Buyer Name / Address / TIN (from `Pos_VatConfiguration`), Supplier Name / Contact / Phone / Email / Address / TIN / Payment Terms (`Net {PaymentTermsDays} days`), SKU & Unit columns where available, and Prepared By / Approved By signature lines.

### 5.3 Return-to-Vendor (RTV / Supplier Debit Memo)
* **Pure Calculator (`Calculators/VendorReturnCalculator.vb`, `>= 90%` branch coverage):**
  * Given `QuantityReturned`, `GrossUnitCost`, `ExVatUnitCost`, `VatClassification`, `IsVatRegistered`, `VatRate`, `BatchQuantityRemaining`, `BatchRemainingGlCost`:
    * Computes `GrossLineTotal = Round(qty * GrossUnitCost, 2, ToEven)`.
    * When `IsVatRegistered AndAlso VatClassification = VatTreatment.Vatable`: decomposes `GrossLineTotal` via `VatCalculator.ExtractVatInclusive` into `VatableSalesReversal` and `VatAmountReversal`; otherwise `VatableSalesReversal = 0D`, `VatAmountReversal = 0D`.
    * Computes `GlInventoryCostReversal`: if `qty = BatchQuantityRemaining`, takes exact `BatchRemainingGlCost` (clearing residual centavos); else `Round(qty * ExVatUnitCost, 2, ToEven)` clamped to `BatchRemainingGlCost`.
    * Computes `RoundingVariance = (GrossLineTotal - VatAmountReversal) - GlInventoryCostReversal` (if non-zero due to prior partial consumption rounding, balanced via `GlAccountCodes.AuditVariance` `5030` so `SUM(Dr) = SUM(Cr)` and `1200 Inventory = SUM(Inv_StockBatches.RemainingGlCost)` always hold).
* **Repository (`Repositories/IVendorReturnStore` & `VendorReturnStore.vb`):**
  * Queries returnable receipt lines for a PO (`Pur_GoodsReceipts`, `Pur_GoodsReceiptLines`, joined to `Inv_StockBatches` via `SourcePurchaseOrderId = @poId AND ProductId = @pid`, plus `SUM(QuantityReturned)` from `Pur_VendorReturnLines`).
  * Locks `Pur_AccountsPayable (FOR UPDATE)`, `Inv_StockBatches (FOR UPDATE, ProductId ASC, Id ASC)`, `Pur_OrderSequences ('RTV-YYYY', FOR UPDATE)`, deducts `Inv_StockBatches` (`QuantityRemaining`, `RemainingGlCost`, `RowVersion + 1`), inserts `Inv_StockMovements` (`MovementType.VendorReturn`, `-qty`, `SourceApp = "VISTA.Procurement"`), updates `Pur_AccountsPayable` (`CreditApplied`, `Balance`, `IsPaid`, `RowVersion + 1`), inserts `Pur_VendorReturns` & `Pur_VendorReturnLines`, inserts `Acc_JournalEntries`/`Lines`, and logs `ActivityActionTypes.VENDOR_RETURN_POSTED`.
* **Service (`Services/VendorReturnService.vb`):**
  * `PostVendorReturnAsync(request As PostVendorReturnRequest)`:
    * `SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_PO_APPROVE, UserRole.Manager, UserRole.SuperAdmin)`
    * Canonical lock order: `Acc_FinancialPeriods (SHARE)` -> `Acc_VatReturns` filed check (`FilingStatus < 2`) -> `Pur_GoodsReceipts (SHARE)` + `Pur_PurchaseOrders (SHARE, Status IN (3, 4, 5))` -> `Pur_AccountsPayable (FOR UPDATE)` -> `Inv_StockBatches (FOR UPDATE, ProductId ASC, Id ASC)` -> `Pur_OrderSequences ('RTV-YYYY', FOR UPDATE)` -> `Acc_JournalSequences (FOR UPDATE)`.
    * Validates `0 < qtyReturned <= Min(grLine.QuantityReceived - priorReturnedQty, batch.QuantityRemaining)`.
    * Settlement GL:
      * `'ApCredit'`: requires `ap.Balance >= totalGrossReturn`; updates `ap.CreditApplied += totalGrossReturn`, `ap.Balance -= totalGrossReturn`, `ap.IsPaid = (ap.Balance = 0D)`; posts `Dr 2010 Accounts Payable`.
      * `'CashRefund'`: posts `Dr 1010 Cash on Hand`.
      * `'BankRefund'`: posts `Dr 1020 Cash in Bank`.
      * Credits `1200 Inventory` (`totalInventoryGlReversal`) and `1150 Input VAT` (`totalVatReversal` if `> 0`), plus `5030` only if `totalRoundingVariance <> 0D`.
  * `UpdateSupplierCreditMemoRefAsync(returnId, expectedRowVersion, creditMemoRef, notes)`:
    * `SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_PO_APPROVE, UserRole.Manager, UserRole.SuperAdmin)`
    * Updates `SupplierCreditMemoRef` and `Notes` with `RowVersion` check (`RowsAffected = 1`).
* **UI & Debit Memo PDF:**
  * `VendorReturnDialog`: opened from `PurchaseOrderListControl` (`"Return to Vendor..."` enabled for `Manager`/`SuperAdmin` when `Status IN (3, 4, 5)`). Displays returnable lines (`Received`, `Prior Returned`, `Batch Avail`, editable `Return Qty`), `Reason`, `Settlement Mode` (`AP Credit` / `Cash Refund` / `Bank Refund`), optional `Supplier Credit Memo Ref`, and `Notes`.
  * `VendorReturnHistoryDialog`: opened from `PurchaseOrderListControl` (`Export / Tools -> Vendor Returns...`), listing all RTVs with `"Record Supplier Ref..."` and `"Print Debit Memo PDF..."`.
  * `ProcurementPdfReportExporter.GenerateVendorReturnDebitMemoPdf(rtv, vendor, vatConfig)` rendering a formal Supplier Debit Memo A4 PDF.

---

## 6. Mandatory Cross-App Accounting Reconciliation Sync (`VISTA.Accounting` & `VISTA.Procurement`)

To guarantee `SubLedgerReconciliation` remains at **`₱0.00` variance** and BIR `2550M`/`2550Q`, `RELIEF SLP`, and AP Aging remain accurate after any Return-to-Vendor (`Pur_VendorReturns` / `Pur_VendorReturnLines`):

1. **`src/VISTA.Accounting/VISTA.Accounting/Repositories/VatReportingStore.vb`:**
   * `GetLiveTaxPreviewScalarAsync`: subtract `Pur_VendorReturnLines.VatAmountReversal` (`Pur_VendorReturns.ReturnDate` in Manila month) from `inputVat`.
   * `GetSourcePurchasesForVatPeriodAsync`: `UNION ALL` negative purchase rows from `Pur_VendorReturnLines` (`-QuantityReturned`, `-VatableSalesReversal`, `-VatAmountReversal`, `SourceTable = 'Pur_VendorReturnLines'`).
   * `GetVatReliefPurchasesAsync`, `GetVatReliefPeriodTotalsAsync`, and `GetVatReliefMonthlyTrendAsync`: `UNION ALL` negative RTV purchase rows (`vr.ReturnNumber` as `ReferenceNumber`, `v.Name` as `PartyName`, negated `VatableSalesReversal` / `VatAmountReversal` / `GrossLineTotal`).
2. **`src/VISTA.Accounting/VISTA.Accounting/Repositories/GeneralLedgerStore.vb`:**
   * `GetSubLedgerReconciliationRawAsync`: subtract unfiled `Pur_VendorReturnLines.VatAmountReversal` (where `Pur_VendorReturns.ReturnDate < @asOfUtc` and not covered by a filed `Acc_VatReturns` row) from `unfiledInVat`.
   * `GetApAgingRawAsync`: subtract `Pur_VendorReturns` (`SettlementMode = 'ApCredit' AND ReturnDate < @asOfUtc`) per `PurchaseOrderId` alongside `Pur_AccountsPayablePayments` (`WHERE PaymentDateUtc < @asOfUtc`) so as-of AP Aging balances reconcile to `GL 2010` and `Pur_AccountsPayable.Balance`.
3. **`src/VISTA.Procurement/VISTA.Procurement/Repositories/PurchaseOrderIntakeStore.vb`:**
   * Update `GetApAgingRawAsync` identically to subtract `Pur_VendorReturns` (`SettlementMode = 'ApCredit' AND ReturnDate < @asOfUtc`) so Procurement's AP Aging PDF/screen matches Accounting's AP Aging to the centavo.

---

## 7. Ordered Implementation Checklist, Test Plan & Verification Gates

### 7.1 Implementation Sequence
1. **Database & Provisioning:** Author `db/08_procurement_closed_loop.sql`, update `scripts/provision_db.ps1` (and check `prepare_demo_kit.ps1` / `qa_probe.ps1`), and run `powershell -File scripts/provision_db.ps1 -Database vista_test -Recreate` to verify clean DDL, triggers (`17`), and grants.
2. **Shared Primitives:** Update `SchemaVersionVerifier.vb`, `MovementType.vb`, `ActivityLogWriter.vb`, `NotificationBellControl.vb`, and run `powershell -File scripts/verify_shared_primitives.ps1 -Sync`. Wire `StartAutoRefresh` + `F5`/post-mutation bell refreshes in all 4 apps.
3. **`VISTA.Inventory` Restock Requests:** Add domain/store/service/`RequestRestockDialog`/`StockDashboardControl` button + preview harness entries + unit tests.
4. **`VISTA.Procurement` Closed-Loop Reorder, PO Cancel, RTV & Supplier Boundary:** Implement live bell alerts, threshold sync, velocity/lead-time/on-order/near-expiry `ReorderCalculator` + `ReorderService`, `ReorderToPoDialog`, `PurchaseOrderEditorDialog` smart defaults, `CancelSubmittedAsync`, `Vendor` TIN/Terms, `GoodsReceiving` Invoice/DR #, `VendorReturnCalculator` + `VendorReturnService` + dialogs, and enriched PO + RTV Debit Memo PDFs.
5. **Cross-App Accounting Reconciliation Sync:** Update `VatReportingStore.vb`, `GeneralLedgerStore.vb`, and `PurchaseOrderIntakeStore.vb` for RTV VAT, RELIEF SLP, Sub-Ledger Reconciliation, and as-of AP Aging.
6. **Tests & Coverage:**
   * Pure calculator unit tests (`ReorderCalculator`, `VendorReturnCalculator`): `>= 90%` branch coverage.
   * Service unit tests (`RestockRequestService`, `ReorderService`, `PurchaseOrderService`, `GoodsReceivingService`, `VendorReturnService`, `ProcurementNotificationQueryService`): `>= 85%` statement/line coverage.
   * Live `vista_test` CUJ integration tests (`Trait Category=CUJ`):
     * End-to-end closed-loop CUJ: Inventory creates `RestockRequest` -> Procurement bell surfaces it -> buyer customizes & converts request + reorder suggestion into a single multi-line Draft PO -> submits & receives with `SupplierInvoiceNumber` & custom `PaymentTermsDays` -> posts partial `VendorReturn` (`ApCredit`) -> Accounting `SubLedgerReconciliation` reports `₱0.00` variance across `Inventory (1200)`, `AP (2010)`, and `Unfiled Net VAT (2110 - 1150)`, and BIR `2550M` + `RELIEF SLP` reflect the net Input VAT.
     * `CancelSubmittedAsync` releases vendor archival and excludes cancelled PO from dashboard spend.
7. **All 5 Mandatory Verification Gates:**
   * `powershell -File scripts/verify_shared_primitives.ps1`
   * `powershell -File scripts/build_all.ps1` (`0` errors, `0` warnings across all 4 solutions)
   * `powershell -File scripts/test_all.ps1 -IncludeCuj` (`100%` pass, `0` skipped, coverage thresholds met)
   * `powershell -File scripts/preview_ui.ps1` (`Strict` `1280×720` zero horizontal scrollbars + Layer-2 Visual Critic review of all new/modified screens & dialogs)
   * `powershell -File scripts/verify_docs_links.ps1`
8. **Living Spec Synchronization & Plan Archival (Definition of Done):**
   * Synchronize `docs/designs/vista_4app_architecture.md`, `vista_schema_ddl.md`, `vista_procurement.md`, `vista_inventory.md`, `vista_accounting.md`, `vista_design_system.md`, `docs/designs/SITEMAP.md`, and `docs/README.md` with implemented counts/contracts.
   * Move this plan to `docs/archive/plans/YYYY-MM-DD_wave1_procurement_closed_loop/` and commit atomically.
