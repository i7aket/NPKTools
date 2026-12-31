# Contributing to SYT.NPKTools

This is a fertilizer calculator. Somebody weighs out what it says and puts it in a tank that a crop
depends on for months. That is the whole reason the conventions below are strict: a plausible-looking
number is worse here than an error message, because an error message gets read.

The repository is `i7aket/NPKTools`; the packages are `SYT.NPKTools`, `SYT.NPKTools.DependencyInjection` and
`SYT.NPKTools.Blazor`. Older documents and issues call it *NPKOptimizer* — that name is
from 1.x and is only kept in [the page on migrating](docs/migrating.md).

## What you need

- **.NET 10 SDK.** `global.json` pins `10.0.100` with `rollForward: latestFeature`, so a newer 10.x
  feature band is fine and 9.x is not.
- Nothing else. The library has no dependencies at all, which is deliberate — it is what lets it run in
  a browser. Please keep it that way; a `PackageReference` in `src/SYT.NPKTools` needs a very good
  argument.

The solution file is **`SYT.NPKTools.slnx`**, not a `.sln`. Bare commands find it:

```bash
dotnet build                       # Debug
dotnet test                        # about 1,600 tests, a minute or two after a warm build
dotnet format                      # before every commit
dotnet format --verify-no-changes  # what CI runs
```

## Four things that will fail your build

1. **Warnings are errors.** `TreatWarningsAsErrors` with `AnalysisLevel=latest-recommended`. An
   analyzer suggestion you disagree with is a conversation, not a `#pragma`.
2. **Public members in `src/` need XML documentation.** CS1591 is enforced there and switched off in
   `.editorconfig` only for value objects and constants tables, where the undocumented members are
   `Value` accessors and string constants whose value is their meaning. A new public type without
   `<summary>` breaks the build.
3. **Formatting is not a review topic.** CI runs `dotnet format --verify-no-changes` on Ubuntu. Run
   `dotnet format` locally and the subject never comes up.
