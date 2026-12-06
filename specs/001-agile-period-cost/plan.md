# Implementation Plan: Personal Agile Period Cost

**Branch**: `001-agile-period-cost` | **Date**: 2026-12-06 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/001-agile-period-cost/spec.md`

## Summary

Report what one import meter cost on one Agile agreement for one whole Europe/London date range: priced consumption, energy cost, standing charge, period total, and effective average unit rate, including VAT. Unmatched half-hours are a count and an unpriced consumption figure, not a list. Unpublished days are refused. When a period total is shown, the same unit rates appear for every date as one small half-hour line lined up with that date's energy bar.

Technical approach: a pure calculator in the existing class library, called by one Blazor Server app. .NET Aspire hosts that app and injects the Octopus dashboard API key as a secret parameter. There is no database. Octopus access goes through `OctopusEnergy.Client` only. The screen uses BlazorBlueprint. The period unit-rate view is one row per date: a one-bar `BbBarChart` of that date's unrounded energy cost, and a small `BbLineChart` of the rates already used. There is no day picker and no unmatched-interval table. The view is omitted when there is no period total.

## Technical Context

**Language/Version**: C# / .NET 10 (`net10.0`, SDK pinned in `global.json`)

**Primary Dependencies**: `OctopusEnergy.Client` 1.2.1 (viewer, account, consumption, tariff rates); Aspire AppHost SDK 17.0.1 (`AddDotnetProject`, secret `AddParameter`); `BlazorBlueprint.Components` 4.2.0. Pinned in `Directory.Packages.props` as implemented. See [research.md](research.md).

**Storage**: None. No database or other persistence.

**Testing**: xUnit v3, Microsoft Testing Platform, built-in asserts. Calculator tests with fakes or fixtures, no live Octopus calls. NSubstitute only if a test double is required. No AppHost unit tests. No bUnit in this slice.

**Target Platform**: Local Aspire app. Blazor Interactive Server. The browser talks only to the local web host.

**Project Type**: Blazor web app plus class library, orchestrated by an Aspire AppHost.

**Performance Goals**: One local user, one period of up to 366 days (about 17,600 half-hours) in a single request (SC-001). Pagination is the SDK's concern. The UI does not draw one chart of every half-hour. It draws one small rate line per date, with chart animations and point dots off.

**Constraints**: Inc-VAT display; 0.01 kWh half-to-even before multiply; energy cost and standing charge each rounded once to the penny; no blended agreements; no bills, payments, or contact details; no unit rates for a single chosen day; no cheapest or dearest callout; API key not committed and not shown; UK English; no em dash. Warnings as errors.

**Scale/Scope**: Single-user local run. One report page. Later slices R2 to R6 are out of scope.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Gate | Result |
| --- | --- | --- |
| I. SDK only | Octopus data only through `OctopusEnergy.Client`. No hand-written REST or GraphQL. | Pass. Viewer, account, consumption, and tariff-rate methods only. Billing and other GraphQL accessors are not called. |
| II. Historical versus counterfactual | User-visible money is labelled as what happened on Agile. | Pass. No comparison tariff. The period view uses the same historical charges and rates. |
| III. Testable calculation rules | Penny and kWh rules unit-tested without live API calls. | Pass. Calculator and the period-view series stay in `Octopus.TariffAnalyser`. |
| IV. Scope discipline | R1 only. No forecast, switch, gas or export analysis, bill match, monthly or peak split, slot ranking, or a single-day rate chart. | Pass. Each energy bar is an unrounded view of that date's energy charges, not a second official total and not a monthly split. |
| V. Simplicity | Smallest host that meets the spec. New projects justified. | Pass. One hosted web resource, one secret parameter, no database. Extra projects are the AppHost, the web UI, and ServiceDefaults for that web resource. The existing library stays the calculator so tests do not host the UI. |

**Post-design:** Re-checked against [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/), and [quickstart.md](quickstart.md). No new dependency. The Aspire resource graph is unchanged. The period unit-rate view does not rank slots, does not re-price, and is absent when there is no period total. Gate still passes.

## Project Structure

### Documentation (this feature)

```text
specs/001-agile-period-cost/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── aspire-resources.md
│   └── ui-report.md
└── tasks.md              # /speckit-tasks, not this command
```

### Source Code (repository root)

```text
src/
├── Octopus.TariffAnalyser/                      # library: request, match, money, report, SupplyLabels, period unit-rate series
├── Octopus.TariffAnalyser.Web/                  # Blazor Server UI and Octopus application service
├── Octopus.TariffAnalyser.ServiceDefaults/      # AddServiceDefaults for the web host
└── Octopus.TariffAnalyser.AppHost/              # Aspire: AppHost.cs, parameter + web project

