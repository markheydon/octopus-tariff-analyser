# Quickstart: Validate R1 (Personal Agile period cost)

End-to-end checks after implementation (`tasks.md` / `do-implement`). This guide does not duplicate calculation rules; see [spec.md](./spec.md) and [docs/explanation/calculation-defaults.md](../../docs/explanation/calculation-defaults.md).

## Prerequisites

- .NET 10 SDK ([global.json](../../global.json))
- Azure CLI logged in (`az login`) for Solo Dev Vault
- Octopus **dashboard API key** with access to at least one account with **Agile import** half-hourly electricity
- Optional: Dev Container per [README.md](../../README.md)

## Secret and Aspire parameter

[solo-vault.json](../../solo-vault.json) maps:

```json
"Parameters__octopus_energy_api_key": "octopus-energy-api-key"
```

Aspire AppHost must declare a matching secret parameter:

```csharp
builder.AddParameter("octopus-energy-api-key", secret: true);
```

Wire it to `OctopusEnergy:ApiKey` on the web project (see [contracts/agile-period-cost-application.md](./contracts/agile-period-cost-application.md)). The host uses that key to construct `IOctopusEnergyClient` (manual registration while [octopus-energy-dotnet#122](https://github.com/markheydon/octopus-energy-dotnet/issues/122) is open; see `src/Octopus.TariffAnalyser.Web/Program.cs`).

## Run with Solo Dev Vault

From repository root (after AppHost exists):

```bash
sv run aspire start
```

Or:

```bash
sv run dotnet run --project src/Octopus.TariffAnalyser.AppHost
```

Do not commit parameter values. Do not paste the API key into chat or screenshots.

## Deployment boundary

v1 has no end-user sign-in; the server holds one Octopus API key. Treat the web UI as **single-operator, trusted-network only** unless you add an access gate. The AppHost exposes external HTTP endpoints for local development convenience; do not expose that URL on the public internet without network controls or authentication.

### Without Vault (local only)

User secrets or AppHost `appsettings.Development.json`:

```json
{
  "Parameters": {
    "octopus-energy-api-key": "<your-dashboard-key>"
  }
}
```

Keep this file gitignored if used.

## Build and test (no live Octopus)

```bash
bash scripts/verify-no-em-dash.sh
dotnet format Octopus.TariffAnalyser.slnx --verify-no-changes
dotnet build Octopus.TariffAnalyser.slnx -c Release -warnaserror
dotnet test Octopus.TariffAnalyser.slnx -c Release --no-build
```

Calculator tests must fail if FR-005–FR-011 rounding or gap rules regress (SC-002).

## Manual UI validation checklist

Open the Aspire dashboard URL for the web resource, or browse directly to the HTTPS endpoint from the web **https** launch profile (`https://localhost:7023` when using default `launchSettings.json`).

### Theme (user story: appearance)

- [ ] **System** mode tracks OS light/dark when you change OS theme (or use browser emulation).
- [ ] **Light** and **Dark** override system and persist after refresh (no long flash of wrong theme on load).

### Progress and loading (FR-023, SC-006)

- [ ] On first load, skeleton placeholders appear in account and meter areas (not a blank page).
- [ ] Zero accounts or retryable account-list failure: message-only layout with **Try again**; no selectors or period controls until at least one account loads.
- [ ] **Try again** from zero accounts: message hides; skeletons show until load completes.
- [ ] Meter load: skeleton in meter area only; account selection visible; cannot change account until meters finish.
- [ ] Period cost: prior total, chart, and gaps clear immediately when a new attempt starts.
- [ ] After **30 seconds** without completion, in-progress ends with retryable timeout (no partial total).
- [ ] During period cost, start/end dates stay visible; presets and date picker remain usable; account and meter disabled.
- [ ] No £ total or chart data during loading.
- [ ] Throttled network: progress or shimmer visible for the whole wait (up to 30s cap).

### Period presets and dates (FR-003, FR-003a)

- [ ] After meter select, FR-003 dates appear but **no** cost until preset or date-picker **close** with valid range (no **Use default period** button).
- [ ] **Last 7** / **Last 30** set inclusive UK day counts; rolling end defaults to yesterday unless a valid earlier end was chosen.
- [ ] **This week** / **Last week** use UK Monday–Sunday; **This week** end does not exceed yesterday.
- [ ] **This month** / **Last month** use UK calendar month boundaries.
- [ ] Range longer than twelve UK months (month-end clamping): validation feedback; dates stay in controls; no cost.
- [ ] Preset that triggers agreement overlap keeps chosen dates and shows FR-013 message with no cost.
- [ ] Retryable cost failure: new preset or valid date close starts fresh run without **Try again**.

### Core cost (User Story 1)

- [ ] **SC-001**: After the loading state clears, you can read period total, standing charge, and average rate (or the primary “credit” headline) within **one minute** without scrolling past the first viewport on a typical laptop width.
- [ ] Default period ends yesterday (or past agreement last day if earlier) and respects 12-month cap (FR-003, FR-014).
- [ ] Period total equals energy + standing; VAT disclaimer visible (FR-015, FR-016).
- [ ] When matched half-hours exist: daily **energy cost** chart is default; switch to **consumption** works (FR-017); full date axis with zero-fill days.
- [ ] When **zero** matched half-hours: no daily chart area; standing and gaps still shown (FR-017).
- [ ] Sum of daily energy cost matches stated energy charge to the penny (SC-005).

### Accounts and meters (User Story 2)

- [ ] Closed account placeholder **Choose account** when none selected (no count hint).
- [ ] Accounts show number **and** address in open list (FR-019).
- [ ] Closed meter shows everyday label when selected; **Choose meter** when multiple eligible and none chosen (FR-020).
- [ ] Sole eligible import meter auto-selected after meters load; FR-003 dates prefilled (FR-021).
- [ ] Meters show everyday fuel labels; meter id is secondary (FR-020).
- [ ] Gas and export meters appear as **disabled** picker options with a short reason; they cannot be selected for Agile cost (FR-014, FR-020).
- [ ] Account with no FR-014-eligible electricity import meter shows explanation only; no period cost (FR-021).
- [ ] Single account + single eligible meter: no extra summary block before cost (FR-018).

### Gaps and overlap

- [ ] If test data has rate gaps: separate **No published rate** section, combined kWh two decimals, 10-time cap + **Show all** (FR-011).
- [ ] Missing readings section separate from rate gaps (FR-011 clarifications).
- [ ] End-date gaps: single “may still be updating” note (FR-012), not merged into gap lists.
- [ ] Period spanning two agreements shows overlap message, dates unchanged, no blended total (FR-013).
- [ ] Never-on-Agile import meter visible but disabled with reason (FR-014).

### Failure

- [ ] Invalid/revoked key: retryable failure, **Try again**, no key in message (FR-022).
- [ ] **Try again** during in-progress: hidden/disabled until attempt ends.
- [ ] FR-013 / date validation / never Agile: blocking copy without **Try again**.

## Reviewer penny check (SC-002)

Use a fixed fixture test in `Octopus.TariffAnalyser.Tests` documented in the test name (negative rate, unmatched half-hour). Reviewer recomputes from the same inputs and matches `PeriodCostResult` pennies and average rate display.