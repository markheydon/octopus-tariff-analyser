# Contract: Agile period cost screen

One Interactive Server page. BlazorBlueprint components. The page owns workflow state and passes data down. Children raise callbacks. They do not fetch Octopus data and do not mutate parameters.

Calculation and Octopus reads sit behind one application service. The page does not call `OctopusEnergyClient` directly.

## Component tree

```text
AgilePeriodPage                         page, owns the run
├── ReportRequestForm                   account, meter, dates, submit
├── ReportRunProgress                   loading meters or running report
├── RefusalAlert                        blocking explanation
├── CostSummary                         headline figures, gap summary
│   └── SummaryFigure                   one labelled amount (repeated)
└── PeriodUnitRateView                  every date, only with a period total
    └── PeriodDayRateRow                one date, one bar, one small rate line
```

| Component | Action | State it owns | Role |
| --- | --- | --- | --- |
| `AgilePeriodPage` | Revise | Account list, selected account, meter list, selected meter, date range, report, loading and error | Paint the form before any Octopus read. Then load choices. Build date bounds from the chosen meter's agreements. Call the application service for unit rates, standing charges, and consumption only when the customer runs the report. No selected chart day. |
| `ReportRequestForm` | Revise | Draft edits only until submit | Accounts and meters the customer can see. Once a selectable meter is chosen, the date control offers days from that meter's agreement dates, or any whole dates when those dates are not known within 3 seconds. It does not wait for a half-hour rate catalogue (FR-021, FR-023). |
| `ReportRunProgress` | Keep | None | `BbSpinner` plus title and detail while meters load or the report runs |
| `RefusalAlert` | Keep | None | Show a refusal or API failure |
| `CostSummary` | Revise | None | Historical label, VAT basis, coverage, the money figures, unmatched count, unpriced consumption |
| `SummaryFigure` | Keep | None | One figure: label, value, short note |
| `PeriodUnitRateView` | Create | None | One row per date from the series. No day picker. |
| `PeriodDayRateRow` | Create | None | Date, one-bar `BbBarChart`, small `BbLineChart` |

`DailyEnergyChart`, `DayRateChart`, and `UnmatchedIntervalTable` are removed from the page. Do not leave them mounted under the new view.

`AgilePeriodPage` stays a composition root. Target under about 200 lines. Leaf sections stay smaller.

Shared chrome in the layout, same interactive scope: `BbPortalHost`, `BbToastProvider`, `BbDialogProvider`. A short app title is enough. No sidebar of future slices (R2 to R6).

## Data flow

```text
AgilePeriodPage
  first render (no Octopus call)
  then accounts, and meters when one account is selectable ──► ReportRequestForm
  │     selection ──► page reloads meters only; it does not read tariff rates
  │     meter chosen ──► date bounds from agreements already on that meter
  │     submit ──► consumption, unit rates, standing charges, calculator
  ├─ refusal ──► RefusalAlert
  ├─ report ──► CostSummary ──► SummaryFigure
  └─ period unit-rate rows ──► PeriodUnitRateView ──► PeriodDayRateRow
```

The view raises no callback. It does not change the range or re-price. Choosing a meter rebuilds date bounds locally. It does not read tariff rates. Submitting is the only callback that reads unit rates and standing charges.

## What the customer sees

### Request

- Every loadable account is shown. An account that has never had an Agile import agreement is visible and disabled. If several accounts can be selected, a `BbSelect` lists them with optional property address hints (`SupplyLabels`) and nothing is pre-selected. If exactly one can, it is selected after the account list has loaded, and that selection does not read unit rates or standing charges. If none can, the page explains that no Agile import agreement is available and does not run a report.
- Every meter on the selected account is shown, including gas and export. A meter that has never had an Agile import agreement is visible and disabled. A meter whose Agile import agreement has ended stays selectable. When more than one meter is listed, the label adds electricity or gas when that fuel is known. If several meters can be selected, nothing is pre-selected. If exactly one can, it is selected when meters finish loading, and that selection does not read unit rates or standing charges.
- Until a selectable meter is chosen, the date control is disabled and offers no day and no preset.
- When a selectable meter is chosen, the form mounts `BbDateRangePicker` at once. There is no "Choose dates" button and no unit-rate read. If agreement dates are already on that meter, `MinDate`, `MaxDate`, and `DisabledDates` allow only days inside one Agile import agreement. An open-ended agreement has no max date. A day inside the agreement stays selectable when readings are missing or rates are unpublished. A range that crosses two agreements is not kept. If those dates are not known within 3 seconds, the picker has no agreement min, max, or disabled dates, and any whole dates can be selected. The control does not download the half-hour rate catalogue and does not show "published unit rates are loading".
- Presets are `DateRangeQuickPick` values from [research.md](../research.md) section 5: custom "Last 7 days" ending on yesterday; custom "Last 30 days", "This month", and "This year" that include today when today lies in a known agreement or when no bounds are known; built-in "Yesterday" and "Last month" without the "last 7 days" end. "Last 7 days" is omitted when yesterday falls before a known agreement start. A known window clips the other presets. None of them is moved to a latest fully published day. The submit button stays disabled until the range is one the control accepted and a selectable account and meter are resolved. Changing account or meter rebuilds bounds from the new meter and does not read rates.
- The form is visible before account discovery finishes. While accounts and meters are checked, the page stays visible and `ReportRunProgress` shows a loading message. Account and meter lists fill in afterwards. If exactly one account or meter can be selected, it is selected then. That selection does not read unit rates or standing charges.
- While a report runs, `ReportRunProgress` appears below the form and the previous report is cleared so a stale total cannot be read as the new one. The submit button shows a small spinner and "Running report…" during a run.
- The API key is never an input and never appears in the markup.

