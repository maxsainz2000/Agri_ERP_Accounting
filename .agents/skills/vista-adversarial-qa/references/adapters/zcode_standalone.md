# Standalone ZCode Computer Use Runner Adapter (Superseded on Windows WinForms)

> **Superseded:** On Windows WinForms, ZCode's Computer Use plugin deadlocks on synchronous `ShowDialog()` / Win32 `#32770` `MessageBox` modals and restricts execution to the main agent only. Use [`flaui_cli.md`](flaui_cli.md) with ZCode's Computer Use plugin turned **Off** for all VISTA adversarial QA runs.

Use this adapter only if explicitly testing ZCode's native Computer Use plugin after closing Antigravity so the `5.9 GB` usable RAM (`~1.1 GB` free) host does not run two Electron IDEs concurrently.

---

## 1. Pre-Flight Host & Zone A Rules

1. **Close Antigravity completely** before opening ZCode.
2. Open `c:\dev\Agri_ERP_Accounting` in ZCode with native Computer Use enabled.
3. Read [`../../SKILL.md`](../../SKILL.md) and confirm `git status --short` is clean before starting.
4. **Never edit tracked files** (`src/`, `db/`, `shared-primitives/`, `docs/`, `scripts/`, `.agents/`). Never commit or push from a QA pass.

---

## 2. Executing Charters in ZCode

1. From ZCode's integrated terminal, run the identical PowerShell staging and printer setup commands:
   ```powershell
   powershell -File scripts/qa/stage_qa.ps1 -Fixture <fixture> [-SkipPasswordRotation]
   powershell -File scripts/qa/printer_ctl.ps1 -Action use-null   # for POS charters
   ```
2. Launch **one** staged `artifacts\qa-stage\<Module>\<Module>.exe` at a time.
3. Execute the domain charter from [`../charters/01_auth_rbac.md`](../charters/01_auth_rbac.md) through [`../charters/06_synergy_relay.md`](../charters/06_synergy_relay.md), running [`../../../../../scripts/qa/qa_probe.ps1`](../../../../../scripts/qa/qa_probe.ps1) `-Mode inject` from the ZCode terminal at `READY_FOR_CONFLICT` checkpoints.
4. Run [`../../../../../scripts/qa/qa_probe.ps1`](../../../../../scripts/qa/qa_probe.ps1) `-Mode audit` and `-Mode teardown` after each charter.
5. Write `defect-report.md` and `SUMMARY.md` into `artifacts/qa-reports/<YYYYMMDD-HHmmss>_zcode/` using [`../defect_report_template.md`](../defect_report_template.md), then verify `git status --short` remains clean.
