> Coding and design conventions for this repository.

# Conventions

**Project:** Octopus Tariff Analyser
**Last updated:** 13 December 2026

When in doubt, follow this file. Significant architecture changes need an ADR.

---

## Octopus integration

- All Octopus Energy data access goes through the **[OctopusEnergy.Client](https://github.com/markheydon/octopus-energy-dotnet)** NuGet package.
- Do **not** add direct HTTP or GraphQL clients for Octopus/Kraken in this repository. If the SDK lacks a capability needed for a roadmap slice, extend the SDK repository first.
- Prefer SDK helpers (for example `ConsumptionPricePeriodMatching`, `OctopusEnergyTime`, tariff rate and consumption services) over reimplementing wire formats or pagination.

---

## Blazor UI

- Build screens from **Blazor Blueprint Tier 2 styled components** (`Bb*` in the Components layer). Do not default to headless primitives when a styled component exists. Full rule and exceptions: [adr/adr-0001-blazor-blueprint-tier-2-components.md](adr/adr-0001-blazor-blueprint-tier-2-components.md).
- Look up APIs via the **`blazorblueprint` MCP** ([`.cursor/mcp.json`](.cursor/mcp.json); see [AGENTS.md](AGENTS.md) and [.cursor/rules/blazor.mdc](.cursor/rules/blazor.mdc)). Do not guess parameters or fetch ad hoc library docs from the web when MCP tools apply.
- Package and version: [plan/tech-stack.md](plan/tech-stack.md).

---

## Project Structure

```
src/
├── Octopus.TariffAnalyser/           # calculation core, Octopus adapters (no UI)
├── Octopus.TariffAnalyser.Web/       # Blazor Web App
├── Octopus.TariffAnalyser.AppHost/   # .NET Aspire host
└── Octopus.TariffAnalyser.ServiceDefaults/
tests/
└── Octopus.TariffAnalyser.Tests/
docs/
├── README.md
├── how-to/
│   └── run-locally.md
└── explanation/
    ├── application-structure.md
    └── calculation-defaults.md
specs/
├── retrospective-agile-analysis/
│   └── roadmap.md
└── 001-agile-period-cost/            # R1 Spec Kit slice
```

All projects are referenced from [Octopus.TariffAnalyser.slnx](Octopus.TariffAnalyser.slnx). Narrative layout: [docs/explanation/application-structure.md](docs/explanation/application-structure.md). Update this section when projects or major folders change.

---

## Target framework

- Default **`net10.0`** (.NET 10 LTS) on new projects; pin the SDK band in `global.json` with `rollForward: latestPatch`.
- Multi-target older runtimes only when a shipped package needs it - add an ADR in that repository.

---

## C# patterns

- **Async/await** for I/O; propagate `CancellationToken` on public async APIs.
- **Nullable reference types** enabled (`Directory.Build.props`).
- **Treat warnings as errors** in all projects.
- **XML documentation** on public API members.
- **HTTP outbound calls** (if any): use `IHttpClientFactory` and typed clients - see [dotnet-api-client-template](https://github.com/markheydon/dotnet-api-client-template) or ADR-0001 in that template.

---

## Testing

- **xUnit v3** with Microsoft.Testing.Platform.
- **NSubstitute** when mocks are required.
- **Built-in `Assert` only** - no FluentAssertions, Shouldly, Moq, NUnit, or MSTest.
- Test classes: `[ClassName]Tests`. Test methods: `Method_State_Expected`.
- **Agent browser verification** uses Playwright Agent CLI only (`playwright-cli`), not Playwright Test or CI E2E suites. Post-change developer checks use `interactive-app-verification`; persona exploratory sessions use `exploratory-testing` (report-first unless the user asks to fix). See [plan/tech-stack.md](plan/tech-stack.md) and [AGENTS.md](AGENTS.md).

---

## Documentation

- UK English in docs and comments.
- Do not use the em dash (Unicode U+2014) in user-facing text, code comments, or documentation in product scope (`src/`, `tests/`, `docs/`, `adr/`, and related root markdown). Use spaced ASCII hyphen ` - ` for prose breaks; use a single `-` for empty or missing UI values (for example table placeholders). Run [`scripts/verify-no-em-dash.sh`](scripts/verify-no-em-dash.sh) before large doc edits. To drop the CI check, delete [`.github/workflows/no-em-dash.yml`](.github/workflows/no-em-dash.yml).
- User-facing docs in `docs/` when the README is not enough; see `.agents/skills/project-documentation/`.