### Complete or incomplete report

Order, top to bottom:

1. `BbAlert` or `BbBadge`: historical Agile cost, including VAT, not an Octopus bill. Incomplete totals say the total is incomplete in the same view as the amount (FR-002, FR-010).
2. `CostSummary` using `BbCard` figures:
   - priced consumption (kWh)
   - energy cost (pounds, inc VAT)
   - standing charge (pounds, inc VAT) and the number of local days
   - period total (pounds, inc VAT)
   - effective average unit rate (p/kWh to 2 decimal places), or "not applicable" when priced consumption is zero
   - unmatched half-hour count, whenever any expected half-hour is unmatched
   - unpriced consumption (kWh), including 0.00 when those unmatched half-hours have no reading
3. `PeriodUnitRateView` whenever a period total is shown, including an all-zero energy cost. One `PeriodDayRateRow` per date, in order. The customer does not choose a day. Caption: each bar is that date's unrounded half-hour charges, in pounds; the energy cost above is the period sum rounded once. Rates are the including-VAT pence per kWh already used. Unmatched half-hours are gaps, not zero.
4. Each row: the date; a horizontal `BbBarChart` (`Height` about 40px, `EnableAnimations="false"`, one `BbBar`, shared value maximum, axes hidden, tooltip allowed); a `BbLineChart` of the same height (`CurveType.Step`, `ShowDots="false"`, `XDataKey` elapsed minutes, value X axis, shared Y domain that includes zero, axes and legend hidden, tooltip allowed). A negative rate draws below zero. No cheapest or dearest label. No second penny-rounded total on the bar.

Do not list each unmatched half-hour. `BbEmpty` is not used for a successful zero bar. A refused or unpriced run uses the alert path instead of an empty chart widget.

### Refusals

`RefusalAlert` (`BbAlert`) and no summary cards, no period unit-rate view, no period total. `NoPricedHalfHour` still shows the unmatched count and unpriced consumption, and it does not show the view.

| Outcome | Copy intent |
| --- | --- |
| Several agreements | Name each tariff code and the dates it covers. Say the total is not blended. |
| Not Agile | This slice only prices an Agile agreement the customer was on. |
| Rates not fully published | Name the latest end date whose rates are fully published, or say the start date is not published yet. Ask for a range that ends on or before a fully published date. Do not list those hours as gaps. |
| No priced half-hour | Show the unmatched count and unpriced consumption. Do not list each half-hour. Say the cost cannot be calculated. Do not show a standing-charge-only total or the period unit-rate view. |
| API failure | Authentication, permission, or not found, in plain language. No stack trace and no API key. |

### Explicitly absent

Monthly totals, 16:00-19:00 peak split, slot rankings, unit rates for only one chosen day, a day picker, export or gas analysis, other tariffs, bill reconciliation, payments, bills (FR-017, FR-020, FR-022). A gas or export meter may appear in the request form and cannot be selected unless it has had an Agile import agreement. Property address hints and fuel labels on pickers only, not on the priced report.

## Host wiring

Recorded so implementation does not invent a second setup. Fetch `https://blazorblueprintui.com/llms/setup.txt` and the component docs before writing Razor.

- `AddBlazorBlueprintComponents()` in the web host.
- Stylesheet order and blocking `theme-init.js` as in `.agents/skills/blueprint-blazor/references/host-setup.md`.
- Imports for `BlazorBlueprint.Components`, `BlazorBlueprint.Primitives`, and Lucide icons.
- Interactive Server on the page and the layout that hosts `BbPortalHost`.
- Consumer Tailwind for layout classes only. Do not `@source` the BlazorBlueprint package.

Test hooks: `data-slot` and component state attributes. Do not bind tests to `bb:` class names.
