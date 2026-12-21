# Charter 06: End-to-End 4-App Cross-Module Synergy Relay

- **Purpose:** Verify clean-seed (`db/04_seed.sql`) end-to-end business-day data flow across all four compiled `Release` executables in strict 1-app-at-a-time sequential order, reconciling displayed UI figures against MariaDB ground truth at every hop.
- **Target Binaries (Sequential):** `VISTA.Procurement.exe` -> `VISTA.Inventory.exe` -> `VISTA.PointOfSale.exe` -> `VISTA.Accounting.exe`
- **Pre-Condition:**
  - `stage_qa.ps1 -Fixture clean -SkipPasswordRotation` (zero synthetic transactional fixtures)
  - `printer_ctl.ps1 -Action use-null` before Hop 3 (`VISTA.PointOfSale`)
  - **Optional Two-Machine Mode:** Host (`LAPTOP-329J1C6D`) runs MariaDB `vista_test` + Hops 1/3/4 via [`Invoke-VistaHostGui.ps1`](../../../../../scripts/remote/Invoke-VistaHostGui.ps1); Client runs Hop 2 (`VISTA.Inventory.exe`) + cross-machine [`qa_probe.ps1`](../../../../../scripts/qa/qa_probe.ps1) audits over Wi-Fi (`vista_qa_admin`).
- **Authoritative Spec:** [`vista_4app_architecture.md`](../../../../../docs/designs/vista_4app_architecture.md) · [`vista_adversarial_desktop_qa.md`](../../../../../docs/designs/vista_adversarial_desktop_qa.md)

---

## Sequential Relay (`<= 30` GUI Actions Per Hop)

### Hop 1: `VISTA.Procurement.exe` (`manager`)
1. Sign in as `manager` / `Vista2026!`.
2. Open `Suppliers & Reorder` -> `Supplier Catalog` sub-tab and link `AgriChem Supplies` (`Id=1`) to `FERT-001` (`Complete Fertilizer 14-14-14`).
3. Create, submit, and receive a PO for `10` units of `FERT-001` (`UnitCost = 1000.00`) (optionally verify/close PO).
4. Record a partial AP payment (`₱5,000.00`) in `Accounts Payable` (`btnNavAccountsPayable`).
5. Close `VISTA.Procurement.exe`. Parent runs `qa_probe.ps1 -Mode audit -Scope procurement -Label hop1`.

### Hop 2: `VISTA.Inventory.exe` (`inv_clerk` + `manager`)
1. Launch `VISTA.Inventory.exe`, sign in as `inv_clerk` / `Vista2026!`.
2. Verify `Stock Dashboard` shows `10` units of `FERT-001` from Hop 1.
3. Open `Expiry & Shrinkage` -> `Stock Out / Shrinkage` sub-tab (or `Stock Audit`) and record `1` unit write-off/variance (`manager` override) leaving `9` sellable units.
4. Close `VISTA.Inventory.exe`. Parent runs `qa_probe.ps1 -Mode audit -Scope inventory -Label hop2`.

### Hop 3: `VISTA.PointOfSale.exe` (`cashier` + `manager`)
1. Ensure `printer_ctl.ps1 -Action use-null` is active. Launch `VISTA.PointOfSale.exe`, sign in as `cashier` / `Vista2026!`.
2. Open a Cashier Shift on `Shifts (X/Z)` (`OpeningFloat = 5000.00`), then switch to `Counter Checkout`.
3. Complete `1` Cash sale (`2` units `FERT-001`) and `1` `"Credit (Utang)"` (`cboPaymentMethod`) sale for `Juan Dela Cruz` (`1` unit `FERT-001`).
4. In `Transactions`, process `1` partial Sales Return (`1` unit `FERT-001` from the Cash sale with `manager` override) leaving `7` units in stock.
5. Close `VISTA.PointOfSale.exe`. Parent runs `qa_probe.ps1 -Mode audit -Scope pos -Label hop3`.

### Hop 4: `VISTA.Accounting.exe` (`accountant` -> `owner`)
1. Launch `VISTA.Accounting.exe`, sign in as `accountant` / `Vista2026!`.
2. In `Financial Statements` -> `Income Statement`, post `1` `'Operating'` expense (`₱500.00`) and verify P&L, Balance Sheet, and `Sub-Ledger Reconciliation` (opened via `btnReconBadge` -> `SubLedgerReconciliationDialog`, `0.00` variance) reconcile to the centavo with Hops 1–3.
3. Generate BIR `2551Q` (Non-VAT) in `BIR Tax & RELIEF` and run `TamperAuditControl` in `Audit & Admin` -> verify `2/2` receipts valid.
4. Switch to `owner` / `Vista2026!` -> verify `Overview` (`OwnerDashboardControl`) matches.
5. Close `VISTA.Accounting.exe`. Parent runs `qa_probe.ps1 -Mode audit -Scope synergy -Label final`.
