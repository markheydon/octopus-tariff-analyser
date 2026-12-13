# Application structure

**Audience:** contributors who need to know where calculation logic, Octopus integration, and UI live before changing behaviour.

**Status:** Reflects the solution referenced from [Octopus.TariffAnalyser.slnx](../../Octopus.TariffAnalyser.slnx) after R1 scaffolding. Slice boundaries and deferred features remain in [specs/retrospective-agile-analysis/roadmap.md](../../specs/retrospective-agile-analysis/roadmap.md).

---

## Why the solution is split

Retrospective cost logic must stay **unit-testable without live Octopus API calls** ([GOALS.md](../../GOALS.md) G5). The web project is a thin shell over that core: it loads accounts and meters, calls services, and renders Blazor Blueprint components. [.NET Aspire](https://learn.microsoft.com/dotnet/aspire/) orchestrates local runs and injects secrets at the host boundary without baking keys into application code.

---

## Projects

| Project | Role |
| --- | --- |
| `Octopus.TariffAnalyser` | Domain and application services: Agile period calculator, period presets, agreement coverage, Octopus integration adapters, shared result types. No UI or HTTP. |
| `Octopus.TariffAnalyser.Web` | Blazor Web App (interactive server): `/` Agile period cost page, layout, localisation (`en-GB`), `AddOctopusEnergyClient`, registration via `AddAgilePeriodCostCore()`. |
| `Octopus.TariffAnalyser.AppHost` | Aspire distributed application: secret parameter `octopus-energy-api-key`, HTTPS web resource with health check `/health`. |
| `Octopus.TariffAnalyser.ServiceDefaults` | Shared OpenTelemetry, health, and resilience defaults for the web host. |
| `Octopus.TariffAnalyser.Tests` | xUnit v3 tests for calculator rules, presets, and selected UI coordination; uses fixtures, not live Octopus. |

Octopus wire access is confined to **OctopusEnergy.Client** via `Octopus/OctopusEnergyIntegration.cs` in the core library ([CONVENTIONS.md](../../CONVENTIONS.md)).

---

## R1 feature boundaries in code

The first vertical slice (**R1**) implements historical Agile period cost for one import meter: half-hourly match and gap reporting, standing charge, VAT-inclusive totals, and agreement-overlap refusal. Flat-rate comparison (R2), monthly or peak splits (R3), and other roadmap rows are not part of R1.

User-visible calculation and labelling rules are summarised in [calculation-defaults.md](calculation-defaults.md). Detailed functional requirements live in [specs/001-agile-period-cost/spec.md](../../specs/001-agile-period-cost/spec.md).

---

## Related material

- Run locally: [how-to/run-locally.md](../how-to/run-locally.md)
- Tech choices: [plan/tech-stack.md](../../plan/tech-stack.md)
- UI component policy: [adr/adr-0001-blazor-blueprint-tier-2-components.md](../../adr/adr-0001-blazor-blueprint-tier-2-components.md)