# Contract: Agile period cost screen

One Interactive Server page. BlazorBlueprint components. The page owns workflow state and passes data down. Children raise callbacks. They do not fetch Octopus data and do not mutate parameters.

Calculation and Octopus reads sit behind one application service. The page does not call `OctopusEnergyClient` directly.

## Component tree

```text
AgilePeriodPage                         page, owns the run
├── ReportRequestForm                   account, meter, dates, submit
├── ReportRunProgress                   loading meters or running report
├── RefusalAlert                        blocking explanation
├── CostSummary                         headline figures
│   └── SummaryFigure                   one labelled amount (repeated)
├── DailyEnergyChart                    unrounded daily energy cost
├── DayRateChart                        step line for one selected day
└── UnmatchedIntervalTable              gaps
```

| Component | Action | State it owns | Role |
| --- | --- | --- | --- |
| `AgilePeriodPage` | Create | Account list, selected account, meter list, selected meter, date range, report, selected chart day, loading and error | Load choices, call the application service, lay out the outcome |
| `ReportRequestForm` | Create | Draft edits only until submit | Choose account (when listed), meter (when listed), whole-date range with presets; `MaxDate` is today |
| `ReportRunProgress` | Create | None | `BbSpinner` plus title and detail while meters load or the report runs |
| `RefusalAlert` | Create | None | Show a refusal or API failure |
| `CostSummary` | Create | None | Historical label, VAT basis, coverage, the money figures |
| `SummaryFigure` | Create | None | One figure: label, value, short note |
| `DailyEnergyChart` | Create | None | `BbBarChart` of daily unrounded energy cost |
| `DayRateChart` | Create | None | `BbLineChart` step series; the page owns the selected day |
| `UnmatchedIntervalTable` | Create | None | Local start and consumption for gaps |

`AgilePeriodPage` stays a composition root. Target under about 200 lines. Leaf sections stay smaller.

Shared chrome in the layout, same interactive scope: `BbPortalHost`, `BbToastProvider`, `BbDialogProvider`. A short app title is enough. No sidebar of future slices (R2 to R6).

## Data flow

```text
AgilePeriodPage
  ├─ accounts, meters, range ──► ReportRequestForm
  │     EventCallback submit / selection ──► page reloads meters or runs the report
  ├─ refusal ──► RefusalAlert
  ├─ report ──► CostSummary ──► SummaryFigure
  ├─ daily series ──► DailyEnergyChart
  ├─ selected day + rate points ──► DayRateChart
  │     EventCallback day changed ──► page
  └─ unmatched slots ──► UnmatchedIntervalTable
```

## What the customer sees

### Request

- If several loadable accounts come back, a `BbSelect` lists account numbers with optional property address hints (`SupplyLabels`). Nothing is pre-selected.
- If exactly one loadable account exists, it is selected on page load (no account picker).
- If several import meters come back, a `BbSelect` lists MPAN, serial, and optional property hint. Nothing is pre-selected.
- If exactly one import meter exists, it is selected when meters finish loading.
- `BbDateRangePicker` for the inclusive local dates (`ShowPresets`, capped at today). The submit button stays disabled until the range is valid and account and meter are resolved.
- While meters load or a report runs, `ReportRunProgress` appears below the form and the previous report is cleared so a stale total cannot be read as the new one. The submit button shows a small spinner and "Running report…" during a run.
- Initial page load uses a skeleton card until account discovery completes.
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
3. `DailyEnergyChart` when at least one priced slot has non-zero unrounded energy cost for the period (an all-zero consumption period still shows summary figures but not charts). Caption: daily bars are unrounded half-hour charges grouped by local date; the energy cost above is the period sum rounded once. `BbBarChart` with `BbXAxis` on the date, `BbYAxis` in pounds, `BbChartTooltip`, one `BbBar`.
4. `DayRateChart` under the same visibility rule as the daily chart. A date control limited to the requested range, defaulting to the start date. `BbLineChart` with `BbLine` `CurveType.Step` on the inc-VAT unit rate (p/kWh). `BbYAxis` may include zero so a negative rate is obvious. Unmatched slots are breaks, not zero. A line of text states the priced kWh for that day. No cheapest or dearest label.
5. `UnmatchedIntervalTable` (`BbDataTable`) when any expected slot is unmatched: local start, and consumption when a reading exists. Empty consumption stays blank, not zero.

`BbEmpty` is not used for a successful empty-looking chart. A refused or unpriced run uses the alert path instead of an empty chart widget.

### Refusals

`RefusalAlert` (`BbAlert`) and no summary cards, no charts, no period total.

| Outcome | Copy intent |
| --- | --- |
| Several agreements | Name each tariff code and the dates it covers. Say the total is not blended. |
| Not Agile | This slice only prices an Agile agreement the customer was on. |
| Rates not fully published | Name the latest end date whose rates are fully published, or say the start date is not published yet. Ask for a range that ends on or before a fully published date. Do not list those hours as gaps. |
| No priced half-hour | List gaps. Say the cost cannot be calculated. Do not show a standing-charge-only total. |
| API failure | Authentication, permission, or not found, in plain language. No stack trace and no API key. |

### Explicitly absent

Monthly totals, 16:00-19:00 peak split, slot rankings, export, gas, other tariffs, bill reconciliation, payments, bills (FR-017, FR-020). Property address hints on pickers only, not on the priced report.

## Host wiring

Recorded so implementation does not invent a second setup. Fetch `https://blazorblueprintui.com/llms/setup.txt` and the component docs before writing Razor.

- `AddBlazorBlueprintComponents()` in the web host.
- Stylesheet order and blocking `theme-init.js` as in `.agents/skills/blueprint-blazor/references/host-setup.md`.
- Imports for `BlazorBlueprint.Components`, `BlazorBlueprint.Primitives`, and Lucide icons.
- Interactive Server on the page and the layout that hosts `BbPortalHost`.
- Consumer Tailwind for layout classes only. Do not `@source` the BlazorBlueprint package.

Test hooks: `data-slot` and component state attributes. Do not bind tests to `bb:` class names.
