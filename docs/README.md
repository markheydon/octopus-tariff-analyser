# Documentation

**Audience:** people who will run the analyser and need to trust its figures, plus contributors who want calculation and labelling rules without spelunking the codebase. Contributor workflow stays in [README.md](../README.md), [CONTRIBUTING.md](../CONTRIBUTING.md), and [CONVENTIONS.md](../CONVENTIONS.md).

Delivery planning and slice boundaries live under [specs/](../specs/). Slice **R1** (personal Agile period cost) is implemented in the solution under `src/`; this folder holds durable product-facing material that outlives a single spec directory.

| Diátaxis type | Document | Status |
| --- | --- | --- |
| How-to | [Run locally](how-to/run-locally.md) | Covers build, test, Aspire, and API key setup |
| Explanation | [Application structure](explanation/application-structure.md) | Solution projects and R1 boundaries |
| Explanation | [Calculation defaults](explanation/calculation-defaults.md) | Agreed rules (constitution-backed where noted) |

For end-to-end manual acceptance of R1 after changes, use the checklist in [specs/001-agile-period-cost/quickstart.md](../specs/001-agile-period-cost/quickstart.md).

There is no separate published doc site yet; browse these files on GitHub. If GitHub Pages is enabled later, build from this directory and keep this page as the index.