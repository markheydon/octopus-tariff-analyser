---
title: "ADR-0001: Blazor Blueprint Tier 2 (styled Components)"
status: "Accepted"
date: "2026-12-08"
authors: "Project maintainers"
tags: ["architecture", "ui", "blazor"]
supersedes: ""
superseded_by: ""
---

# ADR-0001: Blazor Blueprint Tier 2 (styled Components)

**Status:** Accepted

## Context

The application UI uses [Blazor Blueprint](https://blazorblueprintui.com/docs/introduction), which exposes two tiers: **Tier 1 Primitives** (headless, unstyled behaviour and accessibility) and **Tier 2 Components** (styled building blocks on top of primitives, shadcn/ui aesthetic via Tailwind CSS).

Central package management pins `BlazorBlueprint.Components` in [Directory.Packages.props](../Directory.Packages.props). That package brings primitives in for registration and infrastructure; it does not make primitives-first UI the right default for this product.

Octopus Tariff Analyser is a focused retrospective analysis tool. The UI should ship quickly with consistent, accessible defaults rather than a bespoke design system. Agents and contributors need a binding rule so Razor work does not drift toward headless primitives or duplicate styling when styled components already exist.

## Decision

**Build feature UI from Blazor Blueprint Tier 2 styled `Bb*` components** in the `BlazorBlueprint.Components` layer.

Rationale aligns with the library's guidance for Tier 2 ([introduction](https://blazorblueprintui.com/docs/introduction)):

- We want to get up and running quickly.
- We accept the shadcn/ui design aesthetic for this product.
- We need production-ready components with minimal bespoke styling setup.

**Default workflow for any UI need:** use the `blazorblueprint` MCP (`search_components`, then `get_component`) before inventing markup or parameters. Prefer [page blueprints](https://blazorblueprintui.com/docs/introduction) (`list_blueprints`, `get_blueprint`) for common layouts before assembling screens from lower-level APIs.

**Allowed use of primitives (Tier 1) and the `BlazorBlueprint.Primitives` namespace:**

- Required layout and infrastructure documented by Blazor Blueprint setup (for example `BbPortalHost` for portal-based overlays, and any required providers), even when those types live under `BlazorBlueprint.Primitives`.
- Feature UI **only after** MCP search confirms there is no suitable styled component; then use `get_primitive` and document why in the PR or slice notes.

**Out of scope without superseding this ADR:**

- Adding `BlazorBlueprint.Primitives` as the sole UI package (Components-only removal).
- Implementing screens from headless primitive composition when a Tier 2 styled component covers the use case.
- Using `get_patterns` or `get_primitive` as the first step when `search_components` would surface a styled alternative.

Dependency injection and host setup use `AddBlazorBlueprintComponents()` (or equivalent documented in MCP `get_setup`), not a primitives-only registration path.

## Consequences

### Positive

- **POS-001**: Faster delivery and less custom CSS for each slice.
- **POS-002**: Consistent look and behaviour across pages; easier review for accessibility defaults baked into styled components.
- **POS-003**: Agents follow one obvious path (MCP component search) instead of debating primitives versus components per task.

### Negative

- **NEG-001**: Less freedom to diverge visually from shadcn/ui defaults; heavy branding would require ADR revision or explicit design work.
- **NEG-002**: Rare gaps where only a primitive exists may need a short exception path and extra scrutiny.
- **NEG-003**: Contributors must learn the two-tier model and this ADR's exceptions (portal host, and similar).

## Alternatives Considered

### Tier 1 primitives-first (custom design system)

- **ALT-001**: **Description**: Build all UI from headless primitives with project-owned styles.
- **ALT-002**: **Rejection Reason**: Contradicts product goals for speed and consistent defaults; duplicates work Blazor Blueprint Tier 2 already provides.

### Third-party Blazor UI libraries (Ignite UI, scaffold-only stacks)

- **ALT-003**: **Description**: Adopt a different component library or greenfield Blazor templates.
- **ALT-004**: **Rejection Reason**: Repository already standardises on Blazor Blueprint, MCP-backed APIs, and [blazor.mdc](../.cursor/rules/blazor.mdc) exclusions for Ignite and generic scaffold skills.

## Implementation Notes

- **IMP-003**: Stack summary and package version: [plan/tech-stack.md](../plan/tech-stack.md). Coding pointer: [CONVENTIONS.md](../CONVENTIONS.md) (Blazor UI). Agent rules: [AGENTS.md](../AGENTS.md) and [blazor.mdc](../.cursor/rules/blazor.mdc).
- **IMP-004**: Do not add or remove NuGet packages to switch tiers without human instruction and a successor ADR.
- **IMP-005**: Success: new Razor features use styled `Bb*` components; PRs that introduce primitive-only feature UI without MCP evidence of no styled alternative should be challenged in review.

## References

- **REF-001**: [Blazor Blueprint introduction (two-tier architecture)](https://blazorblueprintui.com/docs/introduction)
- **REF-002**: [plan/tech-stack.md](../plan/tech-stack.md)
- **REF-003**: [CONVENTIONS.md](../CONVENTIONS.md), [AGENTS.md](../AGENTS.md), [.cursor/rules/blazor.mdc](../.cursor/rules/blazor.mdc)