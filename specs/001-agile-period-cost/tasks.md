---
description: "Task list for Personal Agile period cost (R1)"
---

# Tasks: Personal Agile period cost

**Input**: Design documents from `/specs/001-agile-period-cost/` (spec and plan revised 2026-12-08 after clarification sessions)

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/](./contracts/), [quickstart.md](./quickstart.md)

**Tests**: Calculator, preset, façade, and service validation tests without live Octopus (SC-002, SC-005). Coordinator session/timeout tests are **T083** (SC-006, FR-023, constitution VIII) after T064/T067.

**Organization**: Tasks are grouped by user story (Phases 1–5), convergence (Phase 6), and documentation sync (Phase 7). Spec-alignment work **T061–T079** and **T083** is complete; **T081–T082** merge gates passed.

**Status**: R1 implementation and spec-alignment are complete. Phase 7 keeps Spec Kit artefacts in sync with the codebase ([spec.md](./spec.md) status 2026-12-13).

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks in the same phase)
- **[Story]**: User story label for story phases only

## Path Conventions

Repository root layout per [plan.md](./plan.md): `src/Octopus.TariffAnalyser/`, `src/Octopus.TariffAnalyser.Web/`, `src/Octopus.TariffAnalyser.AppHost/`, `src/Octopus.TariffAnalyser.ServiceDefaults/`, `tests/Octopus.TariffAnalyser.Tests/`.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Greenfield solution and project scaffold for R1 (constitution XII: supports FR-001 delivery; see [plan.md](./plan.md) Constitution Check)

- [X] T001 Create core class library `src/Octopus.TariffAnalyser/Octopus.TariffAnalyser.csproj` (`net10.0`, `OctopusEnergy.Client` package reference)
- [X] T002 [P] Create `src/Octopus.TariffAnalyser.ServiceDefaults/Octopus.TariffAnalyser.ServiceDefaults.csproj` with Aspire ServiceDefaults packages per [Directory.Packages.props](../../Directory.Packages.props)
- [X] T003 [P] Create Blazor Web App `src/Octopus.TariffAnalyser.Web/Octopus.TariffAnalyser.Web.csproj` (`BlazorBlueprint.Components`, reference core + ServiceDefaults)
- [X] T004 [P] Create Aspire AppHost `src/Octopus.TariffAnalyser.AppHost/Octopus.TariffAnalyser.AppHost.csproj` (`Aspire.AppHost.Sdk`, reference Web + ServiceDefaults)
- [X] T005 [P] Create test project `tests/Octopus.TariffAnalyser.Tests/Octopus.TariffAnalyser.Tests.csproj` (xUnit v3 MTP, NSubstitute, reference core)
- [X] T006 Wire all projects into [Octopus.TariffAnalyser.slnx](../../Octopus.TariffAnalyser.slnx) and set project references per [CONVENTIONS.md](../../CONVENTIONS.md)
- [X] T007 Update [aspire.config.json](../../aspire.config.json) AppHost metadata when required for `sv run aspire start` per [quickstart.md](./quickstart.md)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core types, calculation engine, Octopus boundary, and host wiring that **all** user stories depend on

**⚠️ CRITICAL**: No user story UI work beyond shared shell until this phase completes

