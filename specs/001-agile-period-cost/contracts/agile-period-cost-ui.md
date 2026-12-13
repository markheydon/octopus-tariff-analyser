# UI contract: Agile period cost screen (R1)

**Audience**: Blazor implementers and UX acceptance  
**Spec**: FR-003–FR-003a, FR-016–FR-023, FR-014, FR-018–FR-021, SC-001, SC-005, SC-006  
**Components**: Blazor Blueprint Tier 2 ([adr-0001](../../../adr/adr-0001-blazor-blueprint-tier-2-components.md))  
**Session state**: See `UiSessionState` in [data-model.md](../data-model.md).

## Page purpose

One primary route (for example `/` or `/agile-cost`) answers: “What did this import electricity meter cost on Agile over this period?” Tone is **household product**, not operations dashboard.

## Layout regions

```text
+------------------------------------------------------------------+
|  [Product title]                              [Appearance]       |
+------------------------------------------------------------------+
|  Hero: short headline + one-line "historical fact, includes VAT" |
+------------------------------------------------------------------+
|  (Hidden until ≥1 account) Account + meter selectors             |
|  (Hidden until eligible meter) Period: presets + UK date range     |
+------------------------------------------------------------------+
|  MAIN: Message-only | Skeletons | Result | Blocking | Retry err  |
+------------------------------------------------------------------+
|  Footer: not a bill / not money owed (FR-015)                    |
+------------------------------------------------------------------+
```

Reference blueprints for composition only: **hero-01**, **dashboard-01**, **dashboard-05** (not full **app-dashboard**).

## Account list gate (FR-022, FR-023)

Until `GetAccountsAsync` succeeds with **at least one** account:

- Show **message-only** layout for retryable outcomes: zero accounts (neutral access wording), timeout, access denied, supplier unavailable, unexpected (FR-022).
- Hide account selector, meter selector, and period controls.
- **Try again** reloads the account list only.
- While any account list load runs (including after **Try again** from message-only): hide the message; show skeleton placeholders in the account and meter selector **areas** (shaped like final selectors).

## Period controls (FR-002, FR-003, FR-003a)

- **`BbDateRangePicker`** (or paired `BbDatePicker`s): inclusive UK calendar dates; **end date MUST NOT exceed yesterday** (UK).
- **No** separate **Use default period** button (FR-003). Prefilled FR-003 dates cost only when the customer applies a preset or **closes** the picker with a valid range (unchanged prefilled dates count on close).
- **Cost trigger**:
  - **Preset**: applies dates and starts preparation when FR-002 and FR-013 allow; cancels in-flight period cost (FR-003a).
  - **Manual**: preparation starts when the picker **closes** and the range is fully valid (FR-002 twelve-month cap included). Changes while the picker is open MUST NOT start preparation.
- **Presets** via `BbButtonGroup` or compact `BbToggleGroup`:

| Preset | Behaviour |
| --- | --- |
| Last 7 days | 7 inclusive UK days ending on end date |
| Last 30 days | 30 inclusive UK days ending on end date |
| This week | Current UK Mon–Sun, end clipped to yesterday |
| Last week | Prior UK Mon–Sun |
| This month | 1st of current UK month through end date (yesterday cap) |
| Last month | Full prior UK calendar month |

- Rolling presets set **end** to yesterday (UK) unless the customer already chose a valid earlier end; then set **start** to `end − (N−1)` days (FR-003a).
- After overlap (FR-013) or twelve-month validation failure: keep chosen start/end in controls; show explanation or validation; no silent clip; no period cost until the customer fixes the range or picks a valid preset.
- While **period cost** preparation runs: start and end dates for that attempt stay visible; **presets and date controls stay enabled** and cancel the in-flight cost before starting a new range; **account and meter stay disabled** until the attempt ends (FR-023).
- Presets and date controls stay enabled after a **retryable** period cost failure; customer may start a new range without pressing **Try again** (FR-003a, FR-022).

## Account and meter selection (FR-019–FR-021, FR-014)

