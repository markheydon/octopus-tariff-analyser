# Sync basic template from full

The [basic template](https://github.com/markheydon/csharp-oss-template) is generated from this repository by removing optional stacks. Shared improvements land here first.

## When to sync

Sync basic when you want both templates to ship the same non-stack changes (skills, `CONVENTIONS.md`, CI, Dev Container defaults except Aspire/Spec Kit features, and similar).

## Steps

1. Ensure `main` on **csharp-oss-template-full** is merge-ready (build, test, em-dash check).
2. Create a clean worktree at the full `main` commit:

   ```bash
   git worktree add ../csharp-oss-template-basic-sync main
   ```

3. In that worktree, remove both stacks (order does not matter):

   ```bash
   bash scripts/remove-aspire.sh --yes
   bash scripts/remove-spec-kit.sh --yes
   ```

4. Apply **basic-only** doc edits (see below), then verify:

   ```bash
   bash scripts/verify-no-em-dash.sh
   dotnet format Octopus.TariffAnalyser.slnx --verify-no-changes
   dotnet build Octopus.TariffAnalyser.slnx -c Release -warnaserror
   dotnet test Octopus.TariffAnalyser.slnx -c Release --no-build
   ```

5. Commit on the basic repository and open a PR, or merge via your usual release process. Tag full releases with `template-vYYYY.MM` when you intentionally refresh basic.

## Basic-only documentation

After scripts run, adjust these in the **basic** repo (not in full):

| File | Change |
|------|--------|
| `README.md` | Basic positioning; link to full template for Aspire/Spec Kit |
| `AGENTS.md` | Drop "Optional stack removal" intro that references full-only scripts; keep **Template variants** and optional em-dash removal if you still ship that workflow |
| `TEMPLATE.md` | Drop "Use the scripts on the **full** template"; describe basic Dev Container (`postStartCommand`: `dotnet dev-certs https --trust`) |
| `scripts/` | Delete `remove-aspire.sh`, `remove-spec-kit.sh`, and `scripts/lib/` from basic. Keep `verify-no-em-dash.sh`, `remove-no-em-dash-ci.sh`, and `export-dev-cert-for-windows-host.sh` |

Do not copy `<!-- BEGIN STACK:* -->` markers into basic; they exist only in full.

## CI

The workflow [verify-stack-scripts.yml](../.github/workflows/verify-stack-scripts.yml) on full runs both removal scripts in a worktree and checks that build/test still succeed.