---
name: interactive-app-verification
description: >-
  Verify the running Blazor web app in a browser during development using
  Playwright Agent CLI. Use after dotnet build/test for UI or behaviour changes,
  when the user asks to verify in the browser, or before claiming a UI fix is
  complete. Not for library-only work, Playwright Test suites, or CI. Read
  ~/.agents/skills/playwright-cli/SKILL.md for CLI commands.
---

# Interactive app verification

Use **`playwright-cli`** for agent-driven checks against the **running** application. This complements xUnit tests; it does not replace human acceptance testing in feature quickstarts.

## Hard rules

- Do **not** add Playwright Test projects, spec files, `playwright.config.ts`, or CI jobs unless a human explicitly asks.
- Prefer **headless** Chromium in the Dev Container. Use `--headed` only when a graphical environment is configured.
- Do **not** commit screenshots that show API keys, account identifiers, or customer consumption data.
- Do **not** paste Octopus API keys into chat. Start the app with Solo Dev Vault when live Octopus access is needed.

## When to use

| Use | Skip |
| --- | --- |
| Blazor UI, loading states, navigation, or theme behaviour changed | Core library or test-only changes |
| User asked to verify in the browser | No runnable web host in scope |
| After `dotnet build` / `dotnet test` pass for the touched area | Assuming UI works without checking the app |

For **persona-driven exploratory testing** (simulated user, attempt a goal without reading source first, report-only unless the user asks to fix), use [exploratory-testing](../exploratory-testing/SKILL.md) instead. You may still reuse this skill's app startup and URL resolution steps when starting the host.

## Prerequisites

- Dev Container includes Playwright Agent CLI (see `.devcontainer/install-playwright-agent-cli.sh`).
- Read **[playwright-cli](~/.agents/skills/playwright-cli/SKILL.md)** for command syntax, snapshots, and screenshots.
- For live Octopus data: Azure CLI login and `sv run` per [specs/001-agile-period-cost/quickstart.md](../../../specs/001-agile-period-cost/quickstart.md).

## Workflow

1. **Build and test** per `AGENTS.md` for the code you changed.
2. **Start the app** (background if needed):

   ```bash
   sv run aspire start
   ```

   Or:

   ```bash
   sv run dotnet run --project src/Octopus.TariffAnalyser.AppHost
   ```

3. **Resolve the web URL** from Aspire dashboard or CLI output for resource **`web`**. Do **not** assume `http://localhost:5187` from `launchSettings.json` when Aspire assigns dynamic ports.
4. **Target the web frontend**, not the Aspire dashboard, unless you are debugging orchestration.
5. **Open and inspect**:

   ```bash
   playwright-cli open "<webUrl>"
   ```

   Use snapshot, screenshot, and console or network investigation commands from the official `playwright-cli` skill.
6. **Map checks** to the active feature quickstart when available (for R1: theme, loading, presets in `specs/001-agile-period-cost/quickstart.md`).
7. **Fix and recheck** any defects you find. Summarise in the PR or completion report what you actually verified.

## Authentication

R1 has no application login. Octopus access is server-side via the Aspire secret parameter `octopus-energy-api-key`. No browser session setup is required for normal UI verification.

## Reporting

State explicitly:

- Whether the app was running via Aspire and which URL was used.
- Which flows or quickstart bullets were exercised.
- Any browser errors, failed requests, or unexpected UI behaviour found and fixed.

Human review remains the final acceptance step.