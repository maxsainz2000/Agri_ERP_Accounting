# VISTA Poteto Pyramid Hardening Plan (3-Phase Incremental Roadmap)

**Status:** Proposed — Pending Independent Review  
**Scope:** 3 incremental phases landing as 3 separate atomic local commits (`chore:`, `test:`, `docs:`), each passing all applicable verification gates before committing.

## Explicitly Deferred (Out of Scope for This Roadmap)

- **Global `EnableNETAnalyzers=true` / strict `.editorconfig` under `TreatWarningsAsErrors`:** A read-only telemetry check (`dotnet build <slnx> -c Release --no-incremental -p:EnableNETAnalyzers=true -p:AnalysisLevel=latest -p:TreatWarningsAsErrors=false`) recorded **`0` warnings** across all `4` solutions (`VISTA.Procurement`, `VISTA.Inventory`, `VISTA.PointOfSale`, `VISTA.Accounting`). Recorded as baseline context only; zero `.vbproj` or `.editorconfig` changes are included in this roadmap.
- **TLA+ formal models, web fuzzers, and outer-loop `/automation` schedules:** Deferred until Phases 1–3 prove clean across real interactive sessions.

---

## Verified Read-Only Phase 1 Audit Baseline

Audited scope: `400` `.vb` files (`src/` non-`obj/`, non-`bin/`, non-`*.Tests/`, non-`Shared/` app files + canonical `shared-primitives/`), `58,105` code lines, `120` regular comment lines (`0.21%`).

| Audit Category | Baseline Findings | Planned Action |
| :--- | :--- | :--- |
| Workaround / stale comments (`TODO`, `FIXME`, `HACK`, `WORKAROUND`, `KLUDGE`, `XXX`, `TEMP HACK`) | `0` hits | Enforce `0`-tolerance static check |
| `Double` / `Single` in finance & domain folders (`Calculators/`, `Services/`, `Repositories/`, `Domain/`, `Shared/Finance/`) | `0` hits (`19` non-monetary hits strictly in GDI+ printing, chart ratios, QuestPDF weights, `DataGridView.FillWeight`, aspect-ratio math, WCAG luminance, retry jitter) | Enforce `0` hits in finance/domain paths |
| Raw `DateTime` / `Date` `.Now` / `.UtcNow` / `.Today` outside `ManilaBusinessClock.vb` | `0` `.Now`/`.Today` hits; **`3` real `DateTime.UtcNow` weeds**:<br>1. `src/VISTA.Accounting/VISTA.Accounting/Calculators/WhatThisMeansCalculator.vb` (L155)<br>2. `shared-primitives/Exporting/ReportDocumentSpec.vb` (L28)<br>3. `shared-primitives/Security/ActivityLogWriter.vb` (L60, `ActivityLogEntry.OccurredAtUtc`)<br>*(4 hits in `shared-primitives/UI/WinFormsIdleMonitor.vb` L24, L45, L61, L82 are wall-clock UI idle tracking)* | Fix all `3` weeds to use `ManilaBusinessClock.UtcNow()`; allowlist `WinFormsIdleMonitor.vb`; enforce `0` hits elsewhere |
| Raw `New MySqlConnection(...)` outside `DbConnectionFactory.vb` | `1` hit: `src/VISTA.Accounting/VISTA.Accounting/Repositories/DatabaseBackupExecutor.vb` (L226, dedicated non-pooled `Pooling = False; DefaultCommandTimeout = 300` consistent-snapshot backup) | Allowlist `DatabaseBackupExecutor.vb`; enforce `0` hits elsewhere |
| Hardcoded colors outside `UiThemePalette.vb` | `0` hits for `Color.FromArgb`, `ColorTranslator`, `SystemColors.*` (`.vb` and `.Designer.vb`); `19` hits for `Color.White` on dark primary headers/buttons | Enforce `0` hits for `Color.FromArgb` / `ColorTranslator` / `SystemColors.*` and any named `Color.*` outside `{Empty, Transparent, White}` |
| `AutoScaleMode` non-`Dpi` (`Font`, `None`, `Inherit`) | `0` hits across all `.vb` and `.Designer.vb` files | Enforce `0` hits repo-wide |
| `Math.Round(...)` without `MidpointRounding.ToEven` in finance & domain folders | `0` hits (`2` non-financial hits: `shared-primitives/Data/DeadlockRetryHelper.vb:87` and `shared-primitives/UI/VistaDpiHelper.vb:19`) | Enforce `0` hits in finance/domain paths |
| `Application.DoEvents()` & SQL `$"..."` interpolation into `CommandText` / `New MySqlCommand` | `DoEvents`: `PreviewHarness.vb` (`4`) & `VistaLayoutAuditor.vb` (`1`). SQL `$"..."`: `DatabaseBackupExecutor.vb` (L269, L306 backtick-escaped DDL dump queries) | Enforce `0` hits outside those allowlisted files |

