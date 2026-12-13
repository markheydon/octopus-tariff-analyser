# Research: Personal Agile period cost (R1)

**Feature**: `specs/001-agile-period-cost`  
**Date**: 2026-12-08

## Aspire AppHost and API key

**Decision**: Add a .NET Aspire AppHost under `src/` that orchestrates the Blazor web project and injects the Octopus dashboard API key via a **secret external parameter** named `octopus-energy-api-key`, wired to the web app's `OctopusEnergy:ApiKey` configuration used to construct `IOctopusEnergyClient` in the web host.

**Rationale**:

- [plan/tech-stack.md](../../plan/tech-stack.md) and [AGENTS.md](../../AGENTS.md) require Aspire-managed resources and forbid ad hoc connection strings for modelled configuration.
- [solo-vault.json](../../solo-vault.json) already maps `Parameters__octopus_energy_api_key` to Azure Key Vault secret `octopus-energy-api-key`, matching .NET's `Parameters__{name}` environment convention (underscores for hyphens in parameter names).
- Aspire documents secret parameters as `builder.AddParameter("name", secret: true)` with values from `Parameters` configuration, user secrets, or prompts; `sv run aspire start` (or `sv run dotnet run --project …AppHost`) supplies vault-backed env vars without committing secrets.

**Alternatives considered**:

- **Environment variable only (no AppHost)**: Rejected for R1 because the user explicitly asked for an aspirified web app and the repo tech stack targets Aspire for local orchestration and dashboard.
- **`OCTOPUS_ENERGY_API_KEY` direct env on `dotnet run`**: Works for CLI-only hosts but does not model the secret in Aspire; kept as a documented fallback in quickstart, secondary to the parameter name above.

**Implementation sketch** (tasks phase, not code here):

```csharp
var octopusApiKey = builder.AddParameter("octopus-energy-api-key", secret: true);
builder.AddProject<Projects.Octopus_TariffAnalyser_Web>("web")
    .WithEnvironment("OctopusEnergy__ApiKey", octopusApiKey);
```

Confirm the exact configuration section against `OctopusEnergyClientOptions` binding (`OctopusEnergy:ApiKey` or documented equivalent) during implementation.

**Local URL**: AppHost uses `AddDotnetProject(..., o => o.LaunchProfileName = "https")` so the web resource serves HTTPS on `https://localhost:7023` (see web `launchSettings.json`).

## Octopus integration boundary

**Decision**: All remote Octopus access goes through **`OctopusEnergy.Client`** via **`IOctopusEnergyClient`**. The web host registers that interface before `AddAgilePeriodCostCore`. Application code uses SDK types and helpers (`ConsumptionPricePeriodMatching`, `ConsumptionInterval`, `TariffCharge`, account/meter models) and adds a thin **integration service** in the core library that maps SDK failures to explicit application errors (constitution VI and VII).

