# Agent Instructions

Repository-specific operating rules for AI coding agents.

## Core Context

Read before non-trivial changes:

- `GOALS.md`
- `SCOPE.md`
- `CONVENTIONS.md`
- `adr/` - accepted decisions
- `.specify/memory/constitution.md` - when you are doing Spec Kit feature work (principles and quality gates)

## Language

UK English in documentation, comments, and user-facing text. Do not use the em dash (U+2014); see `CONVENTIONS.md` (Documentation). To drop the em-dash CI check, delete [`.github/workflows/no-em-dash.yml`](.github/workflows/no-em-dash.yml).

## Tech Stack

Technology choices are recorded in [plan/tech-stack.md](plan/tech-stack.md).

## Skills

### Configuration inventory

[`.cursor/settings.json`](.cursor/settings.json) enables Cursor plugin bundles for **dotnet-agent-skills** and **aspire-skills/aspire**. Plugin skills load from the Cursor plugin cache, **not** from `.agents/skills/`. Do not pin `gitRef` in settings unless the user explicitly asks; unpinned entries track current skills from official .NET and Aspire plugin sources.

| Source | In this repo |
| --- | --- |
| Project skills | [`.agents/skills/`](.agents/skills/) (authored in git) |
| .NET plugin bundles | `dotnet`, `dotnet-blazor`, `dotnet-test`, `dotnet-data`, `dotnet-nuget` |
| Aspire workflow bundle | `aspire-skills/aspire` |
| Spec Kit | `.cursor/skills/speckit-*` under [`.cursor/skills/`](.cursor/skills/) |
| `dotnet-inspect` companion | Vendored [`.agents/skills/dotnet-inspect/`](.agents/skills/dotnet-inspect/) ([richlander/dotnet-inspect](https://github.com/richlander/dotnet-inspect)); separate from the Microsoft plugin bundles |
| Playwright Agent CLI skill | `~/.agents/skills/playwright-cli/` (installed by `.devcontainer/install-playwright-agent-cli.sh`; Microsoft-maintained) |
| Blazor Blueprint MCP | `blazorblueprint` namespace via [`.cursor/mcp.json`](.cursor/mcp.json) (`@blazorblueprint/mcp`) |

### MCP servers

[`.cursor/mcp.json`](.cursor/mcp.json) wires Cursor agents to the official Blazor Blueprint MCP. Inspect available tools in the `blazorblueprint` namespace before calling them. Do not guess `Bb*` APIs or fetch ad hoc LLM docs from the web when these tools apply.

| Namespace | Use when |
| --- | --- |
| `blazorblueprint` | BlazorBlueprint UI: **Tier 2 styled components by default** ([adr/adr-0001-blazor-blueprint-tier-2-components.md](adr/adr-0001-blazor-blueprint-tier-2-components.md)); host setup; patterns; icons; page blueprints; primitives only per ADR exceptions |

Typical workflow: `get_setup` (once per app), then `search_components` / `get_component` for feature UI. Also: `get_patterns`, `list_blueprints`, `get_blueprint`, `list_icon_libraries`, `validate_icon`, `get_version`. Use `get_primitive` only for ADR-0001 infrastructure or when no styled component exists after search.

### Project skills

| Skill | Use when |
| --- | --- |
| `create-architectural-decision-record` | Creating or major-updating an ADR |
| `project-documentation` | Diátaxis and project-aware docs (README, `docs/`, placement) |
| `code-review` | PR or branch review before merge (see `.cursor/commands/loop-code-review.md`) |
| `implementation-guardrails` | Non-trivial implementation, refactors, analyzer/build fixes, EF migrations, new abstractions - root-cause and proportionality discipline |
| `dotnet-inspect` | Evidence-first .NET package and API investigation |
| `interactive-app-verification` | Verify the running Blazor app with `playwright-cli` after UI or behaviour changes (read `playwright-cli` skill for commands) |
| `exploratory-testing` | Persona-driven exploratory UI testing with `playwright-cli`; report findings unless the user asks to fix (read `playwright-cli` for commands) |

### Precedence (repository guidance wins)

| Topic | Use first | Plugin skill only when |
| --- | --- | --- |
| Implementation / architecture | `implementation-guardrails` + ADRs | `csharp-refactoring`, `msbuild` for mechanical or build-specific work |
| Unclear which .NET specialist owns the work | `implementation-guardrails` for implementation; then `csharp-expert` (`dotnet` plugin) to pick the narrowest specialist | Invoke the specialist `csharp-expert` selects; skip `csharp-expert` when the request already names the target skill |
| Pre-merge review | `code-review` | - |
| Tests | `CONVENTIONS.md`, `.cursor/rules/testing.mdc` | `run-tests`, `platform-detection`, `code-testing`, `test-gap-analysis`, `testability-obstacle`, `assertion-quality`, `find-untested-sources`, `test-anti-patterns`; not `writing-mstest-tests` |
| Blazor UI | [ADR-0001](adr/adr-0001-blazor-blueprint-tier-2-components.md) Tier 2 components + `blazorblueprint` MCP (see above) | Plugin skills per [blazor.mdc](.cursor/rules/blazor.mdc); optional browser checks via `interactive-app-verification` + `playwright-cli`; persona exploratory sessions via `exploratory-testing` + `playwright-cli`; not `use-igniteui-blazor`, `create-blazor-project`, or `create-datadriven-aspnetcore` |
| NuGet / CPM | Explicit user approval in this file | `convert-to-cpm` when maintaining `Directory.Packages.props` |
| EF Core | ADRs + conventions | `optimizing-ef-core-queries` |
| Aspire / AppHost | `aspire` plugin router + `dotnet-inspect` | - |

### Curated plugin routing

| Skill or bundle | Use when |
| --- | --- |
| `csharp-expert` | Unclear which dotnet plugin skill owns the task; do not use when a narrower skill is already named |
| `run-tests` | Choosing correct `dotnet test` / MTP flags for this solution |
| `platform-detection` | Uncertain test platform before running or filtering |
| `code-testing` | Writing or repairing xUnit tests (respect repo assert and mock rules) |
| `test-gap-analysis` | Checking whether tests would catch a production change |
| `csharp-refactoring` | Behaviour-preserving refactors (pair with `dotnet-breaking-changes` if public API) |
| `msbuild` | Build failures, targets, binlogs (not routine feature work) |
| `convert-to-cpm` | Central package management changes |
| `optimizing-ef-core-queries` | EF performance review |
| `aspire`, `aspire-init`, `aspireify`, `aspire-orchestration`, `aspire-monitoring`, `aspire-deployment`, `aspire-project-v2-migration`, `aspire-terminals` | AppHost wiring, CLI lifecycle, logs, deploy, terminals |

## Aspire and dependencies

When a distributed app is modelled in a .NET Aspire AppHost, consume every integrated resource through the DI registrations and client types from the matching Aspire integration package. Do **not** construct connections from guessed or hard-coded connection strings when AppHost already models that resource.

Do not unit-test Aspire AppHost resource modelling or orchestration.

## Interactive verification

Agents may use **Playwright Agent CLI** (`playwright-cli`) to inspect the running web app during implementation. Follow [`.agents/skills/interactive-app-verification/SKILL.md`](.agents/skills/interactive-app-verification/SKILL.md) and the official `playwright-cli` skill installed under `~/.agents/skills/`.

- Prefer checking the live app over assuming UI changes work.
- Use headless Chromium, screenshots, and accessibility snapshots where appropriate.
- Report what was verified before human acceptance testing.

For **persona-driven exploratory testing** (simulated user, objective in the browser, no source-first pass, report-only unless the user asks to fix), follow [`.agents/skills/exploratory-testing/SKILL.md`](.agents/skills/exploratory-testing/SKILL.md) instead of mapping a quickstart or fixing code by default.

Do **not** introduce Playwright Test projects, maintained E2E spec suites, or Playwright in CI unless a human explicitly instructs that work. Existing `dotnet build` and `dotnet test` gates remain unchanged.

### Central package management

Do not add or remove NuGet packages unless the user has explicitly instructed that work. When implementation **does** introduce packages, or when you are explicitly maintaining central versions:

- Add package versions only in `Directory.Packages.props`.
- Pin each newly introduced package at the **latest stable version** available when it is added.
- Before finishing dependency-related work, run `dotnet package list --outdated`, upgrade where appropriate, then run the full test suite after version changes.

## Spec Kit

Spec Kit is initialised in this repository (`.specify/`, `.cursor/skills/speckit-*`, `specs/`). Do not edit `.specify/` templates or Spec Kit skill sources unless the user explicitly asks.

Typical flow:

```text
/speckit-constitution → /speckit-specify → /speckit-plan → /speckit-tasks
  → (optional) do-analyse-after-tasks → do-implement → (optional) do-converge-after-implement
  → (optional) loop-code-review
```

| Cursor command | Role |
| --- | --- |
| [do-analyse-after-tasks.md](.cursor/commands/do-analyse-after-tasks.md) | Optional pre-implementation audit of spec/plan/tasks |
| [do-implement.md](.cursor/commands/do-implement.md) | Implement `tasks.md` with branch, build/test, and PR conventions |
| [do-converge-after-implement.md](.cursor/commands/do-converge-after-implement.md) | Optional post-implement gap pass |
| [loop-code-review.md](.cursor/commands/loop-code-review.md) | Looped merge-readiness review |

## Task Routing

- **Code** (`src/`, `tests/`): `CONVENTIONS.md` and path-scoped rules in `.cursor/rules/`.
- **New product work:** Spec Kit under `specs/`; product code still follows `CONVENTIONS.md` and `implementation-guardrails`.
- **Documentation** (`**/*.md` except `adr/`): `project-documentation` skill.
- **ADRs** (`adr/*.md`): ADR skill only.
- **Feature specs** (`specs/**`): Spec Kit skills and constitution when present.

## Not allowed without explicit instruction

- Add or remove NuGet packages (except updating central versions in `Directory.Packages.props` when the user explicitly asks you to maintain dependencies).
- Modify CI/CD behaviour.
- Commit secrets or API keys.
- Add Playwright Test suites, `playwright.config.ts`, or Playwright-based CI jobs.

## Pull request workflow

Follow [plan/PULL_REQUEST_POLICY.md](plan/PULL_REQUEST_POLICY.md) and [`.github/PULL_REQUEST_TEMPLATE.md`](.github/PULL_REQUEST_TEMPLATE.md).

Before opening a PR (when the solution contains projects):

```bash
bash scripts/verify-no-em-dash.sh
dotnet format Octopus.TariffAnalyser.slnx --verify-no-changes
dotnet build Octopus.TariffAnalyser.slnx -c Release -warnaserror
dotnet test Octopus.TariffAnalyser.slnx -c Release --no-build
```

Documentation-only changes still run `bash scripts/verify-no-em-dash.sh`. Build, format, and test commands apply once `src/` and `tests/` projects are referenced from the solution (see [README.md](README.md)).

Title shape: `[Type] Imperative summary (#NNN)` with labels from [plan/LABEL_STRATEGY.md](plan/LABEL_STRATEGY.md).

All agent-authored pull requests require human review before merge.