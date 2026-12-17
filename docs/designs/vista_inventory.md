# VISTA Inventory Application & Domain Specification (`VISTA.Inventory`)

*   **Author:** Max Sainz
*   **Status:** Implemented
*   **Date:** 2026-12-09
*   **Target Solution:** [`src/VISTA.Inventory/VISTA.Inventory.slnx`](../../src/VISTA.Inventory/VISTA.Inventory.slnx)
*   **Related Specs:** [`vista_4app_architecture.md`](vista_4app_architecture.md), [`vista_schema_ddl.md`](vista_schema_ddl.md), [`vista_procurement.md`](vista_procurement.md), [`vista_design_system.md`](vista_design_system.md), [`SITEMAP.md`](SITEMAP.md)

---

## Overview

**Document 4 of 7.** `VISTA.Inventory` implements a standalone .NET 10 VB.NET Windows Forms desktop application within the four-application **VISTA** agricultural retail Enterprise Resource Planning (ERP) suite (`vista_inv` MariaDB identity over centralized `vista_central`; see [`vista_4app_architecture.md`](vista_4app_architecture.md), referred to below as the **Hub**). It serves as the system of record for product and category catalogs, retail pricing governance, stock valuation, expiration monitoring, shrinkage loss accounting, and physical cycle-count audits across the `9` `Inv_*` tables (`Inv_ProductCategories`, `Inv_Products`, `Inv_ProductPriceHistory`, `Inv_StockAlertConfigs`, `Inv_StockBatches`, `Inv_StockMovements`, `Inv_SaleCogs`, `Inv_ShrinkageRecords`, `Inv_StockAuditRecords`).

Cross-module write boundaries remain strictly partitioned: `VISTA.Procurement` inserts stock batches (`InitialGlCost`/`RemainingGlCost`) on purchase order receipts, `VISTA.PointOfSale` deducts (`GlCostDeducted`) and restores (`GlCostRestored`) unexpired batches on counter checkouts and customer returns, and `VISTA.Inventory` posts both `Acc_ExpenseRecords` (`'Shrinkage'`) and balanced double-entry GL entries (`JE-INV-YYYY`) for expiry/shrinkage write-offs (`Dr 5020 / Cr 1200`) and cycle audit variances (`5030`/`1200`, absorbing residual centavos on full batch depletion) while locking open `Acc_FinancialPeriods` and logging `SHRINKAGE_RECORDED`/`INVENTORY_AUDIT_POSTED` to `Sys_ActivityLogs` ([`db/07_activity_logs.sql`](../../db/07_activity_logs.sql)). In Phase 3 + reconciliation ([`vista_proposal_reconciliation.md`](vista_proposal_reconciliation.md)), `VISTA.Inventory` consolidates into `4` top-level sidebar tabs (`Stock Dashboard` with a Two-Row Compact KPI Band separating mutually exclusive `Critical` and `Low` counts plus `Monthly Shrinkage (PHT)`, `Products & Pricing`, `Expiry & Shrinkage` hosting [`ExpiryAndShrinkageCompositeControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/ExpiryAndShrinkageCompositeControl.vb) with `"Stock Out / Shrinkage"`, and `Stock Audit`) with `"Export / Tools"` overflow, top-bar `NotificationBellControl` ([`InventoryNotificationQueryService.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Services/InventoryNotificationQueryService.vb)), and shared `QuestPDF` valuation exports ([`InventoryPdfReportExporter.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Exporting/InventoryPdfReportExporter.vb)).

---

## The Problem

Replicating the external legacy `MerchSys.Inventory` WPF module directly into WinForms would preserve seven architectural, accounting, and usability defects documented in an external baseline inventory audit (outside this repository) and legacy service code:

1. **Inverted Velocity & Phantom Runway Forecasts:** Legacy sales velocity summed outbound stock-movement rows whose stored sign is negative, ignored customer returns, mixed UTC storage with inconsistent calendar-day math, contradicted its own zero-stock stockout contract, and fell back to lifetime batch deductions whenever recent sales were zero or negative—making dormant items appear active.
2. **Orphaned & Broken Cycle Counts:** Physical stock audits lacked a user interface, counted expired stock toward expected quantities (diverging from stock views), and inserted audit logs without updating batch quantities on hand.
3. **Silent Alert Suppression Failures:** Alert filtering omitted disabled configuration rows and fell back to product-level minimum thresholds, making low-stock alert suppression impossible, while ignoring expiration alert windows and concurrency checks.
4. **Unprotected Shrinkage & Expiry Write-Offs:** Loss write-offs omitted closed-period validation, Manager elevation (`AuthorizedBy`), GL P&L expense entries, row-level batch locks, and audit stamps while evaluating expiration against UTC midnight rather than `Asia/Manila` (`UTC+8`) business days.
5. **Naive Retail Price Edits & Weak Archive Integrity:** Product editors executed database calls directly from UI view-models, checked profitability without removing Value-Added Tax (VAT) on VAT-registered taxable items, lacked Manager approval tracking on price changes, and relied on an 8-second in-memory undo toast rather than persisted soft-deletion and reactivation.
6. **Concurrency & Timer Lifecycle Bugs:** Unguarded background refresh timers re-entered disposed view-models, unparameterized `IN (...)` string concatenation failed on empty filters and risked SQL syntax errors, and unlocked multi-step reads raced against concurrent register sales.
7. **Desktop Viewport Clipping:** The legacy Stock Dashboard rendered a `1089px` table alongside a docked right-hand detail panel inside a `1012px` content host, clipping prices, categories, and status badges at `1280×720`.

---

## Goals

*   **Manila-Aligned Valuation & Sales Velocity:** Deliver stock valuation, First-In, First-Out (FIFO) unit costing, expiry classification, and 30-day net-of-returns Point of Sale (POS) velocity without lifetime fallbacks using Manila (`UTC+8`) business-day boundaries aligned with database views.
*   **Atomic Shrinkage & Expiry Loss Accounting:** Enforce open accounting period checks, row locks, optimistic concurrency tokens, and verified Manager authorization on physical shrinkage and expired-batch write-offs paired atomically with P&L shrinkage expense entries.
*   **Integrated Physical Cycle Counts:** Provide a Stock Audit workspace where inventory clerks reconcile physical counts against unexpired stock batches with full adjustment traceability, balanced `5030`/`1200` GL variance entries on non-zero variances, and zero `Acc_ExpenseRecords` writes or Manager-elevation prompts.
*   **Centralized Catalog, Margin & Alert Controls:** Unify category and product lifecycle management under child-row and remaining-stock soft-delete guards, `Inv_Products.MinimumThreshold` editing (also synced by `VISTA.Procurement` `ReorderService.SaveConfigAsync`), VAT-adjusted margin checks on retail price updates, and effective per-product alert suppression.
*   **Modular Architecture & `1280×720` Fit:** Partition business rules into `5` pure calculators, `4` parameterized store interfaces (`6` repository files), and `7` application services + `InventoryAccessGuard` (`8`-property `InventoryServices`) feeding `4` composite desktop tabs (`Stock Dashboard`, `Products & Pricing`, `Expiry & Shrinkage` hosting [`ExpiryAndShrinkageCompositeControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/ExpiryAndShrinkageCompositeControl.vb), `Stock Audit`) and `8` module-local modal dialogs (`7` under `Dialogs/` plus `ManagerOverrideDialog` under `Forms/`) within `<= 1011px` grid budgets at `1280×720` (`100%` DPI, `35` Strict preview PNGs).

---

## Non-Goals

*   **POS Sale FIFO Deduction & Customer Returns:** Stock deduction for retail sales and return restocking operate strictly within `VISTA.PointOfSale`, never inside `VISTA.Inventory`.
*   **Unbacked Manual Stock Creation:** `VISTA.Inventory` excludes manual stock-batch intake screens that bypass `VISTA.Procurement` purchase orders; positive batch creation inside `VISTA.Inventory` occurs solely during physical cycle-count surplus reconciliation.
*   **Procurement & Payables:** Vendor management, supplier catalogs, purchase orders, Accounts Payable (AP), and reorder suggestions belong inside `VISTA.Procurement`.
*   **Period Closing & Ledger Setup:** `VISTA.Inventory` validates open periods and inserts shrinkage expenses within its database grants; period opening/closing and GL reporting belong inside `VISTA.Accounting`.
*   **Modifying Frozen Shared Primitives:** The `35` shared utilities specified in [`vista_4app_architecture.md`](vista_4app_architecture.md) remain frozen outside designated shared-primitive phases; Manila date conversion helpers specific to Inventory reside locally inside `VISTA.Inventory`.

---

## Critical User Journeys (CUJs)

### CUJ 1: Stock Dashboard Overview, Net Sales Velocity & Alert Configuration

*   **Given:** Seeded active (`IsDeleted = 0 AndAlso IsActive = True`) and non-deleted inactive products exist in `vista_central`, some with non-expired FIFO batches, some with expired batches or disabled alert configurations, and recent non-voided POS sales/returns fall within the trailing 30 Manila days.
*   **When:** An `InventoryClerk`, `Manager`, `Owner` (read-only `InventoryOwnerShellForm`), or `SuperAdmin` signs into `VISTA.Inventory.exe` (while disallowed roles `ProcurementClerk`, `Cashier`, and `Accountant` are blocked at `LoginForm` before password rotation), views **Stock Dashboard**, filters by dashboard stock, expiry, or velocity mode, opens **View Detail** on a Stock Keeping Unit (SKU), and updates alert preferences (**Alert Settings**).
*   **Then:**
    1.  The dashboard renders `7` Key Performance Indicator (KPI) summary cards in a Two-Row Compact KPI Band (`4` cards at `25%` on Row 1: **Total Active SKUs**, **Total Stock Value**, **Critical Stockout**, **Low-Stock Items**; `3` cards at `33.3%` on Row 2: **Near-Expiry Batches**, **Expired Batches**, **Monthly Shrinkage (PHT)**) and a `10`-column table fitting inside `<= 995px` with zero horizontal scrollbars at `1280×720`.
    2.  Each active SKU displays live non-expired stock, oldest FIFO cost, valuation, 30-day Manila net-of-returns POS velocity (`Dead`–`Fast`, with zero lifetime fallback), estimated days to stockout (`Critical`, `Warning`, `Ok`), stock status (`Out`, `Low`, `Normal`, `Alerts Off`), and expiry status.
    3.  **View Detail** opens `ProductDetailDialog` (batches, shrinkage history, 30-day movements) without shrinking the dashboard grid, while **Alert Settings** updates expiration lead days and enables/disables low-stock alerts without modifying product thresholds or product `RowVersion`.

### CUJ 2: Product & Category Catalog Management, Archive Restoration & Retail Pricing

*   **Given:** Non-deleted categories and products exist (some active with remaining batches including expired un-written-off stock), and VAT registration is configured in `Pos_VatConfiguration`.
*   **When:** An `InventoryClerk` or `Manager` opens **Products & Pricing**, creates or updates categories and SKUs, attempts to soft-delete a category with non-deleted children or deactivate/soft-delete a SKU with remaining batch stock, restores an archived entry under **Show Archived**, or edits an active SKU's `RetailPrice`.
*   **Then:**
    1.  Duplicate non-deleted SKUs or category names are rejected, while archived rows (`IsDeleted = 1`) release their virtual unique keys (`ActiveSku` / `ActiveName`) for reuse or explicit restoration under **Show Archived** (requiring non-deleted parent category status).
    2.  Soft-deleting a category with non-deleted child SKUs (`IsDeleted = 0`), soft-deleting a SKU with any remaining batch quantity (`QuantityRemaining > 0`, including expired batches), or toggling an active SKU with remaining stock to inactive (`IsActive = False`) is blocked with a validation error.
    3.  Threshold edits in `ProductEditorDialog` synchronize existing alert configuration rows atomically; any `InventoryClerk` edit to a non-deleted SKU's `RetailPrice` requires `ManagerOverrideDialog` authorization (`AuthorizedBy`), a non-empty `Reason`, and explicit confirmation whenever ex-VAT retail revenue falls below oldest unexpired FIFO cost—committing `Inv_Products.RetailPrice` alongside an immutable `Inv_ProductPriceHistory` record inspectable in `PriceHistoryDialog`.

### CUJ 3: Near-Expiry Monitoring & Expired Batch Write-Off

*   **Given:** Non-deleted products (active or previously deactivated) hold stock batches with expiration dates prior to today's Manila midnight (expired) and within configurable lookahead windows (`7 / 14 / 30 / 60` days), and the current Manila accounting period is open.
*   **When:** An `InventoryClerk` or `Manager` opens **Expiry Monitor**, filters by lookahead window, selects an expired batch, confirms write-off, and completes `ManagerOverrideDialog` elevation if signed in as `InventoryClerk`.
*   **Then:**
    1.  The system rejects write-off attempts on non-expired batches, closed accounting periods, unauthorized/inactive overrides, or stale concurrent batch snapshots (`RowVersion` mismatch).
    2.  Inside a single atomic transaction, the expired batch remaining quantity resets to zero, outbound movement and `"Expiry"` shrinkage records are appended with `AuthorizedBy`, and an offsetting `'Shrinkage'` P&L expense entry is posted to `Acc_ExpenseRecords`.

### CUJ 4: Physical Shrinkage Recording & Cycle-Count Audits

*   **Given:** Active products hold unexpired batches, at least one active product holds zero prior batch history and optionally requires expiration tracking (`HasExpiry = True`), and the current Manila month is open in `Acc_FinancialPeriods`.
*   **When:**
    1.  In **Shrinkage**, an `InventoryClerk` selects an active product (and optionally a specific unexpired batch), enters quantity lost, selects a loss reason (`Damage`, `Spoilage`, or `Admin Error`), enters mandatory notes, and completes `ManagerOverrideDialog` elevation (or posts directly when signed in as `Manager` or `SuperAdmin`).
    2.  In **Stock Audit**, an `InventoryClerk` selects an active SKU, reviews live expected Manila-today quantity and prior batch history status, enters physical counted quantity (plus unit cost only when finding unpriced surplus on a zero-history SKU, or expiration date when `HasExpiry = True`), and posts the count without Manager elevation.
*   **Then:**
    1.  **Shrinkage** deducts targeted or unexpired FIFO batches under row locks, posts matching movement, shrinkage, and `'Shrinkage'` GL expense records, and displays bounded shrinkage history (`200` latest rows) alongside current Manila-month total shrinkage value.
    2.  **Stock Audit** verifies that live expected stock still matches the clerk's screen snapshot (raising `ConcurrencyConflictException` if POS or Procurement modified stock mid-count), rejects `SurplusExpiryDate` when `HasExpiry = False` or negative counts, deducts unexpired FIFO shortages or inserts a positively costed surplus batch (`>= 0.01D`), and records immutable adjustment movements and `Inv_StockAuditRecords` entries with zero `Acc_ExpenseRecords` writes.

---

## Technical Plan (Architecture)

### 1. Standalone Solution Topology & Startup Lifecycle

`VISTA.Inventory` targets `src/VISTA.Inventory/` with zero cross-solution `<ProjectReference>` links or shared custom DLLs.

