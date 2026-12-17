# FlaUI.UIA3 CLI Bridge Runner Adapter (ZCode Primary, Modal-Safe)

Use this as the **primary ZCode adapter** for VISTA WinForms QA. The bridge lives at `tools/vista-uia-cli/` and is a standalone `.NET 10` `FlaUI.UIA3` console app. It is outside `src/`, so it is invisible to `scripts/verify_shared_primitives.ps1` and `scripts/build_all.ps1`.

The charters remain driver-agnostic: this adapter only maps their abstract verbs (`launch`, `controls`, `tree`, `click-id`, `set-text`, `dblclick-grid-row`, `screenshot`, `close`) to the bridge.

---

## 1. Why This Adapter Exists

ZCode Computer Use waits for input-idle/UI-settle after a click. A synchronous `ShowDialog()` modal never yields that settle, so the CUA permission broker dies. On 2026-12-11 Charter `01B` reproduced this **3/3** times:

- Empty `Notes` → native Win32 `MessageBox` (`#32770`) → broker hang.
- `Notes` filled → `ManagerOverrideDialog` opened, but the broker still hung on the click observation.

The bridge avoids the problem by design:

- Clicks use `SendInput` (`SetCursorPos` + mouse down/up) and **return immediately** — no `WaitForInputIdle`, no post-click UIA observation, no `InvokePattern`.
- Modals are discovered with `EnumWindows` by PID and attached to by `HWND`/title, covering both WinForms `Form.ShowDialog()` dialogs and Win32 `#32770` dialogs (`MessageBox`, `Save Print Output As`).
- Screenshots use `PrintWindow(PW_RENDERFULLCONTENT)` with a screen-crop fallback, on either the main window or a modal.

---

## ZCode Host Setup & Thin-Orchestrator Subagent Architecture

1. **Disable ZCode Computer Use plugin (`Settings → Computer Use / Plugins → Off`, then restart ZCode):**
   - Eliminates the deadlocking Computer Use broker, saves host RAM and system-prompt tokens, and removes the "main-agent only" restriction so ZCode can run per-charter fresh subagents.
2. **Thin Main-Agent Orchestrator (Multi-Charter Runs):**
   - Creates `artifacts/qa-reports/<YYYYMMDD-HHmmss>_<sha>/`.
   - Dispatches **one fresh subagent per charter sequentially** (`00` → `06`) so only one staged `VISTA.*.exe` runs at a time and each charter starts with a clean `0`-token context.
   - Never runs `vista-uia-cli` directly in the main thread during multi-charter runs; verifies `git status --short` is clean after each subagent returns, and writes the consolidated `SUMMARY.md` and `run-manifest.json` at the end.
3. **Per-Charter Subagent Contract:**
   - Runs one charter end-to-end: `stage_qa.ps1` → `printer_ctl.ps1` (if POS) → `vista-uia-cli` + `qa_probe.ps1 -Mode inject` → `qa_probe.ps1 -Mode audit` → `defect-report.md` → `qa_probe.ps1 -Mode teardown` → `git status --short` check.
   - Returns only a concise `<= 15`-line verdict (status, finding counts, artifact paths, `git status` clean) so its UIA/screenshot context is discarded.
4. **Low-Token Inspection Rule:**
   - Always use `vista-uia-cli controls [--match <text>]` or `vista-uia-cli tree --id <automationId>` — never dump full unfiltered `vista-uia-cli tree` JSON to stdout.

---

## 2. Build & Invoke

```powershell
dotnet build tools/vista-uia-cli/VistaUiaCli.csproj -c Release
$cli = "tools\vista-uia-cli\bin\Release\net10.0-windows\vista-uia-cli.exe"
& $cli --help
```

All commands emit JSON (`{ "ok": true|false, "command": ..., "result": ... }`). Exit codes: `0` success, `2` not found, `3` timeout, `4` usage, `5` automation failure, `6` foreground required.

---

## 3. Non-Negotiable Rules

