# Octopus Tariff Analyser

Analyse your Octopus Agile electricity usage and find out whether Agile has actually been saving you money.

The tool uses your real half-hourly smart-meter consumption, matches it to Agile unit rates and standing charges, and compares the result with meaningful alternatives (starting with a user-supplied flat tariff). Historical facts and counterfactual calculations are always labelled separately. This is retrospective analysis, not a forecast of future prices.

All Octopus data is retrieved through **[OctopusEnergy.Client](https://github.com/markheydon/octopus-energy-dotnet)**; this repository does not call the Octopus API directly.

## Status

The product is being bootstrapped: goals, scope, calculation rules, and delivery roadmaps are in place, but there is **no application or test code** in the tree yet, no runnable CLI or UI, and no release artifact. The first vertical slice is **R1** (personal Agile period cost) in [specs/retrospective-agile-analysis/roadmap.md](specs/retrospective-agile-analysis/roadmap.md). Product epics: [ROADMAP.md](ROADMAP.md). Goals and boundaries: [GOALS.md](GOALS.md), [SCOPE.md](SCOPE.md). How money totals and counterfactuals will be labelled: [docs/explanation/calculation-defaults.md](docs/explanation/calculation-defaults.md).

## Quick start

Use the [.NET 10 SDK](https://dotnet.microsoft.com/download) pinned in [global.json](global.json), or open the [Dev Container](.devcontainer/devcontainer.json) in VS Code or GitHub Codespaces (Aspire CLI, Spec Kit, Azure CLI, Solo Dev Vault, and Playwright Agent CLI for coding agents are pre-installed). After changing Dev Container setup, **Rebuild Container** so `postCreateCommand` runs.

After the first projects are added under `src/` and `tests/` and referenced from [Octopus.TariffAnalyser.slnx](Octopus.TariffAnalyser.slnx), verify locally:

```bash
dotnet build Octopus.TariffAnalyser.slnx -c Release -warnaserror
dotnet test Octopus.TariffAnalyser.slnx -c Release --no-build
```

Until then, the solution file only reserves `src/` and `tests/` folders; `dotnet build` has nothing to compile. GitHub Actions on `main` use the same solution file and will not pass the build step until projects are added ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)). [CONTRIBUTING.md](CONTRIBUTING.md) lists local checks for pull requests once projects exist.

For live Octopus access during development, use a dashboard API key. Root [solo-vault.json](solo-vault.json) maps `OCTOPUS_ENERGY_API_KEY` to Key Vault secret `octopus-energy-api-key` (shared with other Mark Heydon Octopus tooling). Forks should point `vault` and secret names at their own Key Vault. The Dev Container includes Azure CLI and **Solo Dev Vault** (`sv`); after `az login`, wrap commands that need the key in `sv run` (no `--` separator), for example `sv run dotnet run --project src/Octopus.TariffAnalyser` once a host project exists. When an Aspire AppHost is added, follow [plan/tech-stack.md](plan/tech-stack.md) for secret parameters and `aspire start`. Never commit API key values.

## Repository layout

| Path | Purpose |
|------|---------|
| `src/` | Application projects (added per roadmap slice; currently empty) |
| `tests/` | xUnit v3 test projects (added with application code; currently empty) |
| `docs/` | Product-facing explanations and how-tos ([index](docs/README.md)) |
| `specs/` | Epic slice roadmaps and future Spec Kit specs |
| `GOALS.md`, `SCOPE.md`, `CONVENTIONS.md` | Product and coding context for humans and agents |
| `ROADMAP.md` | Product epic roadmap; feature-scoped slice roadmaps under `specs/<epic>/roadmap.md` |
| `AGENTS.md` | Operating rules for coding agents |
| `.agents/skills/` | Agent Skills (`SKILL.md` per folder) |
| `.cursor/rules/`, `.cursor/commands/` | Optional Cursor-specific rules and commands |
| `.devcontainer/` | Dev Container for local VS Code / GitHub Codespaces |
| `plan/` | Release and PR policy, [tech stack](plan/tech-stack.md) (intended .NET, Aspire, Blazor Blueprint stack) |
| `Directory.Packages.props` | Central NuGet versions (including OctopusEnergy.Client) for when projects land |
| `adr/` | Architectural decision records |
| `solo-vault.json` | Local secret name mapping for Solo Dev Vault (forks customise) |

**Provenance:** This repository began from [csharp-oss-template-full](https://github.com/markheydon/csharp-oss-template-full) (Aspire, Spec Kit, xUnit v3).

## Licence

MIT - see [LICENSE](LICENSE).