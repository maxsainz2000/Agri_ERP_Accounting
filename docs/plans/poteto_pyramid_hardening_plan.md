# VISTA Poteto Pyramid Hardening Plan (3-Phase Incremental Roadmap)

**Status:** Revised — Pending Final Go/No-Go Approval  
**Scope:** 3 incremental phases landing as 3 separate atomic local commits (`chore:`, `fix:`, `docs:`), each passing all applicable verification gates before committing.

## Explicitly Deferred (Out of Scope for This Roadmap)

- **Global `EnableNETAnalyzers=true` / strict `.editorconfig` under `TreatWarningsAsErrors`:** A read-only telemetry check (`dotnet build <slnx> -c Release --no-incremental -p:EnableNETAnalyzers=true -p:AnalysisLevel=latest -p:TreatWarningsAsErrors=false`) recorded **`0` warnings** across all `4` solutions (`VISTA.Procurement`, `VISTA.Inventory`, `VISTA.PointOfSale`, `VISTA.Accounting`). Recorded as baseline context only; zero `.vbproj` or `.editorconfig` changes are included in this roadmap.
- **TLA+ formal models, web fuzzers, and outer-loop `/automation` schedules:** Deferred until Phases 1–3 prove clean across real interactive sessions.

---

## Verified Read-Only Phase 1 Audit Baseline

Audited scope: **`365`** `.vb` files (`330` non-`Shared/` app files under `src/` + `35` canonical `shared-primitives/` files = `262` non-Designer `.vb` + `103` `.Designer.vb`), `58,105` code lines, `120` regular comment lines (`0.21%`), `280` XML doc lines.

| Audit Category | Baseline Findings | Planned Action |
| :--- | :--- | :--- |
| Workaround / stale comments (`TODO`, `FIXME`, `HACK`, `WORKAROUND`, `KLUDGE`, `XXX`, `TEMP HACK`) | `0` hits | Enforce `0`-tolerance static check |
| `Double` / `Single` in finance & domain folders (`Calculators/`, `Services/`, `Repositories/`, `Domain/`, `Finance/`) | `0` `As Double/Single`/`CDbl`/`CSng` hits (`22` deduped hits across `7` non-finance files: `WinFormsReceiptPrinter.vb`, `SpendBarChartControl.vb`, `DeadlockRetryHelper.vb`, `VistaA4ReportTemplate.vb`, `DataGridViewAntiSlopExtensions.vb`, `ReportPreviewDialog.vb`, `VistaDpiHelper.vb`). Under the expanded float rule (`R`/`F` literals + `TypeOf ... Is Double\|Single`), **`2` hits** exist in finance/service/repo paths:<br>1. `src/VISTA.PointOfSale/VISTA.PointOfSale/Services/PosNotificationQueryService.vb` (L78: `> 12.0R`)<br>2. `src/VISTA.Accounting/VISTA.Accounting/Repositories/DatabaseBackupExecutor.vb` (L415: `TypeOf value Is Double OrElse TypeOf value Is Single` SQL dump serializer) | Fix `PosNotificationQueryService.vb:78` to `TimeSpan.FromHours(12)`; allowlist `DatabaseBackupExecutor.vb`; enforce `0` hits elsewhere |
| Raw system clock (`DateTime`/`Date`/`DateTimeOffset`/`DateAndTime` `.Now`/`.UtcNow`/`.Today`) outside `ManilaBusinessClock.vb` | `0` `.Now`/`.Today` hits; **`3` real `DateTime.UtcNow` weeds**:<br>1. `src/VISTA.Accounting/VISTA.Accounting/Calculators/WhatThisMeansCalculator.vb` (L155)<br>2. `shared-primitives/Exporting/ReportDocumentSpec.vb` (L28)<br>3. `shared-primitives/Security/ActivityLogWriter.vb` (L60, `ActivityLogEntry.OccurredAtUtc`)<br>*(4 hits in `shared-primitives/UI/WinFormsIdleMonitor.vb` L24, L45, L61, L82 are wall-clock UI idle tracking)* | Fix all `3` weeds to use `ManilaBusinessClock.UtcNow()`; allowlist `WinFormsIdleMonitor.vb`; enforce `0` hits elsewhere |
| Raw `New (MySqlConnector.)?MySqlConnection(...)` outside `DbConnectionFactory.vb` | `1` hit: `src/VISTA.Accounting/VISTA.Accounting/Repositories/DatabaseBackupExecutor.vb` (L226, dedicated non-pooled `Pooling = False; DefaultCommandTimeout = 300` consistent-snapshot backup) | Allowlist `DatabaseBackupExecutor.vb`; enforce `0` hits elsewhere |
| Hardcoded colors outside `UiThemePalette.vb` | `0` hits for `Color.FromArgb`, `ColorTranslator`, `SystemColors.*` (`.vb` and `.Designer.vb`); `19` hits for `Color.White`; `2` false-positive identifier matches (`colOr.` in `TransactionHistoryControl.vb:273-274`) | Enforce `0` hits for `Color.FromArgb`/`ColorTranslator`/`SystemColors.*` and case-insensitive `Color.*` outside `{Empty, Transparent, White}` (excluding exact `colOr.`) |
| `AutoScaleMode` non-`Dpi` (`Font`, `None`, `Inherit`) | `0` hits across all `.vb` and `.Designer.vb` files | Enforce `0` hits repo-wide |
| `(Math\|Decimal).Round(...)` without `MidpointRounding.ToEven` across non-Designer `.vb` | `2` legitimate non-financial hits: `shared-primitives/Data/DeadlockRetryHelper.vb:87` and `shared-primitives/UI/VistaDpiHelper.vb:19` (`AwayFromZero` DPI scaling) | Allowlist `DeadlockRetryHelper.vb` & `VistaDpiHelper.vb`; enforce `0` hits across all other non-Designer `.vb` |
| `Application.DoEvents()` | `Preview/PreviewHarness.vb` (`4` modules) and `shared-primitives/UI/VistaLayoutAuditor.vb` (`1`) | Allowlist those `5` files; enforce `0` hits elsewhere |
| Multiline SQL `$"..."` interpolation into `CommandText = ...` / `New MySqlCommand(...)` | `4` audited safe internal-clause/DDL builder files: `DatabaseBackupExecutor.vb`, `GeneralLedgerStore.vb`, `PosShiftAndPaymentIntentStore.vb`, `ReorderStore.vb` | Narrow allowlist for those `4` files; enforce `0` hits elsewhere (or drop if multiline VB continuation proves brittle) |

