# Charter 00: Phase 0 Desktop Driver Smoke Gate (`150%` DPI)

- **Purpose:** Go/No-Go gate proving the active desktop driver accurately targets and drives staged `Release` WinForms controls on Windows 10 Home at `150%` scaling (`144 DPI`, `1920×1080` physical = `1280×720` logical) under `HighDpiMode.PerMonitorV2`.
- **Target Binary:** `artifacts/qa-stage/VISTA.PointOfSale/VISTA.PointOfSale.exe`
- **Pre-Condition:**
  - `stage_qa.ps1 -Build -Fixture pos_ready_nonvat -SkipPasswordRotation`
  - `printer_ctl.ps1 -Action use-null` (or verify `EPSON L3110 Series` is not invoked)
- **Authoritative Spec:** [`vista_design_system.md`](../../../../../docs/designs/vista_design_system.md) · [`vista_adversarial_desktop_qa.md`](../../../../../docs/designs/vista_adversarial_desktop_qa.md)

---

## Smoke Steps (`<= 15` GUI Actions)

1. **Foreground & DPI Check:** Verify the staged `VISTA.PointOfSale.exe` `LoginForm` is foreground at `150%` scaling and capture a window-cropped PNG.
2. **Invalid Login -> Inline `lblError` Validation:**
   - Enter `cashier` in `txtUsername`, `WrongPass!` in `txtPassword`, click `btnSignIn`.
   - Verify `lblError` displays an authentication error (no unhandled crash or blocking popup).
3. **Valid Login:**
   - Enter `Vista2026!` in `txtPassword`, click `btnSignIn`.
   - Verify `PosMainForm` loads `SalesCartControl` (`1280×720` logical DIPs, zero horizontal scrollbars).
4. **`DataGridView` Read & Double-Click + SKU `Enter`:**
   - Read a row in `dgvCatalog` and double-click `FERT-001` (`Complete Fertilizer 14-14-14`) to add 1 unit to `dgvCart`.
   - Focus `txtSearch`, type `SEED-001`, press `Enter` to add 1 unit to `dgvCart`.
5. **Composite `NumericUpDown` Entry & Modal Dialog Dismissal:**
   - Focus `nudTendered`, clear and enter `3500.00` (greater than `lblGrandTotalVal`).
   - Verify `lblChangeVal` updates accurately without `1.5x` coordinate offset.
   - Press `F4` to open `CartDiscountDialog`, verify clean `150%` DPI render, and press `Esc` (`Cancel`) to verify modal dismissal.
6. **Exit & RAM Check:**
   - Click `btnSignOut` -> `btnCancel` on `LoginForm` to exit cleanly.
   - Verify peak incremental host RAM delta `<= 450 MB`, zero lingering `VISTA.*.exe` processes, and `0` Event ID `1026`/`1000` crashes.

---

## Pivot Criteria (`FlaUI.UIA3` Fallback)

If the desktop driver exhibits `1.5x` click drift, fails to read/double-click `dgvCatalog`, fails to set `nudTendered`, or exceeds `450 MB` incremental RAM:
1. Record the exact failure in `00-smoke/defect-report.md` (`Classification: Harness/Env Failure`).
2. **Stop** before running Charters `01`–`06` and pivot to the conditional `tools/vista-uia-cli/` (`FlaUI.UIA3`) bridge specified in [`vista_adversarial_desktop_qa.md`](../../../../../docs/designs/vista_adversarial_desktop_qa.md).
