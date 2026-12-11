# Antigravity + `cua-driver` MCP Runner Adapter

This adapter binds the driver-agnostic charters under [`../charters/`](../charters/00_smoke_dpi.md) to Antigravity's Split-Plane Orchestrator + `cua-driver` MCP workflow.

---

## 1. One-Time `cua-driver` MCP Registration

Register `cua-driver` in `~/.gemini/antigravity/mcp_config.json` (and optionally `~/.gemini/config/mcp_config.json` if shared with Gemini CLI):

```json
{
  "mcpServers": {
    "cua-driver": {
      "command": "cua-driver",
      "args": ["mcp"]
    }
  }
}
```

Ensure `cua-driver` is installed on `PATH` and reload MCP servers in Antigravity before running Phase 0.

---

## 2. Parent Orchestrator Responsibilities (Zone B + Zone C)

1. **Stage & Reset `vista_test`:**
   ```powershell
   powershell -File scripts/qa/stage_qa.ps1 -Fixture <fixture> [-SkipPasswordRotation] [-Build]
   ```
2. **Configure POS Printer (when testing `VISTA.PointOfSale`):**
   ```powershell
   powershell -File scripts/qa/printer_ctl.ps1 -Action use-null
   ```
3. **Launch Exactly One Staged Executable:**
   ```powershell
   $proc = Start-Process -FilePath "artifacts\qa-stage\<Module>\<Module>.exe" -PassThru
   ```
4. **Spawn Fresh Read-Only QA Subagent:**
   - `TypeName`: `self` (or read-only agent with `EnableWriteTools: false`, `EnableMCPTools: true`).
   - Pass in prompt: target PID, executable name, `artifacts/qa-reports/<run-id>/<phase>/` output paths for screenshots/exports, the specific charter file path, and instruction to send `READY_FOR_CONFLICT` via `send_message` at concurrency checkpoints.
5. **Handle Concurrency, Printer & Integrity Handshakes:**
   - When the subagent sends `READY_FOR_CONFLICT printer <use-pdf|use-null>`, execute:
     ```powershell
     powershell -File scripts/qa/printer_ctl.ps1 -Action <use-pdf|use-null>
     ```
     and reply via `send_message`: `PRINTER_READY`.
   - When the subagent sends `READY_FOR_CONFLICT <verb> <args>`, execute:
     ```powershell
     powershell -File scripts/qa/qa_probe.ps1 -Mode inject -Verb <verb> ...
     ```
   - Reply via `send_message`: `INJECTED` (or `LOCK_ACQUIRED` for `hold-lock` when running asynchronously in background).
6. **Post-Charter Audit & Deterministic Teardown (`finally`):**
   ```powershell
   powershell -File scripts/qa/qa_probe.ps1 -Mode audit -Scope <scope> -OutDir artifacts/qa-reports/<run-id>/<phase>/sql-audits
   powershell -File scripts/qa/qa_probe.ps1 -Mode teardown -Since "<iso-start>" -OutDir artifacts/qa-reports/<run-id>/<phase>
   ```

---

## 3. QA Subagent `cua-driver` Discipline

- Assert the foreground window belongs to the launched `VISTA.*.exe` PID/title before every input batch.
- Target WinForms controls via `.Name` (`AutomationId`) first (`txtUsername`, `btnSignIn`, `btnNav*`, `dgvCatalog`, `nudTendered`, `btnPay`).
- Capture window-cropped PNGs only on screen transitions, assertions, and failures; save under `artifacts/qa-reports/<run-id>/<phase>/screenshots/`.
- Direct any `SaveFileDialog` CSV/PDF export into `artifacts/qa-reports/<run-id>/<phase>/exports/`.
- Never invoke shell/file-write tools (`EnableWriteTools: false`); report structured findings using [`../defect_report_template.md`](../defect_report_template.md).