```text
src/VISTA.Inventory/
├── VISTA.Inventory.slnx
├── VISTA.Inventory/
│   ├── VISTA.Inventory.vbproj           (WinExe, net10.0-windows, OptionStrict On, TreatWarningsAsErrors)
│   ├── Program.vb                       (Composition root, #If DEBUG --preview-batch, SchemaVersionVerifier)
│   ├── Preview/                         (PreviewHarness.vb — #If DEBUG batch capture & sample doubles)
│   ├── InventoryServices.vb             (8-property service-bundle container [6 domain services + Notifications + Auth] wired in Program.vb)
│   ├── appsettings.Example.json         (Template: Uid=vista_inv; live appsettings.json gitignored)
│   ├── Shared/                          (35 byte-identical utilities/security/UI/exporting files from shared-primitives/)
│   ├── Domain/                          (InventoryEnums, InventoryModels, InventoryDtos, InventoryDateNormalization)
│   ├── Calculators/                     (StockValuationCalculator, ExpiryCalculator,
│   │                                     VelocityAndStockoutCalculator, RetailPricingCalculator, AuditPriorityCalculator)
│   ├── Exporting/                       (InventoryPdfReportExporter)
│   ├── Repositories/                    (InventoryStoreInterfaces, MySqlInventoryTransactionRunner,
│   │                                     InventoryCatalogStore, StockOperationsStore, InventoryAnalyticsStore, RestockRequestStore)
│   ├── Services/                        (InventoryAccessGuard, ProductCatalogService, ExpiryTrackingService, ShrinkageService,
│   │                                     InventoryAuditService, StockDashboardService, RestockRequestService, InventoryNotificationQueryService)
│   ├── Forms/                           (LoginForm, SessionTimeoutWarningForm, ConcurrencyConflictForm,
│   │                                     ManagerOverrideDialog, InventoryShellHelper, InventoryMainForm, InventoryManagerShellForm, InventoryOwnerShellForm)
│   ├── Controls/                        (StockDashboardControl, ProductManagementControl, StockAuditControl,
│   │                                     ExpiryAndShrinkageCompositeControl, ExpiryMonitorControl, ShrinkageControl)
│   └── Dialogs/                         (ProductDetailDialog, PriceHistoryDialog, ProductEditorDialog,
│                                         CategoryEditorDialog, AlertConfigDialog, RequestRestockDialog, AuditPriorityDialog)
└── VISTA.Inventory.Tests/
    ├── VISTA.Inventory.Tests.vbproj     (net10.0-windows, UseWindowsForms=true, xunit 2.9.3, coverlet 6.0.4)
    ├── AssemblyInfo.vb                  (DisableTestParallelization:=True for SessionContext isolation)
    ├── Shared/                          (9 baseline Shared primitive unit test files)
    ├── Calculators/                     (InventoryCalculatorTests.vb: >= 90% branch coverage)
    ├── Controls/                        (InventoryUiLayoutTests.vb — KPI/overlay/grid/composite layout tests)
    ├── Exporting/                       (InventoryPdfReportExporterTests.vb)
    ├── Services/                        (InventoryServiceTests.vb, RestockRequestServiceTests.vb, InventoryNotificationQueryServiceTests.vb: >= 85% statement coverage)
    ├── Wave2InventoryHardeningTests.vb  (Wave 2 lot visibility, AuditPriorityCalculator & disposal PDF tests)
    └── Database/                        (InventoryDbContractTests.vb & InventoryCujTests.vb: Trait Category=CUJ)
```

*   **Hub Inheritance & Module Deltas:** Compiler flags (`OptionStrict On`, `OptionExplicit On`, `OptionCompare Binary`, `TreatWarningsAsErrors`), NuGet packages (`MySqlConnector 2.6.2`, `Konscious.Security.Cryptography.Argon2 1.3.0`, `QuestPDF 2026.5.0`), the `35` `shared-primitives/` files (including `ManilaBusinessClock`, `SessionWriteGuard`, `PermissionCodes`, `DbConnectionFactory`, `DeadlockRetryHelper`, `UiThemePalette`, `DataGridViewAntiSlopExtensions`, `VistaDpiHelper`, `VistaControlStyling`, `VistaSurfacePrimitives`, `VistaLayoutAuditor`, `NotificationItemDto`, `NotificationBellControl`, `ReportPreviewDialog`, `VistaA4ReportTemplate`, and `DatabaseConstraintHelper`), Argon2id credential policy, and `LoginForm` locking rules inherit directly from Hub `§1`, `§5`, and `§7` and [`vista_design_system.md`](vista_design_system.md). `ManagerOverrideDialog` resides in module-local `Forms/` per Hub `§7` and Hub Delivery Item `14` (returning verified `AuthorizedBy As String` on `DialogResult.OK`). `VISTA.Inventory` adds `appsettings.Example.json` defaults (`Uid=vista_inv`, `VistaApp:AppName="VISTA.Inventory"`).
*   **Startup, Auth, Idle Lock & Timer Lifecycle (`Program.vb`, `Preview/PreviewHarness.vb`, `InventoryMainForm`, `InventoryManagerShellForm`, `InventoryOwnerShellForm`, `StockDashboardControl`, `ExpiryAndShrinkageCompositeControl`, `ExpiryMonitorControl`):**
    1.  `#If DEBUG --preview-batch=<manifest.json>` in `Program.vb` delegates to `Preview/PreviewHarness.vb` (`VistaLayoutAuditor.RunBatch`) under `HighDpiMode.DpiUnaware` (`AuditProfile = 'Strict'`), capturing `35` PNGs (`20` preview keys): `9` main screens (`InventoryMainForm`, `InventoryManagerShellForm`, `InventoryOwnerShellForm`, and `6` hosted `UserControl`s — `18` PNGs at `1280×720` and `1920×1080`), `LoginForm` (`idle`, `rotation`, `error` natural-size), all `10` natural-size non-login modal dialogs (`<= 960×640`), and `4` `empty`/`error` `VistaStateOverlay` states (`StockDashboardControl`, `ExpiryMonitorControl`) under frozen `ManilaBusinessClock` (`2026-12-02T06:00:00Z`) with `0` Layer-1 violations.
    2.  Otherwise startup enables `HighDpiMode.PerMonitorV2`, invokes synchronous `SchemaVersionVerifier.VerifyAsync(...).GetAwaiter().GetResult()` (`AppMinRequiredScript = "09_cross_module_hardening.sql"`, `MinRequiredMigrationCount = 9`, exiting `2` on missing-table `Error 1146` `ER_NO_SUCH_TABLE` or schema mismatch), and presents `LoginForm`. Immediately after `AuthenticationService.AuthenticateAsync` and before forced first-login password rotation (`LastPasswordChangeAt IS NULL`), `LoginForm` verifies `SessionContext.CurrentRole` is in `{Manager (1), Owner (2), SuperAdmin (3), InventoryClerk (5)}`, clearing session state and blocking `Roles 4, 6, 7`, then routes to `InventoryMainForm` (`InventoryClerk`), `InventoryManagerShellForm` (`Manager`, `SuperAdmin`), or strictly read-only `InventoryOwnerShellForm` (`Owner`).
    3.  Each role shell binds `WinFormsIdleMonitor` (`20`-minute idle timeout / `60`-second warning countdown), `ConnectionHealthMonitor` (`15`-second heartbeat), shell-wide `F5` `ProcessCmdKey` refresh, `_bell.StartAutoRefresh(60000, ...)` (plus `DataMutated` bell refresh), and **one** UI-thread `System.Windows.Forms.Timer` (`Interval = 60,000 ms`) with an active-refresh re-entrancy guard. The shell timer refreshes asynchronously only when `StockDashboardControl` is active or `ExpiryAndShrinkageCompositeControl.IsExpiryMonitorActive = True` (`ExpiryMonitorControl` sub-tab active — never refreshing `ShrinkageControl`) and no modal or idle-warning dialog is open (triggered immediately on tab switches and post-mutation completion, and stopped/disposed on `FormClosed`). Both auto-refreshed controls own a cancellable `CancellationTokenSource` cancelled and disposed on tab switch, idle lock, sign-out, and `FormClosed` (swallowing `OperationCanceledException` and verifying control disposal state before binding grids). On idle unlock under a different `(Username, UserRole)`, `LoginForm` re-verifies the 4-role gate and `Program.vb` closes the prior shell, discards unsaved edits, and opens the shell form matching the newly authenticated role.

---

### 2. Domain Enums, Entity Models & Module DTOs (`Namespace VISTA.Inventory.Domain`)

Shared enums (`UserRole`, `VatTreatment`, `MovementType`) reside in `Global.VISTA.Shared.*` (Hub `§7`). All `RowVersion` concurrency tokens use `ULong` (`BIGINT UNSIGNED`), monetary values use `Decimal`, and stock counts use `Integer`.

#### 2.1 Module Enums & Allowed Constants (`InventoryEnums.vb`)

```vb
Public Enum RowLockMode
    None = 0
    Share = 1
    ForUpdate = 2
End Enum

Public Enum VelocityTier
    Dead = 0
    Slow = 1
    Moderate = 2
    Fast = 3
End Enum

Public Enum StockoutRiskLevel
    Ok = 0
    Warning = 1
    Critical = 2
End Enum

Public Enum ExpiryBucket
    Ok = 0
    NearExpiry = 1
    Expired = 2
End Enum

Public Enum DashboardFilterMode
    All = 0
    LowOrOut = 1
    NearExpiry = 2
    Expired = 3
    VelocityFast = 4
    VelocityModerate = 5
    VelocitySlow = 6
    VelocityDead = 7
    Critical = 8
End Enum

Public NotInheritable Class RestockUrgency
    Public Const Critical As String = "Critical"
    Public Const High As String = "High"
    Public Const Normal As String = "Normal"
End Class

Public NotInheritable Class RestockRequestStatus
    Public Const Open As String = "Open"
    Public Const ConvertedToPO As String = "ConvertedToPO"
    Public Const Dismissed As String = "Dismissed"
    Public Const Cancelled As String = "Cancelled"
End Class

Public NotInheritable Class ShrinkageReasons
    Public Shared ReadOnly Allowed As IReadOnlyList(Of String) =
        New String() {"Damage", "Spoilage", "Admin Error"}
End Class
```

*(Note: `"Expiry"` is intentionally omitted from `ShrinkageReasons.Allowed` for manual shrinkage submissions; `"Expiry"` rows are written exclusively by `ExpiryTrackingService.WriteOffExpiredBatchAsync`.)*

#### 2.2 Table-Mapped Entities & `RowVersion` Alignment (`Inv_*` Domain Models)

Exact column definitions reside in [`vista_schema_ddl.md`](vista_schema_ddl.md) `§2.2`, `§2.4`, and `§2.6`. `Inv_StockMovements` and `Acc_ExpenseRecords` use dedicated `§2.3` Data Transfer Objects (DTOs) (`Inv_SaleCogs` is granted `SELECT` in Data Definition Language (DDL) `§6` but is unqueried by `VISTA.Inventory`). Within `VISTA.Inventory`, `MinimumThreshold` is edited on `Inv_Products` (`Inv_StockAlertConfigs.MinimumThreshold` is synchronized forward); `VISTA.Procurement` Wave 1 `ReorderService.SaveConfigAsync` also syncs `MinimumThreshold` to `Inv_Products`/`Inv_StockAlertConfigs`.

| Model Class | MariaDB Table | Concurrency Token | Properties, Lifecycle & Joined Projections |
| :--- | :--- | :--- | :--- |
| **`ProductCategory`** | `Inv_ProductCategories` | `RowVersion As ULong` | `Id`, `Name`, `Description`, Soft-delete & Audit columns (`IsDeleted`, `DeletedBy`, `DeletedAt`, `CreatedBy`, `CreatedAt`, `ModifiedBy`, `ModifiedAt`) |
| **`Product`** | `Inv_Products` | `RowVersion As ULong` | `Id`, `Name`, `Sku`, `CategoryId`, `CategoryName` *(joined)*, `Description`, `RetailPrice`, `Unit`, `HasExpiry`, `DefaultVatTreatment`, `MinimumThreshold`, `IsActive`, Soft-delete & Audit columns |
| **`ProductPriceHistoryEntry`** | `Inv_ProductPriceHistory` | **None** *(append-only)* | `Id`, `ProductId`, `ProductName` *(joined)*, `OldPrice`, `NewPrice`, `ChangedAt`, `ChangedBy`, `AuthorizedBy`, `Reason` |
| **`StockAlertConfig`** | `Inv_StockAlertConfigs` | `RowVersion As ULong` | `Id`, `ProductId`, `ProductName` *(joined)*, `ExpiryAlertDays`, `IsAlertEnabled`, Audit columns *(optional `ProductMinimumThreshold` read-only display copied from `p.MinimumThreshold`)*. Unconfigured `LEFT JOIN` defaults: `Id = 0`, `RowVersion = 0UL`, `ExpiryAlertDays = 30`, `IsAlertEnabled = True`. |
| **`StockBatch`** | `Inv_StockBatches` | `RowVersion As ULong` | `Id`, `ProductId`, `QuantityReceived`, `QuantityRemaining`, `UnitCost`, `InitialGlCost`, `RemainingGlCost`, `ReceiptDate`, `ExpiryDate`, `SupplierLotNumber`, `SourceApp`, `SourcePurchaseOrderId`, Audit columns |
| **`ShrinkageRecord`** | `Inv_ShrinkageRecords` | **None** *(append-only)* | `Id`, `ProductId`, `ProductName` *(joined)*, `StockBatchId`, `QuantityLost`, `UnitCost`, `TotalValue`, `Reason`, `Notes`, `RecordedDate`, `CreatedBy`, `CreatedAt`, `AuthorizedBy` |
| **`StockAuditRecord`** | `Inv_StockAuditRecords` | **None** *(append-only)* | `Id`, `ProductId`, `ProductName` *(joined)*, `ExpectedQuantity`, `PhysicalCount`, `Variance`, `GlCostAdjusted`, `Reason`, `Notes`, `PerformedBy`, `AuditedAt`, `CreatedBy`, `CreatedAt` |
| **`RestockRequest`** | `Pur_RestockRequests` | `RowVersion As ULong` | `Id`, `ProductId`, `ProductName`, `RequestedQuantity`, `CurrentStockSnapshot`, `AvgDailySalesSnapshot`, `EstimatedDaysToStockout`, `Urgency`, `Reason`, `Status`, `ConvertedToPOId`, `RequestedBy`, `RequestedAt`, `ReviewedBy`, `ReviewedAt`, `ReviewNotes`, `RowVersion`, `DisplayCode` |

*   **`Product.IsActive` vs. `IsDeleted` Semantics:** Virtual generated MariaDB columns `ActiveSku` (on `Inv_Products`) and `ActiveName` (on `Inv_ProductCategories`) evaluate to `NULL` when `IsDeleted = 1`, ensuring unique database constraints enforce uniqueness strictly across non-deleted rows (`IsDeleted = 0`). `IsActive = False` (while `IsDeleted = 0`) marks a discontinued catalog SKU that retains its `ActiveSku` key (`ProductManagementControl.Status = "Inactive"` vs. `"Active"`), is blocked from toggling off whenever batches hold `QuantityRemaining > 0`, and is omitted from `StockDashboardControl`, `InventoryAuditService`, `ShrinkageService`, and `v_CurrentStock`; `IsDeleted = 1` (`"Archived"`) frees `ActiveSku`/`ActiveName` for reuse and appears only under **Show Archived** for explicit `Restore*Async` recovery.

#### 2.3 Module DTOs, Requests & Date Normalization (`Domain/InventoryDtos.vb`, `Domain/InventoryDateNormalization.vb`)

