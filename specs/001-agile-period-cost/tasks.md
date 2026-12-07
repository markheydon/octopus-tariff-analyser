---
description: "Task list for feature implementation"
---

# Tasks: Personal Agile Period Cost

**Input**: Design documents from `/specs/001-agile-period-cost/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: Calculator unit tests are required (plan.md implementation order; constitution III; quickstart SC-002). No bUnit or AppHost resource tests.

**Organization**: Tasks are grouped by user story so each story can be implemented and validated incrementally.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: User story label (US1, US2, US3)

## Path Conventions

Single solution at repository root: `src/`, `tests/`, per plan.md.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Solution layout, packages, and new projects for the Aspire-hosted Blazor app.

- [X] T001 Pin feature packages at latest stable in `Directory.Packages.props` (`OctopusEnergy.Client`, `BlazorBlueprint.Components`, `Aspire.AppHost.Sdk`, `Aspire.Hosting.AppHost`, and matching `Aspire.Hosting.*` for the web resource) per `research.md` section 8
- [X] T002 Add `OctopusEnergy.Client` package reference to `src/Octopus.TariffAnalyser/Octopus.TariffAnalyser.csproj`
- [X] T003 [P] Scaffold `src/Octopus.TariffAnalyser.ServiceDefaults/` with `AddServiceDefaults` pattern for the single web host per `contracts/aspire-resources.md`
- [X] T004 [P] Scaffold `src/Octopus.TariffAnalyser.Web/` Blazor Web App (`net10.0`) referencing the class library and ServiceDefaults
- [X] T005 Scaffold `src/Octopus.TariffAnalyser.AppHost/` Aspire AppHost (`net10.0`) per `contracts/aspire-resources.md`
- [X] T006 Register `Octopus.TariffAnalyser.Web`, `Octopus.TariffAnalyser.ServiceDefaults`, and `Octopus.TariffAnalyser.AppHost` in `Octopus.TariffAnalyser.slnx`
- [X] T007 [P] Add consumer Tailwind build for layout classes only (no `@source` BlazorBlueprint) under `src/Octopus.TariffAnalyser.Web/` per `research.md` section 7

**Checkpoint**: Solution builds with placeholder pages; no feature logic yet.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Pure domain types, Europe/London slot grid, money rules, and classification primitives. **Blocks all user stories.**

**⚠️ CRITICAL**: No user story UI or Octopus orchestration until this phase completes.

- [X] T008 [P] Add `AnalysisRequest` with `data-model.md` `Analysis request` fields (account number, MPAN and meter serial, start date, end date) and model validation: local dates only (no time-of-day), start on or before end (`FR-016`). Does not define `RejectedRange` report outcomes; T050 wires those to calculator guards.
- [X] T009 [P] Add report outcome and refusal enum or discriminated model matching `data-model.md` `Period cost report` outcomes in `src/Octopus.TariffAnalyser/Models/ReportOutcome.cs`
- [X] T010 [P] Add `ImportMeter` with `data-model.md` `Import meter.MPAN`, `Import meter.Serial number`, and `Import meter.Agreements` (tariff code, valid-from, valid-to per agreement row) in `src/Octopus.TariffAnalyser/Models/ImportMeter.cs`
- [X] T011 [P] Add `HalfHourSlot` per `data-model.md` `Half-hour slot` (`Local start`, `Consumption kWh`, `Rounded consumption` per FR-005, `Unit rate inc VAT`) in `src/Octopus.TariffAnalyser/Models/HalfHourSlot.cs`
- [X] T012 [P] Add `AgreementDay` per `data-model.md` `Agreement day` (`Date`, `Standing charge inc VAT`, `Rates complete`) in `src/Octopus.TariffAnalyser/Models/AgreementDay.cs`
- [X] T013 Add `PeriodCostReport` result type per `data-model.md` `Period cost report` fields (`Label`, `VAT basis`, `Coverage`, `Agreement`, `Priced consumption`, `Unpriced consumption`, `Energy cost`, `Standing charge`, `Period total`, `Effective average unit rate`, `Unmatched slots`) in `src/Octopus.TariffAnalyser/Models/PeriodCostReport.cs`
- [X] T014 Implement expected half-hour enumeration for inclusive `DateOnly` range using `OctopusEnergyTime.AssumeEuropeLondon`, including clock-change short and long days (`data-model.md` `Half-hour slot`, FR-012) in `src/Octopus.TariffAnalyser/Time/ExpectedHalfHourSlots.cs`
- [X] T015 Implement Agile import detection (`TariffCode.TryParse`, electricity, single register, `ProductCode` starts with `AGILE`) per `research.md` section 4 in `src/Octopus.TariffAnalyser/Tariffs/AgileTariffRules.cs`
- [X] T016 Implement half-to-even consumption rounding to 0.01 kWh (`data-model.md` `Half-hour slot.Rounded consumption`, FR-005) in `src/Octopus.TariffAnalyser/Money/ConsumptionRounding.cs`
- [X] T017 Implement period money aggregation: unrounded slot charges, once-rounded `Energy cost`, once-rounded `Standing charge`, `Period total` without further rounding, pounds display (`data-model.md` `Period cost report` energy and standing fields, FR-006) in `src/Octopus.TariffAnalyser/Money/PeriodMoneyCalculator.cs`
- [X] T018 Implement effective average unit rate from displayed energy cost and priced consumption, 2 dp half-to-even, not applicable when priced consumption is zero (`data-model.md` `Period cost report.Effective average unit rate`, FR-008) in `src/Octopus.TariffAnalyser/Money/EffectiveAverageUnitRate.cs`
- [X] T019 Implement slot classification (exactly one reading and one covering rate → priced; else unmatched; zero kWh with one rate → priced) per `data-model.md` `Half-hour slot` table in `src/Octopus.TariffAnalyser/Matching/HalfHourSlotClassifier.cs`
- [X] T020 Implement covering-rate count for `[ValidFrom, ValidTo)` overlap (not silent single pick) per `research.md` section 3 in `src/Octopus.TariffAnalyser/Matching/UnitRateCoverage.cs`
- [X] T021 [P] Add fixture builders for slots, rates, and standing charges (no live API) in `tests/Octopus.TariffAnalyser.Tests/TestData/AgilePeriodFixtures.cs`
- [X] T022 [P] Unit tests for `ConsumptionRounding` and `PeriodMoneyCalculator` penny rules (SC-002) in `tests/Octopus.TariffAnalyser.Tests/Money/PeriodMoneyCalculatorTests.cs`
- [X] T023 [P] Unit tests for `ExpectedHalfHourSlots` on a spring and autumn clock-change day in `tests/Octopus.TariffAnalyser.Tests/Time/ExpectedHalfHourSlotsTests.cs`
- [X] T024 Unit tests for `HalfHourSlotClassifier` ambiguous and zero-consumption cases in `tests/Octopus.TariffAnalyser.Tests/Matching/HalfHourSlotClassifierTests.cs`

**Checkpoint**: Library builds; foundational tests pass; no Octopus client in calculator code paths.

---

## Phase 3: User Story 1 - See what Agile cost for one period (Priority: P1) 🎯 MVP

**Goal**: For one import meter, one whole local date range, and one Agile agreement with every expected half-hour priced, produce historical inc-VAT consumption, energy cost, standing charge, period total, and effective average unit rate.

**Independent Test**: Known readings, unit rates, and daily standing charges for a complete period; independent recalculation matches energy cost, standing charge, and period total to the penny (spec.md US1).

### Implementation for User Story 1

- [X] T025 [US1] Implement `PeriodCostCalculator` orchestration for the `Complete` outcome: priced slots only, full standing charge sum per `data-model.md` `Agreement day.Standing charge inc VAT`, populate `PeriodCostReport` complete fields including `Period cost report.Agreement` (tariff code and covered dates) in `src/Octopus.TariffAnalyser/Pricing/PeriodCostCalculator.cs`
- [X] T026 [US1] Build `AgreementDay` rows and `Rates complete` checks per local date before pricing (`data-model.md` `Agreement day.Rates complete`) in `src/Octopus.TariffAnalyser/Pricing/AgreementDayBuilder.cs`
- [X] T027 [US1] Build daily unrounded energy bar series and day step-rate series from a complete or incomplete report without monthly, peak, or ranking totals (`data-model.md` `Presentation series`) in `src/Octopus.TariffAnalyser/Presentation/ReportChartSeries.cs`
- [X] T028 [P] [US1] Unit tests: complete March-style period, negative unit rate reduces energy cost, period total equals rounded energy plus rounded standing in `tests/Octopus.TariffAnalyser.Tests/Pricing/PeriodCostCalculatorCompleteTests.cs`
- [X] T029 [US1] Wire AppHost secret parameter `octopus-api-key` to `web` env `OCTOPUS_ENERGY_API_KEY` per `contracts/aspire-resources.md` in `src/Octopus.TariffAnalyser.AppHost/AppHost.cs` (confirm API with `aspire docs api` on the installed CLI before editing)
- [X] T030 [US1] Register `AddOctopusEnergyClient` and bind `OctopusEnergyClientOptions.ApiKey` from environment in `src/Octopus.TariffAnalyser.Web/Program.cs` (no key in `appsettings.json`)
- [X] T031 [US1] Call `AddServiceDefaults()` and configure Interactive Server render mode in `src/Octopus.TariffAnalyser.Web/Program.cs`
- [X] T032 [US1] Configure BlazorBlueprint host (`AddBlazorBlueprintComponents`, stylesheet order, `theme-init.js`, imports) per `contracts/ui-report.md` and `.agents/skills/blueprint-blazor/references/host-setup.md` in `src/Octopus.TariffAnalyser.Web/`
- [X] T033 [US1] Implement `AgilePeriodReportService` using viewer, account, consumption, and tariff rate SDK methods only (`research.md` section 3) through to `PeriodCostCalculator` for single-account, single-meter, single-Agile agreement, complete period in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs`
- [X] T034 [P] [US1] Create `SummaryFigure.razor` in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/SummaryFigure.razor`
- [X] T035 [P] [US1] Create `CostSummary.razor` with historical Agile label, VAT basis, `data-model.md` `Period cost report.Agreement`, standing charge with calendar day count (`FR-004`), and complete totals per `contracts/ui-report.md` in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/CostSummary.razor`
- [X] T054 [P] [US1] Create `RefusalAlert.razor` with `BbAlert` blocking copy shell per `contracts/ui-report.md` in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/RefusalAlert.razor` (US3 extends API and choice refusals later)
- [X] T036 [P] [US1] Create `DailyEnergyChart.razor` with `BbBarChart` and unrounded-daily caption in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/DailyEnergyChart.razor`
- [X] T037 [P] [US1] Create `DayRateChart.razor` with `BbLineChart` `CurveType.Step`, selected day defaulting to range start, step series of inc-VAT unit rate (p/kWh) with breaks on unmatched slots (not zero), plus priced kWh caption for that day per `contracts/ui-report.md` in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/DayRateChart.razor`
- [X] T038 [US1] Create `AgilePeriodPage.razor` composition: load single account and single meter when applicable, run report, bind charts and summary in `src/Octopus.TariffAnalyser.Web/Components/Pages/AgilePeriodPage.razor`
- [X] T039 [US1] Add minimal `ReportRequestForm.razor` for meter (when one) and `BbDateRangePicker` whole dates in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/ReportRequestForm.razor`
- [X] T040 [US1] Register route and layout chrome (`BbPortalHost`, `BbToastProvider`, `BbDialogProvider`) in `src/Octopus.TariffAnalyser.Web/Components/Layout/MainLayout.razor`

