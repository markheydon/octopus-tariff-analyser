# Implementation Plan: Personal Agile period cost

**Branch**: `001-agile-period-cost` | **Date**: 2026-12-08 (revised after clarification sessions) | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/001-agile-period-cost/spec.md` plus planning input: Aspire orchestration with secret parameter `octopus-energy-api-key` (Solo Dev Vault via `solo-vault.json`), Blazor Blueprint consumer UI with system/light/dark appearance, rich loading states (skeletons/progress), and value-first presentation that avoids business-report layout.

**Clarifications absorbed in this revision** (sessions 2026-12-08): FR-003a presets and explicit cost trigger (preset or date-picker **close** only; no **Use default period** control); end date capped at yesterday (UK); twelve-month cap with UK month-end clamping (FR-002); separate gap sections with 10-time cap; shared end-date updating note (FR-012); never-on-Agile meters visible but disabled; no silent clip on FR-013; past Agile (FR-014); two decimal places for displayed kWh; daily chart full-period axis with zero-fill days but **omit chart area** when zero matched half-hours (FR-017); selector placeholders and conditional FR-018 summary; auto-select sole eligible meter (FR-021); **30 second** preparation cap (FR-023); step-scoped **Try again** and retryable vs blocking failures (FR-022); message-only layout until at least one account loads; period presets/date stay enabled during cost prep (cancel in-flight); immediate clear of prior result on new attempt.

## Summary

Deliver **R1**: a household-facing Blazor web app that answers what one electricity import meter cost on **Octopus Agile** over a chosen UK date range, using half-hourly consumption and published rates, with gap reporting and a toggleable daily chart (cost default, consumption alternate). Period selection supports **FR-003a** rolling and calendar presets plus manual UK dates (never beyond yesterday). **.NET Aspire** AppHost supplies the Octopus API key as a secret parameter `octopus-energy-api-key`, loaded locally via `sv run aspire start` using [solo-vault.json](../../solo-vault.json) (`Parameters__octopus_energy_api_key`). Core pricing logic lives in `Octopus.TariffAnalyser` and is unit-tested without live API calls; Octopus access is exclusively via **OctopusEnergy.Client**. UI uses **Blazor Blueprint** Tier 2 components, Tailwind-built consumer layout (hero + stat cards, not `app-dashboard`), **System / Light / Dark** appearance, and skeleton/progress/shimmer loading for all long operations (FR-023, constitution X).

## Technical Context

**Language/Version**: C# / .NET 10 (`net10.0`), SDK pinned in [global.json](../../global.json)

**Primary Dependencies**:

- `OctopusEnergy.Client` 1.2.2 (integration boundary)
- `BlazorBlueprint.Components` 4.2.0 (UI)
- Aspire AppHost SDK 17.0.1 (`Aspire.Hosting.AppHost`, ServiceDefaults packages)
- `Microsoft.Extensions.Http.Resilience`, OpenTelemetry (via ServiceDefaults)

**Storage**: None for R1 (in-memory session state only)

**Testing**: xUnit v3 + MTP; NSubstitute for Octopus façade mocks; calculator tests without network

**Target Platform**: Blazor Web App (Interactive Server, `prerender: false` on the app route); local dev via Aspire dashboard and `sv run aspire start`; AppHost launches the web project with the **https** launch profile (`https://localhost:7023` per `launchSettings.json`)

**Project Type**: Multi-project web application (core library + Blazor host + Aspire AppHost)

**Performance Goals**: Complete UI read of headline figures within one minute of result ready (SC-001); bounded period ≤12 months half-hourly data

**Constraints**:

- Single Octopus integration boundary (constitution I)
- No secrets in logs, errors, or git (constitution VI)
- FR-005–FR-011 rounding rules exactly as spec
- Warnings as errors

**Scale/Scope**: Single-user retrospective analysis; one primary screen; no persistence layer

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Plan compliance |
| --- | --- |
| I Single integration boundary | Octopus only through `IOctopusEnergyClient` in a dedicated façade; no parallel HTTP clients |
| II Historical facts vs counterfactuals | All money labelled historical Agile cost; FR-015 copy on screen |
| III Explicit, testable calculations | `IAgilePeriodCalculator` + tests for rounding, gaps, overlap |
| IV Specification-bounded scope | FR-025 exclusions unchanged; no R2+ features |
| V Proportionate design | Five projects; no database until a spec requires it |
| VI Security by design | API key via Aspire secret parameter; validate account/meter IDs against loaded lists |
| VII Explicit error handling | `Result<T>` / `AgilePeriodCostError`; no silent partial totals |
| VIII Independent testability | Calculator, overlap, and service validation tested without live services; coordinator session/timeout behaviour in [tasks.md](./tasks.md) T083 (depends on T064/T067) |
| IX Complete documentation | XML on public core APIs; contracts document failure behaviour |
| X Visible progress | UI contract mandates skeletons/progress for entire waits (FR-023) |
| XI Separation of concerns | Pricing in core; Blazor maps DTOs only |
| XII Requirement traceability | Contracts and tasks reference FR-/SC- IDs |

