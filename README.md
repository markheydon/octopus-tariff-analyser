# Octopus Tariff Analyser

Analyse your Octopus Agile electricity usage and find out whether Agile has actually been saving you money.

The tool uses your real half-hourly smart-meter consumption, matches it to Agile unit rates and standing charges, and compares the result with meaningful alternatives (starting with a user-supplied flat tariff). Historical facts and counterfactual calculations are always labelled separately. This is retrospective analysis, not a forecast of future prices.

All Octopus data is retrieved through **[OctopusEnergy.Client](https://github.com/markheydon/octopus-energy-dotnet)**; this repository does not call the Octopus API directly.

## Status

Development is underway on v1 slice **R1** (personal Agile period cost): a .NET solution with a testable calculation core, Blazor web UI, and Aspire AppHost. There is **no supported end-user release** yet ([plan/RELEASE.md](plan/RELEASE.md)). Product epics: [ROADMAP.md](ROADMAP.md); slice order: [specs/retrospective-agile-analysis/roadmap.md](specs/retrospective-agile-analysis/roadmap.md). Goals and boundaries: [GOALS.md](GOALS.md), [SCOPE.md](SCOPE.md). Money totals and labelling: [docs/explanation/calculation-defaults.md](docs/explanation/calculation-defaults.md).

## Quick start

Use the [.NET 10 SDK](https://dotnet.microsoft.com/download) pinned in [global.json](global.json), or open the [Dev Container](.devcontainer/devcontainer.json) in VS Code or GitHub Codespaces (Aspire CLI, Spec Kit, Azure CLI, Solo Dev Vault, and Playwright Agent CLI for coding agents are pre-installed). After changing Dev Container setup, **Rebuild Container** so `postCreateCommand` runs.

Verify locally (same gates as [CONTRIBUTING.md](CONTRIBUTING.md) and CI on `main`):

```bash
bash scripts/verify-no-em-dash.sh
dotnet format Octopus.TariffAnalyser.slnx --verify-no-changes
dotnet build Octopus.TariffAnalyser.slnx -c Release -warnaserror
dotnet test Octopus.TariffAnalyser.slnx -c Release --no-build
```

To run the web app with live Octopus data, see [docs/how-to/run-locally.md](docs/how-to/run-locally.md). In short: after `az login`, use Solo Dev Vault and `sv run aspire start` (secret mapping in [solo-vault.json](solo-vault.json); forks customise `vault` and secret names). Never commit API key values.

## Repository layout

| Path | Purpose |
|------|---------|
| `src/Octopus.TariffAnalyser` | Calculation core and Octopus integration (no UI) |
| `src/Octopus.TariffAnalyser.Web` | Blazor Web App (R1 Agile period cost at `/`) |
| `src/Octopus.TariffAnalyser.AppHost` | Aspire orchestration and secret parameters |
| `src/Octopus.TariffAnalyser.ServiceDefaults` | Shared telemetry and health defaults |
| `tests/Octopus.TariffAnalyser.Tests` | xUnit v3 tests for calculator and related behaviour |
| `docs/` | Product-facing explanations and how-tos ([index](docs/README.md)) |
| `specs/` | Epic slice roadmaps and future Spec Kit specs |
| `GOALS.md`, `SCOPE.md`, `CONVENTIONS.md` | Product and coding context for humans and agents |
| `ROADMAP.md` | Product epic roadmap; feature-scoped slice roadmaps under `specs/<epic>/roadmap.md` |
| `AGENTS.md` | Operating rules for coding agents |
| `.agents/skills/` | Agent Skills (`SKILL.md` per folder) |
| `.cursor/rules/`, `.cursor/commands/` | Optional Cursor-specific rules and commands |
| `.devcontainer/` | Dev Container for local VS Code / GitHub Codespaces |
| `plan/` | Release and PR policy, [tech stack](plan/tech-stack.md) (intended .NET, Aspire, Blazor Blueprint stack) |
| `Directory.Packages.props` | Central NuGet versions (including OctopusEnergy.Client) |
| `adr/` | Architectural decision records |
| `solo-vault.json` | Local secret name mapping for Solo Dev Vault (forks customise) |

**Provenance:** This repository began from [csharp-oss-template-full](https://github.com/markheydon/csharp-oss-template-full) (Aspire, Spec Kit, xUnit v3).

## Licence

MIT - see [LICENSE](LICENSE).