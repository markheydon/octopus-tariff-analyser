# Goals

**Project:** Octopus Tariff Analyser
**Owner:** Mark Heydon
**Last updated:** 4 December 2026

---

## Why This Exists

Octopus Agile customers see volatile half-hourly prices and often wonder whether Agile has actually saved money compared with a simple flat-rate tariff or other Octopus products. This application uses real smart-meter consumption and published Agile (and alternative) rates to produce transparent, retrospective cost comparisons and clearly labelled counterfactuals.

---

## Goals for v1.0

- **G1:** Answer "what did my electricity cost on Agile for a chosen period?" from actual consumption and applicable unit rates and standing charges.
- **G2:** Compare that same consumption against at least one user-defined flat tariff and report savings or extra cost plus a break-even flat unit rate.
- **G3:** Present monthly and peak-window breakdowns and basic price-pattern insights without predicting future prices.
- **G4:** Integrate with Octopus only through [OctopusEnergy.Client](https://github.com/markheydon/octopus-energy-dotnet); never duplicate direct Octopus API clients in this repository.
- **G5:** Keep cost logic unit-testable without live API calls; protect API keys and account identifiers.

---

## Success Looks Like

- A customer (or contributor) can run the tool end-to-end with their dashboard API key and get understandable money totals with VAT basis stated (see [docs/explanation/calculation-defaults.md](docs/explanation/calculation-defaults.md)).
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
- Gas, export, or non-electricity tariffs in epic E1 / initial v1 slices (see [ROADMAP.md](ROADMAP.md) and [specs/v1-retrospective-agile-analysis/roadmap.md](specs/v1-retrospective-agile-analysis/roadmap.md)).
- Replacing Octopus billing or official statements as the source of truth for charges.

---

## Revision History

| Date | Change | Reason |
|---|---|---|
| 4 December 2026 | Initial product goals | Bootstrap from csharp-oss-template |