**Post-design re-check**: All gates pass for artifact design. Principle VIII coordinator coverage closes during implementation via T083 after T064/T067. No complexity tracking entries required.

## Project Structure

### Documentation (this feature)

```text
specs/001-agile-period-cost/
├── plan.md              # This file
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/
│   ├── agile-period-cost-application.md
│   └── agile-period-cost-ui.md
└── tasks.md             # Phase 2 (/speckit-tasks)
```

### Source Code (repository root)

```text
src/
├── Octopus.TariffAnalyser/
│   ├── AgilePeriodCost/           # Calculator, gap models, agreement rules
│   ├── Octopus/                     # SDK façade (accounts, meters, rates, consumption)
│   └── DependencyInjection/         # Core service registration
├── Octopus.TariffAnalyser.Web/
│   ├── Components/                  # Period cost page, loading/result child components
│   ├── Layout/                      # MainLayout, portal hosts, theme chrome
│   ├── wwwroot/                     # Tailwind output, optional theme.css
│   └── Program.cs
├── Octopus.TariffAnalyser.AppHost/
│   └── AppHost.cs                   # AddParameter octopus-energy-api-key (secret)
└── Octopus.TariffAnalyser.ServiceDefaults/
    └── Extensions.cs

tests/
└── Octopus.TariffAnalyser.Tests/
    ├── AgilePeriodCost/             # FR-005–FR-011, overlap, clock change fixtures
    └── Octopus/                     # Façade mapping tests with substitutes
```

**Structure Decision**: Matches [CONVENTIONS.md](../../CONVENTIONS.md) intended R1 layout. AppHost is required for this slice (not optional) per planning input.

## Complexity Tracking

> No constitution violations requiring justification.

| Violation | Why Needed | Simpler Alternative Rejected Because |
| --- | --- | --- |
| *(none)* | - | - |

## Phase 0: Research

Completed in [research.md](./research.md). Resolved:

- Aspire secret parameter naming and Solo Vault env mapping
- OctopusEnergy.Client DI and calculator placement
- Blazor Blueprint component set for loading, chart, theme
- Consumer vs dashboard visual direction
- Three-way appearance (system/light/dark) on top of ThemeService

## Phase 1: Design

Completed artifacts:

- [data-model.md](./data-model.md) – entities, validation, UI session states
- [contracts/agile-period-cost-application.md](./contracts/agile-period-cost-application.md) – core services and configuration
- [contracts/agile-period-cost-ui.md](./contracts/agile-period-cost-ui.md) – screen regions, loading, chart, gaps
- [quickstart.md](./quickstart.md) – `sv run aspire start`, validation checklist

### Implementation notes for `/speckit-tasks`

1. **AppHost first**: `AddDotnetProject` web with `LaunchProfileName = "https"`; `AddParameter("octopus-energy-api-key", secret: true)`; wire `OctopusEnergy__ApiKey` (confirm against `OctopusEnergyClientOptions`); update [aspire.config.json](../../aspire.config.json) when the Aspire CLI expects app metadata.
2. **Period presets (FR-003a)**: Pure `AnalysisPeriodPresets` in core (UK calendar, yesterday anchor, 12-month clip); UI binds preset buttons to computed dates without auto-clip on FR-013 failure.
3. **Core calculator before UI polish**: Tests for spec worked examples (1.005/1.015 kWh, 100.5 pence rounding, negative totals).
4. **Octopus façade**: Wrap SDK exceptions; never surface `ApiKey` or raw consumption in errors (FR-022); expose meter Agile eligibility and never-on-Agile disabled reason (FR-014).
5. **Blazor host setup**: `AddBlazorBlueprintComponents` with `DetectSystemPreference = true` and `PersistToLocalStorage = true`; header `AppearanceControls` (System/Light/Dark, no `BbThemeSwitcher`); `BbPortalHost`, `BbToastProvider`, `BbDialogProvider` in layout; `en-GB` request culture; blocking `theme-init.js`; interactive routes with `prerender: false`; Tailwind build per Blueprint `get_setup`.
6. **Loading coordinator**: Explicit page state machine (message-only account outcomes, selector skeletons, meter-only skeleton, cost prep with 30s watchdog) per [contracts/agile-period-cost-ui.md](./contracts/agile-period-cost-ui.md); presets/date cancel in-flight cost; prior result cleared on any new attempt.
7. **Chart**: Build series for **every** UK day in range (zero-fill); verify SC-005 penny sum in tests.
8. **ADR**: No new ADR unless implementation introduces a structural choice beyond ADR-0001 (UI) and existing Octopus boundary rules.

## Phase 2

Run `/speckit-tasks` to generate [tasks.md](./tasks.md). Implementation via `do-implement` on branch `001-agile-period-cost` (or active feature branch per `.specify/feature.json`).