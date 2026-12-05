# Octopus Tariff Analyser

Analyse your Octopus Agile electricity usage and find out whether Agile has actually been saving you money.

The tool uses your real half-hourly smart-meter consumption, matches it to Agile unit rates and standing charges, and compares the result with meaningful alternatives (starting with a user-supplied flat tariff). Historical facts and counterfactual calculations are always labelled separately. This is retrospective analysis, not a forecast of future prices.

All Octopus data is retrieved through **[OctopusEnergy.Client](https://github.com/markheydon/octopus-energy-dotnet)**; this repository does not call the Octopus API directly.

## Status

The product is being bootstrapped: the solution builds and tests, but there is no supported CLI or release artifact yet. Product epics are in [ROADMAP.md](ROADMAP.md); v1 delivery slices (Spec Kit "spec of specs") are in [specs/v1-retrospective-agile-analysis/roadmap.md](specs/v1-retrospective-agile-analysis/roadmap.md). Goals and boundaries: [GOALS.md](GOALS.md), [SCOPE.md](SCOPE.md). How money totals and counterfactuals will be labelled: [docs/explanation/calculation-defaults.md](docs/explanation/calculation-defaults.md).

## Quick start

In a dev environment with the .NET 10 SDK, or inside the [Dev Container](.devcontainer/devcontainer.json):

```bash
dotnet build Octopus.TariffAnalyser.slnx -c Release -warnaserror
dotnet test Octopus.TariffAnalyser.slnx -c Release --no-build
```

For live Octopus access during development, use a dashboard API key. Root [solo-vault.json](solo-vault.json) maps `OCTOPUS_ENERGY_API_KEY` to Key Vault secret `octopus-energy-api-key` (shared with other Mark Heydon Octopus tooling). Forks should point `vault` and secret names at their own Key Vault. The Dev Container includes Azure CLI and **Solo Dev Vault** (`sv`); after `az login`, wrap commands that need the key in `sv run` (no `--` separator), for example `sv run aspire secret set Parameters:octopus-api-key --envvar OCTOPUS_ENERGY_API_KEY --apphost src/Octopus.TariffAnalyser.AppHost --non-interactive`. After the parameter is stored, use plain `aspire start`; you do not need `sv run` for every Aspire command. Never commit API key values.

## Repository layout

| Path | Purpose |
|------|---------|
| `src/Octopus.TariffAnalyser/` | Application code (grows with roadmap slices) |
| `tests/Octopus.TariffAnalyser.Tests/` | xUnit v3 tests |
| `docs/` | Product-facing explanations and how-tos ([index](docs/README.md)) |
| `specs/` | Epic slice roadmaps and future Spec Kit specs |
| `GOALS.md`, `SCOPE.md`, `CONVENTIONS.md` | Product and coding context for humans and agents |
| `ROADMAP.md` | Product epic roadmap; feature-scoped slice roadmaps under `specs/<epic>/roadmap.md` |
| `AGENTS.md` | Operating rules for coding agents |
| `.agents/skills/` | Agent Skills (`SKILL.md` per folder) |
| `.cursor/rules/`, `.cursor/commands/` | Optional Cursor-specific rules and commands |
| `.devcontainer/` | Dev Container for local VS Code / GitHub Codespaces |
| `plan/` | Release and PR policy |
| `adr/` | Architectural decision records |
| `solo-vault.json` | Local secret name mapping for Solo Dev Vault (forks customise) |

**Template note:** This repo started from [csharp-oss-template-full](https://github.com/markheydon/csharp-oss-template-full) (Aspire, Spec Kit, xUnit v3). See [TEMPLATE.md](TEMPLATE.md) for template maintenance, optional stack removal, and Spec Kit `specify init` when you are ready to run a slice cycle.

## Licence

MIT - see [LICENSE](LICENSE).