---

## Phase 1 — Deterministic Guardrails, Clock/Float Cleanup & Unified Gate Runner

**Target Commit:** Atomic Commit 1 (`chore: add static code-invariant guardrails, clock/float fixes, and check_all runner`)

### 1.1 Fix the 3 `DateTime.UtcNow` Weeds + 1 Float Literal Weed
- `src/VISTA.Accounting/VISTA.Accounting/Calculators/WhatThisMeansCalculator.vb` (L155): import `VISTA.Shared.Data` and replace `DateTime.UtcNow` with `ManilaBusinessClock.UtcNow()`.
- `shared-primitives/Exporting/ReportDocumentSpec.vb` (L28): import `VISTA.Shared.Data` and change `Public Property GeneratedAtUtc As DateTime = DateTime.UtcNow` to `= ManilaBusinessClock.UtcNow()`.
- `shared-primitives/Security/ActivityLogWriter.vb` (L60, already imports `VISTA.Shared.Data`): change `Public Property OccurredAtUtc As DateTime = DateTime.UtcNow` to `= ManilaBusinessClock.UtcNow()`.
- `src/VISTA.PointOfSale/VISTA.PointOfSale/Services/PosNotificationQueryService.vb` (L78): replace `(nowUtc - openShift.OpenedAtUtc).TotalHours > 12.0R` with `(nowUtc - openShift.OpenedAtUtc) > TimeSpan.FromHours(12)`.
- Run `powershell -ExecutionPolicy Bypass -File scripts/verify_shared_primitives.ps1 -Sync` to mirror canonical updates identically across all `4` `src/<Mod>/<Mod>/Shared/` trees.

