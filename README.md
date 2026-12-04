# Octopus Tariff Analyser

Analyse your Octopus Agile electricity usage and find out whether Agile has actually been saving you money.

The tool uses your real half-hourly smart-meter consumption, matches it to Agile unit rates and standing charges, and compares the result with meaningful alternatives (starting with a user-supplied flat tariff). Historical facts and counterfactual calculations are always labelled separately. This is retrospective analysis, not a forecast of future prices.

All Octopus data is retrieved through **[OctopusEnergy.Client](https://github.com/markheydon/octopus-energy-dotnet)**; this repository does not call the Octopus API directly.

## Status

The product is being bootstrapped. Delivery order and slice boundaries are in [ROADMAP.md](ROADMAP.md). Goals and boundaries: [GOALS.md](GOALS.md), [SCOPE.md](SCOPE.md).

## Quick start

In a dev environment with the .NET 10 SDK, or inside the [Dev Container](.devcontainer/devcontainer.json):

```bash
dotnet build Octopus.TariffAnalyser.slnx -c Release -warnaserror
dotnet test Octopus.TariffAnalyser.slnx -c Release --no-build
```

For live Octopus access during development, use a dashboard API key. Edit root [solo-vault.json](solo-vault.json): set `vault` to your Azure Key Vault name and ensure the secret named `octopus-energy-dashboard-api-key` holds your Octopus dashboard API key value. The file maps environment variable `OCTOPUS_ENERGY_API_KEY` to that secret. The Dev Container includes Azure CLI and **Solo Dev Vault** (`sv`); after `az login`, run child commands with `sv run -- dotnet …` so the key is not exported to the shell. Never commit API key values or personal vault overrides you do not intend to share.

## Repository layout

| Path | Purpose |
|------|---------|
| `GOALS.md`, `SCOPE.md`, `CONVENTIONS.md` | Product and coding context for humans and agents |
| `ROADMAP.md` | Spec Kit "spec of specs" for vertical delivery slices |
| `AGENTS.md` | Operating rules for coding agents |
| `.agents/skills/` | Agent Skills (`SKILL.md` per folder) |
| `.cursor/rules/`, `.cursor/commands/` | Optional Cursor-specific rules and commands |
| `.devcontainer/` | Dev Container for local VS Code / GitHub Codespaces |
| `plan/` | Release and PR policy |
| `adr/` | Architectural decision records |

**Template note:** This repo started from [csharp-oss-template-full](https://github.com/markheydon/csharp-oss-template-full) (Aspire, Spec Kit, xUnit v3). See [TEMPLATE.md](TEMPLATE.md) for rename and `specify init` steps before the first roadmap slice.

## Licence

MIT - see [LICENSE](LICENSE).