- [X] T008 Add `Result<T>` and `AgilePeriodCostError` / `AgilePeriodCostErrorKind` in `src/Octopus.TariffAnalyser/AgilePeriodCost/Errors/` per [contracts/agile-period-cost-application.md](./contracts/agile-period-cost-application.md) (constitution VII)
- [X] T009 [P] Add DTOs `AccountSummary`, `MeterSummary`, `AnalysisPeriod`, `AgilePeriodCostRequest` in `src/Octopus.TariffAnalyser/AgilePeriodCost/` with fields per [data-model.md](./data-model.md) (`Account.AccountNumber`, `Account.DisplayAddress`, `Meter.MeterPointIdentifier` (DTO `MeterSummary.MeterPointIdentifier`), `Meter.FuelLabel`, `Meter.PropertyAddress`, `Meter.CanCostAgileImport`, `Meter.IsSelectableForAgileCost`, `Meter.IneligibleReason`, `AnalysisPeriod.StartDate`, `AnalysisPeriod.EndDate`)
- [X] T010 [P] Add `GapSummary`, `HalfHourConsumption`, `MatchedHalfHour`, `ExcludedHalfHour`, `MissingHalfHour`, and `PeriodCostResult` in `src/Octopus.TariffAnalyser/AgilePeriodCost/` citing [data-model.md](./data-model.md) (`GapSummary.HalfHourCount`, `GapSummary.CombinedExcludedKwh`, `GapSummary.IntervalStarts`, and money fields on `PeriodCost` / `PeriodCostResult`)
- [X] T011 [P] Declare `IAgilePeriodCalculator`, `IAnalysisPeriodPresets`, and `IAgilePeriodCostService` in `src/Octopus.TariffAnalyser/AgilePeriodCost/` per [contracts/agile-period-cost-application.md](./contracts/agile-period-cost-application.md)
- [X] T012 Implement `AnalysisPeriodPresets` in `src/Octopus.TariffAnalyser/AgilePeriodCost/AnalysisPeriodPresets.cs` for all `PresetKind` values (FR-003a; rolling and calendar presets). **Superseded for FR-002 span validation** by T061 (`MinStartDateForEnd`, `IsValidRange`).
- [X] T013 Implement UK half-hour enumeration and clock-change handling in `src/Octopus.TariffAnalyser/AgilePeriodCost/UkHalfHourSchedule.cs` (FR-002 half-hour schedule only). **Twelve-month span validation** completes in T061.
- [X] T055 [P] Add BST spring/autumn clock-change tests for `UkHalfHourSchedule` in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/UkHalfHourScheduleClockChangeTests.cs`
- [X] T014 Implement `AgilePeriodCalculator` in `src/Octopus.TariffAnalyser/AgilePeriodCost/AgilePeriodCalculator.cs` applying FR-004–FR-011 and daily axes when matches exist (interim FR-017), citing [data-model.md](./data-model.md) `HalfHourConsumption.IntervalStart`, `HalfHourConsumption.RawKwh`, `HalfHourConsumption.RoundedKwh`, `MatchedHalfHour.IntervalStart`, `MatchedHalfHour.RoundedKwh`, `MatchedHalfHour.UnitRatePencePerKwh`, `MatchedHalfHour.EnergyChargePence`, `ExcludedHalfHour.IntervalStart`, `ExcludedHalfHour.UnroundedKwh`, `MissingHalfHour.IntervalStart`, and computed `PeriodCost.EnergyChargePence`, `PeriodCost.StandingChargePence`, `PeriodCost.PeriodTotalPence`, `PeriodCost.IncludedKwh`, `PeriodCost.EffectiveAverageRatePencePerKwh`, `PeriodCost.IsCredit`. **Not spec-complete for FR-017 until T063/T072**: zero matches → `PeriodCost.DailyEnergyCostPence`, `PeriodCost.DailyIncludedKwh` null and `PeriodCost.MatchedHalfHourCount` 0.
- [X] T015 Implement single-agreement validation and `AgreementOverlap` detection in `src/Octopus.TariffAnalyser/AgilePeriodCost/AgreementCoverage.cs` (FR-013; no silent clip), using [data-model.md](./data-model.md) `TariffAgreement.TariffCode`, `TariffAgreement.ValidFrom`, `TariffAgreement.ValidTo`, `TariffAgreement.IsAgileImport`
- [X] T016 Implement Octopus SDK façade in `src/Octopus.TariffAnalyser/Octopus/` mapping to accounts, meters, agreements, consumption, and rates without leaking secrets (FR-022 transport; constitution I), citing [data-model.md](./data-model.md) `Account.Properties`, `Property.AddressLine`, `Meter.AgileImportAgreements`, `HalfHourConsumption.IntervalStart`, `TariffAgreement.*` (mapped from SDK). **Error kinds and step-scoped retry** (`AgilePeriodCostError.RetryStep`, `NoAccountsReturned`, `PreparationTimedOut`; maps to [data-model.md](./data-model.md) `UserVisibleError`) complete in T062/T064.
- [X] T017 Implement `AgilePeriodCostService` orchestration in `src/Octopus.TariffAnalyser/AgilePeriodCost/AgilePeriodCostService.cs`
- [X] T018 Register core services in `src/Octopus.TariffAnalyser/DependencyInjection/ServiceCollectionExtensions.cs`
- [X] T019 Configure AppHost secret parameter `octopus-energy-api-key` and `OctopusEnergy__ApiKey` on the web project in `src/Octopus.TariffAnalyser.AppHost/AppHost.cs`
- [X] T020 Configure `src/Octopus.TariffAnalyser.Web/Program.cs` with ServiceDefaults and core DI (manual `IOctopusEnergyClient` per research.md octopus-energy-dotnet#122)
- [X] T061 Extend `IAnalysisPeriodPresets` and `AnalysisPeriodPresets` in `src/Octopus.TariffAnalyser/AgilePeriodCost/` with `MinStartDateForEnd` and FR-002 twelve-month validation with UK month-end clamping in `IsValidRange` per [contracts/agile-period-cost-application.md](./contracts/agile-period-cost-application.md)
- [X] T062 [P] Add `AgilePeriodCostErrorKind.NoAccountsReturned`, `PreparationTimedOut`, `PreparationRetryStep` on `AgilePeriodCostError`, and `NoEligibleImportMeter` in `src/Octopus.TariffAnalyser/AgilePeriodCost/Errors/` per [contracts/agile-period-cost-application.md](./contracts/agile-period-cost-application.md) and [data-model.md](./data-model.md) `UserVisibleError` (`Code`, `Message`, `IsRetryable`, `RetryStep`, `UseNeutralAccessWording`)
- [X] T063 [P] Add [data-model.md](./data-model.md) `PeriodCost.MatchedHalfHourCount` to `PeriodCostResult` in `src/Octopus.TariffAnalyser/AgilePeriodCost/PeriodCostResult.cs`; set `DailyEnergyCostPence` / `DailyIncludedKwh` to null when count is zero (FR-017); update `AgilePeriodCalculator` in `src/Octopus.TariffAnalyser/AgilePeriodCost/AgilePeriodCalculator.cs`
- [X] T064 Map zero-account success and preparation timeouts in `AgilePeriodCostService` and web-linked `CancellationToken` (30 second cap per [contracts/agile-period-cost-application.md](./contracts/agile-period-cost-application.md) operation timeouts) in `src/Octopus.TariffAnalyser/AgilePeriodCost/AgilePeriodCostService.cs` and `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/AgilePeriodCostPageState.cs` (SC-006; manual checklist in T081)

**Checkpoint**: Solution builds; calculator and presets pass existing tests; contract gaps T061–T064 closed before Phase 3–4 UI alignment tasks

---

## Phase 3: User Story 1 - See what Agile actually cost (Priority: P1) 🎯 MVP

**Goal**: Household sees VAT-inclusive historical Agile period total, breakdown, gaps, presets, and toggleable daily chart for one eligible import meter over a valid single-agreement period (FR-001, FR-003–FR-017, FR-023).

**Independent Test**: With fixed half-hourly consumption and rate fixtures (no live API), pennies match FR-005–FR-011; customer applies a preset or closes the date picker to start cost; no auto-cost on meter select alone; daily chart omitted when zero matched half-hours; loading and retry behaviour per spec US1 and SC-001, SC-005, SC-006.

### Tests for User Story 1

- [X] T021 [P] [US1] Add calculator tests for FR-005 half-to-even kWh in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCalculatorRoundingTests.cs`
- [X] T022 [P] [US1] Add calculator tests for FR-007/FR-008 penny rounding and negative totals in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCalculatorMoneyTests.cs`
- [X] T023 [P] [US1] Add calculator gap tests citing [data-model.md](./data-model.md) `GapSummary.CombinedExcludedKwh` in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCalculatorGapTests.cs`
- [X] T024 [P] [US1] Add SC-002 fixture test in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCalculatorReviewerFixtureTests.cs`
- [X] T025 [P] [US1] Add SC-005 daily energy sum test in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCalculatorDailyTotalsTests.cs`
- [X] T026 [P] [US1] Add `AnalysisPeriodPresets` rolling and calendar preset tests in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AnalysisPeriodPresetsTests.cs`
- [X] T027 [P] [US1] Add agreement overlap tests in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgreementCoverageTests.cs`
- [X] T056 [P] [US1] Add allow-list rejection tests in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCostServiceValidationTests.cs`
- [X] T058 [P] [US1] Add past-only Agile default period tests in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCostServiceDefaultPeriodTests.cs`
- [X] T065 [P] [US1] Add twelve-month cap and month-end clamping tests for `AnalysisPeriodPresets` in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AnalysisPeriodPresetsTwelveMonthTests.cs` (depends on T061)
- [X] T066 [P] [US1] Add calculator test that zero matched half-hours yield null daily series and `MatchedHalfHourCount` 0 in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCalculatorZeroMatchTests.cs` (depends on T063)
- [X] T083 [P] [US1] Add `AgilePeriodCostPageCoordinator` unit tests in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCostPageCoordinatorTests.cs` for [data-model.md](./data-model.md) `UiSessionState` transitions, step-scoped `AgilePeriodCostError.RetryStep`, result clearing on new preparation attempts, and 30 second timeout mapping with service/time substitutes (FR-023, SC-006, constitution VIII; depends on T064 and T067)

### Implementation for User Story 1

- [X] T028 [US1] Implement `GetDefaultPeriodAsync` in `src/Octopus.TariffAnalyser/AgilePeriodCost/AgilePeriodCostService.cs` (FR-003, FR-014)
- [X] T029 [US1] Implement `GetPeriodCostAsync` in `src/Octopus.TariffAnalyser/AgilePeriodCost/AgilePeriodCostService.cs` (FR-013, FR-024)
- [X] T030 [P] [US1] Add Tailwind v4 build and Blueprint static assets in `src/Octopus.TariffAnalyser.Web/`
- [X] T031 [US1] Add `MainLayout.razor`, portal hosts, and blocking `theme-init.js` in `src/Octopus.TariffAnalyser.Web/Components/Layout/` and `wwwroot/`
- [X] T032 [US1] Implement three-way appearance control (System / Light / Dark) in `src/Octopus.TariffAnalyser.Web/Components/Layout/AppearanceControls.razor`; header chrome uses appearance only (no `BbThemeSwitcher`; see Phase 7 / [contracts/agile-period-cost-ui.md](./contracts/agile-period-cost-ui.md))
- [X] T033 [US1] Add `AgilePeriodCostPage.razor` route and shell wiring selectors, period controls, result regions, and coordinator hook-up (baseline; session rules refined in T067–T074)
- [X] T034 [US1] Implement `PeriodControls.razor` with presets and date range (baseline FR-003a; explicit cost trigger and FR-002 validation copy in T070)
- [X] T035 [US1] Implement `DailyPeriodChart.razor` with `BbToggleGroup`: default **daily energy cost** view and switchable **daily consumption** on one shared UK date axis, binding [data-model.md](./data-model.md) `PeriodCost.DailyEnergyCostPence` and `PeriodCost.DailyIncludedKwh` (FR-017, SC-005). **Chart region omitted** when `PeriodCost.MatchedHalfHourCount == 0` in T072.
- [X] T036 [US1] Implement result headline stat cards in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/PeriodCostSummary.razor` citing [data-model.md](./data-model.md) `PeriodCost.EnergyChargePence`, `PeriodCost.StandingChargePence`, `PeriodCost.PeriodTotalPence`, `PeriodCost.IncludedKwh`, `PeriodCost.EffectiveAverageRatePencePerKwh`, `PeriodCost.IsCredit`, `PeriodCost.IsIncomplete` (FR-009, FR-010, FR-016)
- [X] T037 [US1] Show [data-model.md](./data-model.md) `PeriodCost.VatDisclaimer` and page footer not-a-bill copy in `AgilePeriodCostPage.razor` / `PeriodCostResult` (FR-015)
- [X] T038 [US1] Implement gap sections with 10-time cap and **Show all** in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/GapSummaries.razor` citing [data-model.md](./data-model.md) `PeriodCost.NoPublishedRate`, `PeriodCost.MissingReadings`, `GapSummary.HalfHourCount`, `GapSummary.CombinedExcludedKwh`, `GapSummary.IntervalStarts` (FR-011)
- [X] T039 [US1] Implement end-date updating note and incomplete banner in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/IncompletePeriodNotice.razor` using [data-model.md](./data-model.md) `PeriodCost.ShowEndDateUpdatingNote` and `PeriodCost.IsIncomplete` (FR-012)
- [X] T040 [US1] Implement agreement overlap alert in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/AgreementOverlapAlert.razor` (FR-013)
- [X] T041 [US1] Implement cost-loading placeholder in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/CostLoadingPlaceholder.razor` (FR-023 baseline)
- [X] T067 [US1] Refactor `AgilePeriodCostPageCoordinator` in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/AgilePeriodCostPageState.cs` to implement every [data-model.md](./data-model.md) `UiSessionState` row (`LoadingAccountList`, `AccountListMessageOnly`, `SelectorsIdle`, `LoadingMeters`, `MeterListFailed`, `AwaitingCostTrigger`, `LoadingPeriodCost`, `PeriodCostReady`, `PeriodCostBlocking`, `PeriodCostRetryableFailure`) and UI session `Account.SelectedAccountId`; prefill FR-003 via `GetDefaultPeriodAsync` only without calling `GetPeriodCostAsync` (FR-003, FR-003a)
- [X] T068 [US1] Wire step-scoped **Try again** and hide retry while in-progress in `AgilePeriodCostPageCoordinator` and `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/AgilePeriodCostPage.razor` using `AgilePeriodCostError.RetryStep` (FR-022, FR-023)
- [X] T069 [US1] Clear prior `PeriodCostResult`, chart, and gap sections immediately when any new preparation attempt starts in `AgilePeriodCostPageCoordinator` (FR-023)
- [X] T070 [US1] Update `PeriodControls.razor` in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/`: remove **Use default period** control; start cost only on preset apply or date-picker **close** with valid FR-002 range (not on every `ValueChanged`); show twelve-month validation copy via T061 `IsValidRange` (FR-003, FR-003a)
- [X] T071 [US1] During `LoadingPeriodCost`, keep period presets and date controls enabled (cancel in-flight cost); disable only account and meter until attempt ends in `AgilePeriodCostPage.razor` and coordinator (FR-003a, FR-023)
- [X] T072 [US1] Render `DailyPeriodChart.razor` only when [data-model.md](./data-model.md) `PeriodCost.MatchedHalfHourCount` > 0; omit chart region entirely when zero matched half-hours (FR-017, SC-005)
- [X] T073 [US1] Implement `AgilePeriodCostPage.razor` message-only account gate (zero accounts, retryable account-list failures): hide selectors and period controls until ≥1 account loads; skeletons during load and **Try again** reload (FR-022, FR-023)
- [X] T074 [US1] Add `AccountListOutcome.razor` (or equivalent) in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/` for neutral zero-accounts access wording without API/key labels (FR-022)

**Checkpoint**: US1 independent test passes on fixtures; manual [quickstart.md](./quickstart.md) core cost and FR-003a trigger checks

---

## Phase 4: User Story 2 - Tell accounts and meters apart (Priority: P2)

**Goal**: Customer identifies accounts by address and meters by everyday labels; placeholders, auto-select, and account-list outcomes per FR-019–FR-021 and FR-014.

**Independent Test**: Two accounts at different addresses; gas + import on one account; zero-accounts retryable outcome; sole eligible meter auto-selected with FR-003 prefilled but no auto-cost (spec US2, SC-004, SC-006).

### Implementation for User Story 2

- [X] T042 [US2] Implement `GetAccountsAsync` and `GetMetersAsync` in `src/Octopus.TariffAnalyser/AgilePeriodCost/AgilePeriodCostService.cs` (FR-019, FR-020, FR-014), citing [data-model.md](./data-model.md) `Account.DisplayAddress`, `Account.Properties`, `Property.AddressLine`, `Meter.FuelLabel`, `Meter.PropertyAddress`, `Meter.MeterPointIdentifier`, `Meter.CanCostAgileImport`, `Meter.IsSelectableForAgileCost`, `Meter.IneligibleReason`
- [X] T043 [P] [US2] Add façade mapping tests in `tests/Octopus.TariffAnalyser.Tests/Octopus/OctopusEnergyIntegrationMappingTests.cs`
- [X] T047 [US2] Implement `WrongMeterKindNotice.razor` (FR-014, FR-020)
- [X] T057 [US2] Implement `NoEligibleAgileImportNotice.razor` (FR-021)
- [X] T059 [US2] List gas/export with everyday labels; block Agile cost (FR-014). *Superseded for picker UX by disabled `BbSelectItem` rows with `IneligibleReason`; spec/contracts updated in T086.*
- [X] T075 [US2] Update `AccountMeterSelectors.razor`: closed account placeholder **Choose account** when none selected (FR-019); closed meter placeholder **Choose meter** when multiple FR-014-eligible import meters and none selected; closed meter shows everyday label only when selected (not `Meter.MeterPointIdentifier` alone) (FR-020, FR-021)
- [X] T076 [US2] While `LoadingMeters`, show meter-area skeleton only, lock account switching, and clear stale meters in `AgilePeriodCostPage.razor` (FR-023)
- [X] T077 [US2] Auto-select sole eligible import meter after meter load without starting period cost; prefill FR-003 dates only (depends on T067) in `AgilePeriodCostPageCoordinator` (FR-021)
- [X] T078 [US2] Implement conditional account/meter summary block in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/ContextSummary.razor` before cost only when multiple accounts or multiple meters on the account make confusion likely (FR-018)
- [X] T079 [US2] Step-scoped meter-list **Try again** preserving selected account in coordinator (FR-022)