### 1.2 Clock Override Unit Tests (Non-Parallel Isolation)
- Serial safety across tests modifying `ManilaBusinessClock` relies on assembly-wide `<Assembly: CollectionBehavior(DisableTestParallelization:=True)>` in all `4` `AssemblyInfo.vb` files; keep `<Collection("SessionContext")>` on `ManilaBusinessClockTests` as a codebase convention and always restore `ManilaBusinessClock.ResetClock()` inside a `Try ... Finally ManilaBusinessClock.ResetClock() End Try` block (in addition to `IDisposable`).
- Add `<Fact> DefaultTimestampInitializers_HonorManilaBusinessClockOverride` in `ManilaBusinessClockTests.vb` (mirrored identically across all `4` `src/<Mod>/<Mod>.Tests/Shared/ManilaBusinessClockTests.vb` trees) testing both `New ReportDocumentSpec().GeneratedAtUtc` and `New ActivityLogEntry().OccurredAtUtc` against a fixed `ManilaBusinessClock.SetUtcNowProvider(...)` timestamp.
- Add a `<Fact>` in `src/VISTA.Accounting/VISTA.Accounting.Tests/Calculators/AccountingCalculatorAndExportTests.vb` asserting `WhatThisMeansCalculator` honors `ManilaBusinessClock.SetUtcNowProvider(...)` when `snapshot.AsOfUtc = DateTime.MinValue`, restoring `ManilaBusinessClock.ResetClock()` in a `Finally` block.

### 1.3 Create `scripts/verify_code_invariants.ps1`
- Scans `365` files (`330` non-`Shared/` app `.vb` under `src/` + `35` canonical `shared-primitives/` `.vb`), `< 2s`, printing `file:line` and an actionable fix hint per violation.
- Header documents `OptionInfer` considerations (mitigated via `As`/`CType`/`DirectCast`/`Convert.To*`/`R`/`F` literal scanning) and strips VB string literals (`"(?:""|[^"])*"`, preserving line breaks for exact line numbers) before scanning comments and tokens:
  1. **`NO-WORKAROUND-COMMENTS`:** String-stripped non-Designer `.vb`, `(?i)'[^\r\n]*\b(TODO|FIXME|HACK|WORKAROUND|KLUDGE|XXX|TEMP\s+HACK)\b`. *Hint:* Fix the root cause or track work in `docs/plans/` instead of leaving workaround comments.
  2. **`NO-FLOAT-IN-FINANCE`:** String-stripped non-Designer `.vb` matching `(^|\\)(Calculators|Services|Repositories|Domain|Finance)\\`, `\b(As\s+(Double|Single)|CDbl\s*\(|CSng\s*\(|Double\.|Single\.|Convert\.To(Double|Single)\b|Of\s+(Double|Single)\b|(CType|DirectCast)\s*\([^,\r\n]+,\s*(Double|Single)\b|TypeOf\s+\S+\s+Is\s+(Double|Single)\b|\d+(\.\d+)?[RF]\b)`, allowlisting `DatabaseBackupExecutor.vb` (L415 CLR type serializer). *Hint:* Use `Decimal` (`MidpointRounding.ToEven`) for money/rates, `TimeSpan` for durations, and `Integer` for discrete stock counts.
  3. **`NO-RAW-SYSTEM-CLOCK`:** String-stripped non-Designer `.vb`, `\b(DateTime|Date|DateTimeOffset|DateAndTime)\.(Now|UtcNow|Today)\b`, excluding `ManilaBusinessClock.vb` and allowlisted `WinFormsIdleMonitor.vb`. *Hint:* Use `ManilaBusinessClock.UtcNow()` or `ManilaBusinessClock.TodayManila()`.
  4. **`NO-RAW-MYSQL-CONNECTION`:** String-stripped non-Designer `.vb`, `\bNew\s+(?:MySqlConnector\.)?MySqlConnection\b`, excluding `DbConnectionFactory.vb` and allowlisted `DatabaseBackupExecutor.vb`. *Hint:* Open connections via `DbConnectionFactory`.
  5. **`NO-HARDCODED-COLORS`:** String-stripped ALL `.vb` (including `.Designer.vb`), excluding `UiThemePalette.vb`: ban `Color\.FromArgb|ColorTranslator|SystemColors\.` AND case-insensitive `\bColor\.[A-Za-z][A-Za-z0-9]*` excluding exact `Color.(Empty|Transparent|White)` and exact identifier prefix `colOr\.` (`TransactionHistoryControl.vb` column variable). *Hint:* Reference `UiThemePalette.*` semantic tokens.
  6. **`REQUIRE-DPI-AUTOSCALE`:** String-stripped ALL `.vb` and `.Designer.vb`, `AutoScaleMode\.(Font|None|Inherit)`. *Hint:* Set `AutoScaleMode = AutoScaleMode.Dpi`.
  7. **`REQUIRE-TOEVEN-ROUNDING`:** String-stripped all non-Designer `.vb` (allowlisting ONLY `DeadlockRetryHelper.vb` and `VistaDpiHelper.vb`), scanning every `(Math|Decimal)\.Round\s*\(` occurrence independently via balanced-parenthesis extraction (so nested `Round(` calls are each checked separately) and failing if any call omits `MidpointRounding.ToEven`. *Hint:* Pass explicit `MidpointRounding.ToEven`.
  8. **`NO-DOEVENTS`:** String-stripped non-Designer `.vb`, `Application\.DoEvents`, allowlisting ONLY `Preview\PreviewHarness.vb` (`4` modules) and `shared-primitives\UI\VistaLayoutAuditor.vb`. *Hint:* Use `Async`/`Await` instead of `Application.DoEvents()`.
  9. **`NO-RAW-SQL-INTERPOLATION`:** Whole-file multiline scan on raw non-Designer `.vb` matching `(?s)(CommandText\s*=|New\s+MySqlCommand\s*\()\s*[\r\n\s]*\$"` with narrow allowlist `{DatabaseBackupExecutor.vb, GeneralLedgerStore.vb, PosShiftAndPaymentIntentStore.vb, ReorderStore.vb}` (*note:* do not ship a single-line regex that misses multiline VB SQL; if multiline VB line-continuation parsing proves brittle during implementation, drop Rule 9 cleanly). *Hint:* Use `@param` `MySqlParameter` bindings instead of interpolated SQL.