**Checkpoint**: MVP runnable via `aspire start`; quickstart scenario 1 (complete period) and chart checks pass manually.

---

## Phase 4: User Story 2 - See gaps instead of invented prices (Priority: P2)

**Goal**: List unmatched half-hours, exclude them from priced energy, show full standing charge with incomplete period total when partially priced; refuse entire range when any day lacks fully published rates; no period total when nothing prices.

**Independent Test**: Remove one reading or rate; report names the interval and does not present a complete period cost (spec.md US2).

### Implementation for User Story 2

- [X] T041 [US2] Extend `PeriodCostCalculator` for `Incomplete` outcome: populate `data-model.md` `Period cost report.Unpriced consumption`, partial `Energy cost`, full `Standing charge`, labelled incomplete `Period total` (FR-010, FR-007) in `src/Octopus.TariffAnalyser/Pricing/PeriodCostCalculator.cs`
- [X] T042 [US2] Implement `NoPricedHalfHour` outcome: gap list, no period total, no standing-charge-only total (FR-011, `data-model.md` fields when no half-hour is priced) in `src/Octopus.TariffAnalyser/Pricing/PeriodCostCalculator.cs`
- [X] T043 [US2] Implement `UnpublishedRates` before any cost: latest fully published end date logic (`data-model.md` `Agreement day`, FR-019); unpublished slots are not unmatched rows in `src/Octopus.TariffAnalyser/Pricing/UnpublishedRatesGate.cs`
- [X] T044 [P] [US2] Unit tests: one missing rate, all unmatched (including zero readings / standing-charge-only refusal), unpublished end day refusal (no gap table) in `tests/Octopus.TariffAnalyser.Tests/Pricing/PeriodCostGapsAndRefusalTests.cs`
- [X] T045 [US2] Map `UnpublishedRates` and `NoPricedHalfHour` outcomes in `AgilePeriodReportService` in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs`
- [X] T046 [US2] Create `UnmatchedIntervalTable.razor` (`BbDataTable`: local start, consumption when present, blank when no reading) in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/UnmatchedIntervalTable.razor`
- [X] T047 [US2] Update `CostSummary.razor` and `RefusalAlert.razor` (from T054) for incomplete badge copy per `contracts/ui-report.md`; depends on T054 before this task runs
- [X] T048 [US2] Update `AgilePeriodPage.razor` to show gap table, hide cost charts when no priced slot, and show unpublished-rates message without gap list in `src/Octopus.TariffAnalyser.Web/Components/Pages/AgilePeriodPage.razor`

