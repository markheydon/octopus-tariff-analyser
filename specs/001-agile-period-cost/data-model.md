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
- Loadable accounts, none of which has ever had an Agile import agreement → accounts stay visible, none can be selected, the page explains that, and no report runs.
- Exactly one selectable account → selected automatically after the account list has loaded. That selection does not read unit rates or standing charges.
- More than one selectable account → `BbSelect` until the customer picks one. No automatic pick. Changing account clears the meter choice and reloads meters. It does not read unit rates or standing charges.

## Meter on the request form

Derived from `Accounts.GetAsync`. Every meter the account payload exposes is listed, including gas and export. None of those is priced unless it is the chosen meter and it has an Agile import agreement.

| Field | Rules |
| --- | --- |
| MPAN or equivalent identifier | From the meter point. |
| Serial number | From a nested meter. One serial per listed row. |
| Fuel label | Electricity or gas when the payload says so. Omitted when fuel is unknown, and omitted when only one meter is listed. |
| Selectable | True when this meter has ever had an Agile import agreement, including an agreement that has ended. Otherwise the row is shown and cannot be selected. |
| Agreements | Tariff code string, parsed `TariffCode` when `TryParse` succeeds, valid-from, valid-to. Used to decide selectability and the date window. |
| Property summary | Optional. Address line 1, town, and postcode for the parent property, formatted for picker labels only. Not shown on the priced report. |

Transitions (FR-015, on the page before pricing):

- No selectable meter → the meters stay visible, the page explains that no Agile import agreement is available, and no report runs.
- Exactly one selectable meter → selected automatically when meters load. That selection does not read unit rates or standing charges. The date control then uses the agreement dates already on that meter (see Date bounds).
- More than one selectable meter → meter `BbSelect`; none is selected automatically; submit stays disabled until the customer chooses one. Choosing a meter does not read unit rates or standing charges. The date control then uses the agreement dates already on the chosen meter.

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
ChooseAccount / ChooseMeter → reserved enum values in `ReportOutcome` for refusal copy only; account and meter choice is always handled in `ReportRequestForm` and `AgilePeriodPage` before `RunReportAsync` (no calculator branch)
RejectedRange → stop
MultipleAgreements → stop
NotAgile → stop
NoAccounts / NoImportMeter → stop
UnpublishedRates → stop, no cost, no unmatched summary
NoPricedHalfHour → unmatched count and unpriced consumption, no period total, no period unit-rate view (FR-011)
Incomplete → at least one priced slot and at least one unmatched slot; period total labelled incomplete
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
| Unpriced consumption | Sum of known consumption on unmatched slots, each already rounded to 0.01 kWh. Slots with no reading contribute nothing. Shown even when the figure is 0.00 and the count is not zero (FR-010). |
| Energy cost | Sum of unrounded slot charges, then one half-to-even rounding to the nearest penny. Displayed in pounds. |
| Standing charge | Sum of daily inc-VAT standing charges, then one half-to-even rounding to the nearest penny. Full range, not reduced for gaps (FR-007). Displayed in pounds. Day count shown. |
| Period total | Energy cost plus standing charge, in pounds, no further rounding (FR-006). On `Incomplete`, the total is labelled incomplete. |
| Effective average unit rate | Displayed energy cost in pence divided by priced consumption. Pence per kWh, 2 decimal places, half-to-even. Not applicable when priced consumption is zero (FR-008). Excludes standing charge. |
| Unmatched count | How many expected half-hours are unmatched (FR-010). Not a list of those half-hours. |
| Agreement | Tariff code and the dates it covers. |
| Period unit-rate view | Present only when `PeriodTotalPounds` is present. One row per local date. See Presentation series. |

### Fields when no half-hour is priced

No period total, no energy cost presented as the cost of the period, no standing-charge-only total, no period unit-rate view (FR-011 and the "no readings" edge case). When FR-019 passed, the unmatched count and unpriced consumption are shown. Average is not shown. Each unmatched half-hour is not listed.

### Refusal payloads

| Outcome | What the customer sees |
| --- | --- |
| `MultipleAgreements` | Each tariff code and the dates it covers in the range. No total. |
| `NotAgile` | This slice only prices Agile on the agreement they were on. No total. |
| `UnpublishedRates` | Latest end date whose rates are fully published, or a statement that the start date is not fully published. Prompt to request a range that ends on or before a fully published date. No unmatched count and no period unit-rate view. |
| `ChooseAccount` / `ChooseMeter` | The list to choose from. No total. |
| `RejectedRange` | Use whole local dates. No prorated standing charge. |

