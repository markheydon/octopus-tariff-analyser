---
description: "Task list for Personal Agile period cost (R1)"
---

# Tasks: Personal Agile period cost

**Input**: Design documents from `/specs/001-agile-period-cost/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/](./contracts/), [quickstart.md](./quickstart.md)

**Tests**: Calculator, preset, and façade unit tests are included per [plan.md](./plan.md) (deterministic costing without live Octopus; SC-002, SC-005).

**Organization**: Tasks are grouped by user story so each story can be implemented and validated independently where possible.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks in the same phase)
- **[Story]**: User story label for story phases only

## Path Conventions

Repository root layout per [plan.md](./plan.md): `src/Octopus.TariffAnalyser/`, `src/Octopus.TariffAnalyser.Web/`, `src/Octopus.TariffAnalyser.AppHost/`, `src/Octopus.TariffAnalyser.ServiceDefaults/`, `tests/Octopus.TariffAnalyser.Tests/`.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Greenfield solution and project scaffold for R1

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
- [X] T009 [P] Add DTOs `AccountSummary`, `MeterSummary`, `AnalysisPeriod`, `AgilePeriodCostRequest` in `src/Octopus.TariffAnalyser/AgilePeriodCost/` with fields per [data-model.md](./data-model.md) (`Account.AccountNumber`, `Account.DisplayAddress`, `Meter.FuelLabel`, `Meter.PropertyAddress`, `Meter.CanCostAgileImport`, `Meter.IsSelectableForAgileCost`, `Meter.IneligibleReason`, `AnalysisPeriod.StartDate`, `AnalysisPeriod.EndDate`; `PeriodCostResult` maps [data-model.md](./data-model.md) `PeriodCost`)
- [X] T010 [P] Add `GapSummary`, `HalfHourConsumption`, `MatchedHalfHour`, `ExcludedHalfHour`, `MissingHalfHour`, and `PeriodCostResult` in `src/Octopus.TariffAnalyser/AgilePeriodCost/` citing [data-model.md](./data-model.md) `GapSummary.*`, `PeriodCost.NoPublishedRate`, `PeriodCost.MissingReadings`, `PeriodCost.EnergyChargePence`, `PeriodCost.StandingChargePence`, `PeriodCost.PeriodTotalPence`, `PeriodCost.IncludedKwh`, `PeriodCost.EffectiveAverageRatePencePerKwh`, `PeriodCost.IsIncomplete`, `PeriodCost.IsCredit`, `PeriodCost.DailyEnergyCostPence`, `PeriodCost.DailyIncludedKwh`, `PeriodCost.ShowEndDateUpdatingNote`, `PeriodCost.VatDisclaimer`, `HalfHourConsumption.RawKwh`, `HalfHourConsumption.RoundedKwh`
- [X] T011 [P] Declare `IAgilePeriodCalculator`, `IAnalysisPeriodPresets`, and `IAgilePeriodCostService` in `src/Octopus.TariffAnalyser/AgilePeriodCost/` per [contracts/agile-period-cost-application.md](./contracts/agile-period-cost-application.md)
- [X] T012 Implement `AnalysisPeriodPresets` in `src/Octopus.TariffAnalyser/AgilePeriodCost/AnalysisPeriodPresets.cs` for all `PresetKind` values (FR-003a; `EndDate <= yesterday` per [data-model.md](./data-model.md) `AnalysisPeriod.EndDate`)
- [X] T013 Implement UK half-hour enumeration and clock-change handling in `src/Octopus.TariffAnalyser/AgilePeriodCost/UkHalfHourSchedule.cs` (FR-002; half-hour start assigns UK calendar day)
- [X] T055 [P] Add BST spring/autumn clock-change tests for `UkHalfHourSchedule` in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/UkHalfHourScheduleClockChangeTests.cs` (spec US1 edge cases; constitution VIII)
- [X] T014 Implement `AgilePeriodCalculator` in `src/Octopus.TariffAnalyser/AgilePeriodCost/AgilePeriodCalculator.cs` applying FR-004–FR-011 and populating [data-model.md](./data-model.md) `PeriodCost.NoPublishedRate`, `PeriodCost.MissingReadings`, and other `PeriodCost` fields including full-period `DailyEnergyCostPence` / `DailyIncludedKwh` axes (FR-017)
- [X] T015 Implement single-agreement validation and `AgreementOverlap` detection in `src/Octopus.TariffAnalyser/AgilePeriodCost/AgreementCoverage.cs` using [data-model.md](./data-model.md) `TariffAgreement.TariffCode`, `TariffAgreement.ValidFrom`, `TariffAgreement.ValidTo`, `TariffAgreement.IsAgileImport` (FR-013; no silent clip)
- [X] T016 Implement Octopus SDK façade `IOctopusEnergyIntegration` (or equivalent) in `src/Octopus.TariffAnalyser/Octopus/` mapping to accounts, meters, agreements, consumption, and rates without leaking secrets (FR-022, constitution I)
- [X] T017 Implement `AgilePeriodCostService` orchestration skeleton in `src/Octopus.TariffAnalyser/AgilePeriodCost/AgilePeriodCostService.cs` wiring façade + calculator (method bodies completed in user story phases)
- [X] T018 Register core services in `src/Octopus.TariffAnalyser/DependencyInjection/ServiceCollectionExtensions.cs`
- [X] T019 Configure AppHost secret parameter `octopus-energy-api-key` and `OctopusEnergy__ApiKey` environment on the web project in `src/Octopus.TariffAnalyser.AppHost/AppHost.cs` per [research.md](./research.md) and [contracts/agile-period-cost-application.md](./contracts/agile-period-cost-application.md)
- [X] T020 Configure `src/Octopus.TariffAnalyser.Web/Program.cs` with ServiceDefaults, `AddOctopusEnergyClient`, and core DI extension

