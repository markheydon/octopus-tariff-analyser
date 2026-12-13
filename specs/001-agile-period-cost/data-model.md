# Data model: Personal Agile period cost (R1)

**Feature**: `specs/001-agile-period-cost`  
**Spec traceability**: Key entities in spec.md; this document adds implementation-oriented fields and validation.

## Overview

```mermaid
erDiagram
    CustomerAccess ||--o{ Account : opens
    Account ||--o{ Property : has
    Property ||--o{ Meter : has
    Meter ||--o{ TariffAgreement : history
    Meter ||--o{ HalfHourConsumption : readings
    TariffAgreement ||--o{ TariffCharge : rates
    AnalysisPeriod ||--o{ MatchedHalfHour : produces
    AnalysisPeriod ||--o{ PeriodCost : aggregates
    PeriodCost ||--o| GapSummary : may_include
```

## CustomerAccess

Represents the dashboard API key permission. **Never** stored in domain results or error messages.

| Field | Type | Notes |
| --- | --- | --- |
| *(configured)* | secret string | Aspire parameter → `OctopusEnergyClientOptions.ApiKey` |

**Validation**: Must be non-empty before any Octopus call; failure → explicit auth error, no retry hint that exposes the key.

## Account (presentation + selection)

| Field | Type | Rules |
| --- | --- | --- |
| AccountNumber | string | From SDK; show with address (FR-019) |
| DisplayAddress | string? | Primary label; if null, show “No address available” (FR-019) |
| Properties | list<Property> | For multi-property meters (FR-020) |

**State**: `SelectedAccountId` in UI session only.

## Property

| Field | Type | Rules |
| --- | --- | --- |
| AddressLine | string | Supplier address text |
| Meters | list<Meter> | |

## Meter

| Field | Type | Rules |
| --- | --- | --- |
| MeterPointIdentifier | string | Same value as `MeterSummary.MeterPointIdentifier` in [agile-period-cost-application.md](./contracts/agile-period-cost-application.md); secondary display only, not the sole closed-state label (FR-020) |
| FuelLabel | enum-like string | `Electricity import`, `Electricity export`, `Gas` (FR-020) |
| PropertyAddress | string | Shown when multiple properties on one account (FR-020) |
| CanCostAgileImport | bool | True when electricity import meter has Agile import agreement history (maps to `MeterSummary.CanCostAgileImport` in [agile-period-cost-application.md](./contracts/agile-period-cost-application.md)) |
| IsSelectableForAgileCost | bool | True when the customer may select this meter for period cost (maps to `MeterSummary.IsSelectableForAgileCost`) |
| IneligibleReason | string? | Short user-facing reason when `IsSelectableForAgileCost` is false (e.g. never on Agile, wrong fuel); maps to `MeterSummary.IneligibleReason` (FR-014) |
| AgileImportAgreements | list<TariffAgreement> | Filtered to Agile import product for costing eligibility |

**Selection rules**:

- Only **electricity import** meters with at least one Agile import agreement history may run period cost (FR-014).
- When `IsSelectableForAgileCost` is false: meter appears in the open list as a **disabled** picker item with `IneligibleReason` on the option (never-on-Agile import, gas, electricity export). The customer cannot select it to start costing.
- Costing requires exactly one supplier register serial for the import meter point; zero or multiple serials yield blocking `WrongMeterKind` at read time (FR-014).

## TariffAgreement

| Field | Type | Rules |
| --- | --- | --- |
| TariffCode | string | Must identify Agile half-hourly import for R1 |
| ValidFrom | DateTimeOffset | UK-relevant agreement start |
| ValidTo | DateTimeOffset? | Open-ended if null |
| IsAgileImport | bool | Derived; non-Agile → refuse with message (FR-014) |

**Transitions**:

- **Single agreement covers period**: costing allowed.
- **Overlap >1 electricity agreement in period**: `AgreementOverlap` error, no total (FR-013). Overlap checks treat inclusive UK period bounds as Europe/London-local instants (`AgreementCoverage` uses `OctopusEnergyTime.AssumeEuropeLondon` for window edges).

