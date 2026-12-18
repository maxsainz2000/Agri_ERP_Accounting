# Charter 04: `VISTA.PointOfSale` Adversarial Audit (Non-VAT & 12% VAT)

- **Purpose:** Probe counter checkout, keyboard shortcuts (`F2`/`F4`/`F8`/`F12`), Hold/Recall resync, Cash/GCash/*Utang* credit controls, remainder-capped returns (`ManagerOverrideDialog`), voids, hybrid printer fallback (`VISTA-QA-Null` + `Microsoft Print to PDF`), inline `lblNoticeBanner` conflict, and pessimistic `FOR UPDATE` lock contention.
- **Target Binary:** `artifacts/qa-stage/VISTA.PointOfSale/VISTA.PointOfSale.exe`
- **Pre-Condition:**
  - Part A: `stage_qa.ps1 -Fixture pos_ready_nonvat -SkipPasswordRotation` + `printer_ctl.ps1 -Action use-null`
  - Part B: `stage_qa.ps1 -Fixture pos_ready_vat -SkipPasswordRotation` + `printer_ctl.ps1 -Action use-null`
- **Authoritative Spec:** [`vista_pos.md`](../../../../../docs/designs/vista_pos.md)

---

## Part A: Non-VAT Mode (`pos_ready_nonvat`, `<= 30` GUI Actions)

1. **Counter Shortcuts, Exact SKU `Enter` & Hold/Recall:**
   - Sign in as `cashier` / `Vista2026!` (`PosMainForm` -> `SalesCartControl`; `pos_ready_nonvat.sql` pre-opens a shift on `POS-01`, and `btnNavShifts` is available to inspect/close shifts).
   - Press `F2` -> type `FERT-001` -> press `Enter` -> verify `dgvCart` adds `1` unit; double-click `SEED-001` in `dgvCatalog` to add `1` unit.
   - Press `F4` (`CartDiscountDialog`, or via `btnCartTools` `"Cart Tools ▾"`) -> verify inline `lblValidationError` rejects `-100` and over-subtotal Amount (`5000`), and in `Percent (%)` mode `nudDiscount` enforces/clamps to the `100` (`100%`) cap (`nudDiscount.Maximum = 100` Percent cap / UIA clamping while `lblValidationError` guards `val > 100D`) while keeping the dialog open, then apply a valid discount.
   - Verify `btnCartTools` -> `ESC` -> `F4` opens `CartDiscountDialog` cleanly with zero `ContextMenuStrip` disposal errors; press `F8` (or `btnCartTools` -> `Hold Cart (F8)`) -> confirm cart clears -> open `btnCartTools` -> `Recall Held Cart (1)` -> verify items and `lblGrandTotalVal` resync cleanly.
2. **Silent Cash Checkout (`VISTA-QA-Null`):**
   - Select `Cash`, enter `nudTendered` `< lblGrandTotalVal` -> verify `btnPay` is disabled and `F12` is ignored.
   - Enter valid `nudTendered`, press `F12` -> sale commits silently in `< 50 ms` with zero print dialogs.
3. **Blocked *Utang* Customer -> Settle (Auto-Unblock) -> Credit Checkout:**
   - Click `btnPickCustomer` -> select blocked `Maria Santos` (`Id=2`, `IsBlocked=1`) -> verify `lblBlockedAlert` appears and Credit checkout is denied.
   - Open `btnNavUtang` (`CreditManagementControl`) -> settle `Maria Santos`'s `₱1,250.00` balance -> verify `IsBlocked` clears automatically (`0`).
   - Return to `btnNavCounterCheckout`, add `PEST-001`, pick `Juan Dela Cruz` (`Id=1`), select `"Credit (Utang)"`, click `btnPay` -> verify credit sale succeeds.
4. **Partial Sales Return (`ManagerOverrideDialog`) & Manager Void:**
   - Open `btnNavTransactions` -> select the Cash sale -> open `SalesReturnDialog` -> attempt returning more than sold qty (expect remainder-cap rejection) -> return `1` unit of `FERT-001` with `manager` / `Vista2026!` override.
   - Sign out of `cashier` (`btnSignOut`), sign in as `manager` / `Vista2026!` (`PosManagerShellForm`), open `btnNavTransactions` (`btnVoid` is hidden for `Cashier`), and void the second sale via `VoidTransactionDialog` -> verify `IsVoided` status. Exit cleanly and run `qa_probe.ps1 -Mode audit -Scope pos -Label nonvat` + `qa_probe.ps1 -Mode teardown -Label nonvat`.

---

## Part B: 12% VAT Mode, PDF Fallback & Concurrency (`pos_ready_vat`, `<= 30` GUI Actions)

1. **12% VAT Split & `Microsoft Print to PDF` Cancel -> `ReceiptPreviewDialog` Fallback:**
   - Sign in as `cashier` / `Vista2026!`. Add `FERT-001` (Vatable) + `SEED-001` (VAT-Exempt) -> verify `lblVatVal` shows 12% VAT only on the Vatable line.
   - Pause and signal parent: `READY_FOR_CONFLICT printer use-pdf` -> wait for confirmation -> enter `nudTendered`, click `btnPay`.
   - When native **Save Print Output As** dialog appears, press `Esc` (Cancel) -> click **Yes** on `"Printer Warning"` `MessageBox` -> verify `ReceiptPreviewDialog` opens with green **SHA-256 Verified** status -> close preview -> signal parent `printer use-null`.
2. **Inline Red `lblNoticeBanner` Optimistic Conflict (`SalesCartControl`):**
   - Add `FERT-001` to cart, enter valid `nudTendered`.
   - Signal parent: `READY_FOR_CONFLICT bump-product-price -Id 1 -Delta 50` -> wait for `INJECTED` -> click `btnPay`.
   - **Expected:** `SalesCartControl` does **not** crash; displays inline red `lblNoticeBanner` with refreshed cart/totals; clicking `btnPay` again commits cleanly.
3. **Pessimistic `SELECT ... FOR UPDATE` Lock Contention (`2s` vs `34s`):**
   - Add `SEED-001` to cart, enter valid `nudTendered`.
   - Signal parent: `READY_FOR_CONFLICT hold-lock -Table Inv_StockBatches -Id 4 -Seconds 2` -> wait `LOCK_ACQUIRED` -> click `btnPay` -> verify checkout succeeds transparently via `DeadlockRetryHelper`.
   - Repeat with `-Seconds 34` (`> 5 × ~5.2s + 0.75s` `DeadlockRetryHelper` + `innodb_lock_wait_timeout = 5` exhaustion window) -> click `btnPay` -> verify clean `1205` error banner/message (`"The database is temporarily busy due to concurrent activity. Please retry."`) with zero partial MariaDB commits.
4. **Post-Charter Audit:**
   - Exit app cleanly; parent runs `qa_probe.ps1 -Mode audit -Scope pos -Label vat` + `qa_probe.ps1 -Mode teardown -Label vat`.