tests/
└── Octopus.TariffAnalyser.Tests/                # calculator and matching tests, no live API
```

**Structure Decision**: The repo today is the class library plus its test project (`Octopus.TariffAnalyser.slnx`). This slice adds a Blazor web project, ServiceDefaults, and an AppHost, and adds them to the solution. Cost rules stay in the library. The web project is the only process Aspire runs. It references the library and ServiceDefaults, registers `AddOctopusEnergyClient`, and reads `OCTOPUS_ENERGY_API_KEY` from the environment the AppHost sets.

### Component plan

```text
AgilePeriodPage
├── ReportRequestForm
├── ReportRunProgress
├── RefusalAlert
├── CostSummary
│   └── SummaryFigure
└── PeriodUnitRateView
    └── PeriodDayRateRow
```

| Component | Render mode | State | Purpose |
| --- | --- | --- | --- |
| `AgilePeriodPage` | Interactive Server | Choices, report, loading | One page, calls the application service. Does not own a selected chart day. |
| `ReportRequestForm` | Inherits | Draft until submit | Every visible account and meter. Only meters that have had an Agile import agreement can be selected. Dates and presets stay inside one agreement and the fully published window (FR-015, FR-021). |
| `ReportRunProgress` | Inherits | None | Spinner and copy while meters load or a report runs |
| `RefusalAlert` | Inherits | None | Blocking copy. No period unit-rate view. |
| `CostSummary` | Inherits | None | Headline historical figures, unmatched count, and unpriced consumption. No half-hour list. |
| `SummaryFigure` | Inherits | None | One labelled amount |
| `PeriodUnitRateView` | Inherits | None | One glance for every date, only when a period total is present |
| `PeriodDayRateRow` | Inherits | None | That date, one energy bar, one small half-hour rate line |

`DailyEnergyChart`, `DayRateChart`, and `UnmatchedIntervalTable` are replaced by this view and the summary figures. Do not keep a day picker beside the new rows.

Data flow and copy: [contracts/ui-report.md](contracts/ui-report.md). Aspire graph: [contracts/aspire-resources.md](contracts/aspire-resources.md).

Implementation order when tasks are written: extend the chart series and its tests for one row per date, then replace the day chart and gap table with `PeriodDayRateRow` and `PeriodUnitRateView`, and align the request form with FR-015 and FR-021. The Aspire graph is not part of this update.

## Implementation status

Phases 1–8 delivered an interim page (`DailyEnergyChart`, `DayRateChart`, `UnmatchedIntervalTable`, import-electricity meter mapping, minimal date picker). The clarified spec and this plan describe the **target** UI and orchestration. **Phases 9–11** in [tasks.md](tasks.md) are the only authorised remaining work to close that gap; artifacts are not rolled back to match interim code. Sign-off against FR-010, FR-015, FR-021, and FR-022 waits until those phases complete.

## Complexity Tracking

No constitution violations to justify. The three added projects are the Aspire host, the consumer UI, and service defaults for that single hosted app. They are the smallest layout that keeps live I/O and Razor out of the calculator tests.
