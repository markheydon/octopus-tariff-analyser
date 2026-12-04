# Roadmap: Octopus Tariff Analyser

Help Octopus electricity customers understand retrospective costs and clearly labelled counterfactuals from real smart-meter data, starting with Agile import analysis. This file is the **product epic roadmap**: it names and orders major bodies of work. Each epic that is too large for one delivery cycle has its own feature-scoped roadmap under `specs/<epic>/roadmap.md` ([Spec Kit spec-of-specs](https://github.github.com/spec-kit/how-to/spec-of-specs.html)).

**Status legend**: planned · in-progress · done

| ID | Epic | Intent | Scope boundary | Depends on | Status | Epic roadmap |
|----|------|--------|----------------|------------|--------|--------------|
| E1 | v1 retrospective Agile analysis | Deliver [GOALS.md](GOALS.md) v1.0 for import electricity: period Agile cost, flat comparison, breakdowns, price-pattern facts, and named Octopus counterfactuals. | **In:** retrospective import electricity, half-hourly Agile, OctopusEnergy.Client only, CLI-friendly first surface, unit-tested cost logic. **Deferred to E2+:** gas, export, Economy 7 dual-register, forecasts, switching, bill reconciliation. | - | planned | [specs/v1-retrospective-agile-analysis/roadmap.md](specs/v1-retrospective-agile-analysis/roadmap.md) |
| E2 | Extended meters and registers | Analyse consumption and tariffs beyond a single import electricity register (gas, export, day/night). | **In:** fuels and register types called out in [SCOPE.md](SCOPE.md) deferrals once SDK and calculation rules exist. **Deferred:** price prediction and personalised switching (remain out of product scope until explicitly added). | E1 | planned | - |
| E3 | Richer customer surfaces | Present results beyond a minimal CLI without rewriting cost logic. | **In:** UI or service layers that consume the same tested calculation core as E1. **Deferred:** mobile apps, multi-tenant hosting model (decide when E1 outcomes are stable). | E1 | planned | - |

## How epics relate to Spec Kit

When an epic is decomposed (E1 today), implementation runs slice by slice from that epic's roadmap table (IDs **R1**, **R2**, …). A sub-spec's `spec.md` should reference the parent file and row, for example: `Parent roadmap: specs/v1-retrospective-agile-analysis/roadmap.md` → entry **R1**. Update the epic roadmap's `Sub-spec` column when each `specs/<slice>/` directory exists. No Spec Kit initialisation is required to maintain these roadmap files.

## Dependency overview

```mermaid
flowchart LR
  E1[E1 v1 Agile analysis]
  E2[E2 Extended meters]
  E3[E3 Richer surfaces]
  E1 --> E2
  E1 --> E3
```

E2 and E3 are independent of each other once E1 establishes calculation conventions and SDK usage patterns.