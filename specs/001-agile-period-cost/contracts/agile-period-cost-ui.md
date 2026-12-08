# UI contract: Agile period cost screen (R1)

**Audience**: Blazor implementers and UX acceptance  
**Spec**: FR-003a, FR-016–FR-023, FR-014, FR-018, SC-001, SC-005, SC-006  
**Components**: Blazor Blueprint Tier 2 ([adr-0001](../../../adr/adr-0001-blazor-blueprint-tier-2-components.md))

## Page purpose

One primary route (for example `/` or `/agile-cost`) answers: “What did this import electricity meter cost on Agile over this period?” Tone is **household product**, not operations dashboard.

## Layout regions

```text
+------------------------------------------------------------------+
|  [Product title]                    [Appearance] [ThemeSwitcher] |
+------------------------------------------------------------------+
|  Hero: short headline + one-line "historical fact, includes VAT" |
+------------------------------------------------------------------+
|  Account + meter selectors (address-forward labels)              |
|  Period: presets (FR-003a) + UK date range; max end = yesterday  |
+------------------------------------------------------------------+
|  MAIN: Loading skeletons | Result cards + chart | Error alert      |
+------------------------------------------------------------------+
|  Footer: not a bill / not money owed (FR-015)                    |
+------------------------------------------------------------------+
```

Reference blueprints for composition only: **hero-01**, **dashboard-01**, **dashboard-05** (not full **app-dashboard**).

## Period controls (FR-002, FR-003a)

- **`BbDateRangePicker`** (or paired `BbDatePicker`s): start and end inclusive UK calendar dates; **end date MUST NOT exceed yesterday** (UK). Invalid picks show validation via `BbAlert` or field message; do not call costing until valid.
- **Presets** via `BbButtonGroup` or compact `BbToggleGroup` (consumer styling, not admin toolbar):

| Preset | Behaviour |
| --- | --- |
| Last 7 days | 7 inclusive UK days ending on end date |
| Last 30 days | 30 inclusive UK days ending on end date |
| This week | Current UK Mon–Sun, end clipped to yesterday |
| Last week | Prior UK Mon–Sun |
| This month | 1st of current UK month through end date (yesterday cap) |
| Last month | Full prior UK calendar month |

- Rolling presets set **end** to yesterday (UK) unless the customer already chose a valid earlier end; then set **start** to `end − (N−1)` days (FR-003a).
- After any preset, dates MUST appear in the date controls unchanged if FR-013 fails (overlap explanation only, no silent clip).
- **Default period** (FR-003): on first load for an eligible meter, apply default span from `GetDefaultPeriodAsync`; optional text link “Use default period” restores it after manual edits.

## Account and meter selection (FR-019–FR-021, FR-014)

- **`BbCombobox`** or **`BbSelect`** + **`BbItem`**: primary label = property address + account number; secondary = account number when address missing (FR-019).
- Meters: primary = everyday fuel label; secondary = meter id and property address when needed (FR-020).
- **Never-on-Agile** import meters: show in list, **`BbItem` disabled**, short reason in item description (never selectable).
- Gas / export: selectable for context but choosing them shows FR-014/FR-020 explanation instead of cost (no `LoadingCost` for Agile total).

## Appearance control

| Mode | Behaviour |
| --- | --- |
| System | Follow `prefers-color-scheme`; persist choice |
| Light | Force light via `ThemeService` |
| Dark | Force dark via `ThemeService` |

Include `theme-init.js` in `App.razor` `<head>` to avoid flash (Blazor Blueprint setup). `BbThemeSwitcher` remains available for accent/radius preferences.

## Loading states (mandatory)

| Trigger | Visible UI | Components |
| --- | --- | --- |
| Initial page / `GetAccountsAsync` | Skeleton blocks matching selector + hero height | `BbSkeleton`, optional `BbSpinner` in header |
| `GetMetersAsync` | Skeleton for meter row | `BbSkeleton` |
| `GetPeriodCostAsync` | Skeleton for 4–5 stat cards + chart area; disable inputs | `BbSkeleton`, `BbProgress` (indeterminate), status text with `bb:shimmer` |
| Any failure | Replace loading with error; no partial totals | `BbAlert`, `BbButton` “Try again” |

**Forbidden**: Showing £ totals or chart series while `LoadingCost` is active (FR-023).

## Result region (ready state)

### Headline figures (FR-016)

Display without half-hourly table:

| Label | Source field | Format |
| --- | --- | --- |
| Period total | `PeriodTotalPence` | £; credit labelling if negative |
| Energy charge | `EnergyChargePence` | £ |
| Standing charge | `StandingChargePence` | £ |
| Electricity included | `IncludedKwh` | kWh, **two decimal places** (FR-016) |
| Average unit rate | `EffectiveAverageRatePencePerKwh` | p/kWh to two decimals or omitted with FR-010 copy |

Use `BbCard` clusters; large typography for period total only.

### Daily chart (FR-017)

- `BbToggleGroup` or `BbTabs`: **Daily energy cost** (default, first option) | **Daily consumption**.
- Exactly **one** `BbBarChart` inside `BbChartContainer` visible; axis includes **every** UK calendar day from period start through end (zero bars or explicit empty for days with no included half-hours).
- Daily consumption values: two decimal places where numeric.
- When the period has no included days at all: `BbEmpty` in chart region (headline may still show standing-only per spec edge cases).

### Gap sections (FR-011)

Separate `BbAlert` or cards:

1. **No published rate** – count, combined kWh (**two decimal places**), up to 10 times, **`BbCollapsible`** + **Show all** expands in place.
2. **Missing readings** – count, up to 10 times, **Show all**; no kWh total.

If either present: banner that energy total does not cover the whole period (FR-012).

When the period **end date** has any missing reading and/or any no-published-rate gap: one shared `BbAlert` (informational) that recent-day import readings and published Agile rates may still be updating (FR-012). Do not merge this into FR-011 gap lists.

### Agreement overlap

Dedicated `BbAlert`; **no** period cost figures (FR-013, FR-016). Date controls keep the customer’s chosen start/end (including after presets). Suggest narrowing dates; date picker and presets remain enabled.

## Selection defaults (FR-021)

When exactly one account and one Agile import meter: auto-select and still show address + “Electricity import” label.

## Traceability tags

Implementation PRs should reference requirement IDs in component XML doc or page `@code` region comments, for example `FR-023` on loading coordinator.