---

## Phase 1 — Deterministic Guardrails, Clock Cleanup & Unified Gate Runner

**Target Commit:** Atomic Commit 1 (`chore: add static code-invariant guardrails, clock fixes, and check_all runner`)

### 1.1 Fix the 3 `DateTime.UtcNow` Weeds
- `src/VISTA.Accounting/VISTA.Accounting/Calculators/WhatThisMeansCalculator.vb` (L155): import `VISTA.Shared.Data` and replace `DateTime.UtcNow` with `ManilaBusinessClock.UtcNow()`.
- `shared-primitives/Exporting/ReportDocumentSpec.vb` (L28): import `VISTA.Shared.Data` and change `Public Property GeneratedAtUtc As DateTime = DateTime.UtcNow` to `= ManilaBusinessClock.UtcNow()`.
- `shared-primitives/Security/ActivityLogWriter.vb` (L60, already imports `VISTA.Shared.Data`): change `Public Property OccurredAtUtc As DateTime = DateTime.UtcNow` to `= ManilaBusinessClock.UtcNow()`.
- Run `powershell -File scripts/verify_shared_primitives.ps1 -Sync` to mirror canonical updates identically across all `4` `src/<Mod>/<Mod>/Shared/` trees.

### 1.2 Clock Override Unit Tests (Non-Parallel Isolation)
- All `4` test assemblies already enforce `<Assembly: CollectionBehavior(DisableTestParallelization:=True)>` in `AssemblyInfo.vb`, and `ManilaBusinessClockTests` implements `IDisposable` calling `ManilaBusinessClock.ResetClock()` in `New()` and `Dispose()`.
- Add `<Collection("SessionContext")>` to `ManilaBusinessClockTests` and add `<Fact> DefaultTimestampInitializers_HonorManilaBusinessClockOverride` verifying both `New ReportDocumentSpec().GeneratedAtUtc` and `New ActivityLogEntry().OccurredAtUtc` honor `ManilaBusinessClock.SetUtcNowProvider(...)` inside a `Try ... Finally ManilaBusinessClock.ResetClock() End Try` block. Mirror `ManilaBusinessClockTests.vb` identically across all `4` `src/<Mod>/<Mod>.Tests/Shared/ManilaBusinessClockTests.vb` files.
- Add a `<Fact>` in `src/VISTA.Accounting/VISTA.Accounting.Tests/Calculators/AccountingCalculatorAndExportTests.vb` (already in `<Collection("SessionContext")>`) asserting `WhatThisMeansCalculator` honors `ManilaBusinessClock.SetUtcNowProvider(...)` when `snapshot.AsOfUtc = DateTime.MinValue`, restoring `ManilaBusinessClock.ResetClock()` in a `Finally` block.

