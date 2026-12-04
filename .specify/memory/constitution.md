<!--
Sync Impact Report
- Version change: (placeholder template) → 1.0.0
- Modified principles: N/A (initial ratification from unresolved template)
- Added sections: Core Principles (5), Product and Technical Constraints, Delivery and Quality Gates, Governance
- Removed sections: Template placeholders and HTML scaffold comments
- Follow-up TODOs: none
-->

# Octopus Tariff Analyser Constitution

## Core Principles

### I. Octopus integration via SDK only

All Octopus Energy data access MUST go through the **OctopusEnergy.Client** NuGet package.
This repository MUST NOT add direct HTTP or GraphQL clients for Octopus or Kraken.
If a roadmap slice needs capability the SDK lacks, extend
[octopus-energy-dotnet](https://github.com/markheydon/octopus-energy-dotnet) first rather
than bypassing the client here.

**Rationale:** Keeps wire formats, pagination, and domain helpers in one maintained library
and makes this repo a credible sample consumer (see [GOALS.md](../../GOALS.md) G4).

### II. Historical facts versus counterfactuals

Every user-visible cost result MUST clearly distinguish **what happened** (historical Agile
or actual tariff costs from real rates and consumption) from **what would have happened**
(counterfactual comparisons on the same consumption). The product MUST NOT present
counterfactuals as billing truth or official Octopus statements.

**Rationale:** Retrospective analysis must not mislead customers about liability or past bills
(see [GOALS.md](../../GOALS.md) success criteria and [SCOPE.md](../../SCOPE.md)).

### III. Documented, testable calculation rules (NON-NEGOTIABLE)

Money and consumption rules agreed in [SCOPE.md](../../SCOPE.md) and
[docs/explanation/calculation-defaults.md](../../docs/explanation/calculation-defaults.md)
(for example inc-VAT display, interval kWh rounding, no blending of agreements in R1) are
binding for implementation unless changed via ADR or explicit scope amendment.
Cost logic MUST be unit-testable **without live Octopus API calls**. Features that cannot be
validated without opaque assumptions MUST pause until rules are documented and covered by tests.

**Rationale:** Billing-adjacent maths requires traceability; kill criteria in GOALS depend on this.

### IV. Scope discipline

Implement only what [SCOPE.md](../../SCOPE.md) and the active epic or slice spec allow.
Out-of-scope items (price forecasting, automated switching, direct API duplication, gas or
export in early v1 slices, and similar) MUST NOT land without an explicit scope change.
Prefer extending the SDK over reimplementing SDK responsibilities in this application.

**Rationale:** Prevents scope creep and preserves a focused v1 retrospective Agile analyser.

### V. Simplicity and proportionate design

Start with the smallest change that meets the spec. New abstractions, packages, and
infrastructure MUST be justified against the current slice. Significant architecture changes
require an ADR under `adr/`. Follow [CONVENTIONS.md](../../CONVENTIONS.md) and
[implementation-guardrails](../../.agents/skills/implementation-guardrails/SKILL.md) discipline.

**Rationale:** The codebase is bootstrapping; YAGNI keeps delivery credible and reviewable.

## Product and Technical Constraints

- **Runtime:** .NET 10 (`net10.0`), SDK pinned in `global.json`; warnings as errors.
- **Testing:** xUnit v3 with Microsoft Testing Platform; NSubstitute when mocks are required;
  built-in asserts only (see [CONVENTIONS.md](../../CONVENTIONS.md)).
- **Secrets:** No committed API keys, account identifiers, or customer consumption data.
  Development keys via approved secret workflows (for example Solo Dev Vault).
- **Documentation:** UK English; no em dash (U+2014) in product-scope prose; user-facing
  calculation behaviour documented in `docs/`.
- **Dependencies:** Do not add or remove NuGet packages without explicit human instruction;
  central versions live in `Directory.Packages.props` when maintained.
- **Aspire:** When AppHost models a resource, consume it through Aspire DI and integration
  clients, not guessed connection strings ([AGENTS.md](../../AGENTS.md)).

## Delivery and Quality Gates

- **Spec Kit:** Feature work under `specs/` follows the constitution first, then
  `/speckit-specify`, `/speckit-plan`, `/speckit-tasks`, and implementation commands as
  documented in [AGENTS.md](../../AGENTS.md).
- **Pull requests:** Human review required before merge. Before opening a PR, run
  `scripts/verify-no-em-dash.sh`, `dotnet format --verify-no-changes`, Release build with
  `-warnaserror`, and `dotnet test --no-build` ([AGENTS.md](../../AGENTS.md),
  [plan/PULL_REQUEST_POLICY.md](../../plan/PULL_REQUEST_POLICY.md)).
- **Compliance check:** Reviewers SHOULD verify principles I–III for any change touching
  Octopus access, cost calculation, or user-facing money totals.

## Governance

This constitution is the highest-priority governance document for Spec Kit feature work and
supersedes ad hoc process when they conflict. [GOALS.md](../../GOALS.md) and
[SCOPE.md](../../SCOPE.md) define product intent; [CONVENTIONS.md](../../CONVENTIONS.md) and
[AGENTS.md](../../AGENTS.md) define day-to-day engineering rules.

**Amendments:** Use `/speckit-constitution` with a clear rationale. Bump
**CONSTITUTION_VERSION** per semantic versioning: MAJOR for incompatible principle removals or
redefinitions; MINOR for new principles or material expansions; PATCH for clarifications only.
Record ratification and last-amended dates in ISO `YYYY-MM-DD` form.

**Version**: 1.0.0 | **Ratified**: 2026-12-04 | **Last Amended**: 2026-12-04