# VISTA Capstone Defense Playbook (Timed 20-Minute 3-Evaluator Script)

*   **Target Window:** Jan 25–29, 2027 (Standalone `LAPTOP-329J1C6D` F5 / Release Demo)
*   **Database Mode:** `vista_central` seeded with [`scripts/seed_defense_demo.ps1`](../../scripts/seed_defense_demo.ps1) (VAT default: `IsVatRegistered = 1`, `12%` VAT / `2550M`)
*   **Host Runbook:** [`remote_host_workflow.md`](remote_host_workflow.md)

---

## 1. Pre-Defense Checklist (T-15 Minutes)

Run from the client laptop before heading to the defense room (or directly on `LAPTOP-329J1C6D`):

```powershell
powershell -ExecutionPolicy Bypass -File scripts/remote/Sync-VistaHost.ps1 -SyncHostAppSettings -BuildHost
powershell -ExecutionPolicy Bypass -File scripts/remote/Invoke-VistaHostDb.ps1 -Action Provision -Database vista_central -Recreate -ConfirmCentralMutation
powershell -ExecutionPolicy Bypass -File scripts/remote/Invoke-VistaHostDb.ps1 -Action SeedDefense -Database vista_central -SkipPasswordRotation -ConfirmCentralMutation
powershell -ExecutionPolicy Bypass -File scripts/remote/Invoke-VistaHost.ps1 -DefenseReady
```

Confirm `-DefenseReady` prints `fail=0` and `9-point` GL/Sub-Ledger/VAT/AP-Credit tie-out `= 0.00` (`SeedDefense` above verifies `11/11` centavo assertions).

### Demo Accounts (Password: `Vista2026!`, Rotation Pre-Stamped via `-SkipPasswordRotation`)

| Username | Role | Primary Module |
| :--- | :--- | :--- |
| `p_clerk` | `ProcurementClerk` | `VISTA.Procurement` (POs, Receiving, Reorder) |
| `inv_clerk` | `InventoryClerk` | `VISTA.Inventory` (Catalog, Batches, Audits, Shrinkage, Restock Requests) |
| `cashier` | `Cashier` | `VISTA.PointOfSale` (Counter Checkout, Shifts, *Utang*, Returns) |
| `manager` | `Manager` | All 4 apps (PO Approval, RTV, POS Void, Overrides) |
| `accountant` | `Accountant` | `VISTA.Accounting` (GL, Statements, BIR `2550M`/`2551Q`/RELIEF, Tax Settings) |
| `superadmin` | `SuperAdmin` | `VISTA.Accounting` (Users & Permissions, Activity Logs, SQL Backup) |
| `owner` | `Owner` | Read-only executive oversight across all 4 apps |

---

## 2. Exact Seeded Baseline Snapshot (VAT Default Mode)

Use these exact figures to verify live numbers on screen during Q&A:

*   **Store & Tax Config (`Pos_VatConfiguration`):** `Villon Farm Supply`, `Cagayan de Oro City`, `TIN = 123-456-789-000`, `VAT-Registered (12%)`, `NonVatPercentageTaxRate = 3%`.
*   **Opening Balances (`JE-ACC-2026-0001`):** `1010 Cash on Hand = ₱50,000.00`, `1020 Cash in Bank = ₱250,000.00`, `3010 Owner's Capital = ₱300,000.00`.
*   **Suppliers (`Pur_Vendors`):**
    *   `AgriChem Supplies` (`TIN 201-554-810-000`, Net `30`)
    *   `FarmFresh Seeds Corp.` (`TIN 204-882-190-000`, Net `30`)
    *   `Golden Feeds Trading` (`TIN 209-317-445-000`, Net `15`)
