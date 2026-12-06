# Quickstart: Personal Agile Period Cost

Validation after implementation. This is not the implementation itself.

## Prerequisites

- .NET SDK pinned in `global.json` (.NET 10).
- Aspire CLI on the same major as the AppHost packages (17.0.x when this plan was written).
- An Octopus dashboard API key for an import electricity account. Do not commit it.
- The AppHost and web projects from [plan.md](plan.md) exist.

## Secret

From the repository root, with Solo Dev Vault and `solo-vault.json` after `az login` (vault injects `OCTOPUS_ENERGY_API_KEY` only for the child process):

```bash
sv run aspire secret set Parameters:octopus-api-key --envvar OCTOPUS_ENERGY_API_KEY \
  --apphost src/Octopus.TariffAnalyser.AppHost --non-interactive
```

Aspire stores the value under `~/.aspire/secrets/` for this AppHost (`ASPIRE_USER_SECRETS_ID`). Later `aspire start` passes it to `web` as `OCTOPUS_ENERGY_API_KEY`; you do not wrap `aspire start` in `sv run` unless you are re-running `secret set`.

Confirm `appsettings.json` under the AppHost and the web project do not contain the key.

## Run

```bash
aspire start --non-interactive --apphost src/Octopus.TariffAnalyser.AppHost
aspire wait web
aspire describe --format Json
```

`aspire describe` shows `web` and the secret parameter, and no database. Open the `web` HTTP endpoint from the dashboard.

## Scenarios

Use a period you can recompute by hand or from a fixture. Expected figures follow [data-model.md](data-model.md) and [spec.md](spec.md).

| # | Setup | Expect |
| --- | --- | --- |
| 1 | One selectable meter, one Agile agreement, every half-hour has a reading and one unit rate, more than one date. Whole local dates. | Summary shows priced consumption, energy cost, standing charge, day count, period total, and average unit rate. Badge says historical Agile cost, including VAT, not a bill. Period total equals energy cost plus standing charge, to the penny. The period unit-rate view shows every date without a day picker. |
| 2 | Same as 1, including a negative unit rate. | That half-hour reduces energy cost. Its row shows the rate below zero. Nothing calls it an error or the cheapest slot. |
| 3 | A Europe/London clock-change day inside a complete period. | That date's line has the half-hours that occurred, not 48. The missing clock hour is not drawn as a gap. A long day does not stack the repeated hour on one point. |
| 4 | One half-hour missing a reading or a rate, on a day whose rates are otherwise fully published. At least one other half-hour prices. | Summary shows the unmatched count and unpriced consumption. It does not name the half-hour. That point is a gap in the rate line, not zero. Energy cost excludes it. Standing charge is still the full range. Total is marked incomplete. |
| 5 | Every half-hour unmatched, rates fully published. | No period total, no standing-charge-only total, and no period unit-rate view. Unmatched count and unpriced consumption are shown. Half-hours are not listed. |
| 6 | End date includes a local day that does not yet have a unit rate for every half-hour. | No cost, no unmatched summary, and no period unit-rate view. Message names the latest fully published end date, or says the start date is not fully published. The date control does not offer that day. |
| 7 | Requested dates cross two agreements, or the only agreement is not Agile. | No total and no period unit-rate view. Agreements and dates, or the not-Agile explanation. The date control does not leave a cross-agreement range selected. |
| 8 | API key that can see two accounts, or an account with an Agile import meter, a gas meter, and an electricity meter that has never had Agile. | Every account and meter is shown. Only accounts and meters that have had an Agile import agreement can be selected. When more than one meter is listed and fuel is known, the label says gas or electricity. Nothing that cannot be selected is pre-selected. Exactly one selectable account or meter is selected automatically. If none can, the page says no Agile import agreement is available and no report runs. |
| 9 | Network response is 401, 403, 404, or unreachable API. | Plain explanation via `ApiFailure`. The key is not on screen. |
| 10 | Today is fully published and inside the agreement. | "Last 7 days" ends yesterday and does not include today. "Last 30 days", "this month", and "this year" include today. Today can still be chosen by hand. |
| 11 | Today is not fully published. | "Last 7 days" ends on the latest fully published day and does not include today or an unpublished yesterday. The other three presets end on that same latest day. "Last 7 days" is absent when that end is before the agreement start. |

Period view checks on scenario 1:

- One row per date. Each row has that date's energy bar and a small half-hour rate line.
- The caption says the bars are unrounded daily sums and that the headline energy cost is rounded once for the whole period.
- There is no day picker, monthly split, peak-window box, or ranking.
- A period with no period total does not show the view.

Library checks, without the AppHost, for `ReportChartSeries`: one row per date; bar pounds equal the sum of unrounded priced charges; a null rate for an unmatched slot; no point for a half-hour that did not occur; a negative rate kept; no view when the report has no period total.

## Automated check

Calculator tests in `tests/Octopus.TariffAnalyser.Tests` cover the penny rules and the period unit-rate series without a live API (SC-002, SC-009). They do not start the AppHost. UI behaviour is checked with the scenarios above.

```bash
bash scripts/verify-no-em-dash.sh
dotnet format Octopus.TariffAnalyser.slnx --verify-no-changes
dotnet build Octopus.TariffAnalyser.slnx -c Release -warnaserror
dotnet test Octopus.TariffAnalyser.slnx -c Release --no-build
```

AppHost resource tests are out of scope (`AGENTS.md`).
