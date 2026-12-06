# Contract: Aspire resources

Design contract for the AppHost. No resource is created by the plan command. Implementation follows this graph and re-checks the CLI API with `aspire docs api` before editing.

Observed CLI: Aspire `17.0.0`. Parameter shape from `aspire docs get external-parameters`.

## Resource graph

```text
octopus-api-key (secret parameter)
        │
        ▼
      web (Blazor Server project)
```

| Name | Kind | Notes |
| --- | --- | --- |
| `octopus-api-key` | Secret parameter | `AddParameter("octopus-api-key", secret: true)`. Required. Empty string does not satisfy it. Description tells the operator it is the Octopus dashboard API key. |
| `web` | .NET project | `AddDotnetProject` targeting `src/Octopus.TariffAnalyser.Web`. External HTTP endpoint so the dashboard can open the report. |

Not in the graph: database, cache, message bus, Blazor WebAssembly gateway, separate API.

The class library `src/Octopus.TariffAnalyser` is a project reference of `web`. It is not an AppHost resource.

`src/Octopus.TariffAnalyser.ServiceDefaults` is a project reference of `web`. The web host calls `AddServiceDefaults()`. ServiceDefaults is not a second hosted resource.

## Configuration contract

| AppHost | Web process |
| --- | --- |
| Parameter `octopus-api-key` | Environment variable `OCTOPUS_ENERGY_API_KEY` |
| Value from AppHost user secrets, `Parameters__octopus_api_key`, or the dashboard prompt | Bound to `OctopusEnergyClientOptions.ApiKey` |

Local set, without writing the secret into the repo:

```bash
aspire secret set Parameters:octopus-api-key --envvar OCTOPUS_ENERGY_API_KEY \
  --apphost src/Octopus.TariffAnalyser.AppHost --non-interactive
```

`solo-vault.json` already maps `OCTOPUS_ENERGY_API_KEY` to vault secret `octopus-energy-api-key`. That remains the contributor path for obtaining the value. The AppHost secret store is where the running app reads it.

The web project must not contain the key in `appsettings.json` or in source.

## Runtime rules

- The page does not construct an Octopus client from a hand-written base URL or key. It uses the DI client from `AddOctopusEnergyClient`.
- The AppHost does not decide when tariff rates are read. The page reads unit rates and standing charges only when the customer runs the report ([research.md](../research.md) section 11). The date control uses agreement dates from the account payload and does not download the half-hour catalogue.
- Logs and the report must not echo the API key.
- AppHost resource modelling is not unit-tested.

## Out of scope for the graph

Publish and deploy targets. This slice is a local run (`aspire start`). No volume, no persistent resource, so there is nothing for `aspire stop --force` to delete.