| Category / Type | Properties & Validation / Projection Notes |
| :--- | :--- |
| **Catalog, Pricing & Alert Requests** | |
| `SaveCategoryRequest` | `Name As String`, `Description As String`. |
| `SaveProductRequest` | `Name As String`, `Sku As String`, `CategoryId As Integer`, `Description As String`, `RetailPrice As Decimal`, `Unit As String`, `HasExpiry As Boolean`, `DefaultVatTreatment As VatTreatment`, `MinimumThreshold As Integer`, `IsActive As Boolean`, `PriceChangeReason As String`, `AuthorizedBy As String`. |
| `SaveAlertConfigRequest` | `ProductId As Integer`, `ExpiryAlertDays As Integer`, `IsAlertEnabled As Boolean`, `ExpectedConfigRowVersion As ULong?` *(edits preferences only; `MinimumThreshold` lives on `Inv_Products`)*. |
| `VatConfigSnapshot` | `IsVatRegistered As Boolean`, `VatRate As Decimal` *(decimal fraction, e.g., `0.12D` for 12% VAT)*. |
| **Operations, Movements, Expenses & Audit** | |
| `WriteOffExpiredBatchRequest` | `ProductId As Integer`, `BatchId As Integer`, `ExpectedBatchRowVersion As ULong`, `Notes As String`, `AuthorizedBy As String`. |
| `RecordShrinkageRequest` | `ProductId As Integer`, `StockBatchId As Integer?`, `ExpectedBatchRowVersion As ULong?`, `QuantityLost As Integer`, `Reason As String`, `Notes As String`, `AuthorizedBy As String`. |
| `AuditPreparationDto` | `ProductId As Integer`, `ExpectedQuantity As Integer`, `LatestRecordedUnitCost As Decimal?`, `HasExpiry As Boolean`, `HasPriorBatchHistory As Boolean`. |
| `StockCountSubmission` | `ProductId As Integer`, `ExpectedSystemQuantity As Integer`, `PhysicalCount As Integer`, `Reason As String` *(defaults to `"Stock Count"`)*, `SurplusUnitCost As Decimal?`, `SurplusExpiryDate As DateTime?`, `Notes As String`. |
| `StockMovementInsertDto` | `ProductId As Integer`, `MovementType As String`, `Quantity As Integer`, `OccurredAt As DateTime`, `SourceApp As String`, `CreatedBy As String`, `CreatedAt As DateTime`. |
| `ExpenseRecordInsertDto` | `RecordDate As DateTime`, `Description As String` *(formatted `"{Reason} write-off: {ProductName} (x{QuantityLost})"`)*, `Amount As Decimal`, `SourceReferenceId As Integer` *(inserted `Inv_ShrinkageRecords.Id`)*, `CreatedBy As String`, `CreatedAt As DateTime` *(binds constant `'Shrinkage'` category and `'VISTA.Inventory'` source app inside `StockOperationsStore.InsertExpenseRecordAsync`)*. |
| **Calculators, Dashboard, Detail & Expiry** | |
| `StockValuationResult` | `CurrentStock As Integer`, `TotalStockValue As Decimal`, `WeightedAverageUnitCost As Decimal`, `FifoOldestUnitCost As Decimal` *(all zero/`0D` when out of stock)*. |
| `VelocityClassificationResult` | `AvgDailySales As Decimal`, `Tier As VelocityTier`. |
| `StockoutForecastResult` | `EstimatedDaysUntilStockout As Decimal?`, `EstimatedStockoutDate As DateTime?` *(Manila calendar `.Date`, `DateTimeKind.Unspecified`)*, `RiskLevel As StockoutRiskLevel`. |
| `RetailMarginCheckResult` | `IsBelowCost As Boolean`, `ExVatRetailPrice As Decimal`, `FifoUnitCost As Decimal`, `UnitMargin As Decimal`. |
| `ProductDashboardRowDto` | `ProductId As Integer`, `Sku As String`, `ProductName As String`, `CategoryName As String`, `CurrentStock As Integer`, `Unit As String`, `RetailPrice As Decimal`, `AverageUnitCost As Decimal`, `FifoOldestUnitCost As Decimal`, `StockValue As Decimal`, `MinimumThreshold As Integer`, `ExpiryAlertDays As Integer`, `IsAlertEnabled As Boolean`, `HasExpiry As Boolean`, `VelocityTier As VelocityTier`, `AvgDailySales As Decimal`, `DaysUntilStockout As Decimal?`, `StockoutRisk As StockoutRiskLevel`, `StockStatus As String` *(`"Alerts Off"` \| `"Out"` \| `"Low"` \| `"Normal"`)*, `ExpiryBucket As ExpiryBucket`. |
| `StockDashboardDto` | `TotalActiveProducts As Integer`, `TotalStockValue As Decimal`, `CriticalStockCount As Integer`, `LowStockCount As Integer`, `NearExpiryBatchCount As Integer`, `ExpiredBatchCount As Integer`, `MonthlyShrinkageValue As Decimal`, `Products As IReadOnlyList(Of ProductDashboardRowDto)`. |
| `ProductDetailDto` | `Product As Product`, `CurrentStock As Integer`, `StockValue As Decimal`, `StockBatches As IReadOnlyList(Of StockBatch)`, `ShrinkageHistory As IReadOnlyList(Of ShrinkageRecord)`, `RecentMovements As IReadOnlyList(Of StockMovementRowDto)`. |
| `StockMovementRowDto` | `Id As Integer`, `OccurredAt As DateTime`, `MovementType As String`, `Quantity As Integer`, `SourceApp As String`, `CreatedBy As String` *(detail projection for `ProductDetailDto`; intentionally omits `ProductId` and `CreatedAt`)*. |
| `ExpiryCandidateRow` | `BatchId As Integer`, `ProductId As Integer`, `ProductName As String`, `Sku As String`, `Unit As String`, `QuantityRemaining As Integer`, `UnitCost As Decimal`, `ReceiptDate As DateTime`, `ExpiryDate As DateTime`, `SupplierLotNumber As String`, `SourcePurchaseOrderId As Integer?`, `RowVersion As ULong`. |
| `ExpiryMonitorBatchDto` | `BatchId As Integer`, `ProductId As Integer`, `ProductName As String`, `Sku As String`, `Unit As String`, `QuantityRemaining As Integer`, `UnitCost As Decimal`, `AtRiskValue As Decimal`, `ReceiptDate As DateTime`, `ExpiryDate As DateTime`, `DaysUntilExpiry As Integer`, `ExpiryBucket As ExpiryBucket`, `SupplierLotNumber As String`, `SourcePurchaseOrderId As Integer?`, `RowVersion As ULong`. |
| `CreateRestockRequestDto` / `AuditPriorityInputItem` / `AuditPriorityItemDto` | Wave 1–2 DTOs for `RestockRequestService` (`Pur_RestockRequests`) and `AuditPriorityCalculator` / `InventoryAuditService.GetAuditPriorityQueueAsync`. |

*   **Date Normalization Helper (`Domain/InventoryDateNormalization.vb`):** Wraps frozen `ManilaBusinessClock` locally without modifying `Shared/`. Enforces `DateTimeKind.Utc` via `EnsureUtc` (`ArgumentException` otherwise) on UTC database parameters, derives `ManilaToday` via `ManilaBusinessClock.TodayManila`, converts UTC timestamps to `Asia/Manila` (`UTC+8`) calendar dates (`ToManilaDate`) for display and `DaysUntilExpiry` subtraction, exposes `GetManilaTodayStartUtc()` (`ManilaBusinessClock.GetDayBoundsUtc(ManilaToday).StartUtc`, matching `v_CurrentStock` and `v_InventoryValuation`), `GetManilaNextDayStartUtc()` (`GetManilaTodayStartUtc().AddDays(1)`), and `GetManilaMonthStartUtc()` (`ManilaBusinessClock.GetDayBoundsUtc` for day `1` of `ManilaToday`), and normalizes `DateTimePicker` inputs via `NormalizeManilaCalendarDateToUtcStart` (`ManilaBusinessClock.GetDayBoundsUtc(d.Date).StartUtc`).

---

### 3. Store Interfaces, `MySqlConnector 2.6.2` Data Access & Concurrency

Store implementations open connections via `DbConnectionFactory.OpenConnectionAsync()` (`SET time_zone = '+00:00';`, `UseAffectedRows=True`, `DefaultCommandTimeout=10`) and map readers using `Shared/Data/MySqlReaderExtensions` (`GetUtcDateTime`, `GetNullableUtcDateTime`, `GetUInt64Safe`, `GetDecimalSafe`, etc., Hub `§7`). `MySqlInventoryTransactionRunner` wraps write units of work in `DeadlockRetryHelper` (`5` total attempts / `4` retries on `1213` deadlock / `1205` lock-wait timeout) and `IsolationLevel.ReadCommitted`, while `DatabaseConstraintHelper` translates MariaDB `1062` (duplicate unique key) and `1451`/`1452` (foreign-key restriction).

```vb
' Repositories/InventoryStoreInterfaces.vb
Public Interface IInventoryTransaction
    Inherits IAsyncDisposable
End Interface

Public Interface IInventoryTransactionRunner
    Function RunInTransactionAsync(Of T)(
        work As Func(Of IInventoryTransaction, CancellationToken, Task(Of T)),
        Optional ct As CancellationToken = Nothing) As Task(Of T)
    Function RunInTransactionAsync(
        work As Func(Of IInventoryTransaction, CancellationToken, Task),
        Optional ct As CancellationToken = Nothing) As Task
End Interface

Public Interface IInventoryCatalogStore
    Function GetCategoriesAsync(includeDeleted As Boolean, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductCategory))
    Function GetCategoryByIdAsync(id As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of ProductCategory)
    Function HasNonDeletedProductsInCategoryAsync(tx As IInventoryTransaction, categoryId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
    Function InsertCategoryAsync(tx As IInventoryTransaction, category As ProductCategory, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function UpdateCategoryAsync(tx As IInventoryTransaction, category As ProductCategory, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function SoftDeleteCategoryAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function RestoreCategoryAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function GetProductsAsync(includeDeleted As Boolean, Optional categoryId As Integer? = Nothing, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Product))
    Function GetProductByIdAsync(id As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Product)
    Function HasRemainingStockForProductAsync(tx As IInventoryTransaction, productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
    Function InsertProductAsync(tx As IInventoryTransaction, product As Product, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function UpdateProductAsync(tx As IInventoryTransaction, product As Product, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function SoftDeleteProductAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function RestoreProductAsync(tx As IInventoryTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function SyncExistingAlertConfigMinimumThresholdAsync(tx As IInventoryTransaction, productId As Integer, minimumThreshold As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task
    Function InsertProductPriceHistoryAsync(tx As IInventoryTransaction, productId As Integer, oldPrice As Decimal, newPrice As Decimal, changedBy As String, authorizedBy As String, reason As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task
    Function GetPriceHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductPriceHistoryEntry))
    Function GetVatConfigurationAsync(Optional tx As IInventoryTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot)
    Function GetAlertConfigByProductIdAsync(productId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of StockAlertConfig)
    Function UpsertAlertConfigAsync(tx As IInventoryTransaction, productId As Integer, expiryAlertDays As Integer, isAlertEnabled As Boolean, initialMinimumThreshold As Integer, expectedConfigRowVersion As ULong?, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function IsActiveAuthorizerAsync(tx As IInventoryTransaction, username As String, Optional utcNow As DateTime? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
End Interface

Public Interface IStockOperationsStore
    Function IsManilaPeriodOpenAsync(tx As IInventoryTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
    Function GetOpenManilaPeriodIdAsync(tx As IInventoryTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?)
    Function GetExpectedAuditQuantityAsync(productId As Integer, manilaTodayStartUtc As DateTime, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function GetBatchesForProductAsync(productId As Integer, Optional includeZeroRemaining As Boolean = False, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional unexpiredCutoffUtc As DateTime? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockBatch))
    Function GetBatchByIdAsync(batchId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of StockBatch)
    Function GetLatestRecordedUnitCostAsync(productId As Integer, Optional tx As IInventoryTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of Decimal?)
    Function DeductBatchQuantityAsync(tx As IInventoryTransaction, batchId As Integer, quantityToDeduct As Integer, glCostToDeduct As Decimal, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function InsertSurplusBatchAsync(tx As IInventoryTransaction, batch As StockBatch, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function InsertJournalEntryAsync(tx As IInventoryTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function InsertStockMovementsAsync(tx As IInventoryTransaction, movements As IReadOnlyList(Of StockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task
    Function InsertShrinkageRecordAsync(tx As IInventoryTransaction, record As ShrinkageRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function InsertExpenseRecordAsync(tx As IInventoryTransaction, expense As ExpenseRecordInsertDto, Optional ct As CancellationToken = Nothing) As Task
    Function GetShrinkageHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ShrinkageRecord))
    Function GetTotalShrinkageValueAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal)
    Function InsertStockAuditRecordAsync(tx As IInventoryTransaction, audit As StockAuditRecord, Optional ct As CancellationToken = Nothing) As Task(Of Integer)
    Function GetAuditHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord))
    Function GetLatestAuditPerProductAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord))
    Function GetExpiryCandidateBatchesAsync(cutoffEndUtc As DateTime, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpiryCandidateRow))
    Function InsertActivityLogAsync(tx As IInventoryTransaction, entry As ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task
End Interface

Public Interface IInventoryAnalyticsStore
    Function GetActiveDashboardSnapshotAsync(Optional ct As CancellationToken = Nothing) As Task(Of (Products As IReadOnlyList(Of Product), NonZeroBatches As IReadOnlyList(Of StockBatch), AlertConfigs As IReadOnlyDictionary(Of Integer, StockAlertConfig)))
    Function GetProductDetailDataAsync(productId As Integer, movementCutoffUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of (Product As Product, Batches As IReadOnlyList(Of StockBatch), ShrinkageHistory As IReadOnlyList(Of ShrinkageRecord), RecentMovements As IReadOnlyList(Of StockMovementRowDto)))
    Function GetNetPosSalesByProductAsync(windowStartUtc As DateTime, windowEndUtcExclusive As DateTime, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer))
    Function GetTotalShrinkageValueAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal)
    Function GetProductIdsWithShrinkageAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlySet(Of Integer))
End Interface

' Plus IRestockRequestStore (Repositories/InventoryStoreInterfaces.vb, implemented by RestockRequestStore.vb)
```

*   **Least-Privilege `vista_inv` Boundary ([`db/05_grants.sql`](../../db/05_grants.sql) + [`db/06_gl_and_shifts.sql`](../../db/06_gl_and_shifts.sql) + [`db/07_activity_logs.sql`](../../db/07_activity_logs.sql) + [`db/08_procurement_closed_loop.sql`](../../db/08_procurement_closed_loop.sql)):** Per [`vista_schema_ddl.md`](vista_schema_ddl.md) `§6`, `vista_inv` holds zero privileges on `Acc_VatReturns` or `Pur_*` other than `SELECT, INSERT, UPDATE` on `Pur_RestockRequests`, zero `DELETE` grants anywhere, `SELECT` on `__SchemaMigrations`, `Sys_Permissions`, `Sys_RolePermissions`, and `Acc_ChartOfAccounts`, `SELECT, INSERT, UPDATE` on `Acc_JournalSequences`, `SELECT, INSERT` on `Acc_JournalEntries`/`Acc_JournalEntryLines`, `INSERT` on `Sys_ActivityLogs`, table-level `SELECT` plus column-scoped `UPDATE (PasswordHash, FailedLoginAttempts, LockedUntil, LastPasswordChangeAt, ModifiedAt, RowVersion)` on `Sys_UserAccounts`, `SELECT, INSERT, UPDATE` on mutable catalog/batch/alert `Inv_*` tables, `SELECT, INSERT` on append-only log/expense tables (`Inv_ProductPriceHistory`, `Inv_StockMovements`, `Inv_ShrinkageRecords`, `Inv_StockAuditRecords`, `Acc_ExpenseRecords`), and `SELECT` on POS sales/returns/VAT, `Acc_FinancialPeriods`, `Inv_SaleCogs`, and the `3` `+08:00` inventory views.

---

### 4. Domain Calculators & Application Services

#### 4.1 Pure Calculators (`Calculators/`)

```vb
' Pure static domain calculators — zero database or UI dependencies
StockValuationCalculator.ComputeValuation(batches As IReadOnlyList(Of StockBatch), manilaTodayStartUtc As DateTime) As StockValuationResult
ExpiryCalculator.ClassifyBatch(expiryDateUtc As DateTime?, manilaTodayStartUtc As DateTime, expiryAlertDays As Integer) As ExpiryBucket
VelocityAndStockoutCalculator.ComputeVelocity(netPosUnitsSold As Integer, lookbackDays As Integer) As VelocityClassificationResult
VelocityAndStockoutCalculator.EstimateStockout(currentStock As Integer, avgDailySales As Decimal, manilaToday As DateTime) As StockoutForecastResult
RetailPricingCalculator.EvaluateMargin(retailPrice As Decimal, fifoUnitCost As Decimal, defaultVatTreatment As VatTreatment, vatConfig As VatConfigSnapshot) As RetailMarginCheckResult
AuditPriorityCalculator.ComputeQueue(items As IEnumerable(Of AuditPriorityInputItem), manilaToday As Date) As IReadOnlyList(Of AuditPriorityItemDto)
```

