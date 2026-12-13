# Goals

**Project:** Octopus Tariff Analyser
**Owner:** Mark Heydon
**Last updated:** 13 December 2026

---

## Why This Exists

Octopus exposes a large amount of account, consumption, and tariff data. That volume, on its own, does not help a household. This application exists to turn that data into reports and features a customer can use: a clearer picture of how they use Octopus Agile, what that use cost, and enough evidence to decide for themselves whether to use less energy or keep household bills down.

v1 does that retrospectively. Agile prices move every half-hour, and customers often wonder whether Agile has actually saved money compared with a simple flat-rate tariff or other Octopus products. The application uses real smart-meter consumption and published Agile (and alternative) rates to produce transparent historical costs, comparisons, and clearly labelled counterfactuals. Forecasting, load-shifting instructions, and tariff switching stay outside the product (see [SCOPE.md](SCOPE.md)).

---

## Customer value

Every report, chart, and feature has to earn its place with the customer. It should help them understand their Agile usage or cost, or give them evidence for a decision about using less energy or reducing what they pay. Showing more of the Octopus feed, with no change in what the customer can understand or decide, does not meet this bar even when the data is available.

This sits above individual slices. Later slices may add comparisons, breakdowns, or other views. Each one still has to answer a customer question about their own use of Agile.

---

## Goals for v1.0

- **G1:** Answer "what did my electricity cost on Agile for a chosen period?" from actual consumption and applicable unit rates and standing charges.
- **G2:** Compare that same consumption against at least one user-defined flat tariff and report savings or extra cost plus a break-even flat unit rate.
- **G3:** Present monthly and peak-window breakdowns and basic price-pattern insights without predicting future prices.
- **G4:** Integrate with Octopus only through [OctopusEnergy.Client](https://github.com/markheydon/octopus-energy-dotnet); never duplicate direct Octopus API clients in this repository.
- **G5:** Keep cost logic unit-testable without live API calls; protect API keys and account identifiers.

---

## Success Looks Like

- A customer (or contributor) can run the tool end-to-end with their dashboard API key and get understandable money totals with VAT basis stated (see [docs/explanation/calculation-defaults.md](docs/explanation/calculation-defaults.md)). Slice **R1** implements the first part of that journey in development; there is no supported end-user release yet (see [README.md](README.md)).
- Each shipped report or feature answers a customer question about their Agile use or cost, and leaves them better able to decide whether to use less energy or reduce household bills.
- Historical facts (what happened) are always distinguishable from counterfactuals (what the same consumption would have cost on another tariff).
- The repository is a credible sample of building a real product on `OctopusEnergy.Client`.

---

## Kill Criteria

- If reliable Agile cost calculation cannot be validated without opaque assumptions, pause product slices until rules are documented and tested.
- If required Octopus data is not available through the SDK, extend [octopus-energy-dotnet](https://github.com/markheydon/octopus-energy-dotnet) rather than calling the API from this app.

---

## What This Is NOT For

(See also: [SCOPE.md](SCOPE.md))

- Forecasting wholesale or Agile prices.
- Personalised switch quotes, eligibility, or automated switching.
- Gas, export, or non-electricity tariffs in epic E1 / initial v1 slices (see [ROADMAP.md](ROADMAP.md) and [specs/retrospective-agile-analysis/roadmap.md](specs/retrospective-agile-analysis/roadmap.md)).
- Replacing Octopus billing or official statements as the source of truth for charges.

---

## Revision History

| Date | Change | Reason |
|---|---|---|
| 4 December 2026 | Initial product goals | Bootstrap from csharp-oss-template |
| 6 December 2026 | Customer-value principle in Why This Exists, Customer value, and Success Looks Like | Reports and features must help a customer understand Agile use and cost, and decide for themselves about energy use and household bills |
| 8 December 2026 | Success Looks Like clarifies pre-implementation repository state | Align goals with empty `src/` / `tests/` until R1 ships |
| 13 December 2026 | Success Looks Like reflects R1 implementation in repo | Application projects and tests exist; release still pre-v1 |