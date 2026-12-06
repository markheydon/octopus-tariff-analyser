---
description: "Task list for feature implementation"
---

# Tasks: Personal Agile Period Cost

**Input**: Design documents from `/specs/001-agile-period-cost/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: Calculator and `ReportChartSeries` unit tests are required (plan.md, constitution III, quickstart SC-002 and SC-009). No bUnit or AppHost resource tests.

**Status**: Phases 1–17 are implemented. Fast agreement date bounds (Phase 16) replace the interim "Choose dates" / `TariffRates` picker path. Automated quality gates (T109) pass. Full manual `quickstart.md` sign-off with a live API key (T110, scenarios 6 and 10–13) remains for the owner.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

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
- [X] T010 [P] Add `ImportMeter` for pricing with MPAN, serial number, and agreements (tariff code, valid-from, valid-to per agreement row); the customer-facing row shape is `data-model.md` `Meter on the request form` (T077) in `src/Octopus.TariffAnalyser/Models/ImportMeter.cs`
- [X] T011 [P] Add `HalfHourSlot` per `data-model.md` `Half-hour slot` (`Local start`, `Consumption kWh`, `Rounded consumption` per FR-005, `Unit rate inc VAT`) in `src/Octopus.TariffAnalyser/Models/HalfHourSlot.cs`
- [X] T012 [P] Add `AgreementDay` per `data-model.md` `Agreement day` (`Date`, `Standing charge inc VAT`, `Rates complete`) in `src/Octopus.TariffAnalyser/Models/AgreementDay.cs`
- [X] T013 Add `PeriodCostReport` result type per `data-model.md` `Period cost report` fields (`Label`, `VAT basis`, `Coverage`, `Agreement`, `Priced consumption`, `Unpriced consumption`, `Energy cost`, `Standing charge`, `Period total`, `Effective average unit rate`). Interim slot-detail properties on this type are internal series input only until T070 adds `Period cost report.Unmatched count` and T076 removes customer-facing half-hour lists (FR-010) in `src/Octopus.TariffAnalyser/Models/PeriodCostReport.cs`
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

**Goal**: For one import meter, one whole local date range, and one Agile agreement with every expected half-hour priced, produce historical inc-VAT consumption, energy cost, standing charge, period total, effective average unit rate, and the period unit-rate view (one row per date).

**Independent Test**: Known readings, unit rates, and daily standing charges for a complete period; independent recalculation matches energy cost, standing charge, and period total to the penny; every date shows aligned energy bar and half-hour rate line without a day picker (spec.md US1).

### Implementation for User Story 1

- [X] T025 [US1] Implement `PeriodCostCalculator` orchestration for the `Complete` outcome: priced slots only, full standing charge sum per `data-model.md` `Agreement day.Standing charge inc VAT`, populate `PeriodCostReport` complete fields including `Period cost report.Agreement` (tariff code and covered dates) in `src/Octopus.TariffAnalyser/Pricing/PeriodCostCalculator.cs`
- [X] T026 [US1] Build `AgreementDay` rows and `Rates complete` checks per local date before pricing (`data-model.md` `Agreement day.Rates complete`) in `src/Octopus.TariffAnalyser/Pricing/AgreementDayBuilder.cs`
- [X] T027 [US1] Build daily unrounded energy bar series and day step-rate series from a complete or incomplete report without monthly, peak, or ranking totals (`data-model.md` `Presentation series`) in `src/Octopus.TariffAnalyser/Presentation/ReportChartSeries.cs` (superseded for UI by T068–T074 in Phase 9)
- [X] T028 [P] [US1] Unit tests: complete March-style period, negative unit rate reduces energy cost, period total equals rounded energy plus rounded standing in `tests/Octopus.TariffAnalyser.Tests/Pricing/PeriodCostCalculatorCompleteTests.cs`
- [X] T029 [US1] Wire AppHost secret parameter `octopus-api-key` to `web` env `OCTOPUS_ENERGY_API_KEY` per `contracts/aspire-resources.md` in `src/Octopus.TariffAnalyser.AppHost/AppHost.cs` (confirm API with `aspire docs api` on the installed CLI before editing)
- [X] T030 [US1] Register `AddOctopusEnergyClient` and bind `OctopusEnergyClientOptions.ApiKey` from environment in `src/Octopus.TariffAnalyser.Web/Program.cs` (no key in `appsettings.json`)
- [X] T031 [US1] Call `AddServiceDefaults()` and configure Interactive Server render mode in `src/Octopus.TariffAnalyser.Web/Program.cs`
- [X] T032 [US1] Configure BlazorBlueprint host (`AddBlazorBlueprintComponents`, stylesheet order, `theme-init.js`, imports) per `contracts/ui-report.md` and `.agents/skills/blueprint-blazor/references/host-setup.md` in `src/Octopus.TariffAnalyser.Web/`
- [X] T033 [US1] Implement `AgilePeriodReportService` using viewer, account, consumption, and tariff rate SDK methods only (`research.md` section 3) through to `PeriodCostCalculator` for single-account, single-meter, single-Agile agreement, complete period in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs`
- [X] T034 [P] [US1] Create `SummaryFigure.razor` in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/SummaryFigure.razor`
- [X] T035 [P] [US1] Create `CostSummary.razor` with historical Agile label, VAT basis, `data-model.md` `Period cost report.Agreement`, standing charge with calendar day count (`FR-004`), and complete totals per `contracts/ui-report.md` in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/CostSummary.razor`
- [X] T054 [P] [US1] Create `RefusalAlert.razor` with `BbAlert` blocking copy shell per `contracts/ui-report.md` in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/RefusalAlert.razor` (US3 extends API and choice refusals later)
- [X] T036 [P] [US1] Create `DailyEnergyChart.razor` with `BbBarChart` and unrounded-daily caption in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/DailyEnergyChart.razor` (remove from page in T076)
- [X] T037 [P] [US1] Create `DayRateChart.razor` with `BbLineChart` `CurveType.Step`, selected day defaulting to range start, step series of inc-VAT unit rate (p/kWh) with breaks on unmatched slots (not zero), plus priced kWh caption for that day per legacy UI (remove from page in T076)
- [X] T038 [US1] Create `AgilePeriodPage.razor` composition: load single account and single meter when applicable, run report, bind charts and summary in `src/Octopus.TariffAnalyser.Web/Components/Pages/AgilePeriodPage.razor` (revise in T074, T079)
- [X] T039 [US1] Add minimal `ReportRequestForm.razor` for meter (when one) and `BbDateRangePicker` whole dates in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/ReportRequestForm.razor` (extend in Phase 10)
- [X] T040 [US1] Register route and layout chrome (`BbPortalHost`, `BbToastProvider`, `BbDialogProvider`) in `src/Octopus.TariffAnalyser.Web/Components/Layout/MainLayout.razor`

**Checkpoint**: MVP runnable via `aspire start`; quickstart scenario 1 passes after Phase 9 period view lands.

---

## Phase 4: User Story 2 - See gaps instead of invented prices (Priority: P2)

**Goal**: Show unmatched half-hour count and unpriced consumption (not a half-hour list); exclude unmatched intervals from priced energy; full standing charge with incomplete period total when partially priced; refuse entire range when any day lacks fully published rates; no period total when nothing prices; gaps in the period unit-rate line.

**Independent Test**: Remove one reading or rate; report shows count and unpriced consumption, does not list the interval, and does not present a complete period cost (spec.md US2).

### Implementation for User Story 2

- [X] T041 [US2] Extend `PeriodCostCalculator` for `Incomplete` outcome: populate `data-model.md` `Period cost report.Unpriced consumption`, partial `Energy cost`, full `Standing charge`, labelled incomplete `Period total` (FR-010, FR-007) in `src/Octopus.TariffAnalyser/Pricing/PeriodCostCalculator.cs`
- [X] T042 [US2] Implement `NoPricedHalfHour` outcome: internal unmatched slot enumeration for calculator outcomes only (no customer half-hour list; FR-010), no period total, no standing-charge-only total (FR-011, `data-model.md` fields when no half-hour is priced) in `src/Octopus.TariffAnalyser/Pricing/PeriodCostCalculator.cs`
- [X] T043 [US2] Implement `UnpublishedRates` before any cost: latest fully published end date logic (`data-model.md` `Agreement day`, FR-019); unpublished slots are not unmatched rows in `src/Octopus.TariffAnalyser/Pricing/UnpublishedRatesGate.cs`
- [X] T044 [P] [US2] Unit tests: one missing rate, all unmatched (including zero readings / standing-charge-only refusal), unpublished end day refusal (no gap table) in `tests/Octopus.TariffAnalyser.Tests/Pricing/PeriodCostGapsAndRefusalTests.cs`
- [X] T045 [US2] Map `UnpublishedRates` and `NoPricedHalfHour` outcomes in `AgilePeriodReportService` in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs`
- [X] T046 [US2] Create `UnmatchedIntervalTable.razor` (`BbDataTable`: local start, consumption when present, blank when no reading) in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/UnmatchedIntervalTable.razor` (remove in T076)
- [X] T047 [US2] Update `CostSummary.razor` and `RefusalAlert.razor` (from T054) for incomplete badge copy per `contracts/ui-report.md`; depends on T054 before this task runs
- [X] T048 [US2] Update `AgilePeriodPage.razor` to show gap table, hide cost charts when no priced slot, and show unpublished-rates message without gap list in `src/Octopus.TariffAnalyser.Web/Components/Pages/AgilePeriodPage.razor` (superseded by T074–T076)

**Checkpoint**: Quickstart scenarios 4, 5, and 6 pass after Phase 9–10; SC-003 and SC-005 behaviours visible in UI.

---

## Phase 5: User Story 3 - Refuse a blended total when the period is not one agreement (Priority: P3)

**Goal**: Stop without an Agile period total when multiple agreements overlap, tariff is not Agile, account or meter must be chosen, or date range is invalid; show every account and meter with Agile selectability rules.

**Independent Test**: Cross-agreement range, non-Agile tariff, and multi-meter without choice each yield explanation and no total; gas and never-Agile meters are visible and not selectable (spec.md US3).

### Implementation for User Story 3

- [X] T049 [US3] Implement agreement overlap resolution and `MultipleAgreements` / `NotAgile` outcomes (name each tariff and dates in range) using `AgileTariffRules` in `src/Octopus.TariffAnalyser/Pricing/AgreementScopeValidator.cs`
- [X] T050 [US3] Map failed `AnalysisRequest` validation (T008 whole-date and ordering rules) to `RejectedRange` outcome at calculator entry (`data-model.md` `Analysis request`, FR-016) in `src/Octopus.TariffAnalyser/Pricing/PeriodCostCalculator.cs`
- [X] T051 [P] [US3] Unit tests: two agreements in range, Economy 7 not Agile, invalid date range in `tests/Octopus.TariffAnalyser.Tests/Pricing/AgreementScopeValidatorTests.cs`
- [X] T052 [US3] Implement viewer account discovery, loadable-account filtering, property hints for pickers, and `NoAccounts` handling per `data-model.md` `Account choice` in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs` (extend in T077–T078)
- [X] T053 [US3] Implement import meter listing, `ChooseMeter` / `NoImportMeter`, and auto-select when exactly one import meter (baseline import-electricity only; FR-015 / SC-008 compliance requires T077–T079) in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs`
- [X] T062 [US3] Extend `RefusalAlert.razor` for US3 blocking outcomes and API failure copy per `contracts/ui-report.md` in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/RefusalAlert.razor`
- [X] T055 [US3] Extend `ReportRequestForm.razor` with `BbSelect` for multiple accounts and meters, disabled submit until resolved in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/ReportRequestForm.razor` (extend in T081)
- [X] T056 [US3] Wire refusal and choice flows on `AgilePeriodPage.razor` with loading skeleton so stale totals are not shown during a run; depends on T062 for refusal copy in `src/Octopus.TariffAnalyser.Web/Components/Pages/AgilePeriodPage.razor`
- [X] T057 [US3] Map SDK 401, 403, 404 and request exceptions to `ApiFailure` outcome without echoing the API key in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs`

