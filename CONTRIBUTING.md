# Contributing

**Octopus Tariff Analyser** is a .NET application for retrospective Octopus Agile electricity cost analysis and comparisons. It began from [csharp-oss-template-full](https://github.com/markheydon/csharp-oss-template-full) (Aspire, Spec Kit, xUnit v3).

Read [GOALS.md](GOALS.md), [SCOPE.md](SCOPE.md), [CONVENTIONS.md](CONVENTIONS.md), and [VERSIONING.md](VERSIONING.md). Product-facing calculation rules: [docs/explanation/calculation-defaults.md](docs/explanation/calculation-defaults.md).

## Development

There are no `.csproj` files under `src/` or `tests/` yet. After application projects are added to [Octopus.TariffAnalyser.slnx](Octopus.TariffAnalyser.slnx), run:

```bash
bash scripts/verify-no-em-dash.sh
dotnet format Octopus.TariffAnalyser.slnx --verify-no-changes
dotnet build Octopus.TariffAnalyser.slnx -c Release -warnaserror
dotnet test Octopus.TariffAnalyser.slnx -c Release --no-build
```

For documentation-only or planning changes today, run `bash scripts/verify-no-em-dash.sh` to guard against em dashes in product-scope markdown.

## Pull requests

Follow [plan/PULL_REQUEST_POLICY.md](plan/PULL_REQUEST_POLICY.md) and [plan/LABEL_STRATEGY.md](plan/LABEL_STRATEGY.md).

By participating, you agree to [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).
