# Charter 01: Auth, Forced Password Rotation, Lockout & RBAC Shells

- **Purpose:** Adversarial verification of `LoginForm`, first-login forced password rotation (`LastPasswordChangeAt IS NULL`), 5-strike 15-minute lockout, `ManagerOverrideDialog` unrotated denial, cross-app role rejection, `Sign Out` loops, and `Owner` read-only chrome.
- **Target Binaries:** `VISTA.PointOfSale.exe`, `VISTA.Procurement.exe`, `VISTA.Inventory.exe`, `VISTA.Accounting.exe` (1 EXE open at a time)
- **Pre-Condition:** `stage_qa.ps1 -Fixture clean` (**omit** `-SkipPasswordRotation` so all 7 `Sys_UserAccounts` start with `LastPasswordChangeAt IS NULL`)
- **Authoritative Spec:** [`vista_4app_architecture.md`](../../../../../docs/designs/vista_4app_architecture.md) · [`vista_accounting.md`](../../../../../docs/designs/vista_accounting.md)

---

## Attack Steps (`<= 30` GUI Actions Per App Launch)

### A. Forced Rotation & 5-Strike Lockout (`VISTA.PointOfSale.exe`)
1. **Unrotated `cashier` Login:**
   - Sign in as `cashier` / `Vista2026!`.
   - Expect `pnlRotation` (`txtNewPassword`, `txtConfirmPassword`) to become visible with a forced-rotation prompt.
2. **Weak & Mismatched Password Probes:**
   - Enter `short` / `short` -> expect validation error (`lblError`), rotation blocked.
   - Enter `VistaQA!2026` / `Mismatch!2026` -> expect mismatch error (`lblError`).
3. **Valid Rotation:**
   - Enter `VistaQA!2026` / `VistaQA!2026`, click `btnSignIn` -> expect `PosMainForm` (`SalesCartControl`) to open.
4. **5-Strike Lockout & Recovery:**
   - Click `btnSignOut`. On `LoginForm`, attempt `p_clerk` (or `cashier`) with `WrongPass!` **5 consecutive times**.
   - On the 5th attempt, expect account lockout message (`LockedUntil` active) and verify a 6th attempt with the *correct* password is still rejected.
   - Trigger parent handshake: `READY_FOR_CONFLICT unlock-user -Username cashier` -> wait for `USER_UNLOCKED` -> confirm `cashier` / `VistaQA!2026` signs in cleanly.

### B. Unrotated Manager Override Denial (`VISTA.Inventory.exe`)
1. Close `VISTA.PointOfSale.exe`. Launch `VISTA.Inventory.exe`.
2. Sign in as `inv_clerk` / `Vista2026!`, rotate password to `VistaQA!2026` (leaving `manager` **unrotated**!).
3. Navigate via `btnNavExpiryShrinkage` (`Expiry Monitor` / `Shrinkage Log`, or trigger a Manager-elevated action) to open `ManagerOverrideDialog`.
4. Enter `manager` / `Vista2026!` in `ManagerOverrideDialog` (`txtUsername`, `txtPassword`, `btnAuthorize`).
5. **Expected:** Elevation is **denied** because `manager` has not completed first-login password rotation.

### C. Cross-App Role Rejection & `Owner` Read-Only Chrome
1. Close `VISTA.Inventory.exe`. Launch `VISTA.Procurement.exe`.
2. Attempt login as `cashier` -> expect role-access rejection on `LoginForm`.
3. Sign in as `owner` / `Vista2026!` -> rotate to `VistaQA!2026` -> verify `ProcurementOwnerShellForm` opens with `btnNavGoodsReceiving` absent and edit/create CTAs disabled/read-only.
4. Close `VISTA.Procurement.exe`. Launch `VISTA.Accounting.exe`, sign in as `owner` / `VistaQA!2026` -> verify `AccountingOwnerShellForm` lands on `OwnerOverviewCompositeControl` (`btnNavOverview`) with zero write actions enabled.
