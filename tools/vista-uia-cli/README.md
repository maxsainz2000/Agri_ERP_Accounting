# vista-uia-cli

Modal-safe `FlaUI.UIA3` CLI bridge for the VISTA adversarial desktop QA charters. It is a standalone `.NET 10` Windows console app under `tools/`, outside `src/`, and is not part of any VISTA solution.

It exists because ZCode Computer Use's post-click settle deadlocks on synchronous `ShowDialog()` modals (both Win32 `#32770` message boxes and WinForms `Form` dialogs). The bridge dispatches input with `SendInput` and returns immediately, then discovers the modal by `EnumWindows`/`HWND` and attaches UIA to it.

Runner adapter: [`flaui_cli.md`](../../.agents/skills/vista-adversarial-qa/references/adapters/flaui_cli.md)

## Build

```powershell
dotnet build tools/vista-uia-cli/VistaUiaCli.csproj -c Release
```

Output: `tools/vista-uia-cli/bin/Release/net10.0-windows/vista-uia-cli.exe`.

## Commands

```text
launch <exe> [--arg <value>]... [--working-dir <dir>] [--title <text>] [--timeout <ms>]
windows [--pid <pid> | --process <name>] [--all] [--wait --title <text>]
wait-window --pid <pid> [--title <text>] [--timeout <ms>]
controls [--pid | --window] [--id <automationId>] [--match <text>] [--depth <n>] [--max <n>] [--delay <ms>]
tree [--pid | --window] [--id <automationId>] [--nth <n>] [--depth <n>] [--compact] [--delay <ms>]
click-id <automationId> [--pid | --window] [--nth <n>] [--no-foreground-check]
set-text <automationId> <text> [--pid | --window] [--nth <n>]
dblclick-grid-row <automationId> [--row <n> | --match <text>] [--column <n>] [--pid | --window]
select-item <automationId> <itemText> [--pid | --window]
send-keys <keys> [--pid | --window] [--text <text>]
screenshot [--pid | --window] --out <path.png>
close [--pid | --window] [--kill] [--timeout <ms>]
```

`--window` accepts a title substring or an HWND (`0x7B02D0` or decimal). All commands emit JSON. Exit codes: `0` success, `2` not found, `3` timeout, `4` usage, `5` automation failure, `6` foreground required.

## Examples

```powershell
$cli = "tools\vista-uia-cli\bin\Release\net10.0-windows\vista-uia-cli.exe"

# Launch and inspect.
$pid = (& $cli launch "artifacts\qa-stage\VISTA.Inventory\VISTA.Inventory.exe" | ConvertFrom-Json).result.pid
& $cli windows --pid $pid
& $cli controls --pid $pid --match "btn"

# Fill a form and click without waiting for input idle.
& $cli set-text txtUsername inv_clerk --pid $pid
& $cli set-text txtPassword "Vista2026!" --pid $pid
& $cli click-id btnSignIn --pid $pid

# Open a synchronous modal, then attach to it by title or HWND.
& $cli click-id btnRecord --pid $pid
& $cli wait-window --pid $pid --title "Manager Override" --timeout 5000
& $cli tree --pid $pid --window "Manager Override" --depth 3
& $cli set-text txtUsername manager --window "Manager Override"
& $cli set-text txtPassword "Vista2026!" --window "Manager Override"
& $cli click-id btnAuthorize --window "Manager Override"
& $cli tree --pid $pid --window "Manager Override" --id lblError --depth 0 --delay 800

# Evidence and cleanup.
& $cli screenshot --pid $pid --window "Manager Override" --out artifacts\qa-reports\run\01-auth-rbac\denied.png
& $cli close --pid $pid --kill
```

## Design Notes

- **No input-idle wait.** Clicks use `SetCursorPos` + `SendInput` mouse down/up. `click-id` returns after mouse-up and never observes the app.
- **Modal discovery by PID.** `windows` enumerates top-level windows (including owned popups and `#32770` dialogs) with HWND, title, class, bounds, owner, and `isForeground`.
- **Compact control inspection (`controls`).** `controls` (or `tree --compact`) emits concise `id | type | name | state` lines and skips unnamed structural panes, avoiding large nested JSON dumps in QA subagent contexts.
- **UIA targeting.** `set-text`, `select-item`, `tree`, and grid helpers use FlaUI `UIA3Automation` against the resolved window handle. WinForms `.Name` is the AutomationId.
- **Grid double-click.** Tries `GridPattern`, then `DataGridView`, then `DataItem` rows; double-clicks the cell center with SendInput.
- **Screenshots.** `PrintWindow(PW_RENDERFULLCONTENT)` cropped to the window, with a screen-crop fallback. Works on main windows and modals.
- **Foreground guard.** `click-id`/`dblclick-grid-row` refuse to send input unless the target window is foreground. `--no-foreground-check` exists for diagnostics only; do not use it in QA charters.
- **Per-monitor DPI awareness.** The process calls `SetProcessDpiAwarenessContext(PER_MONITOR_AWARE_V2)` at startup, so element bounds are physical screen coordinates at 150% scaling.