### 1.3 Create `scripts/verify_code_invariants.ps1`
- Scans non-`obj/`, non-`bin/`, non-`*.Tests/`, non-`Shared/` app `.vb` files under `src/` plus canonical `shared-primitives/` (`400` files, `< 2s`), printing `file:line` and an actionable fix hint per violation:
  1. **`NO-WORKAROUND-COMMENTS`:** `(?i)'[^\r\n]*\b(TODO|FIXME|HACK|WORKAROUND|KLUDGE|XXX|TEMP\s+HACK)\b` on non-Designer `.vb`. *Hint:* Fix the root cause or track work in `docs/plans/` rather than leaving workaround comments.
  2. **`NO-FLOAT-IN-FINANCE`:** `\b(As\s+(Double|Single)|CDbl\s*\(|CSng\s*\(|Double\.|Single\.)` on non-Designer files matching `(^|\\)(Calculators|Services|Repositories|Domain|Finance)\\`. *Hint:* Use `Decimal` (`MidpointRounding.ToEven`) for money/rates and `Integer` for discrete stock counts.
  3. **`NO-RAW-SYSTEM-CLOCK`:** `\b(DateTime|Date)\.(Now|UtcNow|Today)\b` on non-Designer `.vb` excluding `ManilaBusinessClock.vb` and allowlisted `WinFormsIdleMonitor.vb`. *Hint:* Use `ManilaBusinessClock.UtcNow()` or `ManilaBusinessClock.TodayManila()`.
  4. **`NO-RAW-MYSQL-CONNECTION`:** `\bNew\s+MySqlConnection\b` on non-Designer `.vb` excluding `DbConnectionFactory.vb` and allowlisted `DatabaseBackupExecutor.vb`. *Hint:* Open connections via `DbConnectionFactory`.
  5. **`NO-HARDCODED-COLORS`:** `Color\.FromArgb|ColorTranslator|SystemColors\.` across all `.vb` (including `.Designer.vb`, excluding `UiThemePalette.vb`), plus case-sensitive `\bColor\.[A-Z][A-Za-z0-9]+` excluding `Color.(Empty|Transparent|White)` on non-Designer `.vb` (excluding `UiThemePalette.vb`). *Hint:* Reference `UiThemePalette.*` semantic tokens.
  6. **`REQUIRE-DPI-AUTOSCALE`:** `AutoScaleMode\.(Font|None|Inherit)` across all `.vb` and `.Designer.vb`. *Hint:* Set `AutoScaleMode = AutoScaleMode.Dpi`.
  7. **`REQUIRE-TOEVEN-ROUNDING`:** Multiline balanced-parenthesis scan of `Math.Round(...)` on non-Designer files matching `(^|\\)(Calculators|Services|Repositories|Domain|Finance)\\`, failing if the call omits `MidpointRounding.ToEven`. *Hint:* Pass explicit `MidpointRounding.ToEven`.
  8. **`NO-DOEVENTS-OR-SQL-INTERPOLATION`:** `Application\.DoEvents` outside `Preview\PreviewHarness.vb` and `VistaLayoutAuditor.vb`; `CommandText\s*=\s*\$"|New\s+MySqlCommand\s*\(\s*\$"` outside `DatabaseBackupExecutor.vb`. *Hint:* Use `Async`/`Await` instead of `Application.DoEvents` and `@param` `MySqlParameter` bindings instead of interpolated SQL.

### 1.4 Gate 1 Integration in `scripts/verify_shared_primitives.ps1`
- Invoke `& (Join-Path $PSScriptRoot 'verify_code_invariants.ps1')` at the end of `scripts/verify_shared_primitives.ps1` (after `-Sync` finishes and after SHA-256 + XML audits pass), propagating non-zero `$LASTEXITCODE`.
- Keep `scripts/verify_code_invariants.ps1` runnable standalone and via `scripts/check_all.ps1`.

