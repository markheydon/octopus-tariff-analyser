# Tech stack

**Project:** Octopus Tariff Analyser
**Last updated:** 8 December 2026

Technology choices for this repository. How to write code is in [CONVENTIONS.md](../CONVENTIONS.md). Product boundaries are in [SCOPE.md](../SCOPE.md).

**Repository state:** `src/` and `tests/` are empty; [Directory.Packages.props](../Directory.Packages.props) already pins versions for the stack below so the first slice can add projects without ad hoc package versions.

## Runtime

- .NET 10 (`net10.0`).
- SDK band pinned in `global.json`.
- Compiler warnings are errors.

## Octopus integration

- Octopus Energy and Kraken data access uses the **OctopusEnergy.Client** NuGet package from [octopus-energy-dotnet](https://github.com/markheydon/octopus-energy-dotnet).
- Do not add a direct HTTP or GraphQL client for Octopus or Kraken in this repository. If that package lacks a capability, extend that library first.

## UI

- Blazor UI uses **Blazor Blueprint** package **BlazorBlueprint.Components** (Tier 2 styled components). Version is pinned in [Directory.Packages.props](../Directory.Packages.props).
- Tier 1 primitives ship with that package for registration and infrastructure (for example portal host); they are not the default API for feature screens. Binding rule: [adr/adr-0001-blazor-blueprint-tier-2-components.md](../adr/adr-0001-blazor-blueprint-tier-2-components.md).

## Testing

- xUnit v3 with Microsoft.Testing.Platform.
- NSubstitute when a test needs a substitute.
- Built-in test assertions only.

### Agent browser verification

- **Allowed:** [Playwright Agent CLI](https://playwright.dev/docs/getting-started-cli) (`playwright-cli`) for interactive checks against the running app during development. Installed in the Dev Container; developer verification in [`.agents/skills/interactive-app-verification/`](../.agents/skills/interactive-app-verification/SKILL.md); persona exploratory testing in [`.agents/skills/exploratory-testing/`](../.agents/skills/exploratory-testing/SKILL.md).
- **Not part of automated testing:** Do not add Playwright Test projects, maintained E2E spec suites, or Playwright steps in CI unless a human explicitly requests them.

## Dependencies

- Do not add or remove NuGet packages unless a human has explicitly asked for that change.
- Centrally managed package versions live in `Directory.Packages.props`.

## Aspire

When an AppHost is added under `src/`, model integrated resources there and consume them through that resource's dependency-injection registrations and integration clients. Do not invent a connection string for a resource the AppHost already models. [aspire.config.json](../aspire.config.json) is filled in when an AppHost project exists.

## Secrets

Do not commit API keys, account identifiers, or customer consumption data. Local development keys use an approved secret workflow, for example Solo Dev Vault. See [SECURITY.md](../SECURITY.md).