**Checkpoint**: Solution builds; calculator and presets are callable from tests; AppHost starts web with parameter binding (no UI features yet)

---

## Phase 3: User Story 1 - See what Agile actually cost (Priority: P1) 🎯 MVP

**Goal**: Household sees VAT-inclusive historical Agile period total, breakdown, gaps, presets, and toggleable daily chart for one eligible import meter over a valid single-agreement period (FR-001, FR-003–FR-017, FR-023).

**Independent Test**: With fixed half-hourly consumption and rate fixtures (no live API), pennies match FR-005–FR-011; UI shows period total, standing charge, average rate, daily chart defaulting to energy cost, VAT/historical labelling, and loading until complete (spec US1 independent test, SC-001, SC-005).

### Tests for User Story 1

- [X] T021 [P] [US1] Add calculator tests for FR-005 half-to-even kWh (1.005 → 1.00, 1.015 → 1.02) and FR-006 per-half energy charge pence in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCalculatorRoundingTests.cs`
- [X] T022 [P] [US1] Add calculator tests for FR-007/FR-008 penny rounding and negative totals (FR-009 credit) in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCalculatorMoneyTests.cs`
- [X] T023 [P] [US1] Add calculator tests for separate gap summaries and FR-011 display kWh ([data-model.md](./data-model.md) `GapSummary.CombinedExcludedKwh` two decimals) in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCalculatorGapTests.cs`
- [X] T024 [P] [US1] Add SC-002 fixture test (negative rate + unmatched half-hour) in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCalculatorReviewerFixtureTests.cs`
- [X] T025 [P] [US1] Add SC-005 test that sum of `PeriodCostResult.DailyEnergyCostPence` matches energy charge pennies in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCalculatorDailyTotalsTests.cs`
- [X] T026 [P] [US1] Add `AnalysisPeriodPresets` tests for rolling and calendar presets (FR-003a) in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AnalysisPeriodPresetsTests.cs`
- [X] T027 [P] [US1] Add agreement overlap tests returning `AgreementOverlap` without totals in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgreementCoverageTests.cs`
- [X] T056 [P] [US1] Add allow-list rejection tests for out-of-list `AccountNumber` / meter point in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCostServiceValidationTests.cs` (constitution VI)

### Implementation for User Story 1

