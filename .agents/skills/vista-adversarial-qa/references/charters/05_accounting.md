# Charter 05: `VISTA.Accounting` Adversarial Audit

- **Purpose:** Probe `Owner` executive oversight, `FinancialStatementsControl` (`IncomeStatementControl`) P&L reconciliation & `'Operating'` expense posting, `Acc_FinancialPeriods` close lock, BIR `2550M`/`2551Q` & `SLS`/`SLP` RELIEF CSV/PDF exports, `SuperAdmin` RBAC edits, 14 base BIR/GL/CoA/`Sys_ActivityLogs` immutability triggers (plus 3 conditional RTV triggers when `Pur_VendorReturns` rows exist), and `TamperAuditControl` SHA-256 detection.
- **Target Binary:** `artifacts/qa-stage/VISTA.Accounting/VISTA.Accounting.exe`
- **Pre-Condition:** `stage_qa.ps1 -Fixture acc_ready -SkipPasswordRotation`
- **Authoritative Spec:** [`vista_accounting.md`](../../../../../docs/designs/vista_accounting.md)

---

## Attack Steps (`<= 30` GUI Actions)

1. **`Owner` Read-Only Executive Dashboard:**
   - Sign in as `owner` / `Vista2026!` (`AccountingOwnerShellForm`).
   - Verify landing on `btnNavOverview` (`OwnerOverviewCompositeControl`) with zero write/close/file CTAs enabled. Click `btnSignOut`.
2. **`Accountant` P&L, `'Operating'` Expense & Period Close:**
   - Sign in as `accountant` / `Vista2026!` (`AccountingMainForm`).
   - Verify `FinancialOverviewControl` has zero manual `Refresh` buttons (`F5` refreshes cleanly).
   - Open `btnNavFinancialStatements` (`FinancialStatementsControl` -> `Income Statement` sub-tab): verify `Year` is a data-driven `ComboBox` (`DropDownList`) and `Gross Sales`, `COGS`, `Gross Profit`, `Shrinkage`, `Operating`, and `Net Income` reconcile with `acc_ready.sql` with `Net Income` visible above the fold at `1280×720`.
   - Post a valid `'Operating'` expense (`₱500.00`) via `OperatingExpenseDialog`; probe `0` / negative amount rejection.
   - Open `FinancialPeriodsDialog`: verify closed-period lock blocks posting into a closed month.
3. **BIR `2550M` / `2551Q` & `SLS`/`SLP` RELIEF Exports:**
   - Open `btnNavBirTaxRelief` (`BirTaxAndReliefCompositeControl` -> `VAT / % Tax Returns` sub-tab, `VatReturnControl`): verify `Year` is a data-driven `DropDownList` `ComboBox`, generate `Form 2550M` for the current month -> verify Output VAT (`₱267.86`) vs Input VAT (`₱2,400.00`) -> export CSV and PDF into `artifacts/qa-reports/<run-id>/05-accounting/exports/`.
   - Switch to `BIR RELIEF (SLS/SLP)` sub-tab (`VatReliefControl`): verify `Year` `DropDownList`, preview `SLS` and `SLP` -> export CSV into `exports/` (parent verifies UTF-8 BOM + `%PDF-` header bytes); check `Tax Settings` sub-tab (`Pos_VatConfiguration`) is editable for `accountant`.
4. **BIR/GL/CoA Immutability Triggers, Pre-Tamper Audit & Live Tamper Detection:**
   - Open `btnNavAuditAdmin` (`AuditAndAdminCompositeControl` -> `Tamper Audit` sub-tab, `TamperAuditControl`): run audit -> verify `2/2` receipts valid (`0` tamper incidents).
   - Signal parent to run pre-tamper SQL parity audit (`qa_probe.ps1 -Mode audit -Scope accounting -Label pre_tamper`, expecting `exit 0` / `PASS`) and `READY_FOR_CONFLICT probe-bir-triggers` -> wait for `TRIGGER_REJECTED_45000 (14/14 verified)` (or `17/17` when `Pur_VendorReturns` rows exist).
   - Signal parent: `READY_FOR_CONFLICT tamper-sale-line -LineId 1` -> wait for `INJECTED`.
   - Re-run audit in `TamperAuditControl` -> **Expected:** `TamperAuditControl` flags `OR-2026-000001` as `PayloadMismatch` and logs an `Acc_TamperAuditLog` entry. Click `btnSignOut`.
5. **`SuperAdmin` RBAC Administration:**
   - Sign in as `superadmin` / `Vista2026!` (`AccountingSuperAdminShellForm`).
   - Open `btnNavAuditAdmin` -> `Users & Permissions` sub-tab (`UserPermissionManagementControl`): verify `Sys_Permissions` matrix loads cleanly and `UserAccountEditorDialog` opens/cancels without state leaks; inspect `Activity Logs` (`Sys_ActivityLogs`) and `Database Backup` (`SuperAdmin`-only) sub-tabs.
6. **Post-Tamper Audit Verification:**
   - Exit app cleanly; parent runs `qa_probe.ps1 -Mode audit -Scope accounting -Label post_tamper` (expecting `exit 2` with `PayloadMismatch` on receipt #1 matching Step 4).
