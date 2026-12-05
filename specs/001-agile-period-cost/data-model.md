# Data model: Personal Agile Period Cost

In-memory types for one run. Nothing in this slice is stored. Account access is configuration for the run, not a field on the report (FR-018).

Money rules: [spec.md](spec.md) FR-005 to FR-008. Time zone: Europe/London via `OctopusEnergyTime.AssumeEuropeLondon`.

## Analysis request

What the customer asks for after account and meter selection.

| Field | Rules |
| --- | --- |
| Account number | One `A-…` number from `ViewerDetail.AccountNumbers`. Required before meter load. |
| MPAN and meter serial | One import electricity meter. Required before pricing. |
| Start date, end date | Inclusive `DateOnly` values. Start must be on or before end. Both are whole Europe/London calendar dates (FR-016). |

Validation before any Octopus read of consumption or rates:

- A range that is not whole dates is rejected. The UI date control only offers dates, so a time portion never reaches the calculator.
- End before start is rejected.

## Account choice

| Field | Rules |
| --- | --- |
| Account number | One `A-…` number from viewer discovery. |
| Display label | Account number plus an optional property summary (address line 1, town, postcode joined for readability). Used only in the request form picker. |

Viewer discovery uses `GetViewerAsync` for account numbers only. For each number, `Accounts.GetAsync` loads meters and optional property summaries for labels. Account numbers the viewer lists but the key cannot load (403/404) are omitted from the picker. If none remain loadable → `NoAccounts` with an explanation that access may have lapsed.

Transitions (handled on the page before `RunReportAsync`, not as calculator outcomes):

- Zero loadable accounts → refusal `NoAccounts`. No meter call.
- One loadable account → selected automatically on page load.
- More than one → `BbSelect` in `ReportRequestForm` until the customer picks one. No automatic pick. Changing account clears the meter choice and reloads meters.

## Import meter

Derived from `Accounts.GetAsync`. Gas points are not mapped. A meter point is listed only when it is electricity and `IsExport` is not `true`.

| Field | Rules |
| --- | --- |
| MPAN | From the meter point. |
| Serial number | From a nested meter. One serial per listed row. |
| Agreements | Tariff code string, parsed `TariffCode` when `TryParse` succeeds, valid-from, valid-to. |
| Property summary | Optional. Address line 1, town, and postcode for the parent property, formatted for picker labels only. Not shown on the priced report. |

Transitions (FR-015, on the page before pricing):

- Zero import meters → refusal `NoImportMeter`.
- One import meter → selected automatically when meters load.
- More than one and none chosen → meter `BbSelect` in the request form; submit disabled until resolved.

Bills, payments, and other contact channels on the account payload are not read or rendered.

## Agreement window

The agreements on the chosen meter whose coverage overlaps the requested local range.

An agreement is **Agile import** when the parsed code has electricity fuel, single register, and `ProductCode` starting with `AGILE` (ignore case). See [research.md](research.md).

Transitions before pricing (FR-013, FR-014):

- More than one overlapping agreement → `MultipleAgreements`. The result names each tariff code and the dates it covers inside the range. No blended total.
- The single overlapping agreement is not Agile import → `NotAgile`. No Agile cost.
- No agreement overlaps the range → `NotAgile` (there is no Agile agreement in force). No cost.
- Exactly one Agile import agreement covers the whole range → continue. Standing-charge changes inside that agreement do not split it.

## Half-hour slot

One expected Europe/London half-hour in the range, including clock-change days (FR-012).

| Field | Rules |
| --- | --- |
| Local start | Exists in Europe/London. Not invented to force 48 slots. |
| Consumption kWh | From the reading whose interval start matches this slot, if there is exactly one. Otherwise null. Never interpolated. |
| Rounded consumption | Consumption rounded to 0.01 kWh, half-to-even, only when a reading exists (FR-005). |
| Unit rate inc VAT | Pence per kWh from `ValueIncVat`, only when exactly one standard unit rate covers the slot. |
| Standing charge is not stored per slot | Daily charge lives on the agreement day. |

**Covering rate:** a `TariffCharge` whose `[ValidFrom, ValidTo)` contains the slot start instant. `ValidTo == null` means open-ended. Overlap count is the app's count, not a single join result.

Classification after FR-019 has passed:

| Condition | Class | Priced? |
| --- | --- | --- |
| Exactly one reading and exactly one covering rate | Priced | Yes |
| No reading and no covering rate | Unmatched, nothing invented | No |
| Reading present, no covering rate | Unmatched, consumption shown | No |
| Covering rate present, no reading | Unmatched, no invented consumption | No |
| More than one reading or more than one covering rate | Unmatched, ambiguous | No |