**Host registration**: Prefer **`AddOctopusEnergyClient`** when it authenticates every API the app calls. Until [octopus-energy-dotnet#122](https://github.com/markheydon/octopus-energy-dotnet/issues/122) is fixed, `AddOctopusEnergyClient` uses handler-carried Basic auth that breaks GraphQL viewer queries; the web project registers `IOctopusEnergyClient` manually with client-carried auth (see `src/Octopus.TariffAnalyser.Web/Program.cs`). Revert to `AddOctopusEnergyClient` when the SDK fix ships.

**Rationale**: Constitution principle I (single integration boundary) and project [CONVENTIONS.md](../../CONVENTIONS.md). Billing-grade per-half-hour charge totals are **not** in the SDK; R1 calculator lives in `Octopus.TariffAnalyser` core, testable without live API (FR-024, constitution VIII).

**Alternatives considered**:

- **HTTP client in this repo**: Forbidden by scope and constitution.
- **Duplicating pagination/wire formats**: Rejected; use SDK list APIs and matching helpers.

## Solution layout

**Decision**: Greenfield multi-project layout per [README.md](../../README.md#repository-layout):

| Project | Role |
| --- | --- |
| `Octopus.TariffAnalyser` | Domain: period costing, gap reporting, agreement validation, Octopus façade |
| `Octopus.TariffAnalyser.Web` | Blazor Web App (interactive server), presentation only |
| `Octopus.TariffAnalyser.AppHost` | Aspire orchestration, secret parameter |
| `Octopus.TariffAnalyser.ServiceDefaults` | Aspire shared defaults (OTel, resilience, service discovery) |
| `Octopus.TariffAnalyser.Tests` | xUnit v3: calculator and validation without live Octopus |

**Rationale**: Constitution XI (pricing separable from presentation); proportionate for first vertical slice (V).

**Alternatives considered**:

- **Monolith single project**: Faster initially but mixes untestable UI logic with FR-005–FR-011 rules; rejected.

## Blazor Blueprint UI (consumer, not corporate dashboard)

**Decision**: Tier 2 `Bb*` components only ([adr-0001-blazor-blueprint-tier-2-components.md](../../adr/adr-0001-blazor-blueprint-tier-2-components.md)). Visual language: **marketing-style hero + stat cards + single chart**, not `app-dashboard` density. Borrow composition ideas from blueprints **hero-01** (headline and context), **dashboard-01** (KPI cards), and **dashboard-05** (one chart focus), avoiding full analytics tables (`data-01`, `app-dashboard` grid).

**Rationale**: Spec FR-018 and user input: household summary, not a business report. Blueprint catalogue (`app-dashboard`) proves Chart + Skeleton + Progress patterns exist for long waits.

**Key components** (MCP-validated):

| Concern | Components |
| --- | --- |
| Loading (FR-023, constitution X) | `BbSkeleton`, `BbSpinner`, `BbProgress`, optional `bb:shimmer` on status text |
| Money headline | `BbCard`, typography via layout classes |
| Account/meter choice | `BbSelect` + `BbSelectItem`; address and account number on account options; disabled items for ineligible meters |
| Period | `BbDateRangePicker` (UK dates; validate in core) |
| Chart (FR-017) | `BbBarChart` or `BbChart` via `BbChartContainer`; `BbTabs` or `BbToggleGroup` for cost vs kWh (one visible series) |
| Gaps | `BbAlert` with expandable list (`BbCollapsible` + **Show all** after 10 times) |
| Errors | `BbAlert` (destructive), `BbButton` retry |
| Chrome | Minimal top bar: product title, three-way appearance `BbToggleGroup` (`AppearanceControls`) |

**Tailwind**: Host project adds a **Tailwind v4 build** for page-level utilities (required by Blazor Blueprint blueprints); library CSS remains `_content/BlazorBlueprint.Components/blazorblueprint.css` + `themes.css` + blocking `theme-init.js`.

**Alternatives considered**:

- **Primitives-first UI**: Rejected by ADR-0001.
- **Full `app-dashboard` clone**: Rejected as too “SaaS admin”; conflicts with FR-018.

## Light, dark, and system theme

**Decision**: Register `AddBlazorBlueprintComponents` with `DetectSystemPreference = true` and `PersistToLocalStorage = true`. Header chrome uses **`AppearanceControls`** only: a **three-way `BbToggleGroup`** (System / Light / Dark) that drives `ThemeService` and persists manual light/dark in `localStorage` key `ota-appearance-mode`; **System** removes that key and re-initialises theme. R1 does **not** ship `BbThemeSwitcher` in the layout (accent/radius tuning deferred).

**Rationale**: Household layout stays minimal; system/light/dark satisfies the planning input without an extra theme customiser control.

**Alternatives considered**:

- **`BbThemeSwitcher` in header**: Implemented initially; removed to reduce chrome; document in UI contract if reintroduced later.
- **`BbDarkModeToggle` only**: No system option; insufficient.
- **No `theme-init.js`**: Rejected; causes flash of wrong theme on load (MCP `get_setup`).

## Long-running operations and Blazor patterns

**Decision**: Model UI as `UiSessionState` in [data-model.md](./data-model.md): message-only account outcomes until at least one account succeeds; skeletons for account/meter areas during account load and meter-only skeleton while meters load; cost preparation with immediate clear of any prior result; **30 second** per-step watchdog mapped to retryable `PreparationTimedOut` ([contracts/agile-period-cost-application.md](./contracts/agile-period-cost-application.md)). During period cost only: presets and date controls stay enabled and cancel in-flight work; account and meter stay disabled. Step-scoped **Try again** (FR-022); no retry on blocking validation or FR-013/FR-014 explanations.

**Rationale**: Constitution X and SC-006; clarified spec (sessions 2026-12-08) defines account gate, placeholders, and cost trigger (preset or date-picker close, no **Use default period** control).

**Alternatives considered**:

- **Spinner-only centre screen**: Valid minimum but skeletons better match final layout and spec FR-023.
- **Disable all controls during cost prep**: Rejected; spec requires presets/date to remain usable to cancel and restart.

## Agreement overlap and UK time

**Decision**: Use SDK account/agreement dates and **`OctopusEnergyTime`** (or documented UK local helpers) for half-hour enumeration, spring/autumn clock rules (spec edge cases). Agreement overlap detection stays in core, not Razor.

**Rationale**: FR-013, FR-002; testable with fixed instants in unit tests.

**Alternatives considered**:

- **UI-side date logic**: Violates separation of concerns (XI).

## Period presets (FR-003a)

**Decision**: Implement `IAnalysisPeriodPresets` in the core library with injectable “UK today” for tests. Presets compute `DateOnly` start/end only; they do not call Octopus. `IsValidRange` and `MinStartDateForEnd` implement FR-002 twelve-month cap with month-end clamping. Blazor starts costing on preset apply or date-picker **close** when valid; prefilled FR-003 dates do not auto-cost until one of those triggers.

**Rationale**: FR-003a rules (Monday–Sunday weeks, month boundaries, rolling N-day windows ending on end date) are easy to get wrong in Razor; unit tests need deterministic clocks.

**Alternatives considered**:

- **UI-only date math**: Rejected (constitution XI; harder to test FR-003a edge cases such as “this week” clipped to yesterday).

## Performance and scope

**Decision**: No special performance infrastructure beyond HTTP resilience from ServiceDefaults; up to 12 months of half-hourly data is bounded (spec FR-003). Single user session, no persistence of consumption.

**Rationale**: SC-001 (read within one minute of result appearing) is UX, not sub-second API; proportionate design (V).

**Alternatives considered**:

- **Caching layer / database**: Out of spec scope (FR-025).