## AnalysisPeriod

| Field | Type | Rules |
| --- | --- | --- |
| StartDate | DateOnly | UK calendar, inclusive (FR-002) |
| EndDate | DateOnly | UK calendar, inclusive (FR-002) |
| HalfHours | derived sequence | Half-hour **starts** in `[start 00:00, day after end 00:00)` UK local |

**Default** (FR-003): longest span ending **min(yesterday UK, agreement last day)** inside **default Agile agreement** (current Agile import if present; else most recent past Agile import by end date), max **12 months**.

**Presets** (FR-003a): see `IAnalysisPeriodPresets` in [agile-period-cost-application.md](./contracts/agile-period-cost-application.md); presets update UI controls only; FR-013 overlap does not auto-clip dates.

**Validation**:

- `EndDate <= yesterday` (UK) always (FR-002).
- `StartDate <= EndDate`.
- `StartDate` MUST NOT be earlier than `EndDate` minus twelve UK calendar months with **month-end clamping** when the day does not exist in the target month (FR-002).
- Span must lie within exactly one `TariffAgreement` for costing (FR-013); past-only Agile ranges allowed when not on Agile today (FR-014).
- Invalid span (including >12 months): validation feedback in UI; dates stay in controls; no period cost until valid (FR-003a).

## HalfHourConsumption

| Field | Type | Rules |
| --- | --- | --- |
| IntervalStart | DateTimeOffset | UK half-hour start |
| RawKwh | decimal? | `null` = missing reading; `0` = reported zero |
| RoundedKwh | decimal | Half-to-even to 0.01 kWh before rate multiply (FR-005) |

## TariffCharge (rate or standing)

SDK-aligned; calculator uses:

| Use | Source |
| --- | --- |
| Unit rate (p/kWh, VAT inclusive) | `TariffCharge` windows from `IOctopusEnergyClient.TariffRates` |
| Standing charge (p/day, VAT inclusive) | Daily standing rows per calendar day in period (FR-008) |

## MatchedHalfHour

| Field | Type | Rules |
| --- | --- | --- |
| IntervalStart | DateTimeOffset | |
| RoundedKwh | decimal | |
| UnitRatePencePerKwh | decimal | VAT inclusive |
| EnergyChargePence | decimal | Unrounded pence (FR-006) |

## ExcludedHalfHour (no published rate)

| Field | Type | Rules |
| --- | --- | --- |
| IntervalStart | DateTimeOffset | |
| UnroundedKwh | decimal | Combined for summary (FR-011) |

## MissingHalfHour

| Field | Type | Rules |
| --- | --- | --- |
| IntervalStart | DateTimeOffset | No kWh aggregate (FR-011) |

## GapSummary

Two separate instances on `PeriodCost`: `NoPublishedRate`, `MissingReadings`.

| Field | Type | Rules |
| --- | --- | --- |
| HalfHourCount | int | Always visible |
| CombinedExcludedKwh | decimal? | Only for no-published-rate |
| IntervalStarts | list<DateTimeOffset> | Cap **10** on screen; full list behind **Show all** (FR-011) |

## PeriodCost (aggregate result)

**Application DTO**: `PeriodCostResult` in core (same fields; name used in contracts and tasks).