**Checkpoint**: Quickstart scenarios 7, 8, and 9 pass after Phase 10; SC-004 satisfied.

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

**Note**: T067 predates the 2026-12-06 target UI in this spec; Phases 9–11 close that delta.

- [X] T067 Reconcile spec artifacts with implementation (property picker hints, form-based account/meter choice, chart visibility rule, loadable-account filtering, package pins, `AppHost.cs`)

---

## Phase 9: Period unit-rate view and gap summary (2026-12-06 spec) 🎯

**Purpose**: Replace chosen-day charts and the unmatched-interval table with `PeriodUnitRateView` / `PeriodDayRateRow` and summary gap figures per FR-022 and FR-010. Aspire graph unchanged.

**Independent test**: Quickstart scenarios 1–5 period-view checks; library tests for `ReportChartSeries` (SC-009).

- [X] T068 [US1] Extend `ReportChartSeries` to build one `PeriodDayRateRow` per date with `data-model.md` `Presentation series.Date`, `Presentation series.Unrounded energy cost pounds`, and `Presentation series.Rate points` (elapsed minutes from local midnight, null rate as gap, omit slots that did not occur, shared energy and rate scale helpers, X maximum 1500 on long clock-change days) in `src/Octopus.TariffAnalyser/Presentation/ReportChartSeries.cs`
- [X] T069 [P] [US1] Unit tests: one row per date; bar pounds equal sum of unrounded priced charges; null rate on unmatched slot; no point when slot did not occur; negative rate preserved; empty series when report has no `Period cost report` period total in `tests/Octopus.TariffAnalyser.Tests/Presentation/ReportChartSeriesTests.cs`
- [X] T070 [US2] Add `data-model.md` `Period cost report.Unmatched count` to `PeriodCostReport` and populate it in `src/Octopus.TariffAnalyser/Pricing/PeriodCostCalculator.cs`; keep detailed slot lists on `AgilePeriodRunResult` only for series building, not for customer tables (FR-010)
- [X] T071 [P] [US1] Create `PeriodDayRateRow.razor` (date label, one-bar `BbBarChart`, small `BbLineChart` with `CurveType.Step`, `ShowDots="false"`, `EnableAnimations="false"`, shared scale parameters) per `contracts/ui-report.md` in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/PeriodDayRateRow.razor`
- [X] T072 [US1] Create `PeriodUnitRateView.razor` (caption for unrounded daily bars versus once-rounded energy cost, one row per date, no day picker) in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/PeriodUnitRateView.razor`
- [X] T073 [US1] Replace `DailyBars` / day-picker wiring in `AgilePeriodRunResult` and `AgilePeriodReportService.cs` with period unit-rate rows built from priced or incomplete runs only when `Period cost report` has a period total in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodRunResult.cs`
- [X] T074 [US1] Update `AgilePeriodPage.razor`: remove `_selectedChartDay` and day-picker state; show `PeriodUnitRateView` whenever `PeriodTotalPounds` is present (including all-zero energy); hide view on refusals and `NoPricedHalfHour` in `src/Octopus.TariffAnalyser.Web/Components/Pages/AgilePeriodPage.razor`
- [X] T075 [US2] Update `CostSummary.razor` to show `data-model.md` `Period cost report.Unmatched count` whenever any expected half-hour is unmatched and `data-model.md` `Period cost report.Unpriced consumption` including 0.00 kWh when unmatched slots have no reading (FR-010) in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/CostSummary.razor`
- [X] T076 [P] [US2] Remove `DailyEnergyChart.razor`, `DayRateChart.razor`, and `UnmatchedIntervalTable.razor` from the page and delete the components when unused under `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/`