**Checkpoint**: Quickstart scenarios 4, 5, and 6 pass manually; SC-003 and SC-005 behaviours visible in UI.

---

## Phase 5: User Story 3 - Refuse a blended total when the period is not one agreement (Priority: P3)

**Goal**: Stop without an Agile period total when multiple agreements overlap, tariff is not Agile, account or meter must be chosen, or date range is invalid; auto-select sole meter.

**Independent Test**: Cross-agreement range, non-Agile tariff, and multi-meter without choice each yield explanation and no total (spec.md US3).

### Implementation for User Story 3

- [X] T049 [US3] Implement agreement overlap resolution and `MultipleAgreements` / `NotAgile` outcomes (name each tariff and dates in range) using `AgileTariffRules` in `src/Octopus.TariffAnalyser/Pricing/AgreementScopeValidator.cs`
- [X] T050 [US3] Map failed `AnalysisRequest` validation (T008 whole-date and ordering rules) to `RejectedRange` outcome at calculator entry (`data-model.md` `Analysis request`, FR-016) in `src/Octopus.TariffAnalyser/Pricing/PeriodCostCalculator.cs`
- [X] T051 [P] [US3] Unit tests: two agreements in range, Economy 7 not Agile, invalid date range in `tests/Octopus.TariffAnalyser.Tests/Pricing/AgreementScopeValidatorTests.cs`
- [X] T052 [US3] Implement viewer account discovery, loadable-account filtering, property hints for pickers, and `NoAccounts` handling per `data-model.md` `Account choice` in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs`
- [X] T053 [US3] Implement import meter listing, `ChooseMeter` / `NoImportMeter`, and auto-select when exactly one import meter (FR-015) in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs`
- [X] T062 [US3] Extend `RefusalAlert.razor` for US3 blocking outcomes and API failure copy per `contracts/ui-report.md` in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/RefusalAlert.razor`
- [X] T055 [US3] Extend `ReportRequestForm.razor` with `BbSelect` for multiple accounts and meters, disabled submit until resolved in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/ReportRequestForm.razor`
- [X] T056 [US3] Wire refusal and choice flows on `AgilePeriodPage.razor` with loading skeleton so stale totals are not shown during a run; depends on T062 for refusal copy in `src/Octopus.TariffAnalyser.Web/Components/Pages/AgilePeriodPage.razor`
- [X] T057 [US3] Map SDK 401, 403, 404 and request exceptions to `ApiFailure` outcome without echoing the API key in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs`

**Checkpoint**: Quickstart scenarios 7, 8, and 9 pass manually; SC-004 satisfied.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Remove scaffolding, verify quality gates, align docs.

- [X] T058 [P] Remove `src/Octopus.TariffAnalyser/Placeholder.cs` and `tests/Octopus.TariffAnalyser.Tests/PlaceholderTests.cs` once feature code compiles
- [X] T059 Run `bash scripts/verify-no-em-dash.sh`, `dotnet format Octopus.TariffAnalyser.slnx --verify-no-changes`, Release build with `-warnaserror`, and `dotnet test` per `quickstart.md` automated check; confirm logs, fixtures, and docs do not persist customer account, meter, or consumption data (`FR-018`, constitution secrets constraint)
- [X] T060 Validate full `quickstart.md` scenario table manually and note any gaps in `specs/001-agile-period-cost/quickstart.md` only if checklist items fail
- [X] T061 [P] Ensure user-facing strings use UK English, state inc-VAT and not-a-bill labelling (FR-002, FR-003), and omit FR-017 deferred features across `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/`

---

## Phase 7: Convergence

**Purpose**: Close gaps found comparing the codebase to spec/plan after implement sign-off.

- [X] T063 [US3] Reload import meters when the user changes account in `ReportRequestForm` so scenario 8 shows the correct meter list before submit (`AgilePeriodPage.razor`, `ReportRequestForm.razor`)
- [X] T064 Re-run T060 manual `quickstart.md` scenario table with Aspire and a live Octopus key (`sv run` after `az login`); note any failures only in `quickstart.md`
- [X] T065 [US1] Add `ReportRunProgress.razor` for meter load and report-run feedback on `AgilePeriodPage.razor` per `contracts/ui-report.md`
- [X] T066 [P] [US3] Add `SupplyLabels` and `AccountChoice` display labels (property hints on pickers only) per `data-model.md` and FR-020 clarification

---

## Phase 8: Spec alignment (2026-12-05)

**Purpose**: Align `spec.md`, `plan.md`, `data-model.md`, `contracts/`, and `research.md` with the shipped codebase so `/speckit-converge` does not treat working behaviour as missing work.

- [X] T067 Reconcile spec artifacts with implementation (property picker hints, form-based account/meter choice, chart visibility rule, loadable-account filtering, package pins, `AppHost.cs`)

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Phase 1 (library package reference at minimum); **blocks all user stories**.
- **User Story 1 (Phase 3)**: Depends on Phase 2; delivers MVP (Aspire + complete report UI).
- **User Story 2 (Phase 4)**: Depends on Phase 2 and US1 (`RefusalAlert` from T054 before T047); integrates with US1 page and calculator.
- **User Story 3 (Phase 5)**: Depends on Phase 2; can parallelise service validation with US2 after US1, but page wiring is sequential.
- **Polish (Phase 6)**: Depends on Phases 3–5 (or MVP-only stop after Phase 3 plus partial polish).

### User Story Dependencies

- **US1 (P1)**: No dependency on US2/US3; needs Foundational complete.
- **US2 (P2)**: Extends calculator and page from US1; independently testable via unit tests without UI.
- **US3 (P3)**: Extends service and form; independently testable via unit tests; UI refusal paths complement US1/US2.

### Within Each User Story

- Calculator and gate logic before web service mapping.
- Web service before page composition.
- Leaf Blazor components [P] before page integration.

### Parallel Opportunities

- Phase 1: T003, T004, T007 in parallel after T001.
- Phase 2: T008–T012, T021–T023 in parallel; T019–T020 after T011.
- Phase 3: T034–T037 and T054 in parallel; T029–T032 infrastructure can parallelise with T025–T028 if two contributors.
- Phase 4–5: Unit test tasks marked [P] parallel with each other.

---

## Parallel Example: User Story 1

```bash
# Models and presentation (foundational) already done - launch US1 UI leaves together:
# T034 SummaryFigure.razor
# T035 CostSummary.razor
# T054 RefusalAlert.razor
# T036 DailyEnergyChart.razor
# T037 DayRateChart.razor

