# VISTA 4-App User-Perspective Feature Map

Shared vocabulary for desktop QA (`vista-adversarial-qa`): maps **Feature → Role & UI Entry Path → Proof of Correctness (UI + MariaDB / GL)** across all 4 executables.

---

## 1. `VISTA.Procurement` (`vista_pur`)

| Feature | Roles & UI Entry Path | Proof of Correctness (UI Signal + DB / GL Invariant) | Charter |
| :--- | :--- | :--- | :--- |
| **Purchasing KPIs & Spend** | Clerk / Manager (`Owner` read-only) -> `Dashboard` tab | KPI cards + spend bar chart render without scrollbars; totals match `Pur_PurchaseOrders` | [`02_procurement.md`](charters/02_procurement.md) |
| **Purchase Order Lifecycle** | Clerk / Manager -> `Purchase Orders` tab -> `New PO` (`PurchaseOrderEditorDialog`) / `Submit` / `Cancel` (`CancelPurchaseOrderDialog`) | Status transitions `Draft -> Submitted -> Received -> Verified -> Closed` or `Cancelled` (with audit reason); `RowVersion` conflict shows `ConcurrencyConflictForm` | [`02_procurement.md`](charters/02_procurement.md) |
| **Goods Receiving & 20% Markup** | Clerk / Manager -> `Receiving` tab -> Receive PO lines | Creates `Inv_StockBatches` (`InitialGlCost`/`RemainingGlCost`) + `Inv_StockMovements` (`Purchase`); auto-prices retail at `20%` ex-VAT markup; posts GL `Inventory`/`InputVat` Dr vs `AccountsPayable` Cr | [`02_procurement.md`](charters/02_procurement.md), [`06_synergy_relay.md`](charters/06_synergy_relay.md) |
| **Vendor Return (RTV)** | Clerk / Manager -> `Purchase Orders` / `VendorReturnDialog` / `VendorReturnHistoryDialog` | Reverses batch `QuantityRemaining`/`RemainingGlCost`, reduces AP, posts GL reversal + rounding variance | [`02_procurement.md`](charters/02_procurement.md) |
| **Vendors, Catalog & Price Alerts** | Clerk / Manager -> `Suppliers & Reorder` composite (`VendorDirectoryControl`, `VendorCatalogControl`, `PriceChangeAlertsDialog`) | `VendorEditorDialog` & `AddCatalogProductDialog` persist supplier terms; cost variance triggers alert acknowledgement | [`02_procurement.md`](charters/02_procurement.md) |
| **Accounts Payable (Net-30)** | Clerk / Manager -> `Accounts Payable` tab -> `Record Payment` (`RecordPaymentDialog`) | Partial/full settlement updates AP balance and posts GL `AccountsPayable` Dr vs `CashOnHand`/`CashInBank` Cr | [`02_procurement.md`](charters/02_procurement.md) |
| **Reorder & Restock Consolidation** | Clerk / Manager -> `Suppliers & Reorder` (`ReorderSuggestionsControl`, `ReorderConfigEditDialog`, `ReorderToPoDialog`) | Consolidates low-stock suggestions & Inventory restock requests into a `Draft` PO | [`02_procurement.md`](charters/02_procurement.md) |

---

## 2. `VISTA.Inventory` (`vista_inv`)