**Checkpoint**: Quickstart scenarios 1–5 manual period-view checks pass; `dotnet test` includes T069.

---

## Phase 10: Request form alignment (FR-015, FR-021)

**Purpose**: Every visible account and meter, Agile selectability, fuel labels, agreement-bounded dates, custom presets, and no cross-agreement ranges.

**Independent test**: Quickstart scenarios 6, 8, 10, and 11 (SC-007, SC-008).

- [X] T077 [US3] Add request-form meter model fields per `data-model.md` `Meter on the request form` (`Fuel label`, `Selectable`, agreements for windowing) and map every meter point from `Accounts.GetAsync` (electricity, gas, export) in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs` and `src/Octopus.TariffAnalyser/Models/ImportMeter.cs` or a dedicated `RequestFormMeter` type in `src/Octopus.TariffAnalyser.Web/Services/`
- [X] T078 [US3] Mark account rows selectable only when the account has at least one meter that has ever had an Agile import agreement; show all loadable accounts per `data-model.md` `Account choice` transitions in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs`
- [X] T079 [US3] Update `AgilePeriodPage.razor` and `ReportRequestForm.razor`: auto-select only when exactly one selectable account or meter; disabled options for never-Agile rows; explain when none selectable and block submit (`FR-015`) in `src/Octopus.TariffAnalyser.Web/Components/Pages/AgilePeriodPage.razor`
- [X] T080 [US1] Implement agreement window and latest-fully-published-day helpers (rates-complete per `data-model.md` `Agreement day.Rates complete`, single-agreement bounds, cross-agreement rejection) for the date picker in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodDateWindow.cs` (or extend an existing service)
- [X] T081 [US1] Configure `ReportRequestForm.razor` `BbDateRangePicker` with `MinDate`, `MaxDate`, `DisabledDates`, custom `DateRangeQuickPick` presets per `research.md` section 5 and FR-021 (no built-in `Last7Days`; custom last 7 / 30 / this month / this year) in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/ReportRequestForm.razor`
- [X] T082 [P] [US1] Unit tests for custom preset end dates and published-day trimming (yesterday versus latest fully published, agreement start shortening) in `tests/Octopus.TariffAnalyser.Tests/Services/AgilePeriodDateWindowTests.cs` (colocate `AgilePeriodDateWindow` with T080 under `Octopus.TariffAnalyser` if the helpers are pure library code)

