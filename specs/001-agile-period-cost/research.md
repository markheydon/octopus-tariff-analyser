# Research: Personal Agile Period Cost

Decisions for [spec.md](spec.md). Versions below were observed on 4 December 2026. Implementation re-checks latest stable versions before pinning them in `Directory.Packages.props`.

## 1. Host shape

**Decision:** One Blazor Web App, Interactive Server, modelled in a .NET Aspire AppHost. The existing class library keeps the cost calculator. A ServiceDefaults project wires health checks and telemetry for the web resource only.

**Rationale:** The report is a local, single-user run ([spec.md](spec.md) assumptions). Interactive Server keeps the dashboard API key on the server. The calculator must stay unit-testable without the UI or live Octopus calls (constitution III). The Aspire AppHost lives in `src/Octopus.TariffAnalyser.AppHost/AppHost.cs`. Official parameter docs show a C# AppHost passing values with `AddDotnetProject` and `WithEnvironment` (`aspire docs get external-parameters`).

**Alternatives considered:**

- Blazor WebAssembly plus the Aspire Blazor gateway. Rejected: the API key and account calls would sit in the browser, and the gateway is extra infrastructure for a single local user.
- A separate HTTP API resource. Rejected: nothing else consumes the calculator. The page calls an in-process application service.
- Putting Razor in `Octopus.TariffAnalyser`. Rejected: that project is the testable calculation library.
- Skipping ServiceDefaults. Rejected: the hosted web resource is the one Aspire app, and the Aspire wiring for that resource includes service defaults (health, OpenTelemetry, service discovery). No other hosted resources are added to justify it.

## 2. Aspire resources

**Decision:** AppHost resource graph:

```text
AppHost
└── web (Octopus.TariffAnalyser.Web)
    └── parameter octopus-api-key (secret)
```

No database, cache, or message bus. The parameter is `builder.AddParameter("octopus-api-key", secret: true)`, passed with `.WithEnvironment("OCTOPUS_ENERGY_API_KEY", apiKey)`. The web app binds that environment variable into `OctopusEnergyClientOptions.ApiKey` and registers the client with `AddOctopusEnergyClient`. The class library is a project reference, not a hosted resource.

**Rationale:** The user confirmed there is no storage requirement. Constitution and `AGENTS.md` require AppHost-modelled values to be consumed through the AppHost, not a connection string invented in the page. `solo-vault.json` already maps `OCTOPUS_ENERGY_API_KEY` to the vault secret `octopus-energy-api-key`. Aspire user secrets (or `aspire secret set Parameters:octopus-api-key`) hold the local value. The key is not committed and is not shown in the report (FR-018).

**Alternatives considered:**

- A form field where the customer pastes the API key. Rejected for this local slice: it duplicates the Aspire secret and invites the key into component state and logs. A later hosted multi-user slice would need a different secret design.
- `Parameters` in AppHost `appsettings.json`. Rejected: that file is easy to commit.

Implementation confirms `AddDotnetProject` and `AddParameter` against `aspire docs api` immediately before editing the AppHost, on the CLI version in use. Do not unit-test AppHost resource modelling (`AGENTS.md`).

## 3. Octopus access

**Decision:** `OctopusEnergy.Client` **1.2.0** (latest stable on 4 December 2026; 1.2.0 is required for viewer discovery). Calls limited to:

| Need | SDK surface |
| --- | --- |
| Account numbers for the API key | `client.Viewer.GetViewerAsync` → `ViewerDetail.AccountNumbers` only |
| Import meters, agreements, and picker labels | `client.Accounts.GetAsync(accountNumber)`; address line 1, town, and postcode format optional property summaries for account and meter pickers only (not on the priced report) |
| Half-hourly import consumption | `client.Consumption.ListElectricityAsync` with `PeriodFrom`, `PeriodTo`, and no `GroupBy.Day` |
| Unit rates and standing charges | `client.TariffRates.ListStandardUnitRatesAsync` and `ListStandingChargesAsync` |

Do not call `AccountBilling`, meter-reading mutations, devices, telemetry, Octoplus, or product switch. Gas consumption and export consumption are not read for a cost. Gas meter points and export meter points are still listed in the request form (FR-015). A meter is selectable only when it has ever had an Agile import agreement, including one that has ended. Fuel type on a meter label comes from the account payload (electricity or gas, and export when that is how the point is marked). When fuel is missing, the label omits it. When only one meter is listed, the label omits fuel even if it is known.