### 1.4 Gate 1 Separation (`scripts/verify_shared_primitives.ps1` & `scripts/build_all.ps1`)
- Keep `scripts/verify_shared_primitives.ps1` focused strictly on shared-primitive parity and `.slnx`/`.vbproj` audits so `-Sync` never fails on app-layer rules.
- Invoke `scripts/verify_code_invariants.ps1` as a sibling step immediately after `scripts/verify_shared_primitives.ps1` in both `scripts/build_all.ps1` and `scripts/check_all.ps1` (while remaining runnable standalone).

### 1.5 Create `scripts/check_all.ps1`
- Parameters: `[switch]$IncludeUi`, `[switch]$IncludeCuj`, `[switch]$SkipProvision`, `[string]$DbHost = '127.0.0.1'`, `[int]$Port = 3306`, `[string]$AdminUser = 'root'`, `[string]$AdminPwd = ''`, `[string]$ClientExe = ''`.
- Fail-fast execution order (`$LASTEXITCODE -ne 0`):
  1. `scripts/build_all.ps1` (Gate 1a `verify_shared_primitives.ps1` + Gate 1b `verify_code_invariants.ps1` + Gate 2 `Release` builds across all `4` `.slnx` solutions).
  2. `scripts/test_all.ps1` (Gate 3 unit tests + Cobertura coverage thresholds, forwarding `-IncludeCuj`, `-SkipProvision`, and DB params when `-IncludeCuj` is set).
  3. Optional `scripts/preview_ui.ps1` (Gate 4 when `-IncludeUi` is set; prints a reminder that **Layer-2 Visual Critic** sign-off per `docs/designs/vista_design_system.md` and `.agents/skills/vista-winforms-design/SKILL.md` is still required for UI edits).
  4. `scripts/verify_docs_links.ps1` (Gate 5 documentation link & workspace hygiene audit).
- Prints a concise gate-by-gate summary banner on completion.

### 1.6 Trim Duplicated Prose & Living-Spec Sync
- Update Gate 1 in `GEMINI.md` (§2.1) and `AGENTS.md` to reference `scripts/verify_code_invariants.ps1` and `scripts/check_all.ps1`; trim verbose prose reminders in `GEMINI.md` §3.2 now enforced deterministically, keeping both root files well under `24,000` bytes.
- Synchronize `docs/README.md` (documenting `scripts/verify_code_invariants.ps1`, `scripts/check_all.ps1`, and updated test counts from the `3` new clock tests) and `docs/designs/vista_4app_architecture.md` (adding clickable relative markdown links to `scripts/verify_code_invariants.ps1` and `scripts/check_all.ps1`).

