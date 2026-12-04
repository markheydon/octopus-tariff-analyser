# Versioning Policy

**Project:** Octopus Tariff Analyser
**Last updated:** 4 December 2026

---

## Overview

[Semantic Versioning 2.0.0](https://semver.org/) for public releases.

---

## Publishing

See [plan/RELEASE.md](plan/RELEASE.md). Tagged `v*.*.*` releases publish **GitHub Releases** via CI. NuGet publishing is not set up for this application; use [dotnet-api-client-template](https://github.com/markheydon/dotnet-api-client-template) or extend `release.yml` if you add a packable library.

---

## Revision History

| Date | Change | Reason |
|---|---|---|
| 4 December 2026 | Initial product versioning policy | Bootstrap from csharp-oss-template |
