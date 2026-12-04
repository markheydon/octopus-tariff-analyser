# BlazorBlueprint LLM documentation paths

Canonical index: `https://blazorblueprintui.com/llms/index.txt` (refresh when adding unfamiliar components).

Base URL: `https://blazorblueprintui.com/llms/`

## General

| File | Topic |
| --- | --- |
| setup.txt | Installation, CSS/JS, render modes, PortalHost |
| patterns.txt | Binding, controlled state, forms, overlays, Class, AsChild |
| services.txt | DI services (portal, focus, toast, dialog, theme) |
| localization.txt | IBbLocalizer |
| icons.txt | Icon packages |
| migration-v3-to-v4.txt | v3 → v4 breaking changes |
| blueprints.txt | Blueprint overview |

## Blueprints (`blueprints/`)

signup, login, sidebar, apps, dashboard, forms, marketing, navigation, data, ecommerce (each `.txt` under `blueprints/`).

## Primitives (`primitives/`)

accordion, alert-dialog, barcode, checkbox, collapsible, context-menu, dashboard-grid, data-grid, dialog, direction, dropdown-menu, filtering, floating-portal, gantt, hover-card, label, menu, menubar, navigation-menu, pivot, popover, progress, qr-code, radio-group, scroll-area, select, separator, sheet, signature-pad, slider, sortable, swipe-area, switch, table, tabs, toggle, tooltip, tree-view.

## Styled components (`components/`)

Use kebab-case filenames matching the component name without the `Bb` prefix, for example:

- `BbButton` → `components/button.txt`
- `BbDataTable` → `components/data-table.txt`
- `BbFormFieldDatePicker` → `components/form-field-date-picker.txt`

The index lists every file; v4.1 additions include barcode, qr-code, list-box, pick-list, signature, pivot-data-grid, gantt, map-chart.