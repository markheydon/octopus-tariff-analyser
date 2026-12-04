# BlazorBlueprint host setup

Use with [setup.txt](https://blazorblueprintui.com/llms/setup.txt) when wiring a new Blazor Web App in this repository.

## Packages

- `BlazorBlueprint.Components` (includes Primitives and Lucide icons transitively).
- Optional icon packs: `BlazorBlueprint.Icons.Heroicons`, `.Feather`, `.FontAwesome`.

Do not add packages without explicit user instruction; pin approved versions in `Directory.Packages.props` and keep Components and Primitives on matching v4 releases.

## Program.cs

```csharp
using BlazorBlueprint.Components;

builder.Services.AddBlazorBlueprintComponents();
// Primitives-only: AddBlazorBlueprintPrimitives() (no Toast/Dialog/Theme services)
```

## App.razor or wwwroot/index.html

Style load order when using custom theme variables:

1. Your `theme.css` (optional), before BlazorBlueprint CSS.
2. Your Tailwind or app CSS if you have a consumer build (any order vs library CSS).
3. `_content/BlazorBlueprint.Components/blazorblueprint.css` (required).
4. `_content/BlazorBlueprint.Components/css/themes.css` (optional presets).
5. Blocking classic script in `<head>` after stylesheets: `_content/BlazorBlueprint.Components/js/theme-init.js` (avoids theme flash).

## _Imports.razor

```razor
@using BlazorBlueprint.Components
@using BlazorBlueprint.Primitives
@using BlazorBlueprint.Primitives.Services
@using BlazorBlueprint.Icons.Lucide.Components
```

## MainLayout.razor

Place at the end of the layout, in the same interactive scope as overlay triggers:

- `BbToastProvider`, `BbDialogProvider` when using ToastService or DialogService.
- `BbPortalHost` (must resolve as a component via `@using BlazorBlueprint.Primitives`, not as literal HTML).

## Interactivity

- Components need `InteractiveServer`, `InteractiveWebAssembly`, or `InteractiveAuto`.
- Per-page static layouts: put `BbPortalHost` and providers in an interactive island (`@rendermode`).
- `BbPortalHost` must share render-mode scope with content that opens overlays (scoped `IPortalService`).