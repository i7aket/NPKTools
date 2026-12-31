# Security Policy

## Supported versions

| Package | Version | Supported |
| --- | --- | --- |
| `SYT.NPKTools`, `SYT.NPKTools.DependencyInjection` | 1.0.0-rc.1 | Yes |
| `SYT.NPKTools.Blazor` | the latest version | Yes |
| the `NPKTools.*` packages | 1.1.x and earlier | No — superseded; see [CHANGELOG.md](CHANGELOG.md) for the migration table |

## Reporting a vulnerability

Please report security issues privately rather than in a public issue:

1. Open a [private security advisory](https://github.com/i7aket/NPKTools/security/advisories/new) on
   this repository, or
2. contact the maintainer via [LinkedIn](https://www.linkedin.com/in/anatoliyyermakov).

Please include the affected package and version, what an attacker can achieve, and a reproduction if
you have one. You can expect an acknowledgement within a week.

## Scope

NPKTools is a set of computational libraries. They perform no I/O, open no network connections, read
no files, and execute no external processes. `SYT.NPKTools.Blazor` reads a file that the visitor
opens, and uses the local storage and the address of the page if the application asks it to. The
realistic threat surface is therefore small and consists mostly of input handling:

- Three things parse text that may come from anybody. `IPpmTargetParser.Parse` raises `FormatException` or
  `ArgumentException` for malformed input. `ChemicalFormula.TryParse` returns false and refuses more than 200
  characters. `FertilizerCatalog.Read` returns the problems of a file and refuses more than 200 KB or 200
  fertilizers. None of them may hang or crash the process.
- The optimizer accepts caller-supplied fertilizer catalogues and nutrient targets. Solving is
  bounded: `SimplexOptimizationSolver` caps itself at 10,000 pivots, so a pathological input returns
  no solution rather than looping forever.
- Reports are plain strings. If you render them as HTML, escape them like any other data — the
  library does not do it for you, since fertilizer names are caller-supplied.

Reports of denial of service through deliberately enormous catalogues are in scope; the library is
intended to fail gracefully rather than exhaust the host.

## Dependencies

`SYT.NPKTools` has **no dependencies** and carries no native binaries, so it adds nothing to your
supply chain beyond itself. `Google.OrTools` is a test-only dependency — it backs the differential
oracle the shipped solver is validated against, and is never distributed to consumers. Dependency
updates are tracked automatically by Dependabot.
