# Workspace Agent Instructions: VISTA 4-App Agricultural Retail ERP

[`GEMINI.md`](GEMINI.md) is the single authoritative source of truth for all workspace workflows, Karpathy behavioral invariants, drift triage, and living-spec governance. **Read [`GEMINI.md`](GEMINI.md) and [`docs/README.md`](docs/README.md) before making any code or documentation changes.**

---

## Non-Negotiable Guardrails

- **Stack & Topology:** `.NET 10.0` Visual Basic .NET Windows Forms (`net10.0-windows`, `MyType: WindowsForms`) across `4` independent `.slnx` solutions under `src/`: `VISTA.Procurement`, `VISTA.Inventory`, `VISTA.PointOfSale`, and `VISTA.Accounting`. Zero cross-solution `<ProjectReference>` links, zero shared custom DLLs, zero IPC. Coordinates solely through centralized XAMPP MariaDB (`vista_central` / `vista_test`) via parameterized `MySqlConnector 2.6.2` ACID transactions (`IsolationLevel.ReadCommitted`).
- **Compiler & Numeric Safety:** All `8` `.vbproj` files enforce `OptionStrict On`, `OptionExplicit On`, `OptionCompare Binary`, and `TreatWarningsAsErrors true`. Use `Decimal` (`MidpointRounding.ToEven`) for all monetary figures, unit costs, prices, taxes, and ledger balances (`Double`/`Single` strictly prohibited); use `Integer` for all discrete stock counts, batch quantities, and movement quantities.
- **Boundary Hygiene:** Never ingest, parse, or link into `docs/archive/`. Root markdown files are restricted to [`GEMINI.md`](GEMINI.md) and `AGENTS.md` (each `<= 24,000` bytes). Direct system specs to `docs/designs/` and active plans to `docs/plans/`.
- **Atomic Git Commits:** Never conclude a task with uncommitted changes. Upon passing all verification gates, stage and commit locally with a semantic commit message (`feat:`, `fix:`, `test:`, `docs:`, `chore:`, `refactor:`). Never run `git push` unless explicitly instructed.

---

## Mandatory Verification Gates (PowerShell)

Run from the repository root before signaling completion (or run the unified gate runner `powershell -File scripts/check_all.ps1` with `-IncludeUi` / `-IncludeCuj` as needed):

1. `powershell -File scripts/verify_shared_primitives.ps1` & `powershell -File scripts/verify_code_invariants.ps1` — SHA-256 parity across `shared-primitives/` and all `4` `Shared/` trees, 4-way `*.Tests/Shared/` parity, compiler flags, zero cross-solution references, and 9 deterministic static code-invariant rules.
2. `powershell -File scripts/build_all.ps1` — All `4` `.slnx` solutions build in `Release` with `0` errors and `0` warnings.
3. `powershell -File scripts/test_all.ps1` — All `4` `.Tests` suites pass (`0` failed, `0` skipped) and meet coverage thresholds (`-IncludeCuj` for live `vista_test` CUJ verification).
4. `powershell -File scripts/preview_ui.ps1` — Required for any UI, layout, form, or theme change (`VistaLayoutAuditor` batch capture + Layer-2 Visual Critic).
5. `powershell -File scripts/verify_docs_links.ps1` — Zero broken relative links/anchors, valid root markdowns, and `SITEMAP.md` completeness.

---

## Authoritative Docs & Skills

- **Documentation Portal:** [`docs/README.md`](docs/README.md)
- **Design Spec Sitemap:** [`docs/designs/SITEMAP.md`](docs/designs/SITEMAP.md)
- **WinForms Design System Skill (mandatory for UI edits):** [`.agents/skills/vista-winforms-design/SKILL.md`](.agents/skills/vista-winforms-design/SKILL.md)
- **Adversarial Desktop QA Skill:** [`.agents/skills/vista-adversarial-qa/SKILL.md`](.agents/skills/vista-adversarial-qa/SKILL.md)
- **Statechart Skill (stateful workflow diagrams):** [`.agents/skills/vista-statechart/SKILL.md`](.agents/skills/vista-statechart/SKILL.md)
- **ZCode QA Adapter (Primary — FlaUI CLI, Computer Use OFF):** [`.agents/skills/vista-adversarial-qa/references/adapters/flaui_cli.md`](.agents/skills/vista-adversarial-qa/references/adapters/flaui_cli.md)
- **Remote Host Operations Skill (`LAPTOP-329J1C6D`):** [`.agents/skills/vista-remote-host/SKILL.md`](.agents/skills/vista-remote-host/SKILL.md)