### 1.7 Phase 1 Verification
- Run `powershell -ExecutionPolicy Bypass -File scripts/verify_code_invariants.ps1` and `powershell -ExecutionPolicy Bypass -File scripts/check_all.ps1`.
- Commit atomically with `chore: add static code-invariant guardrails, clock/float fixes, and check_all runner`.

---

## Phase 2 — Tier-1 POS Calculator Fixes (Red-First) & Seeded Property-Based Core Math/FIFO Tests

**Target Commit:** Atomic Commit 2 (`fix: guard negative POS discount edge cases and add seeded property-based financial/FIFO tests`) *(or optionally split into `fix:` for 2.1 + `test:` for 2.2–2.5; zero NuGet churn using deterministic seeded `System.Random` + xUnit `<Theory>` / `<MemberData>`).*

### 2.1 Tier-1 POS Calculator Fixes — Red-First Discipline (`GEMINI.md` §2.1)
First write failing regression/property tests in `src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Calculators/PosFifoAndVatPropertyTests.vb` demonstrating both defects, run `dotnet test src/VISTA.PointOfSale/VISTA.PointOfSale.slnx` to confirm **RED** on the exact broken assertions, then apply the surgical fixes in `src/VISTA.PointOfSale/VISTA.PointOfSale/Calculators/PosVatAndDiscountCalculator.vb`:
1. **`ComputeCheckoutLines`:** When `lastRemaining < 0D` (rounding upward on earlier lines pushed `allocatedSoFar > cartDiscountAmount`), set `allocated(n - 1) = 0D` and unwind `excess = -lastRemaining` backwards across `j = n - 2 To 0 Step -1` (`takeBack = Math.Min(allocated(j), excess); allocated(j) -= takeBack; excess -= takeBack`), mirroring the existing `lastRemaining > grossAmounts(n - 1)` loop so `0D <= AllocatedDiscount <= GrossAmount` always holds.
2. **`ComputeReturnAmounts`:** Clamp `discountRev` into `[0D, remDiscount]` (`discountRev = Math.Max(0D, Math.Min(remDiscount, grossRev - refundNet))`) and adjust `refundNet = grossRev - discountRev` (clamped to `[0D, remRefund]` before VAT decomposition) so sequential partial returns never drive `remDiscount` or `discountRev` negative while preserving `grossRev = refundNet + discountRev` and final-step exact conservation.

### 2.2 Shared Financial Math Properties (`FinancialMathPropertyTests.vb`)
Mirrored identically across all `4` `src/<Mod>/<Mod>.Tests/Shared/FinancialMathPropertyTests.vb` trees:
- **`VatCalculator.ExtractVatInclusive`:**
  - `200+` seeded **cent-quantized** (`DECIMAL(18,2)`) `gross` inputs across rates `{0D, 0.05D, 0.12D, 0.15D}`, positive and negative: assert `NetExVat + VatAmount = gross`, sign symmetry, monotonicity (`0 <= g1 <= g2`), banker's rounding bound `|NetExVat - gross/(1+r)| <= 0.005D`, `<= 2`-dp `NetExVat`, and `VatAmount >= 0D` for `gross >= 0D`.
  - Exact `.xx5` banker's rounding midpoints via cent-quantized `gross` values whose `gross / (1 + vatRate)` hits exact `.xx5` (e.g., `0.14D`, `0.42D`, `0.70D`, `0.98D`, `1.26D` at `12%` VAT).
  - Explicit 3-dp `gross` at `vatRate = 0D` asserting `NetExVat + VatAmount = Math.Round(gross, 2, MidpointRounding.ToEven)` and `VatAmount = 0D`.