Viewer discovery may list account numbers the key no longer reaches. Those `Accounts.GetAsync` calls (403/404) are skipped so the picker only shows loadable accounts. If every listed number fails, the run stops with `NoAccounts` and guidance to check API key access.

Account and meter choice matches FR-015 on the page. Every loadable account and every meter on the selected account is shown. An account or meter that has never had an Agile import agreement is visible and not selectable. If exactly one account or exactly one meter can be selected, it is selected automatically after the page is already visible. If more than one can, the customer chooses, and none of those is selected automatically. If none can, the page explains that no Agile import agreement is available and does not run a report. Automatic selection does not call tariff-rate methods (section 11). Selectability uses the agreement product and dates already on the account payload, not the half-hourly rate catalogue. Optional property hints come from `SupplyLabels` in the class library and stay off the priced report. `ChooseAccount` / `ChooseMeter` report outcomes are reserved but not emitted by the application service.

**Rationale:** FR-020 names meters, the agreement, half-hourly import consumption, and published rates, and forbids bills, payments, and contact details. Viewer discovery avoids asking the customer for an `A-` number they may not have to hand. REST account detail is how the SDK exposes meter points and `TariffAgreement` values. Rate history is public and does not need the key, but the same registered client is used.

**Alternatives considered:**

- REST only, with the customer typing an account number. Rejected: viewer discovery is the documented path when the account number is unknown, and it stays inside the SDK.
- GraphQL for meter discovery. Rejected: the SDK documents REST `Accounts.GetAsync` for meter points and agreements.
- `ConsumptionPricePeriodMatching.JoinByInstant` as the only matcher. Rejected as the sole rule: the SDK helper matches the rate window that contains the interval start and does not report a second overlapping rate. FR-009 requires exactly one covering rate, otherwise unmatched. The app counts covering rates itself. The helper may be used as a cross-check in tests, not as a silent picker.

## 4. What counts as Agile

**Decision:** An agreement is an in-scope Agile import tariff when `TariffCode.TryParse` succeeds and all of the following hold:

- `Fuel` is electricity
- `RegisterKind` is single register (`E-1R-…`)
- `ProductCode` starts with `AGILE` (ordinal, ignore case), as in `AGILE-FLEX-22-11-25`

Anything else inside the range, including Economy 7 (`E-2R`) and gas, is "not Agile" for FR-014. Unparseable tariff codes stop the run the same way. The app does not search the public product catalogue.

**Rationale:** `TariffCode` (SDK) splits `E-1R-AGILE-FLEX-22-11-25-C` into fuel, register kind, product code, and grid supply point. Agile import products on that scheme use an `AGILE…` product segment and a single register. Dual-register and export analysis are out of scope (`SCOPE.md`, FR-017).

**Alternatives considered:**

- Matching the word "Agile" in a display name. Rejected: the tariff code is the stable identifier on the agreement.
- Treating any half-hourly product as Agile. Rejected: FR-014 is specifically the Agile agreement the customer was on.

## 5. Time window and unpublished rates

**Decision:** Expected slots are Europe/London half-hours from local midnight at the start date inclusive to local midnight after the end date exclusive, built with `OctopusEnergyTime.AssumeEuropeLondon`. Short and long clock-change days keep the slots that exist. Query `PeriodFrom` and `PeriodTo` with those same instants. Do not shift the window to the Agile 23:00-23:00 market day.

A day fails FR-019 when any expected slot on that local date has no published standard unit rate. The run then calculates no cost. The message names the latest end date on or before the requested end whose every local half-hour has a rate, and asks for a range that ends on or before that date. Those unpublished slots are not reported as unmatched. That test runs only inside the report (section 11). It does not hide days in the date control.

The date control does not download the half-hour unit-rate catalogue (FR-021). Selectable days come from the Agile import agreements already on the chosen meter: `ValidFrom` and `ValidTo` returned by `Accounts.GetAsync` during the account and meter check. That check is the normal source of a start and an end. This slice does not add another Octopus call to discover those dates. If a selectable meter has no usable agreement dates, the bounds are not known. The control then offers any whole Europe/London dates immediately. It does not wait out a 3 second budget for a call that is not in flight, and it does not call `TariffRates` to fill the gap. The 3 second limit applies only when a non-catalogue Octopus call that can supply those dates is already in flight at the moment the date control needs them. If that call has not returned dates within 3 seconds, the control offers any whole dates and does not stay disabled. Account and meter discovery itself may take longer than 3 seconds. During that wait the page stays visible and shows a loading message (FR-023). Discovery must not start the rate catalogue while it runs.