**Checkpoint**: Date control matches SC-007; meter list matches SC-008.

---

## Phase 11: Polish after 2026-12-06 implementation

**Purpose**: Re-verify quality gates and quickstart after UI and form changes.

- [X] T083 Run `bash scripts/verify-no-em-dash.sh`, `dotnet format Octopus.TariffAnalyser.slnx --verify-no-changes`, Release build with `-warnaserror`, and `dotnet test` per `quickstart.md` automated check
- [X] T084 Re-run full `quickstart.md` scenario table (including period-view checks on scenario 1, preset checks 10–11, and a manual SC-001 spot check for a long complete period up to 366 days); note failures only in `specs/001-agile-period-cost/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Phase 1; **blocks all user stories**.
- **Phases 3–15**: Delivered (stories, period view, FR-015, interim FR-023 and rate-catalogue picker).
- **Phase 16**: Depends on Phase 14 first paint (T089–T090). **Blocks** FR-021 fast bounds, SC-007, and SC-010 sign-off.
- **Phase 17**: Depends on Phase 16.

### User Story Dependencies (remaining work)

- **US1 (P1)**: T099–T108, T109–T110 for agreement-only date control and read schedule through report run.
- **US2 (P2)**: No open tasks (gaps and refusals delivered in Phases 4 and 9). Scenario 6 re-validated in T110 after Phase 16.
- **US3 (P3)**: T105 keeps auto-select without tariff reads; T107 covers unknown agreement dates.

### Within Phase 16

- T099 before T100, T102, T103 (bounds model before presets and web factory).
- T100 before T101 (preset behaviour under test).
- T102–T104 before T105–T107 (context shape before page and form).
- T105 serial with T106 on shared `AgilePeriodPage.razor` / `ReportRequestForm.razor` edits.

### Parallel Opportunities

- **Phase 16**: T099 parallel with T101 after T100 is drafted; T109 after Phase 16 completes.
- **Phase 17**: T109 before T110.

---

## Parallel Example: Phase 16

```bash
# Library bounds and presets:
# T099 AgilePeriodDateBounds
# T100 AgilePeriodDateWindow preset refactor
# T101 unit tests (parallel after T100)