- [X] T028 [US1] Complete `GetDefaultPeriodAsync` in `src/Octopus.TariffAnalyser/AgilePeriodCost/AgilePeriodCostService.cs` (FR-003, FR-014 default agreement rules; [data-model.md](./data-model.md) `AnalysisPeriod` default span max 12 months)
- [X] T058 [P] [US1] Add tests for past-only Agile default period selection when not on Agile today in `tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCostServiceDefaultPeriodTests.cs` (FR-003, FR-014; constitution VIII)
- [X] T029 [US1] Complete `GetPeriodCostAsync` in `src/Octopus.TariffAnalyser/AgilePeriodCost/AgilePeriodCostService.cs` (validate `AgilePeriodCostRequest` account/meter against allow-list from last successful lists per [contracts/agile-period-cost-application.md](./contracts/agile-period-cost-application.md); load consumption/rates, FR-013 overlap → error, invoke calculator, FR-024 determinism)
- [X] T030 [P] [US1] Add Tailwind v4 build and Blueprint static assets setup in `src/Octopus.TariffAnalyser.Web/` per [research.md](./research.md) and Blazor Blueprint `get_setup`
- [X] T031 [US1] Add `MainLayout.razor`, portal hosts (`BbPortalHost`, `BbToastProvider`, `BbDialogProvider`), and blocking `theme-init.js` in `src/Octopus.TariffAnalyser.Web/Components/Layout/` and `wwwroot/`
- [X] T032 [US1] Implement appearance control (System / Light / Dark) and `BbThemeSwitcher` in `src/Octopus.TariffAnalyser.Web/Components/Layout/AppearanceControls.razor` per [contracts/agile-period-cost-ui.md](./contracts/agile-period-cost-ui.md)
- [X] T033 [US1] Implement page state machine and loading coordinator per [data-model.md](./data-model.md) `UiSessionState` (`LoadingAccounts`, `LoadingMeters`, `LoadingCost`, `Ready`, `Failed`) in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/AgilePeriodCostPageState.cs` (FR-023)
- [X] T034 [US1] Implement `AgilePeriodCostPage.razor` route and hero/footer copy in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/AgilePeriodCostPage.razor` (FR-015, FR-018; render [data-model.md](./data-model.md) `PeriodCost.VatDisclaimer`)
- [X] T035 [US1] Implement period controls: `BbDateRangePicker`, yesterday cap (FR-002), and preset button group wired to `IAnalysisPeriodPresets` in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/PeriodControls.razor` (FR-003a; preserve dates on FR-013 failure)
- [X] T036 [US1] Implement result headline stat cards in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/PeriodCostSummary.razor` formatting [data-model.md](./data-model.md) `PeriodCost.PeriodTotalPence`, `PeriodCost.EnergyChargePence`, `PeriodCost.StandingChargePence`, `PeriodCost.IncludedKwh`, `PeriodCost.EffectiveAverageRatePencePerKwh`, and `PeriodCost.IsCredit` per FR-016/FR-010/FR-009
- [X] T037 [US1] Implement daily chart with cost/consumption toggle (single series, full date axis) in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/DailyPeriodChart.razor` (FR-017)
- [X] T038 [US1] Implement separate gap sections with 10-time cap and in-place **Show all** in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/GapSummaries.razor` binding [data-model.md](./data-model.md) `PeriodCost.NoPublishedRate` and `PeriodCost.MissingReadings` (`GapSummary.HalfHourCount`, `GapSummary.IntervalStarts` on each, FR-011)
- [X] T039 [US1] Implement end-date updating note and incomplete-period banner in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/IncompletePeriodNotice.razor` when [data-model.md](./data-model.md) `PeriodCost.ShowEndDateUpdatingNote` / `PeriodCost.IsIncomplete` (FR-012)
- [X] T040 [US1] Implement agreement overlap alert without headline money in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/AgreementOverlapAlert.razor` (FR-013)
- [X] T041 [US1] Implement cost-loading skeletons (`BbSkeleton`, `BbProgress`, shimmer status) in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/CostLoadingPlaceholder.razor` (FR-023; forbid partial £ totals)

**Checkpoint**: Eligible meter + valid period shows full cost UX; presets and chart work; overlap and gaps behave per spec; calculator tests pass

---

## Phase 4: User Story 2 - Tell accounts and meters apart (Priority: P2)

**Goal**: Customer can identify accounts by address and meters by everyday fuel labels; single-account defaults; gas/export and never-on-Agile handled clearly (FR-019–FR-021, FR-014 picker rules).

**Independent Test**: Two accounts at different addresses and one account with gas + import show address-forward account labels, plain fuel labels, auto-select when only one eligible import meter, and refusal messaging for gas/export (spec US2, SC-004).

### Implementation for User Story 2

- [X] T042 [US2] Complete `GetAccountsAsync` and `GetMetersAsync` in `src/Octopus.TariffAnalyser/AgilePeriodCost/AgilePeriodCostService.cs` populating [data-model.md](./data-model.md) `Account.DisplayAddress`, `Meter.FuelLabel`, `Meter.CanCostAgileImport`, `Meter.IsSelectableForAgileCost`, `Meter.IneligibleReason` (FR-014, FR-019, FR-020)
- [X] T043 [P] [US2] Add façade mapping tests for account address and meter fuel labels in `tests/Octopus.TariffAnalyser.Tests/Octopus/OctopusEnergyIntegrationMappingTests.cs` (NSubstitute `IOctopusEnergyClient`)
- [X] T044 [US2] Implement account selector with address-primary labels in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/AccountMeterSelectors.razor` (FR-019; show [data-model.md](./data-model.md) `Account.AccountNumber` with address; “No address available” when `Account.DisplayAddress` null)
- [X] T045 [US2] Implement meter selector with disabled never-on-Agile items, [data-model.md](./data-model.md) `Meter.PropertyAddress`, and secondary `Meter.MeterId` when needed in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/AccountMeterSelectors.razor` (FR-014, FR-020, FR-021)
- [X] T046 [US2] Implement auto-select when exactly one account and one eligible import meter in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/AgilePeriodCostPage.razor` `@code` (FR-021; labels remain visible)
- [X] T047 [US2] Implement gas/export and non-eligible meter explanation panel in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/WrongMeterKindNotice.razor` (FR-014, FR-020; no Agile cost run)
- [X] T057 [US2] When the chosen account has **zero** FR-014-eligible electricity import meters, show account-level explanation in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/NoEligibleAgileImportNotice.razor` and suppress period cost/chart (FR-021; align with `AgilePeriodCostErrorKind.NotAgileImport` messaging)
- [X] T048 [US2] Implement account/meter loading skeletons in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/SelectorLoadingPlaceholder.razor` (FR-023, SC-006)
- [X] T049 [US2] Wire selector changes to refresh meters and trigger default period + cost load in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/AgilePeriodCostPage.razor` (keep selected account context visible with result, FR-019)