| Feature | Roles & UI Entry Path | Proof of Correctness (UI Signal + DB / GL Invariant) | Charter |
| :--- | :--- | :--- | :--- |
| **FIFO Stock Valuation & Velocity** | Clerk / Manager (`Owner` read-only) -> `Stock Dashboard` (`StockDashboardControl`, `ProductDetailDialog`) | Unexpired `Inv_StockBatches` FIFO valuation, 30-day sales velocity, and runway days match DB | [`03_inventory.md`](charters/03_inventory.md) |
| **Product & Category Catalog** | Clerk / Manager -> `Products & Pricing` tab (`ProductManagementControl`, `ProductEditorDialog`, `CategoryEditorDialog`, `PriceHistoryDialog`) | SKU edits & ex-VAT margin pricing log to `Inv_PriceHistory`; Manager elevation via `ManagerOverrideDialog` for clerk price edits | [`03_inventory.md`](charters/03_inventory.md) |
| **Cycle Count & Audit Variance** | Clerk / Manager -> `Stock Audit` tab (`StockAuditControl`, `AuditPriorityDialog`) | Physical vs. system variance adjusts `Inv_StockBatches` + `Inv_StockMovements` and posts `AuditVariance` GL entry | [`03_inventory.md`](charters/03_inventory.md) |
| **Expiry Monitor & Shrinkage** | Clerk / Manager -> `Expiry & Shrinkage` composite (`ExpiryMonitorControl`, `ShrinkageControl`, `ManagerOverrideDialog`) | Expired/damaged write-off deducts FIFO `QuantityRemaining`/`RemainingGlCost` and posts `ShrinkageExpense` Dr vs `Inventory` Cr (requires Manager override for clerks) | [`03_inventory.md`](charters/03_inventory.md) |
| **Closed-Loop Restock Request** | Clerk / Manager -> `RequestRestockDialog` / `AlertConfigDialog` | Inserts restock request visible in `VISTA.Procurement` `ReorderToPoDialog` | [`03_inventory.md`](charters/03_inventory.md) |

---

## 3. `VISTA.PointOfSale` (`vista_pos`)

| Feature | Roles & UI Entry Path | Proof of Correctness (UI Signal + DB / GL Invariant) | Charter |
| :--- | :--- | :--- | :--- |
| **Counter Barcode Checkout** | Cashier / Manager -> `Counter Checkout` (`SalesCartControl`: `F2` search, `F4` cart discount `CartDiscountDialog`, `F8` hold/recall cart, `F12` complete checkout) | `Pos_SalesTransactions` + `Pos_OfficialReceipts` (SHA-256 chain) + FIFO `Inv_SaleCogs` + GL (`CashOnHand`/`AccountsReceivable` Dr, `SalesRevenue`/`OutputVat` Cr, `CostOfGoodsSold` Dr / `Inventory` Cr) | [`04_pos.md`](charters/04_pos.md), [`06_synergy_relay.md`](charters/06_synergy_relay.md) |
| **E-Wallet (Xendit Sandbox)** | Cashier -> `Counter Checkout` (GCash / Bank Transfer) -> `EWalletPaymentDialog` | `Pos_PaymentIntents` transitions `Pending -> Paid -> Completed`; `PaidUnreconciled` retry recovers cleanly without double deduction | [`04_pos.md`](charters/04_pos.md) |
| **Cashier Shifts (`X/Z-Reading`)** | Cashier / Manager -> `Shifts (X/Z)` (`ShiftManagementControl`, `ShiftCloseDialog`, `DailySummaryControl`) | `Pos_CashierShifts` `Open -> Closed` with blind cash count, `CashShortOver` GL posting, and X/Z-Reading report | [`04_pos.md`](charters/04_pos.md) |
| **Returns & Manager Voids** | Return: Cashier (with `ManagerOverrideDialog`) / Manager; Void: Manager / SuperAdmin only (`btnVoid` hidden/disabled for Cashier) -> `Transactions` (`TransactionHistoryControl`, `SalesReturnDialog`, `VoidTransactionDialog`, `ReceiptPreviewDialog`) | Partial/full return restores selected FIFO `Inv_SaleCogs` slices & reverses VAT/revenue; Void requires unreturned sale in open shift; filed-period void/return blocking is enforced in app transactions via `HasFiledVatReturnCoveringAsync` (`LOCK IN SHARE MODE`, throwing `InvalidOperationException`) | [`04_pos.md`](charters/04_pos.md) |
| **Customer *Utang* Credit** | Cashier / Manager -> `Utang (Credit)` (`CreditManagementControl`, `"Select Customer"` modal `CreditCustomerPickerDialog`, `CreditAccountEditorDialog`, `RecordCreditPaymentDialog`, `CreditAccountHistoryDialog`) | Enforces zero-balance gate (`Pos_CreditAccounts.IsBlocked = 0` and `CurrentBalance = 0.0000`); `CreditCustomerPickerDialog` (`dgvCustomers`) displays `Eligibility` (`Eligible (₱0.00)` / `Blocked (₱<balance>)`) while `CreditManagementControl` (`dgvAccounts`) displays statuses (`Blocked (Overdue)`, `Blocked`, `Overdue`, `Open`, `Cleared`); settles AR via Cash/GCash/BankTransfer with GL `CashOnHand`/`CashInBank`/`EWalletClearing` Dr vs `AccountsReceivable` Cr | [`04_pos.md`](charters/04_pos.md) |
| **POS VAT & Receipt Settings** | Manager / SuperAdmin -> top-bar `btnTopVatSettings` (opens modal `"VAT & Official Receipt Settings"` hosting `VatSettingsControl`) | Updates `Pos_VatConfiguration` (Non-VAT vs. 12% VAT) reflected immediately in `lblVatCap` on `Counter Checkout` | [`04_pos.md`](charters/04_pos.md) |