# Web (serialise page + form):
# T102 BuildDatePickerContext sync
# T103 remove LoadDatePickerContextAsync
# T104 trim AgilePeriodDatePickerContext
# T105 AgilePeriodPage meter → context
# T106 ReportRequestForm immediate picker
# T107 unknown bounds UX

# T108 plan status; then T109 → T110 polish
```

---

## Implementation Strategy

### MVP (remaining)

1. Complete **Phase 16** (fast date bounds): validate quickstart **scenarios 12 and 13** before the wider manual table if time is tight.
2. **Phase 17**: automated gates and full quickstart table.

### Suggested execution order (plan.md)

1. T099 → T100 → T101 (library bounds and tests).
2. T102 → T103 → T104 (`AgilePeriodReportService` and context type).
3. T105 → T106 → T107 (page and form).
4. T108 (plan status).
5. T109 → T110 (polish).

### Incremental delivery

- After Phase 16 only: FR-021 fast bounds and FR-023 read schedule; calculator and period view unchanged.
- After Phase 17: merge-ready against SC-007 and SC-010.

---

## Constrained-field coverage (Phase 16)

| `data-model.md` field or row | Task IDs |
| --- | --- |
| `Date bounds.Known` | T099, T107 |
| `Date bounds.Min date` | T099, T107 |
| `Date bounds.Max date` | T099, T107 |
| `Date bounds.Disabled dates` | T099, T107 |
| `Date bounds.Not known in time` | T099, T107 |
| Read schedule: meter selection builds bounds, date open reads nothing | T105, T106 |
| Read schedule: report run reads consumption, rates, standing charges | T103 (confirms unchanged `RunReportAsync`) |

## Notes

- Do not unit-test AppHost resource modelling (`AGENTS.md`).
- Do not read or render bills, payments, or address or fuel on the priced report (FR-020).
- `[P]` tasks touch different files; serialise edits to `AgilePeriodPage.razor` and `ReportRequestForm.razor`.
- Fetch BlazorBlueprint `BbButton` and date-picker docs before T092 (`contracts/ui-report.md`).

## Phase 12: Convergence

- [X] T085 Sum unpriced consumption from half-to-even rounded kWh on unmatched slots that have a reading (use `RoundedConsumptionKwh`, not raw `ConsumptionKwh`) in `PeriodCostCalculator` for `Incomplete` and `NoPricedHalfHour`, add a unit test where raw and rounded differ, and re-run calculator tests per FR-010 (`data-model.md` `Period cost report.Unpriced consumption`, Constitution III) (`partial`)
- [X] T086 In `AgilePeriodReportService.LoadDatePickerContextAsync`, build published-rate completeness across every Agile import agreement on the meter (fetch unit rates per distinct tariff code for the scan window, or equivalent), not only `agileAgreements[0]`, so selectable bounds and disabled dates are correct when a meter has had more than one sequential Agile agreement per FR-021 and US3/AC1 (`partial`)
- [X] T087 Remove unused `ReportChartSeries.BuildDailyEnergyBars`, `BuildDayRateSeries`, and their records if nothing references them, or document why they remain; keep `BuildPeriodUnitRateView` as the only customer-facing series API per plan.md and FR-017 (`unrequested`)

## Phase 13: Convergence

- [X] T088 Clamp or omit every `BbDateRangePicker` preset factory in `AgilePeriodReportService.BuildPresets` (including built-in Yesterday and Last month) so offered ranges satisfy `AgilePeriodDateWindow.RangeWithinSingleAgileAgreement`; when the bound `DateRange` in `ReportRequestForm` fails `RangeIsValid`, clear or clamp it so a cross-agreement selection is not left on the control; add boundary unit tests per FR-021, SC-007, and US3/AC1 (`partial`)

---

## Phase 14: Deferred Octopus reads (FR-023, SC-010) - partial

**Purpose**: Paint the request form before any Octopus read finishes; load accounts and meters after first view. **T091–T094 are superseded by Phase 16** (fast date bounds: no `TariffRates` for the calendar). Consumption, unit rates, and standing charges stay on report run only.

**Independent test**: Quickstart scenario 12 first half: form visible while accounts load; automatic selection does not read `TariffRates`. Scenario 12 second half and scenario 13 complete after Phase 16.

- [X] T089 [US1] Refactor `AgilePeriodPage.razor` so the first interactive render shows `ReportRequestForm` without awaiting Octopus; start `DiscoverAccountsAsync` in `OnAfterRenderAsync` when `firstRender` is true (not in `OnInitializedAsync`); remove the initializing skeleton that hides the form (`data-model.md` Read schedule first render and after that render rows, FR-023, SC-010) in `src/Octopus.TariffAnalyser.Web/Components/Pages/AgilePeriodPage.razor`
- [X] T090 [US3] On meter selection and auto-select after `DiscoverMetersAsync`, update selection state only; do not call `LoadDatePickerContextAsync`. Clear `_datePickerContext` when account or meter changes (`FR-023`, `contracts/ui-report.md` data flow) in `src/Octopus.TariffAnalyser.Web/Components/Pages/AgilePeriodPage.razor`
- [X] T091 [US1] Change `LoadDatePickerContextAsync` in `AgilePeriodReportService.cs` to fetch only `ListStandardUnitRatesAsync` per distinct Agile tariff for the scan window; pass empty standing-charge lists into `AgilePeriodDateWindow.BuildMergedAgreementDaysForScan` so `Agreement day.Rates complete` uses unit rates only (`data-model.md` Read schedule customer opens the date control, research.md section 11) in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs`
- [X] T092 [US1] Implement date-control open flow in `ReportRequestForm.razor`: no days or presets until context exists; when a selectable meter is chosen and context is null, show enabled `BbButton` "Choose dates" (not an enabled `BbDateRangePicker`); add `EventCallback OnOpenDatePicker` invoked by that button; mount `BbDateRangePicker` with presets only after context is set (`contracts/ui-report.md` request section) in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/ReportRequestForm.razor`
- [X] T093 [US1] Wire `OnOpenDatePicker` on `AgilePeriodPage.razor` to set `_loadingDateContext`, call `LoadDatePickerContextAsync` for the resolved account and meter, then store context; a second open for the same meter reuses context without a new read (`data-model.md` Read schedule changing account or meter clears the date context) in `src/Octopus.TariffAnalyser.Web/Components/Pages/AgilePeriodPage.razor`
- [X] T094 [US1] Keep `ReportRunProgress` title "Preparing dates" only for the date-context load started by "Choose dates", not for account discovery, meter load, or automatic selection (`contracts/ui-report.md`, quickstart scenario 12) in `src/Octopus.TariffAnalyser.Web/Components/Pages/AgilePeriodPage.razor`
- [X] T095 [P] [US1] Confirm `RunReportAsync` still reads consumption, standard unit rates, and standing charges for the submitted range and enforces FR-019 when the picker cap is stale; adjust comments or call order only if needed (`data-model.md` Read schedule customer runs the report) in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs`
- [X] T096 [US1] Align `specs/001-agile-period-cost/plan.md` **Implementation status** with shipped FR-023 behaviour after T089–T095 land (no functional rollback of period view or FR-021)