*   **`StockValuationCalculator.ComputeValuation`:** Filters active unexpired batches (`QuantityRemaining > 0`, and `ExpiryDate` either unset or `>= manilaTodayStartUtc`); returns integer `CurrentStock`, exact `Decimal` `TotalStockValue`, `4`-decimal `MidpointRounding.ToEven` `WeightedAverageUnitCost`, and oldest batch unit cost `FifoOldestUnitCost` ordered by `(ReceiptDate ASC, Id ASC)` (`TotalStockValue`, `WeightedAverageUnitCost`, and `FifoOldestUnitCost` all evaluate to `0D` when `CurrentStock = 0`).
*   **`ExpiryCalculator.ClassifyBatch`:** Validates `expiryAlertDays >= 1` (`ArgumentException`) and `EnsureUtc` on `manilaTodayStartUtc` / `expiryDateUtc`, returns `Ok` when `expiryDateUtc` is unset, `Expired` when `< manilaTodayStartUtc`, `NearExpiry` when between `manilaTodayStartUtc` and `manilaTodayStartUtc.AddDays(expiryAlertDays)` inclusive, and `Ok` otherwise.
*   **`VelocityAndStockoutCalculator`:**
    *   `ComputeVelocity`: clamps negative net returns to `0`, rejects `lookbackDays < 1`, divides by `lookbackDays` with zero lifetime batch fallback (`4`-decimal `ToEven`), and classifies `Dead` (`0D`), `Slow` (`< 0.5D`), `Moderate` (`< 2.0D`), or `Fast` (`>= 2.0D`).
    *   `EstimateStockout`: rejects `currentStock < 0` or `avgDailySales < 0D` (`ArgumentException`); returns `Nothing` days/date with `Ok` when `avgDailySales = 0D`; otherwise rounds remaining days (`days = Math.Round(currentStock / avgDailySales, 1, MidpointRounding.ToEven)`), returns `EstimatedStockoutDate = Nothing` with `StockoutRiskLevel.Ok` when `days > 3650D` (preventing `DateTime.MaxValue` `ArgumentOutOfRangeException` on high-stock slow movers), else adds `CInt(Math.Ceiling(days))` integer days to `manilaToday` (Manila calendar `.Date`, `DateTimeKind.Unspecified`, avoiding floating-point day math), and compares the rounded `1`-decimal `ToEven` `days` value against **`7.0D` (`Critical <= 7.0D`)** and **`14.0D` (`Warning <= 14.0D`)**, else **`Ok`**.
*   **`RetailPricingCalculator.EvaluateMargin`:** Rejects negative `retailPrice`, negative `fifoUnitCost`, `Nothing` `vatConfig`, negative `vatConfig.VatRate`, or undefined `VatTreatment` (`ArgumentException`/`ArgumentNullException`); strips `vatConfig.VatRate` (`0.12D` decimal fraction scale -> `ExVatRetailPrice = Math.Round(retailPrice / (1D + vatConfig.VatRate), 4, MidpointRounding.ToEven)`) when `vatConfig.IsVatRegistered` and `defaultVatTreatment = VatTreatment.Vatable`, otherwise uses exact `retailPrice`; sets `IsBelowCost = True` only when `fifoUnitCost > 0D` and `ExVatRetailPrice < fifoUnitCost` (`UnitMargin = ExVatRetailPrice - fifoUnitCost`; zero-stock SKUs pass `fifoUnitCost = 0D` and evaluate `IsBelowCost = False`).

#### 4.2 `ProductCatalogService` (Catalog, Pricing Governance & Alert Preferences)

```vb
' Services/ProductCatalogService.vb — Constructor(txRunner, catalogStore, operationsStore)
Public Function GetCategoriesAsync(Optional includeDeleted As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductCategory))
Public Function CreateCategoryAsync(request As SaveCategoryRequest, Optional ct As CancellationToken = Nothing) As Task(Of ProductCategory)
Public Function UpdateCategoryAsync(id As Integer, request As SaveCategoryRequest, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of ProductCategory)
Public Function SoftDeleteCategoryAsync(id As Integer, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task
Public Function RestoreCategoryAsync(id As Integer, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of ProductCategory)
Public Function GetProductsAsync(Optional includeDeleted As Boolean = False, Optional categoryId As Integer? = Nothing, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Product))
Public Function EvaluateRetailPriceMarginAsync(productId As Integer?, candidateRetailPrice As Decimal, defaultVatTreatment As VatTreatment, Optional ct As CancellationToken = Nothing) As Task(Of RetailMarginCheckResult)
Public Function CreateProductAsync(request As SaveProductRequest, Optional ct As CancellationToken = Nothing) As Task(Of Product)
Public Function UpdateProductAsync(id As Integer, request As SaveProductRequest, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Product)
Public Function SoftDeleteProductAsync(id As Integer, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task
Public Function RestoreProductAsync(id As Integer, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Product)
Public Function GetPriceHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductPriceHistoryEntry))
Public Function GetAlertConfigAsync(productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of StockAlertConfig)
Public Function SaveAlertConfigAsync(request As SaveAlertConfigRequest, Optional ct As CancellationToken = Nothing) As Task
```

*   **Canonical Lock Order, Validation & Concurrency Precedence:** Every mutation enforces `SessionWriteGuard.AssertCanWrite`, trims string inputs (`.Trim()`) before validation, rejects invalid `Enum.IsDefined` enum values or out-of-range inputs (`ArgumentException`), rejects missing or invalid-state entities (`InvalidOperationException`), and follows canonical table lock acquisition order (`Acc_FinancialPeriods -> Inv_ProductCategories -> Inv_Products -> Inv_StockBatches -> Inv_StockAlertConfigs -> Sys_UserAccounts`). Once a target row is locked (`FOR UPDATE`), every concurrency-tokenized mutation checks **`RowVersion` first** (`ConcurrencyConflictException`) before evaluating `IsDeleted`, `IsActive`, or child-row guards:
    *   `CreateCategoryAsync` / `UpdateCategoryAsync` / `RestoreCategoryAsync`: validate trimmed `Name` (`1..255` chars) and translate active-key `Error 1062` collisions via `DatabaseConstraintHelper`. `UpdateCategoryAsync` requires `IsDeleted = 0`, whereas `RestoreCategoryAsync` requires `IsDeleted = 1`.
    *   `SoftDeleteCategoryAsync` & `SoftDeleteProductAsync`: acquire `FOR UPDATE` on the target row, verify `RowVersion`, reject already-archived rows (`IsDeleted = 1` -> `InvalidOperationException`), execute `HasNonDeletedProductsInCategoryAsync` (`IsDeleted = 0` children) or `HasRemainingStockForProductAsync` (`QuantityRemaining > 0`, including expired batches) under **`LOCK IN SHARE MODE`**, and set `IsDeleted = 1`.
    *   `CreateProductAsync` & `UpdateProductAsync`: lock parent `CategoryId` in `Inv_ProductCategories` (`LOCK IN SHARE MODE`) before locking `Inv_Products` (`FOR UPDATE`), assert parent `Category.IsDeleted = 0`, validate trimmed `Name` (`1..255`), `Sku` (`1..128`), `Unit` (`1..64`), `RetailPrice >= 0.01D`, `MinimumThreshold >= 0`, and `Enum.IsDefined(VatTreatment)`. `CreateProductAsync` relies on virtual `ActiveSku` (`Error 1062`) and writes no initial `Inv_ProductPriceHistory` row. `UpdateProductAsync` verifies `RowVersion` first, rejects archived SKUs (`IsDeleted = 1`), rejects toggling `IsActive = True -> False` whenever `HasRemainingStockForProductAsync(tx, id)` is `True` (`InvalidOperationException`), and calls `SyncExistingAlertConfigMinimumThresholdAsync` (updating `MinimumThreshold` and incrementing `Inv_StockAlertConfigs.RowVersion + 1`) whenever `MinimumThreshold` changes.
    *   `RestoreProductAsync`: performs an unlocked `GetProductByIdAsync(id, tx, RowLockMode.None)` pre-read first to resolve `CategoryId` (throwing `InvalidOperationException` if missing), then acquires `Inv_ProductCategories` (`LOCK IN SHARE MODE`) before `Inv_Products` (`FOR UPDATE`), verifies `RowVersion` first, re-verifies `CategoryId` post-lock, asserts `product.IsDeleted = 1` and parent `Category.IsDeleted = 0` (`InvalidOperationException` otherwise), and clears soft-delete columns (`Error 1062` translated via `DatabaseConstraintHelper`).
*   **Retail Price Elevation & Ex-VAT Margin Evaluation (`UpdateProductAsync`):** Whenever `RetailPrice` changes on a non-deleted SKU (`IsDeleted = 0`), `UpdateProductAsync` requires non-blank trimmed `PriceChangeReason`, assigns `AuthorizedBy` from `SessionContext.CurrentUsername` for `Manager`/`SuperAdmin` or verifies `InventoryClerk`-supplied `AuthorizedBy` via `IsActiveAuthorizerAsync` (`Sys_UserAccounts`, `Role IN (1, 3) AND IsActive = 1 AND LastPasswordChangeAt IS NOT NULL AND (LockedUntil IS NULL OR LockedUntil <= @utcNow)` `LOCK IN SHARE MODE`), updates `Inv_Products`, and inserts `Inv_ProductPriceHistory`. `EvaluateRetailPriceMarginAsync` rejects missing or archived `productId` (`InvalidOperationException`); when `productId` is unset or unexpired stock is zero (`FifoOldestUnitCost = 0D`), `IsBelowCost` evaluates to `False` so zero-stock SKUs skip negative-margin confirmation and remain price-editable.
*   **Alert Configuration Preferences (`GetAlertConfigAsync`, `SaveAlertConfigAsync`):** `MinimumThreshold` is edited solely on `Inv_Products` in `ProductEditorDialog`, whereas `AlertConfigDialog` edits strictly `ExpiryAlertDays` (`1..365`) and `IsAlertEnabled`. `SaveAlertConfigAsync` locks non-deleted `Inv_Products` (`IsDeleted = 0`, `LOCK IN SHARE MODE` — reading current `MinimumThreshold` for initial insert parity with `VISTA.Accounting` `GetLowStockAlertCountQuery` without incrementing `Inv_Products.RowVersion`). When no existing `ExpectedConfigRowVersion` token is provided (zero or `Nothing`), it attempts a first-time `INSERT`, mapping concurrent `Error 1062` collisions on `IX_Inv_StockAlertConfigs_ProductId` to `ConcurrencyConflictException`; existing rows check and increment `Inv_StockAlertConfigs.RowVersion`.

#### 4.3 `ExpiryTrackingService`, `ShrinkageService` & `InventoryAuditService`

```vb
' Services/ExpiryTrackingService.vb — Constructor(txRunner, catalogStore, operationsStore)
Public Function GetExpiryMonitorBatchesAsync(Optional lookaheadDays As Integer = 30, Optional productId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpiryMonitorBatchDto))
Public Function WriteOffExpiredBatchAsync(request As WriteOffExpiredBatchRequest, Optional ct As CancellationToken = Nothing) As Task(Of ShrinkageRecord)

' Services/ShrinkageService.vb — Constructor(txRunner, catalogStore, operationsStore)
Public Function GetSelectableBatchesAsync(productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockBatch))
Public Function RecordShrinkageAsync(request As RecordShrinkageRequest, Optional ct As CancellationToken = Nothing) As Task(Of ShrinkageRecord)
Public Function GetShrinkageHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 200, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ShrinkageRecord))
Public Function GetTotalShrinkageValueAsync(fromUtc As DateTime, toUtcExclusive As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Decimal)
Friend Shared Function ComputeBatchGlDeduction(batch As StockBatch, qtyToDeduct As Integer) As Decimal
Friend Shared Function PostLossWriteOffAsync(...) As Task(Of ShrinkageRecord) ' Shared 5-table helper over IStockOperationsStore (incl. JE-INV-YYYY GL entry)

' Services/InventoryAuditService.vb — Constructor(txRunner, catalogStore, operationsStore, Optional analyticsStore As IInventoryAnalyticsStore = Nothing)
Public Function GetAuditPreparationAsync(productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of AuditPreparationDto)
Public Function PerformStockCountAsync(submission As StockCountSubmission, Optional ct As CancellationToken = Nothing) As Task(Of StockAuditRecord)
Public Function GetAuditHistoryAsync(Optional productId As Integer? = Nothing, Optional limit As Integer = 100, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord))
Public Function GetLatestAuditPerProductAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord))
Public Function GetAuditPriorityQueueAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AuditPriorityItemDto))
```

```mermaid
sequenceDiagram
    autonumber
    actor User as Clerk (+ Manager Override)
    participant Svc as Expiry / Shrinkage / Audit Service
    participant DB as vista_central (ReadCommitted)

    User->>Svc: WriteOffExpiredBatch / RecordShrinkage / PerformStockCount
    Svc->>Svc: SessionWriteGuard + Validate Trimmed Input, Reason & Snapshot
    Svc->>DB: BEGIN TRANSACTION (DeadlockRetryHelper) & capture single utcNow
    Svc->>DB: IsManilaPeriodOpenAsync (Acc_FinancialPeriods SHARE; IsClosed=0)
    Svc->>DB: Lock Inv_Products (SHARE on Expiry/Shrinkage; FOR UPDATE on Audit) -> Lock Inv_StockBatches (FOR UPDATE)
    opt Expiry Write-Off or Shrinkage ONLY
        Svc->>DB: Verify Sys_UserAccounts [Role IN (1,3), IsActive=1, LastPasswordChangeAt IS NOT NULL, Unlocked] SHARE
    end
    alt Expiry Write-Off or Shrinkage Loss (ShrinkageService.PostLossWriteOffAsync)
        opt Expiry Write-Off or Targeted StockBatchId
            Svc->>DB: Assert BatchId RowVersion BEFORE QuantityRemaining checks
        end
        Svc->>DB: DeductBatchQuantity + Inv_StockMovements ('Shrinkage', -Qty)
        Svc->>DB: Insert Inv_ShrinkageRecords (AuthorizedBy, CreatedAt=utcNow)
        Svc->>DB: Insert Acc_ExpenseRecords (Category='Shrinkage', SourceApp='VISTA.Inventory', SourceReferenceId)
    else Cycle Count Variance < 0 (StockAudit)
        Svc->>DB: Assert live ExpectedQuantity = ExpectedSystemQuantity else Conflict
        Svc->>DB: Deduct unexpired FIFO + Inv_StockMovements ('Adjustment', Variance)
        Svc->>DB: Insert Inv_StockAuditRecords (PerformedBy, zero Acc_ExpenseRecords)
    else Cycle Count Variance > 0 (StockAudit)
        Svc->>DB: Assert live ExpectedQuantity = ExpectedSystemQuantity else Conflict
        Svc->>DB: Insert surplus Inv_StockBatches (UnitCost >= 0.01D) + Movement ('Adjustment', +Variance)
        Svc->>DB: Insert Inv_StockAuditRecords (PerformedBy, zero Acc_ExpenseRecords)
    else Cycle Count Variance = 0 (StockAudit)
        Svc->>DB: Assert live ExpectedQuantity = ExpectedSystemQuantity else Conflict
        Svc->>DB: Insert Inv_StockAuditRecords (PerformedBy, zero Acc_ExpenseRecords)
    end
    Svc->>DB: COMMIT
```