**Checkpoint**: SC-004 labelling; zero-accounts and meter-load flows match [contracts/agile-period-cost-ui.md](./contracts/agile-period-cost-ui.md)

---

## Phase 5: Polish & Cross-Cutting Concerns

**Purpose**: Documentation, traceability, and release readiness

- [X] T050 [P] Add XML documentation on public core APIs in `src/Octopus.TariffAnalyser/AgilePeriodCost/`
- [X] T051 [P] Add FR-/SC- traceability comments on Blazor coordinator and page per [contracts/agile-period-cost-ui.md](./contracts/agile-period-cost-ui.md)
- [X] T060 Align Octopus client host registration docs with manual `IOctopusEnergyClient` in [research.md](./research.md), [quickstart.md](./quickstart.md), and `ServiceCollectionExtensions.cs`
- [X] T080 [P] Refresh XML and traceability after T061–T079 and T083 (including T033–T037 baseline) in `src/Octopus.TariffAnalyser/AgilePeriodCost/` and `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/`
- [X] T081 Run full manual validation checklist in [quickstart.md](./quickstart.md) (FR-003a triggers, message-only account gate, 30 second cap, chart omission, placeholders); fix gaps in web or core
- [X] T082 Run `bash scripts/verify-no-em-dash.sh`, `dotnet format Octopus.TariffAnalyser.slnx`, Release build `-warnaserror`, and `dotnet test` per [AGENTS.md](../../AGENTS.md)

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies
- **Foundational (Phase 2)**: Depends on Phase 1; T061–T064 extend existing foundation before UI alignment
- **User Story 1 (Phase 3)**: Depends on Phase 2; T067–T074 depend on T061–T064 where noted
- **User Story 2 (Phase 4)**: Depends on T067 for T077; integrates with US1 page
- **Polish (Phase 5)**: After Phase 3–4 alignment tasks

