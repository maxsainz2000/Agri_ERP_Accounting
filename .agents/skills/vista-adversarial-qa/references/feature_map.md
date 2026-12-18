# VISTA 4-App User-Perspective Feature Map

Shared vocabulary for desktop QA (`vista-adversarial-qa`): maps **Feature → Role & UI Entry Path → Proof of Correctness (UI + MariaDB / GL)** across all 4 executables.

---

## 1. `VISTA.Procurement` (`vista_pur`)

| Feature | Roles & UI Entry Path | Proof of Correctness (UI Signal + DB / GL Invariant) | Charter |
| :--- | :--- | :--- | :--- |
| **Purchasing KPIs & Spend** | Clerk / Manager (`Owner` read-only) -> `Dashboard` tab | KPI cards + spend bar chart render without scrollbars; totals match `Pur_PurchaseOrders` | [`02_procurement.md`](charters/02_procurement.md) |
| **Purchase Order Lifecycle** | Clerk / Manager -> `Purchase Orders` tab -> `New PO` (`PurchaseOrderEditorDialog`) / `Submit` / `Cancel` (`CancelPurchaseOrderDialog`) | Status transitions `Draft -> Submitted -> Received -> Verified -> Closed` or `Cancelled` (with audit reason); `RowVersion` conflict shows `ConcurrencyConflictForm` | [`02_procurement.md`](charters/02_procurement.md) |
| **Goods Receiving & 20% Markup** | Clerk / Manager -> `Goods Receiving` tab -> Receive PO lines | Creates `Inv_StockBatches` (`InitialGlCost`/`RemainingGlCost`) + `Inv_StockMovements` (`Purchase`); auto-prices retail at `20%` ex-VAT markup; posts GL `Inventory`/`InputVat` Dr vs `AccountsPayable` Cr | [`02_procurement.md`](charters/02_procurement.md), [`06_synergy_relay.md`](charters/06_synergy_relay.md) |
| **Vendor Return (RTV)** | Clerk / Manager -> `Purchase Orders` / `VendorReturnDialog` / `VendorReturnHistoryDialog` | Reverses batch `QuantityRemaining`/`RemainingGlCost`, reduces AP, posts GL reversal + rounding variance | [`02_procurement.md`](charters/02_procurement.md) |
| **Vendors, Catalog & Price Alerts** | Clerk / Manager -> `Suppliers & Reorder` composite (`VendorDirectoryControl`, `VendorCatalogControl`, `PriceChangeAlertsDialog`) | `VendorEditorDialog` & `AddCatalogProductDialog` persist supplier terms; cost variance triggers alert acknowledgement | [`02_procurement.md`](charters/02_procurement.md) |
| **Accounts Payable (Net-30)** | Clerk / Manager -> `Accounts Payable` tab -> `Record Payment` (`RecordPaymentDialog`) | Partial/full settlement updates AP balance and posts GL `AccountsPayable` Dr vs `Cash`/`CashInBank` Cr | [`02_procurement.md`](charters/02_procurement.md) |
| **Reorder & Restock Consolidation** | Clerk / Manager -> `Suppliers & Reorder` (`ReorderSuggestionsControl`, `ReorderConfigEditDialog`, `ReorderToPoDialog`) | Consolidates low-stock suggestions & Inventory restock requests into a `Draft` PO | [`02_procurement.md`](charters/02_procurement.md) |

---

## 2. `VISTA.Inventory` (`vista_inv`)

| Feature | Roles & UI Entry Path | Proof of Correctness (UI Signal + DB / GL Invariant) | Charter |
| :--- | :--- | :--- | :--- |
| **FIFO Stock Valuation & Velocity** | Clerk / Manager (`Owner` read-only) -> `Stock Dashboard` (`StockDashboardControl`, `ProductDetailDialog`) | Unexpired `Inv_StockBatches` FIFO valuation, 30-day sales velocity, and runway days match DB | [`03_inventory.md`](charters/03_inventory.md) |
| **Product & Category Catalog** | Clerk / Manager -> `Products` tab (`ProductManagementControl`, `ProductEditorDialog`, `CategoryEditorDialog`, `PriceHistoryDialog`) | SKU edits & ex-VAT margin pricing log to `Inv_PriceHistory`; Manager elevation via `ManagerOverrideDialog` for clerk price edits | [`03_inventory.md`](charters/03_inventory.md) |
| **Cycle Count & Audit Variance** | Clerk / Manager -> `Stock Audit` tab (`StockAuditControl`, `AuditPriorityDialog`) | Physical vs. system variance adjusts `Inv_StockBatches` + `Inv_StockMovements` and posts `AuditVariance` GL entry | [`03_inventory.md`](charters/03_inventory.md) |
| **Expiry Monitor & Shrinkage** | Clerk / Manager -> `Expiry & Shrinkage` composite (`ExpiryMonitorControl`, `ShrinkageControl`, `ManagerOverrideDialog`) | Expired/damaged write-off deducts FIFO `QuantityRemaining`/`RemainingGlCost` and posts `ShrinkageExpense` Dr vs `Inventory` Cr (requires Manager override for clerks) | [`03_inventory.md`](charters/03_inventory.md) |
| **Closed-Loop Restock Request** | Clerk / Manager -> `RequestRestockDialog` / `AlertConfigDialog` | Inserts restock request visible in `VISTA.Procurement` `ReorderToPoDialog` | [`03_inventory.md`](charters/03_inventory.md) |

---

## 3. `VISTA.PointOfSale` (`vista_pos`)

