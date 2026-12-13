# Calculation defaults and result labelling

**Audience:** anyone interpreting money totals from Octopus Tariff Analyser.

**Status:** VAT basis, interval rounding, and the refusal to blend overlapping agreements are fixed by the project constitution. This page explains them for readers. Those three rules change only by amending the constitution. Other calculation behaviour still changes through [SCOPE.md](../../SCOPE.md) or an [ADR](../../adr/). Slice **R1** implements these rules for personal Agile period cost; later slices extend comparison and breakdown behaviour without changing the constitution-backed defaults.

---

## What the tool does (and does not do)

The analyser uses **historical** smart-meter consumption and **published** Octopus unit rates and standing charges to answer retrospective cost questions. It does **not** forecast future Agile or wholesale prices, run personalised switch quotes, or reproduce Octopus bill PDFs line for line.

Octopus data is loaded only through the **[OctopusEnergy.Client](https://github.com/markheydon/octopus-energy-dotnet)** package. Billing-grade interval charge breakdown is not exposed by the SDK; this app implements its own calculator on top of SDK consumption and rate helpers.

---

## VAT basis

Reported money amounts use **including VAT** values (`ValueIncVat` and inc-VAT fields from the SDK). Any output where inc-VAT vs ex-VAT could be ambiguous must state the basis explicitly.

---

## Consumption rounding before pricing

Before multiplying consumption by a unit rate, each interval's kWh is rounded to **0.01 kWh** using **half-to-even** (banker's rounding). This matches Octopus billing behaviour described in the SDK's [units, VAT, and time](https://github.com/markheydon/octopus-energy-dotnet/blob/main/docs/explanation/units-vat-and-time.md) explanation.

If we deliberately diverge from that rule, the change will be recorded in an ADR and this page will be updated.

---

## Tariff agreements in one analysis period

If more than one electricity agreement applies in the chosen period, the tool **does not blend** tariffs into a single silent total. R1 detects the condition, reports it, and does not show a blended total (exact UX is defined in the [R1 spec](../../specs/001-agile-period-cost/spec.md)).

---

## Historical facts versus counterfactuals

| Kind | Meaning | Example label intent |
| --- | --- | --- |
| **Historical fact** | What your consumption actually cost on the tariff you were on, using rates that applied at the time | "Agile cost for this period" |
| **Counterfactual** | What the **same** consumption would have cost on a different tariff or rate, using published standing charges and unit rates | "Hypothetical cost on tariff X"; not proof you could or should switch |

Comparisons against a user-supplied flat rate (roadmap slice R2) and named Octopus products (R5, R6) are counterfactuals unless clearly scoped as "available then" retrospective catalogue comparisons. The UI and CLI must keep these classes visually and verbally distinct.

---

## Related project context

- Product goals: [GOALS.md](../../GOALS.md)
- Scope boundaries: [SCOPE.md](../../SCOPE.md)
- v1 delivery slices: [specs/retrospective-agile-analysis/roadmap.md](../../specs/retrospective-agile-analysis/roadmap.md)