### User Story Dependencies

- **User Story 1 (P1)**: Penny logic, FR-017 toggle (T035), and service path largely complete; remaining US1 work is FR-003a cost trigger, FR-017 zero-match omission (T072), and FR-023 UI alignment (T067–T074)
- **User Story 2 (P2)**: List mapping complete; remaining US2 work is selectors, summary block, and retry scoping (T075–T079)

### Parallel Opportunities

- T061 and T062–T063 can run in parallel after T011
- T065 and T066 after T061 and T063 respectively
- T075 and T078 in parallel once T067 exists
- T080 parallel with T081 after implementation tasks complete

---

## Parallel Example: User Story 1 alignment

```bash
# After T061 (twelve-month validation):
tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AnalysisPeriodPresetsTwelveMonthTests.cs

# Coordinator + period controls (sequential T067 then T070):
src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/AgilePeriodCostPageState.cs
src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/PeriodControls.razor
```

---

## Implementation Strategy

### MVP First (User Story 1)

1. Complete T061–T064 (contract gaps in core and timeout mapping)
2. Complete T067–T074 (cost trigger, chart omission, account gate, session state)
3. Validate with T065–T066, T083, and [quickstart.md](./quickstart.md) US1 checks
4. Add T075–T079 for multi-account households (US2)
5. T081–T082 merge readiness

