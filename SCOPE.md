# Scope

**Project:** Octopus Tariff Analyser
**Last updated:** 13 December 2026

Product direction: [ROADMAP.md](ROADMAP.md). v1 slice order and boundaries: [specs/retrospective-agile-analysis/roadmap.md](specs/retrospective-agile-analysis/roadmap.md).

---

## Documentation

| Channel | Audience |
| --- | --- |
| [README.md](README.md) | Repository visitors: what the project is, dev environment, build and test once projects exist, secrets hygiene |
| [docs/](docs/README.md) | Product-facing calculation rules, local run how-to, and structure explanations |
| [specs/](specs/) | Delivery slices and Spec Kit workflow when initialised |
| [GOALS.md](GOALS.md), this file, [CONVENTIONS.md](CONVENTIONS.md) | Goals, boundaries, and coding rules for contributors and agents |

User-facing calculation defaults are explained in [docs/explanation/calculation-defaults.md](docs/explanation/calculation-defaults.md).

---

## Calculation defaults (agreed pre-R1)

VAT basis, interval rounding, and the refusal to blend overlapping agreements are fixed by the project constitution. This table records them for product readers. Those three rules change only by amending the constitution. Any other calculation behaviour still changes through an ADR or a scope change.

| Topic | Decision |
| --- | --- |
| Money display | **Including VAT** (`ValueIncVat` / inc-VAT fields); every reported figure must state its VAT basis where ambiguity is possible. |
| Consumption before multiply | Round each interval to **0.01 kWh** using **half-to-even** before multiplying by unit rate, matching Octopus billing behaviour described in [OctopusEnergy.Client docs](https://github.com/markheydon/octopus-energy-dotnet/blob/main/docs/explanation/units-vat-and-time.md). Documented for readers in [docs/explanation/calculation-defaults.md](docs/explanation/calculation-defaults.md); revisit via ADR if we deliberately diverge. |
| Multiple agreements in one period | **Do not blend** tariffs: detect, report, and stop or require a narrower period in R1 (exact UX is for the R1 spec). |

---

## In Scope - v1.0

- Retrospective **import electricity** analysis for customers on (or comparing to) **Octopus Agile** using half-hourly consumption.
- Octopus data access **only** via NuGet package **OctopusEnergy.Client** ([octopus-energy-dotnet](https://github.com/markheydon/octopus-energy-dotnet)).
- Cost and comparison calculations in this application (the SDK documents units and join helpers; it does not ship a billing-grade cost calculator).
- A useful first interface may be a CLI; architecture must not preclude later UI or service components aligned with the template.
- Clear labelling of **historical** results versus **counterfactual** or **current decision support** scenarios.
- Tests that exercise calculation logic without requiring live Octopus API calls.
- Secure handling of dashboard API keys (for example via [Solo Dev Vault](https://github.com/markheydon/solo-dev-vault) in development); no committed secrets or customer account data.

---

## Out of Scope

Do not implement without an explicit scope change.

- Direct HTTP or GraphQL calls to Octopus/Kraken outside **OctopusEnergy.Client**.
- Gas consumption, export MPAN analysis, and dual-register Economy 7 pricing in early v1 slices and epic E1 (see epic **E2** in [ROADMAP.md](ROADMAP.md) and slice deferrals in the v1 epic roadmap).
- Price prediction, scheduling advice, or optimisation of future consumption.
- Partner quote APIs, account creation, or product-switch execution.
- Bill PDF parsing or half-hourly reconciliation to ledger lines (SDK billing models do not expose interval charge breakdown).
- Recreating SDK responsibilities (pagination, rate lists, consumption fetch, `ConsumptionPricePeriodMatching`).

---

## Revision History

| Date | Change | Reason |
|---|---|---|
| 4 December 2026 | Initial product scope | Bootstrap from csharp-oss-template |
| 4 December 2026 | Calculation defaults table; documentation channel map; link user calc doc | Pre-R1 documentation pass |
| 8 December 2026 | VAT, rounding, and no-blend rules follow the constitution | Those rules are no longer amendable from this file alone |
| 8 December 2026 | README documentation channel notes pre-code bootstrap | `src/` and `tests/` are empty until R1 scaffolding lands |
| 13 December 2026 | Documentation channel lists run and structure docs | R1 solution present; `docs/how-to` and `application-structure` added |