*   **POs, Receiving & RTV (`Pur_*`):**
    *   `PO-2026-0001` (`GR-2026-0001`, `SI-AC-2026-01`, `DR-AC-2026-0142`): `20` `Complete Fertilizer 14-14-14` (`LOT-AC-2026-F14`) + `10` `Malathion 57 EC` (`LOT-AC-2026-M57`) = `₱25,760.00`. Partial bank payment `₱15,760.00` (`BPI-20261205-01`) + `RTV-2026-0001` (`CM-AC-2026-001`, `1` bottle `Malathion 57 EC`, `₱336.00` `ApCredit`) -> **Open AP Balance: `₱9,664.00`**.
    *   `PO-2026-0002` (`GR-2026-0002`, `SI-FF-2026-02`, `DR-FF-2026-0088`): `15` kg `Hybrid Rice RC222` (`LOT-FF-2026-RC22`, VAT-exempt) = **`₱22,500.00` unpaid**.
    *   `PO-2027-0001` (`Draft` / pending approval): `10` bags `Hog Grower Pellets` (`₱10,800.00`).
    *   **Total Open AP (`2010`):** **`₱32,164.00`** (`₱9,664.00 + ₱22,500.00`).
*   **Inventory Batches (`1200 Inventory = ₱34,100.00`):**
    *   `Complete Fertilizer 14-14-14` (`LOT-AC-2026-F14`): `14` bags @ `₱1,000.00` ex-VAT = `₱14,000.00`.
    *   `Malathion 57 EC` (`LOT-AC-2026-M57`): `7` bottles @ `₱300.00` ex-VAT = `₱2,100.00` (`2` expired bottles already written off in `SHR-1` = `₱600.00`; `1` returned in `RTV-2026-0001`).
    *   `Hybrid Rice RC222` (`LOT-FF-2026-RC22`, near-expiry `2027-02-05`): `12` kg @ `₱1,500.00` = `₱18,000.00`.
    *   `Hog Grower Pellets`: `0` on hand (`Open` `Critical` restock request for `20` bags).
*   **POS, *Utang* & Official Receipts:**
    *   `OR-2026-0001` (`2026-12-15`): Cash `₱5,000.00` (`4` Fertilizer; Output VAT `₱535.71`).
    *   `OR-2026-0002` (`2026-12-15`): *Utang* `₱3,900.00` (`2` Rice, `Juan Dela Cruz`).
    *   `OR-2027-0001` (`2027-01-10`): Cash `₱4,450.00` (`2` Fertilizer + `1` Rice; Output VAT `₱267.86`), demonstrating `2026 -> 2027` receipt rollover.
    *   *Utang* partial collection (`2027-01-10`): `₱1,000.00` Cash -> **`1120 AR` (`Juan Dela Cruz`, `IsBlocked = 1`): `₱2,900.00`**.
*   **Accounting & BIR (`14` Seeded JEs, `11` `Sys_ActivityLogs`):**
    *   `JE-ACC-2026-0003` (`₱3,000.00` Accrued Rent) is **already reversed** by `JE-ACC-2027-0001` (`ReversedJournalEntryId`).
    *   `JE-ACC-2026-0004` (`₱1,500.00` Accrued Store Security - Dec 2026) is **unreversed** for live reversal demo.
    *   Historical nil `Form 2550M` (`2026-11`, `eBIR-2550M-202611-004821`) leaves `2026-12` and `2027-01` open for live filing.
    *   Unfiled Net VAT (`2110 - 1150`): **`-₱1,920.43`** (`₱803.57` Output VAT - `₱2,724.00` Input VAT).

---

## 3. Timed 20-Minute 3-Evaluator Script

### Block 1 (`0:00–4:30`) — Store Operator (`Procurement` -> `Inventory` -> `POS`)
1. **`VISTA.Procurement` (`p_clerk` / `manager`):**
   - Show `"Supplier"` / `"Receiving"` terminology, `Purchase Orders` (note `PO-2027-0001` Draft, typed column sort, Supplier filter, and **zero manual Refresh buttons** — press `F5`).
   - Open `Purchase Orders` -> `Tools ▾` -> `Supplier Returns...` (`VendorReturnHistoryDialog`) to show `RTV-2026-0001` (`₱336.00` AP credit), then open `Suppliers & Reorder` -> `Reorder Suggestions` -> `Inventory Requests` to show the `Open` `Critical` Restock Request for `Hog Grower Pellets` (`20` bags).
   - Click `Alerts` bell -> click price-change alert -> show direct navigation to `Receiving`.