### Suggested MVP scope for next implement pass

**T061 → T064 → T067 → T070 → T072** delivers the highest-impact spec deltas (dates validation, no auto-cost, chart omission, explicit cost trigger).

### Incremental Delivery

1. Foundation extensions (T061–T064) keep tests honest for FR-002 and FR-017
2. Coordinator refactor (T067–T071) unlocks correct FR-003a behaviour
3. Account gate and US2 polish (T073–T079) complete household-ready R1
4. Polish (T080–T082)

---

## Notes

- Phase 3–4 spec-alignment refactors are complete; Phase 7 (T086) keeps documentation aligned with the shipped UI
- Presets and FR-013 must never silently clip customer dates (FR-003a, spec clarifications)
- Package versions stay in [Directory.Packages.props](../../Directory.Packages.props)
- FR-025 exclusions unchanged
- SC-001 (one-minute UX) is validated manually in T081 and [quickstart.md](./quickstart.md); not an automated CI gate

## Phase 6: Convergence

- [X] T084 Replace `AccessDenied` user-visible messages in `src/Octopus.TariffAnalyser/Octopus/OctopusEnergyIntegration.cs` `MapException` with neutral access wording that does not use API, key, or token labels per FR-022 and constitution VI; add a façade unit test asserting retryable access-denied copy contains no API/key/token labels
- [X] T085 Add `AgilePeriodCostPageCoordinator` unit tests in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCostPageCoordinatorTests.cs` that when a preparation step exceeds the 30 second watchdog the coordinator maps to `PreparationTimedOut` with the correct `PreparationRetryStep` per T083, SC-006, and constitution VIII (partial)

## Phase 7: Documentation sync (post-implementation)

**Purpose**: Align Spec Kit artefacts with the shipped R1 implementation (2026-12-13).

- [X] T086 Sync [spec.md](./spec.md), [plan.md](./plan.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/](./contracts/), [quickstart.md](./quickstart.md), and [checklists/requirements.md](./checklists/requirements.md) with disabled meter picker, neutral access copy, appearance chrome, AppHost https profile, and `OctopusEnergy.Client` 1.2.2