**Checkpoint**: First paint and discovery without tariff reads (T089–T090). Date picker still used the rate catalogue until Phase 16.

---

## Phase 15: Polish after FR-023 (interim)

**Purpose**: Quality gates after Phase 14 interim behaviour. Re-run **T109–T110** in Phase 17 after fast date bounds land.

- [X] T097 Run `bash scripts/verify-no-em-dash.sh`, `dotnet format Octopus.TariffAnalyser.slnx --verify-no-changes`, Release build with `-warnaserror`, and `dotnet test` per `quickstart.md` automated check
- [X] T098 Re-run full `quickstart.md` scenario table (including scenario 12 for SC-010); note failures only in `specs/001-agile-period-cost/quickstart.md`

---

## Phase 16: Fast agreement date bounds (FR-021, SC-007, SC-010) 🎯

**Purpose**: Build the date control from Agile agreement dates already on the chosen meter (`data-model.md` `Date bounds`). Do not download the half-hour unit-rate catalogue. Unpublished days inside a known agreement stay selectable; presets are not moved to a latest fully published day. Mount `BbDateRangePicker` as soon as a selectable meter is chosen.

**Independent test**: Quickstart scenarios 6, 10, 11, 12, and 13; library date-bound tests without `TariffRates` (`quickstart.md` automated check, SC-007, SC-010).

