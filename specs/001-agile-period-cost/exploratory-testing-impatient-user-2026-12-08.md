# Exploratory testing report

Playwright session against live Aspire (**web** at `http://localhost:5187`). Persona: `impatient-user`. Account under test: **152 Sycamore Court** (A-644208D8). Compared informally to [spec.md](./spec.md) User Stories 1–2 and FR-003/FR-003a/FR-020/FR-023.

## Evidence artefacts

| Artefact | Path |
| --- | --- |
| Stuck loading (no period total after account select) | [exploratory-testing-impatient-user-2026-12-08-stuck-loading.png](./exploratory-testing-impatient-user-2026-12-08-stuck-loading.png) |

Playwright also wrote snapshots and logs under **`.playwright-cli/`** at the repository root. That folder is [gitignored](../../.gitignore) and is often hidden in the IDE file tree, so the PNG above is the durable copy for this report.

## Session

| Field | Value |
| --- | --- |
| Persona | `impatient-user` |
| Identity context | Busy household Octopus customer who wants last month's Agile import cost for **152 Sycamore Court**; no patience for extra steps or endless waits |
| Objective | Answer spec User Story 1: for this import meter and a chosen period, see VAT-inclusive period total, energy and standing charge, included kWh, average unit rate, and default daily energy cost chart (via **Last month** or similar) |
| Application URL | `http://localhost:5187` (Aspire resource **web**, via `sv run aspire start`) |
| Objective achieved? | **No** |
| Fixes requested? | **No** (report only) |
| Date (UTC) | 2026-12-08 |

## Route taken

Land on **Agile period cost** → skim headline (VAT mentioned) → open **Account** → choose **152 SYCAMORE COURT… (A-644208D8)** → meter and period area appear while **Working out what Agile cost for this period…** runs without tapping a preset → wait (90+ s across attempts) → reload twice and repeat account selection → still no totals, no **Try again**, presets stay disabled.

**~6 clicks** (account open/select ×2 after reloads), **2 reloads**, **no successful cost result**.

## Findings

| Classification | Dimension | Evidence | Practical impact | Suggested improvement |
| --- | --- | --- | --- | --- |
| **Defect** | Confidence | After account select, spinner **Working out what Agile cost for this period…** persisted **>60 s** with no total, no **Try again**, no "took too long" copy (polled at 15–60 s). See [stuck-loading screenshot](./exploratory-testing-impatient-user-2026-12-08-stuck-loading.png) | Impatient user hits a dead end; spec FR-022/FR-023/SC-006 require **30 s** cap + retryable failure | Enforce 30 s timeout and surface **Try again** for period cost |
| **Defect** | Efficiency | Cost prep started **immediately** after choosing the account, before **Last month** / **Last 7 days** (intended shortcut) | Violates FR-003/FR-003a and [quickstart.md](./quickstart.md) ("no cost until preset or date-picker close"); likely triggers a long default span and blocks presets | Do not auto-run period cost on account/meter load; wait for preset or valid date-picker close |
| **Defect** | Consistency | **Use default period** button present (disabled during load) | Spec explicitly forbids this control (FR-003, quickstart) | Remove **Use default period**; use presets + date picker only |
| **Defect** | Clarity | Closed **Meter** combobox shows **`1610019015338`** only; everyday label appears only in summary lines below | FR-020: closed control must show everyday label (e.g. **Electricity import · {address}**), not meter id alone | Bind closed meter display to the same label as the open list |
| **Defect** | Error recovery | While cost was "in progress", **Last 7 days**, **Last month**, and **Choose UK dates** were all **disabled** | FR-003a/FR-023: presets and date controls should stay usable during period cost (cancel in-flight and start new range) | Keep presets/date enabled during cost load |
| **Usability issue** | Discoverability | Account open list shows **address + account number**; closed account shows full line after pick | Meets FR-019; easy to pick Sycamore | None required for account picker |
| **Usability issue** | Clarity | Extra summary lines repeat account and **Electricity import · 152 SYCAMORE…** when two accounts exist | Acceptable under FR-018 for multi-account, but slightly noisy for an impatient skim | Optional: rely on selectors unless multiple eligible meters |
| **Observation** | Efficiency | On hard reload, main content briefly shows only the H1/subtitle before **Choose account** appears; no obvious skeleton in snapshots | May miss FR-023 skeleton expectation on fast loads | Confirm skeleton UX on slow network |

## Points of confusion and friction

- Picked the right home from the list, then the UI **started costing on its own** instead of offering a quick **Last month** tap first.
- **Meter** closed state shows a long numeric id; had to read the block below to confirm electricity import at Sycamore.
- **All period shortcuts disabled** during a wait that never finished, with **no escape** (no timeout message, no **Try again**, no shorter preset).
- Reload and re-select the same account reproduced the same stuck loading behaviour.

## Defects

1. **Period cost never completes for 152 Sycamore Court** (observed >60 s): endless in-progress state; blocks entire User Story 1.
2. **No 30 second timeout** with retryable failure (FR-022, FR-023, SC-006).
3. **Auto-start period cost** on account selection without preset/date close (FR-003, FR-003a).
4. **Use default period** control present (forbidden by spec).
5. **Meter closed label** is meter id only (FR-020).
6. **Period presets and date picker disabled** during cost preparation (FR-003a, FR-023).

**Reproduce (primary):** Open `http://localhost:5187` → **Account** → **152 SYCAMORE COURT…** → observe automatic "Working out…" and disabled presets; wait >30 s.

## Suggested improvements

- Make **Last month** (or **Last 7 days**) the obvious next step after meter select: dates prefilled, **no** spin until a preset is pressed.
- If default-span cost is slow, show **start/end dates** in period controls during load (spec requires visibility during in-flight cost).
- On first paint, show **account/meter skeletons** until the list is ready (quickstart FR-023 checklist).

## Spec alignment (R1 `spec.md`)

| Area | Result |
| --- | --- |
| User Story 1 (period total, chart, VAT wording) | **Not verified** – no result rendered |
| User Story 2 (Sycamore account/meter identification) | **Partial** – address in account list and import label in summary; **meter closed control fails FR-020** |
| FR-003 / FR-003a (explicit cost request, presets) | **Fail** – auto cost; **Use default period**; presets disabled in flight |
| FR-023 / SC-006 (loading, 30 s cap) | **Fail** – indefinite spinner, no timeout UX |
| FR-018 summary block | **OK** for multi-account context (summary shown) |

## Verification (2026-12-13)

Playwright regression against Aspire **web** at `http://localhost:5187` after FR-020 meter label, period prefill guard, and coordinator tests.

| Check | Result |
| --- | --- |
| After account select (152 Sycamore), no **Working out…** before preset | Pass |
| No **Use default period** control | Pass |
| Closed meter shows **Electricity import · …address…** (not MPAN alone) | Pass |
| Period presets enabled while idle | Pass |
| **Last month** completes with period total and VAT disclaimer | Pass (£74.98 for Nov 2026 in session) |

30 second wall-clock timeout not exercised in this run (API completed within ~35s including wait buffer). Coordinator unit tests (`FastPreparationTimeout`) cover timeout mapping.

## Limitations of this session

- Persona behaviour was simulated; frustration is inferred only where the UI forced it (stuck load, disabled shortcuts).
- Penny accuracy, chart, gap sections, and FR-013/FR-011 cases were **not** reachable in the browser for this account in this run.
- No consumption figures or API keys are included in this report. The screenshot shows loading UI only (account address and meter id may appear; treat the PNG like any local test artefact before sharing externally).