*   **Shared Transaction Guards & Single `utcNow`:** Mutating methods capture `utcNow = ManilaBusinessClock.UtcNow()` once per transaction attempt (used consistently for period bounds, `IsActiveAuthorizerAsync`, `RecordedDate`, `RecordDate`, and `AuditedAt`). Every write checks `IsManilaPeriodOpenAsync` (`Acc_FinancialPeriods LOCK IN SHARE MODE`; `InvalidOperationException` when missing or `IsClosed = 1`), rejects missing SKUs (`InvalidOperationException`), and follows canonical table lock ordering (`Acc_FinancialPeriods -> Inv_Products [LOCK IN SHARE MODE on Expiry/Shrinkage to avoid AB-BA deadlocks with POS checkout's implicit FK S lock; FOR UPDATE on Audit/Product edits] -> Inv_StockBatches -> Sys_UserAccounts`).
*   **Consolidated Loss Write-Off Persistence (`ShrinkageService.PostLossWriteOffAsync`):** Preserving cohesive services, `ExpiryTrackingService.WriteOffExpiredBatchAsync` and `ShrinkageService.RecordShrinkageAsync` delegate their shared 5-table write-off persistence (`DeductBatchQuantityAsync` with `ComputeBatchGlDeduction` residual centavo absorption on full depletion, `MovementType.Shrinkage` `-QuantityLost`, `Inv_ShrinkageRecords`, `Acc_ExpenseRecords` formatted as `"{Reason} write-off: {ProductName} (x{QuantityLost})"` with `SourceReferenceId = shrinkageRecord.Id`, and balanced `JE-INV-YYYY` GL entry `Dr 5020 / Cr 1200` with `SourceReference = $"SHR-{record.Id}"`) strictly to `Friend Shared Function PostLossWriteOffAsync` inside `Services/ShrinkageService.vb` operating over `IStockOperationsStore`:
    *   **Effective `AuthorizedBy` Resolution:** When `SessionContext.CurrentRole` is `Manager` or `SuperAdmin`, both services auto-assign `AuthorizedBy = SessionContext.CurrentUsername`; when signed in as `InventoryClerk`, both require non-blank trimmed `AuthorizedBy` and verify `IsActiveAuthorizerAsync`.
    *   **`ExpiryTrackingService`:** `GetExpiryMonitorBatchesAsync` validates `lookaheadDays` in `1..365` (`ArgumentException`), sets `cutoffEndUtc = manilaTodayStartUtc.AddDays(lookaheadDays)`, queries `GetExpiryCandidateBatchesAsync` filtering non-deleted `Inv_Products` (`p.IsDeleted = 0`, omitting `p.IsActive = 1` and without gating on `p.HasExpiry = 1`) joined to `Inv_StockBatches` (`ExpiryDate IS NOT NULL AND QuantityRemaining > 0 AND ExpiryDate <= @cutoffEndUtc`), computes Manila calendar expiration dates via `InventoryDateNormalization.ToManilaDate(ExpiryDate)`, sets `DaysUntilExpiry = (expiryManilaDate - manilaToday).Days`, and classifies `NearExpiry` against UI `lookaheadDays`. `WriteOffExpiredBatchAsync` accepts any non-deleted (`IsDeleted = 0`) SKU so legacy deactivated SKUs can still clear expired stock before archiving, locks `Inv_Products` (`LOCK IN SHARE MODE`) before `Inv_StockBatches` (`FOR UPDATE`), verifies `batch.ProductId = request.ProductId`, **checks `batch.RowVersion = request.ExpectedBatchRowVersion` (`ConcurrencyConflictException`) before `QuantityRemaining > 0` (`InvalidOperationException`)**, requires `ExpiryDate < manilaTodayStartUtc`, writes `Reason = "Expiry"` (defaulting blank trimmed `Notes` to `"Expired batch write-off"`), and delegates to `ShrinkageService.PostLossWriteOffAsync`.
    *   **`ShrinkageService`:** `GetSelectableBatchesAsync(productId)` delegates to `IStockOperationsStore.GetBatchesForProductAsync(productId)` and returns only unexpired batches (`ExpiryDate Is Nothing OrElse ExpiryDate >= manilaTodayStartUtc`) with `QuantityRemaining > 0`. `RecordShrinkageAsync` requires an active non-deleted SKU (`IsDeleted = 0 AndAlso IsActive = True`), `Reason` in `ShrinkageReasons.Allowed`, `QuantityLost > 0`, and non-blank trimmed `Notes`. When `StockBatchId.HasValue`, it requires `ExpectedBatchRowVersion.HasValue`, verifies `batch.ProductId = request.ProductId`, **checks `batch.RowVersion` (`ConcurrencyConflictException`) before `QuantityRemaining >= QuantityLost` (`InvalidOperationException`)**, and rejects expired batches; when non-targeted (`StockBatchId Is Nothing`), it deducts strictly unexpired batches FIFO (`InvalidOperationException` if total unexpired stock `< QuantityLost`), setting `StockBatchId = Nothing`, `TotalValue = SUM(taken * batch.UnitCost)`, and `UnitCost = Math.Round(TotalValue / QuantityLost, 4, MidpointRounding.ToEven)`. `GetShrinkageHistoryAsync` returns up to `limit` (`200` default) rows ordered by `(RecordedDate DESC, Id DESC)`.
*   **Cycle Counts (`InventoryAuditService`):**
    *   **Preparation (`GetAuditPreparationAsync`):** Requires an active non-deleted SKU (`IsDeleted = 0 AndAlso IsActive = True`; `InvalidOperationException` otherwise), reads `operationsStore.GetExpectedAuditQuantityAsync(productId, manilaTodayStartUtc, ct:=ct)` (`SUM(QuantityRemaining)` where `ExpiryDate IS NULL OR ExpiryDate >= manilaTodayStartUtc`) and `operationsStore.GetLatestRecordedUnitCostAsync(productId, ct:=ct)`, and returns `AuditPreparationDto` (`ExpectedQuantity`, `LatestRecordedUnitCost`, `HasExpiry`, `HasPriorBatchHistory = latestCost.HasValue`).
    *   **Validation & Snapshot Locking (`PerformStockCountAsync`):** Rejects `PhysicalCount < 0` or `ExpectedSystemQuantity < 0` (`ArgumentException`), requires an active non-deleted SKU, locks `Inv_Products` and unexpired batches `FOR UPDATE`, calls `operationsStore.GetExpectedAuditQuantityAsync` inside `tx` to verify live expected stock still equals `submission.ExpectedSystemQuantity` (`ConcurrencyConflictException` on drift), and requires non-blank trimmed `Notes` whenever `Variance <> 0`.
    *   **Shortage Deduction & Surplus Valuation:** On `Variance < 0`, deducts unexpired FIFO batches (`ComputeBatchGlDeduction`, `InvalidOperationException` on insufficient stock); on `Variance > 0`, takes `operationsStore.GetLatestRecordedUnitCostAsync(productId, tx)` exclusively when prior batches exist (or requires `SurplusUnitCost >= 0.01D` only when zero prior batches exist), inserts a surplus batch (`QuantityReceived = Variance`, `QuantityRemaining = Variance`, `InitialGlCost = RemainingGlCost = Round(Variance * unitCost, 2)`, `ReceiptDate = utcNow`, `SourceApp = "VISTA.Inventory"`, `SourcePurchaseOrderId = Nothing`, `CreatedBy = SessionContext.CurrentUsername`, `CreatedAt = utcNow`), requires normalized `SurplusExpiryDate >= manilaTodayStartUtc` when `HasExpiry = True`, and rejects `SurplusExpiryDate` when `HasExpiry = False`.
    *   **Audit & GL Persistence:** Appends `MovementType.Adjustment` (when `Variance <> 0`), `Inv_StockAuditRecords` (`PerformedBy = SessionContext.CurrentUsername`, `AuditedAt = utcNow`, trimmed `Reason` defaulting to `"Stock Count"`), and for non-zero GL cost adjustments posts a balanced `JE-INV-YYYY` GL entry (`Dr 5030 / Cr 1200` on shortage; `Dr 1200 / Cr 5030` on surplus; `SourceReference = $"AUD-{audit.Id}"`), performing zero `Acc_ExpenseRecords` writes and requiring zero Manager elevation (`GetAuditHistoryAsync` and `GetLatestAuditPerProductAsync` project `GlCostAdjusted` from GL `5030`).

#### 4.4 `StockDashboardService` (Consolidated Dashboard, Velocity & Runway Analytics)

```vb
' Services/StockDashboardService.vb — Constructor(analyticsStore)
Public Function GetDashboardDataAsync(Optional ct As CancellationToken = Nothing) As Task(Of StockDashboardDto)
Public Function GetProductDetailAsync(productId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of ProductDetailDto)
```