- **`JournalPostingBuilder`:**
  - `150+` seeded balanced **post-rounded** cent totals (`2`–`12` lines across `GlAccountCodes.AllSystemCodes`), optionally adding safe sub-cent noise (`∈ [-0.0049D, +0.0049D]` that does not cross a `.xx5` rounding boundary): assert `TotalDebit = TotalCredit = SUM(line.Debit) = SUM(line.Credit) > 0D`, every line strictly one-sided and `2`-dp.
  - Negative perturbation property: constrain perturbed rounded lines so every perturbed line stays **`>= 0.01D`** and assert `Build(...)` throws `InvalidOperationException`.
  - Separate negative boundary assertion: `AddDebit` / `AddCredit` with post-rounded amount `<= 0.00D` (e.g., `0.004D`, `0D`, `-1D`) throws `ArgumentOutOfRangeException`.

### 2.3 POS Checkout, Sequential Partial Returns & FIFO Restock (`src/VISTA.PointOfSale/VISTA.PointOfSale.Tests/Calculators/PosFifoAndVatPropertyTests.vb`)
- **`ComputeCheckoutLines`** (`100+` seeded carts, `1`–`15` lines, mixed `Vatable`/`Exempt`/`ZeroRated`, VAT & Non-VAT, `cartDiscountAmount ∈ [0, SubTotal]`): `SUM(AllocatedDiscount) = cartDiscountAmount`, `0 <= AllocatedDiscount <= GrossAmount`, `GrandTotal = SubTotal - cartDiscountAmount = SUM(NetAmount) = VatableSales + VatExemptSales + ZeroRatedSales + VatAmount`.
- **`ComputeReturnAmounts`** (`100+` seeded multi-step partial return partitions summing to `origLine.Quantity`): exact conservation of `LineTotal`, `origGross`, `DiscountAmount`, and VAT buckets, with every component `>= 0D` at every step.
- **`BuildRestockPlan`** (`100+` seeded multi-batch `SaleCogsRecord` arrays): each generated row has `QuantityDeducted > 0`, distinct `BatchId`, and `2`-dp `GlCostDeducted >= 0D`; thread cumulative `priorRestockedQty` and `priorGlCostRestored` across sequential partial restock calls summing to `totalDeductedQty`, asserting `SUM(QuantityToRestore) = totalDeductedQty`, per-batch restored `<= QuantityDeducted`, `SUM(GlCostToRestore) = totalOrigGlCost`, `GlCostToRestore >= 0D`, and `+1` over-restock throws `InvalidOperationException`.

### 2.4 Procurement RTV GL Cost Conservation (`src/VISTA.Procurement/VISTA.Procurement.Tests/Calculators/VendorReturnPropertyTests.vb`)
- **`VendorReturnCalculator.ComputeLine`** (`100+` seeded multi-step partial RTV sequences draining `batchQuantityRemaining` to `0`, VAT & Non-VAT, `2`-dp `batchRemainingGlCost >= 0D`): track `remainingGl` and `remainingQty` across sequential steps, asserting `SUM(GlInventoryCostReversal) = initialBatchGlCost`, `remainingGl >= 0D` at every step, `(GrossLineTotal - VatAmountReversal) - GlInventoryCostReversal = RoundingVariance`, and `quantityReturned = remainingQty + 1` throws `ArgumentOutOfRangeException`.

### 2.5 Inventory FIFO Valuation Properties (`src/VISTA.Inventory/VISTA.Inventory.Tests/Calculators/StockValuationPropertyTests.vb`)
- **`StockValuationCalculator.ComputeValuation`** (`100+` seeded batch lists with unique `StockBatch.Id`, `DateTimeKind.Utc` on `ReceiptDate`/`ExpiryDate`/`manilaTodayStartUtc`, and `<= 4`-dp `UnitCost`, mixing active, zero-qty, expired, and future-expiry batches): assert permutation invariance, `FifoOldestUnitCost` equals oldest active batch by `(ReceiptDate, Id)`, exact `CurrentStock` & `TotalStockValue`, `minActiveCost <= WeightedAverageUnitCost <= maxActiveCost`, and a separate `active.Count = 0` guard asserting all-zero result.

### 2.6 Phase 2 Verification
- Run `powershell -ExecutionPolicy Bypass -File scripts/check_all.ps1` (verifies 4-way `*.Tests/Shared/` parity, `Release` build, 100% test pass + `>= 90%` / `>= 85%` coverage thresholds, doc links).
- Update offline unit test counts in `docs/README.md` §3.
- Commit atomically with `fix: guard negative POS discount edge cases and add seeded property-based financial/FIFO tests`.

