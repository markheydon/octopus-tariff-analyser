# How to run the application locally

## When to use this guide

You want to build the solution, run automated tests without live Octopus data, or start the Blazor web app with your dashboard API key for slice **R1** (personal Agile period cost).

Contributor checks and pull request gates are in [CONTRIBUTING.md](../../CONTRIBUTING.md). A full manual validation checklist for R1 is in [specs/001-agile-period-cost/quickstart.md](../../specs/001-agile-period-cost/quickstart.md).

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) matching [global.json](../../global.json), or the repository [Dev Container](../../.devcontainer/devcontainer.json)
- For live Octopus calls: an Octopus **dashboard API key** with access to at least one account that has **Agile import** half-hourly electricity
- For Solo Dev Vault: Azure CLI signed in (`az login`) and permission to read the vault named in [solo-vault.json](../../solo-vault.json) (forks should point `vault` at their own Key Vault)

## Build and test (no live Octopus)

From the repository root:

```bash
bash scripts/verify-no-em-dash.sh
dotnet format Octopus.TariffAnalyser.slnx --verify-no-changes
dotnet build Octopus.TariffAnalyser.slnx -c Release -warnaserror
dotnet test Octopus.TariffAnalyser.slnx -c Release --no-build
```

Calculation behaviour is covered by unit tests under `tests/Octopus.TariffAnalyser.Tests/`; they do not call Octopus.

## Run with Aspire and Solo Dev Vault

The AppHost wires a secret parameter `octopus-energy-api-key` into `OctopusEnergy:ApiKey` on the web project. [solo-vault.json](../../solo-vault.json) maps `Parameters__octopus_energy_api_key` to that secret name.

From the repository root:

```bash
sv run aspire start
```

Alternatively:

```bash
sv run dotnet run --project src/Octopus.TariffAnalyser.AppHost
```

Open the **web** resource from the Aspire dashboard, or browse to the HTTPS URL from the web launch profile ([`https://localhost:7023`](https://localhost:7023) by default). The Agile period cost UI is at `/`.

**Deployment boundary:** v1 has no end-user sign-in; the server holds one API key. Treat the UI as single-operator, trusted-network only unless you add access controls. Do not expose the AppHost URL on the public internet without network restrictions or authentication.

## Run without Solo Dev Vault (development only)

Use user secrets or AppHost `appsettings.Development.json` (keep values out of git):

```json
{
  "Parameters": {
    "octopus-energy-api-key": "<your-dashboard-key>"
  }
}
```

Never commit API key values or paste them into issues, chat, or screenshots.

## Troubleshooting

- **`OctopusEnergy:ApiKey` is not set:** Ensure the Aspire parameter is provided via Vault, `Parameters` in AppHost settings, or environment as wired in [AppHost.cs](../../src/Octopus.TariffAnalyser.AppHost/AppHost.cs).
- **Build failures after pulling:** Run `dotnet restore Octopus.TariffAnalyser.slnx` and confirm your SDK matches `global.json`.
- **Account list empty or access errors:** Confirm the key has dashboard access to accounts with eligible import meters; see the R1 quickstart checklist for expected UI copy.