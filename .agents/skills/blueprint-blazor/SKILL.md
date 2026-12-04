---
name: blueprint-blazor
description: >-
  Implements and reviews Blazor UI with BlazorBlueprint (Bb* components, primitives,
  themes, overlays). Use when adding a Blazor front end, wiring BlazorBlueprint setup,
  composing forms, dialogs, or data UI, or when the user mentions BlazorBlueprint,
  Blueprint UI, or BbButton and BbDialog-style components.
compatibility: >-
  Requires a .NET 10+ Blazor Web App in this repository, network access to
  blazorblueprintui.com, and curl or WebFetch to load official LLM docs.
metadata:
  version: "1.0.0"
---

# BlazorBlueprint in this repository

BlazorBlueprint v4 is a two-layer library (Primitives plus styled Components) for .NET 10+ Blazor (Server, WASM, Auto). Official agent docs: `https://blazorblueprintui.com/llms/`.

Follow `AGENTS.md`, `CONVENTIONS.md`, and `implementation-guardrails`. UK English in user-facing strings. Do not add NuGet packages without explicit user instruction.

For general Blazor structure without BlazorBlueprint APIs, the `author-component` plugin skill may help; for `Bb*` components, this skill and the LLM docs take precedence.

## Instructions

### 1. Load documentation before coding

Fetch text from the LLM corpus (curl or WebFetch). Read the smallest set that answers the task; do not guess APIs.

| Order | URL | When |
| --- | --- | --- |
| 1 | `https://blazorblueprintui.com/llms/index.txt` | Discover component or blueprint file paths |
| 2 | `https://blazorblueprintui.com/llms/setup.txt` | First-time host wiring, CSS and JS, render modes |
| 3 | `https://blazorblueprintui.com/llms/patterns.txt` | Binding, forms, overlays, `Class`, `AsChild` |
| 4 | `https://blazorblueprintui.com/llms/components/{slug}.txt` | A specific styled component (e.g. `button.txt`) |
| 5 | `https://blazorblueprintui.com/llms/primitives/{slug}.txt` | Headless primitive only |
| 6 | `https://blazorblueprintui.com/llms/services.txt` | ToastService, DialogService, ThemeService, portals |
| 7 | `https://blazorblueprintui.com/llms/blueprints/{slug}.txt` | Full page patterns (dashboard, sidebar, forms) |
| 8 | `https://blazorblueprintui.com/llms/migration-v3-to-v4.txt` | Upgrading an existing v3 app |

Component slugs match the doc filename (e.g. `BbDateRangePicker` → `components/date-range-picker.txt`).

```bash
curl -sS "https://blazorblueprintui.com/llms/components/dialog.txt"
```

When the slug is unknown or the index may have changed, fetch `index.txt` first. For a full path catalogue, read [references/llms-catalog.md](references/llms-catalog.md).

### 2. Host setup

When introducing BlazorBlueprint to a new app in this repo, read [references/host-setup.md](references/host-setup.md) and verify against `setup.txt`.

Progress:

- [ ] Packages approved and pinned (Components plus matching Primitives v4)
- [ ] `AddBlazorBlueprintComponents()` in Program.cs
- [ ] Stylesheet, themes.css, and blocking `theme-init.js` in App.razor or index.html
- [ ] Namespace imports in `_Imports.razor`
- [ ] `BbToastProvider`, `BbDialogProvider`, and `BbPortalHost` in layout (interactive scope)
- [ ] Interactive render mode on routed UI and portal chrome

### 3. Implement

1. Fetch matching `components/*.txt` (and `primitives/*.txt` for headless customisation).
2. Optionally fetch `blueprints/*.txt` and trim to scope.
3. Implement `.razor` using examples from the fetched doc where possible.
4. Run `dotnet build` and tests per `AGENTS.md` when code exists.

## Gotchas

**Tailwind `bb:` prefix**

- Library utilities in CSS are prefixed `bb:`; consumer `Class="p-6"` stays unprefixed and merges via `ClassNames.cn`.
- Do not `@source` BlazorBlueprint from your Tailwind input.
- Without a consumer Tailwind build, prefer adding a Tailwind build; `bb:flex`-style classes from the library sheet are a limited stopgap.

**Forms**

- `@bind-Value` supplies `Value`, `ValueChanged`, and `ValueExpression`; do not set `ValueExpression` again.
- Text inputs use custom `Value`/`ValueChanged`, not `InputBase`.

**Overlays**

- Default overlays use `BbPortalHost`. `BbDialog` may use `RenderingStrategy="OverlayRenderingStrategy.Native"` but keep `BbPortalHost` for fallback browsers.

**AsChild**

- Many triggers default `AsChild="true"` in Components; the child must consume trigger context (e.g. `BbButton`). Plain icons need `AsChild="false"`. `BbTooltipTrigger` defaults `AsChild="false"`; set `true` when wrapping `BbButton`.

**Testing and CSS hooks**

- Prefer `data-slot`, `data-state`, and documented attributes; do not rely on internal `bb:` utility class names.

## References

- [references/llms-catalog.md](references/llms-catalog.md) - doc path catalogue
- [references/host-setup.md](references/host-setup.md) - repository host checklist
- Human docs: https://blazorblueprintui.com/