- [X] T099 [P] [US1] Add `AgilePeriodDateBounds.Build(ImportMeter)` returning `Known`, optional `MinDate` and `MaxDate` per `data-model.md` `Date bounds.Known`, `Date bounds.Min date`, `Date bounds.Max date` (open-ended agreement → no maximum; do not cap on today or latest published), and `DisabledDates` when known per `Date bounds.Disabled dates`, in `src/Octopus.TariffAnalyser/Pricing/AgilePeriodDateBounds.cs`
- [X] T100 [US1] Refactor `AgilePeriodDateWindow` preset helpers: `TryBuildLastSevenDaysRange` uses `EuropeLondonCalendar.Yesterday` only (omit `latestFullyPublishedEnd`); add preset end for "last 30 days", "this month", and "this year" that includes today when today lies in a known agreement or when `data-model.md` `Date bounds.Not known in time` applies; remove published-day trimming from `GetSelectableBounds` in `src/Octopus.TariffAnalyser/Pricing/AgilePeriodDateWindow.cs`
- [X] T101 [P] [US1] Rewrite `AgilePeriodDateWindowTests` for FR-021 fast rules (yesterday end for last 7; other presets include today when allowed; no disabled date solely because rates are unpublished; no preset moved to latest published) in `tests/Octopus.TariffAnalyser.Tests/Pricing/AgilePeriodDateWindowTests.cs`
- [X] T102 [US1] Add synchronous `BuildDatePickerContext(RequestFormMeter)` composing `AgilePeriodDateBounds` and presets without Octopus I/O in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs`
- [X] T103 [US1] Remove `LoadDatePickerContextAsync` and all `ListStandardUnitRatesAsync` calls from the date-picker path in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodReportService.cs` (`data-model.md` Read schedule customer opens the date control)
- [X] T104 [US1] Remove `LatestFullyPublishedEnd` from `AgilePeriodDatePickerContext` when unused after fast bounds in `src/Octopus.TariffAnalyser.Web/Services/AgilePeriodDatePickerContext.cs`
- [X] T105 [US1] Set `_datePickerContext` when the customer or auto-select chooses a selectable meter; remove `OpenDatePickerAsync`, `_loadingDateContext`, and "Preparing dates" `ReportRunProgress` in `src/Octopus.TariffAnalyser.Web/Components/Pages/AgilePeriodPage.razor` (`data-model.md` Read schedule automatic or manual meter selection)
- [X] T106 [US1] Mount `BbDateRangePicker` whenever `ResolvedMeter` is selectable; remove "Choose dates", `OnOpenDatePicker`, and deferred picker mount in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/ReportRequestForm.razor` per `contracts/ui-report.md`
- [X] T107 [US1] When `data-model.md` `Date bounds.Known` is false, offer any whole Europe/London dates (no agreement min, max, or disabled set) while keeping submit validation via `AgilePeriodDateWindow.RangeWithinSingleAgileAgreement` in `src/Octopus.TariffAnalyser.Web/Components/AgilePeriod/ReportRequestForm.razor`
- [X] T108 [US1] Update `specs/001-agile-period-cost/plan.md` **Implementation status** after T099–T107 (no rollback of period unit-rate view or FR-015 selectability)

**Checkpoint**: Scenario 12 end-to-end and scenario 13 pass; no `TariffRates` before report run.

---

## Phase 17: Polish after fast date bounds

**Purpose**: Automated gates and full quickstart sign-off including SC-007 and SC-010.

- [X] T109 Run `bash scripts/verify-no-em-dash.sh`, `dotnet format Octopus.TariffAnalyser.slnx --verify-no-changes`, Release build with `-warnaserror`, and `dotnet test` per `quickstart.md` automated check
- [X] T110 Re-run full `quickstart.md` scenario table (including scenarios 6, 10–13); note failures only in `specs/001-agile-period-cost/quickstart.md`