### 1.5 Create `scripts/check_all.ps1`
- Parameters: `[switch]$IncludeUi`, `[switch]$IncludeCuj`, `[switch]$SkipProvision`, `[string]$DbHost = '127.0.0.1'`, `[int]$Port = 3306`, `[string]$AdminUser = 'root'`, `[string]$AdminPwd = ''`, `[string]$ClientExe = ''`.
- Fail-fast execution order (`$LASTEXITCODE -ne 0`):
  1. `scripts/build_all.ps1` (runs Gate 1 `verify_shared_primitives.ps1` [incl. `verify_code_invariants.ps1`] + Gate 2 `Release` builds across all `4` `.slnx` solutions).
  2. `scripts/test_all.ps1` (Gate 3 unit tests + Cobertura coverage thresholds, forwarding `-IncludeCuj`, `-SkipProvision`, and DB params when `-IncludeCuj` is set).
  3. Optional `scripts/preview_ui.ps1` (Gate 4 when `-IncludeUi` is set).
  4. `scripts/verify_docs_links.ps1` (Gate 5 documentation link & workspace hygiene audit).
- Prints a concise gate-by-gate summary banner on completion.

### 1.6 Trim Duplicated Prose in `GEMINI.md` & `AGENTS.md`
- Update Gate 1 in `GEMINI.md` (§2.1) and `AGENTS.md` to reference `scripts/verify_code_invariants.ps1` and `scripts/check_all.ps1`.
- Trim verbose prose reminders in `GEMINI.md` §3.2 that are now deterministically enforced by `verify_code_invariants.ps1`, while retaining core architectural invariants and noting the `0`-tolerance workaround-comment check. Keep both root files well under `24,000` bytes.

### 1.7 Phase 1 Verification
- Run `powershell -File scripts/verify_code_invariants.ps1` (standalone) and `powershell -File scripts/check_all.ps1` (Gates 1, 2, 3, 5).
- Commit atomically with `chore: add static code-invariant guardrails, clock fixes, and check_all runner`.

---

## Phase 2 — Seeded Property-Based Core Financial & FIFO Tests

**Target Commit:** Atomic Commit 2 (`test: add seeded property-based tests for VAT, GL double-entry, and FIFO cost conservation`)  
*(Zero NuGet churn: uses deterministic seeded `System.Random` + xUnit `<Theory>` / `<MemberData>` so pinned NuGet manifests stay untouched and failures are 100% reproducible.)*

### 2.1 Shared Financial Math Properties (`FinancialMathPropertyTests.vb`)
Mirrored identically across all `4` `src/<Mod>/<Mod>.Tests/Shared/FinancialMathPropertyTests.vb` trees:
- **`VatCalculator.ExtractVatInclusive`** (`200+` seeded cases across rates `{0D, 0.05D, 0.12D, 0.15D}`, amounts `0.00D`–`999,999.99D`, positive & negative, `.xx5` midpoints):
  - Additive conservation: `NetExVat + VatAmount = gross` (`NetExVat = Math.Round(gross, 2, ToEven)` and `VatAmount = 0D` when `vatRate = 0D`).
  - Sign symmetry: `ExtractVatInclusive(-g, r)` negates both `NetExVat` and `VatAmount`.
  - Monotonicity: `0 <= g1 <= g2 => NetExVat(g1) <= NetExVat(g2)` and `VatAmount(g1) <= VatAmount(g2)`.
  - Banker's rounding bound: `Math.Abs(NetExVat - (gross / (1D + vatRate))) <= 0.005D`, `NetExVat` has `<= 2` decimal places, and `VatAmount >= 0D` for `gross >= 0D`.
- **`JournalPostingBuilder`** (`150+` seeded balanced `2`-to-`12`-line entries across `GlAccountCodes.AllSystemCodes` with sub-cent raw inputs):
  - Double-entry conservation: `draft.TotalDebit = draft.TotalCredit = SUM(line.Debit) = SUM(line.Credit) > 0D`.
  - Line invariants: every line is strictly one-sided (`Debit > 0 Xor Credit > 0`) and rounded to `2` decimal places (`MidpointRounding.ToEven`).
  - Negative property: perturbing any line in a generated balanced entry by `±0.01D` (or random non-zero cent delta) throws `InvalidOperationException`.

