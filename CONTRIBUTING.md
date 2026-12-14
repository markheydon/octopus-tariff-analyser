# Contributing

**Octopus Tariff Analyser** is a .NET application for retrospective Octopus Agile electricity cost analysis and comparisons. It began from [csharp-oss-template-full](https://github.com/markheydon/csharp-oss-template-full) (Aspire, Spec Kit, xUnit v3).

Read [GOALS.md](GOALS.md), [SCOPE.md](SCOPE.md), [CONVENTIONS.md](CONVENTIONS.md), and [VERSIONING.md](VERSIONING.md). Product-facing calculation rules: [docs/explanation/calculation-defaults.md](docs/explanation/calculation-defaults.md).

## Development

Projects are listed in [Octopus.TariffAnalyser.slnx](Octopus.TariffAnalyser.slnx). Solution layout and feature boundaries: [docs/explanation/application-structure.md](docs/explanation/application-structure.md). Running the AppHost and web UI: [docs/how-to/run-locally.md](docs/how-to/run-locally.md).

Before opening a pull request that touches code or tests, run:

```bash
bash scripts/verify-no-em-dash.sh
dotnet format Octopus.TariffAnalyser.slnx --verify-no-changes
dotnet build Octopus.TariffAnalyser.slnx -c Release -warnaserror
dotnet test Octopus.TariffAnalyser.slnx -c Release --no-build
```

Documentation-only or planning changes should still run `bash scripts/verify-no-em-dash.sh` to guard against em dashes in product-scope markdown.

## Pull requests

Follow [plan/PULL_REQUEST_POLICY.md](plan/PULL_REQUEST_POLICY.md) and [plan/LABEL_STRATEGY.md](plan/LABEL_STRATEGY.md).

By participating, you agree to [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).
