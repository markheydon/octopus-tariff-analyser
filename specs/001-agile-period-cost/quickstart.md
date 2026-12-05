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
| 1 | One import meter, one Agile agreement, every half-hour has a reading and one unit rate. Whole local dates. | Summary shows priced consumption, energy cost, standing charge, day count, period total, and average unit rate. Badge says historical Agile cost, including VAT, not a bill. Period total equals energy cost plus standing charge, to the penny. |
| 2 | Same as 1, including a negative unit rate. | That half-hour reduces energy cost. The day rate chart can show the rate below zero. Nothing calls it an error or the cheapest slot. |
| 3 | A Europe/London clock-change day inside a complete period. | Slot count for that local day is the number that occurred, not 48. |
| 4 | One half-hour missing a reading or a rate, on a day whose rates are otherwise fully published. At least one other half-hour prices. | Gap table names the local start. Energy cost excludes it. Standing charge is still the full range. Total is marked incomplete. |
| 5 | Every half-hour unmatched, rates fully published. | No period total and no standing-charge-only total. Gaps listed. |
| 6 | End date includes a local day that does not yet have a unit rate for every half-hour. | No cost and no gap list. Message names the latest fully published end date, or says the start date is not fully published. |
| 7 | Requested dates cross two agreements, or the only agreement is not Agile. | No total. Agreements and dates, or the not-Agile explanation. |
| 8 | API key that can see two loadable accounts, or an account with two import meters. | A choice list with optional property hints. No automatic selection and no total until one is chosen. A single account or single meter is selected automatically. Changing account reloads the meter list. |
| 9 | Network response is 401, 403, 404, or unreachable API. | Plain explanation via `ApiFailure`. The key is not on screen. |

Chart checks on scenario 1:

- Daily bars appear. The caption says they are unrounded daily groups and that the headline energy cost is rounded once for the whole period.
- The day chart defaults to the first date and shows a step line of unit rates. Changing the day does not change the period total.
- No monthly split, peak-window box, or ranking.

## Automated check

Calculator tests in `tests/Octopus.TariffAnalyser.Tests` cover the penny rules without a live API (SC-002). They do not start the AppHost.

```bash
bash scripts/verify-no-em-dash.sh
dotnet format Octopus.TariffAnalyser.slnx --verify-no-changes
dotnet build Octopus.TariffAnalyser.slnx -c Release -warnaserror
dotnet test Octopus.TariffAnalyser.slnx -c Release --no-build
```

AppHost resource tests are out of scope (`AGENTS.md`).