### 2.2 POS Checkout, Sequential Partial Returns & FIFO Restock (`src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Calculators/PosFifoAndVatPropertyTests.vb`)
- **`PosVatAndDiscountCalculator.ComputeCheckoutLines`** (`100+` seeded carts of `1`–`15` lines, mixed `Vatable`/`Exempt`/`ZeroRated`, VAT-registered & Non-VAT, valid `cartDiscountAmount` in `[0, SubTotal]`):
  - `SUM(AllocatedDiscount) = cartDiscountAmount`, `0 <= AllocatedDiscount <= GrossAmount` per line.
  - `GrandTotal = SubTotal - cartDiscountAmount = SUM(NetAmount)`.
  - `VatableSales + VatExemptSales + ZeroRatedSales + VatAmount = GrandTotal`.
- **`PosVatAndDiscountCalculator.ComputeReturnAmounts`** (`100+` seeded multi-step partial return partitions summing to `origLine.Quantity`):
  - Across all steps: `SUM(RefundNet) = origLine.LineTotal`, `SUM(GrossReversal) = origGross`, `SUM(DiscountReversal) = origLine.DiscountAmount`, `SUM(VatableReversal + ExemptReversal + ZeroRatedReversal + OutputVatReversal) = origLine.LineTotal`, and every component `>= 0D`.
- **`PosVatAndDiscountCalculator.BuildRestockPlan`** (`100+` seeded multi-batch `SaleCogsRecord` arrays drained across random sequential partial restock chunks summing to `totalDeductedQty`):
  - `SUM(QuantityToRestore) = totalDeductedQty`, per-batch restored qty `<= row.QuantityDeducted`.
  - `SUM(GlCostToRestore) = totalOrigGlCost` (exact cent conservation, zero GL drift) and `GlCostToRestore >= 0D`.
  - Negative property: requesting `totalDeductedQty + 1` throws `InvalidOperationException`.

### 2.3 Procurement RTV GL Cost Conservation (`src/VISTA.Procurement/VISTA.Procurement.Tests/Calculators/VendorReturnPropertyTests.vb`)
- **`VendorReturnCalculator.ComputeLine`** (`100+` seeded multi-step partial RTV sequences draining `batchQuantityRemaining` to `0`, VAT & Non-VAT, varied `exVatUnitCost` / `grossUnitCost` / `batchRemainingGlCost`):
  - `SUM(GlInventoryCostReversal) = initialRoundedBatchGlCost` (exact cent conservation).
  - `RemainingGlCost >= 0D` after every step.
  - `(GrossLineTotal - VatAmountReversal) - GlInventoryCostReversal = RoundingVariance` on every line.
  - Negative property: `quantityReturned = batchQuantityRemaining + 1` throws `ArgumentOutOfRangeException`.

### 2.4 Inventory FIFO Valuation Properties (`src/VISTA.Inventory/VISTA.Inventory.Tests/Calculators/StockValuationPropertyTests.vb`)
- **`StockValuationCalculator.ComputeValuation`** (`100+` seeded batch lists mixing active, zero-qty, expired, and future-expiry batches):
  - Permutation invariance: shuffling input order yields identical `CurrentStock`, `TotalStockValue`, `WeightedAverageUnitCost`, and `FifoOldestUnitCost`.
  - `FifoOldestUnitCost` equals `UnitCost` of the active unexpired batch with minimum `(ReceiptDate, Id)`.
  - `CurrentStock = SUM(active.QuantityRemaining)`, `TotalStockValue = SUM(active.QuantityRemaining * active.UnitCost)`, and `minActiveCost <= WeightedAverageUnitCost <= maxActiveCost`.