Zero consumption with one rate is priced. The charge is zero and the kWh stays in priced consumption.

Charge for a priced slot, in pence, unrounded: rounded consumption multiplied by the inc-VAT unit rate. Negative rates reduce the sum.

## Agreement day

One Europe/London calendar date in the range.

| Field | Rules |
| --- | --- |
| Date | Inside the request. |
| Standing charge inc VAT | Pence per day from the standing-charge row in force on that date within the single agreement. |
| Rates complete | True when every expected slot that day has at least one published unit rate. |

FR-019, before any cost is calculated:

- If any day in the range is not rates-complete → outcome `UnpublishedRates`.
- Latest fully published end date: the latest date, on or before the requested end, such that every date from the requested start through that date is rates-complete. If the start date itself is not rates-complete, the message says so and does not invent an earlier end date inside the range.
- Unpublished slots are not turned into unmatched rows.

## Period cost report

The object the page binds to. One outcome per run.

### Outcomes

```text
ChooseAccount / ChooseMeter → reserved in `ReportOutcome` for copy hooks; live flow uses the request form instead
RejectedRange → stop
MultipleAgreements → stop
NotAgile → stop
NoAccounts / NoImportMeter → stop
UnpublishedRates → stop, no cost, no gap list
NoPricedHalfHour → gaps listed, no period total (FR-011)
Incomplete → at least one priced slot and at least one unmatched slot
Complete → every expected slot priced
```

`ApiFailure` (401, 403, 404, or a request exception from the SDK) stops with a short explanation and no cost. It is not an unmatched-interval list.

### Fields when Complete or Incomplete

| Field | Rules |
| --- | --- |
| Label | Historical Agile cost for this meter and range. Not an Octopus bill, not a comparison (FR-002). |
| VAT basis | Including VAT (FR-003). |
| Coverage | Complete, or incomplete. |
| Priced consumption | Sum of rounded kWh on priced slots. |
| Unpriced consumption | Sum of known consumption on unmatched slots. Slots with no reading contribute nothing. |
| Energy cost | Sum of unrounded slot charges, then one half-to-even rounding to the nearest penny. Displayed in pounds. |
| Standing charge | Sum of daily inc-VAT standing charges, then one half-to-even rounding to the nearest penny. Full range, not reduced for gaps (FR-007). Displayed in pounds. Day count shown. |
| Period total | Energy cost plus standing charge, in pounds, no further rounding (FR-006). On `Incomplete`, the total is labelled incomplete. |
| Effective average unit rate | Displayed energy cost in pence divided by priced consumption. Pence per kWh, 2 decimal places, half-to-even. Not applicable when priced consumption is zero (FR-008). Excludes standing charge. |
| Unmatched slots | Local start and consumption when a reading exists (FR-010). |
| Agreement | Tariff code and the dates it covers. |

### Fields when no half-hour is priced

No period total, no energy cost presented as the cost of the period, no standing-charge-only total (FR-011 and the "no readings" edge case). Gaps are listed when FR-019 passed. Average is not shown.

### Refusal payloads

| Outcome | What the customer sees |
| --- | --- |
| `MultipleAgreements` | Each tariff code and the dates it covers in the range. No total. |
| `NotAgile` | This slice only prices Agile on the agreement they were on. No total. |
| `UnpublishedRates` | Latest end date whose rates are fully published, or a statement that the start date is not fully published. Prompt to request a range that ends on or before a fully published date. No gap table. |
| `ChooseAccount` / `ChooseMeter` | The list to choose from. No total. |
| `RejectedRange` | Use whole local dates. No prorated standing charge. |

Negative energy cost is valid. The period total may be below the standing charge.

## Presentation series

Not a second cost model. Built only from a `Complete` or `Incomplete` report.

| Series | Source | Shown when |
| --- | --- | --- |
| Daily energy bars | For each local date, sum of unrounded priced slot charges, in pounds. Dates with no priced slot show a zero bar when other dates priced; the caption states bars are unrounded and the headline energy cost is the once-rounded period figure. | At least one priced slot whose unrounded energy charges sum to more than zero pounds for the period (all-zero consumption still prices but omits charts) |
| Day rate line | For the selected local date, inc-VAT unit rate at each priced slot, step line. Unmatched slots are gaps in the line, not zero prices. | Same condition as daily energy bars |

The selected day defaults to the start date. Changing it does not re-price the period and does not rank slots.

These series must not add monthly totals, a peak-window total, or a cheapest or dearest slot (FR-017).
