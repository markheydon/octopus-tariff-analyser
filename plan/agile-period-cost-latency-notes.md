# Agile period cost: latency notes (future consideration)

**Status:** Recorded for a later performance pass. No R1 spec change.

**Context:** Exploratory testing (December 2026) and follow-up review noted that **Last month** (and similar presets) can feel slow even when the UI behaves correctly. Investigation showed the bottleneck is remote Octopus preparation, not the Blazor shell or the in-process calculator.

## Current behaviour

`AgilePeriodCostService.GetPeriodCostAsync` runs steps **strictly in sequence**:

1. `GetElectricityMeterAsync` (includes a full `Accounts.GetAsync` via `FindElectricityMeterPointAsync`)
2. `GetElectricityConsumptionAsync` (another `Accounts.GetAsync`, then paginated half-hourly consumption for the period)
3. `GetStandardUnitRatesAsync` (paginated unit rates for the same period)
4. `GetStandingChargesAsync` (paginated standing charges)
5. `AgilePeriodCalculator.Calculate` (typically milliseconds for one month)

Earlier in the same session, selecting an account may already have called `GetMetersAsync` and `GetDefaultPeriodAsync`, each incurring further account/meter reads. There is **no session cache** of meter snapshots or consumption ([spec research](../specs/001-agile-period-cost/research.md): proportionate R1, SC-001 is UX “within one minute”, not sub-second API).

## Likely wins (if we optimise later)

| Area | Observation |
| --- | --- |
| Parallel I/O | Once the tariff code is known, consumption, unit rates, and standing charges are independent and could run with `Task.WhenAll`; wall clock today is closer to the **sum** of those calls than their **max**. |
| Duplicate account loads | `FindElectricityMeterPointAsync` runs twice per cost attempt (meter + consumption). Reuse one account/meter resolution per attempt, or reuse data from meter list / default-period prefill. |
| Session reuse | `GetDefaultPeriodAsync` already loads agreements; `GetPeriodCostAsync` reloads the same meter. A short-lived scoped cache (account + selected meter snapshot) would cut repeated Kraken round trips without FR-025 persistence. |
| Shorter presets | **Last 7 days** moves less half-hourly data; product copy can steer impatient users without code changes. |

## Out of scope for a latency pass unless spec changes

- Database or cross-session caching of consumption (FR-025).
- Changing Octopus API pagination or rate limits.
- Removing gas/export from the meter list (FR-020 / FR-014: visible for identification).

## Verification if implemented

- Compare wall-clock time for **Last month** before/after on a real Agile import meter (same account, same period).
- Keep **30 second** preparation cap and cancellation behaviour (FR-023, SC-006).
- Full `dotnet test` and a quick Playwright preset check after any coordinator/service refactor.