# Meanwhile, another developer:
# T028 PeriodCostCalculatorCompleteTests.cs
# T033 AgilePeriodReportService.cs (after T025–T026)
```

---

## Parallel Example: Foundational

```bash
# Domain models in parallel:
# T008 AnalysisRequest.cs
# T010 ImportMeter.cs
# T011 HalfHourSlot.cs
# T012 AgreementDay.cs

# Tests in parallel after money types:
# T022 PeriodMoneyCalculatorTests.cs
# T023 ExpectedHalfHourSlotsTests.cs
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup.
2. Complete Phase 2: Foundational (critical).
3. Complete Phase 3: User Story 1.
4. **STOP and VALIDATE**: `dotnet test` and quickstart scenario 1 (and chart checks).
5. Demo via Aspire dashboard.

### Incremental Delivery

1. Setup + Foundational → trustworthy calculator.
2. Add US1 → complete Agile period report (MVP).
3. Add US2 → honest gaps and unpublished-day refusal.
4. Add US3 → agreement and meter guardrails.
5. Polish → CI commands and quickstart sign-off.

### Parallel Team Strategy

1. Team completes Setup + Foundational together.
2. After Foundational:
   - Developer A: US1 calculator tests + `PeriodCostCalculator` complete path.
   - Developer B: Aspire, Web host, BlazorBlueprint setup (T029–T032).
   - Developer C: US2/US3 calculator extensions and tests (after T025 base exists).