**Checkpoint**: Multi-account/meter customers can choose confidently; single-account users land with sensible defaults; wrong meter kinds never show Agile totals

---

## Phase 5: Polish & Cross-Cutting Concerns

**Purpose**: Documentation, security hardening, and release readiness

- [X] T050 [P] Add XML documentation on public core APIs in `src/Octopus.TariffAnalyser/AgilePeriodCost/` per constitution IX and [contracts/agile-period-cost-application.md](./contracts/agile-period-cost-application.md)
- [X] T051 [P] Add FR-/SC- traceability comments on Blazor page and coordinator per [contracts/agile-period-cost-ui.md](./contracts/agile-period-cost-ui.md) traceability section
- [X] T052 Harden user-visible errors and retry actions in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/AgilePeriodCostPage.razor` mapping to [data-model.md](./data-model.md) `UserVisibleError.Message` (FR-022; no API key or consumption dump on failure)
- [X] T053 Run manual validation checklist in [quickstart.md](./quickstart.md) including SC-001 one-minute readability and FR-021 account empty eligibility; fix gaps found in `src/Octopus.TariffAnalyser.Web/` or core as needed
- [X] T054 Run `bash scripts/verify-no-em-dash.sh`, `dotnet format Octopus.TariffAnalyser.slnx`, Release build with `-warnaserror`, and `dotnet test` per [AGENTS.md](../../AGENTS.md)

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - start immediately
- **Foundational (Phase 2)**: Depends on Phase 1 - **blocks all user stories**
- **User Story 1 (Phase 3)**: Depends on Phase 2; delivers MVP costing UX (selectors may be minimal until US2)
- **User Story 2 (Phase 4)**: Depends on Phase 2; integrates with US1 page but independently testable via account/meter labelling and selection rules
- **Polish (Phase 5)**: Depends on desired user stories being complete

### User Story Dependencies

- **User Story 1 (P1)**: Requires foundational calculator, service cost path, and period UI; does not require US2 for penny logic tests
- **User Story 2 (P2)**: Requires foundational DTOs and service list methods; enriches the same page as US1 (implement after or in parallel once T017 exists, but complete selectors before calling R1 done)

### Within User Story 1

- Tests T021–T027 can run in parallel once T014–T015 exist
- T028–T029 before binding real results in T036–T041
- T030–T031 before Tailwind-dependent components (T034–T041)

### Parallel Opportunities

- Phase 1: T002–T005 in parallel after T001 (or scaffold all five projects together)
- Phase 2: T009–T011 parallel; T012–T016 and T055 parallel after DTOs/interfaces (T055 after T013)
- US1 tests T021–T027, T056 all parallel (T056 after T029)
- US1 UI T030 parallel with T028–T029
- US2: T043 parallel with T044
- Polish: T050–T051 parallel

---

## Parallel Example: User Story 1

```bash
# Calculator test files (after AgilePeriodCalculator exists):
tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCalculatorRoundingTests.cs
tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCalculatorMoneyTests.cs
tests/Octopus.TariffAnalyser.Tests/AgilePeriodCost/AgilePeriodCalculatorGapTests.cs

