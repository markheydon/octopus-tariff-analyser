---
name: exploratory-testing
description: >-
  Run persona-driven exploratory testing in the browser with Playwright Agent CLI.
  Use when the user names a testing persona, exploratory testing, simulated user
  goals, usability exploration, or asks to attempt a task without reading source
  first. Reports findings only unless the user also asks to fix issues. Not for
  Playwright Test, CI E2E, or developer quickstart verification (use
  interactive-app-verification).
compatibility: >-
  Requires Playwright Agent CLI (playwright-cli) and a running web app; start the
  host via Aspire or dotnet per the project harness (see interactive-app-verification).
allowed-tools: Bash(playwright-cli:*) Bash(npx playwright:*) Bash(sv:*)
metadata:
  version: "1.0"
  author: octopus-tariff-analyser
---

# Exploratory testing

Simulate an end user with a **persona** and **objective**. Use **`playwright-cli`** to explore the running application from that perspective. **Report** what you observe; do not treat the developer's intended path as the user's path.

Read **[playwright-cli](~/.agents/skills/playwright-cli/SKILL.md)** for CLI syntax, snapshots, and screenshots.

## Hard rules

- Do **not** add Playwright Test projects, spec files, `playwright.config.ts`, or CI jobs unless a human explicitly asks.
- Prefer **headless** Chromium. Use `--headed` only when a graphical environment is configured.
- Do **not** commit screenshots that show API keys, account identifiers, or customer consumption data.
- Do **not** paste Octopus API keys into chat.
- **Browser-only exploratory phase:** Do not read or search `src/`, `specs/`, `docs/`, or quickstarts before the UI attempt ends, unless the user explicitly allows a follow-up "cheat check" against implementation.
- Do not use BlazorBlueprint MCP or implementation knowledge to navigate unless the persona would reasonably know it.
- **Do not modify application code** unless the user explicitly asks for fixes in the same request.
- Base findings on snapshots, interactions, console or network signals, and screenshots. Do not invent frustration or fail tasks artificially to satisfy the persona.

## When to use

| Use | Use instead |
| --- | --- |
| Persona-driven task attempt, usability exploration, simulated user goals | [interactive-app-verification](../interactive-app-verification/SKILL.md) for post-change developer verification |
| Report-only session unless user asks to fix | Playwright Test or CI E2E (not allowed without explicit instruction) |

## Persona index

Default persona when unspecified: **`impatient-user`**. For Octopus Tariff Analyser, prompts often add a busy, technically competent household customer who knows what they want but will not tolerate unnecessary steps (see [GOALS.md](../../../GOALS.md)).

| Persona id | Behaviour | What it tends to expose |
| --- | --- | --- |
| `impatient-user` | Wants the task done immediately; skips instructions; shortest apparent route | Poor navigation, unnecessary steps, confusing workflows |
| `first-time-user` | Never seen the app; no product terminology assumed | Discoverability, onboarding, unclear labels |
| `distracted-user` | Changes direction, forgets context, abandons forms | Lost state, poor recovery, unsaved changes |
| `power-user` | Works quickly; keyboard-first; expects efficiency | Slow workflows, excessive clicking, poor keyboard support |
| `error-prone-user` | Wrong input and mis-clicks; makes mistakes | Validation gaps, unhelpful errors, poor recovery |

After choosing a persona, **read only** [references/personas/{id}.md](references/personas/impatient-user.md) (replace `{id}` with the persona id).

## Workflow

Progress:

- [ ] Resolve persona (default `impatient-user`), user identity context, objective, and whether fixes are allowed.
- [ ] Read the matching file under [references/personas/](references/personas/impatient-user.md).
- [ ] Start the app using [interactive-app-verification](../interactive-app-verification/SKILL.md) steps 2-4 only (start host, resolve **`web`** URL, target the web frontend). Do **not** map checks to a quickstart during the exploratory pass.
- [ ] `playwright-cli open "<webUrl>"` and attempt the objective per the persona.
- [ ] Read [references/usability-rubric.md](references/usability-rubric.md) when classifying findings.
- [ ] Read [assets/reporting-template.md](assets/reporting-template.md) and produce the report.

Store screenshots under `.playwright-cli/` (gitignored). Capture screenshots where they support a finding.

## Gotchas

- An AI simulating impatience or confusion is not a real user. Findings are **hypotheses supported by observed behaviour**, not a substitute for human usability testing.
- Do not use your knowledge of how the app is implemented to "cheat" during the initial browser-only pass.
- **interactive-app-verification** expects quickstart mapping and fixing defects; this skill expects **report-first** behaviour unless the user asks otherwise.
- Aspire assigns dynamic ports; do not assume `launchSettings.json` URLs when Aspire is running.

## Examples

User prompt (Octopus Tariff Analyser R1):

```text
Use the exploratory-testing skill with the impatient-user persona. You are a
household customer who wants to see what your import electricity cost on Agile for
last month. You have not used this app before. Use Playwright; do not read source
or specs first. Report success, friction, and improvements. Do not modify code.
```

Distracted-user variant:

```text
Use the distracted-user persona. You are trying to see Agile period cost for a
property. You get interrupted halfway, navigate elsewhere, then return. Test whether
you can resume and get the information. Report only; do not modify code.
```