# Application contract: Agile period cost (R1)

**Audience**: `Octopus.TariffAnalyser` core ↔ `Octopus.TariffAnalyser.Web`  
**Spec**: FR-001–FR-024, SC-001–SC-006

This is not a public HTTP API. It defines **injectable application services** and result types the Blazor UI consumes. All money rules remain in the core implementation; the web project maps these types to view models only.

## IAgilePeriodCostService

Orchestrates Octopus reads and the deterministic calculator.

```csharp
/// <summary>
/// Loads accounts and meters permitted by the configured customer access, and computes Agile period costs.
/// </summary>
public interface IAgilePeriodCostService
{
    /// <summary>Returns accounts with display addresses. Maps SDK failures to <see cref="AgilePeriodCostError"/>.</summary>
    Task<Result<IReadOnlyList<AccountSummary>>> GetAccountsAsync(CancellationToken cancellationToken);

    /// <summary>Meters for one account with everyday fuel labels.</summary>
    Task<Result<IReadOnlyList<MeterSummary>>> GetMetersAsync(
        string accountNumber,
        CancellationToken cancellationToken);

    /// <summary>Default analysis period per FR-003 for the selected import meter (current or most recent past Agile agreement).</summary>
    Task<Result<AnalysisPeriod>> GetDefaultPeriodAsync(
        string accountNumber,
        string meterPointIdentifier,
        CancellationToken cancellationToken);

    /// <summary>Computes period cost for one import meter and inclusive UK dates.</summary>
    Task<Result<PeriodCostResult>> GetPeriodCostAsync(
        AgilePeriodCostRequest request,
        CancellationToken cancellationToken);
}
```

### AgilePeriodCostRequest

| Member | Type | Validation |
| --- | --- | --- |
| AccountNumber | string | Non-empty; allow-list from last successful `GetAccountsAsync` |
| MeterPointIdentifier | string | Non-empty; must be electricity import on account |
| StartDate | DateOnly | UK; `StartDate <= EndDate` |
| EndDate | DateOnly | UK; **must be ≤ yesterday (UK)** (FR-002); span ≤ 12 months where FR-003 applies |

### Result<T>

Discriminated success or failure (constitution VII):

- `Success` carries `T`.
- `Failure` carries `AgilePeriodCostError` (user-safe message, retry hint, no secrets).

### AgilePeriodCostErrorKind

| Kind | User-facing behaviour | Spec |
| --- | --- | --- |
| AccessDenied | Auth failed; retry | FR-022 |
| SupplierUnavailable | Transient; retry | FR-022 |
| NotAgileImport | Explain Agile import only | FR-014 |
| WrongMeterKind | Gas/export explanation | FR-020 |
| AgreementOverlap | Narrow period; no total | FR-013 |
| InvalidPeriod | Date validation | FR-002 |
| Unexpected | Generic retry; log internally | FR-022 |

## IAnalysisPeriodPresets

Pure UK-calendar helper (no I/O). Used by Blazor for FR-003a and unit-tested with fixed “today” clock injection.

```csharp
public interface IAnalysisPeriodPresets
{
  /// <summary>Computes preset ranges; end date respects existing customer end or yesterday (FR-003a).</summary>
  AnalysisPeriod Compute(PresetKind kind, DateOnly? customerEndDate, DateOnly ukYesterday);

  /// <summary>Returns true when dates pass FR-002 (inclusive, end ≤ yesterday).</summary>
  bool IsValidRange(DateOnly start, DateOnly end, DateOnly ukYesterday);
}
```

`PresetKind`: `Last7Days`, `Last30Days`, `ThisWeek`, `LastWeek`, `ThisMonth`, `LastMonth`.

## IAgilePeriodCalculator

Pure calculation (no Octopus I/O). Used by unit tests (FR-024, constitution VIII).

```csharp
public interface IAgilePeriodCalculator
{
  PeriodCostResult Calculate(
      AnalysisPeriod period,
      TariffAgreement agreement,
      IReadOnlyList<HalfHourConsumption> consumption,
      IReadOnlyList<TariffCharge> unitRates,
      IReadOnlyList<TariffCharge> standingCharges);
}
```

Input types align with [data-model.md](../data-model.md). Output matches `PeriodCostResult` below.

## DTO summaries

### AccountSummary

`AccountNumber`, `DisplayAddress` (nullable → UI shows FR-019 copy).

### MeterSummary

`MeterPointIdentifier`, `FuelLabel`, `PropertyAddress`, `CanCostAgileImport` (bool), `IsSelectableForAgileCost` (bool), `IneligibleReason` (nullable; e.g. never on Agile, wrong fuel).

When `IsSelectableForAgileCost` is false, UI shows the meter but must not start costing (FR-014, FR-021).

### AnalysisPeriod

`StartDate`, `EndDate` (DateOnly).

### PeriodCostResult

Maps to [data-model.md](../data-model.md) `PeriodCost` plus:

- `GapSummary NoPublishedRate`
- `GapSummary MissingReadings`
- `IReadOnlyDictionary<DateOnly, int> DailyEnergyCostPence`
- `IReadOnlyDictionary<DateOnly, decimal> DailyIncludedKwh`

Money integers are **pence** internally; UI formats to pounds for display (FR-009).

## Configuration binding (web host)

| Configuration key | Source | Maps to |
| --- | --- | --- |
| `OctopusEnergy:ApiKey` | Aspire AppHost reference to parameter `octopus-energy-api-key` (also `Parameters:octopus-energy-api-key` when running AppHost directly) | `OctopusEnergyClientOptions.ApiKey` |

Solo Dev Vault: [solo-vault.json](../../../solo-vault.json) sets `Parameters__octopus_energy_api_key` for `sv run aspire start`. Do not commit parameter values; document fallbacks in [quickstart.md](../quickstart.md).

## Non-goals (FR-025)

No methods for flat comparison, monthly split, peak window, tariff switch, or non-Agile tariffs in this contract.