4. **A broken public API fails the pack.** See [below](#changing-the-public-api).

Code-style rules (IDExxxx) stay editor suggestions rather than build errors — `.editorconfig` documents
the conventions without making a stray blank line fail CI.

## Tests

xUnit, and **AwesomeAssertions** — not FluentAssertions. The using is `using AwesomeAssertions;` and the
API is the one you expect. `AutoFixture` and `NSubstitute` are available. All of them come from
`tests/Directory.Build.props`, so **do not add `PackageReference` lines to a test project**; a project
gets the harness by being named `*Tests`.

```csharp
/// <summary>
/// Says what this covers, and — where it is not obvious — why it is worth covering.
/// </summary>
[Fact]
[Trait("Category", "Unit")]
public void Method_Scenario_Expectation()
{
    // Arrange, Act, Assert. The comments are optional; the order is not.
}
```

- `Method_Scenario_Expectation` naming. `CA1707` is suppressed in test projects for exactly this.
- `[Trait("Category", "Unit")]` on everything, so a category can be filtered.
- A test that documents *why* a case matters earns its place. `Select_ForPolish_TreatsTwentyOneAsMany`
  is a better name than `Select_Works`, and the remark above it should say that 21 behaves like 1 in
  Russian and not in Polish — otherwise the next person "simplifies" the rule and the test looks wrong.
- Not everything under `tests/` is a test project: `SYT.NPKTools.OrToolsOracle` is shared support code
  for the differential tests and the benchmarks, and is marked `IsTestProject=false` so `dotnet test`
  does not try to run it.

**A number that comes from the physical world needs a source.** The EC model is checked against
certified KCl conductivity standards, the solubility figures against published handbook values, the
atomic masses against IUPAC. If you add a figure you cannot source, say so in the XML documentation and
keep it out of the warnings a grower acts on. Reporting a figure as unchecked is the practice here;
assuming it is safe is not.

## Changing the public API

`dotnet pack` compares `SYT.NPKTools` and `SYT.NPKTools.DependencyInjection` with the version in
`PackageValidationBaselineVersion`, and CI packs on every change. Something removed, renamed or given another signature is an
error, a renamed parameter too. The way out is nearly always to keep the old member and add the new one beside it.

If the break is meant, which after 1.0 means a new major version, write it down:

```bash
dotnet pack src/SYT.NPKTools -p:ApiCompatGenerateSuppressionFile=true
```

That lists every break in `CompatibilitySuppressions.xml`. Read the difference: it must hold what you meant to break and
nothing else. `CHANGELOG.md` gets an entry that begins with **Breaking**, and `docs/migrating.md` a row if somebody coming from
1.x would look for the old name.

Three things it does not see, so the review has to:

- a break of something added since the baseline;
- the same signature with another answer, such as null where there was an empty list;
- how good a name is. After 1.0 a bad one stays until 2.0, so make public only what somebody has to call.

## The browser app

`web/SYT.NPKTools.Calculator` is the Blazor WebAssembly site, and a shell: the panels, the model, the
translations and the styles are in `src/SYT.NPKTools.Blazor`. Two constraints are easy to break by accident.

**`InvariantGlobalization=true`.** No ICU, no culture-aware formatting. This is not a size
optimisation: a culture-aware parser can read `1,5` grams as `15`, which is a tenfold weighing error.
Parsing is tolerant and explicit — `Localisation/Numbers.cs` accepts a comma as a decimal point — and
display is always invariant with a dot. Do not introduce `CultureInfo`-aware formatting, resx or
satellite assemblies.

The setting belongs to the site. The components also run in other people's applications, where Razor writes a bare
`@number` with a decimal comma, and a browser shows a number field holding `7,6` as empty. So every number in
`src/SYT.NPKTools.Blazor` names its culture: `Numbers.Field` for the value of a field, `Numbers.Show` or
`CultureInfo.InvariantCulture` for text. `NpkCalculatorTests` renders the page in German and compares.

**Every user-visible string lives behind a key** in `Resources/*.json`, in eight languages. A test
fails if the eight files do not carry identical key sets, so adding a string means adding it to all
eight. Two rules make the difference between a translatable interface and one that only looks
translated:

- **One key per sentence, never per fragment.** Do not assemble a sentence around a value in markup.
  Word order differs across these eight languages, and a sentence built from pieces cannot be fixed by
  a translator. `Translations.Format(key, values)` exists for this.
- **Counts go through `Translations.Plural`**, never string concatenation. Russian, Ukrainian and
  Polish take three forms, and Polish disagrees with Russian about 21.

**Styles are in two files.** `npktools.css` in the library goes to other people's pages: every rule is under `.npk`, every
class and variable starts with `npk`, colours come in pairs through `light-dark()`, and width is asked with `@container`,
never `@media`. `StylesheetTests` fails otherwise. What belongs to the site — the header, `body` — is in its own `app.css`.

Terminology comes from [`docs/superpowers/glossary-hydroponics.md`](docs/superpowers/glossary-hydroponics.md),
which was checked term by term against extension services, fertilizer registration certificates and
labelling law — and which also records what could **not** be verified. Do not translate a new string
from English alone: check whether the glossary fixes the term, and add it there if it does not.

## Two traps that have cost real time

- **`dotnet publish -o <dir>` does not clean the directory.** Stale assemblies accumulate and you end up
  debugging a build that is not the one you think it is. Remove the directory first.
- **Blazor does not re-render a child component whose parameters have not changed.** Every panel in the
  calculator takes one parameter — an `EventCallback` to the same method on the page — which compares
  equal on every pass, so a panel only ever redrew when it handled the event itself. The acidification
  card was invisible for several releases because of this. `CalculatorModel.Changed` and
  `Translations.Changed` exist so a panel can learn that the calculation or the language moved. A new
  component that displays either should subscribe to both. It gets the two as `[CascadingParameter]`s, never
  from `@inject`: a service is one for the whole application, which on a server is one for all its visitors.

## Verifying a change to the interface

"Nothing visible changed" is a claim that has to be measured, and reading the diff does not measure it.
Razor drops literal whitespace between an expression and the block that follows it, which is how two
sentences once ran together in a change whose diff looked obviously correct.

```bash
# 1. Build the branch and a build of main, and serve both
rm -rf /tmp/after && dotnet publish web/SYT.NPKTools.Calculator -c Release -o /tmp/after
python3 scripts/serve.py /tmp/after/wwwroot 8082 &

# 2. Capture the rendered text from each and diff it
node scripts/rendered-text.mjs http://127.0.0.1:8081/ before.txt
node scripts/rendered-text.mjs http://127.0.0.1:8082/ after.txt
diff before.txt after.txt

# 3. For anything touching layout or wording, measure every label
node scripts/layout-audit.mjs http://127.0.0.1:8082/
```

`scripts/README.md` has the Chrome command the harnesses need. Both capture with `innerText`, which is
what the layout actually shows: a text-node walk invents a space where two nodes touch, and
`textContent` keeps the insignificant whitespace a wrapped line of markup leaves inside a block
element. Both of those report differences that are not on the screen.

One warning about the layout audit, learned the hard way: **it reported "no overflow anywhere" while
silently measuring English eight times**, because a language change did not redraw the page. If you
audit across languages, check that the pages differ in length before believing the result.

## Commits and pull requests

- Branch from `main`: `feat/…`, `fix/…`, `docs/…`, `chore/…`.
- Conventional-commit subjects — `feat(calculator): …`, `fix(optimizer): …`. The body is where the
  reasoning goes, and it is worth writing: it is the only place a future reader learns *why*.
- One squash commit per pull request into `main`.
- Fill in the [pull request template](.github/pull_request_template.md). Its checklist is the contract,
  not a formality.
- `CHANGELOG.md` gets an entry for anything a user would notice. A breaking change to a public API says
  so in the entry, because the packages are consumed.
- CI runs the build and the tests on Ubuntu, Windows and macOS, plus CodeQL. All of it has to be green.

## Releasing

The version is in the project files and the tag repeats it; the workflow refuses a tag that says anything else.

| Tag | Publishes | Version from |
|---|---|---|
| `v1.0.0` | `SYT.NPKTools`, `SYT.NPKTools.DependencyInjection` | `src/Directory.Build.props` |
| `blazor-v1.0.0-preview.1` | `SYT.NPKTools.Blazor` | its own project file |

The components ask for the version of the library in `src/Directory.Build.props`, so a change to the library that they use goes
out first. The workflow stops a `blazor-v…` tag when `src/SYT.NPKTools` has changed since that version was tagged.

```bash
git tag v1.0.0-rc.1
git push origin v1.0.0-rc.1
```

A new version also goes into the commands that install it, `README.md`, `SECURITY.md` and a heading of `CHANGELOG.md`:
`InstallCommandTests` names the pages that still have another one.

**The first change after a release of the library** sets `PackageValidationBaselineVersion` in `src/Directory.Build.props` to the
version that came out, once NuGet.org has it, and deletes `src/SYT.NPKTools/CompatibilitySuppressions.xml`: those breaks are
released. The workflow refuses the next release if the version there is not the last tag. If the components are to come out with
this version of the library, tag them before that: deleting the file is a change to `src/SYT.NPKTools`, and stops their tag.

A version pushed to NuGet.org can be unlisted but never replaced, so the workflow runs the full test suite first. Then it pushes
to NuGet.org and GitHub Packages.

Authentication to NuGet.org uses **trusted publishing** rather than a stored API key: the job requests
an OIDC token from GitHub, NuGet.org validates it against a policy and issues a key that expires in an
hour. There is no long-lived secret in this repository to leak or rotate. The policy must match the
workflow exactly — repository owner, repository name, workflow file `release.yml`, and environment
`nuget` — so renaming this file or changing that environment breaks publishing until the policy is
updated to match.

Always release through the workflow. `dotnet pack` records the current branch in the nuspec's
`<repository>` element, so a package built locally on a feature branch carries that branch name in its
public metadata; packing from a tag ref records the tag.

## Reporting something rather than fixing it

A good bug report here carries the target string, the salts that were ticked and the water — or, far
better, **the link the app puts in the address bar**, which carries the whole setup. Paste that and the
problem is reproducible exactly.

Open an issue before starting anything large, so nobody writes the same thing twice.
