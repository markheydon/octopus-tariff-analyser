# Implementation Plan: Personal Agile Period Cost

**Branch**: `001-agile-period-cost` | **Date**: 2026-12-04 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/001-agile-period-cost/spec.md`

## Summary

Report what one import meter cost on one Agile agreement for one whole Europe/London date range: priced consumption, energy cost, standing charge, period total, and effective average unit rate, including VAT, with gaps shown and unpublished days refused.

Technical approach: a pure calculator in the existing class library, called by one Blazor Server app. .NET Aspire hosts that app and injects the Octopus dashboard API key as a secret parameter. There is no database. Octopus access goes through `OctopusEnergy.Client` only. The screen uses BlazorBlueprint: summary cards, one daily energy bar chart, one step line of unit rates for a chosen day, and a table of unmatched half-hours. Charts are omitted on refusals.

## Technical Context

**Language/Version**: C# / .NET 10 (`net10.0`, SDK pinned in `global.json`)

**Primary Dependencies**: `OctopusEnergy.Client` 1.2.1 (viewer, account, consumption, tariff rates); Aspire AppHost SDK 17.0.1 (`AddDotnetProject`, secret `AddParameter`); `BlazorBlueprint.Components` 4.2.0. Pinned in `Directory.Packages.props` as implemented. See [research.md](research.md).

**Storage**: None. No database or other persistence.

**Testing**: xUnit v3, Microsoft Testing Platform, built-in asserts. Calculator tests with fakes or fixtures, no live Octopus calls. NSubstitute only if a test double is required. No AppHost unit tests. No bUnit in this slice.

**Target Platform**: Local Aspire app. Blazor Interactive Server. The browser talks only to the local web host.

**Project Type**: Blazor web app plus class library, orchestrated by an Aspire AppHost.

**Performance Goals**: One local user, one period of up to 366 days (about 17,600 half-hours) in a single request (SC-001). Pagination is the SDK's concern. The UI does not plot every half-hour for the whole period.

**Constraints**: Inc-VAT display; 0.01 kWh half-to-even before multiply; energy cost and standing charge each rounded once to the penny; no blended agreements; no bills, payments, or contact details; API key not committed and not shown; UK English; no em dash. Warnings as errors.

**Scale/Scope**: Single-user local run. One report page. Later slices R2 to R6 are out of scope.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Gate | Result |
| --- | --- | --- |
| I. SDK only | Octopus data only through `OctopusEnergy.Client`. No hand-written REST or GraphQL. | Pass. Viewer, account, consumption, and tariff-rate methods only. Billing and other GraphQL accessors are not called. |
| II. Historical versus counterfactual | User-visible money is labelled as what happened on Agile. | Pass. No comparison tariff. Charts use the same historical charges and rates. |
| III. Testable calculation rules | Penny and kWh rules unit-tested without live API calls. | Pass. Calculator stays in `Octopus.TariffAnalyser`. |
| IV. Scope discipline | R1 only. No forecast, switch, gas, export, bill match, monthly or peak split, slot ranking. | Pass. Daily bars are an unrounded view of the period energy charges, not a new official total and not a monthly split. |
| V. Simplicity | Smallest host that meets the spec. New projects justified. | Pass. One hosted web resource, one secret parameter, no database. Extra projects are the AppHost, the web UI, and ServiceDefaults for that web resource. The existing library stays the calculator so tests do not host the UI. |

**Post-design:** Re-checked against [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/), and [quickstart.md](quickstart.md). No new dependency beyond the three the request and constitution already require (Aspire, BlazorBlueprint, OctopusEnergy.Client). The day-rate chart does not rank slots. Refusal outcomes render no cost charts and no period total. Gate still passes.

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
├── Octopus.TariffAnalyser/                      # library: request, match, money, report, SupplyLabels, chart series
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
├── DailyEnergyChart
├── DayRateChart
└── UnmatchedIntervalTable
```

| Component | Render mode | State | Purpose |
| --- | --- | --- | --- |
| `AgilePeriodPage` | Interactive Server | Choices, report, selected day, loading | One page, calls the application service |
| `ReportRequestForm` | Inherits | Draft until submit | Account, meter, whole-date range (presets capped at today) |
| `ReportRunProgress` | Inherits | None | Spinner and copy while meters load or a report runs |
| `RefusalAlert` | Inherits | None | Blocking copy |
| `CostSummary` | Inherits | None | Headline historical figures |
| `SummaryFigure` | Inherits | None | One labelled amount |
| `DailyEnergyChart` | Inherits | None | Daily unrounded energy cost bars |
| `DayRateChart` | Inherits | None | Step line of unit rate for one day |
| `UnmatchedIntervalTable` | Inherits | None | Gap list |

Data flow and copy: [contracts/ui-report.md](contracts/ui-report.md). Aspire graph: [contracts/aspire-resources.md](contracts/aspire-resources.md).

Implementation order when tasks are written: report and money types, matcher and calculator with tests, Octopus application service, ServiceDefaults and AppHost, BlazorBlueprint host setup, leaf components, then the page.

## Complexity Tracking

No constitution violations to justify. The three added projects are the Aspire host, the consumer UI, and service defaults for that single hosted app. They are the smallest layout that keeps live I/O and Razor out of the calculator tests.