---

## 4. `VISTA.Accounting` (`vista_acc`)

| Feature | Roles & UI Entry Path | Proof of Correctness (UI Signal + DB / GL Invariant) | Charter |
| :--- | :--- | :--- | :--- |
| **Owner Executive Overview** | Accountant / Manager / `Owner` (read-only) -> `Overview` (`OwnerDashboardControl`, `FinancialOverviewControl`) | Live cash, AR/AP, inventory valuation, 6-month trend, and `WhatThisMeansCalculator` alerts match GL & operational tables | [`05_accounting.md`](charters/05_accounting.md) |
| **General Ledger & Close** | Accountant / Manager / SuperAdmin -> `General Ledger` (`GeneralLedgerControl`) | Chart of Accounts, Trial Balance (`SUM(Dr) = SUM(Cr)`), manual adjusting/reversal entries, and period/fiscal-year close | [`05_accounting.md`](charters/05_accounting.md) |
| **Financial Statements & Aging** | Accountant / Manager / `Owner` -> `Financial Statements` (`FinancialStatementsControl`, `IncomeStatementControl`, `btnReconBadge` -> `SubLedgerReconciliationDialog`) | P&L, Balance Sheet (`Assets = Liabilities + Equity`), Indirect Cash Flow, AR/AP Aging, and Sub-Ledger Reconciliation | [`05_accounting.md`](charters/05_accounting.md) |
| **Period Sales Summary** | Accountant / Manager / `Owner` -> `Sales Summary` (`SalesSummaryControl`) | Period sales breakdown by payment method and SKU matches `Pos_SalesTransactions` | [`05_accounting.md`](charters/05_accounting.md) |
| **BIR Tax Returns & RELIEF** | Accountant / Manager -> `BIR Tax & RELIEF` (`VatReturnControl`, `VatReliefControl`) | Generates/files `2550M`, `2550Q`, `2551Q` + `SLS`/`SLP` schedules; BIR immutability triggers (`SQLSTATE 45000`) protect filed returns/ORs while `HasFiledVatReturnCoveringAsync` (`LOCK IN SHARE MODE`) blocks backdated voids/returns in app transactions | [`05_accounting.md`](charters/05_accounting.md) |
| **Audit & Admin (Tamper, Logs, RBAC, Backup)** | Accountant / SuperAdmin -> `Audit & Admin` (`TamperAuditControl`, `ActivityLogs`, `UserPermissionManagementControl`, Database Backup) | SHA-256 Official Receipt chain verification (`0` tampered); `Sys_ActivityLogs`, user/role permission updates, and SuperAdmin SQL backup | [`05_accounting.md`](charters/05_accounting.md), [`01_auth_rbac.md`](charters/01_auth_rbac.md) |

---

## 5. Cross-Cutting Auth, Concurrency & DPI Invariants

- **Phase 0 `150%` DPI & RAM Gate:** [`00_smoke_dpi.md`](charters/00_smoke_dpi.md) (`<= 450 MB` RAM, zero horizontal scrollbars at `1280x720`).
- **Auth, Password Rotation & Lockout:** [`01_auth_rbac.md`](charters/01_auth_rbac.md) (5-strike lockout, `Owner` read-only chrome, `ManagerOverrideDialog`).
- **4-App MariaDB Synergy Relay:** [`06_synergy_relay.md`](charters/06_synergy_relay.md) (`Procurement -> Inventory -> POS -> Accounting` end-to-end GL & stock parity).
