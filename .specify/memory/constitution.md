<!--
Sync Impact Report
- Version change: 1.0.0 → 2.0.0
- Modified principles:
  - I. Octopus integration via SDK only → I. Single integration boundary
  - II. Historical facts versus counterfactuals (retained; external references removed)
  - III. Documented, testable calculation rules → III. Explicit, testable calculations
  - IV. Scope discipline → IV. Specification-bounded scope
  - V. Simplicity and proportionate design → V. Proportionate design
- Added principles:
  - VI. Security by design
  - VII. Explicit error handling
  - VIII. Independent testability
  - IX. Complete documentation
  - X. Visible progress while work is running
  - XI. Separation of concerns
  - XII. Requirement traceability
- Added sections: Quality Gates, Compliance Review
- Removed sections: Product and Technical Constraints; Delivery and Quality Gates
- Follow-up TODOs: none
- Relocated (not governance): runtime, test framework, package policy, Aspire
  consumption, and the named Octopus client → tech-stack.md. Secret-handling
  examples already live in SECURITY.md. Pull-request commands already live in
  AGENTS.md. This report is scratch for review and is removed before commit.
-->

# Octopus Tariff Analyser Constitution

## Core Principles

### I. Single integration boundary

Each external provider MUST be accessed through exactly one integration boundary.
The application MUST NOT add another client, protocol, or direct remote call for a
provider that boundary already serves. When the boundary lacks a required capability,
that capability MUST be added at the boundary before the application uses it.
Presentation, pricing, and persistence MUST NOT call that provider except through
the boundary.

**Rationale:** One boundary keeps provider access reviewable and stops a second
client from bypassing it.

### II. Historical facts versus counterfactuals

Every user-visible cost or comparison MUST state whether it is a historical fact or
a counterfactual. A historical fact is what the consumption cost on the tariff and
rates that applied at the time. A counterfactual is what the same consumption would
have cost under different rates or a different tariff. A counterfactual MUST NOT be
presented as a bill, as money the customer owes, or as an official supplier statement.

**Rationale:** Retrospective analysis must not be mistaken for a liability or a
supplier bill.

### III. Explicit, testable calculations

These calculation rules are mandatory:

- Reported money MUST be VAT-inclusive. Where a figure could be read as either
  including or excluding VAT, the result MUST state that it includes VAT.
- Before a unit rate is applied, each consumption interval MUST be rounded to
  0.01 kWh using half-to-even rounding.
- When more than one tariff agreement applies in the analysis period, the
  implementation MUST detect that overlap, MUST NOT blend the agreements into one
  total, and MUST NOT present a single combined cost as if one agreement covered
  the period.

Any further money or consumption rule the implementation uses MUST be written in
the specification for that change. Cost results MUST be reproducible by tests that
do not call live external services. A result that depends on an assumption not
written in the specification MUST NOT be implemented. The three rules above change
only by amending this constitution.

**Rationale:** Billing-adjacent results are acceptable only when the rule and a
failing test exist before the figure is shown.

### IV. Specification-bounded scope

An implementation MUST satisfy only the behaviour its specification allows.
Behaviour the specification excludes MUST NOT be added. Widening that behaviour
requires an updated specification before any code change.

**Rationale:** Unspecified behaviour cannot be reviewed as in or out of scope.

### V. Proportionate design

The design MUST be the smallest one that meets the specification. A new
abstraction, dependency, or infrastructure component MUST be necessary for that
specification. A structural decision that later work must preserve MUST be recorded
as an accepted architectural decision before implementation depends on it.

**Rationale:** Extra structure that the specification does not require cannot be
justified in review.

### VI. Security by design

This application is security-first. Every user-supplied value, and every value taken
from outside the application before it is trusted, MUST be checked against an
explicit allow rule before it affects a query, calculation, external call,
persistence, or display. A failed check MUST stop that use. Secrets, credentials,
account identifiers, and customer consumption data MUST NOT be committed, logged, or
returned in errors. When validation or authorisation does not succeed, the outcome
MUST be denial.

**Rationale:** Unvalidated input and leaked secrets are observable failures, not
style preferences.

### VII. Explicit error handling

Every failure MUST be represented by an explicit error or failure result. The
implementation MUST NOT ignore a failure, swallow it, or replace it with success or
an undefined value. The caller MUST be able to tell that the operation failed. A
user-visible failure MUST state what failed and whether the user can retry.

**Rationale:** A hidden failure cannot be distinguished from success.

### VIII. Independent testability

Every change to cost, validation, security, error reporting, or other user-visible
behaviour MUST include an automated test that fails when that behaviour is wrong.
Tests of those rules MUST run without live external services and without a live
database.

**Rationale:** A behaviour with no failing test is not yet checkable.

### IX. Complete documentation

Every type, function, and non-obvious branch added or changed MUST document its
purpose. Every public member and every user-facing behaviour MUST also document its
inputs, outputs, and failure behaviour. A change that omits that documentation is
incomplete.

**Rationale:** Review can confirm documentation only when the required facts are
written on the change itself.

### X. Visible progress while work is running

When a user-facing operation waits on an external service or a data store, the
interface MUST show a distinct in-progress state for the whole wait. It MUST replace
that state with success or failure when the operation ends. It MUST NOT present a
finished result while the operation is still running, and it MUST NOT leave the user
with no indication that work is outstanding.

**Rationale:** A wait without feedback is indistinguishable from a hang.

### XI. Separation of concerns

Pricing and consumption rules, access to external systems, persistence, and
presentation MUST be separable. A reviewer MUST be able to verify pricing rules
without the presentation layer, without the remote service, and without a live
database. Presentation MUST NOT be the only place a pricing rule exists.

**Rationale:** A rule that can be checked in only one layer is not independently
verifiable.

### XII. Requirement traceability

Every specification statement, plan item, task, and implementation change MUST name
the requirement it satisfies. A change with no named requirement MUST NOT proceed.

**Rationale:** Untraceable work cannot be accepted or rejected against a requirement.

## Quality Gates

- A specification, plan, task, or pull request MUST be rejected when any applicable
  principle is unanswered or answered no.
- Compliance MUST be decided from the artefact under review. Another document MUST
  NOT be required to interpret a principle, and MUST NOT waive one.
- A change MUST NOT merge until a human reviewer has accepted it.

## Compliance Review

Reviewers MUST check every principle the change can affect. A single "no" rejects
the change. Technology choices, libraries, frameworks, and house conventions are
outside this document and MUST NOT be treated as amendments to it.

## Governance

This constitution is the highest-priority rule for specifications, plans, tasks, and
implementations. It is self-contained. No other repository document can add, remove,
or weaken a principle. Where another document conflicts with this constitution, this
constitution applies.

Amendments MUST update this document with a stated rationale, a semantic version
bump, and ISO `YYYY-MM-DD` dates. MAJOR applies to a backward-incompatible removal
or redefinition of a principle. MINOR applies to a new principle or a material
expansion. PATCH applies to a clarification that does not change a yes or no outcome.

**Version**: 2.0.0 | **Ratified**: 2026-12-04 | **Last Amended**: 2026-12-08
