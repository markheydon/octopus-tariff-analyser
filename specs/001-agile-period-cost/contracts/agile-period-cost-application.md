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
| EndDate | DateOnly | UK; **must be ≤ yesterday (UK)** (FR-002) |

Period span MUST satisfy FR-002 twelve-month rule (month-end clamping). Invalid spans return `InvalidPeriod` without calling Octopus for costing.

### Result<T>

Discriminated success or failure (constitution VII):

- `Success` carries `T`.
- `Failure` carries `AgilePeriodCostError` (user-safe message, retry hint, no secrets).

### AgilePeriodCostErrorKind

| Kind | User-facing behaviour | Retry step | Spec |
| --- | --- | --- | --- |
| AccessDenied | Neutral access wording (no API/key/token labels); auth failed | AccountList or per failing call | FR-022 |
| SupplierUnavailable | Transient | Same step that failed | FR-022 |
| NoAccountsReturned | Neutral access wording; no API/key labels | AccountList | FR-022 |
| PreparationTimedOut | Plain language; may suggest shorter period | Same step | FR-023 |
| NotAgileImport | Explain Agile import only | *(none)* | FR-014 |
| WrongMeterKind | Wrong fuel, meter not on account, multi-serial MPAN, or missing serial (blocking) | *(none)* | FR-014, FR-020 |
| NoEligibleImportMeter | Explain none on account | *(none)* | FR-021 |
| AgreementOverlap | Narrow period; no total | *(none)* | FR-013 |
| InvalidPeriod | Date / twelve-month validation | *(none)* | FR-002 |
| Unexpected | Generic message | Same step | FR-022 |

`AgilePeriodCostError` carries `IsRetryable` and `RetryStep` aligned with [data-model.md](../data-model.md) `UserVisibleError`. Never include API keys, tokens, or full consumption dumps in messages (FR-022).

## IAnalysisPeriodPresets

Pure UK-calendar helper (no I/O). Used by Blazor for FR-003a and unit-tested with fixed “today” clock injection.

```csharp
public interface IAnalysisPeriodPresets
{
  /// <summary>Computes preset ranges; end date respects existing customer end or yesterday (FR-003a).</summary>
  AnalysisPeriod Compute(PresetKind kind, DateOnly? customerEndDate, DateOnly ukYesterday);

  /// <summary>Returns true when dates pass FR-002 (inclusive, end ≤ yesterday, twelve-month cap with month-end clamping).</summary>
  bool IsValidRange(DateOnly start, DateOnly end, DateOnly ukYesterday);

  /// <summary>Earliest allowed start for an end date per FR-002 month-end clamping.</summary>
  DateOnly MinStartDateForEnd(DateOnly endDate);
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

When `IsSelectableForAgileCost` is false, UI lists the meter as a **disabled** picker item with `IneligibleReason` (gas, export, never-on-Agile) and must not start costing (FR-014, FR-021).

**WrongMeterKind** examples (non-retryable): meter point not found on account; electricity meter with more than one register serial; gas/export if validated at service layer despite UI disabled state.

### AnalysisPeriod

`StartDate`, `EndDate` (DateOnly).

### PeriodCostResult

Maps to [data-model.md](../data-model.md) `PeriodCost` plus:

- `GapSummary NoPublishedRate`
- `GapSummary MissingReadings`
- `int MatchedHalfHourCount` (zero → UI omits FR-017 chart)
- `IReadOnlyDictionary<DateOnly, int>? DailyEnergyCostPence` (null when chart omitted)
- `IReadOnlyDictionary<DateOnly, decimal>? DailyIncludedKwh`

Money integers are **pence** internally; UI formats to pounds for display (FR-009).

## Operation timeouts (web layer)

The web host MUST cancel each preparation call via `CancellationToken` linked to a **30 second** timeout from when the step’s in-progress UI is shown (FR-023). Map timeout to `PreparationTimedOut` with retry for that step. Calculator and preset logic remain synchronous and are not subject to this watchdog except when wrapped inside `GetPeriodCostAsync`.

## Configuration binding (web host)

| Configuration key | Source | Maps to |
| --- | --- | --- |
| `OctopusEnergy:ApiKey` | Aspire AppHost reference to parameter `octopus-energy-api-key` (also `Parameters:octopus-energy-api-key` when running AppHost directly) | `OctopusEnergyClientOptions.ApiKey` |

Solo Dev Vault: [solo-vault.json](../../../solo-vault.json) sets `Parameters__octopus_energy_api_key` for `sv run aspire start`. Do not commit parameter values; document fallbacks in [quickstart.md](../quickstart.md).

## Non-goals (FR-025)

No methods for flat comparison, monthly split, peak window, tariff switch, or non-Agile tariffs in this contract.