# Roadmap: v1 retrospective Agile analysis

Answer whether Octopus Agile has actually saved money for an import electricity customer, using real half-hourly consumption and published rates. v1.0 ([GOALS.md](../../GOALS.md)) is too large for one Spec Kit cycle, so it is split into independently specifiable vertical slices. Each slice runs through its own Spec Kit specify → plan → tasks → implement cycle; see [AGENTS.md](../../AGENTS.md) for the workflow.

**Parent epic:** [ROADMAP.md](../../ROADMAP.md) → **E1**.

**Status legend**: planned · in-progress · done

| ID | Sub-feature | Intent | Scope boundary | Depends on | Status | Sub-spec |
|----|-------------|--------|----------------|------------|--------|----------|
| R1 | Personal Agile period cost | Report what one import meter cost on one Agile tariff for one whole period. | **In:** half-hourly consumption, matched unit rates, standing charge, period total, effective average unit rate; unmatched intervals reported, not silently filled. **Deferred:** alternative tariffs, monthly or peak splits, price-pattern rankings, export, gas, bill reconciliation. | - | in-progress | [spec.md](../001-agile-period-cost/spec.md) |
| R2 | Flat-rate comparison and break-even | Price the same consumption against a user-supplied flat unit rate and standing charge; compute break-even flat unit rate. | **In:** energy and standing-charge totals vs user flat tariff; explicit break-even unit rate; standing charges kept visible in comparison. **Deferred:** Octopus catalogue products, monthly splits, forecasting, personalised quotes. | R1 | planned | - |
| R3 | Monthly and peak breakdown | Split R1 and R2 money totals by calendar month and highlight 16:00-19:00 Europe/London peak consumption and cost. | **In:** monthly aggregates for Agile vs flat comparison where R2 exists; peak window metrics labelled as historical facts. **Deferred:** ranking individual cheapest or most expensive half-hour slots (see R4). | R2 | planned | - |
| R4 | Cheap, expensive, and negative-price intervals | Describe historical consumption that occurred during negative, unusually cheap, and unusually expensive Agile price periods. | **In:** factual classification and consumption/kWh exposure; clear retrospective labelling. **Deferred:** load-shifting advice, price forecasts, tariff recommendations. | R1 | planned | - |
| R5 | Named Octopus tariff counterfactual | Price the same consumption history against another named electricity tariff code using published standing charges and standard unit rates. | **In:** counterfactual cost labelled as hypothetical, not proof of switch eligibility. **Deferred:** Economy 7 and dual-register day/night rates, EV device peak/off-peak rate lists, export, tracker-specific daily pricing without a suitable SDK surface. | R1 | planned | - |
| R6 | Then versus available now | Separate retrospective comparison (catalogue products available during the period) from current decision support (a tariff available today on the same historical profile). | **In:** two clearly labelled result classes; public catalogue and rate history only. **Deferred:** personalised eligibility, partner quotes, product switching, forecasts of future Agile prices. | R5 | planned | - |

## Dependency overview

```mermaid
flowchart TD
  R1[R1 Agile period cost]
  R2[R2 Flat comparison and break-even]
  R3[R3 Monthly and peak]
  R4[R4 Price-pattern intervals]
  R5[R5 Named tariff counterfactual]
  R6[R6 Then versus available now]
  R1 --> R2
  R2 --> R3
  R1 --> R4
  R1 --> R5
  R5 --> R6
```

R4 can be specified once R1 is done; it is ordered after R3 in the table because the primary money question flows R1 → R2 → R3 first.

## Pre-R1 decisions (recorded)

| Topic | Decision |
| --- | --- |
| VAT basis | Including VAT (consumer tool). |
| Billing rounding | 0.01 kWh half-to-even before price multiply; [SCOPE.md](../../SCOPE.md) and [docs/explanation/calculation-defaults.md](../../docs/explanation/calculation-defaults.md); change via ADR if we diverge. |
| Spanning agreements | Report and do not blend in R1. |
| Solution / projects | [Octopus.TariffAnalyser.slnx](../../Octopus.TariffAnalyser.slnx) references core, web, AppHost, ServiceDefaults, and tests ([docs/explanation/application-structure.md](../../docs/explanation/application-structure.md)). |
| Spec Kit | Initialised in the repo (`.specify/`, `.cursor/skills/speckit-*`); slice specs live under `specs/<slice>/` when created. |
| Local API key | [solo-vault.json](../../solo-vault.json) maps `OCTOPUS_ENERGY_API_KEY` → secret `octopus-energy-api-key` (aligned with other Octopus projects); forks customise `vault`. |