| Field | Type | Rules |
| --- | --- | --- |
| NoPublishedRate | GapSummary | Separate gap section for half-hours with consumption but no published unit rate (FR-011) |
| MissingReadings | GapSummary | Separate gap section for half-hours with no kWh reading (FR-011) |
| EnergyChargePence | int | Rounded half away from zero from sum of half-hours (FR-007) |
| StandingChargePence | int | Per-day sum rounded half away from zero (FR-008) |
| PeriodTotalPence | int | Sum of displayed energy + standing (FR-009) |
| IncludedKwh | decimal | Sum of rounded kWh for matched half-hours; **display** two decimal places (FR-016) |
| EffectiveAverageRatePencePerKwh | decimal? | Omit when included kWh is zero (FR-010) |
| IsIncomplete | bool | True if any gap or missing readings (FR-012) |
| IsCredit | bool | Period total negative (FR-009) |
| DailyEnergyCostPence | dict<DateOnly,int>? | Energy only per day for chart; **every** day in `[StartDate, EndDate]` when chart is shown (zero if none); **null** when zero matched half-hours (omit chart) (FR-017) |
| DailyIncludedKwh | dict<DateOnly,decimal>? | Same as daily cost series; omitted with chart when no matched half-hours (FR-017) |
| MatchedHalfHourCount | int | When zero, UI omits FR-017 chart region |
| ShowEndDateUpdatingNote | bool | True when end date has missing readings and/or no-published-rate gaps (FR-012) |
| VatDisclaimer | string | Fixed copy: includes VAT, historical fact (FR-015) |

**Invariants**:

- Same inputs + fixed rate/consumption inputs → identical pennies (FR-024).
- Standing charge excluded from effective average rate (FR-010).

## UiSessionState (Blazor, not persisted)

State machine for the period-cost page. Only one **preparation step** runs at a time per FR-023; each step has a **30 second** watchdog from when its in-progress UI is shown.

| State | Meaning | Visible UI |
| --- | --- | --- |
| `LoadingAccountList` | First visit or step-scoped account reload | Skeletons in account + meter areas; no selectors (FR-023) |
| `AccountListMessageOnly` | Account load ended retryably: zero accounts, timeout, access denied, supplier error | Plain-language message + **Try again** only; hide account, meter, period controls (FR-022, FR-023) |
| `SelectorsIdle` | ≥1 account loaded; no cost in flight | Interactive selectors per rules below |
| `LoadingMeters` | Meter list for selected account | Account shows selection; meter area skeleton; account change disabled (FR-023) |
| `MeterListFailed` | Retryable meter load failure | Same account kept; message + **Try again** (meter reload only) |
| `AwaitingCostTrigger` | Eligible meter selected; FR-003 dates in controls | Presets + date enabled; no period total yet (FR-003, FR-003a) |
| `LoadingPeriodCost` | Cost for current account, meter, dates | Dates visible; presets/date enabled (cancel prior attempt); account/meter disabled (FR-023) |
| `PeriodCostReady` | Success | FR-016 figures, FR-017 chart if matched count > 0, gaps |
| `PeriodCostBlocking` | FR-013, FR-014, FR-002 validation, wrong meter | Explanation only; no **Try again** (FR-022) |
| `PeriodCostRetryableFailure` | Timeout, supplier, unexpected | No partial totals; **Try again** repeats same account, meter, dates |

**Selector copy**:

- Closed account with none chosen: placeholder **Choose account** (no count hint) (FR-019).
- Closed meter with multiple eligible import meters and none chosen: **Choose meter** (FR-020).
- Closed meter when selected: everyday label as in list (e.g. **Electricity import · {address}**); meter id not alone (FR-020).

**Result clearing**: Any new preparation attempt (`Try again`, preset, valid date-picker close, account/meter change) MUST clear prior period total, chart, and gap sections immediately (FR-023).

**Summary block** (FR-018): Shown before cost only when multiple accounts or multiple meters on the account make confusion likely; single account + single eligible meter uses selectors only until a result exists.

## UserVisibleError

| Field | Type | Rules |
| --- | --- | --- |
| Code | string | Internal; not shown verbatim if it risks leaking secrets |
| Message | string | What failed (FR-022) |
| IsRetryable | bool | When true, show **Try again** for the failed step only; hidden while that step is in-progress |
| RetryStep | enum | `AccountList`, `MeterList`, `PeriodCost` (FR-022 step-scoped retry) |
| UseNeutralAccessWording | bool | True for zero-accounts success; no API/key/token labels (FR-022) |