1. **Zone A stays read-only.** Stage via [`stage_qa.ps1`](../../../../../scripts/qa/stage_qa.ps1), write evidence only under `artifacts/qa-reports/<run-id>/`, and verify `git status --short` before and after.
2. **One staged EXE at a time.** Close/kill the active app before launching the next module.
3. **Fill required fields before submitting.** Empty `Notes`, missing qty/product, or invalid totals can raise a native Win32 `MessageBox` before the intended dialog. If one appears, `windows --pid` shows a `#32770` window; capture it and dismiss with `close --pid --kill` (or `send-keys ENTER`).
4. **Never use `--no-foreground-check` in a QA charter.** `click-id` refuses to send input unless the target window is foreground. Use `windows --pid` and check `isForeground`.
5. **No post-click assumptions.** `click-id` returns after mouse-up. Use `wait-window`, `windows`, `tree --delay`, or `screenshot --delay` to assert the next state.
6. **`--window` accepts a title substring or a raw HWND** (`0x7B02D0` or decimal). When a title is ambiguous, pass the HWND from `windows`.

---

## 4. Command Reference

| Command | Purpose |
| :--- | :--- |
| `launch <exe>` | Start a staged EXE; waits for the first visible window, never for input idle. |
| `windows --pid <pid>` | Enumerate top-level windows with HWND, title, class, bounds, `isForeground`, owner. |
| `wait-window --pid <pid> --title <text>` | Poll for a modal/main window after a click. |
| `controls [--id <automationId>] [--match <text>] [--depth <n>] [--max <n>]` | Compact 1-line-per-control list (`id | type | name | state`), skipping unnamed panes. Default low-token inspection command. |
| `tree [--id <automationId>] [--depth <n>] [--compact]` | Dump the UIA tree as JSON (`--depth 0` = unlimited; `--compact` aliases `controls`). |
| `click-id <automationId>` | SendInput click at the element center; returns immediately. |
| `set-text <automationId> <text>` | Set via UIA `ValuePattern`; fallback focus + `Ctrl+A` + Unicode typing. |
| `dblclick-grid-row <automationId> --match <text>` | Double-click a grid row by text (or `--row <n>`, 0-based). |
| `select-item <automationId> <itemText>` | Select a ComboBox item by text. |
| `send-keys <keys>` / `--text <text>` | Send a key chord (`F4`, `ENTER`, `CTRL+S`) or literal text. |
| `screenshot --out <path.png>` | PrintWindow capture of the target window (main or modal). |
| `close [--kill]` | Post `WM_CLOSE`, or kill the process with `--kill`. |

Common options: `--pid`, `--process`, `--window`, `--delay <ms>`, `--timeout <ms>`, `--nth <n>`.

---

## 5. WinForms Modal Workflow

Example: `ManagerOverrideDialog` after `Record Shrinkage`.

```powershell
$pid = (& $cli launch "artifacts\qa-stage\VISTA.Inventory\VISTA.Inventory.exe" | ConvertFrom-Json).result.pid

# ... sign in, navigate to Expiry & Shrinkage -> Shrinkage Log ...
& $cli set-text txtNotes "QA test override" --pid $pid
& $cli click-id btnRecord --pid $pid

# The click returns immediately. Find the modal by title.
& $cli wait-window --pid $pid --title "Manager Override" --timeout 5000
& $cli tree --pid $pid --window "Manager Override" --depth 3

& $cli set-text txtUsername manager --window "Manager Override"
& $cli set-text txtPassword "Vista2026!" --window "Manager Override"
& $cli click-id btnAuthorize --window "Manager Override"

# Assert the async denial without re-clicking.
& $cli tree --pid $pid --window "Manager Override" --id lblError --depth 0 --delay 800
& $cli screenshot --pid $pid --window "Manager Override" --out "artifacts\qa-reports\<run-id>\01-auth-rbac\manager_override_denied.png"
& $cli close --pid $pid --kill
```

Expected denial text for an unrotated `manager`:
`Manager account must complete initial password rotation before authorizing overrides.`

---

## 6. Win32 `#32770` Dialogs

`windows --pid <pid>` exposes `className: "#32770"` for native message boxes and common file dialogs. Target them by HWND:

```powershell
& $cli windows --pid $pid
& $cli screenshot --pid $pid --window 0x1A02B4 --out "artifacts\qa-reports\<run-id>\01-auth-rbac\validation_messagebox.png"
& $cli send-keys ENTER --window 0x1A02B4      # dismiss OK
# or, when the dialog is wedged:
& $cli close --pid $pid --kill
```

For **Save Print Output As** (Charter `04_pos` PDF fallback), press `ESCAPE` on `Save Print Output As`, click **Yes** (`ENTER`) on the `"Printer Warning"` `MessageBox`, and verify `ReceiptPreviewDialog` opens with the green **SHA-256 Verified** status:

```powershell
& $cli send-keys ESCAPE --window "Save Print Output As"
& $cli windows --pid $pid                                 # locate "Printer Warning" #32770 HWND
& $cli send-keys ENTER --window <printer-warning-hwnd>    # click Yes -> opens ReceiptPreviewDialog
```

*(Optional — if a direct `.pdf` file capture is ever needed instead of cancelling to `ReceiptPreviewDialog`, use `send-keys --text "...\receipt.pdf" --window "Save Print Output As"` + `ENTER` and verify the `%PDF-` header bytes.)* Then return to the app with `windows --pid`.

---

## 7. Charter 01B Recipe (Smoke Gate for This Adapter)

```powershell
powershell -File scripts/qa/stage_qa.ps1 -Fixture clean
$cli = "tools\vista-uia-cli\bin\Release\net10.0-windows\vista-uia-cli.exe"
$pid = (& $cli launch "artifacts\qa-stage\VISTA.Inventory\VISTA.Inventory.exe" | ConvertFrom-Json).result.pid

& $cli set-text txtUsername inv_clerk --pid $pid
& $cli set-text txtPassword "Vista2026!" --pid $pid
& $cli click-id btnSignIn --pid $pid
& $cli tree --pid $pid --id txtNewPassword --depth 0 --delay 800   # rotation panel in the same window
& $cli set-text txtNewPassword "VistaQA!2026" --pid $pid
& $cli set-text txtConfirmPassword "VistaQA!2026" --pid $pid
& $cli click-id btnSignIn --pid $pid
& $cli wait-window --pid $pid --title "Inventory Operations" --timeout 10000

& $cli click-id btnNavExpiryShrinkage --pid $pid
& $cli click-id btnSegShrinkage --pid $pid --delay 500   # composite view loads asynchronously
& $cli set-text txtNotes "QA test override" --pid $pid
& $cli click-id btnRecord --pid $pid
& $cli wait-window --pid $pid --title "Manager Override" --timeout 5000

& $cli set-text txtUsername manager --window "Manager Override"
& $cli set-text txtPassword "Vista2026!" --window "Manager Override"
& $cli click-id btnAuthorize --window "Manager Override"
& $cli tree --pid $pid --window "Manager Override" --id lblError --depth 0 --delay 800
```

`01B` passes only when `lblError` contains `Manager account must complete initial password rotation before authorizing overrides.` and the broker/app never hangs.

---

## 8. Grids, Combos, and Keys

```powershell
# POS catalog: double-click the row whose first cell contains the product name.
& $cli dblclick-grid-row dgvCatalog --match "Complete Fertilizer 14-14-14" --pid $posPid

# ComboBox selection.
& $cli select-item cboReason Expiry --pid $pid

# Keyboard shortcuts / chords.
& $cli send-keys F4 --pid $posPid
& $cli send-keys ESC --window "Cart Discount"
& $cli send-keys "CTRL+S" --pid $pid
```

`dblclick-grid-row` tries `GridPattern`, then `DataGridView`, then `DataItem` rows, and clicks the cell center with SendInput. Use `--column <n>` when the double-click target is not the first column.

---

## 9. Evidence & Tear Down

Write screenshots into the phase evidence directory, then run the normal teardown:

```powershell
powershell -File scripts/qa/qa_probe.ps1 -Mode teardown -Since "<iso-start>" -OutDir "artifacts/qa-reports/<run-id>/<phase>"
git status --short
```

The bridge never edits tracked files. If it crashes, the app is unaffected; kill it with `close --kill` and re-launch.

---

## 10. Troubleshooting

| Symptom | Action |
| :--- | :--- |
| `WINDOW_NOT_FOUND` | `windows --pid`; pass `--window 0x...` from the output. |
| `AMBIGUOUS_WINDOW` | Use the HWND, not the title. |
| `FOREGROUND_REQUIRED` | The target window is not foreground; bring it forward. Do not bypass in QA. |
| `ELEMENT_NOT_FOUND` | `tree --depth 0` and confirm the exact `automationId`; WinForms `.Name` is the AutomationId. |
| Click does nothing | Re-read `windows`/`tree`; the element may be covered or disabled. Do not repeat blindly. |
| A `#32770` window appears | A validation `MessageBox` fired; capture it, fill the missing field, or `close --kill`. |

Authoritative harness spec: [`vista_adversarial_desktop_qa.md`](../../../../../docs/designs/vista_adversarial_desktop_qa.md). Defect schema: [`../defect_report_template.md`](../defect_report_template.md).