| Feature | Roles & UI Entry Path | Proof of Correctness (UI Signal + DB / GL Invariant) | Charter |
| :--- | :--- | :--- | :--- |
| **Counter Barcode Checkout** | Cashier / Manager -> `Sales Cart` (`SalesCartControl`, `F2` search, `F4` tender, `F8` discount `CartDiscountDialog`, `F12` complete) | `Pos_SalesTransactions` + `Pos_OfficialReceipts` (SHA-256 chain) + FIFO `Inv_SaleCogs` + GL (`Cash`/`AR` Dr, `SalesRevenue`/`OutputVat` Cr, `COGS` Dr / `Inventory` Cr) | [`04_pos.md`](charters/04_pos.md), [`06_synergy_relay.md`](charters/06_synergy_relay.md) |
| **E-Wallet (Xendit Sandbox)** | Cashier -> `Sales Cart` (GCash / Bank Transfer) -> `EWalletPaymentDialog` | `Pos_PaymentIntents` transitions `Pending -> Paid -> Completed`; `PaidUnreconciled` retry recovers cleanly without double deduction | [`04_pos.md`](charters/04_pos.md) |
| **Cashier Shifts (`X/Z-Reading`)** | Cashier / Manager -> `Shifts (X/Z)` (`ShiftManagementControl`, `ShiftCloseDialog`, `DailySummaryControl`) | `Pos_CashierShifts` `Open -> Closed` with blind cash count, `CashShortOver` GL posting, and X/Z-Reading report | [`04_pos.md`](charters/04_pos.md) |
| **Returns & Manager Voids** | Cashier (with `ManagerOverrideDialog`) / Manager -> `Transactions` (`TransactionHistoryControl`, `SalesReturnDialog`, `VoidTransactionDialog`, `ReceiptPreviewDialog`) | Partial/full return restores selected FIFO `Inv_SaleCogs` slices & reverses VAT/revenue; Void requires unreturned sale in open shift & unfiled VAT period | [`04_pos.md`](charters/04_pos.md) |
| **Customer *Utang* Credit** | Cashier / Manager -> `Credit (Utang)` (`CreditManagementControl`, `CreditCustomerPickerDialog`, `CreditAccountEditorDialog`, `RecordCreditPaymentDialog`, `CreditAccountHistoryDialog`) | Enforces `CreditLimit`, tracks `Overdue (>= 30d)`, settles AR via Cash/GCash/BankTransfer with GL `Cash` Dr vs `AccountsReceivable` Cr | [`04_pos.md`](charters/04_pos.md) |
| **POS VAT & Receipt Settings** | Manager / SuperAdmin -> `VAT Settings` (`VatSettingsControl`) | Updates `Pos_VatConfiguration` (Non-VAT vs. 12% VAT) reflected immediately in cart totals and `lblNoticeBanner` | [`04_pos.md`](charters/04_pos.md) |

---

## 4. `VISTA.Accounting` (`vista_acc`)

| Feature | Roles & UI Entry Path | Proof of Correctness (UI Signal + DB / GL Invariant) | Charter |
| :--- | :--- | :--- | :--- |
| **Owner Executive Overview** | Accountant / Manager / `Owner` (read-only) -> `Owner Overview` (`OwnerDashboardControl`, `FinancialOverviewControl`) | Live cash, AR/AP, inventory valuation, 6-month trend, and `WhatThisMeansCalculator` alerts match GL & operational tables | [`05_accounting.md`](charters/05_accounting.md) |
| **General Ledger & Close** | Accountant / Manager / SuperAdmin -> `General Ledger` (`GeneralLedgerControl`) | Chart of Accounts, Trial Balance (`SUM(Dr) = SUM(Cr)`), manual adjusting/reversal entries, and period/fiscal-year close | [`05_accounting.md`](charters/05_accounting.md) |
| **Financial Statements & Aging** | Accountant / Manager / `Owner` -> `Statements` (`FinancialStatementsControl`, `IncomeStatementControl`, `SalesSummaryControl`) | P&L, Balance Sheet (`Assets = Liabilities + Equity`), Indirect Cash Flow, AR/AP Aging, and Sub-Ledger Reconciliation | [`05_accounting.md`](charters/05_accounting.md) |
| **BIR Tax Returns & RELIEF** | Accountant / Manager -> `BIR Tax` (`VatReturnControl`, `VatReliefControl`) | Generates/files `2550M`, `2550Q`, `2551Q` + `SLS`/`SLP` schedules; locks filed periods against backdated voids/edits (`SQLSTATE 45000`) | [`05_accounting.md`](charters/05_accounting.md) |
| **Tamper Audit & RBAC** | Accountant / SuperAdmin -> `Tamper Audit` (`TamperAuditControl`), `User & RBAC` (`UserPermissionManagementControl` + DB backup) | SHA-256 Official Receipt chain verification (`0` tampered); user/role permission updates & `Sys_ActivityLogs` audit trail | [`05_accounting.md`](charters/05_accounting.md), [`01_auth_rbac.md`](charters/01_auth_rbac.md) |

---

## 5. Cross-Cutting Auth, Concurrency & DPI Invariants

- **Phase 0 `150%` DPI & RAM Gate:** [`00_smoke_dpi.md`](charters/00_smoke_dpi.md) (`<= 450 MB` RAM, zero horizontal scrollbars at `1280x720`).
- **Auth, Password Rotation & Lockout:** [`01_auth_rbac.md`](charters/01_auth_rbac.md) (5-strike lockout, `Owner` read-only chrome, `ManagerOverrideDialog`).
- **4-App MariaDB Synergy Relay:** [`06_synergy_relay.md`](charters/06_synergy_relay.md) (`Procurement -> Inventory -> POS -> Accounting` end-to-end GL & stock parity).
