# Charter 03: `VISTA.Inventory` Adversarial Audit

- **Purpose:** Probe stock dashboard & 30-day velocity, SKU/category CRUD, rapid typing race on `txtSearch_TextChanged` (`ProductManagementControl`), cycle audit variance, expiry shrinkage write-off with `ManagerOverrideDialog`, and `RowVersion` conflict handling.
- **Target Binary:** `artifacts/qa-stage/VISTA.Inventory/VISTA.Inventory.exe`
- **Pre-Condition:** `stage_qa.ps1 -Fixture inv_ready -SkipPasswordRotation`
- **Authoritative Spec:** [`vista_inventory.md`](../../../../../docs/designs/vista_inventory.md)

---

## Attack Steps (`<= 30` GUI Actions)

1. **Inventory Clerk Login, Dashboard Velocity & Wave 2 Lot Visibility:**
   - Sign in as `inv_clerk` / `Vista2026!` (`InventoryMainForm`).
   - Inspect `btnNavDashboard` (`StockDashboardControl`): verify `Critical Stockout`, `Low-Stock Items`, and `Monthly Shrinkage (PHT)` KPIs, `cboFilterMode` (`Low Stock` / `Critical`), `FERT-001` (`35` units), `PEST-001` (excludes expired batch from sellable stock), and `SEED-001` (`3` units, low-stock alert) match `inv_ready.sql`. Verify `btnNotificationsBell` and Wave 2 batch lot numbers (`SupplierLotNumber`) render cleanly in batch views.
2. **Product Catalog, Invalid Inputs & Search Race Probe:**
   - Open `btnNavProducts` (`ProductManagementControl`).
   - Rapidly type `FERT` -> backspace -> `PEST` -> clear in the search box (`txtSearch_TextChanged` debounced `150ms` rapid-typing race check) and verify no `ObjectDisposedException`, stale row bleed, or crash.
   - Open `ProductEditorDialog` on `FERT-001`: probe negative retail price / empty SKU rejection -> cancel and reopen to confirm clean state.
3. **Cycle Audit Variance (`btnNavAudit`):**
   - Open `StockAuditControl`: post a physical count with variance (e.g., `FERT-001` physical `34` vs expected `35`) with reason; verify `v_CurrentStock` updates cleanly.
4. **Expiry Monitor Write-Off (`ManagerOverrideDialog`) & Shrinkage Exclusion:**
   - Open `btnNavExpiryShrinkage` (`Expiry Monitor` sub-tab, `ExpiryMonitorControl`): verify the expired `PEST-001` batch (`4` units, `-5 days`) is flagged, then click `btnWriteOff` as `inv_clerk` to write off the `4` expired units.
   - Expect `ManagerOverrideDialog` -> enter `manager` / `Vista2026!` -> `btnAuthorize`.
   - Verify `Inv_ShrinkageRecords` and `Acc_ExpenseRecords` (`Category = 'Shrinkage'`) post cleanly (optionally switch to the `Stock Out / Shrinkage` sub-tab [`ShrinkageControl`] to verify it excludes expired batches).
5. **Mid-Dialog Optimistic `RowVersion` Conflict (`ConcurrencyConflictForm`):**
   - Open `ProductEditorDialog` on `FERT-001` (`Inv_Products.Id = 1`).
   - Send: `READY_FOR_CONFLICT bump-rowversion -Table Inv_Products -Id 1`.
   - Wait for `INJECTED` -> click Save -> expect modal `ConcurrencyConflictForm` -> click `btnRefresh` -> verify clean reload.
6. **Post-Charter Audit:**
   - Exit app cleanly; parent runs `qa_probe.ps1 -Mode audit -Scope inventory`.