---

## Phase 3 — Verification Ergonomics & Plan Archival

**Target Commit:** Atomic Commit 3 (`docs: add 4-app QA feature map and vista-statechart skill`)

### 3.1 Create 4-App Feature Map (`.agents/skills/vista-adversarial-qa/references/feature_map.md`)
- Concise user-perspective matrix per module (`VISTA.Procurement`, `VISTA.Inventory`, `VISTA.PointOfSale`, `VISTA.Accounting`) mapping `Feature | Roles & UI Navigation Path (Shell / Tab / Dialog / Shortcut) | Proof of Correctness (UI Signal + MariaDB / GL Invariant) | Charter`.
- Link from `.agents/skills/vista-adversarial-qa/SKILL.md` without duplicating step-by-step charter instructions.

### 3.2 Create Minimal Statechart Skill (`.agents/skills/vista-statechart/SKILL.md`)
- Minimal workflow instructing agents to emit a Mermaid `stateDiagram-v2` (inline in chat or as an Antigravity artifact—never stray repo `.md` files) plus invalid-transition guards and InnoDB lock-order/`RowVersion` annotations before/after modifying stateful flows.
- Link directly to the authoritative `docs/designs/vista_*.md` sections and enum `.vb` files rather than duplicating full transition tables, explicitly distinguishing persisted enums/columns vs. derived states:
  1. `PurchaseOrderStatus` (`src/VISTA.Procurement/VISTA.Procurement/Domain/PurchaseOrderStatus.vb`): `Draft (1) -> Submitted (2) -> Received (3) -> Verified (4) -> Closed (5)`, plus `Cancelled (6)`.
  2. `PaymentIntentStatus` (`src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosEnums.vb`): all `10` persisted MariaDB ENUM values (`Pending`, `Paid`, `Completed`, `Failed`, `Expired`, `Cancelled`, `PaidUnreconciled`, `RefundingUnreconciled`, `RefundingVoid`, `Refunded`).
  3. `CashierShiftStatus` (`src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosEnums.vb`): persisted enum `{Open (1), Closed (2)}` vs. operational/derived events (`X-Reading` snapshot, `Z-Reading` blind count & closeout).
  4. Sales Returns & Voids (`Pos_SalesTransactions` / `Pos_SalesReturns`): persisted columns (`IsVoided`, `Pos_SalesReturns` rows / returned qty) vs. derived states (`Completed`, `PartiallyReturned`, `FullyReturned`, `Voided`).
  5. Customer *Utang* Credit (`Pos_CreditAccounts`): persisted columns (`CurrentBalance`, `CreditLimit`, `IsActive`, oldest unpaid charge date) vs. derived display states (`Current`, `Overdue (>= 30d)`, `Limit-Reached`).
- Register `.agents/skills/vista-statechart/SKILL.md` in `AGENTS.md`.

### 3.3 Archive Completed Plan (DoD per `GEMINI.md` §2.3)
- Move `docs/plans/poteto_pyramid_hardening_plan.md` to `docs/archive/plans/2026-12-17_poteto_pyramid_hardening/poteto_pyramid_hardening_plan.md` and remove its active-plan row from `docs/README.md` §4 (maintaining zero links into `docs/archive/`).

### 3.4 Phase 3 Verification
- Run `powershell -ExecutionPolicy Bypass -File scripts/check_all.ps1` (ensuring `scripts/verify_docs_links.ps1` passes with `0` broken links/anchors across `GEMINI.md`, `AGENTS.md`, `docs/`, and `.agents/skills/`).
- Commit atomically with `docs: add 4-app QA feature map and vista-statechart skill`.

---

## Definition of Done (Full Roadmap)

- All `3` atomic commits landed locally (`chore:`, `fix:`, `docs:`) with clean `git status` and zero pushes.
- `powershell -ExecutionPolicy Bypass -File scripts/check_all.ps1` passes after each commit (`0` invariant violations, `0` build errors/warnings, `0` failed/skipped tests, coverage gates met, `0` doc link errors).
- Completed plan archived out of `docs/plans/` into `docs/archive/plans/2026-12-17_poteto_pyramid_hardening/`.