When agreement dates are known, `BbDateRangePicker` `MinDate`, `MaxDate`, and `DisabledDates` allow only whole days inside an Agile import agreement on the chosen meter. An open-ended `ValidTo` does not impose a max date and does not cap the calendar on today or on a latest published day. A day inside an agreement stays selectable when readings are missing and when its rates have not been checked. Dates outside every agreement, including a previous month with no Agile import agreement, cannot be selected. One selected range cannot cross two agreements: a range that is not wholly inside one agreement is not kept. When dates are not known, there is no min, max, or disabled set from agreements, and a cross-agreement range can be selected. The report run still refuses it (FR-013).

Built-in `DateRangePreset.Last7Days` includes today, so it must not be used. "Last 7 days", "last 30 days", "this month", and "this year" are `DateRangeQuickPick.Custom` factories. "Last 7 days" ends on yesterday in Europe/London, covers at most seven calendar days, and never includes today. It is not moved earlier to a latest fully published day. When agreement dates are known it is shortened if the agreement starts later, and it is omitted when yesterday falls before that start. "Last 30 days", "this month", and "this year" include today when today lies in a known agreement, and they include today when no bounds are known. When a known agreement window does not include part of that preset, the offered range stays inside the window. They are not trimmed to a latest fully published day. "Yesterday" and "last month" stay the built-in presets. They are not given the "last 7 days" end. When bounds are known, a built-in preset that would fall outside the agreement window is not offered. Today can be chosen by hand when it lies in a known agreement, or when no bounds are known.

Preset and bound construction is a pure function of the meter agreements and today's Europe/London date. It does not take a rate catalogue. Library tests cover FR-021 without a live call. The report run remains the only place that decides `RatesComplete`.

**Rationale:** FR-012 and FR-019 are calendar half-hours, not the CET Agile pricing day. The SDK explanation notes that Agile rates are often published by 16:00 Europe/London and that a short list before then is normal. That is exactly the FR-019 refusal, not a prompt to invent slots.

**Alternatives considered:**

- Pricing a partial future day and labelling it incomplete. Rejected by the spec clarification on 4 December 2026.
- Assuming every local day has 48 slots. Rejected by FR-012.
- Filling the date control from the half-hour rate catalogue and hiding days that are not fully published. Rejected by the 6 December 2026 fast date-bounds clarification. The report still refuses an unpublished day when it runs.

## 6. Money and presentation numbers

**Decision:** Follow FR-005 to FR-008 and [docs/explanation/calculation-defaults.md](../../docs/explanation/calculation-defaults.md). `TariffCharge.ValueIncVat` is pence. Displayed money is pounds sterling, including VAT, after the single penny rounding step. `MidpointRounding.ToEven` is the half-to-even mode.

Each date's energy bar is the sum of unrounded half-hour charges for priced slots on that local date, converted to pounds. It is not penny-rounded. The headline energy cost remains the period sum rounded once. The view caption says so. Half-hour rates for the whole period are drawn as one small line per date (section 9), not as one chart of every charge.

**Rationale:** Rounding each day to the penny would make the bars disagree with FR-006. A bar that looks like a second official total would mislead the customer (constitution II).

**Alternatives considered:**

- Hiding the energy bars to avoid any second figure. Rejected: FR-022 requires one energy bar per date, and a caption plus unrounded daily sums keeps one official energy cost.
- Plotting half-hourly charges for the whole period on one chart (up to about 17,600 points). Rejected: unreadable, and close to the price-pattern ranking deferred to R4. Per-date rate lines are a different picture and are required (section 9).

## 7. UI composition

**Decision:** BlazorBlueprint **4.2.0** (`BlazorBlueprint.Components`, latest stable on 4 December 2026). Interactive Server. Components and data flow are in [contracts/ui-report.md](contracts/ui-report.md).

The priced picture is the period unit-rate view in section 9. Summary figures stay in cards and include the unmatched half-hour count and unpriced consumption (FR-010). The report does not list each unmatched half-hour. Refusals and a run with no period total are alerts with no period unit-rate view.

No pie, gauge, heatmap, map, or "cheapest / dearest slot" callout. No monthly or 16:00-19:00 split. No chart of unit rates for one chosen day (FR-017).

A small consumer Tailwind build supplies layout classes (`grid`, spacing). Do not `@source` BlazorBlueprint. Library `bb:` utilities are not the page layout system.

**Rationale:** The screen has to be readable for a customer (SC-006 usability goal) without becoming a dashboard of widgets. The period view answers what the published half-hourly rate did on every date, beside that date's energy bar. Negative rates stay visible because the shared rate axis includes zero.