Negative energy cost is valid. The period total may be below the standing charge.

## Date bounds

Not stored. Built when a selectable meter is chosen, from the Agile import agreements already on that meter. No `TariffRates` call. See [research.md](research.md) sections 5 and 11.

| Field | Rules |
| --- | --- |
| Known | True when at least one Agile import agreement on the meter has a `ValidFrom` the account payload supplied. `ValidTo` null means the agreement is open-ended. |
| Min date | When known: the earliest Agile agreement start, as a Europe/London date. When not known: no minimum. |
| Max date | When known and every Agile agreement has a `ValidTo`: the latest of those ends. When any agreement is open-ended, or bounds are not known: no maximum. Do not cap on today or on a latest published day. |
| Disabled dates | When known: any date that sits in none of the Agile agreements. When not known: none. |
| Single agreement | When known, a selected range must lie wholly inside one agreement. A range that starts in one and ends in another is not kept. When not known, the control allows it and the report run refuses it (`MultipleAgreements`). |
| Not known in time | If agreement dates are absent, or a non-catalogue Octopus call already in flight has not returned them within 3 seconds, `Known` is false and any whole Europe/London dates can be selected. Do not start the half-hour catalogue to make `Known` true. |

Presets are derived from these bounds and from today in Europe/London. "Last 7 days" ends on yesterday and never includes today. It is shortened to a known agreement start, and it is omitted when yesterday is before that start. "Last 30 days", "this month", and "this year" include today when today is inside a known agreement or when bounds are not known, and they are clipped to a known window. They are not moved to a latest fully published day. "Yesterday" and "last month" keep their own ends. A preset that would fall outside a known window is not offered.

`RatesComplete` and the latest fully published end date are not fields of date bounds. They are decided when the report runs (FR-019).

## Presentation series

Not a second cost model. Built in `ReportChartSeries` from slots already on a `Complete` or `Incomplete` report. The builder reads `UnitRateIncVatPence` and the unrounded slot charge. It does not price the period again.

Shown only when the report has a period total, including when every energy bar is £0. Absent when there is no period total.

One `PeriodDayRateRow` per local date from start through end:

| Field | Rules |
| --- | --- |
| Date | That Europe/London date. |
| Unrounded energy cost pounds | Sum of unrounded priced-slot charges on that date. Zero when none priced. Not penny-rounded. Not a second official energy cost. |
| Rate points | One point per expected slot that occurred. X is elapsed minutes from that date's local midnight instant. Y is the inc-VAT pence rate already used, or null when the slot is unmatched. A null is a gap, not zero. A half-hour that did not occur has no point and is not a gap. A negative rate stays negative. |

Shared scales, not callouts: rate Y includes 0 and every priced rate in the period; energy value axis uses the largest absolute daily pounds. The view does not name a cheapest or dearest slot or day, does not average the dates into one rate, and does not add a monthly or peak total (FR-017, FR-022).

There is no selected day. The view has no control, and it does not re-price the report.

## Read schedule

Not stored. The page enforces this order for one visit (FR-023). Account access stays configuration for the run.

| Step | What is read | What is not read |
| --- | --- | --- |
| First render | Nothing from Octopus. The form shell is visible. | Accounts, meters, unit rates, standing charges, consumption. |
| After that render | Account list: viewer account numbers, then each loadable account (meters, agreement product and dates, picker labels, fuel when available). Selectability comes from those agreements. | `TariffRates`, consumption. |
| Exactly one selectable account | Meters on that account, same account payload. | Unit rates, standing charges, consumption. |
| Automatic or manual meter selection | Nothing from Octopus. Date bounds are built from the agreements already on that meter. | Unit rates, standing charges, consumption, and the half-hour rate catalogue. |
| Customer opens the date control | Nothing further. Bounds and presets are the Date bounds for the meter already chosen. | Unit rates, standing charges, consumption. The picker does not wait for a rate catalogue. |
| Customer runs the report | Consumption, standard unit rates, and standing charges for the submitted range, then the calculator. This is the first `TariffRates` read. `RatesComplete` is decided here. | Bills, payments, gas consumption, and export consumption. |

Changing account or meter rebuilds date bounds from the new meter's agreements. It does not read unit rates. The report run still reads rates for the submitted range, so an unpublished day the control allowed is refused under FR-019.