### 2.5 Phase 2 Verification
- Run `powershell -File scripts/check_all.ps1` (verifies 4-way `*.Tests/Shared/` parity, `Release` build, 100% test pass + `>= 90%` / `>= 85%` coverage thresholds, doc links).
- Update offline unit test counts in `docs/README.md` §3 if changed.
- Commit atomically with `test: add seeded property-based tests for VAT, GL double-entry, and FIFO cost conservation`.

---

## Phase 3 — Verification Ergonomics & Plan Archival

**Target Commit:** Atomic Commit 3 (`docs: add 4-app QA feature map and vista-statechart skill`)

### 3.1 Create 4-App Feature Map (`.agents/skills/vista-adversarial-qa/references/feature_map.md`)
- Concise user-perspective matrix per module (`VISTA.Procurement`, `VISTA.Inventory`, `VISTA.PointOfSale`, `VISTA.Accounting`) mapping `Feature | Roles & UI Navigation Path (Shell / Tab / Dialog / Shortcut) | Proof of Correctness (UI Signal + MariaDB / GL Invariant) | Charter`.
- Link from `.agents/skills/vista-adversarial-qa/SKILL.md` without duplicating step-by-step charter instructions.

### 3.2 Create Statechart Skill (`.agents/skills/vista-statechart/SKILL.md`)
- Lightweight Antigravity skill instructing agents to emit a Mermaid `stateDiagram-v2` (inline in chat or as an Antigravity artifact—never stray repo `.md` files) plus invalid-transition guards and lock-order/`RowVersion` annotations before/after modifying stateful flows.
- Include canonical reference state tables for VISTA's `5` stateful lifecycles:
  1. Purchase Order Lifecycle (`Draft -> Pending -> Approved -> PartiallyReceived -> Received`, `Cancelled`, RTV debit memo)
  2. Cashier Shift Lifecycle (`Pos_CashierShifts`: `None/Closed -> Open -> X-Reading -> Z-Reading/Blind Count -> Closed`)
  3. Xendit Payment Intents (`Pos_PaymentIntents`: `Pending -> Paid/Completed -> RefundingVoid -> Refunded`, plus `Expired` / `Failed` / `Cancelled`)
  4. *Utang* Customer Credit (`Pos_CreditAccounts`: `Current <-> Overdue (>= 30d) / Limit-Reached`, partial/full settlements, return credit offsets)
  5. POS Sales Returns & Voids (`Completed -> PartiallyReturned -> FullyReturned` vs `Completed [unreturned, open shift, unfiled VAT period] -> Voided`)
- Register `.agents/skills/vista-statechart/SKILL.md` in `AGENTS.md`.

### 3.3 Archive Completed Plan (DoD per `GEMINI.md` §2.3)
- Move `docs/plans/poteto_pyramid_hardening_plan.md` to `docs/archive/plans/2026-12-17_poteto_pyramid_hardening/poteto_pyramid_hardening_plan.md` and remove its active-plan row from `docs/README.md` §4 (maintaining zero links into `docs/archive/`).

### 3.4 Phase 3 Verification
- Run `powershell -File scripts/check_all.ps1` (ensuring `scripts/verify_docs_links.ps1` passes with `0` broken links/anchors across `GEMINI.md`, `AGENTS.md`, `docs/`, and `.agents/skills/`).
- Commit atomically with `docs: add 4-app QA feature map and vista-statechart skill`.

---

## Definition of Done (Full Roadmap)

- All `3` atomic commits landed locally (zero pushes unless explicitly instructed) with clean `git status`.
- `powershell -File scripts/check_all.ps1` passes after each commit (`0` invariant violations, `0` build errors/warnings, `0` failed/skipped tests, coverage gates met, `0` doc link errors).
- Completed plan archived out of `docs/plans/` into `docs/archive/plans/2026-12-17_poteto_pyramid_hardening/`.