**Alternatives considered:**

- Text-only report. Rejected: FR-022 requires the period view.
- One step line and a day picker (`DayRateChart`). Superseded on 6 December 2026. FR-017 forbids unit rates for only one chosen day.
- A table of each unmatched half-hour. Rejected by FR-010. The count and unpriced consumption are summary figures. Gaps in the rate lines are the half-hour picture.
- Dual-axis price-and-consumption chart. Rejected: two units on one axis are easy to misread. The bar and the rate line stay separate, on the same row.
- `bUnit` UI tests. Rejected for this slice: no extra test package was requested. Series tests carry the view rules. The UI is checked with the quickstart.

## 8. Packages recorded for implementation

The user explicitly asked for Aspire and BlazorBlueprint. Constitution I requires `OctopusEnergy.Client`. Add these only when implementing, in `Directory.Packages.props`, at the latest stable versions at that time. Versions observed now:

| Package | Observed stable version |
| --- | --- |
| `OctopusEnergy.Client` | 1.2.1 (pinned) |
| `BlazorBlueprint.Components` | 4.2.0 |
| `Aspire.AppHost.Sdk` | 17.0.1 |
| `Aspire.Hosting.AppHost` | 17.0.1 |
| `Aspire.Hosting.Dotnet` | 17.0.1 |

Keep Aspire SDK and `Aspire.Hosting.*` packages on the same release family. Do not install the obsolete Aspire workload.

The 6 December 2026 spec updates, including fast date bounds, do not change the AppHost graph in [contracts/aspire-resources.md](contracts/aspire-resources.md). No new resource, parameter, or package.

## 9. Period unit-rate view

Supersedes the chosen-day chart described in earlier drafts of sections 6 and 7.

**Decision:** When the report has a period total, show one row per Europe/London date in the range (FR-022, SC-009). Each row is a date label, one horizontal `BbBarChart` with a single bar, and one small `BbLineChart`. Both charts use `EnableAnimations="false"` and a height of about 40px. The line uses `CurveType.Step`, `ShowDots="false"`, and `StrokeWidth="1"`. Axis labels and the legend are hidden. A tooltip may show the rate or the day's pounds. There is no day selector.

The series is built in `ReportChartSeries` from slots already classified for the energy cost. It does not multiply rates again. The bar is the sum of those slots' unrounded charges for that date, in pounds, including a zero bar when that sum is zero. A zero-energy period that still has a period total still shows the view.

The line's X value is elapsed minutes from that date's Europe/London midnight instant to the slot start (`BbLine` `XDataKey`, `BbXAxis` `Type="AxisType.Value"`). A normal day uses 0 to 1440. A short clock-change day ends earlier. A long day extends to 1500 so the repeated hour does not stack two rates on one x. The shared X maximum is 1500 when the range contains a long day, otherwise 1440. Slots after the autumn fallback therefore sit 60 minutes further along than the same clock time on a normal day. That shift is the timeline of the day, not an unmatched gap.

An unmatched expected slot is a point at its elapsed minute with a null rate. The line-chart doc states that a missing Y, when `XDataKey` is set, is a null entry and a break in the line, not a zero. A half-hour that did not occur is omitted. It is not given a null point. A negative rate is the negative pence value already on the slot.

Every rate line shares one Y domain: minimum of 0 and the lowest priced rate in the period, maximum of 0 and the highest priced rate. The charts do not name those extremes. Every energy bar shares one value maximum of the largest absolute daily pounds in the period. When that maximum is 0, bars have zero length and the rate lines still show.

The view is not rendered for a refusal, for unpublished rates, or when no half-hour is priced (no period total).

**Rationale:** The clarification on 6 December 2026 replaced unit rates for one chosen day with one small line per date, lined up with that date's energy bar. Separate full-width charts cannot share a row. `XDataKey` is the documented break for a missing rate and keeps each slot on the time it occurred. No new chart package. The Aspire host is untouched.

**Alternatives considered:**

- Keep `DayRateChart` and a day picker. Rejected by FR-017 and FR-022.
- One `BbBarChart` of every date plus one separate rate chart. Rejected: each line has to sit with its own bar.
- One chart of about 17,600 half-hour points. Rejected in section 6 as unreadable.
- A heatmap, or a cheapest or dearest callout. Rejected by FR-017.
- A hand-drawn SVG line, or a CSS bar instead of `BbBarChart`. Rejected: both pictures stay BlazorBlueprint charts already used by the page.
- Full-size charts, dots, and animation on every row. Rejected for a 366-day glance. Small static charts are enough.

