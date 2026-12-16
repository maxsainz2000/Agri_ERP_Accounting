# VISTA Adversarial Defect Report & Summary Schema

Every charter run emits a phase-scoped `defect-report.md` inside `artifacts/qa-reports/<run-id>/<phase>/`, and the full run rolls up into `artifacts/qa-reports/<run-id>/SUMMARY.md`.

---

## 1. Per-Phase `defect-report.md` Template

```markdown
# Defect Report — <Phase Name> (`<Module>`)

- **Run ID:** `<YYYYMMDD-HHmmss>_<git-short-sha>`
- **Charter:** `<00_smoke_dpi | 01_auth_rbac | ...>`
- **Staged Binary:** `artifacts/qa-stage/<Module>/<Module>.exe`
- **Database / Fixture:** `vista_test` (`<fixture>`, `SkipPasswordRotation=<true|false>`)
- **Host Telemetry:** `<FreeRAM> MB free / <TotalRAM> MB`, `<DisplayScaling>% (<AppliedDpi> DPI)`
- **Outcome:** `<PASS | FAIL (N defects)>`

---

## Findings

### <MOD>-<VEC>-<NNN>: <Short Concise Title>

- **Severity:** `BLOCKER | MAJOR | MINOR | NIT`
- **Governance Tier:** `Tier-1 Code Defect | Tier-2 Spec Inaccuracy | Tier-3 Non-Contract Noise`
- **Attack Vector:** `UI/Input | RBAC/Auth | Math/Parity | Concurrency/Lock | Crash/Print | Visual/DPI`
- **Classification:** `Product Defect | Harness/Env Failure`
- **Context:** `<Module> | <Form/Control/Dialog> | Role=<Role> | Account=<vista_test_*>`
- **Expected Contract:** [<spec-section>](../../../../docs/designs/<spec>.md)
- **Actual Observed:** <Concrete observed UI/SQL/error behavior>
- **Repro Steps:**
  1. <Step 1 with exact AutomationId / input / action>
  2. <Step 2>
- **Evidence:**
  - Screenshot: `screenshots/<finding-id>_<step>.png`
  - SQL Audit: `sql-audits/<scope>_audit.json`
  - Crash Log: `crash-events.log`
```

If zero defects are found, emit:

```markdown
## Findings

PASS: 0 BLOCKER, 0 MAJOR, 0 MINOR findings.
```

---

## 2. Severity & Tier Routing Rules

| Severity | Definition | Required Action |
| :--- | :--- | :--- |
| `BLOCKER` | Unhandled exception/`ThreadExceptionDialog`, Event ID `1026`/`1000` crash, RBAC bypass, wrong VAT/P&L/FIFO/hash math, silent partial commit, or unusable UI at `150%` DPI. | Fix code + tests (`Tier-1`) before release. |
| `MAJOR` | Stuck modal, broken cancel/reopen state, stale grid after mutation, wrong concurrency recovery UI, or truncated critical currency/OR cell. | Fix code + tests (`Tier-1`) or update spec if factual mismatch (`Tier-2`). |
| `MINOR` | Non-blocking UX friction or minor validation message clarity issue. | Triage as `Tier-1` or `Tier-2`. |
| `NIT` | Cosmetic spacing/copy detail preserving layout & domain contracts. | Record only (`Tier-3`, do not bloat specs). |

---

## 3. Run-Level `SUMMARY.md` Template

```markdown
# VISTA Adversarial Desktop QA Run Summary

- **Run ID:** `<YYYYMMDD-HHmmss>_<git-short-sha>`
- **Runner:** `<Antigravity cua-driver | ZCode FlaUI CLI | Remote-Host Relay>`
- **Git Status Clean:** `<true | false>`

| Phase | Charter | Status | BLOCKER | MAJOR | MINOR | NIT | SQL Audit | Crash Events |
| :---: | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| `00` | `00_smoke_dpi` | ... | 0 | 0 | 0 | 0 | N/A | 0 |
| `01` | `01_auth_rbac` | ... | 0 | 0 | 0 | 0 | N/A | 0 |
| `02` | `02_procurement` | ... | 0 | 0 | 0 | 0 | PASS | 0 |
| `03` | `03_inventory` | ... | 0 | 0 | 0 | 0 | PASS | 0 |
| `04` | `04_pos` | ... | 0 | 0 | 0 | 0 | PASS | 0 |
| `05` | `05_accounting` | ... | 0 | 0 | 0 | 0 | PASS | 0 |
| `06` | `06_synergy_relay` | ... | 0 | 0 | 0 | 0 | PASS | 0 |
```