3. Integrate on `AgilePeriodPage.razor` last per story.

---

## Notes

- Do not unit-test AppHost resource modelling (`AGENTS.md`).
- Do not read or render bills, payments, or contact fields (FR-020).
- Package adds require human instruction per `AGENTS.md`; Phase 1 T001 assumes implementer has approval for this slice.
- `[P]` tasks touch different files; page files (e.g. `AgilePeriodPage.razor`) should have one owner per integration step.
- Commit after each phase checkpoint; optional `/speckit-git-commit` after this file is generated.

---

## Phase 9: Convergence

**Purpose**: Close gaps between `spec.md` (2026-12-05 clarifications) and the shipped UI and discovery layer.

- [X] T068 Replace per-slot `UnmatchedIntervalTable` on `AgilePeriodPage.razor` with summary-only gap copy (unmatched half-hour count and unpriced consumption) and update `NoPricedHalfHour` messages so nothing invites a slot list per FR-010, US2, and SC-003 (`contradicts`)
- [X] T069 Add `UnmatchedHalfHourCount` to `PeriodCostReport`, populate it in `PeriodCostCalculator`, and show it in `CostSummary.razor` (and gap refusals) alongside unpriced consumption per FR-010 (`partial`)
- [X] T070 Implement agreement-bounded selectable dates on `ReportRequestForm` (whole days inside one Agile import agreement on the chosen meter, max end on latest fully published rates day, no cross-agreement range) using meter context from `AgilePeriodReportService` per FR-021 and SC-007 (`missing`)
- [X] T071 Wire `BbDateRangePicker` presets to FR-021 rules (`last 7 days` ends yesterday or latest published without today; `last 30 days`, `this month`, and `this year` include today only when fully published; omit `last 7 days` when its end is before agreement start) per FR-021 and US1 (`missing`)
- [X] T072 Extend account and meter discovery and `ReportRequestForm` to list every viewer-visible meter (including gas), add fuel type to labels when more than one meter is listed, mark meters without any Agile import agreement history as visible but not selectable, and keep ended Agile meters selectable per FR-015, FR-020, and SC-008 (`missing`)
- [X] T073 Auto-select and submit guards must use only selectable accounts and meters; when none are selectable, refuse with copy that no Agile import agreement is available instead of generic `NoImportMeter` / silent run per FR-015 and US3/AC7 (`partial`)

---

## Phase 10: Convergence

**Purpose**: Close gaps found in convergence cycle 2 after Phase 9 (T068–T073).

- [X] T074 Show every viewer-visible account and meter in `ReportRequestForm` when discovery returns `NoAgileImportAgreement` (remove the `AgilePeriodPage` branch that hides the form; include the single-account and single-meter cases, not only `Count > 1` pickers) per FR-015, US3/AC7, and SC-008 (`contradicts`)
- [X] T075 Add unit tests for `ReportDateBounds` and `ReportDatePresetBuilder` covering FR-021 preset end dates (`Last 7 days`, `Last 30 days`, agreement start shortening, omit when before agreement) per Constitution III and SC-007 (`partial`)
- [X] T076 Remove unused `UnmatchedIntervalTable.razor` now that the priced report uses summary-only gap copy per FR-010 (`unrequested`)