## 10. Gap summary

**Decision:** The customer sees how many expected half-hours are unmatched and how much consumption was left unpriced (FR-010). Those two figures sit in `CostSummary`. Unpriced consumption can be 0.00 when the unmatched slots have no reading. The page does not render `UnmatchedIntervalTable`. Slot classification remains available to `ReportChartSeries` so the rate line can break. It is not a customer-facing list.

**Rationale:** The 5 December 2026 clarification stopped the half-hour list. The period view still has to leave a gap where a half-hour was not priced.

**Alternatives considered:**

- Keep the gap table and add the count. Rejected by FR-010.
- Drop slot detail from the calculator result entirely. Rejected: the line needs each slot's rate or lack of a rate, and that derivation stays unit-testable in the library.

## 11. When Octopus reads start

Supersedes any page path that fetches tariff rates to fill the date control, including a "Choose dates" click that calls `ListStandardUnitRatesAsync` before the report runs. Also supersedes waiting for account discovery before the first view.

**Decision:** The first render of `AgilePeriodPage` does not await an Octopus call. `OnInitializedAsync` only sets local flags. Account discovery starts in `OnAfterRenderAsync` on the first interactive render. Prerender does not run `OnAfterRenderAsync`, so the prerendered HTML is the form shell and does not wait for the API. After that view is visible, `DiscoverAccountsAsync` loads the account list (viewer account numbers, then `Accounts.GetAsync` for meters, agreement product and dates, and picker labels). When exactly one account is selectable, `DiscoverMetersAsync` may then load that account's meters. Neither call uses `TariffRates`. While those checks run, the form stays visible and `ReportRunProgress` shows a loading message. Automatic selection of that account or of the only selectable meter stops there. It does not read unit rates or standing charges.

The date control does not call `LoadDatePickerContextAsync` and does not call `TariffRates`. Until a selectable meter is chosen, the control is disabled. When a meter is chosen, the form mounts `BbDateRangePicker` immediately. Bounds and presets come from the agreement dates already on that meter, as in section 5. If those dates are missing, or a non-catalogue call that could supply them has not finished within 3 seconds, the picker has no agreement min, max, or disabled dates. There is no "Choose dates" button and no "published unit rates are loading" step. Changing account or meter rebuilds that context from the new meter. It does not start a rate read.

`RunReportAsync` reads half-hourly import consumption, standard unit rates, and standing charges for the submitted range, then calls the calculator. That is the first `TariffRates` use on the page. Consumption is not read because the page appeared or because an account or meter was selected automatically. The report read enforces FR-019, including a day the date control allowed because its rates had not been checked. Submit stays disabled until a selectable account, a selectable meter, and a range the control accepted are all present. It does not wait for a prior rate read.

**Rationale:** The later 6 December 2026 clarification (FR-021, FR-023, SC-007, SC-010) requires the page to be visible before any Octopus read finishes, forbids the half-hour catalogue as a way to fill the calendar, and forbids unit-rate and standing-charge reads until the customer runs the report. Agreement product and dates on the account payload already decide FR-015 selectability and, when present, the FR-021 window. `RatesComplete` stays a report-run concern. No new package, project, or AppHost resource.

**Alternatives considered:**

- Keep awaiting `DiscoverAccountsAsync` inside `OnInitializedAsync` and treat the skeleton as the first view. Rejected: with prerender, that task is finished before any HTML is sent, so the page is not visible before the read finishes.
- Read standard unit rates when the customer opens the date control, and hide days after the latest fully published day. Rejected by the fast date-bounds clarification. The control must not download that catalogue, and an unpublished day inside a known agreement stays selectable.
- Keep a "Choose dates" button so built-in presets stay hidden until a cap is known. Rejected: there is no rate cap to wait for. Custom presets are passed when the picker mounts, so the built-in "last 7 days" (which includes today) is not used.
- Wait 3 seconds on every meter selection before showing dates. Rejected: when agreement dates are already on the meter, they are known and the control must use them. When they are absent and no other non-catalogue call is in flight, waiting would keep the customer on date bounds for no read.
- Add a dedicated Octopus call, other than the account payload, solely to learn agreement dates. Rejected for this slice: `TariffAgreement.ValidFrom` and `ValidTo` already arrive with `Accounts.GetAsync`. A missing date is the unbounded case, not a prompt to invent a second endpoint.
- Add `bUnit` to assert the call order. Rejected: this slice still has no UI test package. The quickstart records the visible order. Penny rules, agreement bounds, and preset dates stay in the library tests.