# UI components (after page shell and view models):
src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/PeriodCostSummary.razor
src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/DailyPeriodChart.razor
src/Octopus.TariffAnalyser.Web/Components/AgilePeriodCost/GapSummaries.razor
```

---

## Implementation Strategy

### MVP First (User Story 1 only)

1. Complete Phase 1 and Phase 2
2. Complete Phase 3 (US1), using temporary hard-coded account/meter IDs in dev if needed until US2 selectors land
3. Validate with unit tests and [quickstart.md](./quickstart.md) core cost checks
4. Add Phase 4 (US2) before treating R1 feature-complete for household users with multiple accounts

### Incremental Delivery

1. Setup + Foundational → deterministic calculator proven in tests
2. US1 → historical cost answer on screen for a known meter
3. US2 → safe account/meter discovery for real households
4. Polish → merge readiness

### Parallel Team Strategy

- Developer A: Phase 2 calculator + presets + tests (T012–T015, T021–T027)
- Developer B: Phase 1 + AppHost/Web host (T001–T007, T019–T020)
- Developer C (after T020): US1 Blazor result and chart (T034–T041)
- Developer D (after T009): US2 service list methods + selectors (T042, T044–T049)

---

## Notes

- Package versions are centralised in [Directory.Packages.props](../../Directory.Packages.props); do not add duplicate version pins in csproj files
- FR-025 exclusions remain out of scope; reject feature creep in review
- Presets and overlap behaviour must never silently clip customer dates (FR-013, FR-003a)
- Stop at any checkpoint to validate story independence before continuing

## Phase 6: Convergence

- [X] T059 Enable gas and electricity export meter selection in `AccountMeterSelectors.razor` (disable only never-on-Agile import rows per FR-014) so choosing them surfaces `WrongMeterKindNotice` without starting Agile cost per FR-014 / US2/AC4 (`contradicts`)

## Phase 7: Convergence

- [X] T060 Align Octopus client host registration docs with `Program.cs` manual `IOctopusEnergyClient` workaround for octopus-energy-dotnet#122: update [research.md](./research.md), [quickstart.md](./quickstart.md), and `AddAgilePeriodCostCore` XML in `src/Octopus.TariffAnalyser/DependencyInjection/ServiceCollectionExtensions.cs` so they no longer require `AddOctopusEnergyClient` where the workaround applies per T020 and plan Octopus boundary (`partial`)