- **`BbSelect`** with options / **`BbSelectItem`**: open account list shows property address and account number together (address first with number in parentheses is acceptable) (FR-019).
- Closed account when none selected: placeholder **Choose account** only (no “homes linked” or count hint).
- While meters load for a newly selected account: account control shows the selection; meter area shows skeleton; customer cannot change account until meter load completes or fails (FR-023).
- Meters: everyday fuel label primary; meter id secondary (FR-020). Closed meter when selected shows the **same** everyday label as the list entry (address when required); meter id MUST NOT appear alone in the closed control.
- Multiple FR-014-eligible import meters, none chosen: closed meter shows **Choose meter** only (no eligibility count).
- **Ineligible meters** (`IsSelectableForAgileCost == false`): never-on-Agile import, gas, and electricity export appear in the open list as **disabled** `BbSelectItem` rows with everyday label plus short `IneligibleReason` on the option (FR-014, FR-020). The customer cannot select them to start costing.
- **`WrongMeterKindNotice`** (or equivalent) is not the primary gas/export path; it may surface blocking service errors (for example meter not on account). Normal gas/export UX is disabled picker items only.
- **Auto-select**: sole eligible import meter on an account (and single-account single-meter default per FR-021) once meters load; FR-003 dates prefilled; no automatic cost run.

## Conditional summary (FR-018)

Before any period cost result, repeat account/meter in a separate summary block **only** when multiple accounts or multiple meters on the account make confusion likely. Single account + single eligible meter: selectors alone until a result exists.

## Appearance control

| Mode | Behaviour |
| --- | --- |
| System | Follow `prefers-color-scheme`; clears manual override in `localStorage` (`ota-appearance-mode`) and re-initialises theme |
| Light | Force light via `ThemeService`; persist in `ota-appearance-mode` |
| Dark | Force dark via `ThemeService`; persist in `ota-appearance-mode` |

Implement as a three-way **`BbToggleGroup`** in the page header (`AppearanceControls`). Include `theme-init.js` in `App.razor` `<head>` to avoid flash. `AddBlazorBlueprintComponents` uses `DetectSystemPreference` and `PersistToLocalStorage` for Blueprint theme tokens. R1 does **not** require `BbThemeSwitcher` in the header.

## Loading and timing (FR-023, SC-006)

| Trigger | Visible UI | Control availability |
| --- | --- | --- |
| Account list in progress | Skeletons in account + meter areas | No interactive selectors |
| Meter list in progress | Meter skeleton; account shows selection | Account locked |
| Period cost in progress | Skeleton for headline + chart (if chart will show); status with `BbProgress` / shimmer | Presets + date enabled; account + meter disabled |
| New attempt after prior result | **Clear** prior totals, chart, gaps immediately; then in-progress for new step | Per row above |
| Step exceeds **30 seconds** | End in-progress; retryable failure for that step; no partial period total | Per FR-022 |

**Forbidden**: £ totals, chart series, or gap sections while `LoadingPeriodCost` is active or alongside a new in-progress state after a prior result (FR-023).

## Retry (FR-022)

| Outcome | **Try again** |
| --- | --- |
| Retryable account list (incl. zero accounts) | Yes; reload accounts only |
| Retryable meter list | Yes; same account |
| Retryable period cost (incl. 30s timeout) | Yes; same account, meter, dates |
| FR-013 overlap, FR-002/12-month validation, wrong meter, never Agile, no eligible import | **No** |
| While same step in-progress | **Try again** hidden/disabled |

Use `BbAlert` + `BbButton` for retryable failures; blocking states use informational/destructive alerts without retry.

## Result region (ready state)

### Headline figures (FR-016)

| Label | Source field | Format |
| --- | --- | --- |
| Period total | `PeriodTotalPence` | £; credit if negative |
| Energy charge | `EnergyChargePence` | £ |
| Standing charge | `StandingChargePence` | £ |
| Electricity included | `IncludedKwh` | kWh, two decimal places |
| Average unit rate | `EffectiveAverageRatePencePerKwh` | p/kWh two decimals or omitted with FR-010 copy |

Use `BbCard` clusters; largest type on period total only.

### Daily chart (FR-017)

- Render chart region **only** when `MatchedHalfHourCount > 0` (or equivalent on `PeriodCostResult`).
- When omitted: still show standing charge, incomplete messaging, FR-011 gaps, and other FR-016 figures as applicable.
- When shown: `BbToggleGroup` or `BbTabs`  -  **Daily energy cost** (default, first) | **Daily consumption**; one `BbBarChart` in `BbChartContainer` at a time.
- Axis includes **every** UK calendar day from start through end; days with no included half-hours show zero or clear empty state on the axis.

### Gap sections (FR-011, FR-012)

Separate blocks:

1. **No published rate**  -  count, combined kWh (two decimals), up to 10 times, **Show all** in place.
2. **Missing readings**  -  count, up to 10 times, **Show all**; no kWh total.

Incomplete-period banner when any gap exists. Shared end-date note when end date has missing readings and/or no-published-rate gaps (one note for both types).

### Agreement overlap (FR-013)

Dedicated `BbAlert`; no period cost figures; dates unchanged in controls.

## Traceability tags

Reference FR-/SC- IDs in component XML doc or page `@code` comments (constitution XII).