2. **`VISTA.Inventory` (`inv_clerk`):**
   - Open `Stock Dashboard` -> point out the Two-Row KPI Band (`Critical Stockout`, `Low-Stock Items`, `Monthly Shrinkage (PHT)` = `₱600.00` during Dec 2026 rehearsals / `₱0.00` in Jan 2027 since `SHR-1` is dated `2026-12-12` and the KPI scopes to the current Manila calendar month, `Near-Expiry Batches` = `Hybrid Rice RC222` — note: `exp 2027-02-05` enters the `<= 30`-day window automatically starting `2027-01-07` PHT, showing `0` in Dec 2026 rehearsals and `1` on Jan 25–29 defense day).
   - Select each product row on `Stock Dashboard` and click `View Detail` -> `Stock Batches` tab (`ProductDetailDialog`) to show `LOT-AC-2026-F14` (`14` bags), `LOT-AC-2026-M57` (`7` bottles), and `LOT-FF-2026-RC22` (`12` kg).

### Block 2 (`4:30–10:30`) — Professor / IT Evaluator (Xendit, RBAC, Tamper Audit & Backup)
1. **`VISTA.PointOfSale` (`cashier`):**
   - Open `Shifts (X/Z)` -> open Shift #3 with `₱2,000.00` float.
   - On `POS Counter`: type `"Fert"` (live type-ahead without Enter), double-click `Complete Fertilizer 14-14-14`, double-click cart row to set Qty = `2` (`₱2,500.00`), press `F4` -> choose `Bulk / Wholesale` `5%` (`₱125.00` -> `₱2,375.00`).
   - Select `GCash`, click `Pay & Issue OR (F12)` -> `EWalletPaymentDialog` opens Xendit staging checkout URL -> click `Open in Browser` -> complete sandbox GCash payment -> dialog auto-polls `Completed`, issues `OR-2027-0002`, and posts `Dr 1030 E-Wallet Clearing ₱2,375.00`.
   - Switch to `manager`: open `Transactions` -> `Void...` on `TX-POS-01-2027-0002` -> show live Xendit `POST /refunds` (`Refunded`), FIFO stock restored, and balanced GL reversal.
   - Open `Shifts (X/Z)` -> close Shift #3 (`Z-Reading`) -> show shared `QuestPDF` A4 preview.
2. **`VISTA.Accounting` (`superadmin`):**
   - Open `Audit & Admin` -> `Tamper Audit` -> run SHA-256 chain verification (`4/4` valid, immutable triggers protect `Pos_OfficialReceipts` & `Acc_JournalEntries`).
   - Open `Activity Logs` -> show cross-app `POS_CHECKOUT`, `POS_VOID`, `VENDOR_RETURN_POSTED`, `LOGIN_SUCCESS`.
   - Open `Database Backup` -> point out `vista_acc`-only non-root SQL export + `mysqldump`/pure-`MySqlConnector` fallback.

