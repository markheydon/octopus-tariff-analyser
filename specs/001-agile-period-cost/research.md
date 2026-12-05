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

Do not call `AccountBilling`, meter-reading mutations, devices, telemetry, Octoplus, or product switch. Gas meter points and export meter points (`IsExport == true`) are ignored.

Viewer discovery may list account numbers the key no longer reaches. Those `Accounts.GetAsync` calls (403/404) are skipped so the picker only shows loadable accounts. If every listed number fails, the run stops with `NoAccounts` and guidance to check API key access.

Account and meter choice matches FR-015 on the page: one loadable account or one import meter is auto-selected; more than one uses `BbSelect` in the request form with optional property hints from `SupplyLabels` in the class library. None loadable stops with an explanation. `ChooseAccount` / `ChooseMeter` report outcomes are reserved but not emitted by the application service.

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

A day fails FR-019 when any expected slot on that local date has no published standard unit rate. The run then calculates no cost. The message names the latest end date on or before the requested end whose every local half-hour has a rate, and asks for a range that ends on or before that date. Those unpublished slots are not listed as unmatched gaps.

**Rationale:** FR-012 and FR-019 are calendar half-hours, not the CET Agile pricing day. The SDK explanation notes that Agile rates are often published by 16:00 Europe/London and that a short list before then is normal. That is exactly the FR-019 refusal, not a prompt to invent slots.

**Alternatives considered:**

- Pricing a partial future day and labelling it incomplete. Rejected by the spec clarification on 4 December 2026.
- Assuming every local day has 48 slots. Rejected by FR-012.

## 6. Money and presentation numbers

**Decision:** Follow FR-005 to FR-008 and [docs/explanation/calculation-defaults.md](../../docs/explanation/calculation-defaults.md). `TariffCharge.ValueIncVat` is pence. Displayed money is pounds sterling, including VAT, after the single penny rounding step. `MidpointRounding.ToEven` is the half-to-even mode.

Daily chart values are the sum of unrounded half-hour charges for priced slots on that local date, converted to pounds for the axis. They are not penny-rounded per day. The headline energy cost remains the period sum rounded once. The chart caption says so.

**Rationale:** Rounding each day to the penny would make the bars disagree with FR-006. A chart that looks like a second official total would mislead the customer (constitution II).

**Alternatives considered:**

- Hiding the daily chart to avoid any second figure. Rejected: the user asked for graphs that match the report, and a caption plus unrounded daily sums keeps one official energy cost.
- Plotting half-hourly charges for the whole period (up to about 17,600 points). Rejected: unreadable, and close to the price-pattern ranking deferred to R4.

## 7. UI composition

**Decision:** BlazorBlueprint **4.2.0** (`BlazorBlueprint.Components`, latest stable on 4 December 2026). Interactive Server. Components and data flow are in [contracts/ui-report.md](contracts/ui-report.md).

Charts, and only these:

- `BbBarChart` of unrounded daily energy cost for a report that priced at least one half-hour.
- `BbLineChart` (`CurveType.Step`) of the including-VAT unit rate for one customer-chosen local day in the range (default: the first day). Missing slots are breaks in the line, not zeroes.

No pie, gauge, heatmap, map, or "cheapest / dearest slot" callout. No monthly or 16:00-19:00 split (FR-017). Summary figures stay in cards. Gaps stay in a table. Refusals are alerts with no cost charts.

A small consumer Tailwind build supplies layout classes (`grid`, spacing). Do not `@source` BlazorBlueprint. Library `bb:` utilities are not the page layout system.

**Rationale:** The screen has to be readable for a customer (SC-006 usability goal) without becoming a dashboard of widgets. Each chart answers one question: how the energy cost sat across the dates, and what the published half-hourly rate did on a day they choose. Negative rates stay visible (user story 1, scenario 3) because the line can cross zero.

**Alternatives considered:**

- Text-only report. Rejected by the planning request.
- Dual-axis price-and-consumption chart. Rejected: two units on one axis are easy to misread, and a third chart is more chrome than the slice needs. That day's priced kWh remains a figure beside the rate line.
- `bUnit` UI tests. Rejected for this slice: no extra test package was requested. Calculation tests carry SC-002. The UI is checked with the quickstart.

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
