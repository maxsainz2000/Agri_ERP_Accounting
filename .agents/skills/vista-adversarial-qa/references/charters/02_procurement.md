# Charter 02: `VISTA.Procurement` Adversarial Audit

- **Purpose:** Probe supplier CRUD, catalog linking, PO `Draft -> Submitted -> Received -> Verified/Closed` (`PUR_PO_APPROVE`) + receiving (`20%` ex-VAT intake retail markup), Net-30 AP settlement, reorder thresholds, `cboStatus`/`cboSupplier`/typed sorting/single-PO PDF, zero manual `Refresh` buttons (`F5`), invalid-input fuzzing, and optimistic `RowVersion` conflict handling.
- **Target Binary:** `artifacts/qa-stage/VISTA.Procurement/VISTA.Procurement.exe`
- **Pre-Condition:** `stage_qa.ps1 -Fixture clean -SkipPasswordRotation`
- **Authoritative Spec:** [`vista_procurement.md`](../../../../../docs/designs/vista_procurement.md)

---

## Attack Steps (`<= 30` GUI Actions)

1. **Clerk Login & Role Boundary:**
   - Sign in as `p_clerk` / `Vista2026!` -> verify `ProcurementMainForm` opens (`btnNavDashboard` active).
   - Attempt to verify/close a PO or pay AP as `p_clerk` -> verify UI restricts `PUR_PO_APPROVE` / `PUR_AP_PAY`. Click `btnSignOut`.
2. **Manager Session — Supplier & Catalog Setup:**
   - Sign in as `manager` / `Vista2026!` (`ProcurementManagerShellForm`).
   - Verify zero manual `Refresh` buttons (`btnRefresh` absent) across screens; confirm `F5` refreshes cleanly.
   - Open `btnNavSuppliersReorder` (`Supplier Directory` sub-tab): probe empty/invalid supplier save -> cancel/reopen `VendorEditorDialog` -> create or edit a test supplier cleanly.
   - Switch to `Supplier Catalog` sub-tab (`btnSegVendorCatalog`): link `AgriChem Supplies` to `FERT-001` (`Complete Fertilizer 14-14-14`) with unit cost `1000.00`.
3. **PO Lifecycle, Filtering, Sorting & Receiving (`20%` Ex-VAT Markup & Wave 1/2 Features):**
   - Open `btnNavPurchaseOrders`: verify `cboStatus` defaults to `"All"`, `cboSupplier` filters rows, column headers sort by typed values, and `btnExportTools` includes `"Print Selected PO..."`. Create draft PO for `AgriChem Supplies` (`10` units `FERT-001` @ `1000.00`), probe `0` / `-5` quantity rejection, save draft, and submit (`Status = Submitted`).
   - Open `btnNavGoodsReceiving` (`Receiving`): enter a Wave 2 `Lot #` (`SupplierLotNumber`) in `dgvIntake` and receive `10` units of `FERT-001` directly from `Submitted` (VAT-registered intake vs ex-VAT markup check, transitioning PO to `Received`) -> verify `Inv_StockBatches` (`SupplierLotNumber`) and `Pur_AccountsPayable` created (optionally verify/close PO via `btnVerify`/`btnClosePo` under `PUR_PO_APPROVE`, or inspect Wave 1 `btnReturnToSupplier` RTV flow).
   - Click `btnNotificationsBell` (`Alerts`) to verify live notification bell refresh renders cleanly.
4. **Partial AP Payment & Reorder Config:**
   - Open `btnNavAccountsPayable`: record partial payment (`5000.00`) -> probe overpayment `> Balance` rejection -> verify remaining balance updates.
   - Open `btnNavSuppliersReorder` -> switch to `Reorder Suggestions` sub-tab (`btnSegReorderSuggestions`): inspect reorder config/suggestions without crashing.
5. **Mid-Dialog Optimistic `RowVersion` Conflict (`ConcurrencyConflictForm`):**
   - Open `VendorEditorDialog` (or `PurchaseOrderEditorDialog`) on an existing record (`Pur_Vendors.Id = 1`).
   - Pause before clicking Save and send: `READY_FOR_CONFLICT bump-rowversion -Table Pur_Vendors -Id 1`.
   - Wait for `INJECTED` -> click Save -> expect modal `ConcurrencyConflictForm` (`Record Modified by Another User`) -> click `btnRefresh` (`Refresh Record`) and verify clean reload with zero unhandled exceptions.
6. **Post-Charter Audit:**
   - Exit app cleanly; parent runs `qa_probe.ps1 -Mode audit -Scope procurement`.