### Block 3 (`10:30–17:30`) — Accountant Evaluator (Double-Entry GL, Statements & BIR)
1. **`VISTA.Accounting` (`accountant`):**
   - Open `Overview` -> point out `Period: OPEN | VAT (12%)`, `AR ₱2,900.00`, and `AP ₱32,164.00`.
   - Open `General Ledger` -> set `From: 2026-12-01` and **`To: 2027-01-31`** (note: `To:` defaults to today's Manila date during Dec 2026 rehearsals), filter `Adjusting` -> show `JE-ACC-2026-0003` already reversed by `JE-ACC-2027-0001`, then select `JE-ACC-2026-0004` (`₱1,500.00`) -> click `Reverse Selected JE...` -> post reversal live; switch to the `Trial Balance` sub-tab (`Unadjusted`/`Adjusted`/`Post-Closing`).
   - Open `Financial Statements` -> point out `Inventory ₱34,100.00` and **6-Point Sub-Ledger Reconciliation (`₱0.00` variance across all 6 checks when viewing through `2027-01`; `2026-12` reflects the `2027-01-10` AR `₱1,000.00` and Inventory `₱3,500.00` cutoff items)**, then show `Income Statement`, `Balance Sheet` (`Assets = Liabilities + Equity`), `Cash Flow` (reconciling to `1010 + 1020 + 1030`), and `AR & AP Aging` (`0–30 / 31–60 / 61–90 / 90+`).
   - On `Income Statement`, click `Financial Periods...` -> `Check Readiness` (`READY TO CLOSE`, `0` blockers).
   - Open `BIR Tax & RELIEF` -> show `2026-11` `Form 2550M` (`eBIR-2550M-202611-004821`), preview `2026-12` `Form 2550M` (`Output VAT ₱535.71`, `Input VAT ₱2,724.00`), preview `SLS` / `SLP` RELIEF, and open `Tax Settings` (`Pos_VatConfiguration` mirrored with `RowVersion` concurrency).

### Block 4 (`17:30–20:00`) — Executive Wrap-Up (`owner`)
- Sign into any app as `owner` -> show strictly read-only executive oversight (`0` write CTAs across all 4 apps, and `OwnerOverviewCompositeControl` in `VISTA.Accounting`).
- Summarize architecture: `4` independent `.NET 10` VB.NET executables, zero cross-solution DLLs, centralized MariaDB `vista_central` with `4` least-privilege DB accounts, `17` immutability triggers, and `2,461/2,461` unit tests + `42/42` CUJ tests passing.

---

## 4. Contingency & Offline Fallback Cards

*   **School Wi-Fi / Xendit Unreachable:** If `Invoke-VistaHost.ps1 -DefenseReady` warns `Xendit sandbox unreachable` or `EWalletPaymentDialog` cannot reach `api.xendit.co`, immediately demonstrate `Cash` (`F12`) and `*Utang*` (`Credit`) checkout plus `Pending` intent cancel/override at shift close; explain that `DefaultCommandTimeout=10` and `innodb_lock_wait_timeout=5` prevent DB lock holds during external calls.
*   **Printer Missing / Dialog Appears:** If no physical printer is attached, cancel/skip print -> POS falls back cleanly to `ReceiptPreviewDialog` with green **SHA-256 Verified** badge (`Reprint` / `Close`; PDF export is available via `ReportPreviewDialog` on QuestPDF reports).
*   **12-Second Clean Reset Between Panel Sessions (from client laptop, or pass `-CredentialMap` on host):**
    ```powershell
    powershell -ExecutionPolicy Bypass -File scripts/remote/Invoke-VistaHostDb.ps1 -Action Provision -Database vista_central -Recreate -ConfirmCentralMutation
    powershell -ExecutionPolicy Bypass -File scripts/remote/Invoke-VistaHostDb.ps1 -Action SeedDefense -Database vista_central -SkipPasswordRotation -ConfirmCentralMutation
    ```

---

## 5. Panel Q&A Push-Back Cards (Groups 5–8 Out-of-Scope Boundaries)

Keep these crisp 1-sentence answers ready (full rationale in [`vista_proposal_reconciliation.md`](../designs/vista_proposal_reconciliation.md)):

*   **"Why not allow `ADD STOCK` or `SET UNIT COST` directly in Inventory?"**
    > Direct stock/cost edits bypass `Pur_AccountsPayable` and break FIFO batch costing and `GL 1200 Inventory` / `2010 AP` reconciliation; all stock intake enters through `VISTA.Procurement` Receiving.
*   **"Why isn't `User Management` inside `VISTA.PointOfSale`?"**
    > Least-privilege MariaDB isolation restricts `Sys_UserAccounts` writes exclusively to `vista_acc` (`SuperAdmin` in `VISTA.Accounting`), so a compromised POS terminal can never escalate privileges.
*   **"Why `.NET 10` instead of `.NET Framework 4.8`?"**
    > `.NET 10` is required by `MySqlConnector 2.6.2` and `QuestPDF 2026.5.0` and gives modern DPI-aware WinForms (`AutoScaleMode.Dpi`) with zero runtime license cost.
*   **"What about Senior/PWD VAT-exempt discounts, split-tender down payments, or box-to-piece UOM conversion?"**
    > Those were intentionally scoped out of the Jan 2027 capstone freeze because they require separate BIR receipt disclosure schemas, multi-tender `Pos_SalesTransactions` tables, and fractional UOM conversions.