*   *(Cross-spec reconciliation: `StockDashboardService` + `VelocityAndStockoutCalculator` replace the Hub's initial `VelocityService` and `StockoutEstimationService` names and omit unused `GetCurrentAlertsAsync` / `ClassifyProductVelocitiesAsync` / `EstimateStockoutsAsync` wrappers; synchronized with Hub `## Overview` and `§6.7`.)*
*   `GetDashboardDataAsync` reads active non-deleted products (`IsDeleted = 0 AndAlso IsActive = True`), non-zero batches, and all `Inv_StockAlertConfigs` preferences (`GetActiveDashboardSnapshotAsync`) plus `30`-day POS net sales (`GetNetPosSalesByProductAsync`). Inside `GetNetPosSalesByProductAsync`, sold quantities (`Pos_SalesTransactionLines` joined to `Pos_SalesTransactions` over `t.TransactionDate >= @startUtc AND t.TransactionDate < @endUtc AND t.IsVoided = 0`) and returned quantities (`Pos_SalesReturns` joined to `Pos_SalesTransactions` over `r.ReturnDate >= @startUtc AND r.ReturnDate < @endUtc AND t.IsVoided = 0`) aggregate in two independent `GROUP BY ProductId` CTEs joined via **`sold LEFT JOIN returned`** (MariaDB `10.4.32` lacks `FULL OUTER JOIN`) and projected as **`CAST(GREATEST(0, COALESCE(sold, 0) - COALESCE(returned, 0)) AS SIGNED)`** across the exact `30`-day Manila window `[manilaTodayStartUtc.AddDays(-(lookbackDays - 1)), manilaTodayStartUtc.AddDays(1))` with `lookbackDays >= 1` and zero dynamic `IN (...)` string concatenation.
*   Per-product `ExpiryBucket` rolls up batches carrying `ExpiryDate` (`Expired > NearExpiry > Ok`) evaluated against each product's `ExpiryAlertDays` (default `30`), while `NearExpiryBatchCount` and `ExpiredBatchCount` aggregate those batches. `StockStatus` evaluates `"Alerts Off"` when alert suppression is active (`IsAlertEnabled = False`), else `"Out"` (`CurrentStock = 0`), `"Critical"` (`StockoutRisk = Critical`), `"Low"` (`CurrentStock <= MinimumThreshold` read from `Product`), or `"Normal"`. `CriticalStockCount` and `LowStockCount` are mutually exclusive (`DashboardFilterMode.Critical` filters `"Out"` / `"Critical"` SKUs; `DashboardFilterMode.LowOrOut` is formatted as `"Low Stock"` and filters non-critical low SKUs). `GetDashboardDataAsync` also queries `IInventoryAnalyticsStore.GetTotalShrinkageValueAsync` for the current Manila month to populate `MonthlyShrinkageValue`. `GetProductDetailAsync` validates non-deleted `Product` (`InvalidOperationException` if missing or `IsDeleted = 1`), reads batches, shrinkage history, and `100` recent `Inv_StockMovements` inside `movementCutoffUtc = manilaTodayStartUtc.AddDays(-29)`, and invokes `StockValuationCalculator.ComputeValuation` to populate `CurrentStock` and `StockValue`.
*   **`RestockRequestService` & `InventoryNotificationQueryService`:** `RestockRequestService` (`GetRequestsAsync`, `CreateRequestAsync`, `CancelRequestAsync`) manages `Pur_RestockRequests` with live 30-day POS velocity snapshots and duplicate-open-request prevention; `InventoryNotificationQueryService.GetNotificationsAsync` surfaces `ExpiredBatchCount`, `NearExpiryBatchCount`, `CriticalStockCount`, and `LowStockCount` from `StockDashboardService`.

---

### 5. Role-Based Access Control Matrix (`InventoryAccessGuard`, `SessionWriteGuard` & `PermissionCodes`)

`INV_VIEW` read access across all application services is enforced by module-local `InventoryAccessGuard.AssertCanView()` (supporting `Owner` read-only sessions), while mutating methods enforce `SessionWriteGuard.AssertCanWrite` / `AssertHasPermission`. (`RestockRequestService` uses `SessionWriteGuard.AssertCanWrite(InventoryClerk, Manager, SuperAdmin)`.)

| Action / Operation (`PermissionCode`) | `Manager` (`1`) | `SuperAdmin` (`3`) | `InventoryClerk` (`5`) | `Owner` (`2`) (`InventoryOwnerShellForm`) | `Roles 4, 6, 7` (`ProcurementClerk`, `Cashier`, `Accountant`) |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Sign into & Unlock `VISTA.Inventory.exe` | `InventoryManagerShellForm` | `InventoryManagerShellForm` | `InventoryMainForm` | `InventoryOwnerShellForm` (Read-Only) | **Blocked at `LoginForm` (before rotation/unlock)** |
| View Dashboard, Catalog, Audit, Expiry, Shrinkage, History (`INV_VIEW`) | Allowed | Allowed | Allowed | **Allowed (Read-Only)** | **Blocked** |
| Create / Edit / Soft-Delete / Restore Categories & Product Metadata (`INV_CATALOG_MANAGE`) | Allowed | Allowed | Allowed | **Blocked (`UnauthorizedWriteException`)** | **Blocked** |
| Save Alert Configs (`INV_ALERT_MANAGE`: `ExpiryAlertDays`, `IsAlertEnabled`) | Allowed | Allowed | Allowed | **Blocked** | **Blocked** |
| Post Physical Cycle Count (`INV_AUDIT_POST`: `Variance = 0` or `<> 0`) | Allowed | Allowed | Allowed *(no override)* | **Blocked** | **Blocked** |
| Edit Non-Deleted SKU `RetailPrice` (`INV_PRICE_OVERRIDE`) | Allowed directly | Allowed directly | **Requires `ManagerOverrideDialog` (`AuthorizedBy` + `Reason`)** | **Blocked** | **Blocked** |
| Write Off Expired Batch & Record Shrinkage (`INV_LOSS_WRITE_OFF`) | Allowed directly | Allowed directly | **Requires `ManagerOverrideDialog` (`AuthorizedBy`)** | **Blocked** | **Blocked** |
| Submit / Cancel Restock Request (`RestockRequestService`) | Allowed | Allowed | Allowed | **Blocked** | **Blocked** |

---

### 6. `1280×720` Fluent Light WinForms UI & Column Width Budgets ([`vista_design_system.md`](vista_design_system.md))

#### 6.1 Shell Geometry, Conflict Recovery & Modal Dialogs

`VISTA.Inventory` renders Windows 11 Fluent Light controls (`UiDensityProfile.ErpOperational`) via `UiThemePalette`, `VistaControlStyling`, `VistaSurfacePrimitives` (`VistaCardPanel`, `VistaStateOverlay`), and `DataGridViewAntiSlopExtensions.ApplyVistaGridStyle` (`RowHeadersVisible = False`, `VistaColumnKind.CriticalData` vs. `EllipsizableText`, `ApplyCurrencyColumn`, `ApplyStatusCellStyle`). Every `Form`, `UserControl`, and `Dialog` declares `AutoScaleMode.Dpi` + `AutoScaleDimensions = (96.0F, 96.0F)` and verifies zero clipping at **`1280×720` (`100%` DPI)** and `1920×1080` (`AutoScroll = True` fallback below `1280×720` logical). Every read-only data grid sets `SortMode = DataGridViewColumnSortMode.NotSortable`.

*   **Shell Geometry (`InventoryMainForm`, `InventoryManagerShellForm`, `InventoryOwnerShellForm`):** Outer `1280×720` (`ClientSize >= 1264×681`) splits into a `216px` sidebar (`52px` `pnlBrand`, `VistaControlStyling.CreateSidebarNavFlow` `4` composite tabs `Stock Dashboard`, `Products & Pricing`, `Expiry & Shrinkage` [hosting `ExpiryAndShrinkageCompositeControl` with `Expiry Monitor` / `Stock Out / Shrinkage` segmented sub-tabs and `"Shrinkage Log"` legacy alias], `Stock Audit`, and `50px` footer `btnSignOut`), a `1048px` host (`52px` `pnlHeader` with `TableLayoutPanel` `lblHeaderTitle`, `NotificationBellControl` running `_bell.StartAutoRefresh(60000, ...)` and refreshing on `DataMutated` events, and `lblUserBadge` refreshed on idle unlock, plus `1016px` usable content host width), and a `28px` status strip (`stsBar` with `stsUserRole`, `ConnectionHealthMonitor`, freshness), shell-wide `F5` `ProcessCmdKey` refresh, plus the single `60,000 ms` active-tab refresh timer (`StockDashboardControl` and `ExpiryAndShrinkageCompositeControl` only when `IsExpiryMonitorActive = True`). `InventoryOwnerShellForm` hides/omits all mutating controls (read-only across all `4` composite views) under `VistaControlStyling.StyleReadOnlyBanner`.
*   **Uniform Concurrency Recovery:** All `RowVersion`-guarded workspaces and modals (`ProductManagementControl`, `StockAuditControl`, `ExpiryMonitorControl`, targeted `ShrinkageControl`, `ProductEditorDialog`, `CategoryEditorDialog`, `AlertConfigDialog`) catch `ConcurrencyConflictException` and open `ConcurrencyConflictForm` (`Refresh Record` reloads live server state; `Cancel Edit` aborts).
*   **Modal Dialogs (`ClientSize <= 960×640` Bounds):**
    1.  `ProductDetailDialog` (`920×580`): Opened from `StockDashboardControl`; renders `StockBatches` (with `Lot #` and `Source / PO` columns), `ShrinkageHistory`, and `RecentMovements` (`30d`) tabs.
    2.  `PriceHistoryDialog` (`900×540`): Opened from `Products & Pricing`; displays immutable `Inv_ProductPriceHistory` (`Selected Product` or `All Products`) with `VistaStateOverlay`.
    3.  `ProductEditorDialog` (`580×535`): Primary editor for `MinimumThreshold`; displays inline ex-VAT margin checks directly beneath `Retail Price`, requests extra confirmation when `IsBelowCost = True`, requires non-blank `PriceChangeReason` on `RetailPrice` changes, and triggers `ManagerOverrideDialog` for `InventoryClerk`.
    4.  `CategoryEditorDialog` (`780×520`): Manages `Inv_ProductCategories` creation, editing, soft-delete, and a **Show Archived** checkbox revealing `IsDeleted = 1` categories for explicit restoration (`RestoreCategoryAsync`).
    5.  `AlertConfigDialog` (`480×310`): Edits strictly `ExpiryAlertDays` and `IsAlertEnabled` while displaying product `MinimumThreshold` as a read-only label.
    6.  `RequestRestockDialog` (`Dialogs/`): Launched from `StockDashboardControl`; submits `Pur_RestockRequests` with live stock and 30-day POS velocity snapshots.
    7.  `AuditPriorityDialog` (`Dialogs/`): Launched from `StockAuditControl`; displays `AuditPriorityCalculator` cycle-count priority queue.
    8.  `ManagerOverrideDialog` (`440×290`, *module-local under `Forms/`*): Verifies an active `Manager` or `SuperAdmin` authorizer (`LastPasswordChangeAt IS NOT NULL` and unlocked) and returns verified `AuthorizedBy As String` on `DialogResult.OK`.

#### 6.2 `1280×720` Operational Grid Budgets (`<= 999px` Total Minimum Width)

| Control (`UserControl`) | Layout Structure | Key Column Sizing & Visual Guarantees |
| :--- | :--- | :--- |
| **`StockDashboardControl`** | `7` `VistaCardPanel` KPI cards (Two-Row Compact KPI Band) + `VistaCardPanel` filter/action bar (`cboFilterMode` with `DashboardFilterMode.Critical`, `btnRequestRestock`, `btnExportTools` `"Tools ▾"` -> `Stock Valuation PDF...` / `Restock Requests...`) + `VistaStateOverlay` + Grid | `Product` (`Fill`, min `185px`, `EllipsizableText`), `Category` (`>= 116px`, `EllipsizableText`), `Stock` (`>= 68px`, right), `Retail` (`>= 76px`, currency), `FIFO Cost` (`>= 76px`, currency), `Value` (`>= 84px`, currency), `Velocity (/d)` (`>= 114px`), `Runway (d)` (`>= 102px`), `Status` (`>= 64px`, `ApplyStatusCellStyle`), `Expiry` (`>= 88px`, `ApplyStatusCellStyle`) [`973px` total, fits `979px` live inner width with vertical scrollbar (`<= 999px` nominal), `0` horizontal scrollbars]. |
| **`ProductManagementControl`** | `VistaCardPanel` search/category/`Show Archived` + action strip + `VistaStateOverlay` + Grid | `SKU` (`>= 96px`), `Product Name` (`Fill`, min `180px`, `EllipsizableText`), `Category` (`>= 140px`, `EllipsizableText`), `Unit` (`>= 65px`), `VAT` (`>= 90px`), `Retail` (`>= 100px`, currency), `Min Thr` (`>= 75px`, right), `Expiry?` (`>= 72px`), `Status` (`>= 85px`, `ApplyStatusCellStyle`) [`903px <= 999px`]. |
| **`StockAuditControl`** | `VistaCardPanel` entry card (`Primary` accent: `Product`, live `Expected` qty, color-coded live variance preview badge, `Counted`, `Surplus Cost`, `Prior Cost` on Row 1; `Surplus Expiry`, `Notes`, `Post Count` on Row 2) + `btnSuggestedAudits` (`AuditPriorityDialog`) + `btnExportTools` (`"Export / Tools ▾"` -> `Stock Audit PDF...`) + `History / Latest Per SKU` Grid + `VistaStateOverlay` | `Audit Date` (`>= 115px`), `Product` (`Fill`, min `210px`, `EllipsizableText`), `Expected` (`>= 90px`, right), `Counted` (`>= 90px`, right), `Variance` (`>= 88px`, right, `ApplyStatusCellStyle`), `Performed By` (`>= 115px`), `Notes` (`Fill`, min `180px`, `EllipsizableText`) [`888px <= 999px`]. |
| **`ExpiryMonitorControl`** | `VistaCardPanel` toolbar (`7 / 14 / 30 / 60 d`, At-Risk KPI, `Write Off Expired Batch`, `btnExportTools` `"Export / Tools ▾"` -> `Shrinkage / Disposal PDF...`) + `VistaStateOverlay` + Grid | `Batch #` (`>= 78px`), `Product` (`Fill`, min `100px`, `EllipsizableText`), `PO / Lot` (`colPoLot`, `>= 155px`), `Qty Rem.` (`>= 88px`, right), `Unit Cost` (`>= 96px`, currency), `At-Risk` (`>= 100px`, currency), `Expiry Date` (`>= 108px`), `Days Left` (`>= 84px`, right), `Severity` (`>= 92px`, `ApplyStatusCellStyle`) [`901px <= 995px`]. |
| **`ShrinkageControl`** | `VistaCardPanel` entry card (`Danger` accent: `Product`, optional unexpired batch selector via `GetSelectableBatchesAsync` with FIFO fallback, `Qty Lost`, `"Stock Out / Shrinkage (Reason):"`, `Notes`, `Record Shrinkage`) + Monthly `Total Loss` KPI + `btnExportTools` (`"Export / Tools ▾"` -> `Shrinkage / Disposal PDF...`) + `VistaStateOverlay` + History Grid (`200` latest rows) | `Recorded Date` (`>= 118px`), `Product` (`Fill`, min `185px`, `EllipsizableText`), `Batch` (`>= 72px`), `Qty Lost` (`>= 80px`, right), `Unit Cost` (`>= 92px`, currency), `Total Loss` (`>= 102px`, currency), `Reason` (`>= 102px`, `ApplyStatusCellStyle`), `Recorded By` (`>= 102px`), `Authorized By` (`>= 112px`) [`965px <= 995px`]. |

---

## Alternatives Considered

### Alternative A: Retaining Entity Framework Core (EF Core) With Manual ADO.NET Workarounds

*   **Pros:** Reuses legacy entity classes with fewer query rewrites.
*   **Cons:** Splits connection pools, triggers VB.NET EF Core materialization failures (`GetValueOrDefault()` nullability defects in the external audit report), relies on unsafe `IN (...)` string formatting, and weakens `RowVersion` affected-row checks.
*   **Reason for Rejection:** Parameterized ADO.NET `MySqlConnector 2.6.2` stores over `IInventoryTransactionRunner` align with Hub `§2` and enforce deterministic row locks and `RowVersion` concurrency.

### Alternative B: Keeping `Inv_StockMovements` Velocity Queries, Separate Alert/Velocity Services & Shrinkage Cursor Paging

*   **Pros:** Mirrors legacy service topology and cursor plumbing without joining POS sales/returns tables.
*   **Cons:** Legacy movement sums evaluated negative, ignored returns, distorted `Dead` items via lifetime fallbacks, split `MinimumThreshold` updates across two screens, preserved unused wrapper methods, and introduced YAGNI cursor state for a `~500`-SKU store.
*   **Reason for Rejection:** Computing 30-day Manila POS net sales inside `StockDashboardService` + `VelocityAndStockoutCalculator`, folding alert preferences into `ProductCatalogService` (`ProductEditorDialog` solely owning thresholds), and bounding shrinkage history to `limit = 200` rows yielded `5` initial core services (expanded to `7` application services with Wave 1 `RestockRequestService` and `InventoryNotificationQueryService`, plus `InventoryAccessGuard`) and uniform log loading.

### Alternative C: Posting `Acc_ExpenseRecords` and Requiring Manager Elevation on Cycle-Count Variances

*   **Pros:** Treats physical cycle-count shortages identically to formal shrinkage expense entries.
*   **Cons:** Conflicts with Hub `§5.1` (`InventoryClerk` posts cycle counts directly) and `Inv_StockAuditRecords` (`PerformedBy` without `AuthorizedBy`), blurring physical count corrections with Manager-authorized P&L loss write-offs.
*   **Reason for Rejection:** Isolating GL shrinkage expenses exclusively inside `ExpiryTrackingService` and `ShrinkageService` while guarding clerk cycle counts via expected-quantity snapshots, open period locks, mandatory variance notes, and immutable audit trails satisfies both governance and operational speed.

### Alternative D: Retaining Docked Dashboard Detail Drawers, `6` Nav Tabs & Timed Undo Toasts

*   **Pros:** Mirrors legacy WPF views directly.
*   **Cons:** Docked drawers compress the dashboard grid past `1012px`, while an 8-second in-memory undo toast risks lost deletes on idle lock or crash.
*   **Reason for Rejection:** Four composite tabs (`Expiry & Shrinkage` composite) plus `<= 960×640` modal drill-downs/editors preserve full `<= 999px` tables and durable database archiving.

### Alternative E: Exposing POS FIFO Deductions & Manual Stock Batch Creation Inside `VISTA.Inventory`

*   **Pros:** Copies legacy `StockService` methods verbatim.
*   **Cons:** Duplicates `VISTA.PointOfSale` checkout FIFO logic and bypasses `VISTA.Procurement` purchasing/AP controls.
*   **Reason for Rejection:** Keeping sale deductions in `VISTA.PointOfSale`, vendor receipts in `VISTA.Procurement`, and limiting `VISTA.Inventory` batch inserts strictly to positive audit variances preserves cross-module financial integrity.

---

## Non-Functional Requirements

### Security, RBAC & Lifecycle Hygiene

*   **Authentication & Elevation:** Inherits Argon2id hashing, `5`-attempt / `15`-minute lockouts, and gitignored credential hygiene (`SslMode=Required` + `REQUIRE SSL` on LAN) from Hub `§5`. Enforces the `{Manager, Owner, SuperAdmin, InventoryClerk}` gate before password rotation, validates `AuthorizedBy` server-side against `Sys_UserAccounts` (`Role IN (1, 3)`, `IsActive = 1`, `LastPasswordChangeAt IS NOT NULL`, and unlocked), limits SQL identity to `vista_inv` (`vista_schema_ddl.md` `§6`), and disposes the single shell UI refresh timer and control `CancellationTokenSource` instances on close.

### Performance, Concurrency & Scale Envelope

*   **Pool & Locking Discipline:** Targets back-office retail inventory alongside `1–4` concurrent POS terminals (`MaximumPoolSize = 25`, `DefaultCommandTimeout = 10` > MariaDB `innodb_lock_wait_timeout = 5`) and ~`500` active SKUs / low-thousands active batches. Writes lock `Acc_FinancialPeriods`, `Inv_ProductCategories`, `Inv_Products`, `Inv_StockBatches`, `Inv_StockAlertConfigs`, and `Sys_UserAccounts` in canonical order under `DeadlockRetryHelper` (`5` attempts / `4` retries) and `IsolationLevel.ReadCommitted`; shrinkage, price, and audit logs use bounded `LIMIT 100–200` index scans.

### UI Fidelity & Verification Thresholds

*   **WinForms Standards & Gates:** Forms/controls/dialogs maintain `.vb`/`.Designer.vb`/`.resx` triads under Hub `§1` compiler flags and `<= 995px` grid budgets at `1280×720` (`100%` DPI). Startup schema gate exits `2` on mismatch; offline tests (`dotnet test src/VISTA.Inventory/VISTA.Inventory.slnx --filter "Category!=CUJ"`) enforce Cobertura `>= 90%` branch on `Calculators/` and `>= 85%` statement on the `7` `Services/`; full multi-app verification runs via [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1), [`scripts/build_all.ps1`](../../scripts/build_all.ps1), and [`scripts/test_all.ps1`](../../scripts/test_all.ps1) (`-IncludeCuj` targeting `100%` pass on `vista_test`).

---

## Risks & Mitigations

| Risk | Impact | Mitigation Strategy |
| :--- | :--- | :--- |
| **Shared `Inv_Products` / `Inv_StockBatches` / Catalog Lock Contention** | Concurrent checkouts, goods receipts, category deletes, shrinkage, or cycle counts hit lock waits or AB-BA deadlocks. | Downgrade `Inv_Products` to `LOCK IN SHARE MODE` on `ExpiryTrackingService`/`ShrinkageService` (compatible with POS checkout's implicit FK `S` lock on `Inv_Products`), enforce canonical `Acc_FinancialPeriods -> Inv_ProductCategories -> Inv_Products -> Inv_StockBatches -> Inv_StockAlertConfigs -> Sys_UserAccounts` lock order outside UI prompts with `DeadlockRetryHelper` (`5` attempts / `4` retries) and aligned lock timeouts. |
| **Manila (`UTC+8`) Cutoff & Lookback Window Drift** | Unnormalized calendar pickers or UTC date checks shift badge boundaries and 30-day velocity windows vs. MariaDB views. | Read all `DATETIME(6)` columns via `MySqlReaderExtensions.GetUtcDateTime`/`GetNullableUtcDateTime` and centralize all date bounds in `InventoryDateNormalization` (`ManilaBusinessClock`, enforcing `DateTimeKind.Utc`) using exact inclusive `lookbackDays` spans matching DB `+08:00` views. |
| **Closed Accounting Period or Spoofed Elevation** | Loss write-offs in closed months or crafted `AuthorizedBy` strings corrupt P&L reports. | Enforce open period `Acc_FinancialPeriods` checks on all stock/GL writes and verify `AuthorizedBy` against active `Sys_UserAccounts` (`Role IN (1, 3)`, `IsActive = 1`, `LastPasswordChangeAt IS NOT NULL`, and unlocked). |
| **Un-Elevated Cycle-Count Variance Abuse or Concurrent Count Race** | Clerk cycle counts modify batches without `ManagerOverrideDialog` / `Acc_ExpenseRecords`, or concurrent sales skew variance math. | Require `ExpectedSystemQuantity` snapshot match (`ConcurrencyConflictException` on drift), positive surplus costs (`>= 0.01D`), mandatory variance `Notes`, and immutable `Inv_StockAuditRecords` (`PerformedBy`, auditable in `VISTA.Inventory` and readable by `vista_acc`). |
| **Concurrent Archive & Alert Configuration Races** | Concurrent POS returns or Procurement receipts race soft-delete/deactivation guards, or simultaneous first-time alert saves collide on `IX_Inv_StockAlertConfigs_ProductId`. | Acquire shared locks before `SoftDelete*` and `IsActive = False` guards, check `RowVersion` before child/status checks, and map duplicate-key `Error 1062` alert collisions to `ConcurrencyConflictException`. |
| **High-DPI & `1280×720` Grid Layout Clipping** | Long headers, docked drawers, or high-DPI scaling clip operational columns inside `1016px` usable host width. | Set `SortMode = NotSortable`, enforce `<= 999px` column budgets (`17px` scrollbar reserve), isolate details into `<= 960×640` modals, enable `AutoScaleMode.Dpi` + `AutoScroll = True`, and inspect `--preview-batch` (`AuditProfile.Strict`) captures across `1280×720`, `1920×1080`, natural modals, and `empty`/`error` states. |

---

## Detailed Implementation Plan

### Phasing Boundary (Phase 1 vs. DDL Phase 2A/2B vs. Module Phase 2B vs. Phase 3)

*   **External Prerequisites (Specified Outside This Document):**
    *   **Phase 1 ([`vista_4app_architecture.md`](vista_4app_architecture.md)):** Scaffolds `VISTA.Inventory.slnx`, project files, `appsettings.Example.json`, frozen `Shared/` primitives (`35` total: `34` after capstone upgrade plus `ActivityLogWriter`), `Shared/` unit tests (`9` total after `GlAndExportPrimitivesTests.vb`), `7` Phase-1 forms/shells (`Forms/{LoginForm,SessionTimeoutWarningForm,ConcurrencyConflictForm,ManagerOverrideDialog,InventoryMainForm,InventoryManagerShellForm,InventoryOwnerShellForm}`), baseline `Program.vb`, and PowerShell automation scripts ([`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1), [`scripts/build_all.ps1`](../../scripts/build_all.ps1), [`scripts/test_all.ps1`](../../scripts/test_all.ps1), [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1)).
    *   **DDL Phase 2A & Test Harness Phase 2B ([`vista_schema_ddl.md`](vista_schema_ddl.md) `§2–§8`, `Items 1–9`):** Deploys [`db/01_schema.sql`](../../db/01_schema.sql)–[`db/07_activity_logs.sql`](../../db/07_activity_logs.sql), [`db/my.vista.cnf`](../../db/my.vista.cnf), [`scripts/provision_db.ps1`](../../scripts/provision_db.ps1), `scripts/test_all.ps1 -IncludeCuj` orchestration (`VISTA_TEST_CONN_*` running `VISTA.Procurement -> VISTA.Accounting -> VISTA.Inventory -> VISTA.PointOfSale` sequentially on `vista_test`, without modifying [`scripts/test_all.ps1`](../../scripts/test_all.ps1)), and `Database/InventoryDbContractTests.vb`.
*   **Module Phase 2B Scope:** Implements `Domain/` (`4` files), `5` pure `Calculators/` (incl. [`AuditPriorityCalculator.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Calculators/AuditPriorityCalculator.vb)), [`InventoryPdfReportExporter.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Exporting/InventoryPdfReportExporter.vb), `6` `Repositories/` files (`InventoryStoreInterfaces.vb` and `5` implementations incl. [`RestockRequestStore.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Repositories/RestockRequestStore.vb)), `InventoryAccessGuard.vb` + `7` application `Services/` (incl. [`RestockRequestService.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Services/RestockRequestService.vb) and [`InventoryNotificationQueryService.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Services/InventoryNotificationQueryService.vb)), `InventoryServices.vb` + `InventoryShellHelper.vb` + Phase-1 UI/shell wiring (`LoginForm`, `InventoryMainForm`, `InventoryManagerShellForm`, `InventoryOwnerShellForm`, `Program.vb`, `PreviewHarness.vb`), `6` operational `UserControl`s (incl. `ExpiryAndShrinkageCompositeControl`), `7` `Dialogs/` (incl. [`RequestRestockDialog.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Dialogs/RequestRestockDialog.vb) and [`AuditPriorityDialog.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Dialogs/AuditPriorityDialog.vb); `10` non-login modals total), `AssemblyInfo.vb`, `Calculators/InventoryCalculatorTests.vb`, `Controls/InventoryUiLayoutTests.vb`, [`InventoryPdfReportExporterTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Exporting/InventoryPdfReportExporterTests.vb), `Services/InventoryServiceTests.vb`, [`InventoryNotificationQueryServiceTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Services/InventoryNotificationQueryServiceTests.vb), [`RestockRequestServiceTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Services/RestockRequestServiceTests.vb), and [`Wave2InventoryHardeningTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Wave2InventoryHardeningTests.vb) (`Verification Plan` Module Phase 2B gates).
*   **Phase 3 & Phase 5 Scope:** Implements `Database/InventoryCujTests.vb` (`[Trait("Category", "CUJ")]`), extends [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) with all `20` `VISTA.Inventory` preview keys (`35` PNGs under `AuditProfile = 'Strict'`), and updates the `4` documentation-parity files (`Verification Plan` Phase 3/5 and parity gates).

### Target Files to Create and Modify

#### A. Domain Types, Pure Calculators, Stores & Services (Module Phase 2B)

1.  **[`src/VISTA.Inventory/VISTA.Inventory/Domain/InventoryEnums.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Domain/InventoryEnums.vb)** (`Create`)
    *   Defines `RowLockMode`, `VelocityTier`, `StockoutRiskLevel`, `ExpiryBucket`, `DashboardFilterMode`, and `ShrinkageReasons.Allowed` (`{"Damage", "Spoilage", "Admin Error"}`).
2.  **[`src/VISTA.Inventory/VISTA.Inventory/Domain/InventoryModels.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Domain/InventoryModels.vb)** (`Create`)
    *   Defines the `7` mapped domain entity models (`ProductCategory`, `Product`, `ProductPriceHistoryEntry`, `StockAlertConfig`, `StockBatch`, `ShrinkageRecord` [with `CreatedAt`], and `StockAuditRecord`) per `§2.2`.
3.  **[`src/VISTA.Inventory/VISTA.Inventory/Domain/InventoryDtos.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Domain/InventoryDtos.vb)** (`Create`)
    *   Defines all typed request, audit-preparation, write, calculator, dashboard, detail, expiry, and movement DTOs per `§2.3` (`AuditPreparationDto` included; no cursor-paging DTO).
4.  **[`src/VISTA.Inventory/VISTA.Inventory/Domain/InventoryDateNormalization.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Domain/InventoryDateNormalization.vb)** (`Create`)
    *   Enforces `DateTimeKind.Utc` via `EnsureUtc`, derives `ManilaToday` from `ManilaBusinessClock.TodayManila`, and exposes `GetManilaTodayStartUtc`, `GetManilaNextDayStartUtc`, `GetManilaMonthStartUtc`, `ToManilaDate`, and `NormalizeManilaCalendarDateToUtcStart` locally over frozen `ManilaBusinessClock` (while `Repositories/*.vb` normalize `DATETIME(6)` reads via `MySqlReaderExtensions.GetUtcDateTime` / `GetNullableUtcDateTime`).
5.  **[`src/VISTA.Inventory/VISTA.Inventory/Calculators/StockValuationCalculator.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Calculators/StockValuationCalculator.vb)** (`Create`)
    *   Computes integer on-hand quantity, `TotalStockValue`, `4`-decimal weighted average cost, and oldest FIFO unit cost (`0D` across cost/value fields when out of stock).
6.  **[`src/VISTA.Inventory/VISTA.Inventory/Calculators/ExpiryCalculator.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Calculators/ExpiryCalculator.vb)** (`Create`)
    *   Classifies nullable batch expiration dates against Manila midnight boundaries into `Expired`, `NearExpiry`, or `Ok`.
7.  **[`src/VISTA.Inventory/VISTA.Inventory/Calculators/VelocityAndStockoutCalculator.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Calculators/VelocityAndStockoutCalculator.vb)** (`Create`)
    *   Computes 30-day POS net velocity (`Dead`–`Fast`, zero lifetime fallback) and integer ceiling stockout runway dates (`Critical <= 7.0D`, `Warning <= 14.0D`, `Ok` on `1`-decimal `ToEven` rounded days, avoiding `CDbl`).
8.  **[`src/VISTA.Inventory/VISTA.Inventory/Calculators/RetailPricingCalculator.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Calculators/RetailPricingCalculator.vb)** (`Create`)
    *   Evaluates ex-VAT retail revenue (`Pos_VatConfiguration` `0.12D` decimal fraction and `DefaultVatTreatment`) against oldest active FIFO unit cost (`0D` when out of stock -> `IsBelowCost = False`).
9.  **[`src/VISTA.Inventory/VISTA.Inventory/Repositories/InventoryStoreInterfaces.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Repositories/InventoryStoreInterfaces.vb)** (`Create`)
    *   Defines `IInventoryTransaction`, `IInventoryTransactionRunner`, `IInventoryCatalogStore`, `IStockOperationsStore` (retaining `GetExpectedAuditQuantityAsync` and making `tx` optional on `GetLatestRecordedUnitCostAsync`), and `IInventoryAnalyticsStore` per `§3`.
10. **[`src/VISTA.Inventory/VISTA.Inventory/Repositories/MySqlInventoryTransactionRunner.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Repositories/MySqlInventoryTransactionRunner.vb)** (`Create`)
    *   Executes transactional `MySqlConnector` work over `DbConnectionFactory`, `DeadlockRetryHelper` (`5` total attempts / `4` retries), and `IsolationLevel.ReadCommitted`.
11. **[`src/VISTA.Inventory/VISTA.Inventory/Repositories/InventoryCatalogStore.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Repositories/InventoryCatalogStore.vb)** (`Create`)
    *   Implements `IInventoryCatalogStore`: category/product CRUD, shared-locked delete guards, `SyncExistingAlertConfigMinimumThresholdAsync` (`RowVersion + 1`), `Inv_ProductPriceHistory`, `Pos_VatConfiguration`, single-SKU `Inv_StockAlertConfigs` read/upsert (`Error 1062` mapped to `ConcurrencyConflictException`), and `IsActiveAuthorizerAsync`.
12. **[`src/VISTA.Inventory/VISTA.Inventory/Repositories/StockOperationsStore.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Repositories/StockOperationsStore.vb)** (`Create`)
    *   Implements `IStockOperationsStore`: open period guard, `GetExpectedAuditQuantityAsync`, optional-`tx` `GetLatestRecordedUnitCostAsync`, `FOR UPDATE` batch operations, `Inv_StockMovements`, `Inv_ShrinkageRecords`, `Acc_ExpenseRecords` (binding `'Shrinkage'` and `'VISTA.Inventory'` literals), `Inv_StockAuditRecords`, bounded `GetShrinkageHistoryAsync` (`LIMIT @limit`), and joined `GetExpiryCandidateBatchesAsync` (`p.IsDeleted = 0`, returning `ExpiryCandidateRow`).
13. **[`src/VISTA.Inventory/VISTA.Inventory/Repositories/InventoryAnalyticsStore.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Repositories/InventoryAnalyticsStore.vb)** (`Create`)
    *   Implements `IInventoryAnalyticsStore`: active dashboard snapshot (including all `Inv_StockAlertConfigs` rows), product detail drill-down reads, and two-CTE/subquery `GetNetPosSalesByProductAsync` (`Pos_SalesTransactionLines` over `TransactionDate` minus `Pos_SalesReturns` over `ReturnDate`, both filtered on `Pos_SalesTransactions.IsVoided = 0`).
14. **`src/VISTA.Inventory/VISTA.Inventory/Services/{InventoryAccessGuard,ProductCatalogService,ExpiryTrackingService,ShrinkageService,InventoryAuditService,StockDashboardService}.vb`** (`Create`, `6` files)
    *   Enforces `INV_VIEW` read access via `InventoryAccessGuard.AssertCanView()` and implements all service contracts (`§4.2–§4.4`), role/elevation enforcement (`§5`), canonical lock ordering (`Acc_FinancialPeriods -> Inv_ProductCategories -> Inv_Products -> Inv_StockBatches -> Inv_StockAlertConfigs -> Sys_UserAccounts`) with `RowVersion` checked first, `IsActive = False` remaining-stock guard, single-owner `MinimumThreshold` sync, consolidated `Friend Shared Function PostLossWriteOffAsync(...)` strictly inside `Services/ShrinkageService.vb` over `IStockOperationsStore`, `ShrinkageService.GetSelectableBatchesAsync` + `GetShrinkageHistoryAsync`, `InventoryAuditService.GetAuditPreparationAsync` + expected-quantity cycle-count concurrency guards, and single-store `StockDashboardService(analyticsStore)`.

#### B. WinForms Composition Root, Role-Gated Shell, Controls & Modal Dialogs (Module Phase 2B)

15. **[`src/VISTA.Inventory/VISTA.Inventory/Forms/LoginForm.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Forms/LoginForm.vb)** (`Modify`)
    *   Enforces the `{Manager, Owner, SuperAdmin, InventoryClerk}` role gate before forced password rotation and on idle unlock (`SessionContext.ClearSession()` on denial of `Roles 4, 6, 7`).
16. **`src/VISTA.Inventory/VISTA.Inventory/Forms/{InventoryMainForm,InventoryManagerShellForm,InventoryOwnerShellForm}.{vb,Designer.vb,resx}` & `InventoryShellHelper.vb`** (`Modify`/`Create`, `10` files)
    *   Wires the `216px` sidebar (`pnlBrand`, `CreateSidebarNavFlow`, `btnSignOut`), `1048px` content host (`pnlHeader` with `lblUserBadge` + `1016px` usable grid width), `28px` status strip (`stsBar` with `stsUserRole`), single active-tab `60,000 ms` `System.Windows.Forms.Timer` (stopped on close), and idle-unlock modal/refresh-CTS/draft cleanup (`InventoryOwnerShellForm` strictly read-only).
17. **`src/VISTA.Inventory/VISTA.Inventory/{Program,InventoryServices}.vb` & [`PreviewHarness.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Preview/PreviewHarness.vb)** (`Modify`/`Create`)
    *   `Program.vb` constructs the `5` stores, `MySqlInventoryTransactionRunner`, `7` domain services, and `AuthenticationService` (`Auth`) and passes them into `InventoryServices`, routes authenticated roles to `InventoryMainForm` / `InventoryManagerShellForm` / `InventoryOwnerShellForm`, and delegates `#If DEBUG --preview-batch=` to `Preview/PreviewHarness.vb` (`§1`: `35` captures across `9` screens at `1280×720`/`1920×1080`, `LoginForm` `idle`/`rotation`/`error`, `10` natural-size non-login modals `<= 960×640`, and `4` `empty`/`error` states).
18. **`src/VISTA.Inventory/VISTA.Inventory/Controls/StockDashboardControl.{vb,Designer.vb,resx}`** (`Create`, `3` files)
    *   Renders `7` `VistaCardPanel` KPI cards, filters, modal triggers (`ProductDetailDialog`, `AlertConfigDialog`, `RequestRestockDialog`), `VistaStateOverlay`, cancellable refresh `CancellationTokenSource` (`IsDisposed`/`Disposing` guarded), and `973px` non-sortable grid (`§6.2`).
19. **`src/VISTA.Inventory/VISTA.Inventory/Controls/ProductManagementControl.{vb,Designer.vb,resx}`** (`Create`, `3` files)
    *   Renders search/category/`Show Archived` filters, editor/restore/history triggers, `ConcurrencyConflictForm` handling, and `903px` grid (`§6.2`).
20. **`src/VISTA.Inventory/VISTA.Inventory/Controls/StockAuditControl.{vb,Designer.vb,resx}`** (`Create`, `3` files)
    *   Binds `InventoryAuditService.GetAuditPreparationAsync` (`Expected`, `HasPriorBatchHistory`, `LatestRecordedUnitCost`, `HasExpiry`), `Counted Qty`, conditionally enabled `Surplus Cost` / `Surplus Expiry`, `Notes`, `Post Count` (`ConcurrencyConflictForm` recovery), `History / Latest Per SKU` toggle, and `888px` grid (`§6.2`).
21. **`src/VISTA.Inventory/VISTA.Inventory/Controls/ExpiryMonitorControl.{vb,Designer.vb,resx}`** (`Create`, `3` files)
    *   Renders lookahead window selector, at-risk KPI, `ManagerOverrideDialog`-gated `Write Off Expired Batch` flow (`ConcurrencyConflictForm` recovery), `VistaStateOverlay`, cancellable refresh `CancellationTokenSource` (`IsDisposed`/`Disposing` guarded), and `901px` grid (`§6.2`).
22. **`src/VISTA.Inventory/VISTA.Inventory/Controls/ShrinkageControl.{vb,Designer.vb,resx}`** (`Create`, `3` files)
    *   Binds `ShrinkageService.GetSelectableBatchesAsync` for optional unexpired batch selection with FIFO fallback, `Damage`/`Spoilage`/`Admin Error` reasons, notes, `ManagerOverrideDialog`, `ConcurrencyConflictForm` on targeted batches, current Manila-month `Total Loss` KPI, bounded `200`-row shrinkage history (`GetShrinkageHistoryAsync`), and `965px` non-sortable grid (`§6.2`).
23. **`src/VISTA.Inventory/VISTA.Inventory/Dialogs/ProductDetailDialog.{vb,Designer.vb,resx}`** (`Create`, `3` files)
    *   Displays FIFO batches (with `Lot #` and `Source / PO`), shrinkage history, and 30-day stock movements across tabs inside `<= 960×640`.
24. **`src/VISTA.Inventory/VISTA.Inventory/Dialogs/PriceHistoryDialog.{vb,Designer.vb,resx}`** (`Create`, `3` files)
    *   Presents `Inv_ProductPriceHistory` filtered by selected product or `All Products`.
25. **`src/VISTA.Inventory/VISTA.Inventory/Dialogs/ProductEditorDialog.{vb,Designer.vb,resx}`** (`Create`, `3` files)
    *   Manages product creation/editing (sole `MinimumThreshold` editor), invokes `EvaluateRetailPriceMarginAsync` negative-margin confirmation, requires `PriceChangeReason` + `ManagerOverrideDialog` on `InventoryClerk` price edits, and handles `ConcurrencyConflictForm`.
26. **`src/VISTA.Inventory/VISTA.Inventory/Dialogs/CategoryEditorDialog.{vb,Designer.vb,resx}`** (`Create`, `3` files)
    *   Manages `Inv_ProductCategories` creation, updates, soft-deletes, `Show Archived` reactivation, and `ConcurrencyConflictForm` recovery.
27. **`src/VISTA.Inventory/VISTA.Inventory/Dialogs/AlertConfigDialog.{vb,Designer.vb,resx}`** (`Create`, `3` files)
    *   Edits `ExpiryAlertDays` and `IsAlertEnabled` per SKU (displaying product `MinimumThreshold` read-only) with `ConcurrencyConflictForm` recovery.

#### C. Offline Unit Tests (Module Phase 2B)

28. **[`src/VISTA.Inventory/VISTA.Inventory.Tests/Calculators/InventoryCalculatorTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Calculators/InventoryCalculatorTests.vb)** & **[`InventoryUiLayoutTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Controls/InventoryUiLayoutTests.vb)** (`Create`)
    *   Verifies `StockValuationCalculator` (`unexpired` Manila midnight cutoff, `4-decimal ToEven` weighted cost, oldest FIFO cost, `0D` empty fields), `ExpiryCalculator` (`Nothing` expiry -> `Ok`, `Expired`, `NearExpiry` inclusive bound), `VelocityAndStockoutCalculator` (`lookbackDays < 1`, zero lifetime fallback, `7.0D`/`14.0D` rounded thresholds, integer ceiling days without `CDbl`), and `RetailPricingCalculator` (`0.12D` `Vatable` ex-VAT stripping vs. `Exempt`/`ZeroRated`, `0D` out-of-stock).
29. **[`src/VISTA.Inventory/VISTA.Inventory.Tests/Services/InventoryServiceTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Services/InventoryServiceTests.vb)** (`Create`)
    *   Verifies all `5` services offline via store doubles with `<Collection("SessionContext")>` cleanup:
        *   `SessionWriteGuard` denials (`Owner`, `Roles 4, 6, 7`), inactive `AuthorizedBy` rejections, `ConcurrencyConflictException` races, `.Trim()` / `Enum.IsDefined` / missing-SKU validation, and missing/closed period rejections.
        *   `ProductCatalogService`: canonical lock order & `RowVersion`-first checks, string length/cost bounds on create/update, shared-locked delete guards (`IsDeleted = 0` children, remaining/expired batches), `IsActive = False` blocked while remaining stock exists, `Restore*` (`IsDeleted = 1`, parent `Category.IsDeleted = 0`, `Error 1062`), forward threshold sync (`Inv_StockAlertConfigs.RowVersion + 1`), price history skipped on create and logged on price edit (`IsBelowCost` warning, `Manager` override), and `SaveAlertConfigAsync` (first-insert `1062` conflict, zero `Inv_Products.RowVersion` bump).
        *   `ExpiryTrackingService`, `ShrinkageService`, `InventoryAuditService`: `WriteOffExpiredBatchAsync` (deactivated non-deleted SKU allowance, `ProductId` mismatch, `RowVersion`-before-quantity check, `'Shrinkage'` GL posting via `ShrinkageService.PostLossWriteOffAsync`), `ShrinkageService` (`GetSelectableBatchesAsync`, disallowed `"Expiry"` reason, targeted vs. unexpired FIFO `4-decimal ToEven` unit cost, `SourceReferenceId`, `GetShrinkageHistoryAsync`), and `InventoryAuditService` (`GetAuditPreparationAsync`, `ExpectedSystemQuantity` conflict, `PhysicalCount < 0`, surplus `>= 0.01D` cost vs. latest batch cost, `HasExpiry` validation, zero GL/override writes).
        *   `StockDashboardService`: single-store constructor `(analyticsStore)`, `30`-day Manila `[-(30-1), +1)` velocity bounds, `Dead` behavior, `StockStatus` (`Alerts Off` / `Out` / `Low` / `Normal`), batch `ExpiryBucket` rollup, and `GetProductDetailAsync` (`ComputeValuation`, `movementCutoffUtc`; `LowOrOut` UI filter resides in `StockDashboardControl`).

#### D. Live MariaDB CUJ Tests, Visual Previews & Doc Parity (Phase 3)

30. **[`src/VISTA.Inventory/VISTA.Inventory.Tests/Database/InventoryCujTests.vb`](../../src/VISTA.Inventory/VISTA.Inventory.Tests/Database/InventoryCujTests.vb)** (`Create`, `[Trait("Category", "CUJ")]`, `<Collection("SessionContext")>`)
    *   Verifies CUJ 1–4 against `vista_test` alongside `InventoryDbContractTests.vb` ([`vista_schema_ddl.md`](vista_schema_ddl.md) `Items 8–9`): executes all application workflows plus live `Sys_UserAccounts` `AuthenticationService` role-gate and `ManagerOverrideDialog` elevation DB checks (rotating `manager`'s `LastPasswordChangeAt` in fixture setup and restoring `Sys_UserAccounts` in `Finally`; testing invalid credentials, `InventoryClerk` approver denial, locked/inactive/unrotated manager denial, and valid `Manager`/`SuperAdmin` `AuthorizedBy` persistence) on `VISTA_TEST_CONN_INV` (seeding `SessionContext`), and uses `VISTA_TEST_CONN_ADMIN` solely to set up **un-receipted** synthetic POS velocity fixtures (zero `Pos_OfficialReceipts` rows so BIR triggers never block teardown), VAT/closed-period fixtures, and `Try ... Finally` baseline restoration (`Pos_VatConfiguration`, `Sys_UserAccounts`, `Inv_Products` `1..20`, `Inv_ProductCategories` `1..4`, `Acc_FinancialPeriods`, plus child-before-parent deletion of synthetic rows so downstream `VISTA.PointOfSale.Tests` runs without interference).
    *   Asserts live `v_CurrentStock`/`v_InventoryValuation` parity, 30-day two-CTE net POS velocity (`Pos_SalesTransactionLines` minus in-window `Pos_SalesReturns`), `IsAlertEnabled = 0` suppression, CUJ 2 catalog guards (duplicate `ActiveSku` `Error 1062`, blocked delete with remaining/expired stock, blocked `IsActive = False` with stock, `RestoreProductAsync` parent check, threshold sync, price edit override + `Inv_ProductPriceHistory`), dual-session `ConcurrencyConflictException` on `WriteOffExpiredBatchAsync`, targeted `RecordShrinkageAsync`, and `PerformStockCountAsync` (`ExpectedSystemQuantity`), serialized non-targeted FIFO shrinkage balance checks, `Acc_ExpenseRecords` GL rows, and `Inv_StockAuditRecords` persistence.
31. **[`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1)** (`Modify` — Phase 3 / Phase 5)
    *   Executes `VISTA.Inventory.exe --preview-batch` under `AuditProfile = 'Strict'` across `35` captures (`9` screens at `1280×720` and `1920×1080`, `LoginForm` `idle`/`rotation`/`error`, `10` non-login natural-size modals, and `4` `empty`/`error` states).
32. **[`docs/designs/vista_inventory.md`](vista_inventory.md)** (`Modify`)
    *   Updates line `4` `**Status:** Draft` to `Implemented`.
33. **[`docs/designs/vista_4app_architecture.md`](vista_4app_architecture.md)** (`Modify`)
    *   Updates Document `4` row (`## Overview`, line `28`) `Draft` -> `Implemented` and synchronizes `§6.7`.
34. **[`docs/designs/SITEMAP.md`](SITEMAP.md)** (`Modify`)
    *   Synchronizes Document `4` `Description` column summary upon Phase 3 completion.
35. **[`docs/README.md`](../README.md)** (`Modify`)
    *   Synchronizes active documentation indices and verified test metrics upon Phase 3 completion.

---

### Verification Plan

*   **Module Phase 2B — Parity, Build & Offline Coverage:**
    *   [`scripts/verify_shared_primitives.ps1`](../../scripts/verify_shared_primitives.ps1) exits `0`, confirming `35/35` `Shared/` parity, strict VB.NET compiler flags, zero cross-solution `<ProjectReference>` links, and pinned NuGet packages (`QuestPDF 2026.5.0`).
    *   [`scripts/build_all.ps1`](../../scripts/build_all.ps1) exits `0`, confirming zero-warning `Release` compilation of `VISTA.Inventory.slnx`.
    *   `dotnet test src/VISTA.Inventory/VISTA.Inventory.slnx --filter "Category!=CUJ" --collect:"XPlat Code Coverage"` passes `100%` with zero skipped assertions and satisfies Cobertura `>= 90%` branch coverage on `Calculators/` and `>= 85%` statement coverage on the `7` `Services/`; unmodified [`scripts/test_all.ps1`](../../scripts/test_all.ps1) passes offline suites across all `4` solutions.
*   **Phase 3 & Phase 5 — Live MariaDB CUJ & Fluent Light `Strict` Visual Verification:**
    *   After applying [`db/my.vista.cnf`](../../db/my.vista.cnf) (`vista_schema_ddl.md` `§7`), unmodified `scripts/test_all.ps1 -IncludeCuj` invokes `scripts/provision_db.ps1 -Database vista_test -Recreate` (using isolated `vista_test_*` accounts) and executes `VISTA.Procurement -> VISTA.Accounting -> VISTA.Inventory -> VISTA.PointOfSale` sequentially with exit `0` and `0` skipped assertions (`100%` pass across `InventoryDbContractTests` and `InventoryCujTests`, preserving full `vista_test` baseline fixtures including `20` `Inv_Products`, `4` `Inv_ProductCategories`, `Pos_VatConfiguration`, and `Acc_FinancialPeriods`).
    *   [`scripts/preview_ui.ps1`](../../scripts/preview_ui.ps1) exits `0` under `AuditProfile = 'Strict'` across all `35` `VISTA.Inventory` captures (`1280×720`, `1920×1080`, `10` non-login natural modals, and `empty`/`error` states), and passes Layer-2 Blind Visual Critic review (`0 BLOCKER, 0 MAJOR`).
*   **Workspace & Documentation Parity Gate:**
    *   [`SITEMAP.md`](SITEMAP.md) (`Description`), [`docs/README.md`](../README.md) (indices and test metrics), [`vista_4app_architecture.md`](vista_4app_architecture.md) (`## Overview` `L28` & `§6.7`), and [`docs/designs/vista_inventory.md`](vista_inventory.md) (`L4`) match implemented status and architecture, [`GEMINI.md`](../../GEMINI.md) and [`AGENTS.md`](../../AGENTS.md) (each `<= 24,000` bytes) remain the only markdown files in the repository root, and `git status --short` reports an empty working tree.

--------------------------------------------------------------------------------

## Proposal Reconciliation Addendum (Groups 5–8)

Delivered by [`vista_proposal_reconciliation.md`](vista_proposal_reconciliation.md) and supersedes earlier wording in this document:

*   **Dashboard:** `StockDashboardControl` uses a Two-Row Compact KPI Band (`4` cards at `25%` + `3` cards at `33.3%`, `7` total) including `Critical Stockout` and `Monthly Shrinkage (PHT)` (`StockDashboardDto.MonthlyShrinkageValue` via `GetTotalShrinkageValueAsync`).
*   **Mutually exclusive `Critical` / `Low`:** `DashboardFilterMode.Critical` and `CriticalStockCount` are added; `DashboardFilterMode.LowOrOut` narrows to non-critical low stock and is displayed as `"Low Stock"`. The bell and PDF summary report both counts.
*   **Labels:** the shrinkage form uses `"Stock Out / Shrinkage (Reason):"` and the sub-tab `"Stock Out / Shrinkage"` (legacy `"Shrinkage Log"` / `"Shrinkage"` aliases remain).
*   **Audit logging:** `SHRINKAGE_RECORDED`, `INVENTORY_AUDIT_POSTED`, and `RESTOCK_REQUESTED` are written via `InsertActivityLogAsync` inside the business transaction; `LOGOUT` is logged from the pre-shell session snapshot in `Program.vb`, including `SwitchUser` and idle-lock exits.

---

## Wave 1 Closed-Loop Restock Signal Addendum (2026-12-15)

*   **Closed-Loop Restock Requests:** [`RestockRequestService.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Services/RestockRequestService.vb), [`RestockRequestStore.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Repositories/RestockRequestStore.vb), and [`RequestRestockDialog.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Dialogs/RequestRestockDialog.vb) (launched from [`StockDashboardControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/StockDashboardControl.vb) and the Tools menu) allow Inventory clerks/managers to submit and cancel `Pur_RestockRequests` with live stock and 30-day POS velocity snapshots, duplicate-open-request prevention, and `RowVersion` concurrency guards.

## Wave 2 Inventory Hardening Addendum (2026-12-15)

*   **Supplier Lot Visibility:** [`InventoryAnalyticsStore.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Repositories/InventoryAnalyticsStore.vb) and [`StockOperationsStore.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Repositories/StockOperationsStore.vb) project `Inv_StockBatches.SupplierLotNumber` into [`ProductDetailDialog.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Dialogs/ProductDetailDialog.vb) (`Lot #` + `Source / PO`) and [`ExpiryMonitorControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/ExpiryMonitorControl.vb) (`PO / Lot`).
*   **Cycle-Count Priority Queue:** [`AuditPriorityCalculator.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Calculators/AuditPriorityCalculator.vb) and [`InventoryAuditService.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Services/InventoryAuditService.vb) (`GetAuditPriorityQueueAsync`) rank active SKUs by audit staleness, velocity tier, stock value, and recent 30-day shrinkage, surfaced via [`AuditPriorityDialog.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Dialogs/AuditPriorityDialog.vb) from [`StockAuditControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/StockAuditControl.vb).
*   **Shrinkage & Disposal Certificate PDF & Bell Parity:** [`InventoryPdfReportExporter.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Exporting/InventoryPdfReportExporter.vb) (`GenerateShrinkageDisposalPdf`, accessible from [`ShrinkageControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/ShrinkageControl.vb) and [`ExpiryMonitorControl.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Controls/ExpiryMonitorControl.vb) `"Export / Tools"`) generates disposal/shrinkage certificates, and [`InventoryNotificationQueryService.vb`](../../src/VISTA.Inventory/VISTA.Inventory/Services/InventoryNotificationQueryService.vb) reads exact `ExpiredBatchCount` and `NearExpiryBatchCount` from `StockDashboardService` (`94` executed unit test cases [`90` unit test methods] + `7` CUJ tests passing; `35` Strict preview PNGs).
